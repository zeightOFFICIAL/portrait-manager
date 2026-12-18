# Zeight Portrait Manager for Windows: quick-start guide

This download is for Windows 10 and 11. On Linux, use the ZIP with `_linux` in its name instead. The two are not interchangeable: each one's `Portrait Manager.exe.config` only works on its own system.

**In this quick-start guide:**

* [Get started](#get-started)
* [Create a portrait](#create-a-portrait)
* [Import a portrait pack](#import-a-portrait-pack)
* [Manage existing portraits](#manage-existing-portraits)
* [If something goes wrong](#if-something-goes-wrong)

## Get started

1. **Extract the ZIP.** Extract the entire ZIP to a folder you can write to. Keep `Portrait Manager.exe.config` and the `de` and `ru` folders beside `Portrait Manager.exe`.
2. **Start the app.** Run `Portrait Manager.exe`. The app requires .NET Framework 4.8, which Windows 11 and up-to-date Windows 10 already include.
3. **Pick your game.** Select it and check the folder shown. If the app can't find it, use the instructions on the folder selection screen.

Use the flags to switch between English, German and Russian. The **?** button on each editing page opens help for that task.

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
* **Delete** moves the selected set to the Windows Recycle Bin.

For companion and NPC portraits, the app saves the original on the first edit. To bring it back, choose **Change** again, accept the backup when prompted, then save.

Kingmaker and Wrath of the Righteous require the CustomNpcPortraits mod for companion and NPC edits. Meet the character in-game first so the mod creates the portrait folder. Rogue Trader and Wasteland 3 support player portraits only.

## If something goes wrong

* **Windows protected your PC.** The app is not signed, so SmartScreen warns about it on the first start. Choose **More info**, then **Run anyway**.
* **Nothing opens, or it asks for .NET.** Install .NET Framework 4.8 from Microsoft, then start the app again.
* **The app does not find the game.** Choose the game's folder by hand, as the folder selection screen describes.
* **HEIC or AVIF images do not open.** Install Microsoft's free HEIF Image Extensions or AV1 Video Extension from the Microsoft Store, or convert the image to PNG or JPEG.
* **Anything else.** Open an issue at https://github.com/zeightOFFICIAL/portrait-manager/issues with your Windows version and what you did.
