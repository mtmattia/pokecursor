# PokeCursor

[English](README.md) · [Italiano](README.it.md) · [Français](README.fr.md) · [Deutsch](README.de.md) · [Español](README.es.md) · **简体中文** · [日本語](README.ja.md)

> 本程序和所有翻译均完全由 AI 制作。

一个跟随鼠标指针在桌面上活动的小动画伙伴，支持 Windows、Mac 和使用 KDE Plasma 6 的 Linux。

如果你在找 **cat cursor** 或 **nyan cursor**，也就是一只追着鼠标跑的小猫，那就是它了。

| 小猫 |
|:---:|
| <img src="animazioni/gatto.gif" width="624" alt="小猫走路、奔跑、挥爪、打呼噜、缩成一团、睡觉和敲键盘"> |

| 你自己的角色 | |
|:---:|:---:|
| <img src="animazioni/personaggio-1.gif" width="400" alt="你自己的角色: 示例 1"> | <img src="animazioni/personaggio-2.gif" width="400" alt="你自己的角色: 示例 2"> |
| <img src="animazioni/personaggio-3.gif" width="400" alt="你自己的角色: 示例 3"> | <img src="animazioni/personaggio-4.gif" width="400" alt="你自己的角色: 示例 4"> |

程序只自带小猫：其他的是另外添加的角色示例，参见[模型指南](GUIDA-MODELLI.md)（意大利语）。

- 它会走、会跑；鼠标静止时，会坐下、洗脸和睡觉。
- 有一只猫，提供六种毛色，还有一种可以自己随意上色（**毛色** 菜单）。你点哪里，它就朝哪里挥爪；离得远时会跑过来。慢慢把指针靠近，它会稍微后退；之后如果鼠标保持不动，它会过来闻一闻、蹭一蹭并打呼噜。声音可以通过 **呼噜声** 关闭。
- 轻轻来回移动指针就是在抚摸它：小猫会打呼噜，其他角色会开心地冒出一颗小爱心。
- 左键、右键和中键：每个角色都有不同的效果。滚动滚轮它会缩成一团。
- 你打字时，它会走到角落里敲一个小键盘。
- 它会避开你正在阅读或选择的文字；如果你正在拖着它，一开始选择文字它就会松手（Windows 和 Mac）。
- 电脑忙碌时，它的眼睛会变成螺旋（仅 Windows）。
- 调节音量时会出现一个会变大变小的对话气泡。

- 你可以添加**自己的角色**，无需重新编译：参见[模型指南](GUIDA-MODELLI.md)（意大利语）。

角色、大小以及在哪些应用中隐藏它，都可以通过时钟旁边的图标选择。菜单有七种语言：默认跟随电脑的语言，也可以在 **语言** 中选择。现成的 Windows 程序在 1.1.2 及更早版本中只有意大利语菜单。

按键只用来让爪子动起来：它们只留在内存中，不会被保存或发送。

## Windows：现成的程序

