# Generates happ.ico (256x256 PNG-compressed icon) for the tray and the exe.
# Run:  powershell -ExecutionPolicy Bypass -File make-icon.ps1

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$icoPath = Join-Path $root 'happ.ico'

$size = 256
$bitmap = New-Object -TypeName System.Drawing.Bitmap -ArgumentList $size, $size
$graphics = [System.Drawing.Graphics]::FromImage($bitmap)
$graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$graphics.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
$graphics.Clear([System.Drawing.Color]::Transparent)

$dark = New-Object -TypeName System.Drawing.SolidBrush -ArgumentList ([System.Drawing.Color]::FromArgb(255, 17, 24, 39))
$graphics.FillEllipse($dark, 4, 4, 248, 248)

$ring = New-Object -TypeName System.Drawing.Pen -ArgumentList ([System.Drawing.Color]::FromArgb(255, 59, 130, 246)), 6
$graphics.DrawEllipse($ring, 10, 10, 236, 236)

$font = New-Object -TypeName System.Drawing.Font -ArgumentList 'Segoe UI', 132, ([System.Drawing.FontStyle]::Bold), ([System.Drawing.GraphicsUnit]::Pixel)
$format = New-Object System.Drawing.StringFormat
$format.Alignment = [System.Drawing.StringAlignment]::Center
$format.LineAlignment = [System.Drawing.StringAlignment]::Center
$rect = New-Object -TypeName System.Drawing.RectangleF -ArgumentList 0, -14, 256, 250
$graphics.DrawString('H', $font, [System.Drawing.Brushes]::White, $rect, $format)

$halo = New-Object -TypeName System.Drawing.SolidBrush -ArgumentList ([System.Drawing.Color]::FromArgb(255, 17, 24, 39))
$graphics.FillEllipse($halo, 170, 170, 74, 74)

$green = New-Object -TypeName System.Drawing.SolidBrush -ArgumentList ([System.Drawing.Color]::FromArgb(255, 34, 197, 94))
$graphics.FillEllipse($green, 182, 182, 50, 50)

$stream = New-Object System.IO.MemoryStream
$bitmap.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
$png = $stream.ToArray()

$file = [System.IO.File]::Create($icoPath)
$writer = New-Object System.IO.BinaryWriter -ArgumentList $file
$writer.Write([UInt16]0)          # reserved
$writer.Write([UInt16]1)          # type: icon
$writer.Write([UInt16]1)          # image count
$writer.Write([Byte]0)            # width 256
$writer.Write([Byte]0)            # height 256
$writer.Write([Byte]0)            # palette colors
$writer.Write([Byte]0)            # reserved
$writer.Write([UInt16]1)          # color planes
$writer.Write([UInt16]32)         # bits per pixel
$writer.Write([UInt32]$png.Length)
$writer.Write([UInt32]22)         # image offset
$writer.Write($png)
$writer.Close()

$graphics.Dispose()
$bitmap.Dispose()
$font.Dispose()
$ring.Dispose()
$dark.Dispose()
$halo.Dispose()
$green.Dispose()

Write-Host "Icon written: $icoPath"
