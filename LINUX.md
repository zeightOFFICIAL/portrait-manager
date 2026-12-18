# Zeight Portrait Manager for Linux: quick-start guide

Portrait Manager is a Windows program that runs on Linux through [Wine](https://www.winehq.org/). Download the ZIP with `_linux` in its name from the release page. The Windows ZIP does not start under Wine: each one's `Portrait Manager.exe.config` only works on its own system. This guide also ships inside the Linux ZIP as `README.md`.

**Experimental.** The Linux version was tested only with Wine 10 on Ubuntu 26.04, and the game folders below were not checked with the games installed. Expect rough edges, and create one portrait and look for it in the game before you make more.

**In this quick-start guide:**

* [Get started](#get-started)
* [Game folders](#game-folders)
* [Create a portrait](#create-a-portrait)
* [Import a portrait pack](#import-a-portrait-pack)
* [Manage existing portraits](#manage-existing-portraits)
* [What is different on Linux](#what-is-different-on-linux)
* [If something goes wrong](#if-something-goes-wrong)

## Get started

1. **Install Wine** from your distribution. The app was tested with Wine 10 on Ubuntu 26.04.

   ```sh
   sudo apt install wine          # Ubuntu, Debian
   sudo dnf install wine          # Fedora
   sudo pacman -S wine wine-mono  # Arch
   ```

2. **Install Wine Mono**, Wine's own .NET, which the app needs. Some distributions install it with Wine or offer it on the first start; accept that. Ubuntu does neither, and without it the app closes without a message. Install it once by hand:

   ```sh
   wget https://dl.winehq.org/wine/wine-mono/9.4.0/wine-mono-9.4.0-x86.msi
   wine msiexec /i wine-mono-9.4.0-x86.msi
   ```

   9.4.0 belongs to Wine 10. For another Wine version, take the Wine Mono made for it.

3. **Extract and start.** Extract the entire ZIP to a folder you can write to. Keep `Portrait Manager.exe.config` and the `de` and `ru` folders beside `Portrait Manager.exe`. Open a terminal in that folder and run `wine "Portrait Manager.exe"`. The first start takes longer while Wine sets itself up.
4. **Pick your game.** Select it, press **Choose** and enter the game folder. The app cannot find games by itself on Linux. See [Game folders](#game-folders) below.

Use the flags to switch between English, German and Russian. The **?** button on each editing page opens help for that task.

## Game folders

Enter paths the Windows way: your Linux folders are on drive `Z:`, with `\` instead of `/`. For example, `/home/anna/Games` becomes `Z:\home\anna\Games`. You can paste the whole path into the box at the bottom of the folder window, and `winepath -w "<linux path>"` translates any path for you.

**Windows version of a game, run by Steam (Proton).** Steam keeps a separate Windows drive for each game in `~/.local/share/Steam/steamapps/compatdata/<number>/pfx/drive_c`. Start the game once so that it exists. A game in another Steam library has it in that library's `steamapps` folder.

| Game | Number | Folder inside `drive_c/users/steamuser` |
| --- | --- | --- |
| Pathfinder: Kingmaker | 640820 | `AppData/LocalLow/Owlcat Games/Pathfinder Kingmaker` |
| Pathfinder: Wrath of the Righteous | 1184370 | `AppData/LocalLow/Owlcat Games/Pathfinder Wrath Of The Righteous` |
| Warhammer 40,000: Rogue Trader | 2186680 | `AppData/LocalLow/Owlcat Games/Warhammer 40000 Rogue Trader` |
| Wasteland 3 | 719040 | `Documents/My Games/Wasteland3` |

For Pillars of Eternity, Deadfire and Tyranny, choose the folder the game is installed in: `~/.local/share/Steam/steamapps/common/<game>`. With Heroic, Lutris or Bottles, the same folders are inside the game's Wine prefix, under `drive_c/users/<your name>`.

**Linux version of a game.**

| Game | Folder |
| --- | --- |
| Pathfinder: Kingmaker | `~/.config/unity3d/Owlcat Games/Pathfinder Kingmaker` |
| Wasteland 3 | `~/.config/Wasteland3` |
| Pillars of Eternity, Deadfire, Tyranny | the folder the game is installed in |

These folders come from published information and were not checked with the games installed. Create one portrait and look for it in the game before you make more.

## Create a portrait

1. **Load an image.** Open **Create portrait** and choose a local image or web link. You can also drag an image onto the frame, or press **Ctrl+V** to paste an image, file or link.
2. **Frame it.** Drag to reposition the image and use the mouse wheel to zoom. Check each size before saving. **Side by side** shows every size at once and lets you adjust each crop on its own. Wasteland 3 uses a single square portrait.
3. **Save it.** Choose **Create** for an automatic name or **Create with name** to pick your own. Open **Browse gallery** to see the result.

## Import a portrait pack

1. **Open the pack.** Open **Extract folder** and drop a ZIP, 7z or RAR archive onto the page. To choose an unpacked folder, right-click the drop area.
2. **Pick the portraits.** Select individual portraits, or extract them all.

If a set is skipped, check that each file has the right dimensions for its slot. If a name is already taken, the app adds a suffix to the imported name.

## Manage existing portraits

In **Browse gallery**, select a portrait, then:

* **Clone** makes a separate copy.
* **Change** edits the selected portrait.
* **Delete** moves the selected set to the Linux trash.

For companion and NPC portraits, the app saves the original on the first edit. To bring it back, choose **Change** again, accept the backup when prompted, then save.

Kingmaker and Wrath of the Righteous require the CustomNpcPortraits mod for companion and NPC edits. Meet the character in-game first so the mod creates the portrait folder. Rogue Trader and Wasteland 3 support player portraits only.

## What is different on Linux

* AVIF and HEIC images cannot be opened. Convert them to PNG or JPEG first. WebP works.
* On a drive without a trash, Wine asks whether to delete portraits for good.
* **Open folder** opens Wine's own file window, not your file manager.
* Settings are kept inside the Wine prefix, by default `~/.wine`. Removing the prefix removes them.

Dragging files, images and links from a browser, Ctrl+V, web links and packs work as on Windows.

## If something goes wrong

* **Nothing opens.** Run the app from a terminal. `Wine Mono is not installed` means step 2 is missing. An error about the configuration means you have the Windows ZIP.
* **Text and buttons are too small.** Run `winecfg` and raise the DPI on the Graphics tab, for example to 144 for 150%.
* **The app does not accept the folder.** Choose the game's own folder exactly as listed above, not the one above it, and check that the path starts with `Z:\`.
* **Anything else.** Open an issue at https://github.com/zeightOFFICIAL/portrait-manager/issues with your distribution, the output of `wine --version` and the text from the terminal.
