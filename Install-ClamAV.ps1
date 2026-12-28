# Optional per-user scanner. No system service or antivirus settings are changed.
$ErrorActionPreference = 'Stop'
$root = Join-Path $env:LOCALAPPDATA '1le33et7Desktop\Security'
$destination = Join-Path $root 'ClamAV'
if (Test-Path -LiteralPath $destination) { throw 'ClamAV directory already exists. Use Security in the browser to refresh signatures.' }
$work = Join-Path $root ([guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $work -Force | Out-Null
try {
    $package = 'clamav-1.5.5.win.x64'
    $zip = Join-Path $work 'scanner.zip'
    Invoke-WebRequest "https://github.com/Cisco-Talos/clamav/releases/download/clamav-1.5.5/$package.zip" -UseBasicParsing -OutFile $zip
    if ((Get-FileHash $zip -Algorithm SHA256).Hash -ne '90169f5e551010bfbd0208b50d9b2fa8988ef396cccbd46b0cc8cae03e22a4a4') { throw 'Unexpected ClamAV package hash' }
    Expand-Archive -LiteralPath $zip -DestinationPath $work
    $dir = Join-Path $work $package
    New-Item -ItemType Directory -Path "$dir\db" -Force | Out-Null
    @("DatabaseDirectory `"$dir\db`"",'DatabaseMirror database.clamav.net','ConnectTimeout 20','ReceiveTimeout 120') | Set-Content "$dir\freshclam.conf" -Encoding ASCII
    Push-Location $dir
    try {
        & .\freshclam.exe --config-file=freshclam.conf --quiet
        if ($LASTEXITCODE -ne 0) { throw 'Signature download failed' }
        Set-Content last-check OK
    } finally { Pop-Location }
    @("DatabaseDirectory `"$destination\db`"",'DatabaseMirror database.clamav.net','ConnectTimeout 20','ReceiveTimeout 120') | Set-Content "$dir\freshclam.conf" -Encoding ASCII
    [IO.Directory]::Move($dir,$destination)
    Write-Output 'Installed. Restart the browser to refresh the security panel.'
} finally { Remove-Item -LiteralPath $work -Recurse -Force }
