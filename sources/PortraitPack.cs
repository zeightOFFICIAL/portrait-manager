/*
    Zeight Portrait Manager
    Copyright (C) 2023-2026 Artemii "Zeight" Saganenko.
    GPL-2.0 license terms are listed in LICENSE file.
*/

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;

using SharpCompress.Archives;
using SharpCompress.Common;

namespace PortraitManager.sources
{
    // One image of a pack. Path is relative to the pack, with / between folders. It is only ever
    // split as a string: a name inside an archive may hold characters Windows paths refuse.
    internal sealed class PackFile
    {
        public string Path { get; }
        public Func<byte[]> Read { get; }
        // "" at the top of the pack.
        public string Folder { get; }
        // The name without folder and extension.
        public string Stem { get; }

        public PackFile(string path, Func<byte[]> read)
        {
            Path = path;
            Read = read;
            int slash = path.LastIndexOf('/'), dot = path.LastIndexOf('.');
            Folder = slash < 0 ? "" : path.Substring(0, slash);
            Stem = path.Substring(slash + 1, (dot > slash ? dot : path.Length) - slash - 1);
        }
    }

    // A portrait set found in a pack, with one file per slot of the game (null when missing).
    internal sealed class PackSet
    {
        // Unique within the pack. The name is not: two folders may each hold a "Hero".
        public string Key;
        public string Name;
        public PackFile[] Files;
        public bool Complete => Files.All(f => f != null);
    }

    // A folder, .zip, .7z or .rar of portraits. All games and all sources go through here, so a
    // pack gives the same sets whichever way it was packed.
    // - A folder and a .zip are read in place. A .7z or .rar is unpacked to a temporary folder
    //   that Dispose removes.
    // - Open may run on any thread; afterwards use the pack from one thread at a time.
    internal sealed class PortraitPack : IDisposable
    {
        private const string TempPrefix = "PortraitManager_Extract_";
        private const int MaxDepth = 50;

        private readonly string _path;
        private readonly List<PackFile> _files = new List<PackFile>();
        private string _tempDir;
        private System.IO.Compression.ZipArchive _zip;

        public List<PackSet> Sets { get; private set; } = new List<PackSet>();
        // Owlcat folders that hold some of the three sizes, but not all.
        public int IncompleteFolders { get; private set; }

        private PortraitPack(string path) { _path = path; }

        // Throws what the archive reader throws for a damaged archive, and CryptographicException
        // for a password-protected one.
        public static PortraitPack Open(string path, GameProfile game, CancellationToken cancel)
        {
            var pack = new PortraitPack(path);
            try
            {
                if (Directory.Exists(path)) pack.AddFolder(path, cancel);
                else if (!path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) || !pack.TryAddZip()) pack.Unpack(cancel);
                pack.FindSets(game);
                return pack;
            }
            catch
            {
                pack.Dispose();
                throw;
            }
        }

        // Whether the files can still be read: the pack may be moved while its previews are shown.
        public bool IsAvailable => _tempDir != null ? Directory.Exists(_tempDir) : File.Exists(_path) || Directory.Exists(_path);

        // Lets go of the .zip, which is opened again by the next read.
        public void Release()
        {
            _zip?.Dispose();
            _zip = null;
        }

        public void Dispose()
        {
            Release();
            if (_tempDir == null) return;
            try { Directory.Delete(_tempDir, true); } catch (Exception ex) { AppLog.Swallowed(ex); }
            _tempDir = null;
        }

        // Temporary folders that a crash, or a version before 1.5.1, left behind. Younger ones may
        // belong to another running copy.
        public static void DeleteAbandoned()
        {
            try
            {
                foreach (string dir in Directory.GetDirectories(Path.GetTempPath(), TempPrefix + "*"))
                    if (Directory.GetLastWriteTimeUtc(dir) < DateTime.UtcNow.AddDays(-1))
                        try { Directory.Delete(dir, true); } catch (Exception ex) { AppLog.Swallowed(ex); }
            }
            catch (Exception ex) { AppLog.Swallowed(ex); }
        }

        // A pack name as a file or folder name Windows and the games accept.
        public static string SafeName(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            name = name.Trim();
            if (name.Length > 100) name = name.Substring(0, 100);
            name = name.TrimEnd('.', ' ');
            if (name.Length == 0) return "Portrait";
            return forms.MyNameDialog.IsAllowedWindowsName(name) ? name : "_" + name;
        }

