Add-Type -AssemblyName System.Drawing

$projectRoot = Split-Path -Parent $PSScriptRoot
$animationDirectory = Join-Path $projectRoot 'Assets\GunArmy\Resources\GunArmyArt\Weapons\Animations\27复合弓'
$silhouette = Join-Path $projectRoot 'Assets\GunArmy\Resources\GunArmyArt\UI\Delivery20260918\Silhouettes\gun_27_silhouette.png'
$silhouetteSource = Join-Path $projectRoot '枪火军团_UI更新_Unity导入包_20260921\UI更新包\开箱UI\Silhouettes\gun_27_silhouette.png'

function Mirror-Png([string] $path) {
    $temporaryPath = "$path.mirror.tmp.png"
    $source = [System.Drawing.Image]::FromFile($path)
    try {
        $bitmap = New-Object System.Drawing.Bitmap($source.Width, $source.Height, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
        try {
            $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
            try {
                $graphics.DrawImage($source, 0, 0, $source.Width, $source.Height)
            } finally {
                $graphics.Dispose()
            }
            $bitmap.RotateFlip([System.Drawing.RotateFlipType]::RotateNoneFlipX)
            $bitmap.Save($temporaryPath, [System.Drawing.Imaging.ImageFormat]::Png)
        } finally {
            $bitmap.Dispose()
        }
    } finally {
        $source.Dispose()
    }
    [System.IO.File]::Copy($temporaryPath, $path, $true)
    Remove-Item -LiteralPath $temporaryPath -Force
}

Get-ChildItem -LiteralPath $animationDirectory -File -Filter '*.png' | ForEach-Object {
    Mirror-Png $_.FullName
}

if (-not (Test-Path -LiteralPath $silhouette)) {
    Copy-Item -LiteralPath $silhouetteSource -Destination $silhouette
}
Mirror-Png $silhouette
