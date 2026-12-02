Add-Type -AssemblyName System.Drawing

function Create-RoundedRectPath([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2.0
    $path.AddArc($x, $y, $d, $d, [float]180.0, [float]90.0)
    $path.AddArc(([float]($x + $w - $d)), $y, $d, $d, [float]270.0, [float]90.0)
    $path.AddArc(([float]($x + $w - $d)), ([float]($y + $h - $d)), $d, $d, [float]0.0, [float]90.0)
    $path.AddArc($x, ([float]($y + $h - $d)), $d, $d, [float]90.0, [float]90.0)
    $path.CloseFigure()
    return $path
}

function Generate-CardFace([string]$filePath, [System.Drawing.Color]$colTop, [System.Drawing.Color]$colBottom) {
    [int]$w = 360
    [int]$h = 540
    $bmp = New-Object System.Drawing.Bitmap($w, $h, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality

    $cardPath = Create-RoundedRectPath 3.0 3.0 ([float]($w - 6.0)) ([float]($h - 6.0)) 32.0

    # 1. Fill card face with rich gradient
    $pTop = New-Object System.Drawing.PointF([float]0.0, [float]0.0)
    $pBot = New-Object System.Drawing.PointF([float]$w, [float]$h)
    $faceBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush($pTop, $pBot, $colTop, $colBottom)
    $g.FillPath($faceBrush, $cardPath)
    $faceBrush.Dispose()

    # 2. Metallic Gold Outer Border
    $goldTop = [System.Drawing.Color]::FromArgb(255, 255, 242, 170)
    $goldBot = [System.Drawing.Color]::FromArgb(255, 205, 148, 32)
    $goldBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush($pTop, $pBot, $goldTop, $goldBot)
    $borderPen = New-Object System.Drawing.Pen($goldBrush, [float]6.0)
    $g.DrawPath($borderPen, $cardPath)
    $borderPen.Dispose()
    $goldBrush.Dispose()

    # 3. Subtle dark inner bevel line for depth
    $innerPath = Create-RoundedRectPath 6.0 6.0 ([float]($w - 12.0)) ([float]($h - 12.0)) 26.0
    $bevelPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(70, 0, 0, 0), [float]1.5)
    $g.DrawPath($bevelPen, $innerPath)
    $bevelPen.Dispose()
    $innerPath.Dispose()

    # 4. Tilted Center White Swoosh Oval (UNO style)
    $state = $g.Save()
    $g.TranslateTransform(([float]($w / 2.0)), ([float]($h / 2.0)))
    $g.RotateTransform([float]-25.0)

    # Ellipse dimensions: 196 wide x 316 tall
    [float]$ew = 196.0
    [float]$eh = 316.0
    [float]$ex = -$ew / 2.0
    [float]$ey = -$eh / 2.0

    # Soft drop shadows behind swoosh
    for ($s = 4; $s -ge 1; $s--) {
        [int]$alpha = 16 + (4 - $s) * 6
        $sBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb($alpha, 0, 0, 0))
        [float]$soff = $s * 2.0
        $g.FillEllipse($sBrush, [float]($ex + 2.0), [float]($ey + 4.0 + $soff), [float]($ew + $soff), [float]($eh + $soff))
        $sBrush.Dispose()
    }

    # Pure White Swoosh with subtle ambient gradient
    $swooshTop = [System.Drawing.Color]::FromArgb(255, 255, 255, 255)
    $swooshBot = [System.Drawing.Color]::FromArgb(255, 242, 245, 250)
    $sp1 = New-Object System.Drawing.PointF([float]0.0, [float]$ey)
    $sp2 = New-Object System.Drawing.PointF([float]0.0, [float]($ey + $eh))
    $swooshBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush($sp1, $sp2, $swooshTop, $swooshBot)
    $g.FillEllipse($swooshBrush, $ex, $ey, $ew, $eh)
    $swooshBrush.Dispose()

    # Subtle inner edge rim on swoosh
    $rimPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(120, 218, 224, 235), [float]2.0)
    $g.DrawEllipse($rimPen, $ex, $ey, $ew, $eh)
    $rimPen.Dispose()

    $g.Restore($state)
    $cardPath.Dispose()
    $g.Dispose()

    $bmp.Save($filePath, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    Write-Host "Created: $filePath"
}

