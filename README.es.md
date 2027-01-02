# PokeCursor

[English](README.md) · [Italiano](README.it.md) · [Français](README.fr.md) · [Deutsch](README.de.md) · **Español** · [简体中文](README.zh.md) · [日本語](README.ja.md)

> El programa y las traducciones se han hecho íntegramente con IA.

Un pequeño compañero animado que sigue el puntero del ratón por el escritorio, para Windows, Mac y Linux con KDE Plasma 6.

Si buscabas un **cat cursor** o un **nyan cursor**, es decir, un gatito que persigue el ratón, aquí lo tienes.

| El gato |
|:---:|
| <img src="animazioni/gatto.gif" width="624" alt="El gato camina, corre, da zarpazos, ronronea, se hace una bola, duerme y escribe en un teclado"> |

| Tus personajes | |
|:---:|:---:|
| <img src="animazioni/personaggio-1.gif" width="400" alt="Tus personajes: ejemplo 1"> | <img src="animazioni/personaggio-2.gif" width="400" alt="Tus personajes: ejemplo 2"> |
| <img src="animazioni/personaggio-3.gif" width="400" alt="Tus personajes: ejemplo 3"> | <img src="animazioni/personaggio-4.gif" width="400" alt="Tus personajes: ejemplo 4"> |

El programa solo incluye el gato: los demás son ejemplos de personajes añadidos aparte, consulta la [guía de modelos](GUIDA-MODELLI.md) (en italiano).

- Camina, corre, se sienta, se lava y duerme cuando el ratón está quieto.
- Hay un gato, con seis pelajes y uno para colorear a tu gusto (menú **Pelaje**). Da un zarpazo donde haces clic y, si estás lejos, llega corriendo. Si acercas despacio el puntero, se echa un poco hacia atrás; si luego dejas quieto el ratón, viene a olisquearlo, se frota contra él y ronronea. El sonido se apaga en **Sonido del ronroneo**.
- Mueve un poco el puntero de un lado a otro para acariciarlo: el gato ronronea y los demás se alegran con un corazoncito.
- Clic izquierdo, derecho y central: un efecto distinto para cada personaje. Con la rueda se hace una bola.
- Cuando escribes, se va a la esquina y teclea en un pequeño teclado.
- Se aparta del texto que estás leyendo o seleccionando y, si lo estás arrastrando, se suelta en cuanto empiezas a seleccionar (Windows y Mac).
- Cuando el ordenador está ocupado, sus ojos se convierten en espirales (solo Windows).
- Al cambiar el volumen aparece un bocadillo que crece y se encoge.

- Puedes añadir **tus propios personajes** sin recompilar: consulta la [guía de modelos](GUIDA-MODELLI.md) (en italiano).

El personaje, el tamaño y las aplicaciones en las que ocultarlo se eligen desde el icono situado junto al reloj. Los menús están en siete idiomas: siguen el idioma del ordenador o el que elijas en **Idioma**. En el programa para Windows ya preparado, hasta la versión 1.1.2, están solo en italiano.

Las teclas solo sirven para mover las patas: se quedan en la memoria y no se guardan ni se envían.

## Windows: programa listo para usar

