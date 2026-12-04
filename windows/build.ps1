<#
.SYNOPSIS
  Builds CTRL-Setup.exe: the CTRL installer and tray app, with Node.js and the agent inside.

.DESCRIPTION
  Runs on Windows with Node.js and npm on PATH. The C# compiler comes with .NET Framework 4.x, which every
  Windows 10/11 PC has, so no SDK is needed. The node.exe on PATH is the one bundled in the setup, together
  with the LICENSE file next to it (the official zip from nodejs.org has it; actions/setup-node uses that zip).
  GitHub Actions runs this for every release: see ../.github/workflows/release.yml.

  Output: windows/dist/CTRL-Setup.exe and windows/dist/CTRL-Setup.exe.sha256

.PARAMETER Version
  The version to stamp, like 1.2.0 (a leading "v" is fine). Defaults to the version in agent/package.json.

.PARAMETER SkipNodeLicense
  For local test builds only: build even though Node's LICENSE file is not next to node.exe (the Node.js MSI
  installer doesn't add it). Don't publish such a build.

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File windows\build.ps1 -SkipNodeLicense
#>
param(
  [string]$Version,
  [switch]$SkipNodeLicense
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 3
$debug = $false   # true: print every compiler and npm command with its full output

$root = $PSScriptRoot
$agentDir = Join-Path $root 'agent'
$appDir = Join-Path $root 'app'
$work = Join-Path $root '.build'
$payload = Join-Path $work 'payload'
$dist = Join-Path $root 'dist'

function Write-Step([string]$Text) { Write-Host "==> $Text" -ForegroundColor Cyan }
function Write-Detail([string]$Text) { if ($debug) { Write-Host "    $Text" -ForegroundColor DarkGray } }

# Runs a command-line tool; its output only shows when it fails (or with $debug).
function Invoke-Tool([string]$Exe, [string[]]$Arguments) {
  Write-Detail "$Exe $($Arguments -join ' ')"
  $previous = $ErrorActionPreference
  $ErrorActionPreference = 'Continue' # npm writes warnings to stderr; the exit code decides
  try {
    $output = & $Exe @Arguments 2>&1 | ForEach-Object { "$_" }
    $code = $LASTEXITCODE
  } finally {
    $ErrorActionPreference = $previous
  }
  if ($debug -or $code -ne 0) { $output | ForEach-Object { Write-Host "    $_" } }
  if ($code -ne 0) { throw "$([IO.Path]::GetFileName($Exe)) failed (exit code $code)" }
}

function Write-Utf8([string]$Path, [string]$Text) {
  [IO.File]::WriteAllText($Path, $Text, (New-Object Text.UTF8Encoding $false)) # no BOM: JSON.parse rejects it
}

# Version attributes for a C# build; csc turns them into the exe's file version information.
function Write-AssemblyInfo([string]$Path, [string]$Title) {
  $lines = @(
    "[assembly: System.Reflection.AssemblyVersion(`"$fileVersion`")]",
    "[assembly: System.Reflection.AssemblyFileVersion(`"$fileVersion`")]",
    "[assembly: System.Reflection.AssemblyInformationalVersion(`"$Version`")]"
  )
  if ($Title) {
    $lines += "[assembly: System.Reflection.AssemblyTitle(`"$Title`")]"
    $lines += '[assembly: System.Reflection.AssemblyProduct("CTRL")]'
    $lines += '[assembly: System.Reflection.AssemblyCompany("CTRL")]'
  }
  Write-Utf8 $Path (($lines -join "`r`n") + "`r`n")
}

# --- Icon: a multi-size .ico made from the logo (small sizes as bitmaps, 256 px as PNG) -----------------

function Get-PngBytes([Drawing.Bitmap]$Bitmap) {
  $stream = New-Object IO.MemoryStream
  try {
    $Bitmap.Save($stream, [Drawing.Imaging.ImageFormat]::Png)
    return , $stream.ToArray()
  } finally { $stream.Dispose() }
}

function Get-DibBytes([Drawing.Bitmap]$Bitmap) {
  $w = $Bitmap.Width
  $h = $Bitmap.Height
  $rect = New-Object Drawing.Rectangle 0, 0, $w, $h
  $data = $Bitmap.LockBits($rect, [Drawing.Imaging.ImageLockMode]::ReadOnly, [Drawing.Imaging.PixelFormat]::Format32bppArgb)
  try {
    $stride = $data.Stride
    $pixels = New-Object byte[] ($stride * $h)
    [Runtime.InteropServices.Marshal]::Copy($data.Scan0, $pixels, 0, $pixels.Length)
  } finally { $Bitmap.UnlockBits($data) }

  $maskStride = [int][Math]::Ceiling($w / 32.0) * 4
  $stream = New-Object IO.MemoryStream
  $writer = New-Object IO.BinaryWriter -ArgumentList $stream
  try {
    # BITMAPINFOHEADER; the height counts the colour rows and the (empty) transparency mask rows
    $writer.Write([int]40); $writer.Write([int]$w); $writer.Write([int]($h * 2))
    $writer.Write([int16]1); $writer.Write([int16]32); $writer.Write([int]0)
    $writer.Write([int]($w * 4 * $h + $maskStride * $h))
    $writer.Write([int]0); $writer.Write([int]0); $writer.Write([int]0); $writer.Write([int]0)
    for ($y = $h - 1; $y -ge 0; $y--) { $writer.Write($pixels, $y * $stride, $w * 4) } # bottom-up BGRA
    $writer.Write((New-Object byte[] ($maskStride * $h)))
    $writer.Flush()
    return , $stream.ToArray()
  } finally { $writer.Dispose() }
}

