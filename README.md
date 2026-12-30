# PokeCursor

Un piccolo compagno animato che segue il puntatore del mouse sul desktop, per Windows, Mac e Linux con KDE Plasma 6.

- Cammina, corre, si siede, si lava e dorme quando il mouse sta fermo.
- C'è anche un gatto, con sei mantelli e uno da colorare a piacere (menu **Skin**). Dà la zampata dove clicchi, salta se sei lontano e, se avvicini piano il puntatore, si struscia e fa le fusa. Il suono si spegne da **Suono delle fusa**.
- Clic sinistro, destro e centrale: un effetto diverso per ogni personaggio. Con la rotella si appallottola.
- Se scrivi, va nell'angolo e batte su una piccola tastiera.
- Si sposta dal testo che stai leggendo o selezionando (Windows e Mac).
- Quando il computer è in attesa gli occhi diventano spirali (solo Windows).
- Cambiando il volume esce una nuvoletta che cresce e si rimpicciolisce.

Personaggio, dimensioni e app in cui nasconderlo si scelgono dall'icona vicino all'orologio.

I tasti servono solo a muovere le zampe: restano in memoria, non vengono salvati né inviati.

## Come compilare e usare il programma

Qui c'è solo il codice: non c'è un programma pronto da scaricare, va compilato sul proprio computer.

### 1. Scaricare il codice

Premi **Code → Download ZIP** in cima a questa pagina ed estrai lo zip in una cartella, per esempio `C:\PokeCursor`.

### 2. Aggiungere i modelli 3D

**I modelli non sono inclusi e senza non si compila.** Il gatto è disegnato dal codice e non ne ha bisogno, ma il programma li include tutti e quattro. I personaggi Pokémon appartengono a Nintendo / Game Freak / Creatures Inc. e non possono essere distribuiti qui: per favore non chiederli e non caricarli nelle segnalazioni.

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

#### Se hai già un modello in zip che hai il diritto di usare

`strumenti/converti.py` trasforma lo zip di un modello nel file `.bin` descritto sopra. Per ora è verificato **solo per Litten**: per gli altri personaggi, e per zip fatti in modo diverso, non funziona.

Servono Python 3 e Pillow (`python3 -m pip install pillow`; su Arch e CachyOS `sudo pacman -S --needed python-pillow`). Dentro lo zip, in una cartella qualsiasi, devono esserci:

| File | Contenuto |
|---|---|
| `Litten.SMD` e `Litten_BackFur.SMD` | modello e pelo della schiena, con le stesse prime 52 ossa e da 1 a 4 pesi per vertice |
| `images/…_Body1.png` | corpo, 512×256 |
| `images/…_Eye1_Merged.png` | occhi con l'iride già unita, 256×256 |
| `images/…_Mouth1.png` | bocca, 256×256 |
| `images_shiny/…` | le stesse tre immagini con i colori alternativi |

Dalla cartella del progetto, con il nome del tuo zip al posto di `modello.zip`:

```sh
python3 strumenti/converti.py modello.zip litten modelli/litten.bin
```

Alla fine compare `Fatto: modelli/litten.bin (… vertici, … triangoli)`. Lo zip non viene modificato né estratto.

- `esiste gia'`: il file di uscita c'è già; aggiungi `--forza` in fondo al comando per sostituirlo.
- `nello zip manca …`: lo zip non ha uno dei file della tabella, oppure ha un nome diverso.
- `non ha lo scheletro di 52 ossa richiesto`: è un modello diverso, e le animazioni non funzionerebbero.
- `serve Pillow`: installalo con il comando qui sopra.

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

### 3c. Linux con KDE

Serve **KDE Plasma 6 in sessione Wayland**. È provato su CachyOS (Arch) con Plasma 6.8 e .NET 11; altre distribuzioni non sono state provate.

1. Installa quello che serve:

   ```sh
   sudo pacman -S --needed dotnet-sdk python-pyqt6 libpulse cairo libx11 libxfixes xorg-xwayland
   ```

2. Apri un terminale nella cartella del progetto, quella con `README.md`, con i quattro modelli già in `modelli` (punto 2), e compila:

   ```sh
   sh kde/compila.sh
   ```

   Alla fine deve comparire `Errori: 0` (o `0 Error(s)`).

3. Facoltativo: permetti a PokeCursor di vedere clic, rotella e tasti. **Senza questo permesso parte lo stesso e segue il puntatore, ma non reagisce a clic, rotella e tasti.**

   > **Attenzione:** il permesso non vale solo per PokeCursor. Con il gruppo `input` **tutti i programmi avviati dal tuo utente possono leggere ciò che scrivi, password comprese**. Dallo solo se ti fidi dei programmi che usi.

   ```sh
   sudo usermod -aG input "$USER"
   ```

   Poi **riavvia il computer** e controlla: nell'elenco che esce da questo comando deve esserci `input`.

   ```sh
   groups
   ```

4. Avvia il programma, sempre dalla cartella del progetto:

   ```sh
   ./kde/bin/PokeCursor
   ```

   L'icona è vicino all'orologio: da lì scegli personaggio e dimensioni. Nel menu è scritto anche se clic e tasti sono collegati.

**Per chiuderlo** scegli **Esci** dal menu dell'icona, oppure premi Ctrl+C nel terminale da cui l'hai avviato. Per farlo partire da solo c'è la voce **Avvia con KDE**, spenta all'inizio. Non spostare la cartella `kde/bin` dopo averla accesa.

**Per togliere il permesso**, seguito da un riavvio:

```sh
sudo gpasswd -d "$USER" input
```

I dispositivi vengono aperti in sola lettura e senza bloccarli: clic e tasti arrivano agli altri programmi come sempre.

Differenze rispetto a Windows:

- niente puntatore laser, perché su Wayland un programma non può cambiare il cursore di sistema;
- non riconosce il cursore di testo, quindi non si sposta da quello che stai leggendo o selezionando, né quello di attesa;
- con il touchpad non vede lo scorrimento con due dita né il tocco usato come clic, solo i pulsanti veri.

Se compare `Manca modelli/...bin`, manca uno dei file del punto 2.

---

## Diritti e marchi

Tutto ciò che riguarda Pokémon (nomi, personaggi, modelli, immagini e marchi) è di proprietà esclusiva di Nintendo / Game Freak / Creatures Inc.

PokeCursor è un progetto amatoriale, gratuito e non ufficiale: non è collegato ai proprietari dei marchi, né approvato o sponsorizzato da loro. Il repository contiene solo il codice del programma, senza modelli 3D né altro materiale preso dai giochi.
