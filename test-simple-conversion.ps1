# Test conversion with simplest possible SVG
$simplesvg = @"
<?xml version="1.0" encoding="UTF-8"?>
<svg xmlns="http://www.w3.org/2000/svg" width="100" height="100" viewBox="0 0 100 100">
  <rect x="10" y="10" width="20" height="20" fill="blue"/>
</svg>
"@

# Save simple SVG
$simplesvg | Out-File -FilePath "simple-test.svg" -Encoding UTF8

# Test analysis first
Write-Host "=== Testing Analysis ===" -ForegroundColor Green
$uri = "http://localhost:6600/api/svgconverter/analyze"
$boundary = [System.Guid]::NewGuid().ToString()
$LF = "`r`n"

$bodyLines = (
    "--$boundary",
    "Content-Disposition: form-data; name=`"file`"; filename=`"simple-test.svg`"",
    "Content-Type: image/svg+xml",
    "",
    $simplesvg,
    "--$boundary--"
) -join $LF

$headers = @{
    "Content-Type" = "multipart/form-data; boundary=$boundary"
}

try {
    $response = Invoke-RestMethod -Uri $uri -Method Post -Body $bodyLines -Headers $headers
    Write-Host "Analysis Result: $($response.elements.total) elements found" -ForegroundColor Cyan
    
    if ($response.elements.total -gt 0) {
        Write-Host "=== Testing Conversion ===" -ForegroundColor Green
        $convertUri = "http://localhost:6600/api/svgconverter/convert"
        
        $convertBody = (
            "--$boundary",
            "Content-Disposition: form-data; name=`"file`"; filename=`"simple-test.svg`"",
            "Content-Type: image/svg+xml",
            "",
            $simplesvg,
            "--$boundary",
            "Content-Disposition: form-data; name=`"extrusionDepth`"",
            "",
            "1.0",
            "--$boundary",
            "Content-Disposition: form-data; name=`"curveResolution`"",
            "",
            "8",
            "--$boundary--"
        ) -join $LF
        
        try {
            $convertResponse = Invoke-RestMethod -Uri $convertUri -Method Post -Body $convertBody -Headers $headers
            Write-Host "Conversion SUCCESS!" -ForegroundColor Green
            Write-Host "Vertices: $($convertResponse.stats.vertexCount)" -ForegroundColor Cyan
            Write-Host "Triangles: $($convertResponse.stats.triangleCount)" -ForegroundColor Cyan
        } catch {
            Write-Host "Conversion FAILED: $($_.Exception.Message)" -ForegroundColor Red
            if ($_.Exception.Response) {
                $errorContent = $_.Exception.Response.GetResponseStream()
                $reader = New-Object System.IO.StreamReader($errorContent)
                $errorText = $reader.ReadToEnd()
                Write-Host "Error details: $errorText" -ForegroundColor Yellow
            }
        }
    }
} catch {
    Write-Host "Analysis failed: $($_.Exception.Message)" -ForegroundColor Red
}
