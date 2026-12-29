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

## Come compilare e usare il programma

Qui c'è solo il codice: non c'è un programma pronto da scaricare, va compilato sul proprio computer.

### 1. Scaricare il codice

Premi **Code → Download ZIP** in cima a questa pagina ed estrai lo zip in una cartella, per esempio `C:\PokeCursor`.

### 2. Aggiungere i modelli 3D

**I modelli non sono inclusi e senza non si compila.** I personaggi appartengono a Nintendo / Game Freak / Creatures Inc. e non possono essere distribuiti qui: per favore non chiederli e non caricarli nelle segnalazioni.

Crea una cartella `modelli` accanto a `compila.ps1` e mettici quattro file tuoi, che hai il diritto di usare:

| File | Ossa | Texture (blocchi da 256×256) |
|---|---|---|
| `mud.bin` | 35 | 4 |
| `litten.bin` | 52 | 8 |
| `sprig.bin` | 66 | 12 |
| `pika.bin` | 32 | 8 |

Ogni file contiene, uno dopo l'altro e in little-endian:

1. per ogni osso: indice del genitore (int32) e perno x, y, z (3 float32);
2. numero di vertici e numero di indici (2 int32);
3. per ogni vertice, 41 byte: posizione (3 float32), u e v (2 float32), 4 ossa (4 byte), 4 pesi (4 float32), materiale (1 byte);
4. gli indici dei triangoli (uint16);
5. le texture, un int32 `0xAARRGGBB` per pixel.

Le animazioni muovono ossa precise, quindi un modello diverso deve avere lo stesso scheletro, oppure vanno adattate le pose in `src/PokeCursor.cs`.

### 3a. Windows

Non serve installare nulla: si usa il compilatore di .NET Framework 4 già presente in Windows a 64 bit.

1. Apri la cartella del progetto, fai clic destro in un punto vuoto e scegli **Apri nel terminale**.
2. Scrivi:

   ```powershell
   powershell -ExecutionPolicy Bypass -File compila.ps1
   ```

3. Quando compare `Fatto: PokeCursor.exe`, apri `PokeCursor.exe`. L'icona è vicino all'orologio: da lì scegli personaggio e dimensioni, oppure **Esci**.

Se compare `Manca modelli\...bin`, manca uno dei file del punto 2. Se la compilazione non riesce a scrivere `PokeCursor.exe`, chiudi prima il programma già aperto.

### 3b. Mac

Servono [.NET 10 SDK](https://dotnet.microsoft.com/download) e Python 3 con Pillow (`python3 -m pip install pillow`).

1. Nel Terminale entra nella cartella `mac` del progetto e prepara il codice:

   ```sh
   python3 mac.py
   ```

2. Compila le due versioni (`bundle.py` le richiede entrambe):

   ```sh
   dotnet publish app.csproj -c Release -r osx-arm64 -o pub/arm64
   dotnet publish app.csproj -c Release -r osx-x64 -o pub/x64
   ```

3. Crea le app:

   ```sh
   python3 bundle.py
   ```

4. In `out` trovi `PokeCursor-Mac-Apple.zip` (chip Apple) e `PokeCursor-Mac-Intel.zip` (Intel). Apri quello giusto e avvia `PokeCursor`.

L'app non è firmata con un account Apple: se macOS la blocca, vai in **Impostazioni di Sistema → Privacy e sicurezza** e scegli **Apri comunque**. Per far muovere le zampe quando scrivi serve anche il permesso **Monitoraggio input**.

La versione Mac non è ancora stata provata su un Mac vero.

---

## Diritti e marchi

Tutto ciò che riguarda Pokémon (nomi, personaggi, modelli, immagini e marchi) è di proprietà esclusiva di Nintendo / Game Freak / Creatures Inc.

PokeCursor è un progetto amatoriale, gratuito e non ufficiale: non è collegato ai proprietari dei marchi, né approvato o sponsorizzato da loro. Il repository contiene solo il codice del programma, senza modelli 3D né altro materiale preso dai giochi.
