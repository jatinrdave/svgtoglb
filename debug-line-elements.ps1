# Debug line elements to see what's happening
$uri = "http://localhost:6600/api/svgconverter/convert"
$boundary = [System.Guid]::NewGuid().ToString()
$LF = "`r`n"

$svgContent = Get-Content "window-test.svg" -Raw

$bodyLines = (
    "--$boundary",
    "Content-Disposition: form-data; name=`"file`"; filename=`"window-test.svg`"",
    "Content-Type: image/svg+xml",
    "",
    $svgContent,
    "--$boundary",
    "Content-Disposition: form-data; name=`"extrusionDepth`"",
    "",
    "5.0",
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
    Write-Host "=== Testing Line Element Debugging ===" -ForegroundColor Yellow
    $response = Invoke-RestMethod -Uri $uri -Method Post -Body $bodyLines -Headers $headers
    Write-Host "Conversion Results:" -ForegroundColor Green
    Write-Host "Elements Processed: $($response.stats.elementsProcessed)" -ForegroundColor Cyan
    Write-Host "Vertices: $($response.stats.vertexCount)" -ForegroundColor Cyan
    Write-Host "Triangles: $($response.stats.triangleCount)" -ForegroundColor Cyan
    
    # Save GLB file
    $glbBytes = [System.Convert]::FromBase64String($response.glbData)
    [System.IO.File]::WriteAllBytes("debug-window-output.glb", $glbBytes)
    Write-Host "GLB saved as debug-window-output.glb" -ForegroundColor Green
    
} catch {
    Write-Host "Conversion FAILED: $($_.Exception.Message)" -ForegroundColor Red
}
