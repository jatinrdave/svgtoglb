import { Component, ElementRef, ViewChild, OnDestroy, Input, OnChanges, SimpleChanges } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatSliderModule } from '@angular/material/slider';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { FormsModule } from '@angular/forms';
import * as THREE from 'three';
import { GLTFLoader } from 'three/examples/jsm/loaders/GLTFLoader.js';
import { OrbitControls } from 'three/examples/jsm/controls/OrbitControls.js';
import { ConversionResponse } from '../../models/conversion-response.model';
import { SvgConverterService } from '../../services/svg-converter.service';

@Component({
  selector: 'app-glb-viewer',
  standalone: true,
  imports: [
    CommonModule,
    MatButtonModule,
    MatIconModule,
    MatSliderModule,
    MatCheckboxModule,
    FormsModule
  ],
  templateUrl: './glb-viewer.component.html',
  styleUrl: './glb-viewer.component.css'
})
export class GlbViewerComponent implements OnDestroy, OnChanges {
  @ViewChild('rendererContainer', { static: true }) rendererContainer!: ElementRef;
  @Input() conversionResponse: ConversionResponse | null = null;
  @Input() showControls: boolean = true;

  // Three.js objects
  private scene!: THREE.Scene;
  private camera!: THREE.PerspectiveCamera;
  private renderer!: THREE.WebGLRenderer;
  private controls!: OrbitControls;
  private loader!: GLTFLoader;
  private animationId!: number;

  // Model and lighting
  public currentModel: THREE.Group | null = null;
  private ambientLight!: THREE.AmbientLight;
  private directionalLight!: THREE.DirectionalLight;

  // Viewer controls
  showWireframe = false;
  ambientLightIntensity = 0.4;
  directionalLightIntensity = 0.8;
  autoRotate = false;
  backgroundColor = '#f0f0f0';

  // Model info
  modelStats = {
    vertices: 0,
    triangles: 0,
    boundingBox: { width: 0, height: 0, depth: 0 }
  };

  isLoading = false;
  hasError = false;
  errorMessage = '';

  constructor(private svgConverter: SvgConverterService) {}

