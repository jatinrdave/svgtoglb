import { Component, EventEmitter, Output, Input } from '@angular/core';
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
  
  // SVG Preview
  svgPreviewUrl: string | null = null;
  svgContent: string = '';
  isPreviewExpanded = false;
  svgZoomLevel = 1.0;

  // Conversion options
  extrusionDepth = 1.0;
  curveResolution = 10;
  materialColor = '#808080';
  scale = 1.0;
  
  // Colors will be extracted from SVG analysis automatically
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

    // Create SVG preview
    await this.createSvgPreview(file);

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
          // Add SVG preview URL to the response
          const responseWithPreview = {
            ...response,
            svgPreviewUrl: this.svgPreviewUrl || undefined
          };
          this.fileConverted.emit(responseWithPreview);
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

  // SVG Preview Methods
  private async createSvgPreview(file: File): Promise<void> {
    try {
      const text = await file.text();
      this.svgContent = text;
      
      // Create object URL for preview
      if (this.svgPreviewUrl) {
        URL.revokeObjectURL(this.svgPreviewUrl);
      }
      this.svgPreviewUrl = URL.createObjectURL(file);
    } catch (error) {
      console.error('Error creating SVG preview:', error);
      this.showError('Failed to create SVG preview');
    }
  }

  togglePreviewSize(): void {
    this.isPreviewExpanded = !this.isPreviewExpanded;
  }

  downloadSvgPreview(): void {
    if (!this.selectedFile) return;
    
    const link = document.createElement('a');
    link.href = URL.createObjectURL(this.selectedFile);
    link.download = this.selectedFile.name;
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
  }

  removeFile(): void {
    if (this.svgPreviewUrl) {
      URL.revokeObjectURL(this.svgPreviewUrl);
      this.svgPreviewUrl = null;
    }
    this.svgContent = '';
    this.selectedFile = null;
    this.fileAnalysis = null;
    this.showAnalysis = false;
    this.isPreviewExpanded = false;
    this.svgZoomLevel = 1.0;
    this.svgConverter.resetProgress();

    // Clear file input
    const fileInput = document.querySelector('input[type="file"]') as HTMLInputElement;
    if (fileInput) {
      fileInput.value = '';
    }
  }

  // SVG Zoom Methods
  zoomIn(): void {
    if (this.svgZoomLevel < 3) {
      this.svgZoomLevel = Math.min(3, this.svgZoomLevel + 0.25);
    }
  }

  zoomOut(): void {
    if (this.svgZoomLevel > 0.25) {
      this.svgZoomLevel = Math.max(0.25, this.svgZoomLevel - 0.25);
    }
  }

  resetZoom(): void {
    this.svgZoomLevel = 1.0;
  }
}