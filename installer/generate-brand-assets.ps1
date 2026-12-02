$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$projectRoot = Split-Path -Parent $PSScriptRoot
$dist = Join-Path $projectRoot 'dist'
$sizes = @(16, 32, 48, 256)
$images = @()

foreach ($size in $sizes) {
    $bitmap = New-Object System.Drawing.Bitmap($size, $size)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.Clear([System.Drawing.Color]::FromArgb(7, 17, 31))

    $scale = $size / 64.0
    $blue = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(23, 119, 255))
    $cyan = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(25, 194, 230))
    $radius = [Math]::Max(1, [int](3 * $scale))

    function Add-RoundedTile([float]$x, [float]$y, [float]$w, [float]$h, $brush) {
        $path = New-Object System.Drawing.Drawing2D.GraphicsPath
        $diameter = [float]($radius * 2)
        $path.AddArc($x, $y, $diameter, $diameter, 180, 90)
        $path.AddArc($x + $w - $diameter, $y, $diameter, $diameter, 270, 90)
        $path.AddArc($x + $w - $diameter, $y + $h - $diameter, $diameter, $diameter, 0, 90)
        $path.AddArc($x, $y + $h - $diameter, $diameter, $diameter, 90, 90)
        $path.CloseFigure()
        $graphics.FillPath($brush, $path)
        $path.Dispose()
    }

    Add-RoundedTile (13 * $scale) (12 * $scale) (16 * $scale) (40 * $scale) $blue
    Add-RoundedTile (34 * $scale) (12 * $scale) (17 * $scale) (17 * $scale) $blue
    Add-RoundedTile (34 * $scale) (35 * $scale) (17 * $scale) (17 * $scale) $cyan

    $stream = New-Object System.IO.MemoryStream
    $bitmap.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
    $images += ,$stream.ToArray()
    if ($size -eq 256) {
        $bitmap.Save((Join-Path $dist 'launchkit-icon.png'), [System.Drawing.Imaging.ImageFormat]::Png)
    }
    $blue.Dispose()
    $cyan.Dispose()
    $graphics.Dispose()
    $bitmap.Dispose()
}

$iconPath = Join-Path $dist 'launchkit.ico'
$file = [System.IO.File]::Create($iconPath)
$writer = New-Object System.IO.BinaryWriter($file)
$writer.Write([UInt16]0)
$writer.Write([UInt16]1)
$writer.Write([UInt16]$images.Count)
$offset = 6 + (16 * $images.Count)
for ($i = 0; $i -lt $images.Count; $i++) {
    $size = $sizes[$i]
    $writer.Write([Byte]$(if ($size -eq 256) { 0 } else { $size }))
    $writer.Write([Byte]$(if ($size -eq 256) { 0 } else { $size }))
    $writer.Write([Byte]0)
    $writer.Write([Byte]0)
    $writer.Write([UInt16]1)
    $writer.Write([UInt16]32)
    $writer.Write([UInt32]$images[$i].Length)
    $writer.Write([UInt32]$offset)
    $offset += $images[$i].Length
}
foreach ($image in $images) { $writer.Write($image) }
$writer.Dispose()
$file.Dispose()

Write-Output $iconPath
