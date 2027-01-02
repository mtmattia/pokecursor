# PokeCursor

**English** · [Italiano](README.it.md) · [Français](README.fr.md) · [Deutsch](README.de.md) · [Español](README.es.md) · [简体中文](README.zh.md) · [日本語](README.ja.md)

> The program and the translations were made entirely with AI.

A small animated companion that follows the mouse pointer around your desktop, for Windows, Mac and Linux with KDE Plasma 6.

If you were looking for a **cat cursor** or a **nyan cursor**, a kitten that chases your mouse, here it is.

| The cat |
|:---:|
| <img src="animazioni/gatto.gif" width="624" alt="The cat walks, runs, swats, purrs, curls into a ball, sleeps and types on a keyboard"> |

| Your own characters | |
|:---:|:---:|
| <img src="animazioni/personaggio-1.gif" width="400" alt="Your own characters: example 1"> | <img src="animazioni/personaggio-2.gif" width="400" alt="Your own characters: example 2"> |
| <img src="animazioni/personaggio-3.gif" width="400" alt="Your own characters: example 3"> | <img src="animazioni/personaggio-4.gif" width="400" alt="Your own characters: example 4"> |

Only the cat comes with the program: the others are examples of characters added separately, see the [model guide](GUIDA-MODELLI.md) (in Italian).

- It walks, runs, sits, washes itself and sleeps when the mouse stays still.
- There is a cat, with six coats and one you can colour as you like (**Skin** menu). It swats where you click and, if you are far away, comes running. If you bring the pointer close slowly it draws back a little; then, if you keep the mouse still, it comes to sniff it, rubs against it and purrs. The sound can be turned off with **Purring sound**.
- Move the pointer gently back and forth to pet it: the cat purrs, the others are delighted and show a little heart.
- Left, right and middle click: a different effect for each character. The wheel rolls it up into a ball.
- When you type, it goes to the corner and taps on a tiny keyboard.
- It moves off the text you are reading or selecting, and if you are dragging it, it lets go as soon as you start selecting (Windows and Mac).
- When the computer is busy its eyes turn into spirals (Windows only).
- When you change the volume, a speech bubble appears that grows and shrinks.

- You can add **your own characters** without recompiling: see the [model guide](GUIDA-MODELLI.md) (in Italian).

The character, its size and the apps in which to hide it are chosen from the icon near the clock. The menus are in seven languages: they follow the language of the computer, or the one you choose under **Language**. The ready-made Windows program up to version 1.1.2 has them only in Italian.

Your keystrokes are only used to move the paws: they stay in memory and are never saved or sent.

## Windows: ready-made program

