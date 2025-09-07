# Test the attached complex window SVG for visual verification
$uri = "http://localhost:6600/api/svgconverter/convert"
$boundary = [System.Guid]::NewGuid().ToString()
$LF = "`r`n"

# Use the attached SVG file
$svgPath = "d:\AIProject\VS-Projects\VR_Showroom\WindowsDoorsAR.Api\bin\Debug\net9.0\Models\Generated1\interactive_model_2b78d69d-fa60-4643-bd3f-ac130c4dabcc.svg"
$svgContent = Get-Content $svgPath -Raw

Write-Host "=== TESTING ATTACHED COMPLEX WINDOW SVG ===" -ForegroundColor Yellow
Write-Host "SVG File: $svgPath" -ForegroundColor Cyan
Write-Host "SVG Size: $($svgContent.Length) characters" -ForegroundColor Cyan

$bodyLines = (
    "--$boundary",
    "Content-Disposition: form-data; name=`"file`"; filename=`"complex-window.svg`"",
    "Content-Type: image/svg+xml",
    "",
    $svgContent,
    "--$boundary",
    "Content-Disposition: form-data; name=`"extrusionDepth`"",
    "",
    "15.0",
    "--$boundary",
    "Content-Disposition: form-data; name=`"curveResolution`"",
    "",
    "24",
    "--$boundary--"
) -join $LF

$headers = @{
    "Content-Type" = "multipart/form-data; boundary=$boundary"
}

try {
    Write-Host "`nConverting SVG to GLB..." -ForegroundColor Yellow
    $response = Invoke-RestMethod -Uri $uri -Method Post -Body $bodyLines -Headers $headers
    
    Write-Host "`n=== CONVERSION RESULTS ===" -ForegroundColor Green
    Write-Host "Elements Processed: $($response.stats.elementsProcessed)" -ForegroundColor Cyan
    Write-Host "Vertices: $($response.stats.vertexCount)" -ForegroundColor Cyan
    Write-Host "Triangles: $($response.stats.triangleCount)" -ForegroundColor Cyan
    Write-Host "Processing Time: $($response.stats.processingTimeMs)ms" -ForegroundColor Cyan
    
    # Save GLB file
    $glbBytes = [System.Convert]::FromBase64String($response.glbData)
    $glbFileName = "attached-window-output.glb"
    [System.IO.File]::WriteAllBytes($glbFileName, $glbBytes)
    
    $fileInfo = Get-Item $glbFileName
    Write-Host "`nGLB File Details:" -ForegroundColor Green
    Write-Host "  File: $glbFileName" -ForegroundColor White
    Write-Host "  Size: $($fileInfo.Length) bytes" -ForegroundColor White
    Write-Host "  Created: $($fileInfo.CreationTime)" -ForegroundColor White
    
    Write-Host "`n=== VISUAL VERIFICATION READY ===" -ForegroundColor Yellow
    Write-Host "The GLB file has been generated and is ready for visual comparison." -ForegroundColor White
    Write-Host "Expected elements in the 3D model:" -ForegroundColor White
    Write-Host "  • Window frame with proper thickness and geometry" -ForegroundColor Gray
    Write-Host "  • Glass panes (top and bottom sections)" -ForegroundColor Gray
    Write-Host "  • Text labels: 'v', 'T/^', '1000', '485', '472'" -ForegroundColor Gray
    Write-Host "  • Dimension lines and arrows" -ForegroundColor Gray
    Write-Host "  • Complex polygon structures for frame details" -ForegroundColor Gray
    Write-Host "  • Proper stroke widths (1mm lines)" -ForegroundColor Gray
    
} catch {
    Write-Host "`nConversion FAILED: $($_.Exception.Message)" -ForegroundColor Red
    if ($_.Exception.Response) {
        $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
        $responseBody = $reader.ReadToEnd()
        Write-Host "Response: $responseBody" -ForegroundColor Red
    }
}
