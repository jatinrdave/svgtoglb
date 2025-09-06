# 2. glb-viewer.component.html
glb_viewer_component_html = '''<div class="viewer-container">
  <div class="viewer-header" *ngIf="showControls">
    <h3>3D Model Viewer</h3>
    <div class="viewer-actions">
      <button mat-icon-button (click)="resetView()" matTooltip="Reset View">
        <mat-icon>center_focus_strong</mat-icon>
      </button>
      <button mat-icon-button (click)="takeScreenshot()" matTooltip="Take Screenshot">
        <mat-icon>camera_alt</mat-icon>
      </button>
      <button mat-icon-button (click)="downloadModel()" matTooltip="Download GLB" 
              [disabled]="!conversionResponse?.glbData">
        <mat-icon>download</mat-icon>
      </button>
    </div>
  </div>

  <div class="viewer-main">
    <!-- 3D Viewport -->
    <div class="renderer-container" #rendererContainer>
      <!-- Loading overlay -->
      <div *ngIf="isLoading" class="loading-overlay">
        <mat-icon class="spinning">hourglass_empty</mat-icon>
        <p>Loading 3D model...</p>
      </div>

      <!-- Error overlay -->
      <div *ngIf="hasError" class="error-overlay">
        <mat-icon>error</mat-icon>
        <p>{{ errorMessage }}</p>
      </div>

      <!-- Empty state -->
      <div *ngIf="!conversionResponse && !isLoading && !hasError" class="empty-state">
        <mat-icon>view_in_ar</mat-icon>
        <p>Upload an SVG file to see the 3D preview</p>
      </div>
    </div>

    <!-- Controls Panel -->
    <div class="controls-panel" *ngIf="showControls && currentModel">
      <div class="control-section">
        <h4>Model Info</h4>
        <div class="model-stats">
          <div class="stat-item">
            <span class="stat-label">Vertices:</span>
            <span class="stat-value">{{ modelStats.vertices.toLocaleString() }}</span>
          </div>
          <div class="stat-item">
            <span class="stat-label">Triangles:</span>
            <span class="stat-value">{{ modelStats.triangles.toLocaleString() }}</span>
          </div>
          <div class="stat-item">
            <span class="stat-label">Dimensions:</span>
            <span class="stat-value">
              {{ modelStats.boundingBox.width }} × 
              {{ modelStats.boundingBox.height }} × 
              {{ modelStats.boundingBox.depth }}
            </span>
          </div>
        </div>
      </div>

      <div class="control-section">
        <h4>Display</h4>
        <div class="control-group">
          <mat-checkbox [(ngModel)]="showWireframe" (change)="onWireframeToggle()">
            Wireframe
          </mat-checkbox>
          
          <mat-checkbox [(ngModel)]="autoRotate">
            Auto Rotate
          </mat-checkbox>

          <div class="color-control">
            <label>Background:</label>
            <input type="color" [(ngModel)]="backgroundColor" (change)="onBackgroundColorChange()">
          </div>
        </div>
      </div>

      <div class="control-section">
        <h4>Lighting</h4>
        <div class="control-group">
          <div class="slider-control">
            <label>Ambient Light:</label>
            <mat-slider 
              [(value)]="ambientLightIntensity" 
              min="0" 
              max="2" 
              step="0.1"
              (input)="onAmbientLightChange()">
            </mat-slider>
            <span class="slider-value">{{ ambientLightIntensity.toFixed(1) }}</span>
          </div>

          <div class="slider-control">
            <label>Directional Light:</label>
            <mat-slider 
              [(value)]="directionalLightIntensity" 
              min="0" 
              max="3" 
              step="0.1"
              (input)="onDirectionalLightChange()">
            </mat-slider>
            <span class="slider-value">{{ directionalLightIntensity.toFixed(1) }}</span>
          </div>
        </div>
      </div>

      <div class="control-section" *ngIf="conversionResponse">
        <h4>Conversion Details</h4>
        <div class="conversion-info">
          <div class="info-item">
            <span class="info-label">File:</span>
            <span class="info-value">{{ conversionResponse.fileName }}</span>
          </div>
          <div class="info-item">
            <span class="info-label">Size:</span>
            <span class="info-value">{{ formatFileSize(conversionResponse.fileSize) }}</span>
          </div>
          <div class="info-item">
            <span class="info-label">Processing Time:</span>
            <span class="info-value">{{ conversionResponse.processingTimeMs }}ms</span>
          </div>
          <div class="info-item">
            <span class="info-label">Elements:</span>
            <span class="info-value">{{ conversionResponse.stats.elementsProcessed }}</span>
          </div>
        </div>
      </div>
    </div>
  </div>

  <!-- Mobile-friendly controls -->
  <div class="mobile-controls" *ngIf="showControls && currentModel">
    <button mat-fab color="primary" (click)="resetView()" class="mobile-fab">
      <mat-icon>center_focus_strong</mat-icon>
    </button>
  </div>
</div>'''

with open('glb-viewer.component.html', 'w') as f:
    f.write(glb_viewer_component_html)

