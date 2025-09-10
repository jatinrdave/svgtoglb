export interface ConversionResponse {
  success: boolean;
  errorMessage?: string;
  glbData?: string;
  fileName: string;
  fileSize: number;
  stats: ConversionStats;
  processingTimeMs: number;
  svgPreviewUrl?: string;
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
}