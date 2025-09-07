# Test the complex window SVG with improved parser
$uri = "http://localhost:6600/api/svgconverter/analyze"
$boundary = [System.Guid]::NewGuid().ToString()
$LF = "`r`n"

# Use the complex window SVG from the user's project
$svgPath = "d:\AIProject\VS-Projects\VR_Showroom\WindowsDoorsAR.Api\bin\Debug\net9.0\Models\Generated1\interactive_model_2b78d69d-fa60-4643-bd3f-ac130c4dabcc.svg"
$svgContent = Get-Content $svgPath -Raw

$bodyLines = (
    "--$boundary",
    "Content-Disposition: form-data; name=`"file`"; filename=`"window.svg`"",
    "Content-Type: image/svg+xml",
    "",
    $svgContent,
    "--$boundary--"
) -join $LF

$headers = @{
    "Content-Type" = "multipart/form-data; boundary=$boundary"
}

try {
    Write-Host "=== Testing Complex Window SVG Analysis ===" -ForegroundColor Yellow
    $response = Invoke-RestMethod -Uri $uri -Method Post -Body $bodyLines -Headers $headers
    Write-Host "Analysis Results:" -ForegroundColor Green
    Write-Host "Elements found: $($response.elements.total)" -ForegroundColor Cyan
    Write-Host "Element types:" -ForegroundColor Cyan
    $response.elements.byType | ForEach-Object { 
        Write-Host "  - $($_.type): $($_.count)" -ForegroundColor White 
    }
    
    if ($response.elements.total -gt 0) {
        Write-Host "`n=== Testing Complex Window SVG Conversion ===" -ForegroundColor Yellow
        $convertUri = "http://localhost:6600/api/svgconverter/convert"
        
        $convertBody = (
            "--$boundary",
            "Content-Disposition: form-data; name=`"file`"; filename=`"window.svg`"",
            "Content-Type: image/svg+xml",
            "",
            $svgContent,
            "--$boundary",
            "Content-Disposition: form-data; name=`"extrusionDepth`"",
            "",
            "10.0",
            "--$boundary",
            "Content-Disposition: form-data; name=`"curveResolution`"",
            "",
            "20",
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
            [System.IO.File]::WriteAllBytes("complex-window-output.glb", $glbBytes)
            Write-Host "GLB saved as complex-window-output.glb" -ForegroundColor Green
            
        } catch {
            Write-Host "Conversion FAILED: $($_.Exception.Message)" -ForegroundColor Red
        }
    }
} catch {
    Write-Host "Analysis failed: $($_.Exception.Message)" -ForegroundColor Red
}
