# Compila PokeCursor.exe con il compilatore gia' presente in Windows.
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$res = foreach ($m in @(('mud','Mudkip'), ('litten','Litten'), ('sprig','Sprigatito'), ('pika','Pikachu'))) {
    $f = "modelli\$($m[0]).bin"
    if (-not (Test-Path $f)) { throw "Manca $f : i modelli 3D non sono nel repository, vedi README.md." }
    "/resource:$f,$($m[1])"
}
& "$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /unsafe /optimize /target:winexe /win32icon:icona.ico $res /out:PokeCursor.exe src\PokeCursor.cs
if ($LASTEXITCODE) { throw 'Compilazione non riuscita.' }
'Fatto: PokeCursor.exe'
