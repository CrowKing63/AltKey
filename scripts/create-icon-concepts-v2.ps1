Add-Type -AssemblyName System.Drawing

$rootPath = Split-Path -Parent $PSScriptRoot
$outputDir = Join-Path $rootPath "docs\assets\icon-concepts"

New-Item -ItemType Directory -Force -Path $outputDir | Out-Null

$teal  = [System.Drawing.Color]::FromArgb(255, 15, 118, 110)
$ink   = [System.Drawing.Color]::FromArgb(255, 28, 25, 23)
$inkDeep = [System.Drawing.Color]::FromArgb(255, 12, 10, 9)
$white = [System.Drawing.Color]::FromArgb(255, 255, 255, 255)

$gaGlyph = [string][char]0xAC00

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

function Add-FlatTile {
    param(
        [System.Drawing.Graphics]$Graphics,
        [int]$Size,
        [System.Drawing.Color]$Fill
    )
    $tileRect = [System.Drawing.RectangleF]::new($Size * 0.05, $Size * 0.05, $Size * 0.90, $Size * 0.90)
    $tilePath = New-RoundedRectPath -Rect $tileRect -Radius ($Size * 0.17)
    $brush = [System.Drawing.SolidBrush]::new($Fill)
    $Graphics.FillPath($brush, $tilePath)
    $brush.Dispose()
    $tilePath.Dispose()
}

