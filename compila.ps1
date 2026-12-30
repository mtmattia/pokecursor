# Compila PokeCursor.exe con il compilatore gia' presente in Windows.
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
& "$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /unsafe /optimize /target:winexe /win32icon:icona.ico /out:PokeCursor.exe src\PokeCursor.cs
if ($LASTEXITCODE) { throw 'Compilazione non riuscita.' }
'Fatto: PokeCursor.exe'
if (-not (Test-Path 'modelli\*.bin')) { 'Nella cartella modelli non ci sono file .bin: per ora si vede solo il gatto. Vedi GUIDA-MODELLI.md.' }
