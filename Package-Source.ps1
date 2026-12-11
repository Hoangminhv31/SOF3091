$ErrorActionPreference = 'Stop'

$sourceRoot = $PSScriptRoot
$parentDirectory = Split-Path -Parent $sourceRoot
$timestamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$archivePath = Join-Path $parentDirectory "duanNET-source-$timestamp.zip"
$excludedDirectories = @('bin', 'obj', '.vs', '.dotnet-cli', '.nuget', 'TestReports')

Add-Type -AssemblyName System.IO.Compression
$fileStream = [System.IO.File]::Open($archivePath, [System.IO.FileMode]::CreateNew)
$archive = [System.IO.Compression.ZipArchive]::new($fileStream, [System.IO.Compression.ZipArchiveMode]::Create)

try {
    Get-ChildItem -LiteralPath $sourceRoot -File -Recurse -Force | ForEach-Object {
        $relativePath = $_.FullName.Substring($sourceRoot.Length).TrimStart('\', '/')
        $pathSegments = $relativePath -split '[\\/]'
        if ($pathSegments | Where-Object { $excludedDirectories -contains $_ }) { return }

        $entry = $archive.CreateEntry($relativePath.Replace('\', '/'), [System.IO.Compression.CompressionLevel]::Optimal)
        $entryStream = $entry.Open()
        $inputStream = [System.IO.File]::OpenRead($_.FullName)
        try {
            $inputStream.CopyTo($entryStream)
        }
        finally {
            $inputStream.Dispose()
            $entryStream.Dispose()
        }
    }
}
finally {
    $archive.Dispose()
}

$archiveInfo = Get-Item -LiteralPath $archivePath
Write-Host "Đã tạo: $($archiveInfo.FullName)"
Write-Host "Dung lượng: $([math]::Round($archiveInfo.Length / 1MB, 2)) MB"