function Add-CenteredGlyph {
    param(
        [System.Drawing.Graphics]$Graphics,
        [System.Drawing.RectangleF]$Rect,
        [string]$Glyph,
        [string]$FontFamily,
        [float]$FontSize,
        [System.Drawing.Color]$Color,
        [float]$YOffsetRatio = 0.0
    )
    $font = [System.Drawing.Font]::new($FontFamily, $FontSize, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
    $brush = [System.Drawing.SolidBrush]::new($Color)
    $format = [System.Drawing.StringFormat]::new()
    $format.Alignment = [System.Drawing.StringAlignment]::Center
    $format.LineAlignment = [System.Drawing.StringAlignment]::Center
    $drawRect = [System.Drawing.RectangleF]::new($Rect.X, $Rect.Y + ($Rect.Height * $YOffsetRatio), $Rect.Width, $Rect.Height)
    $Graphics.DrawString($Glyph, $font, $brush, $drawRect, $format)
    $format.Dispose()
    $brush.Dispose()
    $font.Dispose()
}

function Save-ConceptGa {
    param([string]$OutputPath)
    $size = 256
    $canvas = Initialize-Canvas -Size $size
    $graphics = $canvas.Graphics

    Add-FlatTile -Graphics $graphics -Size $size -Fill $teal
    Add-CenteredGlyph -Graphics $graphics -Rect ([System.Drawing.RectangleF]::new($size * 0.20, $size * 0.18, $size * 0.60, $size * 0.64)) `
        -Glyph $gaGlyph -FontFamily "Malgun Gothic" -FontSize ($size * 0.52) -Color $white

    $canvas.Bitmap.Save($OutputPath, [System.Drawing.Imaging.ImageFormat]::Png)
    $graphics.Dispose()
    $canvas.Bitmap.Dispose()
}

function Save-ConceptKeycap {
    param([string]$OutputPath)
    $size = 256
    $canvas = Initialize-Canvas -Size $size
    $graphics = $canvas.Graphics

    $baseRect = [System.Drawing.RectangleF]::new($size * 0.12, $size * 0.16, $size * 0.76, $size * 0.76)
    $basePath = New-RoundedRectPath -Rect $baseRect -Radius ($size * 0.15)
    $baseBrush = [System.Drawing.SolidBrush]::new($inkDeep)
    $graphics.FillPath($baseBrush, $basePath)
    $baseBrush.Dispose()
    $basePath.Dispose()

    $keyRect = [System.Drawing.RectangleF]::new($size * 0.12, $size * 0.11, $size * 0.76, $size * 0.76)
    $keyPath = New-RoundedRectPath -Rect $keyRect -Radius ($size * 0.15)
    $keyBrush = [System.Drawing.SolidBrush]::new($ink)
    $graphics.FillPath($keyBrush, $keyPath)
    $keyBrush.Dispose()
    $keyPath.Dispose()

    Add-CenteredGlyph -Graphics $graphics -Rect ([System.Drawing.RectangleF]::new($size * 0.12, $size * 0.13, $size * 0.76, $size * 0.72)) `
        -Glyph "Alt" -FontFamily "Segoe UI" -FontSize ($size * 0.30) -Color $white

    $canvas.Bitmap.Save($OutputPath, [System.Drawing.Imaging.ImageFormat]::Png)
    $graphics.Dispose()
    $canvas.Bitmap.Dispose()
}

function Save-ConceptSplit {
    param([string]$OutputPath)
    $size = 256
    $canvas = Initialize-Canvas -Size $size
    $graphics = $canvas.Graphics

    Add-FlatTile -Graphics $graphics -Size $size -Fill $ink

    $diagPolygon = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $diagPolygon.AddPolygon(@([System.Drawing.PointF]::new($size * 0.62, 0),
                              [System.Drawing.PointF]::new($size, 0),
                              [System.Drawing.PointF]::new($size, $size),
                              [System.Drawing.PointF]::new($size * 0.38, $size)))

    $tileRect = [System.Drawing.RectangleF]::new($size * 0.05, $size * 0.05, $size * 0.90, $size * 0.90)
    $squircle = New-RoundedRectPath -Rect $tileRect -Radius ($size * 0.17)

    $state = $graphics.Save()
    $graphics.SetClip($diagPolygon)
    $tealBrush = [System.Drawing.SolidBrush]::new($teal)
    $graphics.FillPath($tealBrush, $squircle)
    $graphics.Restore($state)

    $tealBrush.Dispose()
    $diagPolygon.Dispose()
    $squircle.Dispose()

    Add-CenteredGlyph -Graphics $graphics -Rect ([System.Drawing.RectangleF]::new($size * 0.13, $size * 0.20, $size * 0.42, $size * 0.60)) `
        -Glyph $gaGlyph -FontFamily "Malgun Gothic" -FontSize ($size * 0.40) -Color $white -YOffsetRatio 0.05
    Add-CenteredGlyph -Graphics $graphics -Rect ([System.Drawing.RectangleF]::new($size * 0.52, $size * 0.18, $size * 0.38, $size * 0.64)) `
        -Glyph "A" -FontFamily "Segoe UI" -FontSize ($size * 0.40) -Color $white

    $canvas.Bitmap.Save($OutputPath, [System.Drawing.Imaging.ImageFormat]::Png)
    $graphics.Dispose()
    $canvas.Bitmap.Dispose()
}

function Save-ConceptArc {
    param([string]$OutputPath)
    $size = 256
    $canvas = Initialize-Canvas -Size $size
    $graphics = $canvas.Graphics

    Add-FlatTile -Graphics $graphics -Size $size -Fill $teal

    $arcRect = [System.Drawing.RectangleF]::new($size * 0.19, $size * 0.19, $size * 0.62, $size * 0.62)
    $pen = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(230, 255, 255, 255), [float]($size * 0.085))
    $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $graphics.DrawArc($pen, $arcRect, 70, 250)
    $pen.Dispose()

    Add-CenteredGlyph -Graphics $graphics -Rect ([System.Drawing.RectangleF]::new($size * 0.25, $size * 0.18, $size * 0.50, $size * 0.64)) `
        -Glyph "A" -FontFamily "Segoe UI" -FontSize ($size * 0.44) -Color $white

    $canvas.Bitmap.Save($OutputPath, [System.Drawing.Imaging.ImageFormat]::Png)
    $graphics.Dispose()
    $canvas.Bitmap.Dispose()
}

function Save-ConceptTyping {
    param([string]$OutputPath)
    $size = 256
    $canvas = Initialize-Canvas -Size $size
    $graphics = $canvas.Graphics

    Add-FlatTile -Graphics $graphics -Size $size -Fill $ink

    $caretRect = [System.Drawing.RectangleF]::new($size * 0.26, $size * 0.27, $size * 0.10, $size * 0.46)
    $caretPath = New-RoundedRectPath -Rect $caretRect -Radius ($size * 0.05)
    $whiteBrush = [System.Drawing.SolidBrush]::new($white)
    $graphics.FillPath($whiteBrush, $caretPath)
    $caretPath.Dispose()

    foreach ($dotX in @(0.48, 0.62, 0.76)) {
        $dotRect = [System.Drawing.RectangleF]::new($size * $dotX - $size * 0.05, $size * 0.45, $size * 0.10, $size * 0.10)
        $graphics.FillEllipse($whiteBrush, $dotRect)
    }
    $whiteBrush.Dispose()

    $canvas.Bitmap.Save($OutputPath, [System.Drawing.Imaging.ImageFormat]::Png)
    $graphics.Dispose()
    $canvas.Bitmap.Dispose()
}

function Add-PreviewTile {
    param(
        [System.Drawing.Graphics]$Graphics,
        [System.Drawing.Image]$Image,
        [float]$X,
        [float]$Y,
        [float]$Width,
        [string]$Title,
        [string]$Subtitle
    )
    $cardRect = [System.Drawing.RectangleF]::new($X, $Y, $Width, 330)
    $cardPath = New-RoundedRectPath -Rect $cardRect -Radius 18
    $cardBrush = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(255, 255, 255, 255))
    $borderPen = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(60, 15, 23, 42), 1.5)
    $Graphics.FillPath($cardBrush, $cardPath)
    $Graphics.DrawPath($borderPen, $cardPath)

    $Graphics.DrawImage($Image, [System.Drawing.RectangleF]::new($X + ($Width - 160) / 2, $Y + 20, 160, 160))

    $samples = @(
        @{ Size = 32; Back = [System.Drawing.Color]::FromArgb(255, 241, 245, 249); CX = $X + $Width * 0.125 },
        @{ Size = 32; Back = [System.Drawing.Color]::FromArgb(255, 31, 41, 55);  CX = $X + $Width * 0.375 },
        @{ Size = 16; Back = [System.Drawing.Color]::FromArgb(255, 241, 245, 249); CX = $X + $Width * 0.625 },
        @{ Size = 16; Back = [System.Drawing.Color]::FromArgb(255, 31, 41, 55);  CX = $X + $Width * 0.875 }
    )
    foreach ($sample in $samples) {
        $backRect = [System.Drawing.RectangleF]::new($sample.CX - ($sample.Size + 12) / 2, $Y + 200 - 6, $sample.Size + 12, $sample.Size + 12)
        $backBrush = [System.Drawing.SolidBrush]::new($sample.Back)
        $Graphics.FillRectangle($backBrush, $backRect)
        $backBrush.Dispose()
        $Graphics.DrawImage($Image, [System.Drawing.RectangleF]::new($sample.CX - $sample.Size / 2, $Y + 200, $sample.Size, $sample.Size))
    }

    $titleFont = [System.Drawing.Font]::new("Segoe UI", 15, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
    $subtitleFont = [System.Drawing.Font]::new("Segoe UI", 11, [System.Drawing.FontStyle]::Regular, [System.Drawing.GraphicsUnit]::Pixel)
    $titleBrush = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(255, 17, 24, 39))
    $subBrush = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(255, 71, 85, 105))
    $Graphics.DrawString($Title, $titleFont, $titleBrush, $X + 18, $Y + 254)
    $Graphics.DrawString($Subtitle, $subtitleFont, $subBrush, [System.Drawing.RectangleF]::new($X + 18, $Y + 282, $Width - 36, 40))

    $subBrush.Dispose()
    $titleBrush.Dispose()
    $subtitleFont.Dispose()
    $titleFont.Dispose()
    $borderPen.Dispose()
    $cardBrush.Dispose()
    $cardPath.Dispose()
}

function Save-ConceptBoard {
    param(
        [string]$OutputPath,
        [string[]]$SourcePaths,
        [string[]]$Titles,
        [string[]]$Subtitles
    )
    $tileWidth = 232
    $gap = 12
    $margin = 34
    $boardWidth = $margin * 2 + $SourcePaths.Count * $tileWidth + ($SourcePaths.Count - 1) * $gap
    $bitmap = [System.Drawing.Bitmap]::new($boardWidth, 470, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $graphics.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit

    $backgroundBrush = [System.Drawing.Drawing2D.LinearGradientBrush]::new(
        [System.Drawing.PointF]::new(0, 0),
        [System.Drawing.PointF]::new($boardWidth, 470),
        [System.Drawing.Color]::FromArgb(255, 241, 245, 249),
        [System.Drawing.Color]::FromArgb(255, 226, 232, 240)
    )
    $graphics.FillRectangle($backgroundBrush, 0, 0, $boardWidth, 470)

    $titleFont = [System.Drawing.Font]::new("Segoe UI", 24, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
    $subtitleFont = [System.Drawing.Font]::new("Segoe UI", 12, [System.Drawing.FontStyle]::Regular, [System.Drawing.GraphicsUnit]::Pixel)
    $titleBrush = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(255, 17, 24, 39))
    $subtitleBrush = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(255, 71, 85, 105))
    $graphics.DrawString("AltKey Icon Concepts v2", $titleFont, $titleBrush, 34, 24)
    $graphics.DrawString("Flat directions + 32px / 16px readability check on light and dark surfaces", $subtitleFont, $subtitleBrush, 36, 62)

    for ($i = 0; $i -lt $SourcePaths.Count; $i++) {
        $image = [System.Drawing.Image]::FromFile($SourcePaths[$i])
        Add-PreviewTile -Graphics $graphics -Image $image -X ($margin + ($i * ($tileWidth + $gap))) -Y 96 -Width $tileWidth `
            -Title $Titles[$i] -Subtitle $Subtitles[$i]
        $image.Dispose()
    }

    $subtitleBrush.Dispose()
    $titleBrush.Dispose()
    $subtitleFont.Dispose()
    $titleFont.Dispose()
    $backgroundBrush.Dispose()

    $bitmap.Save($OutputPath, [System.Drawing.Imaging.ImageFormat]::Png)
    $graphics.Dispose()
    $bitmap.Dispose()
}

