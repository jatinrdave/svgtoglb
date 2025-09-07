# Test SVG to GLB conversion
$uri = "http://localhost:6600/api/svgconverter/convert"
$filePath = "test-logo.svg"

# Read file content
$fileContent = [System.IO.File]::ReadAllText($filePath)

# Create multipart form data
$boundary = [System.Guid]::NewGuid().ToString()
$LF = "`r`n"

$bodyLines = (
    "--$boundary",
    "Content-Disposition: form-data; name=`"file`"; filename=`"test-logo.svg`"",
    "Content-Type: image/svg+xml",
    "",
    $fileContent,
    "--$boundary",
    "Content-Disposition: form-data; name=`"extrusionDepth`"",
    "",
    "0.5",
    "--$boundary",
    "Content-Disposition: form-data; name=`"curveResolution`"",
    "",
    "10",
    "--$boundary",
    "Content-Disposition: form-data; name=`"materialColor`"",
    "",
    "#808080",
    "--$boundary",
    "Content-Disposition: form-data; name=`"scale`"",
    "",
    "1.0",
    "--$boundary--"
) -join $LF

$headers = @{
    "Content-Type" = "multipart/form-data; boundary=$boundary"
}

try {
    Write-Host "Testing SVG to GLB conversion..." -ForegroundColor Yellow
    $response = Invoke-RestMethod -Uri $uri -Method Post -Body $bodyLines -Headers $headers
    Write-Host "Conversion Results:" -ForegroundColor Green
    Write-Host "Success: $($response.success)" -ForegroundColor $(if ($response.success) { "Green" } else { "Red" })
    if ($response.success) {
        Write-Host "File: $($response.fileName)" -ForegroundColor Cyan
        Write-Host "Size: $($response.fileSize) bytes" -ForegroundColor Cyan
        Write-Host "Processing Time: $($response.processingTimeMs) ms" -ForegroundColor Cyan
        Write-Host "Elements Processed: $($response.stats.elementsProcessed)" -ForegroundColor Cyan
        Write-Host "Vertices: $($response.stats.vertexCount)" -ForegroundColor Cyan
        Write-Host "Triangles: $($response.stats.triangleCount)" -ForegroundColor Cyan
        
        # Save GLB data to file
        $glbBytes = [System.Convert]::FromBase64String($response.glbData)
        [System.IO.File]::WriteAllBytes("test-output.glb", $glbBytes)
        Write-Host "GLB file saved as 'test-output.glb'" -ForegroundColor Green
    } else {
        Write-Host "Error: $($response.errorMessage)" -ForegroundColor Red
    }
} catch {
    Write-Host "Error: $($_.Exception.Message)" -ForegroundColor Red
}
