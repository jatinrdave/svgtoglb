# Create main app component

# 1. app.component.ts
app_component_ts = '''import { Component } from '@angular/core';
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
}'''

with open('app.component.ts', 'w') as f:
    f.write(app_component_ts)

# 2. app.component.html
app_component_html = '''<div class="app-container">
  <!-- Header -->
  <mat-toolbar color="primary" class="app-header">
    <mat-icon class="header-icon">3d_rotation</mat-icon>
    <span class="app-title">{{ title }}</span>
    <span class="spacer"></span>
    
    <!-- Header actions -->
    <div class="header-actions">
      <button 
        mat-stroked-button 
        *ngIf="conversionResponse" 
        (click)="newConversion()"
        class="header-button">
        <mat-icon>add</mat-icon>
        New Conversion
      </button>
      
      <button 
        mat-stroked-button 
        *ngIf="conversionResponse?.glbData" 
        (click)="downloadGlb()"
        class="header-button">
        <mat-icon>download</mat-icon>
        Download GLB
      </button>
    </div>
  </mat-toolbar>

  <!-- Main content -->
  <div class="app-content">
    <!-- Tabs for Upload/View -->
    <mat-tab-group 
      [(selectedIndex)]="selectedTabIndex" 
      (selectedTabChange)="onTabChanged($event.index)"
      class="main-tabs">
      
      <!-- Upload Tab -->
      <mat-tab label="Upload & Convert">
        <ng-template matTabContent>
          <div class="tab-content upload-tab">
            <div class="upload-section">
              <h2>Convert SVG to GLB</h2>
              <p class="section-description">
                Upload an SVG file to convert it into a 3D GLB model. 
                The converter will extrude your 2D shapes into 3D geometry.
              </p>
              
              <app-file-upload 
                (fileConverted)="onFileConverted($event)"
                (fileAnalyzed)="onFileAnalyzed($event)">
              </app-file-upload>
            </div>
            
            <!-- Recent conversion info -->
            <div *ngIf="conversionResponse" class="conversion-summary">
              <h3>Last Conversion</h3>
              <div class="summary-grid">
                <div class="summary-item">
                  <mat-icon class="summary-icon success">check_circle</mat-icon>
                  <div class="summary-details">
                    <h4>{{ conversionResponse.fileName }}</h4>
                    <p>{{ formatFileSize(conversionResponse.fileSize) }} • 
                       {{ conversionResponse.processingTimeMs }}ms</p>
                  </div>
                  <button mat-icon-button (click)="selectedTabIndex = 1">
                    <mat-icon>visibility</mat-icon>
                  </button>
                </div>
                
                <div class="stats-row">
                  <div class="stat">
                    <span class="stat-number">{{ conversionResponse.stats.elementsProcessed }}</span>
                    <span class="stat-label">Elements</span>
                  </div>
                  <div class="stat">
                    <span class="stat-number">{{ conversionResponse.stats.vertexCount.toLocaleString() }}</span>
                    <span class="stat-label">Vertices</span>
                  </div>
                  <div class="stat">
                    <span class="stat-number">{{ conversionResponse.stats.triangleCount.toLocaleString() }}</span>
                    <span class="stat-label">Triangles</span>
                  </div>
                </div>
              </div>
            </div>
          </div>
        </ng-template>
      </mat-tab>
      
      <!-- 3D Viewer Tab -->
      <mat-tab label="3D Viewer" [disabled]="!conversionResponse">
        <ng-template matTabContent>
          <div class="tab-content viewer-tab">
            <app-glb-viewer 
              [conversionResponse]="conversionResponse"
              [showControls]="true">
            </app-glb-viewer>
          </div>
        </ng-template>
      </mat-tab>
    </mat-tab-group>
  </div>

  <!-- Footer -->
  <footer class="app-footer">
    <div class="footer-content">
      <p>
        <mat-icon class="footer-icon">info</mat-icon>
        Built with Angular, Three.js, and ASP.NET Core • 
        Supports SVG paths, shapes, and basic transformations
      </p>
      <div class="footer-links">
        <a href="https://github.com" target="_blank" mat-button>
          <mat-icon>code</mat-icon>
          Source Code
        </a>
        <a href="https://threejs.org" target="_blank" mat-button>
          <mat-icon>3d_rotation</mat-icon>
          Three.js
        </a>
      </div>
    </div>
  </footer>
</div>'''

with open('app.component.html', 'w') as f:
    f.write(app_component_html)

