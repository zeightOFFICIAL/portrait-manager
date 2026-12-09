/*
    Zeight Portrait Manager
    Desktop application for managing in-game portraits for games from Owlcat Games,
    Obsidian Entertainment and inXile Entertainment.
    Copyright (C) 2023-2026 Artemii "Zeight" Saganenko.

    GPL-2.0 license terms are listed in LICENSE.md file.
    License header for this project is listed in Program.cs.
*/
using PortraitManager.Properties;

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

// The data contract fields below are set by DataContractJsonSerializer, which the compiler cannot see.
#pragma warning disable CS0649

namespace PortraitManager.sources
{
    // The game profiles live in resources/games.json, embedded in the executable.
    // Members absent from these classes (such as each game's "reference" block) are ignored on load.
    internal static class GameProfiles
    {
        private const string ResourceName = "PortraitManager.games.json";

        public static Dictionary<char, GameType> LoadGameTypes()
        {
            ProfileFile file;
            using (Stream stream = typeof(GameProfiles).Assembly.GetManifestResourceStream(ResourceName))
            {
                if (stream == null) throw new InvalidOperationException(ResourceName + " is not embedded.");
                file = (ProfileFile)new DataContractJsonSerializer(typeof(ProfileFile)).ReadObject(stream);
            }

            var types = new Dictionary<char, GameType>();
            foreach (GameProfile p in file.Games)
            {
                if (string.IsNullOrEmpty(p.Id) || p.Id.Length != 1)
                    throw new InvalidDataException("Game id must be one character: '" + p.Id + "'.");
                types.Add(p.Id[0], new GameType(p.FullName, p.ShortName, p.WindowTitle,
                    (Image)Resources.ResourceManager.GetObject(p.Art.Title, Resources.Culture),
                    (Image)Resources.ResourceManager.GetObject(p.Art.MenuBackground, Resources.Culture),
                    (Image)Resources.ResourceManager.GetObject(p.Art.Placeholder, Resources.Culture),
                    (Icon)Resources.ResourceManager.GetObject(p.Art.Icon, Resources.Culture),
                    ParseColor(p.Colors.Fore), ParseColor(p.Colors.Back),
                    DetectDirectory(p.Install),
                    PortraitSpecifics(p.Slots),
                    p));
            }
            return types;
        }

        private static Dictionary<string, float> PortraitSpecifics(IEnumerable<SlotProfile> slots)
        {
            var specifics = new Dictionary<string, float>();
            foreach (SlotProfile slot in slots)
            {
                specifics.Add(slot.Key + "_WIDTH", slot.Width);
                specifics.Add(slot.Key + "_HEIGHT", slot.Height);
                specifics.Add(slot.Key + "_AR", slot.Aspect);
            }
            return specifics;
        }

        private static Color ParseColor(string hex)
        {
            int rgb = Convert.ToInt32(hex.TrimStart('#'), 16);
            return Color.FromArgb((rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
        }

        private static string DetectDirectory(InstallProfile install)
        {
            switch (install.Method)
            {
                case "owlcatLocalLow":
                    return SystemControl.FileControl.DetectOwlcatInstall(install.Folder).Replace("/", "\\");
                case "pillars":
                    return SystemControl.FileControl.DetectPillarsInstall().Replace("/", "\\");
                case "deadfire":
                    return SystemControl.FileControl.DetectDeadfireInstall().Replace("/", "\\");
                case "tyranny":
                    return SystemControl.FileControl.DetectTyrannyInstall().Replace("/", "\\");
                case "documents":
                    return Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) + "\\" + install.Folder;
                default:
                    throw new InvalidDataException("Unknown install method '" + install.Method + "'.");
            }
        }

        [DataContract]
        private sealed class ProfileFile
        {
            [DataMember(Name = "games", IsRequired = true)] public List<GameProfile> Games;
        }
    }

