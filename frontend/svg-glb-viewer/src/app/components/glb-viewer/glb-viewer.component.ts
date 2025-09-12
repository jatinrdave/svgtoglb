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

interface HierarchyNode {
  id: string;
  name: string;
  type: string;
  visible: boolean;
  children: HierarchyNode[];
  object?: THREE.Object3D;
}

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
  
  // Hierarchy properties
  hierarchyNodes: HierarchyNode[] = [];
  showHierarchy = false;
  selectedNode: HierarchyNode | null = null;
  showMeshDetails = false;
  
  // Drag functionality for panels
  isDragging = false;
  private dragOffset = { x: 0, y: 0 };
  private draggingPanel: 'hierarchy' | 'meshDetails' | null = null;
  hierarchyPanelPosition = { x: window.innerWidth - 370, y: 60 }; // Top-right corner
  meshDetailsPanelPosition = { x: window.innerWidth - 690, y: 60 }; // Left of hierarchy panel
  
  // SVG Preview properties
  showSvgPreview = true;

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
  
  // Model scaling and positioning controls
  modelScale = 1.0;
  modelPosition = { x: 0, y: 0, z: 0 };
  modelRotation = { x: 0, y: 0, z: 0 };
  
  // Stable scaling system - store original bounding box
  private originalBoundingBox: THREE.Box3 | null = null;
  private originalScale = 1.0;
  private isInitialScaleSet = false;
  
  // Math reference for template
  Math = Math;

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
    this.initializePanelPositions();
    if (this.conversionResponse) {
      // Defer model loading to avoid change detection errors
      setTimeout(() => {
      this.loadModel();
      }, 0);
    }
  }

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['conversionResponse'] && !changes['conversionResponse'].firstChange) {
      if (this.conversionResponse) {
        // Defer model loading to avoid change detection errors
        setTimeout(() => {
        this.loadModel();
        }, 0);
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
    
    // Debug renderer setup
    console.log('=== RENDERER SETUP DEBUG ===');
    console.log('Renderer initialized:', !!this.renderer);
    console.log('Renderer domElement:', this.renderer.domElement);
    console.log('Container element:', this.rendererContainer.nativeElement);
    console.log('Container size:', {
      width: this.rendererContainer.nativeElement.clientWidth,
      height: this.rendererContainer.nativeElement.clientHeight
    });
    console.log('============================');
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
    if (!this.conversionResponse?.glbData) {
      console.log('No GLB data available');
      return;
    }

    this.isLoading = true;
    this.hasError = false;
    console.log('Starting GLB model loading...');

    try {
      // Convert base64 to blob URL
      const blob = this.svgConverter.base64ToBlob(this.conversionResponse.glbData);
      const url = URL.createObjectURL(blob);
      console.log('Created blob URL:', url);
      console.log('Blob size:', blob.size, 'bytes');

      // Load the model
      this.loader.load(
        url,
        (gltf) => {
          console.log('GLB loaded successfully:', gltf);
          this.onModelLoaded(gltf);
          URL.revokeObjectURL(url); // Clean up
        },
        (progress) => {
          console.log('Loading progress:', (progress.loaded / progress.total * 100) + '%');
        },
        (error) => {
          console.error('GLB loading error:', error);
          this.onModelError(error);
          URL.revokeObjectURL(url); // Clean up
        }
      );
    } catch (error) {
      console.error('Error creating blob or loading model:', error);
      this.onModelError(error);
    }
  }

  private onModelLoaded(gltf: any): void {
    this.isLoading = false;
    this.hasError = false;
    console.log('Processing loaded GLB model...');

    // Remove previous model
    if (this.currentModel) {
      this.scene.remove(this.currentModel);
      this.currentModel = null;
    }

    console.log('=== GLTF SCENE INSPECTION ===');
    console.log('GLTF scene loaded:', gltf.scene);
    console.log('GLTF scene children count:', gltf.scene.children.length);
    console.log('GLTF scene visible:', gltf.scene.visible);
    console.log('GLTF scene position:', gltf.scene.position);
    console.log('GLTF scene scale:', gltf.scene.scale);
    
    gltf.scene.traverse((child: any) => {
      console.log(`  Child: ${child.name || child.type}, Visible: ${child.visible}, Position: ${child.position.toArray()}, Scale: ${child.scale.toArray()}`);
      if ((child as THREE.Mesh).isMesh) {
        const mesh = child as THREE.Mesh;
        console.log(`    Mesh Geometry: ${mesh.geometry?.type}, Vertices: ${mesh.geometry?.attributes?.['position']?.count || 0}`);
        if (mesh.material) {
          if (Array.isArray(mesh.material)) {
            mesh.material.forEach((mat: any, index: number) => console.log(`    Material ${index}: ${mat.name || mat.type}, Visible: ${mat.visible}, Opacity: ${mat.opacity}`));
          } else {
            console.log(`    Material: ${mesh.material.name || mesh.material.type}, Visible: ${mesh.material.visible}, Opacity: ${mesh.material.opacity}`);
          }
        }
      }
    });

    // Calculate bounding box of the GLTF scene BEFORE wrapping
    const gltfBox = new THREE.Box3().setFromObject(gltf.scene);
    const gltfCenter = gltfBox.getCenter(new THREE.Vector3());
    const gltfSize = gltfBox.getSize(new THREE.Vector3());
    
    console.log('GLTF scene bounding box:', { center: gltfCenter, size: gltfSize });
    
    // Position the GLTF scene so it's centered at origin
    gltf.scene.position.set(-gltfCenter.x, -gltfCenter.y, -gltfCenter.z);
    console.log('GLTF scene positioned at:', gltf.scene.position);
    
    // Wrap the GLTF scene in a new Group to avoid transform conflicts
    this.currentModel = new THREE.Group();
    this.currentModel.add(gltf.scene);
    
    if (this.currentModel) {
      console.log('Adding wrapped model to scene...');
      this.scene.add(this.currentModel);

      // Now the wrapped model should be centered
      const finalBox = new THREE.Box3().setFromObject(this.currentModel);
      const finalCenter = finalBox.getCenter(new THREE.Vector3());
      console.log('Final model center:', finalCenter);

      // Enable shadows and ensure materials are visible
      this.currentModel.traverse((child) => {
        if ((child as THREE.Mesh).isMesh) {
          const mesh = child as THREE.Mesh;
          mesh.castShadow = true;
          mesh.receiveShadow = true;
          
          // Preserve material properties from GLB file
          if (mesh.material) {
            if (Array.isArray(mesh.material)) {
              mesh.material.forEach((mat: THREE.Material) => {
                if (mat instanceof THREE.MeshStandardMaterial) {
                  // Only update if material needs it, preserve transparency for glass
                  mat.needsUpdate = true;
                }
              });
            } else if (mesh.material instanceof THREE.MeshStandardMaterial) {
              // Only update if material needs it, preserve transparency for glass
              mesh.material.needsUpdate = true;
            }
          }
        }
      });

      // Calculate model stats
      this.calculateModelStats();

      // Center and scale model
      this.centerAndScaleModel();

      // Update camera position for better viewing
      this.updateCameraPosition();

      console.log('Model loaded and processed successfully');
      console.log('Model stats:', this.modelStats);
      
      // Build hierarchy for the loaded model
      this.buildHierarchy();
      
      // Debug scene contents
      this.debugScene();
      
      // Force initial render after a short delay
      setTimeout(() => {
        this.renderer.render(this.scene, this.camera);
        console.log('Forced render completed');
        
        // Additional debugging
        if (this.currentModel) {
          console.log('Model final state:', {
            visible: this.currentModel.visible,
            position: this.currentModel.position,
            scale: this.currentModel.scale,
            children: this.currentModel.children.length
          });
        }
      }, 100);
    } else {
      console.error('No scene found in GLB file');
      this.hasError = true;
      this.errorMessage = 'No 3D model found in GLB file';
    }
  }

  private onModelError(error: any): void {
    this.isLoading = false;
    this.hasError = true;
    this.errorMessage = 'Failed to load GLB model';
    console.error('GLB loading error:', error);
  }

  private debugScene(): void {
    console.log('=== SCENE DEBUG INFO ===');
    console.log('Scene children count:', this.scene.children.length);
    console.log('Scene children:', this.scene.children);
    console.log('Camera position:', this.camera.position);
    console.log('Camera target:', this.controls.target);
    console.log('Renderer size:', this.renderer.getSize(new THREE.Vector2()));
    console.log('Current model visible:', this.currentModel?.visible);
    console.log('Current model position:', this.currentModel?.position);
    console.log('Current model scale:', this.currentModel?.scale);
    
    // Debug model geometry and materials
    if (this.currentModel) {
      console.log('=== MODEL GEOMETRY DEBUG ===');
      this.currentModel.traverse((child) => {
        if ((child as THREE.Mesh).isMesh) {
          const mesh = child as THREE.Mesh;
          console.log('Mesh found:', {
            name: mesh.name,
            visible: mesh.visible,
            position: mesh.position,
            scale: mesh.scale,
            geometry: mesh.geometry,
            material: mesh.material,
            hasGeometry: !!mesh.geometry,
            hasMaterial: !!mesh.material,
            geometryVertices: mesh.geometry?.attributes?.['position']?.count || 0
          });
        }
      });
    }
    
    // Debug renderer
    console.log('=== RENDERER DEBUG ===');
    console.log('Renderer domElement:', this.renderer.domElement);
    console.log('Renderer domElement visible:', this.renderer.domElement.style.display);
    console.log('Renderer domElement size:', {
      width: this.renderer.domElement.width,
      height: this.renderer.domElement.height,
      clientWidth: this.renderer.domElement.clientWidth,
      clientHeight: this.renderer.domElement.clientHeight
    });
    console.log('========================');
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

    console.log('Centering and scaling model...');

    // Get bounding box of ALL geometry (including hidden meshes)
    const box = this.getStableBoundingBox();
    const size = box.getSize(new THREE.Vector3());
    const center = box.getCenter(new THREE.Vector3());

    console.log('Stable model bounding box:', { center, size });

    // Calculate optimal scale based on model dimensions
    const maxDimension = Math.max(size.x, size.y, size.z);
    const minDimension = Math.min(size.x, size.y, size.z);
    const avgDimension = (size.x + size.y + size.z) / 3;
    
    console.log('Model dimensions:', { max: maxDimension, min: minDimension, avg: avgDimension });
    
    if (maxDimension > 0) {
      // Dynamic target size based on model characteristics
      let targetSize: number;
      
      // For very small models, use larger target size
      if (maxDimension < 10) {
        targetSize = 15; // Small models get bigger display
      } else if (maxDimension < 100) {
        targetSize = 12; // Medium models get moderate display
      } else if (maxDimension < 1000) {
        targetSize = 8;  // Large models get smaller display
      } else {
        targetSize = 5;  // Very large models get minimal display
      }
      
      // Calculate scale factor
      const scale = targetSize / maxDimension;
      this.modelScale = scale;
      this.originalScale = scale;
      
      // Store the original bounding box for stable scaling
      this.originalBoundingBox = box.clone();
      this.isInitialScaleSet = true;
      
      // Apply initial scale
      this.currentModel.scale.setScalar(scale);
      console.log('Applied initial scale:', scale, 'target size:', targetSize);
      
      // Center the model at origin
      this.currentModel.position.set(-center.x * scale, -center.y * scale, -center.z * scale);
      console.log('Centered model at:', this.currentModel.position);
    }

    // Reset rotation to default
    this.currentModel.rotation.set(0, 0, 0);
    this.modelRotation = { x: 0, y: 0, z: 0 };
    this.modelPosition = { x: 0, y: 0, z: 0 };

    // Ensure model is visible and force update
    this.currentModel.visible = true;
    this.currentModel.updateMatrixWorld(true);
    
    console.log('Final model position:', this.currentModel.position);
    console.log('Final model scale:', this.currentModel.scale);
    
    // Force render after positioning
    setTimeout(() => {
      this.renderer.render(this.scene, this.camera);
    }, 50);
  }

  private updateCameraPosition(): void {
    if (!this.currentModel) return;

    console.log('Updating camera position...');

    // Get the bounding box of the scaled model
    const box = new THREE.Box3().setFromObject(this.currentModel);
    const size = box.getSize(new THREE.Vector3());
    const center = box.getCenter(new THREE.Vector3());

    // Calculate optimal camera distance based on model size
    const maxDimension = Math.max(size.x, size.y, size.z);
    const minDimension = Math.min(size.x, size.y, size.z);
    
    console.log('Model size for camera positioning:', size);
    console.log('Model center:', center);
    
    // Dynamic camera distance based on model characteristics
    let distance: number;
    
    if (maxDimension < 5) {
      distance = maxDimension * 4; // Small models need closer camera
    } else if (maxDimension < 20) {
      distance = maxDimension * 3; // Medium models use standard distance
    } else {
      distance = maxDimension * 2.5; // Large models need farther camera
    }
    
    // Ensure minimum distance for very small models
    distance = Math.max(distance, 10);

    // Position camera closer to the model center for better initial view
    this.camera.position.set(center.x + distance * 0.5, center.y + distance * 0.3, center.z + distance * 0.7);
    this.camera.lookAt(center);

    // Update controls target and limits - Allow much closer zoom
    this.controls.target.copy(center);
    this.controls.minDistance = distance * 0.1; // Allow much closer zoom
    this.controls.maxDistance = distance * 10; // Allow further zoom out
    this.controls.update();

    console.log('Camera positioned at:', this.camera.position);
    console.log('Camera looking at:', center);
    console.log('Camera distance:', distance);
    console.log('Camera limits:', { min: this.controls.minDistance, max: this.controls.maxDistance });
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
    
    // Also handle panel positioning on window resize
    this.onWindowResizeForPanels();
  }

  // Control methods
  onWireframeToggle(event: any): void {
    this.showWireframe = event.checked;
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

  onAutoRotateToggle(event: any): void {
    this.autoRotate = event.checked;
    if (this.controls) {
      this.controls.autoRotate = this.autoRotate;
    }
  }

  onAmbientLightChange(event: any): void {
    this.ambientLightIntensity = event.value;
    this.ambientLight.intensity = this.ambientLightIntensity;
  }

  onDirectionalLightChange(event: any): void {
    this.directionalLightIntensity = event.value;
    this.directionalLight.intensity = this.directionalLightIntensity;
  }

  onBackgroundColorChange(event: any): void {
    this.backgroundColor = event.target.value;
    this.renderer.setClearColor(new THREE.Color(this.backgroundColor));
  }

  debugRenderer(): void {
    console.log('=== COMPREHENSIVE RENDERER DEBUG ===');
    console.log('Renderer exists:', !!this.renderer);
    console.log('Scene exists:', !!this.scene);
    console.log('Camera exists:', !!this.camera);
    console.log('Controls exist:', !!this.controls);
    
    if (this.renderer) {
      console.log('Renderer domElement:', this.renderer.domElement);
      console.log('Canvas visible:', this.renderer.domElement.style.display !== 'none');
      console.log('Canvas size:', {
        width: this.renderer.domElement.width,
        height: this.renderer.domElement.height,
        clientWidth: this.renderer.domElement.clientWidth,
        clientHeight: this.renderer.domElement.clientHeight,
        offsetWidth: this.renderer.domElement.offsetWidth,
        offsetHeight: this.renderer.domElement.offsetHeight
      });
      console.log('Canvas style:', {
        display: this.renderer.domElement.style.display,
        visibility: this.renderer.domElement.style.visibility,
        opacity: this.renderer.domElement.style.opacity,
        position: this.renderer.domElement.style.position
      });
    }
    
    if (this.scene) {
      console.log('Scene children:', this.scene.children.length);
      console.log('Scene children details:', this.scene.children.map(child => ({
        name: child.name,
        type: child.type,
        visible: child.visible
      })));
    }
    
    if (this.camera) {
      console.log('Camera position:', this.camera.position);
      console.log('Camera rotation:', this.camera.rotation);
      console.log('Camera near/far:', this.camera.near, this.camera.far);
      console.log('Camera fov:', this.camera.fov);
    }
    
    console.log('=====================================');
  }

  addBoundingBox(): void {
    console.log('=== ADDING BOUNDING BOX HELPER ===');
    
    if (!this.currentModel) {
      console.log('No model to add bounding box to');
      return;
    }
    
    // Remove existing bounding box if any
    const existingBox = this.scene.getObjectByName('boundingBoxHelper');
    if (existingBox) {
      this.scene.remove(existingBox);
    }
    
    // Add bounding box helper for visible geometry only
    const visibleBoxHelper = this.createVisibleGeometryBoundingBox();
    if (visibleBoxHelper) {
      visibleBoxHelper.name = 'boundingBoxHelper';
      this.scene.add(visibleBoxHelper);
      
      // Focus camera on visible geometry
      this.focusOnVisibleGeometry();
    } else {
      // Fallback to full model bounding box if no visible geometry
      const boxHelper = new THREE.BoxHelper(this.currentModel, 0xffff00);
      boxHelper.name = 'boundingBoxHelper';
      this.scene.add(boxHelper);
    }
    
    // Force render
    this.renderer.render(this.scene, this.camera);
    
    console.log('Bounding box helper added for visible geometry');
    console.log('Scene children count:', this.scene.children.length);
  }

  addTestCube(): void {
    console.log('=== ADDING TEST CUBE ===');
    
    // Remove existing test cube if any
    const existingCube = this.scene.getObjectByName('testCube');
    if (existingCube) {
      this.scene.remove(existingCube);
    }
    
    // Create a simple test cube
    const geometry = new THREE.BoxGeometry(1, 1, 1);
    const material = new THREE.MeshStandardMaterial({ color: 0xff0000 });
    const cube = new THREE.Mesh(geometry, material);
    cube.name = 'testCube';
    cube.position.set(0, 0, 0);
    
    this.scene.add(cube);
    
    // Position camera to see the cube
    this.camera.position.set(3, 3, 3);
    this.camera.lookAt(0, 0, 0);
    this.controls.target.set(0, 0, 0);
    this.controls.update();
    
    // Force render
    this.renderer.render(this.scene, this.camera);
    
    console.log('Test cube added and rendered');
    console.log('Scene children count:', this.scene.children.length);
  }

  forceDisplayModel(): void {
    console.log('=== FORCE DISPLAY MODEL ===');
    
    if (!this.currentModel) {
      console.log('No model to display');
      return;
    }

    // Force model visibility
    this.currentModel.visible = true;
    this.currentModel.traverse((child) => {
      child.visible = true;
      if ((child as THREE.Mesh).isMesh) {
        const mesh = child as THREE.Mesh;
        mesh.visible = true;
        if (mesh.material) {
          if (Array.isArray(mesh.material)) {
            mesh.material.forEach(mat => {
              mat.visible = true;
              // Preserve original transparency settings
            });
          } else {
            mesh.material.visible = true;
            // Preserve original transparency settings
          }
        }
      }
    });

    // Force update matrices
    this.currentModel.updateMatrixWorld(true);
    
    // Reset camera and controls
    this.updateCameraPosition();
    this.controls.update();
    
    // Force multiple renders
    for (let i = 0; i < 3; i++) {
      setTimeout(() => {
        this.renderer.render(this.scene, this.camera);
        console.log(`Force render ${i + 1} completed`);
      }, i * 50);
    }

    console.log('Force display completed');
    this.debugScene();
  }

  resetView(): void {
    if (this.currentModel) {
      // Reset model position and scale
      this.currentModel.position.set(0, 0, 0);
      this.currentModel.rotation.set(0, 0, 0);
      this.currentModel.scale.setScalar(1);

      // Re-center and scale the model
      this.centerAndScaleModel();

      // Reset camera
      this.updateCameraPosition();
      
      // Force a render to ensure the model is visible
      this.renderer.render(this.scene, this.camera);
      
      console.log('View reset complete');
    }
  }

  zoomIn(): void {
    if (!this.camera || !this.controls) return;
    
    // Move camera closer to the target
    const direction = new THREE.Vector3();
    this.camera.getWorldDirection(direction);
    direction.negate(); // Reverse direction to move towards target
    
    const zoomDistance = 0.5; // Zoom in by this amount
    this.camera.position.add(direction.multiplyScalar(zoomDistance));
    
    // Ensure we don't go below minimum distance
    const distance = this.camera.position.distanceTo(this.controls.target);
    if (distance < this.controls.minDistance) {
      this.camera.position.copy(this.controls.target.clone().add(direction.multiplyScalar(this.controls.minDistance)));
    }
    
    this.controls.update();
    console.log('Zoomed in, distance:', distance);
  }

  zoomOut(): void {
    if (!this.camera || !this.controls) return;
    
    // Move camera away from the target
    const direction = new THREE.Vector3();
    this.camera.getWorldDirection(direction);
    direction.negate(); // Reverse direction to move away from target
    
    const zoomDistance = 0.5; // Zoom out by this amount
    this.camera.position.add(direction.multiplyScalar(zoomDistance));
    
    // Ensure we don't go above maximum distance
    const distance = this.camera.position.distanceTo(this.controls.target);
    if (distance > this.controls.maxDistance) {
      this.camera.position.copy(this.controls.target.clone().add(direction.multiplyScalar(this.controls.maxDistance)));
    }
    
    this.controls.update();
    console.log('Zoomed out, distance:', distance);
  }

  // Generic model manipulation methods
  setModelScale(scale: number): void {
    if (!this.currentModel) return;
    
    // Clamp scale to reasonable limits
    scale = Math.max(0.1, Math.min(scale, 10));
    
    this.modelScale = scale;
    this.currentModel.scale.setScalar(scale);
    this.currentModel.updateMatrixWorld(true);
    
    // Update the original scale for stable scaling
    if (this.isInitialScaleSet) {
      this.originalScale = scale;
    }
    
    console.log('Model scale set to:', scale);
  }

  setModelPosition(x: number, y: number, z: number): void {
    if (!this.currentModel) return;
    
    this.modelPosition = { x, y, z };
    this.currentModel.position.set(x, y, z);
    this.currentModel.updateMatrixWorld(true);
    
    console.log('Model position set to:', { x, y, z });
  }

  setModelRotation(x: number, y: number, z: number): void {
    if (!this.currentModel) return;
    
    this.modelRotation = { x, y, z };
    this.currentModel.rotation.set(x, y, z);
    this.currentModel.updateMatrixWorld(true);
    
    console.log('Model rotation set to:', { x, y, z });
  }

  // Generic method to apply orientation correction
  applyOrientationCorrection(): void {
    if (!this.currentModel) return;
    
    console.log('Applying orientation correction...');
    
    // Apply 180-degree rotation around Y-axis to fix orientation
    this.currentModel.rotation.y += Math.PI;
    this.modelRotation.y += Math.PI;
    
    this.currentModel.updateMatrixWorld(true);
    
    console.log('Orientation correction applied');
  }

  // Get stable bounding box that includes ALL geometry (visible and hidden)
  private getStableBoundingBox(): THREE.Box3 {
    if (!this.currentModel) return new THREE.Box3();

    const box = new THREE.Box3();
    
    // Traverse all children and include their geometry regardless of visibility
    this.currentModel.traverse((child) => {
      if ((child as THREE.Mesh).isMesh) {
        const mesh = child as THREE.Mesh;
        if (mesh.geometry) {
          // Temporarily make mesh visible to get accurate bounding box
          const wasVisible = mesh.visible;
          mesh.visible = true;
          
          // Get geometry bounding box
          const geometryBox = new THREE.Box3().setFromObject(mesh);
          box.union(geometryBox);
          
          // Restore original visibility
          mesh.visible = wasVisible;
        }
      }
    });

    return box;
  }

  // Update model scale when mesh visibility changes
  private updateModelScaleOnVisibilityChange(): void {
    if (!this.currentModel || !this.isInitialScaleSet || !this.originalBoundingBox) return;

    // Maintain the original scale regardless of visible geometry
    const currentScale = this.currentModel.scale.x;
    const targetScale = this.originalScale;
    
    if (Math.abs(currentScale - targetScale) > 0.001) {
      this.currentModel.scale.setScalar(targetScale);
      this.modelScale = targetScale;
      this.currentModel.updateMatrixWorld(true);
      
      console.log('Restored stable scale:', targetScale);
    }
  }

  // Create bounding box helper for visible geometry only
  private createVisibleGeometryBoundingBox(): THREE.BoxHelper | null {
    if (!this.currentModel) return null;

    // Create a temporary group containing only visible meshes
    const visibleGroup = new THREE.Group();
    let hasVisibleGeometry = false;

    this.currentModel.traverse((child) => {
      if ((child as THREE.Mesh).isMesh && child.visible) {
        // Clone the visible mesh to the temporary group
        const clonedMesh = child.clone();
        clonedMesh.position.copy(child.position);
        clonedMesh.rotation.copy(child.rotation);
        clonedMesh.scale.copy(child.scale);
        visibleGroup.add(clonedMesh);
        hasVisibleGeometry = true;
      }
    });

    if (!hasVisibleGeometry) {
      return null;
    }

    // Create bounding box helper for the visible geometry
    const boxHelper = new THREE.BoxHelper(visibleGroup, 0x00ff00); // Green color for visible geometry
    return boxHelper;
  }

  // Focus camera on visible geometry
  focusOnVisibleGeometry(): void {
    if (!this.currentModel) return;

    // Calculate bounding box of visible geometry
    const visibleBox = new THREE.Box3();
    let hasVisibleGeometry = false;

    this.currentModel.traverse((child) => {
      if ((child as THREE.Mesh).isMesh && child.visible) {
        const childBox = new THREE.Box3().setFromObject(child);
        visibleBox.union(childBox);
        hasVisibleGeometry = true;
      }
    });

    if (!hasVisibleGeometry) {
      console.log('No visible geometry to focus on');
      return;
    }

    const size = visibleBox.getSize(new THREE.Vector3());
    const center = visibleBox.getCenter(new THREE.Vector3());

    console.log('Focusing on visible geometry:', { center, size });

    // Calculate optimal camera distance for visible geometry
    const maxDimension = Math.max(size.x, size.y, size.z);
    let distance: number;

    if (maxDimension < 5) {
      distance = maxDimension * 6; // Closer for small visible geometry
    } else if (maxDimension < 20) {
      distance = maxDimension * 4; // Standard distance
    } else {
      distance = maxDimension * 3; // Farther for large visible geometry
    }

    // Ensure minimum distance
    distance = Math.max(distance, 5);

    // Position camera closer to the visible geometry center
    this.camera.position.set(
      center.x + distance * 0.5,
      center.y + distance * 0.3,
      center.z + distance * 0.7
    );
    this.camera.lookAt(center);

    // Update controls target and limits - Allow much closer zoom
    this.controls.target.copy(center);
    this.controls.minDistance = distance * 0.05; // Allow very close zoom
    this.controls.maxDistance = distance * 10; // Allow further zoom out
    this.controls.update();

    console.log('Camera focused on visible geometry at:', this.camera.position);
    console.log('Looking at:', center);
    console.log('Distance:', distance);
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

  // Hierarchy methods
  buildHierarchy(): void {
    this.hierarchyNodes = [];
    if (this.currentModel) {
      this.hierarchyNodes = this.buildNodeHierarchy(this.currentModel, 'root');
    }
  }

  private buildNodeHierarchy(object: THREE.Object3D, parentId: string): HierarchyNode[] {
    const nodes: HierarchyNode[] = [];
    
    object.children.forEach((child, index) => {
      const nodeId = `${parentId}_${index}`;
      const node: HierarchyNode = {
        id: nodeId,
        name: child.name || child.type,
        type: child.type,
        visible: child.visible,
        children: this.buildNodeHierarchy(child, nodeId),
        object: child
      };
      nodes.push(node);
    });
    
    return nodes;
  }

  toggleHierarchy(): void {
    this.showHierarchy = !this.showHierarchy;
    if (this.showHierarchy && this.hierarchyNodes.length === 0) {
      this.buildHierarchy();
    }
  }

  toggleNodeVisibility(node: HierarchyNode, event?: Event): void {
    if (event) {
      event.stopPropagation(); // Prevent triggering node selection
    }
    
    if (node.object) {
      node.object.visible = !node.object.visible;
      node.visible = node.object.visible;
      
      // Update children visibility
      this.updateChildrenVisibility(node);
      
      // Maintain stable scale when visibility changes
      this.updateModelScaleOnVisibilityChange();
      
      // Force render
      this.renderer.render(this.scene, this.camera);
    }
  }

  selectNode(node: HierarchyNode): void {
    this.selectedNode = node;
    this.showMeshDetails = true;
    
    // Highlight the selected mesh in the 3D view
    this.highlightSelectedMesh(node);
    
    console.log('Selected node:', node.name, node);
  }

  closeMeshDetails(): void {
    this.showMeshDetails = false;
    this.selectedNode = null;
    
    // Remove highlight from 3D view
    this.removeMeshHighlight();
  }

  toggleSvgPreview(): void {
    this.showSvgPreview = !this.showSvgPreview;
  }

  private highlightSelectedMesh(node: HierarchyNode): void {
    // Remove existing highlight
    this.removeMeshHighlight();
    
    if (node.object && (node.object as THREE.Mesh).isMesh) {
      const mesh = node.object as THREE.Mesh;
      
      // Store original material
      (mesh as any).originalMaterial = mesh.material;
      
      // Create highlight material
      const highlightMaterial = new THREE.MeshBasicMaterial({
        color: 0x00ff00,
        transparent: true,
        opacity: 0.3,
        wireframe: false
      });
      
      mesh.material = highlightMaterial;
      mesh.renderOrder = 1000; // Render on top
      
      console.log('Highlighted mesh:', node.name);
    }
  }

  private removeMeshHighlight(): void {
    if (this.currentModel) {
      this.currentModel.traverse((child) => {
        if ((child as THREE.Mesh).isMesh && (child as any).originalMaterial) {
          (child as THREE.Mesh).material = (child as any).originalMaterial;
          child.renderOrder = 0;
          delete (child as any).originalMaterial;
        }
      });
    }
  }

  // Helper methods for template
  getMeshGeometry(selectedNode: HierarchyNode | null): any {
    if (!selectedNode?.object) return null;
    return (selectedNode.object as any).geometry;
  }

  getMeshMaterial(selectedNode: HierarchyNode | null): any {
    if (!selectedNode?.object) return null;
    return (selectedNode.object as any).material;
  }

  getVertexCount(geometry: any): number {
    if (!geometry?.attributes?.position) return 0;
    return geometry.attributes.position.count;
  }

  getFaceCount(geometry: any): number {
    if (!geometry) return 0;
    const indexCount = geometry.index?.count || geometry.attributes?.position?.count || 0;
    return Math.floor(indexCount / 3);
  }

  getMaterialColor(material: any): string {
    if (!material?.color) return '#000000';
    return '#' + material.color.getHexString();
  }

  private updateChildrenVisibility(node: HierarchyNode): void {
    node.children.forEach(child => {
      if (child.object) {
        child.object.visible = node.visible;
        child.visible = node.visible;
        this.updateChildrenVisibility(child);
      }
    });
  }

  formatFileSize(bytes: number): string {
    if (bytes === 0) return '0 Bytes';

    const k = 1024;
    const sizes = ['Bytes', 'KB', 'MB', 'GB'];
    const i = Math.floor(Math.log(bytes) / Math.log(k));

    return parseFloat((bytes / Math.pow(k, i)).toFixed(2)) + ' ' + sizes[i];
  }

  // Initialize panel positions based on screen size
  private initializePanelPositions(): void {
    const screenWidth = window.innerWidth;
    const screenHeight = window.innerHeight;
    
    // Hierarchy panel: top-right corner with some margin
    this.hierarchyPanelPosition = { 
      x: Math.max(20, screenWidth - 370), 
      y: 60 
    };
    
    // Mesh Details panel: left of hierarchy panel with gap
    this.meshDetailsPanelPosition = { 
      x: Math.max(20, screenWidth - 690), 
      y: 60 
    };
  }

  // Handle window resize to maintain panel positions
  private onWindowResizeForPanels(): void {
    const screenWidth = window.innerWidth;
    
    // Ensure panels stay within bounds
    if (this.hierarchyPanelPosition.x > screenWidth - 350) {
      this.hierarchyPanelPosition.x = Math.max(20, screenWidth - 370);
    }
    
    if (this.meshDetailsPanelPosition.x > screenWidth - 320) {
      this.meshDetailsPanelPosition.x = Math.max(20, screenWidth - 690);
    }
  }

  // Reset panel positions to default locations
  resetPanelPositions(): void {
    this.initializePanelPositions();
  }

  // Drag functionality for panels
  onHierarchyMouseDown(event: MouseEvent): void {
    if (event.target && (event.target as HTMLElement).closest('.hierarchy-header')) {
      this.isDragging = true;
      this.draggingPanel = 'hierarchy';
      this.dragOffset.x = event.clientX - this.hierarchyPanelPosition.x;
      this.dragOffset.y = event.clientY - this.hierarchyPanelPosition.y;
      
      // Prevent text selection while dragging
      event.preventDefault();
      
      // Add global event listeners
      document.addEventListener('mousemove', this.onPanelMouseMove.bind(this));
      document.addEventListener('mouseup', this.onPanelMouseUp.bind(this));
    }
  }

  onMeshDetailsMouseDown(event: MouseEvent): void {
    if (event.target && (event.target as HTMLElement).closest('.details-header')) {
      this.isDragging = true;
      this.draggingPanel = 'meshDetails';
      this.dragOffset.x = event.clientX - this.meshDetailsPanelPosition.x;
      this.dragOffset.y = event.clientY - this.meshDetailsPanelPosition.y;
      
      // Prevent text selection while dragging
      event.preventDefault();
      
      // Add global event listeners
      document.addEventListener('mousemove', this.onPanelMouseMove.bind(this));
      document.addEventListener('mouseup', this.onPanelMouseUp.bind(this));
    }
  }

  private onPanelMouseMove(event: MouseEvent): void {
    if (this.isDragging && this.draggingPanel) {
      const newX = event.clientX - this.dragOffset.x;
      const newY = event.clientY - this.dragOffset.y;
      
      // Constrain to viewport bounds
      const panelWidth = this.draggingPanel === 'hierarchy' ? 350 : 320;
      const maxX = window.innerWidth - panelWidth;
      const maxY = window.innerHeight - 100; // Minimum space from bottom
      
      // Update the appropriate panel position
      if (this.draggingPanel === 'hierarchy') {
        this.hierarchyPanelPosition.x = Math.max(0, Math.min(newX, maxX));
        this.hierarchyPanelPosition.y = Math.max(0, Math.min(newY, maxY));
      } else if (this.draggingPanel === 'meshDetails') {
        this.meshDetailsPanelPosition.x = Math.max(0, Math.min(newX, maxX));
        this.meshDetailsPanelPosition.y = Math.max(0, Math.min(newY, maxY));
      }
    }
  }

  private onPanelMouseUp(event: MouseEvent): void {
    if (this.isDragging) {
      this.isDragging = false;
      this.draggingPanel = null;
      
      // Remove global event listeners
      document.removeEventListener('mousemove', this.onPanelMouseMove.bind(this));
      document.removeEventListener('mouseup', this.onPanelMouseUp.bind(this));
    }
  }
}