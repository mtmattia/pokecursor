# PokeCursor

[English](README.md) · [Italiano](README.it.md) · [Français](README.fr.md) · **Deutsch** · [Español](README.es.md) · [简体中文](README.zh.md) · [日本語](README.ja.md)

> Das Programm und die Übersetzungen wurden vollständig mit KI erstellt.

Ein kleiner animierter Begleiter, der dem Mauszeiger auf dem Desktop folgt, für Windows, Mac und Linux mit KDE Plasma 6.

Wer einen **cat cursor** oder einen **nyan cursor** sucht, also ein Kätzchen, das der Maus nachläuft, ist hier richtig.

| Die Katze |
|:---:|
| <img src="animazioni/gatto.gif" width="624" alt="Die Katze geht, rennt, schlägt mit der Pfote, schnurrt, rollt sich ein, schläft und tippt auf einer Tastatur"> |

| Deine eigenen Figuren | |
|:---:|:---:|
| <img src="animazioni/personaggio-1.gif" width="400" alt="Deine eigenen Figuren: Beispiel 1"> | <img src="animazioni/personaggio-2.gif" width="400" alt="Deine eigenen Figuren: Beispiel 2"> |
| <img src="animazioni/personaggio-3.gif" width="400" alt="Deine eigenen Figuren: Beispiel 3"> | <img src="animazioni/personaggio-4.gif" width="400" alt="Deine eigenen Figuren: Beispiel 4"> |

Nur die Katze gehört zum Programm: Die anderen sind Beispiele für Figuren, die separat hinzugefügt wurden, siehe die [Anleitung für Modelle](GUIDA-MODELLI.md) (auf Italienisch).

- Der Begleiter geht, rennt, setzt sich, putzt sich und schläft, wenn die Maus stillsteht.
- Es gibt eine Katze mit sechs Fellfarben und einer, die du frei einfärben kannst (Menü **Fell**). Sie schlägt mit der Pfote dorthin, wo du klickst, und kommt angerannt, wenn du weit weg bist. Näherst du den Zeiger langsam, weicht sie ein wenig zurück; hältst du die Maus dann still, kommt sie schnuppern, reibt sich daran und schnurrt. Der Ton lässt sich mit **Schnurrgeräusch** ausschalten.
- Bewege den Zeiger ein wenig hin und her, um sie zu streicheln: Die Katze schnurrt, die anderen freuen sich und zeigen ein kleines Herz.
- Links-, Rechts- und Mittelklick: ein eigener Effekt für jede Figur. Mit dem Mausrad rollt sie sich zur Kugel.
- Wenn du schreibst, geht sie in die Ecke und tippt auf einer kleinen Tastatur.
- Sie weicht dem Text aus, den du liest oder markierst, und wenn du sie gerade ziehst, lässt sie los, sobald du mit dem Markieren beginnst (Windows und Mac).
- Wenn der Computer beschäftigt ist, werden ihre Augen zu Spiralen (nur Windows).
- Beim Ändern der Lautstärke erscheint eine Sprechblase, die größer und kleiner wird.

- Du kannst **eigene Figuren** hinzufügen, ohne neu zu kompilieren: siehe die [Anleitung für Modelle](GUIDA-MODELLI.md) (auf Italienisch).

Figur, Größe und die Apps, in denen sie ausgeblendet wird, wählst du über das Symbol neben der Uhr. Die Menüs gibt es in sieben Sprachen: Sie folgen der Sprache des Computers oder der, die du unter **Sprache** wählst. Im fertigen Windows-Programm sind sie bis Version 1.1.2 nur auf Italienisch.

Die Tasten dienen nur dazu, die Pfoten zu bewegen: Sie bleiben im Arbeitsspeicher und werden weder gespeichert noch gesendet.

## Windows: fertiges Programm

