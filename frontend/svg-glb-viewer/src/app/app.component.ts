import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatIconModule } from '@angular/material/icon';
import { MatButtonModule } from '@angular/material/button';
import { MatTabsModule } from '@angular/material/tabs';
import { MatSnackBar } from '@angular/material/snack-bar';
import { FileUploadComponent } from './components/file-upload/file-upload.component';
import { GlbViewerComponent } from './components/glb-viewer/glb-viewer.component';
import { ConversionResponse, SvgAnalysis } from './models/conversion-response.model';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [
    CommonModule,
    MatToolbarModule,
    MatIconModule,
    MatButtonModule,
    MatTabsModule,
    FileUploadComponent,
    GlbViewerComponent
  ],
  templateUrl: './app.component.html',
  styleUrl: './app.component.css'
})
export class AppComponent {
  title = 'SVG to GLB Converter';

  // Application state
  conversionResponse: ConversionResponse | null = null;
  svgAnalysis: SvgAnalysis | null = null;
  selectedTabIndex = 0;

  // UI state
  showViewer = false;
  isProcessing = false;

  constructor(private snackBar: MatSnackBar) {}

  onFileConverted(response: ConversionResponse): void {
    console.log('Conversion completed:', response);
    this.conversionResponse = response;
    this.showViewer = true;
    this.selectedTabIndex = 1; // Switch to viewer tab

    if (response.success) {
      this.showSuccess(
        `Successfully converted to GLB! File size: ${this.formatFileSize(response.fileSize)}, 
         Processing time: ${response.processingTimeMs}ms`
      );
    } else {
      this.showError(response.errorMessage || 'Conversion failed');
    }
  }

  onFileAnalyzed(analysis: SvgAnalysis): void {
    console.log('File analyzed:', analysis);
    this.svgAnalysis = analysis;

    const elementInfo = analysis.elements.byType
      .map(type => `${type.count} ${type.type}`)
      .join(', ');

    this.showInfo(
      `SVG analyzed: ${analysis.elements.total} elements (${elementInfo}), 
       Dimensions: ${analysis.dimensions.width}×${analysis.dimensions.height}`
    );
  }

  onTabChanged(index: number): void {
    this.selectedTabIndex = index;
  }

  newConversion(): void {
    this.conversionResponse = null;
    this.svgAnalysis = null;
    this.showViewer = false;
    this.selectedTabIndex = 0;
  }

  downloadGlb(): void {
    if (this.conversionResponse?.glbData) {
      try {
        this.downloadFile(this.conversionResponse.glbData, this.conversionResponse.fileName);
        this.showSuccess('GLB file downloaded successfully');
      } catch (error) {
        this.showError('Failed to download GLB file');
      }
    }
  }

  private downloadFile(base64Data: string, fileName: string): void {
    // Convert base64 to blob
    const binaryString = atob(base64Data);
    const bytes = new Uint8Array(binaryString.length);
    for (let i = 0; i < binaryString.length; i++) {
      bytes[i] = binaryString.charCodeAt(i);
    }

    const blob = new Blob([bytes], { type: 'model/gltf-binary' });

    // Create download link
    const url = window.URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = fileName;

    // Trigger download
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);

    // Clean up
    window.URL.revokeObjectURL(url);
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
}