Descarga el zip para Windows de la [última versión](https://github.com/mtmattia/pokecursor/releases/latest) (Windows de 64 bits), extráelo en una carpeta tuya y abre `PokeCursor.exe`: no hay que instalar nada. El icono está junto al reloj.

Al principio solo está el gato, porque el programa no contiene modelos. Para añadir otros personajes, pon tus archivos `.bin` en la carpeta `modelli` que está al lado: consulta la [guía de modelos](GUIDA-MODELLI.md) (en italiano).

El programa no tiene firma digital, así que Windows podría mostrar un aviso. Si lo prefieres, puedes compilarlo tú mismo como se explica más abajo.

## Mac con chip Intel: programa listo para usar

Descarga el zip para Mac Intel de la [última versión](https://github.com/mtmattia/pokecursor/releases/latest) (macOS 12 o posterior), extráelo y abre `PokeCursor`: no hay que instalar nada. El icono está en la barra de menús, arriba a la derecha.

La aplicación no está firmada con una cuenta de Apple: si macOS la bloquea, ve a **Ajustes del Sistema → Privacidad y seguridad** y elige **Abrir igualmente**.

**Permisos.** En Mac algunas funciones solo se activan si das el permiso, en **Ajustes del Sistema → Privacidad y seguridad**:

- **Monitorización de entrada**: mueve las patas cuando escribes. Después de activarlo, cierra PokeCursor y vuelve a abrirlo. Con una versión nueva puede que tengas que quitarlo de la lista y añadirlo de nuevo.
- **Archivos y carpetas**: si PokeCursor está en Descargas, Escritorio o Documentos, macOS puede pedir acceso a esa carpeta. Hace falta para leer los personajes de `modelli`.

Tus archivos `.bin` van en la carpeta `modelli` que está al lado. También puedes ponerlos en `~/Library/Application Support/PokeCursor/modelli`.

## Cómo compilar el programa

Para los Mac con chip de Apple y para Linux no hay un programa listo para usar: hay que compilarlo en tu propio ordenador.

### 1. Descargar el código

Pulsa **Code → Download ZIP** en la parte superior de la página del repositorio y extrae el zip en una carpeta, por ejemplo `C:\PokeCursor`.

### 2. Añadir los modelos 3D (opcional)

El gato lo dibuja el código y siempre está. Los demás personajes son archivos `.bin` que el programa lee al iniciarse desde la carpeta `modelli`: se añaden y se quitan sin recompilar.

**Para crear tu propio personaje, sigue la [guía de modelos](GUIDA-MODELLI.md) (en italiano).**

La carpeta `modelli` puede estar junto al programa o en tu carpeta personal:

| Sistema | Junto al programa | Carpeta personal |
|---|---|---|
| Windows | junto a `PokeCursor.exe` | `%LOCALAPPDATA%\PokeCursor\modelli` |
| Mac | junto a `PokeCursor.app` | `~/Library/Application Support/PokeCursor/modelli` |
| KDE | `kde/bin/modelli` | `~/.local/share/PokeCursor/modelli` |

### 3a. Windows

No hace falta instalar nada: se usa el compilador de .NET Framework 4, ya presente en Windows de 64 bits.

1. Abre la carpeta del proyecto, haz clic derecho en un espacio vacío y elige **Abrir en Terminal**.
2. Escribe:

   ```powershell
   powershell -ExecutionPolicy Bypass -File compila.ps1
   ```

3. Cuando aparezca `Fatto: PokeCursor.exe` (hecho), abre `PokeCursor.exe`. El icono está junto al reloj: desde ahí eliges el personaje y el tamaño, o **Salir**.

Si la compilación no consigue escribir `PokeCursor.exe`, cierra antes el programa que ya está abierto.

### 3b. Mac

Necesitas el [SDK de .NET 10](https://dotnet.microsoft.com/download) y Python 3 con Pillow (`python3 -m pip install pillow`).

1. En Terminal, entra en la carpeta `mac` del proyecto y prepara el código:

   ```sh
   python3 mac.py
   ```

2. Compila las dos versiones, o solo la de tu Mac:

   ```sh
   dotnet publish app.csproj -c Release -r osx-arm64 -o pub/arm64
   dotnet publish app.csproj -c Release -r osx-x64 -o pub/x64
   ```

3. Crea las aplicaciones:

   ```sh
   python3 bundle.py
   ```

4. En `out` encontrarás `PokeCursor-Mac-Apple.zip` (chip de Apple) y `PokeCursor-Mac-Intel.zip` (Intel). Abre el que corresponda e inicia `PokeCursor`.

La aplicación no está firmada con una cuenta de Apple: si macOS la bloquea, ve a **Ajustes del Sistema → Privacidad y seguridad** y elige **Abrir igualmente**. Para que las patas se muevan cuando escribes también hace falta el permiso **Monitorización de entrada**.

La versión Intel se ha probado en un Mac real con macOS 13. La versión para chip de Apple todavía no se ha probado.

### 3c. Linux con KDE

Necesitas **KDE Plasma 6 en una sesión Wayland**. Está probado en CachyOS (Arch) con Plasma 6.8 y .NET 11; no se han probado otras distribuciones.

1. Instala lo necesario:

   ```sh
   sudo pacman -S --needed dotnet-sdk python-pyqt6 libpulse cairo libx11 libxfixes xorg-xwayland
   ```

2. Abre un terminal en la carpeta del proyecto, la que contiene `README.md`, y compila:

   ```sh
   sh kde/compila.sh
   ```

   Al final debe aparecer `0 Error(s)`, o lo mismo en tu idioma.

3. Opcional: permite que PokeCursor vea los clics, la rueda y las teclas. **Sin este permiso se inicia igualmente y sigue el puntero, pero no reacciona a los clics, la rueda ni las teclas.**

   > **Atención:** el permiso no vale solo para PokeCursor. Con el grupo `input`, **todos los programas iniciados por tu usuario pueden leer lo que escribes, contraseñas incluidas**. Concédelo solo si confías en los programas que usas.

   ```sh
   sudo usermod -aG input "$USER"
   ```

   Después **reinicia el ordenador** y comprueba que en la lista que muestra este comando aparece `input`.

   ```sh
   groups
   ```

4. Inicia el programa, siempre desde la carpeta del proyecto:

   ```sh
   ./kde/bin/PokeCursor
   ```

   El icono está junto al reloj: desde ahí eliges el personaje y el tamaño. El menú indica también si los clics y las teclas están conectados.

**Para cerrarlo**, elige **Salir** en el menú del icono, o pulsa Ctrl+C en el terminal desde el que lo iniciaste. Para que arranque solo está la opción **Iniciar con KDE**, desactivada al principio. No muevas la carpeta `kde/bin` después de activarla.

**Para quitar el permiso**, seguido de un reinicio:

```sh
sudo gpasswd -d "$USER" input
```

Los dispositivos se abren en modo de solo lectura y sin bloquearlos: los clics y las teclas llegan a los demás programas como siempre.

Diferencias respecto a Windows:

- no hay puntero láser, porque en Wayland un programa no puede cambiar el cursor del sistema;
- no reconoce el cursor de texto ni el de espera, así que no se aparta de lo que estás leyendo;
- al arrastrar con el botón izquierdo se engancha al puntero solo si mueves una ventana o empiezas desde el escritorio: en los demás casos podrías estar seleccionando texto, así que se aparta;
- con el panel táctil no ve el desplazamiento con dos dedos ni el toque usado como clic, solo los botones reales.

Los archivos `.bin` de la carpeta `modelli` del proyecto se copian en `kde/bin/modelli` al compilar.

---

## Derechos y marcas

PokeCursor es un proyecto aficionado, gratuito y no oficial: no está vinculado a otras empresas o marcas, ni aprobado o patrocinado por ellas. El repositorio contiene el código y el programa para Windows, sin modelos 3D ni sonidos de terceros. Las animaciones de esta página muestran también personajes añadidos aparte: sus derechos pertenecen a sus respectivos propietarios.
