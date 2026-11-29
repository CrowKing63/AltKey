Add-Type -AssemblyName System.Drawing

$rootPath = Split-Path -Parent $PSScriptRoot
$outputDir = Join-Path $rootPath "docs\assets\icon-concepts"
New-Item -ItemType Directory -Force -Path $outputDir | Out-Null

$ink            = [System.Drawing.Color]::FromArgb(255, 28, 25, 23)
$inkDeep        = [System.Drawing.Color]::FromArgb(255, 12, 10, 9)
$white          = [System.Drawing.Color]::FromArgb(255, 255, 255, 255)
$pastelLavender = [System.Drawing.Color]::FromArgb(255, 196, 181, 253)

function New-RoundedRectPath {
    param(
        [System.Drawing.RectangleF]$Rect,
        [float]$Radius
    )
    $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $diameter = $Radius * 2
    $path.AddArc($Rect.X, $Rect.Y, $diameter, $diameter, 180, 90)
    $path.AddArc($Rect.Right - $diameter, $Rect.Y, $diameter, $diameter, 270, 90)
    $path.AddArc($Rect.Right - $diameter, $Rect.Bottom - $diameter, $diameter, $diameter, 0, 90)
    $path.AddArc($Rect.X, $Rect.Bottom - $diameter, $diameter, $diameter, 90, 90)
    $path.CloseFigure()
    return $path
}

