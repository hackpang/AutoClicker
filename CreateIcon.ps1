param(
    [Parameter(Mandatory = $true)]
    [string]$OutputPath
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

function New-IconFrame {
    param([int]$Size)

    $bitmap = New-Object System.Drawing.Bitmap(
        $Size,
        $Size,
        [System.Drawing.Imaging.PixelFormat]::Format32bppArgb
    )
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $graphics.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
    $graphics.Clear([System.Drawing.Color]::Transparent)
    $graphics.ScaleTransform($Size / 64.0, $Size / 64.0)

    $backgroundBrush = New-Object System.Drawing.SolidBrush(
        [System.Drawing.Color]::FromArgb(255, 24, 45, 80)
    )
    $borderPen = New-Object System.Drawing.Pen(
        [System.Drawing.Color]::FromArgb(255, 63, 193, 255),
        1.5
    )
    $trailPen = New-Object System.Drawing.Pen(
        [System.Drawing.Color]::FromArgb(255, 60, 211, 255),
        3.4
    )
    $trailPen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $trailPen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $arrowBrush = New-Object System.Drawing.SolidBrush(
        [System.Drawing.Color]::FromArgb(255, 255, 190, 75)
    )
    $cursorBrush = New-Object System.Drawing.SolidBrush(
        [System.Drawing.Color]::FromArgb(255, 250, 253, 255)
    )
    $cursorPen = New-Object System.Drawing.Pen(
        [System.Drawing.Color]::FromArgb(255, 12, 31, 57),
        2.8
    )

    try {
        $graphics.FillEllipse($backgroundBrush, 2, 2, 60, 60)
        $graphics.DrawEllipse($borderPen, 2.75, 2.75, 58.5, 58.5)

        $graphics.DrawLine($trailPen, 37, 19, 49, 19)
        $graphics.DrawLine($trailPen, 35, 29, 46, 29)
        $graphics.DrawLine($trailPen, 32, 39, 42, 39)

        $arrowHead = [System.Drawing.PointF[]]@(
            (New-Object System.Drawing.PointF(47, 13)),
            (New-Object System.Drawing.PointF(55, 19)),
            (New-Object System.Drawing.PointF(47, 25))
        )
        $graphics.FillPolygon($arrowBrush, $arrowHead)

        $cursor = [System.Drawing.PointF[]]@(
            (New-Object System.Drawing.PointF(12, 9)),
            (New-Object System.Drawing.PointF(12, 43)),
            (New-Object System.Drawing.PointF(21, 34)),
            (New-Object System.Drawing.PointF(27, 49)),
            (New-Object System.Drawing.PointF(33, 46)),
            (New-Object System.Drawing.PointF(27, 31)),
            (New-Object System.Drawing.PointF(40, 31))
        )
        $graphics.FillPolygon($cursorBrush, $cursor)
        $graphics.DrawPolygon($cursorPen, $cursor)

        $memoryStream = New-Object System.IO.MemoryStream
        $writer = New-Object System.IO.BinaryWriter($memoryStream)
        try {
            $writer.Write([UInt32]0x000028)
            $writer.Write([int32]$Size)
            $writer.Write([int32]($Size * 2))
            $writer.Write([UInt16]1)
            $writer.Write([UInt16]32)
            $writer.Write([UInt32]0)
            $imageDataSize = ($Size * $Size * 4) + (((($Size + 31) -band -32) / 8) * $Size)
            $writer.Write([UInt32]$imageDataSize)
            $writer.Write([int32]0)
            $writer.Write([int32]0)
            $writer.Write([UInt32]0)
            $writer.Write([UInt32]0)

            for ($y = $Size - 1; $y -ge 0; $y--) {
                for ($x = 0; $x -lt $Size; $x++) {
                    $pixel = $bitmap.GetPixel($x, $y)
                    $writer.Write([byte]$pixel.B)
                    $writer.Write([byte]$pixel.G)
                    $writer.Write([byte]$pixel.R)
                    $writer.Write([byte]$pixel.A)
                }
            }

            $maskStride = [int]((($Size + 31) -band -32) / 8)
            for ($y = 0; $y -lt $Size; $y++) {
                for ($x = 0; $x -lt $maskStride; $x++) {
                    $writer.Write([byte]0)
                }
            }

            $writer.Flush()
            return ,$memoryStream.ToArray()
        }
        finally {
            $writer.Dispose()
            $memoryStream.Dispose()
        }
    }
    finally {
        $cursorPen.Dispose()
        $cursorBrush.Dispose()
        $arrowBrush.Dispose()
        $trailPen.Dispose()
        $borderPen.Dispose()
        $backgroundBrush.Dispose()
        $graphics.Dispose()
        $bitmap.Dispose()
    }
}

$sizes = @(16, 32, 48, 256)
$frames = @()
foreach ($size in $sizes) {
    $frames += ,(New-IconFrame -Size $size)
}

$directorySize = 6 + (16 * $sizes.Count)
$offset = $directorySize
$fullPath = [System.IO.Path]::GetFullPath($OutputPath)
$stream = [System.IO.File]::Open(
    $fullPath,
    [System.IO.FileMode]::Create,
    [System.IO.FileAccess]::Write,
    [System.IO.FileShare]::None
)
$writer = New-Object System.IO.BinaryWriter($stream)

try {
    $writer.Write([UInt16]0)
    $writer.Write([UInt16]1)
    $writer.Write([UInt16]$sizes.Count)

    for ($index = 0; $index -lt $sizes.Count; $index++) {
        $size = $sizes[$index]
        $frame = $frames[$index]
        $dimension = if ($size -eq 256) { 0 } else { $size }
        $writer.Write([byte]$dimension)
        $writer.Write([byte]$dimension)
        $writer.Write([byte]0)
        $writer.Write([byte]0)
        $writer.Write([UInt16]1)
        $writer.Write([UInt16]32)
        $writer.Write([UInt32]$frame.Length)
        $writer.Write([UInt32]$offset)
        $offset += $frame.Length
    }

    foreach ($frame in $frames) {
        $writer.Write([byte[]]$frame)
    }
}
finally {
    $writer.Dispose()
    $stream.Dispose()
}

Write-Output ("Created multi-size icon: {0}" -f $fullPath)
