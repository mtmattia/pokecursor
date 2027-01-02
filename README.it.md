# PokeCursor

[English](README.md) · **Italiano** · [Français](README.fr.md) · [Deutsch](README.de.md) · [Español](README.es.md) · [简体中文](README.zh.md) · [日本語](README.ja.md)

> Programma e traduzioni sono fatti interamente con l'IA.

Un piccolo compagno animato che segue il puntatore del mouse sul desktop, per Windows, Mac e Linux con KDE Plasma 6.

Se cercavi un **cat cursor** o un **nyan cursor**, cioè un gattino che insegue il mouse, è qui.

| Il gatto |
|:---:|
| <img src="animazioni/gatto.gif" width="624" alt="Il gatto cammina, corre, dà la zampata, fa le fusa, si appallottola, dorme e scrive sulla tastiera"> |

| I tuoi personaggi | |
|:---:|:---:|
| <img src="animazioni/personaggio-1.gif" width="400" alt="I tuoi personaggi: esempio 1"> | <img src="animazioni/personaggio-2.gif" width="400" alt="I tuoi personaggi: esempio 2"> |
| <img src="animazioni/personaggio-3.gif" width="400" alt="I tuoi personaggi: esempio 3"> | <img src="animazioni/personaggio-4.gif" width="400" alt="I tuoi personaggi: esempio 4"> |

Nel programma c'è solo il gatto: gli altri sono esempi di personaggi aggiunti a parte, vedi la [guida ai modelli](GUIDA-MODELLI.md).

- Cammina, corre, si siede, si lava e dorme quando il mouse sta fermo.
- C'è anche un gatto, con sei mantelli e uno da colorare a piacere (menu **Skin**). Dà la zampata dove clicchi e, se sei lontano, arriva di corsa. Se avvicini piano il puntatore si tira un po' indietro: se poi tieni fermo il mouse viene ad annusarlo, si struscia e fa le fusa. Il suono si spegne da **Suono delle fusa**.
- Se muovi un po' il puntatore avanti e indietro gli fai le coccole: il gatto fa le fusa, gli altri fanno le feste con un cuoricino.
- Clic sinistro, destro e centrale: un effetto diverso per ogni personaggio. Con la rotella si appallottola.
- Se scrivi, va nell'angolo e batte su una piccola tastiera.
- Si sposta dal testo che stai leggendo o selezionando, e se lo stai trascinando molla la presa appena inizi a selezionare (Windows e Mac).
- Quando il computer è in attesa gli occhi diventano spirali (solo Windows).
- Cambiando il volume esce una nuvoletta che cresce e si rimpicciolisce.

- Puoi aggiungere **personaggi tuoi**, senza ricompilare: vedi la [guida ai modelli](GUIDA-MODELLI.md).

Personaggio, dimensioni e app in cui nasconderlo si scelgono dall'icona vicino all'orologio. I menu sono in sette lingue: seguono quella del computer, oppure quella che scegli da **Lingua**. Nel programma pronto per Windows, fino alla versione 1.1.2, sono solo in italiano.

I tasti servono solo a muovere le zampe: restano in memoria, non vengono salvati né inviati.

## Windows: programma pronto

Scarica lo zip per Windows dall'[ultima versione](https://github.com/mtmattia/pokecursor/releases/latest) (Windows a 64 bit), estrailo in una cartella tua e apri `PokeCursor.exe`: non va installato. L'icona è vicino all'orologio.

All'inizio c'è solo il gatto, perché nel programma non ci sono modelli. Per aggiungere altri personaggi metti i tuoi `.bin` nella cartella `modelli` che trovi accanto: vedi la [guida ai modelli](GUIDA-MODELLI.md).

Il programma non ha una firma digitale, quindi Windows potrebbe mostrare un avviso. Se preferisci, puoi compilarlo da solo come spiegato qui sotto.

## Mac con chip Intel: programma pronto

Scarica lo zip per Mac Intel dall'[ultima versione](https://github.com/mtmattia/pokecursor/releases/latest) (macOS 12 o successivo), estrailo e apri `PokeCursor`: non va installato. L'icona è nella barra dei menu, in alto a destra.

L'app non è firmata con un account Apple: se macOS la blocca, vai in **Impostazioni di Sistema → Privacy e sicurezza** e scegli **Apri comunque**.

**Permessi.** Su Mac alcune funzioni si attivano solo se dai il permesso, in **Impostazioni di Sistema → Privacy e sicurezza**:

- **Monitoraggio input**: fa muovere le zampe quando scrivi. Dopo averlo attivato, chiudi PokeCursor e riaprilo. Con una nuova versione può servire toglierlo dall'elenco e riaggiungerlo.
- **File e cartelle**: se PokeCursor è in Download, Scrivania o Documenti, macOS può chiedere l'accesso a quella cartella. Serve per leggere i personaggi in `modelli`.

I tuoi `.bin` vanno nella cartella `modelli` che trovi accanto. Puoi metterli anche in `~/Library/Application Support/PokeCursor/modelli`.

## Come compilare il programma

Per i Mac con chip Apple e per Linux non c'è un programma pronto: va compilato sul proprio computer.

### 1. Scaricare il codice

Premi **Code → Download ZIP** in cima alla pagina del repository ed estrai lo zip in una cartella, per esempio `C:\PokeCursor`.

### 2. Aggiungere i modelli 3D (facoltativo)

Il gatto è disegnato dal codice e c'è sempre. Gli altri personaggi sono file `.bin` che il programma legge all'avvio dalla cartella `modelli`: si aggiungono e si tolgono senza ricompilare.

**Per creare un personaggio tuo segui la [guida ai modelli](GUIDA-MODELLI.md).**

La cartella `modelli` può stare accanto al programma oppure in quella personale:

| Sistema | Accanto al programma | Cartella personale |
|---|---|---|
| Windows | vicino a `PokeCursor.exe` | `%LOCALAPPDATA%\PokeCursor\modelli` |
| Mac | vicino a `PokeCursor.app` | `~/Library/Application Support/PokeCursor/modelli` |
| KDE | `kde/bin/modelli` | `~/.local/share/PokeCursor/modelli` |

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

2. Compila le due versioni, o solo quella per il tuo Mac:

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

La versione Intel è stata provata su un Mac vero con macOS 13. Quella per chip Apple non è ancora stata provata.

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
- non riconosce il cursore di testo né quello di attesa, quindi non si sposta da quello che stai leggendo;
- trascinando con il tasto sinistro si attacca al puntatore solo se sposti una finestra o parti dalla scrivania: in tutti gli altri casi potresti selezionare del testo, quindi si fa da parte;
- con il touchpad non vede lo scorrimento con due dita né il tocco usato come clic, solo i pulsanti veri.

I file `.bin` che si trovano nella cartella `modelli` del progetto vengono copiati in `kde/bin/modelli` quando compili.

---

## Diritti e marchi

PokeCursor è un progetto amatoriale, gratuito e non ufficiale: non è collegato ad altre aziende o marchi, né approvato o sponsorizzato da loro. Il repository contiene il codice e il programma per Windows, senza modelli 3D né suoni di terzi. Le animazioni in questa pagina mostrano anche personaggi aggiunti a parte: i diritti appartengono ai rispettivi proprietari.
