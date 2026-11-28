param(
    [string]$OutPath = (Join-Path $PSScriptRoot '..\QuickDock\Assets\app.ico')
)

Add-Type -AssemblyName System.Drawing

function New-RoundedRectPath {
    param([single]$x, [single]$y, [single]$w, [single]$h, [single]$r)

    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $path.AddArc($x, $y, $d, $d, 180, 90)
    $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

function New-IconBitmap {
    param([int]$size)

    $bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)

    $pad = [single]($size * 0.03)
    $rect = New-Object System.Drawing.RectangleF($pad, $pad, [single]($size - 2 * $pad), [single]($size - 2 * $pad))
    $radius = [single]($size * 0.22)

    $path = New-RoundedRectPath -x $rect.X -y $rect.Y -w $rect.Width -h $rect.Height -r $radius
    $c1 = [System.Drawing.Color]::FromArgb(255, 91, 140, 255)
    $c2 = [System.Drawing.Color]::FromArgb(255, 139, 92, 246)
    $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush($rect, $c1, $c2, [single]45)
    $g.FillPath($brush, $path)
    $brush.Dispose()
    $path.Dispose()

    $points = [System.Drawing.PointF[]]@(
        (New-Object System.Drawing.PointF([single](0.58 * $size), [single](0.11 * $size))),
        (New-Object System.Drawing.PointF([single](0.27 * $size), [single](0.56 * $size))),
        (New-Object System.Drawing.PointF([single](0.46 * $size), [single](0.56 * $size))),
        (New-Object System.Drawing.PointF([single](0.40 * $size), [single](0.89 * $size))),
        (New-Object System.Drawing.PointF([single](0.73 * $size), [single](0.44 * $size))),
        (New-Object System.Drawing.PointF([single](0.53 * $size), [single](0.44 * $size)))
    )
    $g.FillPolygon([System.Drawing.Brushes]::White, $points)
    $g.Dispose()

    return $bmp
}

function Get-IconDib {
    param([System.Drawing.Bitmap]$bmp)

    $w = $bmp.Width
    $h = $bmp.Height
    $rect = New-Object System.Drawing.Rectangle(0, 0, $w, $h)
    $data = $bmp.LockBits($rect, [System.Drawing.Imaging.ImageLockMode]::ReadOnly, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $stride = $data.Stride
    $raw = New-Object byte[] ($stride * $h)
    [System.Runtime.InteropServices.Marshal]::Copy($data.Scan0, $raw, 0, $raw.Length)
    $bmp.UnlockBits($data)

    $ms = New-Object System.IO.MemoryStream
    $bw = New-Object System.IO.BinaryWriter($ms)

    # BITMAPINFOHEADER (height doubled because ICO stores XOR + AND masks)
    $bw.Write([UInt32]40)
    $bw.Write([Int32]$w)
    $bw.Write([Int32]($h * 2))
    $bw.Write([UInt16]1)
    $bw.Write([UInt16]32)
    $bw.Write([UInt32]0)
    $bw.Write([UInt32]($stride * $h))
    $bw.Write([Int32]0)
    $bw.Write([Int32]0)
    $bw.Write([UInt32]0)
    $bw.Write([UInt32]0)

    for ($y = $h - 1; $y -ge 0; $y--) {
        $bw.Write($raw, $y * $stride, $stride)
    }

    # AND mask: fully opaque, rows padded to 4 bytes
    $maskStride = [int]([Math]::Floor(($w + 31) / 32) * 4)
    $mask = New-Object byte[] ($maskStride * $h)
    $bw.Write($mask, 0, $mask.Length)
    $bw.Flush()

    Write-Output -NoEnumerate $ms.ToArray()
}

$sizes = @(16, 20, 24, 32, 40, 48, 64, 128, 256)
$images = @()

foreach ($size in $sizes) {
    $bmp = New-IconBitmap -size $size
    $dib = Get-IconDib -bmp $bmp
    $images += [PSCustomObject]@{ Width = $size; Height = $size; Data = $dib }
    $bmp.Dispose()
}

$ms = New-Object System.IO.MemoryStream
$bw = New-Object System.IO.BinaryWriter($ms)

$bw.Write([UInt16]0)               # reserved
$bw.Write([UInt16]1)               # type = icon
$bw.Write([UInt16]$images.Count)

$offset = 6 + 16 * $images.Count
$entries = @()

foreach ($img in $images) {
    $entries += [PSCustomObject]@{
        Width  = $img.Width
        Height = $img.Height
        Length = $img.Data.Length
        Offset = $offset
    }
    $offset += $img.Data.Length
}

foreach ($entry in $entries) {
    $wByte = if ($entry.Width -ge 256) { 0 } else { $entry.Width }
    $hByte = if ($entry.Height -ge 256) { 0 } else { $entry.Height }
    $bw.Write([byte]$wByte)
    $bw.Write([byte]$hByte)
    $bw.Write([byte]0)             # color palette
    $bw.Write([byte]0)             # reserved
    $bw.Write([UInt16]1)           # planes
    $bw.Write([UInt16]32)          # bits per pixel
    $bw.Write([UInt32]$entry.Length)
    $bw.Write([UInt32]$entry.Offset)
}

foreach ($img in $images) {
    $bw.Write($img.Data, 0, $img.Data.Length)
}

$bw.Flush()

$full = [System.IO.Path]::GetFullPath($OutPath)
$dir = [System.IO.Path]::GetDirectoryName($full)
if (-not (Test-Path $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }
[System.IO.File]::WriteAllBytes($full, $ms.ToArray())

Write-Host ("ICO yozildi: {0} ({1} bayt, {2} o'lcham)" -f $full, (Get-Item $full).Length, $images.Count)

$check = New-Object System.Drawing.Icon($full)
Write-Host ("Tekshiruv: {0}x{1}" -f $check.Width, $check.Height)
$check.Dispose()
