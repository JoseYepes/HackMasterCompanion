# Genera los iconos de la aplicación (F018, specs/019-icono-yelmo/plan.md): un yelmo cerrado dorado sobre
# granate, con los colores del estilo (F007). Diseño propio. Usa System.Drawing de Windows PowerShell, sin
# descargas. En los iconos de la aplicación el yelmo cabe en el círculo central del 80 %, así sirven también
# de icono «maskable» (Android lo recorta en círculo).
#
#   powershell -File tools/Icons/New-AppIcons.ps1

Add-Type -AssemblyName System.Drawing

$wwwroot = Join-Path $PSScriptRoot '..\..\src\HackMaster.Web\wwwroot'

function New-Brush([string]$html) {
    return New-Object System.Drawing.SolidBrush ([System.Drawing.ColorTranslator]::FromHtml($html))
}

$granate = New-Brush '#5a1f1b'
$gold = New-Brush '#c9a24a'
$goldShade = New-Brush '#b08a38'
$goldLight = New-Brush '#f0c75e'
$dark = New-Brush '#2a0d0b'

# El yelmo se dibuja en una cuadrícula de 512 × 512, con el centro del dibujo en (256, 269). $scale es su
# tamaño respecto a esa cuadrícula.
function New-Icon([int]$size, [string]$name, [double]$scale) {
    $bitmap = New-Object System.Drawing.Bitmap $size, $size, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $graphics.Clear($granate.Color)
    $graphics.TranslateTransform([single]($size / 2), [single]($size / 2))
    $graphics.ScaleTransform([single]($scale * $size / 512), [single]($scale * $size / 512))
    $graphics.TranslateTransform(-256, -269)

    # Las dos placas, con la bóveda curva; la derecha, en sombra.
    $plates = New-Object System.Drawing.Drawing2D.GraphicsPath
    $plates.AddBezier(150, 150, 220.67, 91.33, 291.33, 91.33, 362, 150)
    $plates.AddLines([System.Drawing.PointF[]]@('372,300', '334,398', '256,440', '178,398', '140,300' | ForEach-Object {
        $x, $y = $_ -split ','
        New-Object System.Drawing.PointF ([single]$x), ([single]$y)
    }))
    $plates.CloseFigure()
    $graphics.FillPath($gold, $plates)
    $graphics.SetClip((New-Object System.Drawing.RectangleF 256, 0, 256, 512))
    $graphics.FillPath($goldShade, $plates)
    $graphics.ResetClip()

    # Cruz: refuerzo central y banda de la visera.
    $graphics.FillPolygon($goldLight, [System.Drawing.Point[]]@(
        (New-Object System.Drawing.Point 238, 100), (New-Object System.Drawing.Point 274, 100),
        (New-Object System.Drawing.Point 274, 432), (New-Object System.Drawing.Point 256, 440),
        (New-Object System.Drawing.Point 238, 432)))
    $graphics.FillPolygon($goldLight, [System.Drawing.Point[]]@(
        (New-Object System.Drawing.Point 141, 204), (New-Object System.Drawing.Point 371, 204),
        (New-Object System.Drawing.Point 374, 262), (New-Object System.Drawing.Point 138, 262)))

    # Ranuras de los ojos y respiraderos.
    foreach ($x in 160, 272) {
        $graphics.FillRectangle($dark, $x, 222, 80, 22)
    }
    foreach ($hole in @((182, 300), (212, 300), (182, 332), (212, 332), (197, 364))) {
        foreach ($x in $hole[0], (512 - $hole[0])) {
            $graphics.FillEllipse($granate, $x - 9, $hole[1] - 9, 18, 18)
        }
    }

    $path = Join-Path $wwwroot $name
    $bitmap.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $graphics.Dispose()
    $bitmap.Dispose()
    Write-Output "Escrito $name"
}

New-Icon 192 'icon-yelmo-192.png' 1.15
New-Icon 512 'icon-yelmo-512.png' 1.15
# La pestaña del navegador no recorta el icono: el yelmo la llena.
New-Icon 64 'favicon.png' 1.42
