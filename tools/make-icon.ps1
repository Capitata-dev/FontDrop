# Rebuilds assets\FontDrop.ico (16-256 px, PNG-compressed entries) and docs\images\icon.png
# from the artwork: assets\icon.png, and assets\icon-small.png for 32 px and below.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$output = Join-Path $root 'assets\FontDrop.ico'
$large = [System.Drawing.Image]::FromFile((Join-Path $root 'assets\icon.png'))
$small = [System.Drawing.Image]::FromFile((Join-Path $root 'assets\icon-small.png'))

function New-IconPng([int]$size) {
    $source = if ($size -le 32) { $small } else { $large }
    $bmp = New-Object System.Drawing.Bitmap $size, $size
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'; $g.CompositingMode = 'SourceCopy'
    $edge = New-Object System.Drawing.Imaging.ImageAttributes
    $edge.SetWrapMode([System.Drawing.Drawing2D.WrapMode]::TileFlipXY)
    $g.DrawImage($source, (New-Object System.Drawing.Rectangle 0, 0, $size, $size), 0, 0, $source.Width, $source.Height, [System.Drawing.GraphicsUnit]::Pixel, $edge)
    $stream = New-Object System.IO.MemoryStream
    $bmp.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
    $edge.Dispose(); $g.Dispose(); $bmp.Dispose()
    return , $stream.ToArray()
}

$sizes = 16, 24, 32, 48, 64, 128, 256
$images = @($sizes | ForEach-Object { , (New-IconPng $_) })
$file = New-Object System.IO.MemoryStream
$writer = New-Object System.IO.BinaryWriter $file
$writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $side = [byte]($sizes[$i] % 256)
    $writer.Write($side); $writer.Write($side); $writer.Write([byte]0); $writer.Write([byte]0)
    $writer.Write([uint16]1); $writer.Write([uint16]32)
    $writer.Write([uint32]$images[$i].Length); $writer.Write([uint32]$offset)
    $offset += $images[$i].Length
}
foreach ($image in $images) { $writer.Write([byte[]]$image) }
[System.IO.File]::WriteAllBytes($output, $file.ToArray())
[System.IO.File]::WriteAllBytes((Join-Path $root 'docs\images\icon.png'), (New-IconPng 256))
$writer.Dispose(); $large.Dispose(); $small.Dispose()
Write-Output $output