    [DataContract]
    public sealed class GameProfile
    {
        [DataMember(Name = "id", IsRequired = true)] public string Id;
        [DataMember(Name = "developer")] public string Developer;
        [DataMember(Name = "fullName", IsRequired = true)] public string FullName;
        [DataMember(Name = "shortName", IsRequired = true)] public string ShortName;
        [DataMember(Name = "windowTitle", IsRequired = true)] public string WindowTitle;
        // owlcat, obsidian or inxile.
        [DataMember(Name = "family", IsRequired = true)] public string Family;
        // folderPerSet (Fulllength.png, ... in one folder per set), suffixedFiles (<name>_lg.png, ...) or singleFile (<name>.png).
        [DataMember(Name = "layout", IsRequired = true)] public string Layout;
        // fill (PortraitCrop.SaveFillCrop) or uniform (PortraitCrop.SaveUniformCrop).
        [DataMember(Name = "cropMode", IsRequired = true)] public string CropMode;
        [DataMember(Name = "sideBySide", IsRequired = true)] public bool SideBySide;
        [DataMember(Name = "titleFontSize", IsRequired = true)] public float TitleFontSize;
        [DataMember(Name = "colors", IsRequired = true)] public ColorProfile Colors;
        [DataMember(Name = "art", IsRequired = true)] public ArtProfile Art;
        [DataMember(Name = "text", IsRequired = true)] public TextProfile Text;
        [DataMember(Name = "install", IsRequired = true)] public InstallProfile Install;
        // Relative to the game path; where new player portraits are written.
        [DataMember(Name = "playerPortraitsDir", IsRequired = true)] public string PlayerPortraitsDir;
        [DataMember(Name = "slots", IsRequired = true)] public List<SlotProfile> Slots;

        public bool FillCrop => CropMode == "fill";

        // LARGE, MEDIUM, SMALL or SML2; null when the game has no such portrait.
        public SlotProfile Slot(string key) => Slots.FirstOrDefault(s => s.Key == key);
    }

    [DataContract]
    public sealed class SlotProfile
    {
        [DataMember(Name = "key", IsRequired = true)] public string Key;
        // folderPerSet: the file name. suffixedFiles: the suffix after the set name. singleFile: empty.
        [DataMember(Name = "file", IsRequired = true)] public string File;
        [DataMember(Name = "width", IsRequired = true)] public int Width;
        [DataMember(Name = "height", IsRequired = true)] public int Height;
        // Height / width of the crop frame.
        [DataMember(Name = "aspect", IsRequired = true)] public float Aspect;
        // Design height of the single-view crop frame.
        [DataMember(Name = "frameHeight", IsRequired = true)] public float FrameHeight;
        // TextVariables keys for the hint under the frame and the slot tab.
        [DataMember(Name = "hint", IsRequired = true)] public string Hint;
        [DataMember(Name = "tab", IsRequired = true)] public string Tab;
    }

    [DataContract]
    public sealed class ColorProfile
    {
        [DataMember(Name = "fore", IsRequired = true)] public string Fore;
        [DataMember(Name = "back", IsRequired = true)] public string Back;
    }

    [DataContract]
    public sealed class ArtProfile
    {
        // Resources keys.
        [DataMember(Name = "title", IsRequired = true)] public string Title;
        [DataMember(Name = "menuBackground", IsRequired = true)] public string MenuBackground;
        [DataMember(Name = "placeholder", IsRequired = true)] public string Placeholder;
        [DataMember(Name = "icon", IsRequired = true)] public string Icon;
    }

    [DataContract]
    public sealed class TextProfile
    {
        // TextVariables keys.
        [DataMember(Name = "name", IsRequired = true)] public string Name;
        [DataMember(Name = "pathHelp", IsRequired = true)] public string PathHelp;
        [DataMember(Name = "galleryHelp", IsRequired = true)] public string GalleryHelp;
    }

    [DataContract]
    public sealed class InstallProfile
    {
        // owlcatLocalLow, pillars, deadfire, tyranny or documents.
        [DataMember(Name = "method", IsRequired = true)] public string Method;
        // owlcatLocalLow: the folder under LocalLow\Owlcat Games. documents: the path under Documents.
        [DataMember(Name = "folder")] public string Folder;
    }
}
