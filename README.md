# PokeCursor

Un piccolo compagno animato che segue il puntatore del mouse sul desktop, per Windows e Mac.

- Cammina, corre, si siede, si lava e dorme quando il mouse sta fermo.
- Clic sinistro, destro e centrale: un effetto diverso per ogni personaggio. Con la rotella si appallottola.
- Se scrivi, va nell'angolo e batte su una piccola tastiera.
- Si sposta dal testo che stai leggendo o selezionando.
- Quando il computer è in attesa gli occhi diventano spirali (solo Windows).
- Cambiando il volume esce una nuvoletta che cresce e si rimpicciolisce.

Personaggio, dimensioni e app in cui nasconderlo si scelgono dall'icona vicino all'orologio.

I tasti servono solo a muovere le zampe: restano in memoria, non vengono salvati né inviati.

## I modelli 3D non sono inclusi

I personaggi sono di Nintendo / Game Freak / Creatures Inc., quindi qui c'è solo il codice.
Per compilare servono quattro file nella cartella `modelli`: `mud.bin`, `litten.bin`, `sprig.bin`, `pika.bin`.
Il formato è quello letto da `LoadMesh` in `src/PokeCursor.cs`: ossa, vertici con pesi, triangoli, texture.

## Compilare

**Windows** (non serve installare nulla):

```powershell
powershell -ExecutionPolicy Bypass -File compila.ps1
```

**Mac** (servono .NET 10 e Python con Pillow; dalla cartella `mac`):

```sh
python mac.py
dotnet publish app.csproj -c Release -r osx-arm64 -o pub/arm64
dotnet publish app.csproj -c Release -r osx-x64 -o pub/x64
python bundle.py
```

La versione Mac non è ancora stata provata su un Mac vero.

Progetto amatoriale, non ufficiale e non collegato ai proprietari dei marchi.
