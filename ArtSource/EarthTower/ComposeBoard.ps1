Add-Type -AssemblyName System.Drawing
$canvas=New-Object System.Drawing.Bitmap 2000,920
$gfx=[System.Drawing.Graphics]::FromImage($canvas)
$gfx.Clear([System.Drawing.Color]::FromArgb(246,245,238))
$gfx.InterpolationMode=[System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
$titleFont=New-Object System.Drawing.Font 'Malgun Gothic',32,([System.Drawing.FontStyle]::Bold)
$labelFont=New-Object System.Drawing.Font 'Malgun Gothic',23,([System.Drawing.FontStyle]::Bold)
$smallFont=New-Object System.Drawing.Font 'Malgun Gothic',18
$ink=New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(53,61,48))
$gfx.DrawString('네모난 흙 탑 | 계절별 외형 시안',$titleFont,$ink,45,25)
$gfx.DrawString('공통 흙 몸통 · 둥근 모서리 · 계절별 발판과 정상 장식',$smallFont,$ink,47,88)
$seasonFiles=@('Spring','Summer','Autumn','Winter')
$labels=@('봄 · 꽃과 잔디','여름 · 초록 숲','가을 · 단풍색','겨울 · 눈 덮인 발판')
for($i=0;$i -lt 4;$i++){
    $im=[System.Drawing.Image]::FromFile((Join-Path $PSScriptRoot ('Previews/'+$seasonFiles[$i]+'.png')))
    $gfx.DrawImage($im,($i*500+8),160,484,678)
    $gfx.DrawString($labels[$i],$labelFont,$ink,($i*500+30),855)
    $im.Dispose()
}
$canvas.Save((Join-Path $PSScriptRoot 'Previews/SeasonBoard.png'),[System.Drawing.Imaging.ImageFormat]::Png)
$gfx.Dispose()
$canvas.Dispose()
$titleFont.Dispose()
$labelFont.Dispose()
$smallFont.Dispose()
$ink.Dispose()
