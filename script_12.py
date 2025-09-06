# 3. file-upload.component.css
file_upload_component_css = '''.upload-container {
  max-width: 800px;
  margin: 0 auto;
  padding: 20px;
}

.drop-zone {
  border: 2px dashed #ccc;
  border-radius: 12px;
  padding: 40px 20px;
  text-align: center;
  background-color: #fafafa;
  cursor: pointer;
  transition: all 0.3s ease;
  margin-bottom: 20px;
}

.drop-zone:hover {
  border-color: #2196f3;
  background-color: #f0f8ff;
}

.drop-zone.drag-over {
  border-color: #2196f3;
  background-color: #e3f2fd;
  transform: scale(1.02);
}

.drop-zone.has-file {
  border-color: #4caf50;
  background-color: #f1f8e9;
}

.drop-zone-content {
  display: flex;
  flex-direction: column;
  align-items: center;
  gap: 16px;
}

.upload-icon {
  font-size: 48px;
  width: 48px;
  height: 48px;
  color: #666;
}

.upload-text h3 {
  margin: 0 0 8px 0;
  color: #333;
  font-weight: 500;
}

.upload-text p {
  margin: 0;
  color: #666;
  font-size: 14px;
}

.file-info {
  display: flex;
  align-items: center;
  gap: 12px;
  background: white;
  padding: 12px 16px;
  border-radius: 8px;
  box-shadow: 0 2px 4px rgba(0,0,0,0.1);
}

.file-icon {
  color: #4caf50;
  font-size: 24px;
  width: 24px;
  height: 24px;
}

.file-details h4 {
  margin: 0;
  font-size: 16px;
  color: #333;
}

.file-details p {
  margin: 4px 0 0 0;
  font-size: 12px;
  color: #666;
}

.remove-file {
  color: #f44336;
}

.file-analysis {
  background: white;
  border-radius: 8px;
  padding: 16px;
  margin-bottom: 20px;
  box-shadow: 0 2px 4px rgba(0,0,0,0.1);
}

.file-analysis h3 {
  margin: 0 0 12px 0;
  color: #333;
  font-size: 18px;
}

.analysis-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
  gap: 12px;
}

.analysis-item {
  display: flex;
  justify-content: space-between;
  padding: 8px 0;
  border-bottom: 1px solid #eee;
}

.analysis-item:last-child {
  border-bottom: none;
}

.analysis-item label {
  font-weight: 500;
  color: #666;
}

.analysis-item span {
  color: #333;
}

.conversion-options {
  background: white;
  border-radius: 8px;
  padding: 20px;
  margin-bottom: 20px;
  box-shadow: 0 2px 4px rgba(0,0,0,0.1);
}

.basic-options {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(250px, 1fr));
  gap: 16px;
  margin-bottom: 16px;
}

.option-field {
  width: 100%;
}

.toggle-advanced {
  display: flex;
  align-items: center;
  gap: 8px;
  margin-bottom: 16px;
  color: #2196f3;
}

.advanced-options {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(250px, 1fr));
  gap: 16px;
  padding-top: 16px;
  border-top: 1px solid #eee;
}

.conversion-controls {
  display: flex;
  justify-content: center;
  gap: 16px;
  margin-bottom: 20px;
}

.convert-button {
  padding: 12px 24px;
  font-size: 16px;
}

.analyze-button {
  padding: 12px 24px;
}

.progress-container {
  background: white;
  border-radius: 8px;
  padding: 16px;
  box-shadow: 0 2px 4px rgba(0,0,0,0.1);
}

.progress-text {
  text-align: center;
  margin: 8px 0 0 0;
  font-size: 14px;
  color: #666;
}

.spinning {
  animation: spin 1s linear infinite;
}

@keyframes spin {
  0% { transform: rotate(0deg); }
  100% { transform: rotate(360deg); }
}

/* Responsive design */
@media (max-width: 600px) {
  .upload-container {
    padding: 10px;
  }
  
  .drop-zone {
    padding: 20px 10px;
  }
  
  .basic-options,
  .advanced-options {
    grid-template-columns: 1fr;
  }
  
  .conversion-controls {
    flex-direction: column;
    align-items: center;
  }
  
  .convert-button,
  .analyze-button {
    width: 100%;
    max-width: 300px;
  }
}

/* Snackbar styles */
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

with open('file-upload.component.css', 'w') as f:
    f.write(file_upload_component_css)

print("✅ File upload component CSS created:")
print("- file-upload.component.css")