Lade die Zip-Datei für Windows aus der [neuesten Version](https://github.com/mtmattia/pokecursor/releases/latest) herunter (64-Bit-Windows), entpacke sie in einen eigenen Ordner und öffne `PokeCursor.exe`: Eine Installation ist nicht nötig. Das Symbol ist neben der Uhr.

Am Anfang gibt es nur die Katze, weil das Programm keine Modelle enthält. Um andere Figuren hinzuzufügen, lege deine `.bin`-Dateien in den Ordner `modelli` daneben: siehe die [Anleitung für Modelle](GUIDA-MODELLI.md) (auf Italienisch).

Das Programm hat keine digitale Signatur, deshalb zeigt Windows möglicherweise eine Warnung. Wenn du willst, kannst du es wie unten beschrieben selbst kompilieren.

## Mac mit Intel-Chip: fertiges Programm

Lade die Zip-Datei für Intel-Macs aus der [neuesten Version](https://github.com/mtmattia/pokecursor/releases/latest) herunter (macOS 12 oder neuer), entpacke sie und öffne `PokeCursor`: Eine Installation ist nicht nötig. Das Symbol ist oben rechts in der Menüleiste.

Die App ist nicht mit einem Apple-Konto signiert: Falls macOS sie blockiert, gehe zu **Systemeinstellungen → Datenschutz & Sicherheit** und wähle **Dennoch öffnen**.

**Berechtigungen.** Auf dem Mac funktioniert manches erst, wenn du es unter **Systemeinstellungen → Datenschutz & Sicherheit** erlaubst:

- **Eingabeüberwachung**: bewegt die Pfoten beim Schreiben. Beende PokeCursor nach dem Einschalten und öffne es erneut. Bei einer neuen Version musst du es eventuell aus der Liste entfernen und wieder hinzufügen.
- **Dateien und Ordner**: Liegt PokeCursor in Downloads, Schreibtisch oder Dokumente, fragt macOS eventuell nach dem Zugriff auf diesen Ordner. Er ist nötig, um die Figuren in `modelli` zu lesen.

Deine `.bin`-Dateien kommen in den Ordner `modelli` daneben. Du kannst sie auch hier ablegen: `~/Library/Application Support/PokeCursor/modelli`.

## Das Programm kompilieren

Für Macs mit Apple-Chip und für Linux gibt es kein fertiges Programm: Es muss auf dem eigenen Computer kompiliert werden.

### 1. Den Code herunterladen

Klicke oben auf der Seite des Repositorys auf **Code → Download ZIP** und entpacke die Zip-Datei in einen Ordner, zum Beispiel `C:\PokeCursor`.

### 2. 3D-Modelle hinzufügen (optional)

Die Katze wird vom Code gezeichnet und ist immer da. Die anderen Figuren sind `.bin`-Dateien, die das Programm beim Start aus dem Ordner `modelli` liest: Sie lassen sich ohne neues Kompilieren hinzufügen und entfernen.

**Um eine eigene Figur zu erstellen, folge der [Anleitung für Modelle](GUIDA-MODELLI.md) (auf Italienisch).**

Der Ordner `modelli` kann neben dem Programm oder im persönlichen Ordner liegen:

| System | Neben dem Programm | Persönlicher Ordner |
|---|---|---|
| Windows | neben `PokeCursor.exe` | `%LOCALAPPDATA%\PokeCursor\modelli` |
| Mac | neben `PokeCursor.app` | `~/Library/Application Support/PokeCursor/modelli` |
| KDE | `kde/bin/modelli` | `~/.local/share/PokeCursor/modelli` |

### 3a. Windows

Es muss nichts installiert werden: Verwendet wird der Compiler von .NET Framework 4, der in 64-Bit-Windows schon vorhanden ist.

1. Öffne den Projektordner, klicke mit der rechten Maustaste auf eine freie Stelle und wähle **In Terminal öffnen**.
2. Gib ein:

   ```powershell
   powershell -ExecutionPolicy Bypass -File compila.ps1
   ```

3. Wenn `Fatto: PokeCursor.exe` (fertig) erscheint, öffne `PokeCursor.exe`. Das Symbol ist neben der Uhr: Dort wählst du Figur und Größe oder **Beenden**.

Falls beim Kompilieren `PokeCursor.exe` nicht geschrieben werden kann, schließe zuerst das bereits laufende Programm.

### 3b. Mac

Du brauchst das [.NET 10 SDK](https://dotnet.microsoft.com/download) und Python 3 mit Pillow (`python3 -m pip install pillow`).

1. Wechsle im Terminal in den Ordner `mac` des Projekts und bereite den Code vor:

   ```sh
   python3 mac.py
   ```

2. Kompiliere beide Versionen oder nur die für deinen Mac:

   ```sh
   dotnet publish app.csproj -c Release -r osx-arm64 -o pub/arm64
   dotnet publish app.csproj -c Release -r osx-x64 -o pub/x64
   ```

3. Erstelle die Apps:

   ```sh
   python3 bundle.py
   ```

4. In `out` findest du `PokeCursor-Mac-Apple.zip` (Apple-Chip) und `PokeCursor-Mac-Intel.zip` (Intel). Öffne die passende Datei und starte `PokeCursor`.

Die App ist nicht mit einem Apple-Konto signiert: Falls macOS sie blockiert, gehe zu **Systemeinstellungen → Datenschutz & Sicherheit** und wähle **Dennoch öffnen**. Damit sich die Pfoten beim Schreiben bewegen, ist auch die Berechtigung **Eingabeüberwachung** nötig.

Die Intel-Version wurde auf einem echten Mac mit macOS 13 ausprobiert. Die Version für Apple-Chips wurde noch nicht ausprobiert.

### 3c. Linux mit KDE

Du brauchst **KDE Plasma 6 in einer Wayland-Sitzung**. Getestet auf CachyOS (Arch) mit Plasma 6.8 und .NET 11; andere Distributionen wurden nicht getestet.

1. Installiere, was nötig ist:

   ```sh
   sudo pacman -S --needed dotnet-sdk python-pyqt6 libpulse cairo libx11 libxfixes xorg-xwayland
   ```

2. Öffne ein Terminal im Projektordner, also dem mit `README.md`, und kompiliere:

   ```sh
   sh kde/compila.sh
   ```

   Am Ende muss `0 Error(s)` erscheinen, oder dasselbe in deiner Sprache.

3. Optional: Erlaube PokeCursor, Klicks, Mausrad und Tasten zu sehen. **Ohne diese Berechtigung startet es trotzdem und folgt dem Zeiger, reagiert aber nicht auf Klicks, Mausrad und Tasten.**

   > **Achtung:** Die Berechtigung gilt nicht nur für PokeCursor. Mit der Gruppe `input` **können alle von deinem Benutzer gestarteten Programme mitlesen, was du tippst, auch Passwörter**. Erteile sie nur, wenn du den Programmen vertraust, die du verwendest.

   ```sh
   sudo usermod -aG input "$USER"
   ```

   Danach **starte den Computer neu** und prüfe: Die Ausgabe dieses Befehls muss `input` enthalten.

   ```sh
   groups
   ```

4. Starte das Programm, wieder aus dem Projektordner:

   ```sh
   ./kde/bin/PokeCursor
   ```

   Das Symbol ist neben der Uhr: Dort wählst du Figur und Größe. Im Menü steht auch, ob Klicks und Tasten verbunden sind.

**Zum Beenden** wähle **Beenden** im Menü des Symbols oder drücke Strg+C in dem Terminal, aus dem du es gestartet hast. Für den automatischen Start gibt es den Eintrag **Mit KDE starten**, der anfangs ausgeschaltet ist. Verschiebe den Ordner `kde/bin` nach dem Einschalten nicht mehr.

**Um die Berechtigung zu entfernen**, gefolgt von einem Neustart:

```sh
sudo gpasswd -d "$USER" input
```

Die Geräte werden nur lesend und ohne Sperre geöffnet: Klicks und Tasten kommen wie immer bei den anderen Programmen an.

Unterschiede zu Windows:

- kein Laserpointer, weil ein Programm unter Wayland den Systemcursor nicht ändern kann;
- Text- und Wartecursor werden nicht erkannt, deshalb weicht die Figur dem Text, den du liest, nicht aus;
- beim Ziehen mit der linken Taste hängt sie sich nur an den Zeiger, wenn du ein Fenster verschiebst oder auf dem Desktop beginnst: In allen anderen Fällen könntest du Text markieren, also geht sie zur Seite;
- beim Touchpad sieht sie weder das Scrollen mit zwei Fingern noch das Tippen als Klick, nur die echten Tasten.

Die `.bin`-Dateien im Ordner `modelli` des Projekts werden beim Kompilieren nach `kde/bin/modelli` kopiert.

---

## Rechte und Marken

PokeCursor ist ein kostenloses, inoffizielles Hobbyprojekt: Es steht in keiner Verbindung zu anderen Unternehmen oder Marken und wird von ihnen weder unterstützt noch gesponsert. Das Repository enthält den Code und das Programm für Windows, ohne 3D-Modelle oder Töne Dritter. Die Animationen auf dieser Seite zeigen auch separat hinzugefügte Figuren: Die Rechte daran liegen bei den jeweiligen Inhabern.
