Add-Type -AssemblyName System.Drawing

$root   = Split-Path -Parent $PSScriptRoot
$master = Join-Path $root "docs\assets\icon-concepts\altkey-icon-final-512.png"
$toolsMaster = Join-Path $root "docs\assets\icon-concepts\altkey-tools-v1-lavender-slider.png"

function Downsample([string]$src, [int]$size) {
    $img = [System.Drawing.Image]::FromFile($src)
    $bmp = [System.Drawing.Bitmap]::new($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g   = [System.Drawing.Graphics]::FromImage($bmp)
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.SmoothingMode     = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
    $g.DrawImage($img, 0, 0, $size, $size)
    $g.Dispose(); $img.Dispose()
    return $bmp
}

function Save-IcoDib([string]$icoPath, [System.Drawing.Bitmap[]]$bitmaps) {
    $sizes  = @($bitmaps | ForEach-Object { $_.Width })
    $ms     = [System.IO.MemoryStream]::new()
    $writer = [System.IO.BinaryWriter]::new($ms)
    $dibStreams = [System.IO.MemoryStream[]]::new($bitmaps.Count)

    for ($i = 0; $i -lt $bitmaps.Count; $i++) {
        $bmp = $bitmaps[$i]; $sz = $sizes[$i]
        $ds  = [System.IO.MemoryStream]::new()
        $dw  = [System.IO.BinaryWriter]::new($ds)
        $dw.Write([uint32]40); $dw.Write([int32]$sz); $dw.Write([int32]($sz * 2))
        $dw.Write([uint16]1);  $dw.Write([uint16]32); $dw.Write([uint32]0)
        $dw.Write([uint32]0);  $dw.Write([int32]0);   $dw.Write([int32]0)
        $dw.Write([uint32]0);  $dw.Write([uint32]0)
        for ($row = $sz - 1; $row -ge 0; $row--) {
            for ($col = 0; $col -lt $sz; $col++) {
                $px = $bmp.GetPixel($col, $row)
                $dw.Write([byte]$px.B); $dw.Write([byte]$px.G); $dw.Write([byte]$px.R); $dw.Write([byte]$px.A)
            }
        }
        $andRowBytes = [int][Math]::Ceiling($sz / 8.0) * 4
        $dw.Write([byte[]]::new($andRowBytes * $sz))
        $dw.Flush()
        $dibStreams[$i] = $ds
        $bmp.Dispose()
    }

    $writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$sizes.Count)
    $dataOffset = [uint32](6 + 16 * $sizes.Count)
    for ($i = 0; $i -lt $sizes.Count; $i++) {
        $sz = $sizes[$i]
        $szByte = if ($sz -eq 256) { [byte]0 } else { [byte]$sz }
        $writer.Write($szByte); $writer.Write($szByte); $writer.Write([byte]0); $writer.Write([byte]0)
        $writer.Write([uint16]1); $writer.Write([uint16]32)
        $writer.Write([uint32]$dibStreams[$i].Length); $writer.Write([uint32]$dataOffset)
        $dataOffset += [uint32]$dibStreams[$i].Length
    }
    foreach ($ds in $dibStreams) { $ds.Position = 0; $ds.CopyTo($ms); $ds.Dispose() }
    $writer.Flush()
    [System.IO.File]::WriteAllBytes($icoPath, $ms.ToArray())
    $ms.Dispose(); $writer.Dispose()
}

Copy-Item (Join-Path $root "docs\assets\icon-concepts\altkey-icon-final.ico") (Join-Path $root "AltKey\Assets\icon.ico") -Force
Copy-Item $master (Join-Path $root "AltKey\Assets\icon.png") -Force
Write-Host "OK: AltKey\Assets\icon.ico, icon.png"

$t32 = Downsample $master 32
$t16 = Downsample $master 16
Save-IcoDib (Join-Path $root "AltKey\Assets\tray-icon.ico") @($t32, $t16)
Write-Host "OK: AltKey\Assets\tray-icon.ico (16/32)"

$logo = Downsample $master 256
$logo.Save((Join-Path $root "AltKey\Assets\logo.png"), [System.Drawing.Imaging.ImageFormat]::Png)
$logo.Dispose()
Write-Host "OK: AltKey\Assets\logo.png (256)"

$tpng = Downsample $toolsMaster 256
$tpng.Save((Join-Path $root "AltKey.Tools\Assets\tools-icon.png"), [System.Drawing.Imaging.ImageFormat]::Png)
$tpng.Dispose()
$b16 = Downsample $toolsMaster 16; $b32 = Downsample $toolsMaster 32
$b48 = Downsample $toolsMaster 48; $b256 = Downsample $toolsMaster 256
Save-IcoDib (Join-Path $root "AltKey.Tools\Assets\tools-icon.ico") @($b16, $b32, $b48, $b256)
Write-Host "OK: AltKey.Tools\Assets\tools-icon.png, tools-icon.ico"

$s150 = Downsample $master 150
$s150.Save((Join-Path $root "msix\Assets\Square150x150Logo.png"), [System.Drawing.Imaging.ImageFormat]::Png)
$s150.Dispose()
$s44 = Downsample $master 44
$s44.Save((Join-Path $root "msix\Assets\Square44x44Logo.png"), [System.Drawing.Imaging.ImageFormat]::Png)
$s44.Dispose()
$s50 = Downsample $master 50
$s50.Save((Join-Path $root "msix\Assets\StoreLogo.png"), [System.Drawing.Imaging.ImageFormat]::Png)
$s50.Dispose()
$s300 = Downsample $master 300
$s300.Save((Join-Path $root "msix\Assets\Square300x300Logo.png"), [System.Drawing.Imaging.ImageFormat]::Png)
$s300.Dispose()
Write-Host "OK: msix\Assets (150/44/50/300)"

Copy-Item $master (Join-Path $root "docs\assets\altkey-logo.png") -Force
Copy-Item $master (Join-Path $root "Wiki\AltKey.wiki\altkey-logo.png") -Force
Write-Host "OK: docs\assets\altkey-logo.png, Wiki\AltKey.wiki\altkey-logo.png"

Write-Host "Done." -ForegroundColor Green
