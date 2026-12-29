$ErrorActionPreference = 'Stop'

$root = $PSScriptRoot
$fw = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $fw 'csc.exe'

if (-not (Test-Path $csc)) {
    throw "csc.exe non trovato in $csc"
}

$icoPath = Join-Path $root 'assets\SpegniTra.ico'
if (-not (Test-Path $icoPath)) {
    & (Join-Path $root 'make_icon.ps1')
}

$outExe = Join-Path $root 'SpegniTra.exe'
$manifest = Join-Path $root 'app.manifest'

$sources = @(
    (Join-Path $root 'src\Models.cs'),
    (Join-Path $root 'src\PowerController.cs'),
    (Join-Path $root 'src\Theme.cs'),
    (Join-Path $root 'src\CustomControls.cs'),
    (Join-Path $root 'src\DistanceDial.cs'),
    (Join-Path $root 'src\TrayService.cs'),
    (Join-Path $root 'src\MainWindow.cs'),
    (Join-Path $root 'src\Program.cs')
)

$refs = @(
    (Join-Path $fw 'WPF\PresentationCore.dll'),
    (Join-Path $fw 'WPF\PresentationFramework.dll'),
    (Join-Path $fw 'WPF\WindowsBase.dll'),
    (Join-Path $fw 'System.Xaml.dll'),
    (Join-Path $fw 'System.Core.dll'),
    (Join-Path $fw 'System.Drawing.dll'),
    (Join-Path $fw 'System.Windows.Forms.dll')
)

$argsList = @(
    '/nologo',
    '/target:winexe',
    '/platform:anycpu',
    '/optimize+',
    '/warn:4',
    "/out:$outExe",
    "/win32icon:$icoPath",
    "/win32manifest:$manifest"
)

foreach ($r in $refs) {
    $argsList += "/reference:$r"
}
foreach ($s in $sources) {
    $argsList += $s
}

Write-Host "Compilazione di SpegniTra.exe in corso..."
& $csc @argsList
if ($LASTEXITCODE -ne 0) {
    throw "Compilazione fallita (exit code $LASTEXITCODE)."
}

$sizeKB = [Math]::Round(((Get-Item $outExe).Length / 1KB), 1)
Write-Host "Compilazione riuscita: $outExe ($sizeKB KB)"
Write-Host "NOTA: l'app NON e stata avviata automaticamente."