从[最新版本](https://github.com/mtmattia/pokecursor/releases/latest)下载 Windows 的 zip（64 位 Windows），解压到你自己的文件夹，然后打开 `PokeCursor.exe`：无需安装。图标在时钟旁边。

一开始只有小猫，因为程序不包含模型。要添加其他角色，请把你的 `.bin` 文件放进旁边的 `modelli` 文件夹：参见[模型指南](GUIDA-MODELLI.md)（意大利语）。

程序没有数字签名，因此 Windows 可能会显示警告。如果你愿意，也可以按下面的说明自己编译。

## Intel 芯片的 Mac：现成的程序

从[最新版本](https://github.com/mtmattia/pokecursor/releases/latest)下载 Mac Intel 的 zip（macOS 12 或更高版本），解压后打开 `PokeCursor`：无需安装。图标在屏幕右上角的菜单栏中。

该应用没有使用 Apple 账户签名：如果 macOS 阻止它，请前往**系统设置 → 隐私与安全性**，选择**仍要打开**。

**权限。** 在 Mac 上，有些功能需要你在**系统设置 → 隐私与安全性**中允许后才能使用：

- **输入监控**：让爪子在你打字时动起来。开启后请退出 PokeCursor 再重新打开。更新版本后，可能需要把它从列表中移除并重新添加。
- **文件与文件夹**：如果 PokeCursor 放在“下载”、“桌面”或“文稿”中，macOS 可能会请求访问该文件夹。读取 `modelli` 中的角色需要此权限。

你的 `.bin` 文件放进旁边的 `modelli` 文件夹。也可以把它们放到 `~/Library/Application Support/PokeCursor/modelli`。

## 如何编译程序

Apple 芯片的 Mac 和 Linux 没有现成的程序：需要在自己的电脑上编译。

### 1. 下载代码

点击仓库页面顶部的 **Code → Download ZIP**，把 zip 解压到一个文件夹，例如 `C:\PokeCursor`。

### 2. 添加 3D 模型（可选）

小猫由代码绘制，始终存在。其他角色是 `.bin` 文件，程序启动时从 `modelli` 文件夹读取：添加和删除都无需重新编译。

**要制作自己的角色，请按照[模型指南](GUIDA-MODELLI.md)（意大利语）操作。**

`modelli` 文件夹可以放在程序旁边，也可以放在个人文件夹中：

| 系统 | 程序旁边 | 个人文件夹 |
|---|---|---|
| Windows | `PokeCursor.exe` 旁边 | `%LOCALAPPDATA%\PokeCursor\modelli` |
| Mac | `PokeCursor.app` 旁边 | `~/Library/Application Support/PokeCursor/modelli` |
| KDE | `kde/bin/modelli` | `~/.local/share/PokeCursor/modelli` |

### 3a. Windows

无需安装任何东西：使用 64 位 Windows 自带的 .NET Framework 4 编译器。

1. 打开项目文件夹，在空白处点击右键，选择**在终端中打开**。
2. 输入：

   ```powershell
   powershell -ExecutionPolicy Bypass -File compila.ps1
   ```

3. 出现 `Fatto: PokeCursor.exe`（完成）后，打开 `PokeCursor.exe`。图标在时钟旁边：可以在那里选择角色和大小，或选择 **退出**。

如果编译时无法写入 `PokeCursor.exe`，请先关闭已经打开的程序。

### 3b. Mac

需要 [.NET 10 SDK](https://dotnet.microsoft.com/download) 以及带有 Pillow 的 Python 3（`python3 -m pip install pillow`）。

1. 在“终端”中进入项目的 `mac` 文件夹并准备代码：

   ```sh
   python3 mac.py
   ```

2. 编译两个版本，或只编译适合你的 Mac 的版本：

   ```sh
   dotnet publish app.csproj -c Release -r osx-arm64 -o pub/arm64
   dotnet publish app.csproj -c Release -r osx-x64 -o pub/x64
   ```

3. 生成应用：

   ```sh
   python3 bundle.py
   ```

4. 在 `out` 中可以找到 `PokeCursor-Mac-Apple.zip`（Apple 芯片）和 `PokeCursor-Mac-Intel.zip`（Intel）。打开适合你的那个并启动 `PokeCursor`。

该应用没有使用 Apple 账户签名：如果 macOS 阻止它，请前往**系统设置 → 隐私与安全性**，选择**仍要打开**。要让爪子在你打字时动起来，还需要**输入监控**权限。

Intel 版本已在装有 macOS 13 的真正 Mac 上试过。Apple 芯片版本尚未试过。

### 3c. 使用 KDE 的 Linux

需要 **Wayland 会话中的 KDE Plasma 6**。已在 CachyOS（Arch）、Plasma 6.8 和 .NET 11 上测试；其他发行版未经测试。

1. 安装所需软件：

   ```sh
   sudo pacman -S --needed dotnet-sdk python-pyqt6 libpulse cairo libx11 libxfixes xorg-xwayland
   ```

2. 在项目文件夹（包含 `README.md` 的那个）中打开终端并编译：

   ```sh
   sh kde/compila.sh
   ```

   最后应显示 `0 Error(s)`，或你所用语言的相同内容。

3. 可选：允许 PokeCursor 看到点击、滚轮和按键。**没有这个权限它也能启动并跟随指针，但不会对点击、滚轮和按键作出反应。**

   > **注意：** 这个权限并不只对 PokeCursor 有效。加入 `input` 组后，**你的用户启动的所有程序都能读取你输入的内容，包括密码**。只有在信任你所用的程序时才授予它。

   ```sh
   sudo usermod -aG input "$USER"
   ```

   然后**重新启动电脑**并检查：这个命令输出的列表中必须有 `input`。

   ```sh
   groups
   ```

4. 启动程序，仍然在项目文件夹中：

   ```sh
   ./kde/bin/PokeCursor
   ```

   图标在时钟旁边：可以在那里选择角色和大小。菜单中还会显示点击和按键是否已连接。

**要关闭它**，请在图标菜单中选择 **退出**，或在启动它的终端中按 Ctrl+C。要让它自动启动，可以使用 **随 KDE 启动** 选项，默认关闭。开启后请不要移动 `kde/bin` 文件夹。

**要取消权限**，请运行以下命令，然后重新启动：

```sh
sudo gpasswd -d "$USER" input
```

设备以只读方式打开，不会被独占：点击和按键照常传给其他程序。

与 Windows 的区别：

- 没有激光指针，因为在 Wayland 上程序无法更改系统光标；
- 它无法识别文本光标和等待光标，因此不会避开你正在阅读的内容；
- 用左键拖动时，只有在移动窗口或从桌面开始拖动时它才会抓住指针：其他情况下你可能是在选择文字，所以它会让开；
- 使用触摸板时，它看不到双指滚动和轻点点击，只能看到真正的按键。

编译时，项目 `modelli` 文件夹中的 `.bin` 文件会被复制到 `kde/bin/modelli`。

---

## 权利与商标

PokeCursor 是一个业余、免费的非官方项目：与其他公司或品牌没有关联，也未获得它们的认可或赞助。仓库包含代码和 Windows 程序，不含第三方的 3D 模型或声音。本页的动画中也展示了另外添加的角色：其权利归各自的所有者所有。
