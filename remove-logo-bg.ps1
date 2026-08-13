Add-Type -AssemblyName System.Drawing

$src = "C:\Users\furka\Documents\antigravity\magical-raman\src\TermalKamera.API\wwwroot\images\prometeon-logo.png"
$dst = "C:\Users\furka\Documents\antigravity\magical-raman\src\TermalKamera.API\wwwroot\images\prometeon-logo-transparent.png"

$bmp = [System.Drawing.Bitmap]::new($src)
Write-Host "Kaynak: $($bmp.Width)x$($bmp.Height) piksel"

$out = [System.Drawing.Bitmap]::new($bmp.Width, $bmp.Height, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)

for ($x = 0; $x -lt $bmp.Width; $x++) {
    for ($y = 0; $y -lt $bmp.Height; $y++) {
        $p = $bmp.GetPixel($x, $y)
        # Beyaz ve açık gri arka planı şeffaf yap (tolerance: 240)
        if ($p.R -gt 240 -and $p.G -gt 240 -and $p.B -gt 240) {
            $out.SetPixel($x, $y, [System.Drawing.Color]::Transparent)
        } else {
            $out.SetPixel($x, $y, $p)
        }
    }
}

$out.Save($dst, [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose(); $out.Dispose()
Write-Host "Tamamlandi! Transparent PNG: $dst"
