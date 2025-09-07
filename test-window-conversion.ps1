# Test window SVG conversion to identify the visual discrepancy issue
$uri = "http://localhost:6600/api/svgconverter/analyze"
$boundary = [System.Guid]::NewGuid().ToString()
$LF = "`r`n"

$svgContent = Get-Content "window-test.svg" -Raw

$bodyLines = (
    "--$boundary",
    "Content-Disposition: form-data; name=`"file`"; filename=`"window-test.svg`"",
    "Content-Type: image/svg+xml",
    "",
    $svgContent,
    "--$boundary--"
) -join $LF

$headers = @{
    "Content-Type" = "multipart/form-data; boundary=$boundary"
}

try {
    Write-Host "=== Testing Window SVG Analysis ===" -ForegroundColor Yellow
    $response = Invoke-RestMethod -Uri $uri -Method Post -Body $bodyLines -Headers $headers
    Write-Host "Analysis Results:" -ForegroundColor Green
    Write-Host "Elements found: $($response.elements.total)" -ForegroundColor Cyan
    Write-Host "Element types:" -ForegroundColor Cyan
    $response.elements.byType | ForEach-Object { 
        Write-Host "  - $($_.type): $($_.count)" -ForegroundColor White 
    }
    
    if ($response.elements.total -gt 0) {
        Write-Host "`n=== Testing Window SVG Conversion ===" -ForegroundColor Yellow
        $convertUri = "http://localhost:6600/api/svgconverter/convert"
        
        $convertBody = (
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
        
        try {
            $convertResponse = Invoke-RestMethod -Uri $convertUri -Method Post -Body $convertBody -Headers $headers
            Write-Host "Conversion Results:" -ForegroundColor Green
            Write-Host "Elements Processed: $($convertResponse.stats.elementsProcessed)" -ForegroundColor Cyan
            Write-Host "Vertices: $($convertResponse.stats.vertexCount)" -ForegroundColor Cyan
            Write-Host "Triangles: $($convertResponse.stats.triangleCount)" -ForegroundColor Cyan
            
            # Save GLB file
            $glbBytes = [System.Convert]::FromBase64String($convertResponse.glbData)
            [System.IO.File]::WriteAllBytes("window-test-output.glb", $glbBytes)
            Write-Host "GLB saved as window-test-output.glb" -ForegroundColor Green
            
        } catch {
            Write-Host "Conversion FAILED: $($_.Exception.Message)" -ForegroundColor Red
        }
    }
} catch {
    Write-Host "Analysis failed: $($_.Exception.Message)" -ForegroundColor Red
}
