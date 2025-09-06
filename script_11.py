# Create file upload component

# 1. file-upload.component.ts
file_upload_component_ts = '''import { Component, EventEmitter, Output, Input } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSliderModule } from '@angular/material/slider';
import { FormsModule } from '@angular/forms';
import { SvgConverterService, ConversionOptions } from '../../services/svg-converter.service';
import { ConversionResponse, SvgAnalysis } from '../../models/conversion-response.model';

@Component({
  selector: 'app-file-upload',
  standalone: true,
  imports: [
    CommonModule,
    MatButtonModule,
    MatIconModule,
    MatProgressBarModule,
    MatSnackBarModule,
    MatFormFieldModule,
    MatInputModule,
    MatSliderModule,
    FormsModule
  ],
  templateUrl: './file-upload.component.html',
  styleUrl: './file-upload.component.css'
})
export class FileUploadComponent {
  @Output() fileConverted = new EventEmitter<ConversionResponse>();
  @Output() fileAnalyzed = new EventEmitter<SvgAnalysis>();
  @Input() acceptedFileTypes: string = '.svg';
  
  // File handling
  selectedFile: File | null = null;
  isDragOver = false;
  isUploading = false;
  
  // Conversion options
  extrusionDepth = 1.0;
  curveResolution = 10;
  materialColor = '#808080';
  scale = 1.0;
  showAdvancedOptions = false;
  
  // Progress tracking
  conversionProgress = 0;
  conversionStatus = 'Ready';
  
  // File analysis
  fileAnalysis: SvgAnalysis | null = null;
  showAnalysis = false;

  constructor(
    private svgConverter: SvgConverterService,
    private snackBar: MatSnackBar
  ) {
    // Subscribe to conversion progress
    this.svgConverter.conversionProgress$.subscribe(progress => {
      this.conversionProgress = progress;
    });
    
    this.svgConverter.conversionStatus$.subscribe(status => {
      this.conversionStatus = status;
    });
  }

  onDragOver(event: DragEvent): void {
    event.preventDefault();
    event.stopPropagation();
    this.isDragOver = true;
  }

  onDragLeave(event: DragEvent): void {
    event.preventDefault();
    event.stopPropagation();
    this.isDragOver = false;
  }

  onDrop(event: DragEvent): void {
    event.preventDefault();
    event.stopPropagation();
    this.isDragOver = false;
    
    const files = event.dataTransfer?.files;
    if (files && files.length > 0) {
      this.handleFileSelection(files[0]);
    }
  }

  onFileSelected(event: Event): void {
    const target = event.target as HTMLInputElement;
    const files = target.files;
    if (files && files.length > 0) {
      this.handleFileSelection(files[0]);
    }
  }

  private async handleFileSelection(file: File): Promise<void> {
    // Validate file
    const validation = await this.svgConverter.validateSvgFile(file);
    if (!validation.valid) {
      this.showError(validation.error || 'Invalid file');
      return;
    }

    this.selectedFile = file;
    this.showInfo(`Selected file: ${file.name} (${this.formatFileSize(file.size)})`);
    
    // Analyze file automatically
    this.analyzeFile();
  }

  analyzeFile(): void {
    if (!this.selectedFile) return;

    this.svgConverter.analyzeSvgFile(this.selectedFile).subscribe({
      next: (analysis) => {
        this.fileAnalysis = analysis;
        this.showAnalysis = true;
        this.fileAnalyzed.emit(analysis);
        this.showInfo('File analysis completed');
      },
      error: (error) => {
        console.error('Analysis error:', error);
        this.showError('Failed to analyze SVG file');
      }
    });
  }

  convertFile(): void {
    if (!this.selectedFile) {
      this.showError('Please select an SVG file first');
      return;
    }

    this.isUploading = true;
    this.svgConverter.resetProgress();

    const options: ConversionOptions = {
      extrusionDepth: this.extrusionDepth,
      curveResolution: this.curveResolution,
      materialColor: this.materialColor,
      scale: this.scale
    };

    this.svgConverter.convertSvgToGlb(this.selectedFile, options).subscribe({
      next: (response) => {
        this.isUploading = false;
        if (response.success) {
          this.fileConverted.emit(response);
          this.showSuccess(`Conversion completed! Generated ${this.formatFileSize(response.fileSize)} GLB file`);
        } else {
          this.showError(response.errorMessage || 'Conversion failed');
        }
      },
      error: (error) => {
        this.isUploading = false;
        console.error('Conversion error:', error);
        this.showError('Failed to convert SVG file. Please try again.');
      }
    });
  }

  downloadGlb(response: ConversionResponse): void {
    if (response.glbData) {
      try {
        this.svgConverter.downloadGlbFile(response.glbData, response.fileName);
        this.showSuccess('GLB file downloaded successfully');
      } catch (error) {
        this.showError('Failed to download GLB file');
      }
    }
  }

  removeFile(): void {
    this.selectedFile = null;
    this.fileAnalysis = null;
    this.showAnalysis = false;
    this.svgConverter.resetProgress();
    
    // Clear file input
    const fileInput = document.querySelector('input[type="file"]') as HTMLInputElement;
    if (fileInput) {
      fileInput.value = '';
    }
  }

  toggleAdvancedOptions(): void {
    this.showAdvancedOptions = !this.showAdvancedOptions;
  }

  formatFileSize(bytes: number): string {
    if (bytes === 0) return '0 Bytes';
    
    const k = 1024;
    const sizes = ['Bytes', 'KB', 'MB', 'GB'];
    const i = Math.floor(Math.log(bytes) / Math.log(k));
    
    return parseFloat((bytes / Math.pow(k, i)).toFixed(2)) + ' ' + sizes[i];
  }

  private showSuccess(message: string): void {
    this.snackBar.open(message, 'Close', {
      duration: 5000,
      panelClass: ['success-snackbar']
    });
  }

  private showError(message: string): void {
    this.snackBar.open(message, 'Close', {
      duration: 10000,
      panelClass: ['error-snackbar']
    });
  }

  private showInfo(message: string): void {
    this.snackBar.open(message, 'Close', {
      duration: 3000,
      panelClass: ['info-snackbar']
    });
  }
}'''

