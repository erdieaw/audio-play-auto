Add-Type -AssemblyName System.Drawing

$size = 256
$bmp = New-Object System.Drawing.Bitmap($size, $size)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias

$rect = New-Object System.Drawing.Rectangle(0, 0, $size, $size)
$brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
    $rect,
    [System.Drawing.Color]::FromArgb(255, 255, 210, 120),
    [System.Drawing.Color]::FromArgb(255, 255, 150, 90),
    45
)
$g.FillEllipse($brush, 12, 12, 232, 232)

$highlight = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(70, 255, 255, 255))
$g.FillEllipse($highlight, 50, 38, 120, 70)

$eyeBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 70, 40, 30))
$g.FillEllipse($eyeBrush, 84, 96, 20, 26)
$g.FillEllipse($eyeBrush, 152, 96, 20, 26)

$mouthPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 120, 45, 35), 8)
$g.DrawArc($mouthPen, 86, 116, 84, 62, 15, 150)

$speakerBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 255, 255, 245))
$g.FillRectangle($speakerBrush, 170, 148, 26, 34)
$pts = New-Object "System.Drawing.Point[]" 3
$pts[0] = New-Object System.Drawing.Point(162, 156)
$pts[1] = New-Object System.Drawing.Point(170, 148)
$pts[2] = New-Object System.Drawing.Point(170, 182)
$g.FillPolygon($speakerBrush, $pts)

$wavePen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 125, 65, 40), 5)
$g.DrawArc($wavePen, 192, 149, 22, 30, -35, 70)
$g.DrawArc($wavePen, 200, 142, 35, 44, -35, 70)

$g.Dispose()

$outputPath = "C:\ProjectCode\audio-play-auto\AudioPlayer\Assets\app.ico"
$icon = [System.Drawing.Icon]::FromHandle($bmp.GetHicon())
$fs = New-Object System.IO.FileStream($outputPath, [System.IO.FileMode]::Create)
$icon.Save($fs)
$fs.Close()

$icon.Dispose()
$bmp.Dispose()
