# Analyze GLB File Structure
Write-Host "=== ANALYZING GLB FILE STRUCTURE ===" -ForegroundColor Yellow

$glbFile = "debug-colors-output.glb"
if (Test-Path $glbFile) {
    $fileInfo = Get-Item $glbFile
    Write-Host "`nGLB File Analysis:" -ForegroundColor Cyan
    Write-Host "  File: $($fileInfo.Name)" -ForegroundColor White
    Write-Host "  Size: $($fileInfo.Length) bytes" -ForegroundColor White
    
    # Read GLB file and analyze structure
    $bytes = [System.IO.File]::ReadAllBytes($glbFile)
    Write-Host "  Total bytes: $($bytes.Length)" -ForegroundColor White
    
    # Look for JSON header (first 12 bytes are header, then JSON)
    if ($bytes.Length -gt 12) {
        $jsonLength = [BitConverter]::ToUInt32($bytes, 8)
        Write-Host "  JSON length: $jsonLength bytes" -ForegroundColor White
        
        if ($jsonLength -gt 0 -and $jsonLength -lt $bytes.Length) {
            $jsonBytes = $bytes[12..($jsonLength + 11)]
            $jsonString = [System.Text.Encoding]::UTF8.GetString($jsonBytes)
            
            # Count materials
            $materialCount = ($jsonString | Select-String -Pattern '"materials"' -AllMatches).Matches.Count
            Write-Host "  Materials found: $materialCount" -ForegroundColor White
            
            # Count meshes
            $meshCount = ($jsonString | Select-String -Pattern '"meshes"' -AllMatches).Matches.Count
            Write-Host "  Meshes found: $meshCount" -ForegroundColor White
            
            # Look for color information
            $colorCount = ($jsonString | Select-String -Pattern '"baseColorFactor"' -AllMatches).Matches.Count
            Write-Host "  Color factors found: $colorCount" -ForegroundColor White
            
            if ($colorCount -gt 1) {
                Write-Host "  ✅ Multiple colors detected!" -ForegroundColor Green
            } else {
                Write-Host "  ❌ Only one color detected" -ForegroundColor Red
            }
            
            # Show first part of JSON
            Write-Host "`nFirst 500 characters of JSON:" -ForegroundColor Cyan
            Write-Host $jsonString.Substring(0, [Math]::Min(500, $jsonString.Length)) -ForegroundColor Gray
        }
    }
} else {
    Write-Host "GLB file not found: $glbFile" -ForegroundColor Red
}

Write-Host "`n=== ANALYSIS COMPLETE ===" -ForegroundColor Yellow
