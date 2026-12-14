/*
    Zeight Portrait Manager
    Copyright (C) 2023-2026 Artemii "Zeight" Saganenko.
    GPL-2.0 license terms are listed in LICENSE file.
*/

using System;
using System.Collections;
using System.ComponentModel;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace PortraitManager.sources
{
    // What differs when the app runs on Linux through Wine and its .NET replacement, Wine Mono.
    // Nothing here runs on Windows. The other difference is the .config file: see cicd\release.ps1.
    internal static class LinuxSupport
    {
        // Wine's ntdll exports this function; the one of Windows does not.
        public static readonly bool IsWine = GetProcAddress(GetModuleHandle("ntdll.dll"), "wine_get_version") != IntPtr.Zero;

        // Wine Mono has no Recycle Bin support of its own, but Wine's shell moves files to the Linux trash.
        public static void MoveToTrash(string path)
        {
            var operation = new FileOperation
            {
                Function = Delete,
                From = Path.GetFullPath(path) + "\0",   // a list that ends with an empty entry
                Flags = AllowUndo | NoConfirmation | NoErrorUI | Silent | WarnIfPermanent
            };
            int error = SHFileOperation(ref operation);
            if (operation.Aborted) throw new OperationCanceledException();
            if (error != 0) throw new Win32Exception(error);
        }

        // Linux browsers offer a link as a list of files. Wine cannot turn it into file names and passes on
        // no list, or one with an empty name.
        public static bool IsLinkAsFiles(IList files) =>
            IsWine && (files == null || files.Count == 0 || string.IsNullOrEmpty(files[0] as string));

        // While a picture or link is dragged from a Linux browser, Wine passes on the browser's own
        // formats next to that list, but no plain text. Returns the address of the picture if there is
        // one, otherwise that of the link, or null.
        public static string ReadBrowserLink(IDataObject data)
        {
            if (data.GetData(DataFormats.Html) is string html)
            {
                Match image = Regex.Match(html, "<img[^>]+?src\\s*=\\s*[\"']([^\"']+)", RegexOptions.IgnoreCase);
                string address = WebUtility.HtmlDecode(image.Groups[1].Value);
                if (IsWebAddress(address)) return address;
            }
            return FirstLine(data, "text/x-moz-url", Encoding.Unicode) ?? FirstLine(data, "_NETSCAPE_URL", Encoding.UTF8);
        }

        // Both formats hold the address, a line break and the title.
        private static string FirstLine(IDataObject data, string format, Encoding encoding)
        {
            if (!(data.GetData(format) is MemoryStream stream)) return null;
            string address = encoding.GetString(stream.ToArray()).Split('\r', '\n', '\0')[0].Trim();
            return IsWebAddress(address) ? address : null;
        }

        private static bool IsWebAddress(string text) =>
            text.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || text.StartsWith("https://", StringComparison.OrdinalIgnoreCase);

        private const uint Delete = 3;
        private const ushort Silent = 0x4, NoConfirmation = 0x10, AllowUndo = 0x40, NoErrorUI = 0x400, WarnIfPermanent = 0x4000;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct FileOperation
        {
            public IntPtr Owner;
            public uint Function;
            public string From;
            public string To;
            public ushort Flags;
            [MarshalAs(UnmanagedType.Bool)] public bool Aborted;
            public IntPtr NameMappings;
            public string ProgressTitle;
        }

        [DllImport("shell32.dll", EntryPoint = "SHFileOperationW", CharSet = CharSet.Unicode)]
        private static extern int SHFileOperation(ref FileOperation operation);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr GetModuleHandle(string name);

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi)]
        private static extern IntPtr GetProcAddress(IntPtr module, string name);
    }
}
