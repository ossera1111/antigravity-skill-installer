$ErrorActionPreference = "Stop"
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
  throw "csc.exe not found at $csc"
}

$dir = Split-Path -Parent $MyInvocation.MyCommand.Path
$src = Join-Path $dir "Program.cs"
$out = Join-Path $dir "AntigravitySkillsInstaller.exe"
$bundledDir = Join-Path $dir "bundled-skills"
$bundledZip = Join-Path $dir "bundled-skills.zip"

if (Test-Path $bundledZip) {
  Remove-Item -Force $bundledZip
}

$resourceArgs = @()
if (Test-Path $bundledDir) {
  Add-Type -AssemblyName System.IO.Compression.FileSystem
  [System.IO.Compression.ZipFile]::CreateFromDirectory($bundledDir, $bundledZip, [System.IO.Compression.CompressionLevel]::Optimal, $false)
  $resourceArgs += "/resource:$bundledZip,bundled-skills.zip"
}

& $csc /nologo /optimize+ /target:winexe /out:$out `
  /r:System.Windows.Forms.dll `
  /r:System.Drawing.dll `
  /r:System.Net.Http.dll `
  /r:System.IO.Compression.dll `
  /r:System.IO.Compression.FileSystem.dll `
  @resourceArgs `
  $src

if ($LASTEXITCODE -ne 0) {
  throw "Build failed with exit code $LASTEXITCODE"
}

if (Test-Path $bundledZip) {
  Remove-Item -Force $bundledZip
}

Get-Item $out | Select-Object FullName, Length, LastWriteTime | Format-Table -AutoSize