function Initialize-Canvas {
    param([int]$Size)
    $bitmap = [System.Drawing.Bitmap]::new($Size, $Size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $graphics.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
    $graphics.Clear([System.Drawing.Color]::Transparent)
    return @{ Bitmap = $bitmap; Graphics = $graphics }
}

function Add-Keycap {
    param(
        [System.Drawing.Graphics]$Graphics,
        [int]$Size,
        [System.Drawing.Color]$KeyFill,
        [System.Drawing.Color]$BaseFill
    )
    $silhouette = [System.Drawing.RectangleF]::new(0, 0, $Size, $Size)
    $basePath = New-RoundedRectPath -Rect $silhouette -Radius ($Size * 0.19)
    $baseBrush = [System.Drawing.SolidBrush]::new($BaseFill)
    $Graphics.FillPath($baseBrush, $basePath)
    $baseBrush.Dispose()
    $basePath.Dispose()

    $keyRect = [System.Drawing.RectangleF]::new(0, 0, $Size, $Size * 0.926)
    $keyPath = New-RoundedRectPath -Rect $keyRect -Radius ($Size * 0.19)
    $keyBrush = [System.Drawing.SolidBrush]::new($KeyFill)
    $Graphics.FillPath($keyBrush, $keyPath)
    $keyBrush.Dispose()
    $keyPath.Dispose()

    return $keyRect
}

function Add-AltLabel {
    param(
        [System.Drawing.Graphics]$Graphics,
        [int]$Size,
        [System.Drawing.RectangleF]$KeyRect,
        [System.Drawing.Color]$ColorAl,
        [System.Drawing.Color]$ColorT,
        [string]$FontFamily = "Segoe UI",
        [float]$SizeRatio = 0.436,
        [System.Drawing.FontStyle]$FontStyle = [System.Drawing.FontStyle]::Bold
    )
    $fontSize = $Size * $SizeRatio
    $font = [System.Drawing.Font]::new($FontFamily, $fontSize, $FontStyle, [System.Drawing.GraphicsUnit]::Pixel)
    $format = [System.Drawing.StringFormat]::new()

    $wFull = $Graphics.MeasureString([string]"Alt", [System.Drawing.Font]$font, [System.Drawing.SizeF]::Empty, [System.Drawing.StringFormat]$format).Width
    $startX = ($Size - $wFull) / 2
    $cellH = $font.GetHeight($Graphics)
    $y = $KeyRect.Y + ($KeyRect.Height - $cellH) / 2

    $brushAl = [System.Drawing.SolidBrush]::new($ColorAl)
    $brushT  = [System.Drawing.SolidBrush]::new($ColorT)
    $Graphics.DrawString([string]"Alt", [System.Drawing.Font]$font, [System.Drawing.Brush]$brushT, [float]$startX, [float]$y, [System.Drawing.StringFormat]$format)
    $Graphics.DrawString([string]"Al", [System.Drawing.Font]$font, [System.Drawing.Brush]$brushAl, [float]$startX, [float]$y, [System.Drawing.StringFormat]$format)

    $brushAl.Dispose()
    $brushT.Dispose()
    $format.Dispose()
    $font.Dispose()
}

function Save-MasterPng {
    param([int]$Size, [string]$OutputPath)
    $canvas = Initialize-Canvas -Size $Size
    $keyRect = Add-Keycap -Graphics $canvas.Graphics -Size $Size -KeyFill $ink -BaseFill $inkDeep
    Add-AltLabel -Graphics $canvas.Graphics -Size $Size -KeyRect $keyRect -ColorAl $pastelLavender -ColorT $white
    $canvas.Bitmap.Save($OutputPath, [System.Drawing.Imaging.ImageFormat]::Png)
    $canvas.Graphics.Dispose()
    $canvas.Bitmap.Dispose()
}

function Save-DownscaledPng {
    param([System.Drawing.Bitmap]$Master, [int]$Size, [string]$OutputPath)
    $bmp = [System.Drawing.Bitmap]::new($Size, $Size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.DrawImage($Master, 0, 0, $Size, $Size)
    $bmp.Save($OutputPath, [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose()
    $bmp.Dispose()
}

$overPath = Join-Path $outputDir "altkey-icon-final-1024.png"
Save-MasterPng -Size 1024 -OutputPath $overPath
$masterPath = Join-Path $outputDir "altkey-icon-final-512.png"
$over = [System.Drawing.Bitmap]::FromFile($overPath)
Save-DownscaledPng -Master $over -Size 512 -OutputPath $masterPath
$over.Dispose()
$master = [System.Drawing.Bitmap]::FromFile($masterPath)

$smallSizes = @(256, 48, 32, 16)
$pngPaths = @{ 512 = $masterPath }
foreach ($s in $smallSizes) {
    $p = Join-Path $outputDir ("altkey-icon-final-{0}.png" -f $s)
    Save-DownscaledPng -Master $master -Size $s -OutputPath $p
    $pngPaths[$s] = $p
}
$master.Dispose()

$icoSizes = @(16, 32, 48, 256)
$entries = @()
foreach ($s in $icoSizes) {
    $entries += @{ Size = $s; Bytes = [System.IO.File]::ReadAllBytes($pngPaths[$s]) }
}

$ms = New-Object System.IO.MemoryStream
$bw = New-Object System.IO.BinaryWriter($ms)
$bw.Write([uint16]0)
$bw.Write([uint16]1)
$bw.Write([uint16]$entries.Count)

$dataStart = 6 + ($entries.Count * 16)
$offsets = @()
$running = $dataStart
foreach ($e in $entries) {
    $offsets += $running
    $running += $e.Bytes.Length
}

for ($i = 0; $i -lt $entries.Count; $i++) {
    $e = $entries[$i]
    $dim = if ($e.Size -ge 256) { 0 } else { [byte]$e.Size }
    $bw.Write([byte]$dim)
    $bw.Write([byte]$dim)
    $bw.Write([byte]0)
    $bw.Write([byte]0)
    $bw.Write([uint16]1)
    $bw.Write([uint16]32)
    $bw.Write([uint32]$e.Bytes.Length)
    $bw.Write([uint32]$offsets[$i])
}

foreach ($e in $entries) {
    $bw.Write($e.Bytes)
}
$bw.Flush()
$icoBytes = $ms.ToArray()
$bw.Dispose()
$ms.Dispose()

$icoPath = Join-Path $outputDir "altkey-icon-final.ico"
[System.IO.File]::WriteAllBytes($icoPath, $icoBytes)

Write-Host ("Master 512 PNG : {0} ({1} bytes)" -f $masterPath, (Get-Item $masterPath).Length)
foreach ($s in $smallSizes) {
    Write-Host ("Downscaled {0,-3} : {1} ({2} bytes)" -f $s, $pngPaths[$s], (Get-Item $pngPaths[$s]).Length)
}
Write-Host ("ICO file       : {0} ({1} bytes, entries: {2})" -f $icoPath, $icoBytes.Length, ($icoSizes -join "/"))
