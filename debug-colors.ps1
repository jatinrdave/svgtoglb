# Debug Color Information
Write-Host "=== DEBUGGING COLOR SYSTEM ===" -ForegroundColor Yellow

$uri = "http://localhost:6600/api/svgconverter/convert"
$boundary = [System.Guid]::NewGuid().ToString()
$LF = "`r`n"

# Simple test SVG with known colors
$testSvg = @"
<?xml version="1.0" encoding="UTF-8"?>
<svg xmlns="http://www.w3.org/2000/svg" width="200" height="200" viewBox="0 0 200 200">
  <rect x="10" y="10" width="50" height="50" fill="#F00" stroke="#000" stroke-width="2"/>
  <circle cx="150" cy="50" r="30" fill="#00BFFF" stroke="#000" stroke-width="2"/>
  <text x="100" y="150" font-family="sans-serif" font-size="16" fill="#000">Test</text>
</svg>
"@

$bodyLines = (
    "--$boundary",
    "Content-Disposition: form-data; name=`"file`"; filename=`"debug-test.svg`"",
    "Content-Type: image/svg+xml",
    "",
    $testSvg,
    "--$boundary",
    "Content-Disposition: form-data; name=`"extrusionDepth`"",
    "",
    "10.0",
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
    Write-Host "Testing simple SVG with known colors..." -ForegroundColor Cyan
    $response = Invoke-RestMethod -Uri $uri -Method Post -Body $bodyLines -Headers $headers
    
    Write-Host "Debug Test Results:" -ForegroundColor Green
    Write-Host "  Elements Processed: $($response.stats.elementsProcessed)" -ForegroundColor White
    Write-Host "  Vertices: $($response.stats.vertexCount)" -ForegroundColor White
    Write-Host "  Triangles: $($response.stats.triangleCount)" -ForegroundColor White
    
    # Save GLB file
    $glbBytes = [System.Convert]::FromBase64String($response.glbData)
    [System.IO.File]::WriteAllBytes("debug-colors-output.glb", $glbBytes)
    
    $fileInfo = Get-Item "debug-colors-output.glb"
    Write-Host "  GLB Size: $($fileInfo.Length) bytes" -ForegroundColor White
    
    if ($fileInfo.Length -lt 1000) {
        Write-Host "  WARNING: GLB file is very small, color system may not be working" -ForegroundColor Red
    } else {
        Write-Host "  SUCCESS: GLB file has reasonable size" -ForegroundColor Green
    }
    
} catch {
    Write-Host "Debug test failed: $($_.Exception.Message)" -ForegroundColor Red
}

Write-Host "`nCheck the backend console for color debug logs!" -ForegroundColor Yellow
