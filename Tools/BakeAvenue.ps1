# Bake only the visible 180 x 90 degrees at source texel density on Windows.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$project = Split-Path $PSScriptRoot -Parent
$source = Join-Path $project 'Logs/ArtSource/modern_evening_street.jpg'
if ((Get-FileHash -LiteralPath $source -Algorithm MD5).Hash -ne 'c833f39378f156d7ad16fe2cb6cb6c67') {
    throw 'Expected the original 8192 x 4096 tonemapped Poly Haven panorama.'
}
$photo = [Drawing.Bitmap]::new($source)
try {
    $view = $photo.Clone([Drawing.Rectangle]::new(4096,840,4096,2048),[Drawing.Imaging.PixelFormat]::Format24bppRgb)
    try {
        $view.Save((Join-Path $project 'Assets/Club/Resources/Surfaces/EveningAvenue.png'),[Drawing.Imaging.ImageFormat]::Png)
    } finally { $view.Dispose() }
} finally { $photo.Dispose() }
