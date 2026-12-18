Add-Type -AssemblyName System.Drawing

$out = "C:\Users\Lenovo\Desktop\开发\工具\数字像素预览.png"
$base = New-Object System.Drawing.Bitmap 480, 220
$g = [System.Drawing.Graphics]::FromImage($base)
$g.Clear([System.Drawing.Color]::FromArgb(28, 31, 35))
$g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::SingleBitPerPixelGridFit

$white = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 255, 244))
$black = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::Black)
$muted = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(180, 188, 174))
$bigFont = New-Object System.Drawing.Font("SimSun", 28, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
$smallFont = New-Object System.Drawing.Font("SimSun", 15, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
$labelFont = New-Object System.Drawing.Font("SimSun", 13, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
$center = New-Object System.Drawing.StringFormat
$center.Alignment = [System.Drawing.StringAlignment]::Center
$center.LineAlignment = [System.Drawing.StringAlignment]::Center

function DrawOutlinedText($text, $font, $rect, $format) {
    for ($dx = -1; $dx -le 1; $dx++) {
        for ($dy = -1; $dy -le 1; $dy++) {
            if ($dx -eq 0 -and $dy -eq 0) { continue }
            $outlineRect = New-Object System.Drawing.RectangleF(($rect.X + $dx), ($rect.Y + $dy), $rect.Width, $rect.Height)
            $g.DrawString($text, $font, $black, $outlineRect, $format)
        }
    }
    $g.DrawString($text, $font, $white, $rect, $format)
}

DrawOutlinedText "0123456789" $bigFont (New-Object System.Drawing.RectangleF(0, 16, 480, 48)) $center
DrawOutlinedText "8   20" $bigFont (New-Object System.Drawing.RectangleF(0, 62, 480, 40)) $center

$panel = [System.Drawing.Image]::FromFile("C:\Users\Lenovo\Desktop\开发\游戏\美术\界面\睡觉时间.png")
$px = 101
$py = 112
$g.DrawImageUnscaled($panel, $px, $py)
$left = New-Object System.Drawing.RectangleF(($px + 36), ($py + 3), 68, 26)
$right = New-Object System.Drawing.RectangleF(($px + 180), ($py + 3), 68, 26)
DrawOutlinedText "8" $smallFont $left $center
DrawOutlinedText "20" $smallFont $right $center
$panel.Dispose()

# 把文字区域缩小后再用最近邻放大，模拟游戏里的低采样像素块效果。
function PixelateRegion($x, $y, $w, $h) {
    $smallW = [int]($w / 2)
    $smallH = [int]($h / 2)
    $crop = New-Object System.Drawing.Bitmap $smallW, $smallH
    $cg = [System.Drawing.Graphics]::FromImage($crop)
    $cg.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::NearestNeighbor
    $cg.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::Half
    $source = New-Object System.Drawing.Rectangle($x, $y, $w, $h)
    $target = New-Object System.Drawing.Rectangle(0, 0, $smallW, $smallH)
    $cg.DrawImage($base, $target, $source, [System.Drawing.GraphicsUnit]::Pixel)
    $g.DrawImage($crop, $x, $y, $w, $h)
    $cg.Dispose()
    $crop.Dispose()
}
PixelateRegion 0 0 480 105
PixelateRegion ($px + 30) $py 80 32
PixelateRegion ($px + 174) $py 80 32

$final = New-Object System.Drawing.Bitmap 1440, 660
$gf = [System.Drawing.Graphics]::FromImage($final)
$gf.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::NearestNeighbor
$gf.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::Half
$gf.DrawImage($base, 0, 0, 1440, 660)
$final.Save($out, [System.Drawing.Imaging.ImageFormat]::Png)

$gf.Dispose()
$final.Dispose()
$g.Dispose()
$base.Dispose()
Write-Output $out
