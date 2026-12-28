$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName System.Drawing

$outDir = Join-Path $PSScriptRoot 'assets'
if (-not (Test-Path $outDir)) {
    New-Item -ItemType Directory -Path $outDir | Out-Null
}
$icoPath = Join-Path $outDir 'SpegniTra.ico'
$previewPath = Join-Path $outDir 'icon-preview.png'

function New-RoundedRectPath([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2.0
    $path.AddArc($x, $y, $d, $d, 180, 90)
    $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    return $path
}

function Render-IconBitmap([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    try {
        $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $g.Clear([System.Drawing.Color]::Transparent)

        $pad = [float]($size * 0.055)
        $bgSize = [float]($size - ($pad * 2.0))
        $radius = [float]($size * 0.235)

        $bgPath = New-RoundedRectPath $pad $pad $bgSize $bgSize $radius

        # Background gradient (deep obsidian slate)
        $p1 = New-Object System.Drawing.PointF(0, 0)
        $p2 = New-Object System.Drawing.PointF($size, $size)
        $bgBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
            $p1, $p2,
            [System.Drawing.Color]::FromArgb(255, 25, 32, 48),
            [System.Drawing.Color]::FromArgb(255, 10, 13, 20)
        )
        $g.FillPath($bgBrush, $bgPath)
        $bgBrush.Dispose()

        $oldClip = $g.Clip
        $g.SetClip($bgPath)

        # Soft multi-stop radial ambient glow behind power icon
        $glowPath = New-Object System.Drawing.Drawing2D.GraphicsPath
        $glowR = [float]($size * 0.44)
        $glowCx = [float]($size * 0.5)
        $glowCy = [float]($size * 0.52)
        $glowPath.AddEllipse(($glowCx - $glowR), ($glowCy - $glowR), ($glowR * 2.0), ($glowR * 2.0))
        $pgb = New-Object System.Drawing.Drawing2D.PathGradientBrush($glowPath)
        $pgb.CenterColor = [System.Drawing.Color]::FromArgb(95, 255, 88, 108)
        $pgb.SurroundColors = @([System.Drawing.Color]::FromArgb(0, 255, 88, 108))
        $g.FillPath($pgb, $glowPath)
        $pgb.Dispose()
        $glowPath.Dispose()

        # Subtle cool top-right sheen
        $sheenPath = New-Object System.Drawing.Drawing2D.GraphicsPath
        $sheenR = [float]($size * 0.34)
        $sheenCx = [float]($size * 0.80)
        $sheenCy = [float]($size * 0.20)
        $sheenPath.AddEllipse(($sheenCx - $sheenR), ($sheenCy - $sheenR), ($sheenR * 2.0), ($sheenR * 2.0))
        $spgb = New-Object System.Drawing.Drawing2D.PathGradientBrush($sheenPath)
        $spgb.CenterColor = [System.Drawing.Color]::FromArgb(60, 56, 189, 248)
        $spgb.SurroundColors = @([System.Drawing.Color]::FromArgb(0, 56, 189, 248))
        $g.FillPath($spgb, $sheenPath)
        $spgb.Dispose()
        $sheenPath.Dispose()

        $g.Clip = $oldClip

        # Crisp subtle rim border
        if ($size -ge 24) {
            $rimW = [float][Math]::Max(1.0, $size * 0.014)
            $rimRect = New-RoundedRectPath ($pad + $rimW * 0.5) ($pad + $rimW * 0.5) ($bgSize - $rimW) ($bgSize - $rimW) ($radius - $rimW * 0.35)
            $rimBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
                $p1, $p2,
                [System.Drawing.Color]::FromArgb(95, 255, 130, 142),
                [System.Drawing.Color]::FromArgb(60, 56, 189, 248)
            )
            $rimPen = New-Object System.Drawing.Pen($rimBrush, $rimW)
            $g.DrawPath($rimPen, $rimRect)
            $rimPen.Dispose()
            $rimBrush.Dispose()
            $rimRect.Dispose()
        }

        $cx = [float]($size * 0.5)
        $cy = [float]($size * 0.53)
        $arcR = [float]($size * 0.245)
        $strokeW = [float][Math]::Max(1.75, $size * 0.068)

        $arcRect = New-Object System.Drawing.RectangleF(($cx - $arcR), ($cy - $arcR), ($arcR * 2.0), ($arcR * 2.0))

        # True soft feathered halo via stacked translucent strokes
        if ($size -ge 32) {
            $layers = @(
                @{ Mult = 2.4; Alpha = 10 },
                @{ Mult = 1.9; Alpha = 16 },
                @{ Mult = 1.5; Alpha = 24 },
                @{ Mult = 1.25; Alpha = 32 }
            )
            foreach ($lay in $layers) {
                $lp = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb($lay.Alpha, 255, 93, 108), [float]($strokeW * $lay.Mult))
                $lp.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
                $lp.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
                $g.DrawArc($lp, $arcRect, -54, 288)
                $g.DrawLine($lp, $cx, [float]($cy - $arcR * 1.15), $cx, [float]($cy - $arcR * 0.22))
                $lp.Dispose()
            }
        }

        # Main vibrant gradient power arc (coral-rose to warm sunset)
        $fgP1 = New-Object System.Drawing.PointF(($cx - $arcR), ($cy - $arcR))
        $fgP2 = New-Object System.Drawing.PointF(($cx + $arcR), ($cy + $arcR))
        $fgBrush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
            $fgP1, $fgP2,
            [System.Drawing.Color]::FromArgb(255, 255, 138, 120),
            [System.Drawing.Color]::FromArgb(255, 255, 72, 98)
        )
        $fgPen = New-Object System.Drawing.Pen($fgBrush, $strokeW)
        $fgPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
        $fgPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
        $g.DrawArc($fgPen, $arcRect, -54, 288)

        # Top vertical power stem (crisp warm white)
        $stemTop = [float]($cy - $arcR * 1.16)
        $stemBot = [float]($cy - $arcR * 0.22)
        $stemPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 248, 250, 252), $strokeW)
        $stemPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
        $stemPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
        $g.DrawLine($stemPen, $cx, $stemTop, $cx, $stemBot)

        # Subtle glowing cyan timer accent dot inside top-right corner
        if ($size -ge 24) {
            $dotR = [float][Math]::Max(1.6, $size * 0.052)
            $dotX = [float]($size * 0.745)
            $dotY = [float]($size * 0.255)

            $dotHaloR = [float]($dotR * 2.5)
            $dotHaloPath = New-Object System.Drawing.Drawing2D.GraphicsPath
            $dotHaloPath.AddEllipse(($dotX - $dotHaloR), ($dotY - $dotHaloR), ($dotHaloR * 2.0), ($dotHaloR * 2.0))
            $dpgb = New-Object System.Drawing.Drawing2D.PathGradientBrush($dotHaloPath)
            $dpgb.CenterColor = [System.Drawing.Color]::FromArgb(145, 56, 189, 248)
            $dpgb.SurroundColors = @([System.Drawing.Color]::FromArgb(0, 56, 189, 248))
            $g.FillPath($dpgb, $dotHaloPath)
            $dpgb.Dispose()
            $dotHaloPath.Dispose()

            $dotBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 103, 212, 255))
            $g.FillEllipse($dotBrush, ($dotX - $dotR), ($dotY - $dotR), ($dotR * 2.0), ($dotR * 2.0))
            $dotBrush.Dispose()
        }

        $stemPen.Dispose()
        $fgPen.Dispose()
        $fgBrush.Dispose()
        $bgPath.Dispose()
    }
    finally {
        $g.Dispose()
    }
    return $bmp
}

