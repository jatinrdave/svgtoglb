# Test conversion with better error handling
$uri = "http://localhost:6600/api/svgconverter/convert"
$filePath = "test-logo.svg"

try {
    # Create proper multipart form
    Add-Type -AssemblyName System.Net.Http
    
    $client = New-Object System.Net.Http.HttpClient
    $form = New-Object System.Net.Http.MultipartFormDataContent
    
    # Add file
    $fileContent = [System.IO.File]::ReadAllBytes($filePath)
    $fileByteContent = New-Object System.Net.Http.ByteArrayContent($fileContent)
    $fileByteContent.Headers.ContentType = [System.Net.Http.Headers.MediaTypeHeaderValue]::Parse("image/svg+xml")
    $form.Add($fileByteContent, "file", "test-logo.svg")
    
    # Add form parameters
    $form.Add([System.Net.Http.StringContent]::new("0.5"), "extrusionDepth")
    $form.Add([System.Net.Http.StringContent]::new("10"), "curveResolution")
    $form.Add([System.Net.Http.StringContent]::new("#808080"), "materialColor")
    $form.Add([System.Net.Http.StringContent]::new("1.0"), "scale")
    
    Write-Host "Sending conversion request..." -ForegroundColor Yellow
    $response = $client.PostAsync($uri, $form).Result
    $responseContent = $response.Content.ReadAsStringAsync().Result
    
    Write-Host "Status: $($response.StatusCode)" -ForegroundColor $(if ($response.IsSuccessStatusCode) { "Green" } else { "Red" })
    Write-Host "Response:" -ForegroundColor White
    Write-Host $responseContent
    
    if ($response.IsSuccessStatusCode) {
        $result = $responseContent | ConvertFrom-Json
        Write-Host "`nConversion successful!" -ForegroundColor Green
        Write-Host "Elements processed: $($result.stats.elementsProcessed)" -ForegroundColor Cyan
        Write-Host "Vertices: $($result.stats.vertexCount)" -ForegroundColor Cyan
        Write-Host "Triangles: $($result.stats.triangleCount)" -ForegroundColor Cyan
    }
    
} catch {
    Write-Host "Error: $($_.Exception.Message)" -ForegroundColor Red
} finally {
    if ($client) { $client.Dispose() }
    if ($form) { $form.Dispose() }
}
