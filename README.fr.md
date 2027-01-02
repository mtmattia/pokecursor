# PokeCursor

[English](README.md) · [Italiano](README.it.md) · **Français** · [Deutsch](README.de.md) · [Español](README.es.md) · [简体中文](README.zh.md) · [日本語](README.ja.md)

> Le programme et les traductions ont été entièrement réalisés avec l'IA.

Un petit compagnon animé qui suit le pointeur de la souris sur le bureau, pour Windows, Mac et Linux avec KDE Plasma 6.

Si vous cherchiez un **cat cursor** ou un **nyan cursor**, c'est-à-dire un chaton qui court après la souris, le voici.

| Le chat |
|:---:|
| <img src="animazioni/gatto.gif" width="624" alt="Le chat marche, court, donne des coups de patte, ronronne, se roule en boule, dort et tape au clavier"> |

| Vos personnages | |
|:---:|:---:|
| <img src="animazioni/personaggio-1.gif" width="400" alt="Vos personnages: exemple 1"> | <img src="animazioni/personaggio-2.gif" width="400" alt="Vos personnages: exemple 2"> |
| <img src="animazioni/personaggio-3.gif" width="400" alt="Vos personnages: exemple 3"> | <img src="animazioni/personaggio-4.gif" width="400" alt="Vos personnages: exemple 4"> |

Seul le chat est fourni avec le programme : les autres sont des exemples de personnages ajoutés à part, voir le [guide des modèles](GUIDA-MODELLI.md) (en italien).

- Il marche, court, s'assoit, se lave et dort quand la souris ne bouge plus.
- Il y a un chat, avec six pelages et un à colorier à votre goût (menu **Pelage**). Il donne un coup de patte là où vous cliquez et, si vous êtes loin, il arrive en courant. Si vous approchez doucement le pointeur, il recule un peu ; si vous gardez ensuite la souris immobile, il vient la renifler, se frotte contre elle et ronronne. Le son se coupe avec **Son du ronronnement**.
- Bougez un peu le pointeur d'avant en arrière pour le caresser : le chat ronronne, les autres vous font la fête avec un petit cœur.
- Clic gauche, droit et central : un effet différent pour chaque personnage. Avec la molette, il se roule en boule.
- Quand vous écrivez, il va dans le coin et tape sur un petit clavier.
- Il s'écarte du texte que vous lisez ou sélectionnez et, si vous êtes en train de le déplacer, il lâche prise dès que vous commencez à sélectionner (Windows et Mac).
- Quand l'ordinateur est occupé, ses yeux deviennent des spirales (Windows uniquement).
- Quand vous changez le volume, une bulle apparaît, qui grandit et rapetisse.

- Vous pouvez ajouter **vos propres personnages** sans recompiler : voir le [guide des modèles](GUIDA-MODELLI.md) (en italien).

Le personnage, sa taille et les applications où le masquer se choisissent depuis l'icône près de l'horloge. Les menus existent en sept langues : ils suivent la langue de l'ordinateur, ou celle que vous choisissez dans **Langue**. Dans le programme Windows prêt à l'emploi, jusqu'à la version 1.1.2, ils sont seulement en italien.

Les touches servent seulement à bouger les pattes : elles restent en mémoire et ne sont ni enregistrées ni envoyées.

## Windows : programme prêt à l'emploi

