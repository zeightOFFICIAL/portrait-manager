/*
    Zeight Portrait Manager
    Copyright (C) 2023-2026 Artemii "Zeight" Saganenko.
    GPL-2.0 license terms are listed in LICENSE file.
*/

using PortraitManager.Properties;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Xml;

namespace PortraitManager.sources
{
    // .NET keeps user settings per exe location and per version:
    //   %LOCALAPPDATA%\<company>\<exe name>_Url_<hash of the exe path>\<version>\user.config
    // so a new version, or the same one unzipped somewhere else, starts with empty settings.
    // On the first run of a settings folder this copies the newest earlier config, from any
    // location and from every release that stored settings:
    //   1.5 and later: GameType, GamePath, Language, WindowWidth, LargeInterface;
    //                  LastImageFolder and LastPackFolder since 1.5.1
    //   1.1 to 1.3.5:  GameType, KINGPath / WOTRPath / ROGUEPath (ending in \Portraits), SelectedLang
    internal static class SettingsMigration
    {
        // AssemblyCompany was "Artemii Saganenko" (folder Artemii_Saganenko), then "ZEIGHT", now "zeight".
        private static readonly string[] CompanyFolders = { "zeight", "Artemii_Saganenko" };

        public static void Run()
        {
            var settings = CoreSettings.Default;
            if (settings.SettingsMigrated) return;
            try
            {
                string current = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.PerUserRoamingAndLocal).FilePath;
                // Settings already saved here belong to this folder; nothing to bring over.
                if (!File.Exists(current))
                {
                    FileInfo source = FindNewestEarlierConfig(current);
                    if (source != null)
                    {
                        Apply(settings, ReadCoreSettings(source.FullName));
                        AppLog.Info($"Settings migrated from {source.FullName}");
                    }
                }
            }
            catch (Exception ex)
            {
                AppLog.Warn("Settings migration failed; starting with defaults", ex);
            }
            settings.SettingsMigrated = true;
            try { settings.Save(); } catch (Exception ex) { AppLog.Warn("Could not save settings after migration", ex); }
        }

        private static FileInfo FindNewestEarlierConfig(string current)
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var found = new List<FileInfo>();
            foreach (string company in CompanyFolders)
            {
                string root = Path.Combine(local, company);
                if (!Directory.Exists(root)) continue;
                // <company>\<exe>_Url_<hash>\<version>\user.config
                foreach (string exeFolder in Directory.GetDirectories(root))
                    foreach (string versionFolder in Directory.GetDirectories(exeFolder))
                    {
                        var file = new FileInfo(Path.Combine(versionFolder, "user.config"));
                        if (file.Exists && !string.Equals(file.FullName, Path.GetFullPath(current), StringComparison.OrdinalIgnoreCase))
                            found.Add(file);
                    }
            }
            return found.OrderByDescending(f => f.LastWriteTimeUtc).FirstOrDefault();
        }

        // Every <setting> of a section named ...CoreSettings, whatever its namespace was.
        private static Dictionary<string, string> ReadCoreSettings(string path)
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var doc = new XmlDocument { XmlResolver = null };
            doc.Load(path);
            XmlNodeList sections = doc.SelectNodes("/configuration/userSettings/*");
            if (sections == null) return values;
            foreach (XmlNode section in sections)
            {
                if (!section.Name.EndsWith(".CoreSettings", StringComparison.Ordinal)) continue;
                foreach (XmlNode setting in section.SelectNodes("setting"))
                {
                    string name = setting.Attributes?["name"]?.Value;
                    if (!string.IsNullOrEmpty(name)) values[name] = setting.SelectSingleNode("value")?.InnerText ?? "";
                }
            }
            return values;
        }

        private static void Apply(CoreSettings target, Dictionary<string, string> old)
        {
            string value;
            if (old.TryGetValue("Language", out value) && value.Length == 1 && "edr".IndexOf(value[0]) >= 0)
                target.Language = value[0];
            else if (old.TryGetValue("SelectedLang", out value))
                target.Language = value.StartsWith("de", StringComparison.OrdinalIgnoreCase) ? 'd'
                                : value.StartsWith("ru", StringComparison.OrdinalIgnoreCase) ? 'r' : 'e';

            if (old.TryGetValue("WindowWidth", out value) && int.TryParse(value, out int width) && width >= 0)
                target.WindowWidth = width;
            if (old.TryGetValue("LargeInterface", out value) && bool.TryParse(value, out bool large))
                target.LargeInterface = large;
            if (old.TryGetValue("LastImageFolder", out value)) target.LastImageFolder = value;
            if (old.TryGetValue("LastPackFolder", out value)) target.LastPackFolder = value;

            // Up to 1.3.5 only non-default values were saved, and the default game was Wrath.
            bool modern = old.ContainsKey("GamePath");
            char game = old.TryGetValue("GameType", out value) && value.Length == 1 ? value[0] : (modern ? '-' : 'w');
            if ("kwrptdl-".IndexOf(game) < 0) return;

            if (modern)
            {
                target.GameType = game;
                target.GamePath = old["GamePath"];
                return;
            }

            // 1.3.5 kept one path per Owlcat game, pointing at its Portraits folder; 1.5 keeps the
            // game's folder, so drop the last part.
            string key = game == 'k' ? "KINGPath" : game == 'w' ? "WOTRPath" : game == 'r' ? "ROGUEPath" : null;
            if (key == null || !old.TryGetValue(key, out value) || string.IsNullOrWhiteSpace(value)) return;
            string folder = value.TrimEnd('\\', '/');
            if (Path.GetFileName(folder).Equals("Portraits", StringComparison.OrdinalIgnoreCase))
                folder = Path.GetDirectoryName(folder);
            target.GameType = game;
            target.GamePath = folder + Path.DirectorySeparatorChar;
        }
    }
}