function New-IconFile([string]$Png, [string]$Path) {
  Add-Type -AssemblyName System.Drawing
  $sizes = @(16, 20, 24, 32, 40, 48, 64, 256)
  $frames = New-Object 'System.Collections.Generic.List[byte[]]'
  $source = [Drawing.Image]::FromFile($Png)
  try {
    foreach ($size in $sizes) {
      $bitmap = New-Object Drawing.Bitmap -ArgumentList $size, $size, ([Drawing.Imaging.PixelFormat]::Format32bppArgb)
      try {
        $g = [Drawing.Graphics]::FromImage($bitmap)
        $attributes = New-Object Drawing.Imaging.ImageAttributes
        try {
          $g.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
          $g.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::HighQuality
          $g.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::HighQuality
          $g.CompositingQuality = [Drawing.Drawing2D.CompositingQuality]::HighQuality
          $attributes.SetWrapMode([Drawing.Drawing2D.WrapMode]::TileFlipXY) # no dark fringe at the edges
          $target = New-Object Drawing.Rectangle 0, 0, $size, $size
          $g.DrawImage($source, $target, 0, 0, $source.Width, $source.Height, [Drawing.GraphicsUnit]::Pixel, $attributes)
        } finally {
          $attributes.Dispose()
          $g.Dispose()
        }
        if ($size -ge 256) { $frames.Add((Get-PngBytes $bitmap)) } else { $frames.Add((Get-DibBytes $bitmap)) }
      } finally { $bitmap.Dispose() }
    }
  } finally { $source.Dispose() }

  $file = [IO.File]::Create($Path)
  $writer = New-Object IO.BinaryWriter -ArgumentList $file
  try {
    $writer.Write([int16]0); $writer.Write([int16]1); $writer.Write([int16]$frames.Count)
    $offset = 6 + 16 * $frames.Count
    for ($i = 0; $i -lt $frames.Count; $i++) {
      $dimension = if ($sizes[$i] -ge 256) { 0 } else { $sizes[$i] } # 0 means 256
      $writer.Write([byte]$dimension); $writer.Write([byte]$dimension)
      $writer.Write([byte]0); $writer.Write([byte]0)
      $writer.Write([int16]1); $writer.Write([int16]32)
      $writer.Write([int]$frames[$i].Length); $writer.Write([int]$offset)
      $offset += $frames[$i].Length
    }
    foreach ($frame in $frames) { $writer.Write($frame) }
  } finally { $writer.Dispose() }
}

# --- Zip with forward-slash entry names, whatever PowerShell version runs this --------------------------