Téléchargez le zip pour Windows depuis la [dernière version](https://github.com/mtmattia/pokecursor/releases/latest) (Windows 64 bits), extrayez-le dans un de vos dossiers et ouvrez `PokeCursor.exe` : il n'y a rien à installer. L'icône se trouve près de l'horloge.

Au début il n'y a que le chat, car le programme ne contient pas de modèles. Pour ajouter d'autres personnages, mettez vos fichiers `.bin` dans le dossier `modelli` qui se trouve à côté : voir le [guide des modèles](GUIDA-MODELLI.md) (en italien).

Le programme n'a pas de signature numérique, Windows peut donc afficher un avertissement. Si vous préférez, vous pouvez le compiler vous-même comme expliqué ci-dessous.

## Mac avec puce Intel : programme prêt à l'emploi

Téléchargez le zip pour Mac Intel depuis la [dernière version](https://github.com/mtmattia/pokecursor/releases/latest) (macOS 12 ou ultérieur), extrayez-le et ouvrez `PokeCursor` : il n'y a rien à installer. L'icône se trouve dans la barre des menus, en haut à droite.

L'application n'est pas signée avec un compte Apple : si macOS la bloque, allez dans **Réglages Système → Confidentialité et sécurité** et choisissez **Ouvrir quand même**.

**Autorisations.** Sur Mac, certaines fonctions ne marchent qu'après votre accord, dans **Réglages Système → Confidentialité et sécurité** :

- **Surveillance de l'entrée** : fait bouger les pattes quand vous écrivez. Après l'avoir activée, quittez PokeCursor et rouvrez-le. Avec une nouvelle version, il peut falloir le retirer de la liste et l'ajouter à nouveau.
- **Fichiers et dossiers** : si PokeCursor est dans Téléchargements, Bureau ou Documents, macOS peut demander l'accès à ce dossier. Il sert à lire les personnages dans `modelli`.

Vos fichiers `.bin` vont dans le dossier `modelli` qui se trouve à côté. Vous pouvez aussi les mettre dans `~/Library/Application Support/PokeCursor/modelli`.

## Compiler le programme

Il n'y a pas de programme prêt à l'emploi pour les Mac avec puce Apple ni pour Linux : il faut le compiler sur votre ordinateur.

### 1. Télécharger le code

Cliquez sur **Code → Download ZIP** en haut de la page du dépôt et extrayez le zip dans un dossier, par exemple `C:\PokeCursor`.

### 2. Ajouter les modèles 3D (facultatif)

Le chat est dessiné par le code et il est toujours là. Les autres personnages sont des fichiers `.bin` que le programme lit au démarrage dans le dossier `modelli` : ils s'ajoutent et s'enlèvent sans recompiler.

**Pour créer votre personnage, suivez le [guide des modèles](GUIDA-MODELLI.md) (en italien).**

Le dossier `modelli` peut se trouver à côté du programme ou dans votre dossier personnel :

| Système | À côté du programme | Dossier personnel |
|---|---|---|
| Windows | près de `PokeCursor.exe` | `%LOCALAPPDATA%\PokeCursor\modelli` |
| Mac | près de `PokeCursor.app` | `~/Library/Application Support/PokeCursor/modelli` |
| KDE | `kde/bin/modelli` | `~/.local/share/PokeCursor/modelli` |

### 3a. Windows

Rien à installer : on utilise le compilateur de .NET Framework 4, déjà présent dans Windows 64 bits.

1. Ouvrez le dossier du projet, faites un clic droit dans une zone vide et choisissez **Ouvrir dans le Terminal**.
2. Tapez :

   ```powershell
   powershell -ExecutionPolicy Bypass -File compila.ps1
   ```

3. Quand `Fatto: PokeCursor.exe` (terminé) apparaît, ouvrez `PokeCursor.exe`. L'icône se trouve près de l'horloge : vous y choisissez le personnage et la taille, ou **Quitter**.

Si la compilation ne parvient pas à écrire `PokeCursor.exe`, fermez d'abord le programme déjà ouvert.

### 3b. Mac

Il faut le [SDK .NET 10](https://dotnet.microsoft.com/download) et Python 3 avec Pillow (`python3 -m pip install pillow`).

1. Dans le Terminal, allez dans le dossier `mac` du projet et préparez le code :

   ```sh
   python3 mac.py
   ```

2. Compilez les deux versions, ou seulement celle de votre Mac :

   ```sh
   dotnet publish app.csproj -c Release -r osx-arm64 -o pub/arm64
   dotnet publish app.csproj -c Release -r osx-x64 -o pub/x64
   ```

3. Créez les applications :

   ```sh
   python3 bundle.py
   ```

4. Dans `out` vous trouverez `PokeCursor-Mac-Apple.zip` (puce Apple) et `PokeCursor-Mac-Intel.zip` (Intel). Ouvrez le bon et lancez `PokeCursor`.

L'application n'est pas signée avec un compte Apple : si macOS la bloque, allez dans **Réglages Système → Confidentialité et sécurité** et choisissez **Ouvrir quand même**. Pour que les pattes bougent quand vous écrivez, il faut aussi l'autorisation **Surveillance de l'entrée**.

La version Intel a été essayée sur un vrai Mac avec macOS 13. Celle pour puce Apple n'a pas encore été essayée.

### 3c. Linux avec KDE

Il faut **KDE Plasma 6 en session Wayland**. Testé sur CachyOS (Arch) avec Plasma 6.8 et .NET 11 ; les autres distributions n'ont pas été testées.

1. Installez ce qu'il faut :

   ```sh
   sudo pacman -S --needed dotnet-sdk python-pyqt6 libpulse cairo libx11 libxfixes xorg-xwayland
   ```

2. Ouvrez un terminal dans le dossier du projet, celui qui contient `README.md`, et compilez :

   ```sh
   sh kde/compila.sh
   ```

   À la fin doit apparaître `0 Error(s)`, ou l'équivalent dans votre langue.

3. Facultatif : permettez à PokeCursor de voir les clics, la molette et les touches. **Sans cette autorisation il démarre quand même et suit le pointeur, mais il ne réagit pas aux clics, à la molette ni aux touches.**

   > **Attention :** l'autorisation ne vaut pas seulement pour PokeCursor. Avec le groupe `input`, **tous les programmes lancés par votre utilisateur peuvent lire ce que vous tapez, mots de passe compris**. Ne l'accordez que si vous faites confiance aux programmes que vous utilisez.

   ```sh
   sudo usermod -aG input "$USER"
   ```

   Puis **redémarrez l'ordinateur** et vérifiez : la liste affichée par cette commande doit contenir `input`.

   ```sh
   groups
   ```

4. Lancez le programme, toujours depuis le dossier du projet :

   ```sh
   ./kde/bin/PokeCursor
   ```

   L'icône se trouve près de l'horloge : vous y choisissez le personnage et la taille. Le menu indique aussi si les clics et les touches sont reliés.

**Pour le fermer**, choisissez **Quitter** dans le menu de l'icône, ou appuyez sur Ctrl+C dans le terminal d'où vous l'avez lancé. Pour qu'il démarre tout seul, il y a l'option **Démarrer avec KDE**, désactivée au départ. Ne déplacez pas le dossier `kde/bin` après l'avoir activée.

**Pour retirer l'autorisation**, suivi d'un redémarrage :

```sh
sudo gpasswd -d "$USER" input
```

Les périphériques sont ouverts en lecture seule et sans les bloquer : les clics et les touches arrivent aux autres programmes comme d'habitude.

Différences par rapport à Windows :

- pas de pointeur laser, car sous Wayland un programme ne peut pas changer le curseur du système ;
- il ne reconnaît ni le curseur de texte ni celui d'attente, donc il ne s'écarte pas de ce que vous lisez ;
- en glissant avec le bouton gauche, il s'accroche au pointeur seulement si vous déplacez une fenêtre ou partez du bureau : dans tous les autres cas vous pourriez sélectionner du texte, donc il s'écarte ;
- avec un pavé tactile, il ne voit ni le défilement à deux doigts ni le toucher utilisé comme clic, seulement les vrais boutons.

Les fichiers `.bin` du dossier `modelli` du projet sont copiés dans `kde/bin/modelli` lors de la compilation.

---

## Droits et marques

PokeCursor est un projet amateur, gratuit et non officiel : il n'est lié à aucune autre entreprise ou marque, ni approuvé ou sponsorisé par elles. Le dépôt contient le code et le programme pour Windows, sans modèles 3D ni sons de tiers. Les animations de cette page montrent aussi des personnages ajoutés à part : leurs droits appartiennent à leurs propriétaires respectifs.