function Convert-BitmapToDibBytes([System.Drawing.Bitmap]$bmp) {
    $w = $bmp.Width
    $h = $bmp.Height
    $rect = New-Object System.Drawing.Rectangle(0, 0, $w, $h)
    $data = $bmp.LockBits($rect, [System.Drawing.Imaging.ImageLockMode]::ReadOnly, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $ms = New-Object System.IO.MemoryStream
    $bw = New-Object System.IO.BinaryWriter($ms)
    try {
        $stride = [Math]::Abs($data.Stride)
        $src = New-Object byte[] ($stride * $h)
        [System.Runtime.InteropServices.Marshal]::Copy($data.Scan0, $src, 0, $src.Length)

        $andStride = [int]([Math]::Ceiling($w / 32.0) * 4)
        $xorSize = $w * $h * 4
        $andSize = $andStride * $h

        # BITMAPINFOHEADER (40 bytes)
        $bw.Write([uint32]40)
        $bw.Write([int32]$w)
        $bw.Write([int32]($h * 2)) # XOR + AND mask height
        $bw.Write([uint16]1)       # Planes
        $bw.Write([uint16]32)      # BitCount
        $bw.Write([uint32]0)       # Compression = BI_RGB
        $bw.Write([uint32]($xorSize + $andSize))
        $bw.Write([int32]0)
        $bw.Write([int32]0)
        $bw.Write([uint32]0)
        $bw.Write([uint32]0)

        # XOR bitmap (BGRA, bottom-up)
        for ($y = $h - 1; $y -ge 0; $y--) {
            $rowOffset = $y * $stride
            $bw.Write($src, $rowOffset, $w * 4)
        }

        # AND mask (1-bit per pixel, bottom-up, padded to 4-byte boundary)
        $andRow = New-Object byte[] $andStride
        for ($y = $h - 1; $y -ge 0; $y--) {
            [Array]::Clear($andRow, 0, $andRow.Length)
            $rowOffset = $y * $stride
            for ($x = 0; $x -lt $w; $x++) {
                $alpha = $src[$rowOffset + $x * 4 + 3]
                if ($alpha -lt 16) {
                    $byteIdx = [int][Math]::Floor($x / 8)
                    $bitMask = 0x80 -shr ($x % 8)
                    $andRow[$byteIdx] = [byte]($andRow[$byteIdx] -bor $bitMask)
                }
            }
            $bw.Write($andRow)
        }

        $bw.Flush()
        [byte[]]$result = $ms.ToArray()
        return ,$result
    }
    finally {
        $bmp.UnlockBits($data)
        if ($bw) { $bw.Dispose() }
        if ($ms) { $ms.Dispose() }
    }
}

function Convert-BitmapToPngBytes([System.Drawing.Bitmap]$bmp) {
    $ms = New-Object System.IO.MemoryStream
    try {
        $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
        [byte[]]$result = $ms.ToArray()
        return ,$result
    }
    finally {
        $ms.Dispose()
    }
}

$sizes = @(16, 24, 32, 48, 64, 128, 256)
$entries = @()
foreach ($s in $sizes) {
    $bmp = Render-IconBitmap $s
    if ($s -eq 256) {
        $bmp.Save($previewPath, [System.Drawing.Imaging.ImageFormat]::Png)
    }
    if ($s -ge 128) {
        $bytes = Convert-BitmapToPngBytes $bmp
    } else {
        $bytes = Convert-BitmapToDibBytes $bmp
    }
    $entries += [pscustomobject]@{
        Size = $s
        Bytes = $bytes
    }
    $bmp.Dispose()
}

$fs = [System.IO.File]::Create($icoPath)
$bw = New-Object System.IO.BinaryWriter($fs)
try {
    # ICONDIR header
    $bw.Write([uint16]0)
    $bw.Write([uint16]1) # Icon type
    $bw.Write([uint16]$entries.Count)

    $offset = 6 + (16 * $entries.Count)
    foreach ($e in $entries) {
        $dim = if ($e.Size -ge 256) { [byte]0 } else { [byte]$e.Size }
        $bw.Write($dim)
        $bw.Write($dim)
        $bw.Write([byte]0)          # ColorCount
        $bw.Write([byte]0)          # Reserved
        $bw.Write([uint16]1)        # Planes
        $bw.Write([uint16]32)       # BitCount
        [byte[]]$payload = $e.Bytes
        $bw.Write([uint32]$payload.Length)
        $bw.Write([uint32]$offset)
        $offset += $payload.Length
    }

    foreach ($e in $entries) {
        [byte[]]$payload = $e.Bytes
        if ($payload.Length -lt 64) {
            throw "Entry size $($e.Size) unexpectedly small: $($payload.Length) bytes"
        }
        Write-Host "  - $($e.Size)x$($e.Size): $($payload.Length) bytes"
        $bw.Write($payload, 0, $payload.Length)
    }
    $bw.Flush()
}
finally {
    $bw.Dispose()
    $fs.Dispose()
}

Write-Host "Icon generated: $icoPath ($((Get-Item $icoPath).Length) bytes)"
Write-Host "Preview PNG: $previewPath"
