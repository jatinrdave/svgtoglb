Write-Host "Testing API with simple request..." -ForegroundColor Green

$svgContent = @"
<svg width="100" height="100" xmlns="http://www.w3.org/2000/svg">
  <rect x="10" y="10" width="80" height="80" fill="red"/>
</svg>
"@

$requestBody = @{
    svgContent = $svgContent
    extrusionDepth = 10.0
    curveResolution = 20
    fileName = "test.glb"
    materialColor = $null
    scale = 1.0
} | ConvertTo-Json

Write-Host "Request body: $requestBody" -ForegroundColor Yellow

try {
    $response = Invoke-RestMethod -Uri "http://localhost:6600/api/svgconverter/convert-content" -Method Post -Body $requestBody -ContentType "application/json"
    Write-Host "Success: $($response | ConvertTo-Json)" -ForegroundColor Green
} catch {
    Write-Host "Error: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host "Response: $($_.Exception.Response)" -ForegroundColor Red
}