# 3. glb-viewer.component.css
glb_viewer_component_css = '''.viewer-container {
  display: flex;
  flex-direction: column;
  height: 100%;
  background: #f5f5f5;
}

.viewer-header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 16px 20px;
  background: white;
  border-bottom: 1px solid #ddd;
  box-shadow: 0 1px 3px rgba(0,0,0,0.1);
}

.viewer-header h3 {
  margin: 0;
  color: #333;
  font-weight: 500;
}

.viewer-actions {
  display: flex;
  gap: 8px;
}

.viewer-main {
  flex: 1;
  display: flex;
  min-height: 0;
}

.renderer-container {
  flex: 1;
  position: relative;
  background: #f0f0f0;
  min-height: 500px;
}

.renderer-container canvas {
  display: block;
  outline: none;
}

.loading-overlay,
.error-overlay,
.empty-state {
  position: absolute;
  top: 0;
  left: 0;
  right: 0;
  bottom: 0;
  display: flex;
  flex-direction: column;
  justify-content: center;
  align-items: center;
  background: rgba(255, 255, 255, 0.9);
  z-index: 10;
}

.loading-overlay mat-icon,
.error-overlay mat-icon,
.empty-state mat-icon {
  font-size: 48px;
  width: 48px;
  height: 48px;
  margin-bottom: 16px;
}

.loading-overlay mat-icon {
  color: #2196f3;
}

.error-overlay mat-icon {
  color: #f44336;
}

.empty-state mat-icon {
  color: #666;
}

.loading-overlay p,
.error-overlay p,
.empty-state p {
  margin: 0;
  font-size: 16px;
  color: #666;
  text-align: center;
}

.controls-panel {
  width: 300px;
  background: white;
  border-left: 1px solid #ddd;
  overflow-y: auto;
  padding: 20px;
  box-shadow: -2px 0 5px rgba(0,0,0,0.1);
}

.control-section {
  margin-bottom: 24px;
  padding-bottom: 16px;
  border-bottom: 1px solid #eee;
}

.control-section:last-child {
  border-bottom: none;
  margin-bottom: 0;
}

.control-section h4 {
  margin: 0 0 12px 0;
  color: #333;
  font-size: 16px;
  font-weight: 500;
}

.control-group {
  display: flex;
  flex-direction: column;
  gap: 12px;
}

.model-stats {
  display: flex;
  flex-direction: column;
  gap: 8px;
}

.stat-item {
  display: flex;
  justify-content: space-between;
  align-items: center;
}

.stat-label,
.info-label {
  font-weight: 500;
  color: #666;
}

.stat-value,
.info-value {
  color: #333;
  font-family: 'Courier New', monospace;
  font-size: 14px;
}

.color-control {
  display: flex;
  justify-content: space-between;
  align-items: center;
}

.color-control label {
  font-size: 14px;
  color: #666;
}

.color-control input[type="color"] {
  width: 40px;
  height: 30px;
  border: 1px solid #ccc;
  border-radius: 4px;
  cursor: pointer;
}

.slider-control {
  display: flex;
  flex-direction: column;
  gap: 8px;
}

.slider-control label {
  font-size: 14px;
  color: #666;
  font-weight: 500;
}

.slider-control mat-slider {
  width: 100%;
}

.slider-value {
  font-family: 'Courier New', monospace;
  font-size: 12px;
  color: #666;
  text-align: right;
}

.conversion-info {
  display: flex;
  flex-direction: column;
  gap: 8px;
}

.info-item {
  display: flex;
  justify-content: space-between;
  align-items: center;
}

.mobile-controls {
  position: fixed;
  bottom: 20px;
  right: 20px;
  z-index: 100;
  display: none;
}

.mobile-fab {
  box-shadow: 0 4px 12px rgba(0,0,0,0.3);
}

.spinning {
  animation: spin 1s linear infinite;
}

@keyframes spin {
  0% { transform: rotate(0deg); }
  100% { transform: rotate(360deg); }
}

/* Responsive design */
@media (max-width: 768px) {
  .viewer-main {
    flex-direction: column;
  }
  
  .controls-panel {
    width: 100%;
    max-height: 200px;
    border-left: none;
    border-top: 1px solid #ddd;
    box-shadow: 0 -2px 5px rgba(0,0,0,0.1);
  }
  
  .mobile-controls {
    display: block;
  }
  
  .renderer-container {
    min-height: 400px;
  }
}

@media (max-width: 480px) {
  .viewer-header {
    padding: 12px 16px;
  }
  
  .viewer-header h3 {
    font-size: 18px;
  }
  
  .controls-panel {
    padding: 16px;
  }
  
  .renderer-container {
    min-height: 300px;
  }
  
  .control-section {
    margin-bottom: 16px;
    padding-bottom: 12px;
  }
}

/* Dark theme support */
@media (prefers-color-scheme: dark) {
  .viewer-container {
    background: #1e1e1e;
  }
  
  .viewer-header {
    background: #2d2d2d;
    border-bottom-color: #444;
  }
  
  .viewer-header h3 {
    color: #fff;
  }
  
  .controls-panel {
    background: #2d2d2d;
    border-left-color: #444;
  }
  
  .control-section {
    border-bottom-color: #444;
  }
  
  .control-section h4 {
    color: #fff;
  }
  
  .stat-label,
  .info-label {
    color: #ccc;
  }
  
  .stat-value,
  .info-value {
    color: #fff;
  }
  
  .loading-overlay,
  .error-overlay,
  .empty-state {
    background: rgba(45, 45, 45, 0.9);
  }
  
  .loading-overlay p,
  .error-overlay p,
  .empty-state p {
    color: #ccc;
  }
  
  .empty-state mat-icon {
    color: #888;
  }
}'''

with open('glb-viewer.component.css', 'w') as f:
    f.write(glb_viewer_component_css)

print("✅ GLB viewer component created:")
print("- glb-viewer.component.html")
print("- glb-viewer.component.css")