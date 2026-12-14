# Portrait Manager on Linux

Portrait Manager is a Windows program that runs on Linux through [Wine](https://www.winehq.org/). Use the `_linux.zip` from the release page: the Windows zip does not start under Wine.

## 1. Install Wine

Install Wine from your distribution. It was tested with Wine 10 on Ubuntu 26.04.

```sh
sudo apt install wine          # Ubuntu, Debian
sudo dnf install wine          # Fedora
sudo pacman -S wine wine-mono  # Arch
```

## 2. Install Wine Mono

Wine Mono is Wine's own .NET, and the program needs it. Some distributions install it along with Wine or offer it on the first start; accept that. **Ubuntu does neither**, and without it the program closes without any message. Install it once by hand:

```sh
wget https://dl.winehq.org/wine/wine-mono/9.4.0/wine-mono-9.4.0-x86.msi
wine msiexec /i wine-mono-9.4.0-x86.msi
```

9.4.0 is the version for Wine 10. If you have another Wine version, take the Wine Mono that belongs to it.

## 3. Start the program

Unpack the zip, open a terminal in its folder and run:

```sh
wine "Portrait Manager.exe"
```

The very first start takes longer, because Wine sets itself up.

## 4. Choose the game folder

The program does not find games by itself on Linux. Pick your game, press **Choose** and enter the folder. You can paste the whole path into the box at the bottom of that window.

Write paths the Windows way: your Linux folders are on drive `Z:`, with `\` instead of `/`. For example `/home/anna/Games` becomes `Z:\home\anna\Games`. This command translates any path for you:

```sh
winepath -w "$HOME/.local/share/Steam/steamapps/common/Pillars of Eternity"
```

### Windows version of a game, run by Steam (Proton)

Steam keeps a separate Windows drive for each game in `~/.local/share/Steam/steamapps/compatdata/<number>/pfx/drive_c`. Start the game once so that it exists. If the game is in another Steam library, look in the `steamapps` folder of that library.

| Game | Number | Folder to choose, inside `drive_c/users/steamuser` |
| --- | --- | --- |
| Pathfinder: Kingmaker | 640820 | `AppData/LocalLow/Owlcat Games/Pathfinder Kingmaker` |
| Pathfinder: Wrath of the Righteous | 1184370 | `AppData/LocalLow/Owlcat Games/Pathfinder Wrath Of The Righteous` |
| Warhammer 40,000: Rogue Trader | 2186680 | `AppData/LocalLow/Owlcat Games/Warhammer 40000 Rogue Trader` |
| Wasteland 3 | 719040 | `Documents/My Games/Wasteland3` |

For Pillars of Eternity, Deadfire and Tyranny, choose the folder the game is installed in: `~/.local/share/Steam/steamapps/common/<game>`.

With Heroic, Lutris or Bottles, the same folders are inside the Wine prefix of the game, under `drive_c/users/<your name>`.

### Linux version of a game

| Game | Folder to choose |
| --- | --- |
| Pathfinder: Kingmaker | `~/.config/unity3d/Owlcat Games/Pathfinder Kingmaker` |
| Wasteland 3 | `~/.config/Wasteland3` |
| Pillars of Eternity, Deadfire, Tyranny | the folder the game is installed in |

These folders come from published information and were not checked with the games installed. Create one portrait and look for it in the game before you make more.

## What is different on Linux

* AVIF and HEIC images cannot be opened. Convert them to PNG or JPEG first. WebP works.
* Deleted portraits go to the Linux trash. On some drives there is no trash, and Wine asks whether to delete them for good.
* **Open folder** opens Wine's own file window, not your file manager.
* Settings are kept inside the Wine prefix, by default `~/.wine`. Removing it removes them.

Dragging files, images and links from a browser, Ctrl+V, web links and packs (folder, ZIP, RAR, 7z) work as on Windows.

## If something goes wrong

* **Nothing opens.** Run the program from a terminal. `Wine Mono is not installed` means that step 2 is missing. If it stops with an error about the configuration, you have the Windows zip.
* **Text and buttons are too small.** Run `winecfg` and raise the DPI on the Graphics tab, for example to 144 for 150%.
* **The program does not accept the folder.** Choose the game's own folder exactly as listed above, not the one above it. Check that the path starts with `Z:\`.
* **Anything else.** Open an issue and include your distribution, the output of `wine --version` and the text from the terminal.
