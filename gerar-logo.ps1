# Desenha o logo do app (K com seta de envio) e gera logo.png e logo.ico.
Add-Type -AssemblyName System.Drawing

function Cor($hex) { [System.Drawing.ColorTranslator]::FromHtml($hex) }
function Pontos([float[]]$v) { [System.Drawing.PointF[]]@(for ($i = 0; $i -lt $v.Length; $i += 2) { [System.Drawing.PointF]::new($v[$i], $v[$i + 1]) }) }
function Degrade($a, $b, $de, $para) {
    [System.Drawing.Drawing2D.LinearGradientBrush]::new([System.Drawing.PointF]::new($de[0], $de[1]), [System.Drawing.PointF]::new($para[0], $para[1]), (Cor $a), (Cor $b))
}

function Desenhar([int]$lado) {
    $bmp = [System.Drawing.Bitmap]::new($lado, $lado, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = "AntiAlias"
    $g.PixelOffsetMode = "HighQuality"
    $g.ScaleTransform($lado / 256.0, $lado / 256.0)

    $fundo = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $fundo.AddArc(8, 8, 108, 108, 180, 90); $fundo.AddArc(140, 8, 108, 108, 270, 90)
    $fundo.AddArc(140, 140, 108, 108, 0, 90); $fundo.AddArc(8, 140, 108, 108, 90, 90); $fundo.CloseFigure()
    $g.FillPath((Degrade "#1D2B4D" "#0E1526" @(0, 0) @(256, 256)), $fundo)
    $g.DrawPath([System.Drawing.Pen]::new((Cor "#3A4A70"), 4), $fundo)

    # nuvem (destino do envio)
    $nuvem = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $nuvem.AddArc(142, 46, 40, 40, 90, 180); $nuvem.AddArc(161, 24, 52, 52, 195, 150); $nuvem.AddArc(198, 46, 40, 40, 270, 180)
    $nuvem.CloseFigure()
    $caneta = [System.Drawing.Pen]::new((Cor "#DCE6F2"), 8); $caneta.LineJoin = "Round"
    $g.DrawPath($caneta, $nuvem)

    # haste do K
    $g.FillPolygon((Degrade "#4C74E8" "#1F41A8" @(50, 80) @(96, 214)), (Pontos 52,80, 94,80, 94,216, 52,216))
    # perna do K
    $g.FillPolygon((Degrade "#149E94" "#0F7A80" @(120, 130) @(200, 220)), (Pontos 108,152, 136,126, 204,216, 158,216))
    # seta de envio
    $g.FillPolygon((Degrade "#2F5BD7" "#22D3D6" @(70, 220) @(230, 40)), (Pontos 94,154, 154,94, 136,76, 196,68, 188,128, 170,110, 94,186))
    # tracos de circuito na haste
    $traco = [System.Drawing.Pen]::new((Cor "#A9F0EC"), 5)
    $g.DrawLines($traco, [System.Drawing.PointF[]](Pontos 66,106, 66,136, 80,150))
    $g.DrawEllipse($traco, 60, 94, 12, 12)
    $g.DrawLine($traco, 73, 188, 73, 196)
    $g.DrawEllipse($traco, 67, 196, 12, 12)

    $g.Dispose()
    return $bmp
}

function Png($bmp) { $m = [IO.MemoryStream]::new(); $bmp.Save($m, [System.Drawing.Imaging.ImageFormat]::Png); , $m.ToArray() }

# Imagem de icone no formato classico (BMP), aceito por todas as partes do Windows.
function Dib($bmp) {
    $n = $bmp.Width
    $m = [IO.MemoryStream]::new(); $w = [IO.BinaryWriter]::new($m)
    $w.Write([int]40); $w.Write([int]$n); $w.Write([int]($n * 2)); $w.Write([int16]1); $w.Write([int16]32)
    foreach ($z in 1..6) { $w.Write([int]0) }
    for ($y = $n - 1; $y -ge 0; $y--) { for ($x = 0; $x -lt $n; $x++) { $w.Write([int]$bmp.GetPixel($x, $y).ToArgb()) } }
    $w.Write([byte[]]::new([math]::Floor(($n + 31) / 32) * 4 * $n))
    , $m.ToArray()
}

$tamanhos = 16, 24, 32, 48, 256
$imagens = foreach ($t in $tamanhos) { $b = Desenhar $t; if ($t -eq 256) { , (Png $b) } else { , (Dib $b) }; $b.Dispose() }

$ico = [IO.MemoryStream]::new(); $w = [IO.BinaryWriter]::new($ico)
$w.Write([int16]0); $w.Write([int16]1); $w.Write([int16]$tamanhos.Count)
$posicao = 6 + 16 * $tamanhos.Count
for ($i = 0; $i -lt $tamanhos.Count; $i++) {
    $lado = if ($tamanhos[$i] -eq 256) { 0 } else { $tamanhos[$i] }
    $w.Write([byte]$lado); $w.Write([byte]$lado); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([int16]1); $w.Write([int16]32); $w.Write([int]$imagens[$i].Length); $w.Write([int]$posicao)
    $posicao += $imagens[$i].Length
}
foreach ($img in $imagens) { $w.Write([byte[]]$img) }
[IO.File]::WriteAllBytes("$PSScriptRoot\logo.ico", $ico.ToArray())
(Desenhar 256).Save("$PSScriptRoot\logo.png", [System.Drawing.Imaging.ImageFormat]::Png)