with open('file-upload.component.ts', 'w') as f:
    f.write(file_upload_component_ts)

# 2. file-upload.component.html
file_upload_component_html = '''<div class="upload-container">
  <!-- File Drop Zone -->
  <div 
    class="drop-zone"
    [class.drag-over]="isDragOver"
    [class.has-file]="selectedFile"
    (dragover)="onDragOver($event)"
    (dragleave)="onDragLeave($event)"
    (drop)="onDrop($event)"
    (click)="fileInput.click()">
    
    <input 
      #fileInput
      type="file"
      [accept]="acceptedFileTypes"
      (change)="onFileSelected($event)"
      style="display: none;">

    <div class="drop-zone-content">
      <mat-icon class="upload-icon">cloud_upload</mat-icon>
      
      <div *ngIf="!selectedFile" class="upload-text">
        <h3>Drop SVG file here or click to browse</h3>
        <p>Supported formats: .svg (max 10MB)</p>
      </div>
      
      <div *ngIf="selectedFile" class="file-info">
        <mat-icon class="file-icon">insert_drive_file</mat-icon>
        <div class="file-details">
          <h4>{{ selectedFile.name }}</h4>
          <p>{{ formatFileSize(selectedFile.size) }}</p>
        </div>
        <button mat-icon-button (click)="removeFile(); $event.stopPropagation()" class="remove-file">
          <mat-icon>close</mat-icon>
        </button>
      </div>
    </div>
  </div>

  <!-- File Analysis -->
  <div *ngIf="showAnalysis && fileAnalysis" class="file-analysis">
    <h3>File Analysis</h3>
    <div class="analysis-grid">
      <div class="analysis-item">
        <label>Dimensions:</label>
        <span>{{ fileAnalysis.dimensions.width }} × {{ fileAnalysis.dimensions.height }}</span>
      </div>
      <div class="analysis-item">
        <label>Elements:</label>
        <span>{{ fileAnalysis.elements.total }}</span>
      </div>
      <div class="analysis-item" *ngFor="let type of fileAnalysis.elements.byType">
        <label>{{ type.type }}:</label>
        <span>{{ type.count }}</span>
      </div>
    </div>
  </div>

  <!-- Conversion Options -->
  <div class="conversion-options">
    <div class="basic-options">
      <mat-form-field appearance="outline" class="option-field">
        <mat-label>Extrusion Depth</mat-label>
        <input matInput type="number" [(ngModel)]="extrusionDepth" min="0.1" max="10" step="0.1">
        <mat-hint>How thick the 3D model should be</mat-hint>
      </mat-form-field>

      <mat-form-field appearance="outline" class="option-field">
        <mat-label>Material Color</mat-label>
        <input matInput type="color" [(ngModel)]="materialColor">
        <mat-hint>Color of the 3D model</mat-hint>
      </mat-form-field>
    </div>

    <button mat-button (click)="toggleAdvancedOptions()" class="toggle-advanced">
      <mat-icon>{{ showAdvancedOptions ? 'expand_less' : 'expand_more' }}</mat-icon>
      {{ showAdvancedOptions ? 'Hide' : 'Show' }} Advanced Options
    </button>

    <div *ngIf="showAdvancedOptions" class="advanced-options">
      <mat-form-field appearance="outline" class="option-field">
        <mat-label>Curve Resolution</mat-label>
        <mat-slider 
          [(value)]="curveResolution" 
          min="3" 
          max="50" 
          step="1" 
          discrete
          showTickMarks>
        </mat-slider>
        <mat-hint>Higher values = smoother curves ({{ curveResolution }})</mat-hint>
      </mat-form-field>

      <mat-form-field appearance="outline" class="option-field">
        <mat-label>Scale Factor</mat-label>
        <input matInput type="number" [(ngModel)]="scale" min="0.1" max="10" step="0.1">
        <mat-hint>Scale the entire model (1.0 = original size)</mat-hint>
      </mat-form-field>
    </div>
  </div>

  <!-- Conversion Controls -->
  <div class="conversion-controls">
    <button 
      mat-raised-button 
      color="primary" 
      [disabled]="!selectedFile || isUploading"
      (click)="convertFile()"
      class="convert-button">
      <mat-icon *ngIf="!isUploading">3d_rotation</mat-icon>
      <mat-icon *ngIf="isUploading" class="spinning">hourglass_empty</mat-icon>
      {{ isUploading ? 'Converting...' : 'Convert to GLB' }}
    </button>

    <button 
      mat-stroked-button 
      *ngIf="selectedFile && !isUploading"
      (click)="analyzeFile()"
      class="analyze-button">
      <mat-icon>analytics</mat-icon>
      Analyze SVG
    </button>
  </div>

  <!-- Progress Bar -->
  <div *ngIf="isUploading || conversionProgress > 0" class="progress-container">
    <mat-progress-bar 
      mode="determinate" 
      [value]="conversionProgress">
    </mat-progress-bar>
    <p class="progress-text">{{ conversionStatus }} ({{ conversionProgress }}%)</p>
  </div>
</div>'''

with open('file-upload.component.html', 'w') as f:
    f.write(file_upload_component_html)

print("✅ File upload component created:")
print("- file-upload.component.ts") 
print("- file-upload.component.html")