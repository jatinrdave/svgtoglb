# Debug simple SVG structure
$svgContent = Get-Content "test-logo.svg" -Raw

Write-Host "=== Simple SVG Analysis ===" -ForegroundColor Green
Write-Host "Content:" -ForegroundColor Yellow
Write-Host $svgContent -ForegroundColor White

Write-Host "`n=== Element Counts ===" -ForegroundColor Green
Write-Host "rect: $(($svgContent -split '<rect').Length - 1)" -ForegroundColor Cyan
Write-Host "circle: $(($svgContent -split '<circle').Length - 1)" -ForegroundColor Cyan
Write-Host "path: $(($svgContent -split '<path').Length - 1)" -ForegroundColor Cyan
