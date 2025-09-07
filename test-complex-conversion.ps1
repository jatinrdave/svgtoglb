# Test conversion of complex SVG
$uri = "http://localhost:6600/api/svgconverter/convert"
$boundary = [System.Guid]::NewGuid().ToString()
$LF = "`r`n"

$svgContent = Get-Content "complex-test.svg" -Raw

$bodyLines = (
    "--$boundary",
    "Content-Disposition: form-data; name=`"file`"; filename=`"complex-test.svg`"",
    "Content-Type: image/svg+xml",
    "",
    $svgContent,
    "--$boundary",
    "Content-Disposition: form-data; name=`"extrusionDepth`"",
    "",
    "1.5",
    "--$boundary",
    "Content-Disposition: form-data; name=`"curveResolution`"",
    "",
    "20",
    "--$boundary--"
) -join $LF

$headers = @{
    "Content-Type" = "multipart/form-data; boundary=$boundary"
}

try {
    Write-Host "=== Testing complex-test.svg Conversion ===" -ForegroundColor Green
    $response = Invoke-RestMethod -Uri $uri -Method Post -Body $bodyLines -Headers $headers
    Write-Host "Conversion SUCCESS!" -ForegroundColor Green
    Write-Host "Elements Processed: $($response.stats.elementsProcessed)" -ForegroundColor Cyan
    Write-Host "Vertices: $($response.stats.vertexCount)" -ForegroundColor Cyan
    Write-Host "Triangles: $($response.stats.triangleCount)" -ForegroundColor Cyan
    Write-Host "File Size: $($response.fileSize) bytes" -ForegroundColor Cyan
    Write-Host "Processing Time: $($response.processingTimeMs) ms" -ForegroundColor Cyan
    
    # Save GLB file
    $glbBytes = [System.Convert]::FromBase64String($response.glbData)
    [System.IO.File]::WriteAllBytes("complex-test-output.glb", $glbBytes)
    Write-Host "GLB saved as complex-test-output.glb" -ForegroundColor Green
    
} catch {
    Write-Host "Conversion FAILED: $($_.Exception.Message)" -ForegroundColor Red
    if ($_.Exception.Response) {
        $errorContent = $_.Exception.Response.GetResponseStream()
        $reader = New-Object System.IO.StreamReader($errorContent)
        $errorText = $reader.ReadToEnd()
        Write-Host "Error details: $errorText" -ForegroundColor Yellow
    }
}