Download the Windows zip from the [latest release](https://github.com/mtmattia/pokecursor/releases/latest) (64-bit Windows), extract it to a folder of yours and open `PokeCursor.exe`: there is nothing to install. The icon is near the clock.

At first there is only the cat, because the program contains no models. To add other characters, put your `.bin` files in the `modelli` folder next to it: see the [model guide](GUIDA-MODELLI.md) (in Italian).

The program has no digital signature, so Windows may show a warning. If you prefer, you can compile it yourself as explained below.

## Mac with an Intel chip: ready-made program

Download the Mac Intel zip from the [latest release](https://github.com/mtmattia/pokecursor/releases/latest) (macOS 12 or later), extract it and open `PokeCursor`: there is nothing to install. The icon is in the menu bar, at the top right.

The app is not signed with an Apple account: if macOS blocks it, go to **System Settings → Privacy & Security** and choose **Open Anyway**.

**Permissions.** On Mac some functions only work once you allow them, in **System Settings → Privacy & Security**:

- **Input Monitoring**: moves the paws when you type. After turning it on, quit PokeCursor and open it again. With a new version you may have to remove it from the list and add it again.
- **Files and Folders**: if PokeCursor is in Downloads, Desktop or Documents, macOS may ask for access to that folder. It is needed to read the characters in `modelli`.

Your `.bin` files go in the `modelli` folder next to it. You can also put them in `~/Library/Application Support/PokeCursor/modelli`.

## Compiling the program

There is no ready-made program for Macs with an Apple chip and for Linux: it has to be compiled on your own computer.

### 1. Download the code

Press **Code → Download ZIP** at the top of the repository page and extract the zip to a folder, for example `C:\PokeCursor`.

### 2. Add 3D models (optional)

The cat is drawn by the code and is always there. The other characters are `.bin` files that the program reads at startup from the `modelli` folder: you can add and remove them without recompiling.

**To create your own character, follow the [model guide](GUIDA-MODELLI.md) (in Italian).**

The `modelli` folder can be next to the program or in your personal folder:

| System | Next to the program | Personal folder |
|---|---|---|
| Windows | next to `PokeCursor.exe` | `%LOCALAPPDATA%\PokeCursor\modelli` |
| Mac | next to `PokeCursor.app` | `~/Library/Application Support/PokeCursor/modelli` |
| KDE | `kde/bin/modelli` | `~/.local/share/PokeCursor/modelli` |

### 3a. Windows

Nothing to install: it uses the .NET Framework 4 compiler already present in 64-bit Windows.

1. Open the project folder, right-click an empty spot and choose **Open in Terminal**.
2. Type:

   ```powershell
   powershell -ExecutionPolicy Bypass -File compila.ps1
   ```

3. When `Fatto: PokeCursor.exe` (done) appears, open `PokeCursor.exe`. The icon is near the clock: from there you choose the character and size, or **Quit**.

If the compiler cannot write `PokeCursor.exe`, first close the program if it is already running.

### 3b. Mac

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) and Python 3 with Pillow (`python3 -m pip install pillow`).

1. In Terminal, go to the project's `mac` folder and prepare the code:

   ```sh
   python3 mac.py
   ```

2. Compile both versions, or only the one for your Mac:

   ```sh
   dotnet publish app.csproj -c Release -r osx-arm64 -o pub/arm64
   dotnet publish app.csproj -c Release -r osx-x64 -o pub/x64
   ```

3. Create the apps:

   ```sh
   python3 bundle.py
   ```

4. In `out` you will find `PokeCursor-Mac-Apple.zip` (Apple chip) and `PokeCursor-Mac-Intel.zip` (Intel). Open the right one and start `PokeCursor`.

The app is not signed with an Apple account: if macOS blocks it, go to **System Settings → Privacy & Security** and choose **Open Anyway**. For the paws to move when you type, it also needs the **Input Monitoring** permission.

The Intel version has been tried on a real Mac with macOS 13. The Apple chip version has not been tried yet.

### 3c. Linux with KDE

You need **KDE Plasma 6 in a Wayland session**. It has been tested on CachyOS (Arch) with Plasma 6.8 and .NET 11; other distributions have not been tested.

1. Install what is needed:

   ```sh
   sudo pacman -S --needed dotnet-sdk python-pyqt6 libpulse cairo libx11 libxfixes xorg-xwayland
   ```

2. Open a terminal in the project folder, the one with `README.md`, and compile:

   ```sh
   sh kde/compila.sh
   ```

   At the end you should see `0 Error(s)`, or the same in your language.

3. Optional: let PokeCursor see clicks, wheel and keys. **Without this permission it still starts and follows the pointer, but it does not react to clicks, wheel and keys.**

   > **Warning:** the permission does not apply to PokeCursor alone. With the `input` group **every program started by your user can read what you type, passwords included**. Grant it only if you trust the programs you use.

   ```sh
   sudo usermod -aG input "$USER"
   ```

   Then **restart the computer** and check: the list printed by this command must contain `input`.

   ```sh
   groups
   ```

4. Start the program, again from the project folder:

   ```sh
   ./kde/bin/PokeCursor
   ```

   The icon is near the clock: from there you choose the character and size. The menu also says whether clicks and keys are connected.

**To close it**, choose **Quit** from the icon's menu, or press Ctrl+C in the terminal you started it from. To have it start by itself there is the **Start with KDE** item, off at first. Do not move the `kde/bin` folder after turning it on.

**To remove the permission**, followed by a restart:

```sh
sudo gpasswd -d "$USER" input
```

Devices are opened read-only and without locking them: clicks and keys reach the other programs as usual.

Differences from Windows:

- no laser pointer, because on Wayland a program cannot change the system cursor;
- it does not recognise the text cursor or the busy one, so it does not move off what you are reading;
- when you drag with the left button it clings to the pointer only if you are moving a window or start from the desktop: in all other cases you might be selecting text, so it steps aside;
- with a touchpad it does not see two-finger scrolling or tap-to-click, only the physical buttons.

The `.bin` files in the project's `modelli` folder are copied to `kde/bin/modelli` when you compile.

---

## Rights and trademarks

PokeCursor is an amateur, free and unofficial project: it is not affiliated with, endorsed or sponsored by any other company or brand. The repository contains the code and the Windows program, without third-party 3D models or sounds. The animations on this page also show characters added separately: the rights to them belong to their respective owners.
