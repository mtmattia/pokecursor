# PokeCursor

Un piccolo compagno animato che segue il puntatore del mouse sul desktop, per Windows, Mac e Linux con KDE Plasma 6.

- Cammina, corre, si siede, si lava e dorme quando il mouse sta fermo.
- C'è anche un gatto, con sei mantelli e uno da colorare a piacere (menu **Skin**). Dà la zampata dove clicchi, salta se sei lontano e, se avvicini piano il puntatore, si struscia e fa le fusa. Il suono si spegne da **Suono delle fusa**.
- Se muovi un po' il puntatore avanti e indietro gli fai le coccole: il gatto fa le fusa, gli altri fanno le feste con un cuoricino.
- Clic sinistro, destro e centrale: un effetto diverso per ogni personaggio. Con la rotella si appallottola.
- Se scrivi, va nell'angolo e batte su una piccola tastiera.
- Si sposta dal testo che stai leggendo o selezionando (Windows e Mac).
- Quando il computer è in attesa gli occhi diventano spirali (solo Windows).
- Cambiando il volume esce una nuvoletta che cresce e si rimpicciolisce.

- Puoi aggiungere **personaggi tuoi**, senza ricompilare: vedi la [guida ai modelli](GUIDA-MODELLI.md).

Personaggio, dimensioni e app in cui nasconderlo si scelgono dall'icona vicino all'orologio.

I tasti servono solo a muovere le zampe: restano in memoria, non vengono salvati né inviati.

## Windows: programma pronto

Scarica [PokeCursor.exe](https://github.com/mtmattia/pokecursor/raw/main/windows/PokeCursor.exe) (Windows a 64 bit), mettilo in una cartella tua e aprilo: non va installato. L'icona è vicino all'orologio.

All'inizio c'è solo il gatto, perché nel programma non ci sono modelli. Per aggiungere altri personaggi crea accanto una cartella `modelli` e mettici i tuoi `.bin`: vedi la [guida ai modelli](GUIDA-MODELLI.md).

Il programma non ha una firma digitale, quindi Windows potrebbe mostrare un avviso. Se preferisci, puoi compilarlo da solo come spiegato qui sotto.

## Come compilare il programma

Per Mac e Linux non c'è un programma pronto: va compilato sul proprio computer.

### 1. Scaricare il codice

Premi **Code → Download ZIP** in cima a questa pagina ed estrai lo zip in una cartella, per esempio `C:\PokeCursor`.

### 2. Aggiungere i modelli 3D (facoltativo)

Il gatto è disegnato dal codice e c'è sempre. Gli altri personaggi sono file `.bin` che il programma legge all'avvio dalla cartella `modelli`: si aggiungono e si tolgono senza ricompilare.

**Per creare un personaggio tuo segui la [guida ai modelli](GUIDA-MODELLI.md).**

La cartella `modelli` può stare accanto al programma oppure in quella personale:

| Sistema | Accanto al programma | Cartella personale |
|---|---|---|
| Windows | vicino a `PokeCursor.exe` | `%LOCALAPPDATA%\PokeCursor\modelli` |
| Mac | vicino a `PokeCursor.app` | `~/Library/Application Support/PokeCursor/modelli` |
| KDE | `kde/bin/modelli` | `~/.local/share/PokeCursor/modelli` |

**Qui non c'è nessun modello.** I personaggi Pokémon appartengono a Nintendo / Game Freak / Creatures Inc. e non possono essere distribuiti qui: per favore non chiederli e non caricarli nelle segnalazioni. Se hai file tuoi, che hai il diritto di usare, questi quattro nomi attivano movimenti ed effetti già pronti:

| File | Ossa | Immagini 256×256 |
|---|---|---|
| `mud.bin` | 35 | 4 |
| `litten.bin` | 52 | 8 |
| `sprig.bin` | 66 | 12 |
| `pika.bin` | 32 | 8 |

Il formato è descritto in fondo alla guida.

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

Se la compilazione non riesce a scrivere `PokeCursor.exe`, chiudi prima il programma già aperto.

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

2. Apri un terminale nella cartella del progetto, quella con `README.md`, e compila:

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

I file `.bin` che si trovano nella cartella `modelli` del progetto vengono copiati in `kde/bin/modelli` quando compili.

---

## Diritti e marchi

Tutto ciò che riguarda Pokémon (nomi, personaggi, modelli, immagini e marchi) è di proprietà esclusiva di Nintendo / Game Freak / Creatures Inc.

PokeCursor è un progetto amatoriale, gratuito e non ufficiale: non è collegato ai proprietari dei marchi, né approvato o sponsorizzato da loro. Il repository contiene il codice e il programma per Windows, senza modelli 3D, immagini o suoni presi dai giochi.