function New-Zip([string]$Folder, [string]$Path) {
  Add-Type -AssemblyName System.IO.Compression
  $base = (Resolve-Path $Folder).ProviderPath.TrimEnd('\') + '\'
  $stream = [IO.File]::Create($Path)
  try {
    $zip = New-Object IO.Compression.ZipArchive -ArgumentList $stream, ([IO.Compression.ZipArchiveMode]::Create)
    try {
      foreach ($file in (Get-ChildItem $Folder -Recurse -File | Sort-Object FullName)) {
        $name = $file.FullName.Substring($base.Length).Replace('\', '/')
        $entry = $zip.CreateEntry($name, [IO.Compression.CompressionLevel]::Optimal)
        $entry.LastWriteTime = $file.LastWriteTime
        $in = $file.OpenRead()
        $out = $entry.Open()
        try { $in.CopyTo($out) } finally { $out.Dispose(); $in.Dispose() }
      }
    } finally { $zip.Dispose() }
  } finally { $stream.Dispose() }
}

# --- Checks ---------------------------------------------------------------------------------------------

if (-not $Version) { $Version = (Get-Content (Join-Path $agentDir 'package.json') -Raw | ConvertFrom-Json).version }
$Version = $Version.TrimStart('v')
if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw "The version must look like 1.2.3, not '$Version'." }
$fileVersion = "$Version.0"

$csc = @(
  (Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'),
  (Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe')
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $csc) { throw 'csc.exe not found: .NET Framework 4.x is missing.' }

$nodeExe = (Get-Command node.exe -CommandType Application | Select-Object -First 1).Source
$npm = (Get-Command npm.cmd -CommandType Application | Select-Object -First 1).Source
$nodeVersion = (& $nodeExe --version).Trim()
$nodeLicense = Join-Path (Split-Path $nodeExe) 'LICENSE'
if (-not (Test-Path $nodeLicense)) {
  if (-not $SkipNodeLicense) {
    throw "Node's LICENSE file isn't next to $nodeExe. Use Node.js from the official zip (actions/setup-node does), or pass -SkipNodeLicense for a local test build."
  }
  Write-Warning "Node's LICENSE file is missing: this build is for local testing only. Don't publish it."
}
Write-Detail "csc: $csc"
Write-Detail "node: $nodeExe ($nodeVersion), npm: $npm"

# --- Build ----------------------------------------------------------------------------------------------

Write-Step "Building CTRL $Version with Node.js $nodeVersion"
if (Test-Path $work) { Remove-Item $work -Recurse -Force }
$stage = Join-Path $payload 'agent'
New-Item -ItemType Directory -Force $dist, (Join-Path $stage 'native\bin'), (Join-Path $stage 'assets'), (Join-Path $payload 'node') | Out-Null

Write-Step 'Making the icon'
$icon = Join-Path $work 'ctrl.ico'
New-IconFile -Png (Join-Path $agentDir 'assets\logo.png') -Path $icon

Write-Step 'Staging the agent'
Copy-Item (Join-Path $agentDir 'src') $stage -Recurse
Copy-Item (Join-Path $agentDir 'package-lock.json') $stage
Copy-Item (Join-Path $agentDir 'assets\logo.png') (Join-Path $stage 'assets')
Copy-Item $icon (Join-Path $stage 'assets')
$packageJson = Get-Content (Join-Path $agentDir 'package.json') -Raw
$packageJson = ([regex]'"version"\s*:\s*"[^"]*"').Replace($packageJson, "`"version`": `"$Version`"", 1)
Write-Utf8 (Join-Path $stage 'package.json') $packageJson

Write-Step 'Installing the agent dependencies'
Push-Location $stage
try {
  Invoke-Tool $npm @('ci', '--omit=dev', '--ignore-scripts', '--no-audit', '--no-fund', '--loglevel=error')
} finally { Pop-Location }
$bin = Join-Path $stage 'node_modules\.bin'
if (Test-Path $bin) { Remove-Item $bin -Recurse -Force }

Write-Step 'Compiling CtrlHelper.exe'
$helperInfo = Join-Path $work 'HelperInfo.cs'
Write-AssemblyInfo $helperInfo 'CTRL helper'
Invoke-Tool $csc @(
  '/nologo', '/optimize+', '/target:exe', '/platform:anycpu', '/r:System.Drawing.dll', "/win32icon:$icon",
  "/out:$(Join-Path $stage 'native\bin\CtrlHelper.exe')", (Join-Path $agentDir 'native\CtrlHelper.cs'), $helperInfo
)

Write-Step 'Compiling CTRL.exe'
$appInfo = Join-Path $work 'AppInfo.cs'
Write-AssemblyInfo $appInfo ''
$appArgs = @(
  '/nologo', '/optimize+', '/target:winexe', '/platform:anycpu', "/win32icon:$icon",
  "/win32manifest:$(Join-Path $appDir 'CTRL.manifest')",
  '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll', '/r:System.IO.Compression.dll'
)
Invoke-Tool $csc ($appArgs + @("/out:$(Join-Path $payload 'CTRL.exe')", (Join-Path $appDir 'CTRL.cs'), $appInfo))

Write-Step 'Adding Node.js'
Copy-Item $nodeExe (Join-Path $payload 'node\node.exe')
if (Test-Path $nodeLicense) { Copy-Item $nodeLicense (Join-Path $payload 'node\LICENSE') }

Write-Step 'Packing'
$zipPath = Join-Path $work 'payload.zip'
New-Zip $payload $zipPath

Write-Step 'Compiling CTRL-Setup.exe'
$setupExe = Join-Path $dist 'CTRL-Setup.exe'
Invoke-Tool $csc ($appArgs + @('/define:SETUP', "/resource:$zipPath,payload.zip", "/out:$setupExe", (Join-Path $appDir 'CTRL.cs'), $appInfo))

$hash = (Get-FileHash $setupExe -Algorithm SHA256).Hash.ToLowerInvariant()
[IO.File]::WriteAllText((Join-Path $dist 'CTRL-Setup.exe.sha256'), "$hash  CTRL-Setup.exe`n")
$megabytes = (Get-Item $setupExe).Length / 1MB
Write-Host ('Built {0} ({1:N1} MB)' -f $setupExe, $megabytes) -ForegroundColor Green
Write-Host "SHA-256 $hash"
