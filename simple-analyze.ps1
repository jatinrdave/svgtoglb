# Simple SVG analysis
$svgContent = Get-Content "complex-test.svg" -Raw

Write-Host "=== SVG Analysis ===" -ForegroundColor Green
Write-Host "File size: $($svgContent.Length) characters" -ForegroundColor Cyan

# Count different element types using simple string matching
Write-Host "`n=== Element Counts ===" -ForegroundColor Green
Write-Host "rect: $(($svgContent -split '<rect').Length - 1)" -ForegroundColor Cyan
Write-Host "circle: $(($svgContent -split '<circle').Length - 1)" -ForegroundColor Cyan
Write-Host "ellipse: $(($svgContent -split '<ellipse').Length - 1)" -ForegroundColor Cyan
Write-Host "polygon: $(($svgContent -split '<polygon').Length - 1)" -ForegroundColor Cyan
Write-Host "line: $(($svgContent -split '<line').Length - 1)" -ForegroundColor Cyan
Write-Host "path: $(($svgContent -split '<path').Length - 1)" -ForegroundColor Cyan
Write-Host "g (groups): $(($svgContent -split '<g ').Length - 1)" -ForegroundColor Cyan
Write-Host "text: $(($svgContent -split '<text').Length - 1)" -ForegroundColor Cyan
Write-Host "image: $(($svgContent -split '<image').Length - 1)" -ForegroundColor Cyan

# Check for visibility attributes
Write-Host "`n=== Visibility Analysis ===" -ForegroundColor Green
Write-Host "visible: $(($svgContent -split 'visibility="visible"').Length - 1)" -ForegroundColor Green
Write-Host "hidden: $(($svgContent -split 'visibility="hidden"').Length - 1)" -ForegroundColor Red
Write-Host "opacity=0: $(($svgContent -split 'opacity="0"').Length - 1)" -ForegroundColor Red

# Show first 500 characters
Write-Host "`n=== SVG Start ===" -ForegroundColor Green
Write-Host $svgContent.Substring(0, [Math]::Min(500, $svgContent.Length)) -ForegroundColor White

# Check if it has ViewFromOutside group (from the attached file)
if ($svgContent -like "*ViewFromOutside*") {
    Write-Host "`n=== Found ViewFromOutside group ===" -ForegroundColor Yellow
    if ($svgContent -like "*visibility=`"visible`"*") {
        Write-Host "ViewFromOutside has visibility=visible" -ForegroundColor Green
    }
    if ($svgContent -like "*opacity=`"1`"*") {
        Write-Host "ViewFromOutside has opacity=1" -ForegroundColor Green
    }
}
