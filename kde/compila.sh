#!/bin/sh
# Compila PokeCursor per KDE in kde/bin. Avvio: kde/bin/PokeCursor
cd "$(dirname "$0")" || exit 1
python3 kde.py && dotnet build app.csproj -c Release -o bin --nologo -v quiet || exit 1
ls ../modelli/*.bin >/dev/null 2>&1 || echo "Nella cartella modelli non ci sono file .bin: per ora si vede solo il gatto. Vedi GUIDA-MODELLI.md."