# 3. app.component.css
app_component_css = '''.app-container {
  display: flex;
  flex-direction: column;
  height: 100vh;
  background-color: #f5f5f5;
}

.app-header {
  box-shadow: 0 2px 4px rgba(0,0,0,0.1);
  z-index: 1000;
}

.header-icon {
  margin-right: 12px;
}

.app-title {
  font-size: 20px;
  font-weight: 500;
}

.spacer {
  flex: 1 1 auto;
}

.header-actions {
  display: flex;
  gap: 12px;
}

.header-button {
  color: white;
  border-color: rgba(255, 255, 255, 0.3);
}

.header-button:hover {
  background-color: rgba(255, 255, 255, 0.1);
}

.app-content {
  flex: 1;
  display: flex;
  flex-direction: column;
  min-height: 0;
}

.main-tabs {
  flex: 1;
  display: flex;
  flex-direction: column;
}

.main-tabs ::ng-deep .mat-mdc-tab-body-wrapper {
  flex: 1;
  display: flex;
}

.main-tabs ::ng-deep .mat-mdc-tab-body {
  flex: 1;
  display: flex;
}

.main-tabs ::ng-deep .mat-mdc-tab-body-content {
  flex: 1;
  display: flex;
}

.tab-content {
  flex: 1;
  display: flex;
  flex-direction: column;
}

.upload-tab {
  padding: 20px;
  max-width: 1200px;
  margin: 0 auto;
  width: 100%;
}

.viewer-tab {
  padding: 0;
}

.upload-section h2 {
  margin: 0 0 8px 0;
  color: #333;
  font-size: 28px;
  font-weight: 400;
}

.section-description {
  margin: 0 0 32px 0;
  color: #666;
  font-size: 16px;
  line-height: 1.5;
}

.conversion-summary {
  margin-top: 40px;
  background: white;
  border-radius: 12px;
  padding: 24px;
  box-shadow: 0 2px 8px rgba(0,0,0,0.1);
}

.conversion-summary h3 {
  margin: 0 0 20px 0;
  color: #333;
  font-size: 20px;
  font-weight: 500;
}

.summary-grid {
  display: flex;
  flex-direction: column;
  gap: 16px;
}

.summary-item {
  display: flex;
  align-items: center;
  gap: 16px;
  padding: 16px 0;
  border-bottom: 1px solid #eee;
}

.summary-icon {
  font-size: 24px;
  width: 24px;
  height: 24px;
}

.summary-icon.success {
  color: #4caf50;
}

.summary-details {
  flex: 1;
}

.summary-details h4 {
  margin: 0 0 4px 0;
  color: #333;
  font-size: 16px;
  font-weight: 500;
}

.summary-details p {
  margin: 0;
  color: #666;
  font-size: 14px;
}

.stats-row {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(120px, 1fr));
  gap: 16px;
  margin-top: 8px;
}

.stat {
  display: flex;
  flex-direction: column;
  align-items: center;
  padding: 16px;
  background: #f8f9fa;
  border-radius: 8px;
}

.stat-number {
  font-size: 24px;
  font-weight: 600;
  color: #2196f3;
  line-height: 1;
}

.stat-label {
  font-size: 12px;
  color: #666;
  text-transform: uppercase;
  letter-spacing: 0.5px;
  margin-top: 4px;
}

.app-footer {
  background: white;
  border-top: 1px solid #e0e0e0;
  padding: 16px 0;
  margin-top: auto;
}

.footer-content {
  max-width: 1200px;
  margin: 0 auto;
  padding: 0 20px;
  display: flex;
  justify-content: space-between;
  align-items: center;
}

.footer-content p {
  margin: 0;
  color: #666;
  font-size: 14px;
  display: flex;
  align-items: center;
  gap: 8px;
}

.footer-icon {
  font-size: 16px;
  width: 16px;
  height: 16px;
}

.footer-links {
  display: flex;
  gap: 8px;
}

.footer-links a {
  color: #666;
  font-size: 14px;
}

/* Responsive design */
@media (max-width: 768px) {
  .upload-tab {
    padding: 16px;
  }
  
  .upload-section h2 {
    font-size: 24px;
  }
  
  .header-actions {
    gap: 8px;
  }
  
  .header-button {
    padding: 8px 12px;
  }
  
  .header-button mat-icon {
    margin-right: 4px;
  }
  
  .footer-content {
    flex-direction: column;
    gap: 12px;
    text-align: center;
  }
  
  .footer-content p {
    font-size: 12px;
  }
  
  .stats-row {
    grid-template-columns: repeat(3, 1fr);
    gap: 8px;
  }
  
  .stat {
    padding: 12px 8px;
  }
  
  .stat-number {
    font-size: 20px;
  }
  
  .conversion-summary {
    padding: 16px;
  }
}

@media (max-width: 480px) {
  .app-title {
    font-size: 16px;
  }
  
  .header-actions {
    flex-direction: column;
    gap: 4px;
  }
  
  .upload-section h2 {
    font-size: 20px;
  }
  
  .section-description {
    font-size: 14px;
  }
  
  .stats-row {
    grid-template-columns: 1fr;
  }
}

/* Tab content animation */
.tab-content {
  animation: fadeIn 0.3s ease-in-out;
}

@keyframes fadeIn {
  from {
    opacity: 0;
    transform: translateY(10px);
  }
  to {
    opacity: 1;
    transform: translateY(0);
  }
}

/* Success/Error states */
::ng-deep .success-snackbar {
  background-color: #4caf50 !important;
  color: white !important;
}

::ng-deep .error-snackbar {
  background-color: #f44336 !important;
  color: white !important;
}

::ng-deep .info-snackbar {
  background-color: #2196f3 !important;
  color: white !important;
}'''

with open('app.component.css', 'w') as f:
    f.write(app_component_css)

print("✅ Main app component created:")
print("- app.component.ts")
print("- app.component.html") 
print("- app.component.css")

print("\n🎉 Frontend Angular code completed!")
print("✅ All frontend files created:")
print("  - Project files: package.json, angular.json")
print("  - Models: conversion-response.model.ts")
print("  - Services: svg-converter.service.ts")
print("  - Components: file-upload (TS/HTML/CSS), glb-viewer (TS/HTML/CSS)")
print("  - Main app: app.component (TS/HTML/CSS)")