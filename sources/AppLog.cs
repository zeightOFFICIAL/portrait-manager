/*
    Zeight Portrait Manager
    Copyright (C) 2023-2026 Artemii "Zeight" Saganenko.
    GPL-2.0 license terms are listed in LICENSE file.
*/

using System;
using System.Configuration;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;

namespace PortraitManager.sources
{
    // A plain-text log next to the user settings: <folder of user.config>\log\yyyy-MM-dd.log.
    // One file per day, the last 14 kept. Debug builds only: a Release build drops every call to it. Logging never throws: a log that cannot be written
    // must not take the app down with it.
    internal static class AppLog
    {
        private const int KeepFiles = 14;
        private static readonly object Gate = new object();
        private static string _folder;
        private static bool _pruned;

        public static string Folder
        {
            get
            {
                if (_folder != null) return _folder;
                try
                {
                    string config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.PerUserRoamingAndLocal).FilePath;
                    _folder = Path.Combine(Path.GetDirectoryName(config), "log");
                }
                catch
                {
                    _folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "zeight", "log");
                }
                return _folder;
            }
        }

        [Conditional("DEBUG")]
        public static void Info(string message) => Write("INFO", message, null);

        [Conditional("DEBUG")]
        public static void Warn(string message, Exception ex = null) => Write("WARN", message, ex);

        [Conditional("DEBUG")]
        public static void Error(string message, Exception ex = null) => Write("ERROR", message, ex);

        // For a failure the code deliberately carries on after (a thumbnail that will not load,
        // a temporary file that cannot be removed): recorded with where it happened, nothing shown.
        [Conditional("DEBUG")]
        public static void Swallowed(Exception ex, [CallerMemberName] string member = "",
            [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        {
            Write("WARN", $"ignored in {member} ({Path.GetFileName(file)}:{line})", ex);
        }

        private static void Write(string level, string message, Exception ex)
        {
            try
            {
                var text = new StringBuilder();
                text.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff")).Append(' ').Append(level).Append(' ').Append(message);
                if (ex != null) text.AppendLine().Append("    ").Append(ex.ToString().Replace(Environment.NewLine, Environment.NewLine + "    "));
                text.AppendLine();

                lock (Gate)
                {
                    Directory.CreateDirectory(Folder);
                    File.AppendAllText(Path.Combine(Folder, DateTime.Now.ToString("yyyy-MM-dd") + ".log"), text.ToString(), Encoding.UTF8);
                    if (!_pruned) Prune();
                }
            }
            catch { }   // never let logging fail the caller
        }

        private static void Prune()
        {
            _pruned = true;
            foreach (var old in new DirectoryInfo(Folder).GetFiles("*.log").OrderByDescending(f => f.Name).Skip(KeepFiles))
                old.Delete();
        }
    }
}
