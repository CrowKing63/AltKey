
Add-Type -AssemblyName System.Drawing

$outDir = Join-Path $PSScriptRoot "..\AltKey\Assets"
New-Item -ItemType Directory -Force $outDir | Out-Null

function New-AltKeyBitmap([int]$size) {
    $bmp = [System.Drawing.Bitmap]::new($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g   = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode     = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
    $g.Clear([System.Drawing.Color]::Transparent)

    $radius  = [int]($size * 0.20)
    $bgBrush = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(255, 37, 99, 235))
    $rect    = [System.Drawing.Rectangle]::new(0, 0, $size - 1, $size - 1)
    $path    = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $path.AddArc($rect.X,                   $rect.Y,                   $radius*2, $radius*2, 180, 90)
    $path.AddArc($rect.Right - $radius*2,   $rect.Y,                   $radius*2, $radius*2, 270, 90)
    $path.AddArc($rect.Right - $radius*2,   $rect.Bottom - $radius*2,  $radius*2, $radius*2,   0, 90)
    $path.AddArc($rect.X,                   $rect.Bottom - $radius*2,  $radius*2, $radius*2,  90, 90)
    $path.CloseFigure()
    $g.FillPath($bgBrush, $path)

    if ($size -ge 32) {
        $fontSize  = [float]($size * 0.48)
        $font      = [System.Drawing.Font]::new("Segoe UI", $fontSize, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
        $textBrush = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::White)
        $label     = "A"
        $measured  = $g.MeasureString($label, $font)
        $x = ($size - $measured.Width)  / 2.0
        $y = ($size - $measured.Height) / 2.0
        $g.DrawString($label, $font, $textBrush, $x, $y)
        $font.Dispose()
        $textBrush.Dispose()
    } else {
        $dot = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::White)
        $ds  = [int]($size * 0.5)
        $dx  = ($size - $ds) / 2
        $dy  = ($size - $ds) / 2
        $g.FillRectangle($dot, $dx, $dy, $ds, $ds)
        $dot.Dispose()
    }

    $g.Dispose()
    $bgBrush.Dispose()
    $path.Dispose()
    return $bmp
}

$png256  = New-AltKeyBitmap 256
$pngPath = Join-Path $outDir "icon.png"
$png256.Save($pngPath, [System.Drawing.Imaging.ImageFormat]::Png)
$png256.Dispose()
Write-Host "Saved: $pngPath"

function Save-IcoDib([string]$icoPath, [int[]]$iconSizes) {
    $ms     = [System.IO.MemoryStream]::new()
    $writer = [System.IO.BinaryWriter]::new($ms)

    $bitmaps  = $iconSizes | ForEach-Object { New-AltKeyBitmap $_ }
    $dibStreams = [System.IO.MemoryStream[]]::new($bitmaps.Count)

    for ($i = 0; $i -lt $bitmaps.Count; $i++) {
        $bmp = $bitmaps[$i]
        $sz  = $iconSizes[$i]
        $ds  = [System.IO.MemoryStream]::new()
        $dw  = [System.IO.BinaryWriter]::new($ds)

        $dw.Write([uint32]40)
        $dw.Write([int32]$sz)
        $dw.Write([int32]($sz * 2))
        $dw.Write([uint16]1)
        $dw.Write([uint16]32)
        $dw.Write([uint32]0)
        $dw.Write([uint32]0)
        $dw.Write([int32]0)
        $dw.Write([int32]0)
        $dw.Write([uint32]0)
        $dw.Write([uint32]0)

        for ($row = $sz - 1; $row -ge 0; $row--) {
            for ($col = 0; $col -lt $sz; $col++) {
                $px = $bmp.GetPixel($col, $row)
                $dw.Write([byte]$px.B)
                $dw.Write([byte]$px.G)
                $dw.Write([byte]$px.R)
                $dw.Write([byte]$px.A)
            }
        }

        $andRowBytes = [int][Math]::Ceiling($sz / 8.0) * 4
        $andMask     = [byte[]]::new($andRowBytes * $sz)
        $dw.Write($andMask)

        $dw.Flush()
        $dibStreams[$i] = $ds
        $bitmaps[$i].Dispose()
    }

    $writer.Write([uint16]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]$iconSizes.Count)

    $dataOffset = [uint32](6 + 16 * $iconSizes.Count)
    for ($i = 0; $i -lt $iconSizes.Count; $i++) {
        $sz     = $iconSizes[$i]
        $szByte = if ($sz -eq 256) { [byte]0 } else { [byte]$sz }
        $writer.Write($szByte)
        $writer.Write($szByte)
        $writer.Write([byte]0)
        $writer.Write([byte]0)
        $writer.Write([uint16]1)
        $writer.Write([uint16]32)
        $writer.Write([uint32]$dibStreams[$i].Length)
        $writer.Write($dataOffset)
        $dataOffset += [uint32]$dibStreams[$i].Length
    }

    foreach ($ds in $dibStreams) {
        $ds.Position = 0
        $ds.CopyTo($ms)
        $ds.Dispose()
    }

    $writer.Flush()
    [System.IO.File]::WriteAllBytes($icoPath, $ms.ToArray())
    $ms.Dispose()
    $writer.Dispose()
}

$icoPath  = Join-Path $outDir "icon.ico"
$trayPath = Join-Path $outDir "tray-icon.ico"

Write-Host "Generating icon.ico..."
Save-IcoDib $icoPath  @(16, 32, 48, 256)
Write-Host "Saved: $icoPath"

Write-Host "Generating tray-icon.ico..."
Save-IcoDib $trayPath @(16, 32)
Write-Host "Saved: $trayPath"

Write-Host "Done." -ForegroundColor Green
