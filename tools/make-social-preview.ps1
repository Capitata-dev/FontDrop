# Draws docs\images\social-preview.png (1280x640), the image GitHub shows when the repository is shared:
# the icon, the logotype and the English screenshot on a plain background.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$output = Join-Path $root 'docs\images\social-preview.png'
$icon = [System.Drawing.Image]::FromFile((Join-Path $root 'docs\images\icon.png'))
$logo = [System.Drawing.Image]::FromFile((Join-Path $root 'docs\images\logotype.png'))
$shot = [System.Drawing.Image]::FromFile((Join-Path $root 'docs\images\screenshot-en.png'))

$W = 1280; $H = 640
$bmp = New-Object System.Drawing.Bitmap $W, $H
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = 'AntiAlias'; $g.InterpolationMode = 'HighQualityBicubic'; $g.TextRenderingHint = 'AntiAliasGridFit'
$g.Clear([System.Drawing.Color]::FromArgb(226, 236, 246))

# Left: icon, logotype and one line about what it does.
$g.DrawImage($icon, 70, 146, 120, 120)
$g.DrawImage($logo, 72, 286, 312, [int](312 * $logo.Height / $logo.Width))
$text = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(96, 96, 96))
$g.DrawString("Batch font installer`nfor Windows", (New-Object System.Drawing.Font 'Segoe UI', 28, ([System.Drawing.GraphicsUnit]::Pixel)), $text, (New-Object System.Drawing.RectangleF 70, 370, 330, 100))

# Right: the app as it is.
$scale = 0.85
$sw = [int]($shot.Width * $scale); $sh = [int]($shot.Height * $scale)
$sx = $W - 56 - $sw; $sy = [int](($H - $sh) / 2)
$g.DrawImage($shot, $sx, $sy, $sw, $sh)
$g.DrawRectangle((New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(200, 211, 222)), 1), $sx - 1, $sy - 1, $sw + 1, $sh + 1)

$g.Dispose(); $icon.Dispose(); $logo.Dispose(); $shot.Dispose()
$bmp.Save($output, [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
Write-Output $output
