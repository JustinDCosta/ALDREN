<#
.SYNOPSIS
    Draws splash.png next to this script, the window Setup shows while it installs: ALDREN's mark and name, no version.
    pack.ps1 passes it to vpk with the brand blue for the progress bar.
#>
param([string] $Out = (Join-Path $PSScriptRoot 'splash.png'))
Add-Type -AssemblyName System.Drawing
$w = 560; $h = 320
$bmp = New-Object System.Drawing.Bitmap $w, $h
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = 'None'
$g.TextRenderingHint = 'AntiAliasGridFit'
$g.InterpolationMode = 'HighQualityBicubic'

# Background: near-black with a soft lift towards the top, like the app's dark surfaces.
$bg = New-Object System.Drawing.Drawing2D.LinearGradientBrush (New-Object System.Drawing.Rectangle 0, 0, $w, $h), ([System.Drawing.Color]::FromArgb(255, 24, 26, 31)), ([System.Drawing.Color]::FromArgb(255, 14, 15, 18)), 90
$g.FillRectangle($bg, -1, -1, $w + 2, $h + 2)
$g.SmoothingMode = 'AntiAlias'

# A faint brand glow behind the mark.
$glowPath = New-Object System.Drawing.Drawing2D.GraphicsPath
$glowPath.AddEllipse(($w / 2) - 120, 30, 240, 210)
$glow = New-Object System.Drawing.Drawing2D.PathGradientBrush $glowPath
$glow.CenterColor = [System.Drawing.Color]::FromArgb(46, 64, 160, 255)
$glow.SurroundColors = @([System.Drawing.Color]::FromArgb(0, 64, 160, 255))
$g.FillPath($glow, $glowPath)

# ALDREN's mark: a gradient ring and a dot, as in the app.
$cx = $w / 2; $cy = 124; $outer = 76; $stroke = 12
$ringRect = New-Object System.Drawing.RectangleF ($cx - $outer / 2 + $stroke / 2), ($cy - $outer / 2 + $stroke / 2), ($outer - $stroke), ($outer - $stroke)
$brand = New-Object System.Drawing.Drawing2D.LinearGradientBrush (New-Object System.Drawing.RectangleF ($cx - $outer / 2), ($cy - $outer / 2), $outer, $outer), ([System.Drawing.Color]::FromArgb(255, 64, 220, 255)), ([System.Drawing.Color]::FromArgb(255, 92, 141, 255)), 45
$pen = New-Object System.Drawing.Pen $brand, $stroke
$g.DrawEllipse($pen, $ringRect)
$dot = 21
$g.FillEllipse($brand, ($cx - $dot / 2), ($cy - $dot / 2), $dot, $dot)

# The name and one quiet line under it.
$title = New-Object System.Drawing.Font 'Segoe UI Semibold', 25, ([System.Drawing.FontStyle]::Regular), ([System.Drawing.GraphicsUnit]::Pixel)
$sub = New-Object System.Drawing.Font 'Segoe UI', 13, ([System.Drawing.FontStyle]::Regular), ([System.Drawing.GraphicsUnit]::Pixel)
$center = New-Object System.Drawing.StringFormat
$center.Alignment = 'Center'
$white = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 245, 247, 250))
$grey = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 150, 158, 170))
# Spaced capitals read as a wordmark.
$g.DrawString('A L D R E N', $title, $white, (New-Object System.Drawing.RectangleF 0, 184, $w, 40), $center)
$g.DrawString('Setting up your assistant', $sub, $grey, (New-Object System.Drawing.RectangleF 0, 226, $w, 24), $center)

$g.Dispose()
New-Item -ItemType Directory -Force (Split-Path $Out) | Out-Null
$bmp.Save($Out, [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
"$Out $((Get-Item $Out).Length) bytes"
