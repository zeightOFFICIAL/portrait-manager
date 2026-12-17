# Zeight Portrait Manager for Linux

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

Extract the entire ZIP. Keep `Portrait Manager.exe.config` and the `de` and `ru` folders beside `Portrait Manager.exe`. Open a terminal in that folder and run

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

## 5. Create, import and manage portraits

Use the flags to switch between English, German and Russian. Select **?** on an editing page for help.

* **Create portrait** lets you open a local image or web link. You can also drop an image onto the frame or paste with **Ctrl+V**. Drag to reposition it and use the mouse wheel to zoom. Check each crop in **Side by side** or use the individual tabs. Wasteland 3 uses one square portrait. Choose **Create** for an automatic name or **Create with name** to enter your own.
* **Extract folder** imports portrait packs. Drop a ZIP, 7z or RAR archive onto the page, or right-click the drop area to choose an unpacked folder. Select individual portraits or extract them all. If a set is skipped, check each image against the dimensions for its slot.
* **Browse Gallery** shows your saved portraits. Choose **Clone** to make a copy or **Change** to edit the selection. For companions and NPCs, the first edit saves a backup. Choose **Change** again, accept the backup when prompted, then save to restore it.

Kingmaker and Wrath of the Righteous require the CustomNpcPortraits mod for companion and NPC edits. Meet the character in-game first so the mod creates the portrait folder. Rogue Trader and Wasteland 3 support player portraits only.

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