$c1 = Join-Path $outputDir "altkey-icon-v2-1-ga-monogram.png"
$c2 = Join-Path $outputDir "altkey-icon-v2-2-alt-keycap.png"
$c3 = Join-Path $outputDir "altkey-icon-v2-3-ga-a-split.png"
$c4 = Join-Path $outputDir "altkey-icon-v2-4-flat-a-arc.png"
$c5 = Join-Path $outputDir "altkey-icon-v2-5-typing-rhythm.png"
$board = Join-Path $outputDir "altkey-icon-v2-board.png"

Save-ConceptGa -OutputPath $c1
Save-ConceptKeycap -OutputPath $c2
Save-ConceptSplit -OutputPath $c3
Save-ConceptArc -OutputPath $c4
Save-ConceptTyping -OutputPath $c5
Save-ConceptBoard -OutputPath $board `
    -SourcePaths @($c1, $c2, $c3, $c4, $c5) `
    -Titles @("Ga Monogram", "Alt Keycap", "Ga/A Split", "Flat A + Arc", "Typing Rhythm") `
    -Subtitles @(
        "Korean-first identity: a single Hangul syllable on flat deep teal",
        "The icon is a keyboard key labeled 'Alt'",
        "Diagonal split: ga on ink, A on teal — the toggle made visible",
        "Keeps the A mark, replaces double arrows with one open arc",
        "Abstract caret + dots: the act of typing, no letter"
    )

Write-Host "Saved: $c1"
Write-Host "Saved: $c2"
Write-Host "Saved: $c3"
Write-Host "Saved: $c4"
Write-Host "Saved: $c5"
Write-Host "Saved: $board"