function Generate-CardBack([string]$filePath) {
    [int]$w = 360
    [int]$h = 540
    $bmp = New-Object System.Drawing.Bitmap($w, $h, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality

    $cardPath = Create-RoundedRectPath 3.0 3.0 ([float]($w - 6.0)) ([float]($h - 6.0)) 32.0

    # Midnight navy gradient
    $pTop = New-Object System.Drawing.PointF([float]0.0, [float]0.0)
    $pBot = New-Object System.Drawing.PointF([float]$w, [float]$h)
    $navyTop = [System.Drawing.Color]::FromArgb(255, 12, 28, 54)
    $navyBot = [System.Drawing.Color]::FromArgb(255, 4, 10, 20)
    $bgBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush($pTop, $pBot, $navyTop, $navyBot)
    $g.FillPath($bgBrush, $cardPath)
    $bgBrush.Dispose()

    # Outer Gold Border
    $goldTop = [System.Drawing.Color]::FromArgb(255, 255, 242, 170)
    $goldBot = [System.Drawing.Color]::FromArgb(255, 205, 148, 32)
    $goldBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush($pTop, $pBot, $goldTop, $goldBot)
    $borderPen = New-Object System.Drawing.Pen($goldBrush, [float]6.0)
    $g.DrawPath($borderPen, $cardPath)
    $borderPen.Dispose()

    # Inner Gold Border
    $innerPath = Create-RoundedRectPath 12.0 12.0 ([float]($w - 24.0)) ([float]($h - 24.0)) 22.0
    $innerPen = New-Object System.Drawing.Pen($goldBrush, [float]2.0)
    $g.DrawPath($innerPen, $innerPath)
    $innerPen.Dispose()
    $innerPath.Dispose()

    # Center Tilted Gold Orbit Ring
    $state = $g.Save()
    $g.TranslateTransform(([float]($w / 2.0)), ([float]($h / 2.0)))
    $g.RotateTransform([float]-25.0)

    [float]$ew = 180.0
    [float]$eh = 290.0
    [float]$ex = -$ew / 2.0
    [float]$ey = -$eh / 2.0

    # Glow shadow behind ring
    $glowPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(50, 255, 200, 50), [float]12.0)
    $g.DrawEllipse($glowPen, $ex, $ey, $ew, $eh)
    $glowPen.Dispose()

    # Gold Orbit Ring
    $ringPen = New-Object System.Drawing.Pen($goldBrush, [float]5.0)
    $g.DrawEllipse($ringPen, $ex, $ey, $ew, $eh)
    $ringPen.Dispose()

    $g.Restore($state)

    # Gold Logo Text "FLIPORA" across center
    $fontFamily = [System.Drawing.FontFamily]::GenericSansSerif
    $font = New-Object System.Drawing.Font($fontFamily, [float]36.0, [System.Drawing.FontStyle]::Bold)
    $format = New-Object System.Drawing.StringFormat
    $format.Alignment = [System.Drawing.StringAlignment]::Center
    $format.LineAlignment = [System.Drawing.StringAlignment]::Center

    # Text shadow
    $shadowBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(180, 0, 0, 0))
    $textRectShadow = New-Object System.Drawing.RectangleF([float]0.0, [float]2.0, [float]$w, [float]$h)
    $g.DrawString("FLIPORA", $font, $shadowBrush, $textRectShadow, $format)
    $shadowBrush.Dispose()

    # Text gold fill
    $textRect = New-Object System.Drawing.RectangleF([float]0.0, [float]0.0, [float]$w, [float]$h)
    $g.DrawString("FLIPORA", $font, $goldBrush, $textRect, $format)

    $font.Dispose()
    $goldBrush.Dispose()
    $cardPath.Dispose()
    $g.Dispose()

    $bmp.Save($filePath, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    Write-Host "Created: $filePath"
}

function Generate-TimerRing([string]$filePath) {
    [int]$size = 512
    $bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality

    # Ring radius 224, thickness 28 (inner 210, outer 238)
    $ringPen = New-Object System.Drawing.Pen([System.Drawing.Color]::White, [float]28.0)
    $g.DrawEllipse($ringPen, [float]32.0, [float]32.0, [float]($size - 64.0), [float]($size - 64.0))
    $ringPen.Dispose()

    $g.Dispose()
    $bmp.Save($filePath, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    Write-Host "Created: $filePath"
}

$cardsDir = "Assets\Art\Sprites\Cards"
$spritesDir = "Assets\Art\Sprites"
if (-not (Test-Path $cardsDir)) { New-Item -ItemType Directory -Path $cardsDir -Force | Out-Null }

# Red: #DE1E28 to #8C0A10
Generate-CardFace "$cardsDir\Card_Red.png" ([System.Drawing.Color]::FromArgb(255, 222, 30, 40)) ([System.Drawing.Color]::FromArgb(255, 140, 10, 16))

# Yellow: #FFC000 to #D47800
Generate-CardFace "$cardsDir\Card_Yellow.png" ([System.Drawing.Color]::FromArgb(255, 255, 192, 0)) ([System.Drawing.Color]::FromArgb(255, 212, 120, 0))

# Green: #00A84C to #006028
Generate-CardFace "$cardsDir\Card_Green.png" ([System.Drawing.Color]::FromArgb(255, 0, 168, 76)) ([System.Drawing.Color]::FromArgb(255, 0, 96, 40))

# Blue: #006ADC to #003C88
Generate-CardFace "$cardsDir\Card_Blue.png" ([System.Drawing.Color]::FromArgb(255, 0, 106, 220)) ([System.Drawing.Color]::FromArgb(255, 0, 60, 136))

# Wild: #1E222C to #0C0E12
Generate-CardFace "$cardsDir\Card_Wild.png" ([System.Drawing.Color]::FromArgb(255, 30, 34, 44)) ([System.Drawing.Color]::FromArgb(255, 12, 14, 18))

# Card Back Flipora
Generate-CardBack "$cardsDir\Card_Back_Flipora.png"
Copy-Item "$cardsDir\Card_Back_Flipora.png" "$spritesDir\Card_Back_Flipora.png" -Force

# Smooth Timer Ring
Generate-TimerRing "$spritesDir\Sprite_TimerRing.png"

Write-Host "All Luxury Textures successfully generated!"