  ngAfterViewInit(): void {
    this.initThreeJS();
    if (this.conversionResponse) {
      this.loadModel();
    }
  }

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['conversionResponse'] && !changes['conversionResponse'].firstChange) {
      if (this.conversionResponse) {
        this.loadModel();
      }
    }
  }

  ngOnDestroy(): void {
    if (this.animationId) {
      cancelAnimationFrame(this.animationId);
    }
    if (this.controls) {
      this.controls.dispose();
    }
    if (this.renderer) {
      this.renderer.dispose();
    }
  }

  private initThreeJS(): void {
    // Scene setup
    this.scene = new THREE.Scene();

    // Camera setup
    this.camera = new THREE.PerspectiveCamera(
      75,
      this.rendererContainer.nativeElement.clientWidth / this.rendererContainer.nativeElement.clientHeight,
      0.1,
      1000
    );
    this.camera.position.set(5, 5, 5);

    // Renderer setup
    this.renderer = new THREE.WebGLRenderer({ 
      antialias: true,
      alpha: true
    });
    this.renderer.setSize(
      this.rendererContainer.nativeElement.clientWidth,
      this.rendererContainer.nativeElement.clientHeight
    );
    this.renderer.shadowMap.enabled = true;
    this.renderer.shadowMap.type = THREE.PCFSoftShadowMap;
    this.renderer.setClearColor(new THREE.Color(this.backgroundColor));

    this.rendererContainer.nativeElement.appendChild(this.renderer.domElement);

    // Controls setup
    this.controls = new OrbitControls(this.camera, this.renderer.domElement);
    this.controls.enableDamping = true;
    this.controls.dampingFactor = 0.05;
    this.controls.enableZoom = true;
    this.controls.enableRotate = true;
    this.controls.enablePan = true;

    // Lighting setup
    this.setupLighting();

    // GLTF Loader
    this.loader = new GLTFLoader();

    // Start animation loop
    this.animate();

    // Handle window resize
    window.addEventListener('resize', this.onWindowResize.bind(this));
  }

  private setupLighting(): void {
    // Ambient light
    this.ambientLight = new THREE.AmbientLight(0x404040, this.ambientLightIntensity);
    this.scene.add(this.ambientLight);

    // Directional light
    this.directionalLight = new THREE.DirectionalLight(0xffffff, this.directionalLightIntensity);
    this.directionalLight.position.set(5, 5, 5);
    this.directionalLight.castShadow = true;
    this.directionalLight.shadow.mapSize.width = 2048;
    this.directionalLight.shadow.mapSize.height = 2048;
    this.scene.add(this.directionalLight);

    // Helper lights for better model visibility
    const light1 = new THREE.DirectionalLight(0xffffff, 0.3);
    light1.position.set(-5, 0, 5);
    this.scene.add(light1);

    const light2 = new THREE.DirectionalLight(0xffffff, 0.3);
    light2.position.set(5, 0, -5);
    this.scene.add(light2);
  }

  private loadModel(): void {
    if (!this.conversionResponse?.glbData) return;

    this.isLoading = true;
    this.hasError = false;

    try {
      // Convert base64 to blob URL
      const blob = this.svgConverter.base64ToBlob(this.conversionResponse.glbData);
      const url = URL.createObjectURL(blob);

      // Load the model
      this.loader.load(
        url,
        (gltf) => {
          this.onModelLoaded(gltf);
          URL.revokeObjectURL(url); // Clean up
        },
        (progress) => {
          // Handle loading progress if needed
        },
        (error) => {
          this.onModelError(error);
          URL.revokeObjectURL(url); // Clean up
        }
      );
    } catch (error) {
      this.onModelError(error);
    }
  }

  private onModelLoaded(gltf: any): void {
    this.isLoading = false;
    this.hasError = false;

    // Remove previous model
    if (this.currentModel) {
      this.scene.remove(this.currentModel);
    }

    // Add new model
    this.currentModel = gltf.scene;
    if (this.currentModel) {
      this.scene.add(this.currentModel);

      // Enable shadows
      this.currentModel.traverse((child) => {
        if ((child as THREE.Mesh).isMesh) {
          child.castShadow = true;
          child.receiveShadow = true;
        }
      });

      // Calculate model stats
      this.calculateModelStats();

      // Center and scale model
      this.centerAndScaleModel();

      // Update camera position for better viewing
      this.updateCameraPosition();

      console.log('Model loaded successfully');
    }
  }

  private onModelError(error: any): void {
    this.isLoading = false;
    this.hasError = true;
    this.errorMessage = 'Failed to load GLB model';
    console.error('GLB loading error:', error);
  }

  private calculateModelStats(): void {
    if (!this.currentModel) return;

    let vertexCount = 0;
    let triangleCount = 0;

    this.currentModel.traverse((child) => {
      if ((child as THREE.Mesh).isMesh) {
        const mesh = child as THREE.Mesh;
        if (mesh.geometry) {
          const positionAttribute = mesh.geometry.attributes['position'];
          if (positionAttribute) {
            vertexCount += positionAttribute.count;
          }
          if (mesh.geometry.index) {
            triangleCount += mesh.geometry.index.count / 3;
          }
        }
      }
    });

    // Calculate bounding box
    const box = new THREE.Box3().setFromObject(this.currentModel);
    const size = box.getSize(new THREE.Vector3());

    this.modelStats = {
      vertices: Math.floor(vertexCount),
      triangles: Math.floor(triangleCount),
      boundingBox: {
        width: Math.round(size.x * 100) / 100,
        height: Math.round(size.y * 100) / 100,
        depth: Math.round(size.z * 100) / 100
      }
    };
  }

  private centerAndScaleModel(): void {
    if (!this.currentModel) return;

    // Get bounding box
    const box = new THREE.Box3().setFromObject(this.currentModel);
    const center = box.getCenter(new THREE.Vector3());
    const size = box.getSize(new THREE.Vector3());

    // Center the model
    this.currentModel.position.sub(center);

    // Scale the model to fit in view (optional)
    const maxDimension = Math.max(size.x, size.y, size.z);
    if (maxDimension > 10) {
      const scale = 10 / maxDimension;
      this.currentModel.scale.multiplyScalar(scale);
    }
  }

  private updateCameraPosition(): void {
    if (!this.currentModel) return;

    const box = new THREE.Box3().setFromObject(this.currentModel);
    const size = box.getSize(new THREE.Vector3());
    const maxDimension = Math.max(size.x, size.y, size.z);

    // Position camera based on model size
    const distance = maxDimension * 2;
    this.camera.position.set(distance, distance, distance);
    this.camera.lookAt(0, 0, 0);
    this.controls.target.set(0, 0, 0);
    this.controls.update();
  }

  private animate(): void {
    this.animationId = requestAnimationFrame(() => this.animate());

    // Update controls
    this.controls.update();

    // Auto-rotate if enabled
    if (this.autoRotate && this.currentModel) {
      this.currentModel.rotation.y += 0.01;
    }

    // Render
    this.renderer.render(this.scene, this.camera);
  }

  private onWindowResize(): void {
    if (!this.renderer || !this.camera) return;

    const container = this.rendererContainer.nativeElement;
    const width = container.clientWidth;
    const height = container.clientHeight;

    this.camera.aspect = width / height;
    this.camera.updateProjectionMatrix();
    this.renderer.setSize(width, height);
  }

  // Control methods
  onWireframeToggle(): void {
    if (!this.currentModel) return;

    this.currentModel.traverse((child) => {
      if ((child as THREE.Mesh).isMesh) {
        const mesh = child as THREE.Mesh;
        if (Array.isArray(mesh.material)) {
          mesh.material.forEach(mat => (mat as THREE.MeshStandardMaterial).wireframe = this.showWireframe);
        } else {
          (mesh.material as THREE.MeshStandardMaterial).wireframe = this.showWireframe;
        }
      }
    });
  }

  onAmbientLightChange(): void {
    this.ambientLight.intensity = this.ambientLightIntensity;
  }

  onDirectionalLightChange(): void {
    this.directionalLight.intensity = this.directionalLightIntensity;
  }

  onBackgroundColorChange(): void {
    this.renderer.setClearColor(new THREE.Color(this.backgroundColor));
  }

  resetView(): void {
    if (this.currentModel) {
      this.updateCameraPosition();
    }
  }

  downloadModel(): void {
    if (this.conversionResponse?.glbData) {
      this.svgConverter.downloadGlbFile(
        this.conversionResponse.glbData,
        this.conversionResponse.fileName
      );
    }
  }

  takeScreenshot(): void {
    if (!this.renderer) return;

    // Render to get current frame
    this.renderer.render(this.scene, this.camera);

    // Get canvas data
    const canvas = this.renderer.domElement;
    const dataURL = canvas.toDataURL('image/png');

    // Create download link
    const link = document.createElement('a');
    link.download = 'model_screenshot.png';
    link.href = dataURL;
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
  }

  formatFileSize(bytes: number): string {
    if (bytes === 0) return '0 Bytes';

    const k = 1024;
    const sizes = ['Bytes', 'KB', 'MB', 'GB'];
    const i = Math.floor(Math.log(bytes) / Math.log(k));

    return parseFloat((bytes / Math.pow(k, i)).toFixed(2)) + ' ' + sizes[i];
  }
}