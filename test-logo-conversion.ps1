# Test conversion of original test-logo.svg
$uri = "http://localhost:6600/api/svgconverter/convert"
$boundary = [System.Guid]::NewGuid().ToString()
$LF = "`r`n"

$svgContent = Get-Content "test-logo.svg" -Raw

$bodyLines = (
    "--$boundary",
    "Content-Disposition: form-data; name=`"file`"; filename=`"test-logo.svg`"",
    "Content-Type: image/svg+xml",
    "",
    $svgContent,
    "--$boundary",
    "Content-Disposition: form-data; name=`"extrusionDepth`"",
    "",
    "2.0",
    "--$boundary",
    "Content-Disposition: form-data; name=`"curveResolution`"",
    "",
    "16",
    "--$boundary--"
) -join $LF

$headers = @{
    "Content-Type" = "multipart/form-data; boundary=$boundary"
}

try {
    Write-Host "=== Testing test-logo.svg Conversion ===" -ForegroundColor Green
    $response = Invoke-RestMethod -Uri $uri -Method Post -Body $bodyLines -Headers $headers
    Write-Host "Conversion SUCCESS!" -ForegroundColor Green
    Write-Host "Elements Processed: $($response.stats.elementsProcessed)" -ForegroundColor Cyan
    Write-Host "Vertices: $($response.stats.vertexCount)" -ForegroundColor Cyan
    Write-Host "Triangles: $($response.stats.triangleCount)" -ForegroundColor Cyan
    Write-Host "File Size: $($response.fileSize) bytes" -ForegroundColor Cyan
    Write-Host "Processing Time: $($response.processingTimeMs) ms" -ForegroundColor Cyan
    
    # Save GLB file
    $glbBytes = [System.Convert]::FromBase64String($response.glbData)
    [System.IO.File]::WriteAllBytes("test-logo-output.glb", $glbBytes)
    Write-Host "GLB saved as test-logo-output.glb" -ForegroundColor Green
    
} catch {
    Write-Host "Conversion FAILED: $($_.Exception.Message)" -ForegroundColor Red
}
