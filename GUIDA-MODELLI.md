# Creare un personaggio per PokeCursor

Questa guida vale per qualsiasi modello 3D: un animale, un robot, un pupazzo. Alla fine avrai un file `.bin` da mettere nella cartella `modelli`, e il personaggio comparirà nel menu con il nome del file.

Non serve ricompilare il programma e non serve saper programmare. Serve un po' di pratica con Blender.

> **Usa solo modelli tuoi**, oppure con una licenza che ti permette di modificarli. Se vuoi distribuire il `.bin`, la licenza deve permettere anche quello.

## In breve

1. Crea l'esempio con `strumenti/modello.py`.
2. Aprilo in Blender e sostituisci l'animale con il tuo modello, tenendo lo scheletro.
3. Esporta in `.glb` e trasformalo in `.bin`.
4. Metti il `.bin` in `modelli` e riavvia PokeCursor.

## Che cosa serve

- [Blender](https://www.blender.org/download/), gratuito. La guida è stata provata con la versione 5.0.
- [Python 3](https://www.python.org/downloads/) con Pillow:

  ```sh
  python -m pip install pillow
  ```

  Su Mac scrivi `python3` al posto di `python`, qui e nei comandi seguenti. Su Arch e CachyOS installa Pillow con `sudo pacman -S --needed python-pillow`.

I comandi vanno dati in un terminale aperto nella cartella del progetto, quella con `README.md`.

## 1. Partire dall'esempio

```sh
python strumenti/modello.py esempio esempio
```

Nella cartella `esempio` trovi:

| File | Che cos'è |
|---|---|
| `esempio.glb` | un animale inventato, con lo scheletro già pronto |
| `corpo.png`, `occhi.png`, `bocca.png`, `guance.png` | le sue immagini |
| `shiny/` | le stesse immagini con altri colori |

Per vedere subito se tutto funziona, trasformalo così com'è:

```sh
python strumenti/modello.py converti esempio/esempio.glb modelli/esempio.bin --shiny esempio/shiny
```

Riavvia PokeCursor: nel menu **Personaggio** ci sono **esempio** ed **esempio Shiny**. Quando non ti servono più, cancella `modelli/esempio.bin`.

## 2. Mettere il proprio modello

1. In Blender apri un file vuoto e scegli **File > Import > glTF 2.0**, poi `esempio.glb`. Compaiono l'oggetto `animale` e l'armatura `scheletro`.
2. Importa o modella il tuo personaggio. Vanno bene tutti i formati che Blender sa aprire, come `.fbx`, `.obj`, `.stl`, `.gltf` o `.blend`.
3. Se il modello ha già un suo scheletro, toglilo: selezionalo, scegli **Object > Parent > Clear and Keep Transformation**, poi elimina la vecchia armatura e il modificatore **Armature** del modello.
4. Portalo nella posizione dell'esempio, usando `animale` come riferimento:
   - il muso guarda verso **-Y**, cioè verso di te nella vista frontale (tasto **1** del tastierino);
   - i piedi toccano terra ad altezza **0**;
   - è alto circa **36** unità, orecchie comprese, e centrato sull'asse X;
   - sta in piedi, con le zampe dritte verso il basso.
5. Selezionalo e premi **Ctrl+A > All Transforms**.
6. Elimina `animale`.

Il modello può avere al massimo 65535 vertici. Conviene stare sotto i 10000 triangoli, perché sullo schermo il personaggio è alto un centinaio di pixel: con il modificatore **Decimate** si riducono in fretta.

## 3. Sistemare lo scheletro

Il programma muove 32 ossa, riconosciute dal nome. **Non rinominarle, non eliminarle e non cambiare chi è attaccato a chi.** Puoi invece spostarle, in **Edit Mode**, per farle combaciare con il tuo modello.

Conta il punto in cui l'osso comincia (**Head**), perché è lì che la parte si piega.

| Ossa | Dove vanno |
|---|---|
| `origine`, `radice` | a terra, al centro: non spostarle |
| `bacino`, `schiena`, `petto` | lungo il corpo, da dietro in avanti |
| `testa` | alla base del collo |
| `orecchio_1`, `_2`, `_3` (`.L` e `.R`) | dalla base alla punta di ogni orecchio |
| `spalla`, `braccio`, `avambraccio`, `mano` (`.L` e `.R`) | zampe davanti: attacco, spalla, gomito, polso |
| `fianchi` | nello stesso punto di `bacino` |
| `coscia`, `gamba`, `piede`, `dita` (`.L` e `.R`) | zampe dietro: anca, ginocchio, caviglia, punta |
| `coda_1`, `_2`, `_3` | dalla base alla punta della coda |

`.L` è la sinistra del personaggio, cioè il lato delle X positive.

**Se una parte non c'è**, per esempio la coda o le orecchie, lascia le sue ossa dove sono. Basta che nessun vertice le segua.

**Se ti servono ossa in più**, per esempio per le dita o un ciuffo, puoi aggiungerle come figlie di quelle esistenti. Il programma non le anima: si muovono insieme all'osso a cui sono attaccate.

## 4. Attaccare il modello allo scheletro

1. In **Object Mode** seleziona prima il modello, poi con **Maiusc** lo scheletro.
2. Premi **Ctrl+P** e scegli **Armature Deform > With Automatic Weights**.
3. Prova in **Pose Mode**: ruota `testa`, `braccio.L` e `coda_1` e guarda se si muovono le parti giuste. Alla fine annulla le rotazioni con **Alt+R**.

Se una parte segue l'osso sbagliato, seleziona i suoi vertici in **Edit Mode** e assegnali al gruppo giusto in **Object Data > Vertex Groups**. Per i pezzi rigidi, come una testa o un casco, conviene assegnare tutto a un solo osso con peso 1.

Ogni vertice può seguire fino a 4 ossa. Se Blender avvisa che sono di più, tiene le 4 più importanti.

## 5. Colori e immagini

### Il corpo

Ogni materiale può avere una **tinta unita** oppure un'**immagine** in **Base Color**. Puoi usarne più di uno: lo strumento li riunisce da solo.

- Le immagini vanno collegate direttamente a **Base Color**. I colori fatti con altri nodi vanno prima trasformati in un'immagine (**Bake**).
- L'immagine non deve ripetersi: la mappa UV deve starci dentro.
- La trasparenza non c'è: le parti trasparenti diventano bianche.
- Luci, riflessi e rilievi non si vedono, perché il personaggio è disegnato a colori piatti con un bordo bianco.

Il corpo occupa in tutto un'immagine 256×256, divisa tra i materiali. Se vuoi usarla tutta, metti un solo materiale chiamato `corpo` con un'immagine 256×256. In quel caso lascia un quadratino intorno al punto **x 204, y 20** (dall'angolo in alto a sinistra) con un colore più scuro del corpo: serve per le zampe più lontane.

### Il viso che cambia espressione

È facoltativo. Se occhi e bocca sono semplicemente dipinti sul corpo, il personaggio funziona ma non chiude gli occhi.

Per avere le espressioni, il viso va fatto con pezzi di superficie separati, appena sopra la testa, e con questi nomi di materiale:

| Materiale | Riga 1 | Riga 2 | Riga 3 |
|---|---|---|---|
| `occhi` | aperti | socchiusi | chiusi |
| `bocca` | normale | quando lo trascini | spalancata |
| `guance` | normali | accese | molto accese |

Ogni immagine è 256×256, divisa in quattro righe alte 64 pixel, una sotto l'altra. La quarta non viene usata. **La mappa UV deve stare tutta nella prima riga**, quella in alto: è il programma a scendere alle altre. Puoi usare solo alcuni di questi materiali.

Le immagini dell'esempio mostrano come si fa: puoi ridisegnarci sopra.

### La seconda colorazione

Per avere anche la versione **Shiny**, prepara una cartella con le immagini alternative. Ogni immagine ha il nome del suo materiale, per esempio `corpo.png`, `occhi.png` o `Rosso.png`. Quelle che mancano restano uguali.

## 6. Esportare e convertire

1. In Blender scegli **File > Export > glTF 2.0**, formato **glTF Binary (.glb)**. Le altre opzioni vanno bene come sono; lascia spenta **Compression**.
2. Converti il file:

   ```sh
   python strumenti/modello.py converti mio.glb modelli/mio.bin
   ```

   Con la seconda colorazione aggiungi `--shiny cartella`. Per sostituire un `.bin` già fatto aggiungi `--forza`.

Se va tutto bene compare `Fatto`, insieme alle misure e agli eventuali consigli.

Puoi controllare un `.bin` in qualsiasi momento:

```sh
python strumenti/modello.py controlla modelli/mio.bin
```

## 7. Usarlo

Metti il file in una di queste cartelle, poi chiudi e riapri PokeCursor:

| Sistema | Accanto al programma | Cartella personale |
|---|---|---|
| Windows | `modelli` vicino a `PokeCursor.exe` | `%LOCALAPPDATA%\PokeCursor\modelli` |
| Mac | `modelli` vicino a `PokeCursor.app` | `~/Library/Application Support/PokeCursor/modelli` (consigliata) |
| KDE | `kde/bin/modelli` | `~/.local/share/PokeCursor/modelli` |

Se la cartella non c'è, creala. Se lo stesso nome è in tutte e due, vale quello accanto al programma.

Il nome del file è il nome nel menu: `Volpe rossa.bin` diventa **Volpe rossa**. I nomi `mud`, `litten`, `sprig` e `pika` sono riservati.

## Che cosa si può cambiare e che cosa no

Con un `.bin` cambi forma, proporzioni, colori ed espressioni. I movimenti sono quelli del programma:

- cammina a quattro zampe, corre, si siede, si lava, dorme e si appallottola. **Anche un personaggio con due gambe si muoverà a quattro zampe**;
- quando gli fai le coccole, muovendo un po' il puntatore avanti e indietro, fa le feste con il cuoricino;
- quando cambi il volume dice `OHI!`;
- ai clic risponde con scintille e fulmini;
- quando il computer è in attesa, le spirali compaiono nel punto in cui l'esempio ha gli occhi. Se vuoi che combacino, tieni gli occhi del tuo personaggio nella stessa posizione.

Per movimenti o effetti nuovi bisogna modificare `src/PokeCursor.cs` e ricompilare.

## Se qualcosa non va

| Messaggio o problema | Che cosa fare |
|---|---|
| `mancano queste ossa` | un osso è stato rinominato o eliminato: riprendi lo scheletro dell'esempio |
| `non e' collegato allo scheletro` | ripeti il punto 4, oppure elimina gli oggetti che non servono |
| `vertici che non seguono nessun osso` | qualche pezzo è rimasto senza peso: assegnalo a un osso |
| `la mappa UV esce dalla prima riga` | sposta le UV del viso nel quarto in alto dell'immagine |
| `la texture si ripete` | rifai la mappa UV dentro l'immagine, per esempio con **Smart UV Project** e **Bake** |
| `posizioni diverse` | **Ctrl+A > All Transforms** su ogni oggetto, oppure uniscili con **Ctrl+J** |
| il personaggio non è nel menu | il file non è nella cartella giusta, o è incompleto: usa `controlla` |
| nel menu è grigio | il file è rovinato: usa `controlla` |
| guarda all'indietro | il muso deve essere verso **-Y** |
| è troppo grande o sprofonda | altezza circa 36 e piedi a 0, poi **Ctrl+A** |
| una zampa si allunga in modo strano | sposta l'inizio delle ossa su spalla, gomito e polso, poi rifai i pesi |

## Il formato `.bin`

Serve solo a chi vuole scrivere un proprio convertitore. Tutto è in little-endian:

1. per ogni osso: indice del genitore (int32, sempre minore del proprio; -1 per il primo) e perno x, y, z (3 float32);
2. numero di vertici e numero di indici (2 int32);
3. per ogni vertice, 41 byte: posizione (3 float32), u e v da 0 a 1 (2 float32), 4 ossa (4 byte), 4 pesi (4 float32), materiale (1 byte);
4. gli indici dei triangoli (uint16);
5. le immagini 256×256, un int32 `0xAARRGGBB` per pixel: prima tutte quelle normali, poi tutte quelle shiny.

Nel programma x va verso la sinistra del personaggio, y in avanti e z in alto. Per lo scheletro di questa guida le ossa sono 32, nell'ordine scritto in `strumenti/modello.py`. I materiali sono 0 corpo, 1 occhi, 2 bocca e 3 guance, e le immagini sono 8.

Il programma accetta anche altri tre scheletri, da 35, 52 e 66 ossa, con 4, 8 e 12 immagini. Li riconosce dalla lunghezza del file, che deve corrispondere al byte.
