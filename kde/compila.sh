#!/bin/sh
# Compila PokeCursor per KDE in kde/bin. Avvio: kde/bin/PokeCursor
cd "$(dirname "$0")" || exit 1
for m in mud litten sprig pika; do
    [ -f "../modelli/$m.bin" ] || { echo "Manca modelli/$m.bin: i modelli 3D non sono nel repository, vedi README.md." >&2; exit 1; }
done
python3 kde.py && exec dotnet build app.csproj -c Release -o bin --nologo -v quiet
