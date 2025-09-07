# Analyze SVG structure to understand why elements aren't being parsed
$svgContent = Get-Content "complex-test.svg" -Raw

Write-Host "=== SVG Analysis ===" -ForegroundColor Green

# Look for root svg element
if ($svgContent -match '<svg') {
    Write-Host "✓ Root SVG element found" -ForegroundColor Green
} else {
    Write-Host "✗ No root SVG element found" -ForegroundColor Red
}

# Count different element types
$elementTypes = @(
    @{Name="rect"; Pattern='<rect'},
    @{Name="circle"; Pattern='<circle'},
    @{Name="ellipse"; Pattern='<ellipse'},
    @{Name="polygon"; Pattern='<polygon'},
    @{Name="line"; Pattern='<line'},
    @{Name="path"; Pattern='<path'},
    @{Name="g"; Pattern='<g'},
    @{Name="text"; Pattern='<text'},
    @{Name="image"; Pattern='<image'}
)

Write-Host "`n=== Element Counts ===" -ForegroundColor Green
foreach ($elementType in $elementTypes) {
    $matches = [regex]::Matches($svgContent, $elementType.Pattern)
    $count = $matches.Count
    Write-Host "$($elementType.Name): $count" -ForegroundColor $(if ($count -gt 0) { "Cyan" } else { "Gray" })
    
    if ($count -gt 0 -and $count -le 3) {
        Write-Host "  Examples:" -ForegroundColor Yellow
        for ($i = 0; $i -lt [Math]::Min($count, 3); $i++) {
            $match = $matches[$i].Value
            if ($match.Length -gt 100) {
                $match = $match.Substring(0, 100) + "..."
            }
            Write-Host "    $match" -ForegroundColor White
        }
    }
}

# Check for visibility attributes
Write-Host "`n=== Visibility Analysis ===" -ForegroundColor Green
$visibleElements = [regex]::Matches($svgContent, 'visibility="visible"').Count
$hiddenElements = [regex]::Matches($svgContent, 'visibility="hidden"').Count
$opacityZero = [regex]::Matches($svgContent, 'opacity="0"').Count

Write-Host "Elements with visibility='visible': $visibleElements" -ForegroundColor Green
Write-Host "Elements with visibility='hidden': $hiddenElements" -ForegroundColor Red
Write-Host "Elements with opacity='0': $opacityZero" -ForegroundColor Red

# Check for groups and nesting
Write-Host "`n=== Group Structure ===" -ForegroundColor Green
$groupPattern = '<g[^>]*id="([^"]*)"'
$groupMatches = [regex]::Matches($svgContent, $groupPattern)
foreach ($match in $groupMatches) {
    $groupId = $match.Groups[1].Value
    $groupElement = $match.Value
    Write-Host "Group: $groupId" -ForegroundColor Cyan
    
    if ($groupElement -match 'visibility="visible"') {
        Write-Host "  Visibility: visible" -ForegroundColor Green
    } elseif ($groupElement -match 'visibility="hidden"') {
        Write-Host "  Visibility: hidden" -ForegroundColor Red
    }
    
    if ($groupElement -match 'opacity="0"') {
        Write-Host "  Opacity: 0" -ForegroundColor Red
    } elseif ($groupElement -match 'opacity="1"') {
        Write-Host "  Opacity: 1" -ForegroundColor Green
    }
}
