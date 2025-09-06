# Create Angular service and models

# 1. conversion-response.model.ts
conversion_response_model_content = '''export interface ConversionResponse {
  success: boolean;
  errorMessage?: string;
  glbData?: string;
  fileName: string;
  fileSize: number;
  stats: ConversionStats;
  processingTimeMs: number;
}

export interface ConversionStats {
  elementsProcessed: number;
  vertexCount: number;
  triangleCount: number;
  pathCommandsProcessed: number;
  boundingBox: BoundingBox;
}

export interface BoundingBox {
  minX: number;
  minY: number;
  minZ: number;
  maxX: number;
  maxY: number;
  maxZ: number;
  width: number;
  height: number;
  depth: number;
}

export interface ConversionRequest {
  svgContent: string;
  extrusionDepth: number;
  curveResolution: number;
  generateBackFaces: boolean;
  generateSideFaces: boolean;
  scale: number;
  materialColor?: string;
  fileName: string;
}

export interface SvgAnalysis {
  fileName: string;
  fileSize: number;
  dimensions: {
    width: number;
    height: number;
    hasViewBox: boolean;
    viewBox?: {
      x: number;
      y: number;
      width: number;
      height: number;
    };
  };
  elements: {
    total: number;
    byType: Array<{
      type: string;
      count: number;
    }>;
  };
}'''

with open('conversion-response.model.ts', 'w') as f:
    f.write(conversion_response_model_content)