        private void Add(string path, Func<byte[]> read)
        {
            path = path.Replace('\\', '/').TrimStart('/');
            if (!ImageLoading.IsImageFile(path)) return;
            // Archives made on a Mac carry a "._name" companion of every file, not a picture.
            if (path.StartsWith("__MACOSX/", StringComparison.OrdinalIgnoreCase) || path.Contains("/__MACOSX/")) return;
            if (path.Substring(path.LastIndexOf('/') + 1).StartsWith("._")) return;
            _files.Add(new PackFile(path, read));
        }

        private void AddFolder(string root, CancellationToken cancel)
        {
            void Walk(string dir, string relative, int depth)
            {
                cancel.ThrowIfCancellationRequested();
                foreach (string file in Directory.GetFiles(dir))
                    Add(relative + Path.GetFileName(file), () => File.ReadAllBytes(file));
                if (depth >= MaxDepth) return;
                foreach (string sub in Directory.GetDirectories(dir))
                {
                    try { Walk(sub, relative + Path.GetFileName(sub) + "/", depth + 1); }
                    catch (Exception ex) when (ex is UnauthorizedAccessException || ex is IOException) { AppLog.Swallowed(ex); }
                }
            }
            Walk(root, "", 0);
        }

        // False for a .zip that .NET cannot list: one with a name Windows paths refuse ("Who?.png"), or
        // another kind of archive called .zip. It is then unpacked like a .7z.
        private bool TryAddZip()
        {
            try
            {
                OpenZip();
                _ = _zip.Entries.Count;
            }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is InvalidDataException)
            {
                AppLog.Swallowed(ex);
                Release();
                return false;
            }
            for (int i = 0; i < _zip.Entries.Count; i++)
            {
                int index = i;
                Add(_zip.Entries[i].FullName, () =>
                {
                    if (_zip == null) OpenZip();
                    using (Stream stream = _zip.Entries[index].Open())
                    using (var data = new MemoryStream())
                    {
                        stream.CopyTo(data);
                        return data.ToArray();
                    }
                });
            }
            if (_files.Count == 0) return true;
            using (var zip = SharpCompress.Archives.Zip.ZipArchive.Open(_path))
                if (zip.Entries.Any(e => e.IsEncrypted)) throw new CryptographicException("Encrypted zip");
            return true;
        }

        // Names not marked as UTF-8 are in the DOS code page of whoever packed them; the user's own
        // is the best guess.
        private void OpenZip()
        {
            Encoding names;
            try { names = Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage); }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException) { names = Encoding.GetEncoding(437); }
            _zip = ZipFile.Open(_path, ZipArchiveMode.Read, names);
        }

        private void Unpack(CancellationToken cancel)
        {
            _tempDir = Path.Combine(Path.GetTempPath(), TempPrefix + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);

            if (_path.EndsWith(".7z", StringComparison.OrdinalIgnoreCase) && UnpackWithNative7Zip(cancel))
            {
                AddFolder(_tempDir, cancel);
                return;
            }
            cancel.ThrowIfCancellationRequested();

            // Only the images are unpacked, under numbered names, so no name in the archive can be
            // refused by Windows or point outside the folder.
            int number = 0;
            void Save(IEntry entry, Action<Stream> write)
            {
                cancel.ThrowIfCancellationRequested();
                if (entry.IsDirectory || !ImageLoading.IsImageFile(entry.Key)) return;
                if (entry.IsEncrypted) throw new CryptographicException("Encrypted archive");
                string file = Path.Combine(_tempDir, number++ + ".img");
                using (var stream = File.Create(file)) write(stream);
                Add(entry.Key, () => File.ReadAllBytes(file));
            }

            using (IArchive archive = ArchiveFactory.Open(_path))
            {
                // In a solid archive each file needs all the ones before it, so it is read in one
                // pass; opening the entries one by one would start over for each.
                if (archive.IsSolid || archive.Type == ArchiveType.SevenZip)
                {
                    using (var reader = archive.ExtractAllEntries())
                        while (reader.MoveToNextEntry())
                            Save(reader.Entry, reader.WriteEntryTo);
                }
                else
                {
                    foreach (IArchiveEntry entry in archive.Entries)
                        Save(entry, entry.WriteTo);
                }
            }
        }

        private bool UnpackWithNative7Zip(CancellationToken cancel)
        {
            string exe = SystemControl.FileControl.FindNative7ZipExecutable();
            if (exe == null) return false;

            try
            {
                using (var process = Process.Start(new ProcessStartInfo
                {
                    FileName = exe,
                    // An empty password (-p) fails on a protected archive instead of asking for one.
                    Arguments = "x \"" + _path + "\" -o\"" + _tempDir + "\" -y -p -bd -bso0 -bse0",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                }))
                {
                    while (!process.WaitForExit(100))
                    {
                        if (!cancel.IsCancellationRequested) continue;
                        process.Kill();
                        process.WaitForExit();
                    }
                    if (process.ExitCode == 0) return true;
                }
            }
            catch (Exception ex) { AppLog.Swallowed(ex); }

            // SharpCompress starts over in an empty folder.
            foreach (string dir in Directory.GetDirectories(_tempDir)) Directory.Delete(dir, true);
            foreach (string file in Directory.GetFiles(_tempDir)) File.Delete(file);
            return false;
        }

        // Files are matched by name without the extension, because a pack may hold WebP, JPEG and so
        // on; a PNG wins when a picture is there in several formats.
        private void FindSets(GameProfile game)
        {
            var byStem = new Dictionary<string, PackFile>(StringComparer.OrdinalIgnoreCase);
            var order = new List<string>();
            foreach (PackFile file in _files)
            {
                string key = file.Folder + "/" + file.Stem;
                if (!byStem.TryGetValue(key, out PackFile known)) { byStem[key] = file; order.Add(key); }
                else if (IsPngName(file) && !IsPngName(known)) byStem[key] = file;
            }
            PackFile Find(string folder, string stem) =>
                byStem.TryGetValue(folder + "/" + stem, out PackFile file) ? file : null;

            string packName = Directory.Exists(_path)
                ? new DirectoryInfo(_path).Name : Path.GetFileNameWithoutExtension(_path);

            switch (game.Layout)
            {
                case "folderPerSet":
                    foreach (string folder in _files.Select(f => f.Folder).Distinct(StringComparer.OrdinalIgnoreCase))
                    {
                        PackFile[] files = game.Slots.Select(s => Find(folder, Path.GetFileNameWithoutExtension(s.File))).ToArray();
                        if (files.All(f => f == null)) continue;
                        if (files.Any(f => f == null)) { IncompleteFolders++; continue; }
                        string name = folder.Length == 0 ? packName : folder.Substring(folder.LastIndexOf('/') + 1);
                        Sets.Add(new PackSet { Key = folder + "/", Name = name, Files = files });
                    }
                    break;

                case "suffixedFiles":
                    string large = game.Slots[0].File;
                    var largeFiles = order.Select(k => byStem[k])
                        .Where(f => f.Stem.Length > large.Length && f.Stem.EndsWith(large, StringComparison.OrdinalIgnoreCase)).ToList();
                    var namesakes = largeFiles.ToLookup(f => f.Stem, StringComparer.OrdinalIgnoreCase);
                    var anywhere = order.Select(k => byStem[k]).ToLookup(f => f.Stem, StringComparer.OrdinalIgnoreCase);
                    foreach (PackFile file in largeFiles)
                    {
                        string name = file.Stem.Substring(0, file.Stem.Length - large.Length);
                        // Some packs keep each size in its own folder. Looking elsewhere is only
                        // safe when no other set has this name.
                        bool single = namesakes[file.Stem].Count() == 1;
                        Sets.Add(new PackSet
                        {
                            Key = file.Folder + "/" + name,
                            Name = name,
                            Files = game.Slots.Select((s, i) => i == 0 ? file
                                : Find(file.Folder, name + s.File) ?? (single ? anywhere[name + s.File].FirstOrDefault() : null)).ToArray(),
                        });
                    }
                    break;

                default:   // singleFile
                    foreach (string key in order)
                        Sets.Add(new PackSet { Key = key, Name = byStem[key].Stem, Files = new[] { byStem[key] } });
                    break;
            }
        }

        private static bool IsPngName(PackFile file) => file.Path.EndsWith(".png", StringComparison.OrdinalIgnoreCase);
    }
}
