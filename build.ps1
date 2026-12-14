#Requires -Version 7.0
param([switch]$Test)

$ErrorActionPreference = 'Stop'
if (-not $IsWindows) { throw 'YouXia uses WPF and must be built on Windows.' }

$net = Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $net 'csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    throw 'The 64-bit .NET Framework C# compiler was not found.'
}

function New-GameMenuIcon([string]$FilePath) {
    Add-Type -AssemblyName System.Drawing
    $bitmap = [Drawing.Bitmap]::new(128, 128)
    $g = [Drawing.Graphics]::FromImage($bitmap)
    $blue = [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#2857DB'))
    $bg = [Drawing.Drawing2D.GraphicsPath]::new()
    $pad = [Drawing.Drawing2D.GraphicsPath]::new()
    $png = [IO.MemoryStream]::new()
    try {
        $g.SmoothingMode = 'AntiAlias'
        $bg.AddArc(2,2,60,60,180,90)
        $bg.AddArc(66,2,60,60,270,90)
        $bg.AddArc(66,66,60,60,0,90)
        $bg.AddArc(2,66,60,60,90,90)
        $bg.CloseFigure()
        $g.FillPath($blue, $bg)
        $pad.AddLine(43,35,85,35)
        $pad.AddBezier(85,35,100,35,103,50,110,82)
        $pad.AddBezier(110,82,114,101,99,104,89,94)
        $pad.AddLine(89,94,77,80)
        $pad.AddLine(77,80,51,80)
        $pad.AddLine(51,80,39,94)
        $pad.AddBezier(39,94,29,104,14,101,18,82)
        $pad.AddBezier(18,82,25,50,28,35,43,35)
        $pad.CloseFigure()
        $g.FillPath([Drawing.Brushes]::White, $pad)
        $g.FillRectangle($blue,31,55,25,8)
        $g.FillRectangle($blue,40,47,8,24)
        $g.FillEllipse($blue,70,56,12,12)
        $g.FillEllipse($blue,84,46,12,12)
        $bitmap.Save($png, [Drawing.Imaging.ImageFormat]::Png)

        # One 128 x 128 PNG image following the 22-byte ICO directory.
        $writer = [IO.BinaryWriter]::new([IO.File]::Create($FilePath))
        try {
            $writer.Write([byte[]](0,0,1,0,1,0,128,128,0,0,1,0,32,0))
            $writer.Write([int]$png.Length)
            $writer.Write([int]22)
            $writer.Write($png.ToArray())
        } finally { $writer.Dispose() }
    } finally {
        foreach ($item in @($png, $pad, $bg, $blue, $g, $bitmap)) { $item.Dispose() }
    }
}

Push-Location -LiteralPath $PSScriptRoot
try {
    $out = New-Item -ItemType Directory -Force -Path build
    New-GameMenuIcon (Join-Path $out.FullName 'app.ico')
    $common = @('/nologo', '/codepage:65001', '/platform:anycpu')
    $app = @(
        '/r:System.Drawing.dll', '/r:System.Xaml.dll',
        "/r:$net\WPF\PresentationCore.dll", "/r:$net\WPF\PresentationFramework.dll",
        "/r:$net\WPF\WindowsBase.dll", '/resource:src\Main.xaml,Main.xaml',
        'src\Library.cs', 'src\Main.cs', 'src\Categories.cs', 'src\Filters.cs'
    )
    & $compiler @common /optimize+ /target:winexe /win32icon:build\app.ico /out:build\YouXia.exe @app
    if ($LASTEXITCODE) { throw 'Application build failed.' }
    Write-Host 'Built build\YouXia.exe'

    if ($Test) {
        & $compiler @common /target:winexe /out:build\Demo.exe tests\Demo.cs
        if ($LASTEXITCODE) { throw 'Test helper build failed.' }
        & $compiler @common /target:exe /main:Test /out:build\Test.exe @app tests\Test.cs
        if ($LASTEXITCODE) { throw 'Test build failed.' }
        Push-Location -LiteralPath $out.FullName
        try {
            & .\Test.exe
            if ($LASTEXITCODE) { throw 'Tests failed.' }
        } finally { Pop-Location }
    }
} finally { Pop-Location }