# 2. svg-converter.service.ts
svg_converter_service_content = '''import { Injectable } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Observable, BehaviorSubject } from 'rxjs';
import { ConversionResponse, ConversionRequest, SvgAnalysis } from '../models/conversion-response.model';

@Injectable({
  providedIn: 'root'
})
export class SvgConverterService {
  private readonly baseUrl = 'https://localhost:7001/api/svgconverter'; // Update with your API URL
  
  // Progress tracking
  private conversionProgressSubject = new BehaviorSubject<number>(0);
  public conversionProgress$ = this.conversionProgressSubject.asObservable();
  
  private conversionStatusSubject = new BehaviorSubject<string>('Ready');
  public conversionStatus$ = this.conversionStatusSubject.asObservable();

  constructor(private http: HttpClient) {}

  /**
   * Convert SVG file to GLB format
   * @param file SVG file to convert
   * @param options Conversion options
   * @returns Observable of conversion response
   */
  convertSvgToGlb(file: File, options: ConversionOptions = {}): Observable<ConversionResponse> {
    this.updateProgress(0, 'Preparing conversion...');
    
    const formData = new FormData();
    formData.append('file', file);
    
    if (options.extrusionDepth !== undefined) {
      formData.append('extrusionDepth', options.extrusionDepth.toString());
    }
    
    if (options.curveResolution !== undefined) {
      formData.append('curveResolution', options.curveResolution.toString());
    }
    
    if (options.materialColor) {
      formData.append('materialColor', options.materialColor);
    }
    
    if (options.scale !== undefined) {
      formData.append('scale', options.scale.toString());
    }

    this.updateProgress(25, 'Uploading file...');

    return new Observable<ConversionResponse>(observer => {
      this.http.post<ConversionResponse>(`${this.baseUrl}/convert`, formData)
        .subscribe({
          next: (response) => {
            this.updateProgress(100, 'Conversion completed!');
            observer.next(response);
            observer.complete();
          },
          error: (error) => {
            this.updateProgress(0, 'Conversion failed');
            observer.error(error);
          }
        });
    });
  }

  /**
   * Convert SVG content (as string) to GLB format
   * @param request Conversion request with SVG content
   * @returns Observable of conversion response
   */
  convertSvgContentToGlb(request: ConversionRequest): Observable<ConversionResponse> {
    this.updateProgress(0, 'Starting conversion...');
    
    const headers = new HttpHeaders({
      'Content-Type': 'application/json'
    });

    this.updateProgress(50, 'Processing SVG...');

    return new Observable<ConversionResponse>(observer => {
      this.http.post<ConversionResponse>(`${this.baseUrl}/convert-content`, request, { headers })
        .subscribe({
          next: (response) => {
            this.updateProgress(100, 'Conversion completed!');
            observer.next(response);
            observer.complete();
          },
          error: (error) => {
            this.updateProgress(0, 'Conversion failed');
            observer.error(error);
          }
        });
    });
  }

  /**
   * Analyze SVG file without converting
   * @param file SVG file to analyze
   * @returns Observable of SVG analysis
   */
  analyzeSvgFile(file: File): Observable<SvgAnalysis> {
    const formData = new FormData();
    formData.append('file', file);

    return this.http.post<SvgAnalysis>(`${this.baseUrl}/analyze`, formData);
  }

  /**
   * Download GLB file from base64 data
   * @param glbData Base64 encoded GLB data
   * @param fileName File name for download
   */
  downloadGlbFile(glbData: string, fileName: string): void {
    try {
      // Convert base64 to blob
      const binaryString = atob(glbData);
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
    } catch (error) {
      console.error('Error downloading GLB file:', error);
      throw new Error('Failed to download GLB file');
    }
  }

  /**
   * Convert base64 GLB data to Blob for use in 3D viewer
   * @param glbData Base64 encoded GLB data
   * @returns Blob containing GLB data
   */
  base64ToBlob(glbData: string): Blob {
    const binaryString = atob(glbData);
    const bytes = new Uint8Array(binaryString.length);
    for (let i = 0; i < binaryString.length; i++) {
      bytes[i] = binaryString.charCodeAt(i);
    }
    return new Blob([bytes], { type: 'model/gltf-binary' });
  }

  /**
   * Validate SVG file
   * @param file File to validate
   * @returns Promise<boolean> indicating if file is valid SVG
   */
  async validateSvgFile(file: File): Promise<{ valid: boolean; error?: string }> {
    return new Promise((resolve) => {
      if (!file) {
        resolve({ valid: false, error: 'No file provided' });
        return;
      }

      if (file.size === 0) {
        resolve({ valid: false, error: 'File is empty' });
        return;
      }

      if (file.size > 10 * 1024 * 1024) { // 10MB limit
        resolve({ valid: false, error: 'File is too large (max 10MB)' });
        return;
      }

      const validTypes = ['image/svg+xml', 'text/xml', 'application/xml'];
      const validExtensions = ['.svg'];
      
      const hasValidType = validTypes.includes(file.type);
      const hasValidExtension = validExtensions.some(ext => 
        file.name.toLowerCase().endsWith(ext)
      );

      if (!hasValidType && !hasValidExtension) {
        resolve({ valid: false, error: 'File must be an SVG file' });
        return;
      }

      // Read file content to validate SVG format
      const reader = new FileReader();
      reader.onload = (e) => {
        const content = e.target?.result as string;
        if (content && content.includes('<svg')) {
          resolve({ valid: true });
        } else {
          resolve({ valid: false, error: 'File does not contain valid SVG content' });
        }
      };
      reader.onerror = () => {
        resolve({ valid: false, error: 'Failed to read file' });
      };
      reader.readAsText(file);
    });
  }

  private updateProgress(progress: number, status: string): void {
    this.conversionProgressSubject.next(progress);
    this.conversionStatusSubject.next(status);
  }

  /**
   * Reset progress and status
   */
  resetProgress(): void {
    this.updateProgress(0, 'Ready');
  }
}

export interface ConversionOptions {
  extrusionDepth?: number;
  curveResolution?: number;
  materialColor?: string;
  scale?: number;
}'''

with open('svg-converter.service.ts', 'w') as f:
    f.write(svg_converter_service_content)

print("✅ Angular service and models created:")
print("- conversion-response.model.ts")
print("- svg-converter.service.ts")