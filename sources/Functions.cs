/*    
    Zeight Portrait Manager
    Desktop application for managing in-game portraits for games from Owlcat Games, 
    Obsidian Entertainment and inXile Entertainment. 
    Including: 
        1. Pathfinder: Kingmaker,
        2. Pathfinder: Wrath of the Righteous, 
        3. Warhammer 40000: Rogue Trader,
        4. Pillars of Eternity, 
        5. Pillars of Eternity: Deadfire, 
        6. Tyranny,
        7. Wasteland 3.
    Copyright (C) 2023-2026 Artemii "Zeight" Saganenko.

    GPL-2.0 license terms are listed in LICENSE.md file.
    License header for this project is listed in Program.cs.
*/
using PortraitManager.forms;
using PortraitManager.Properties;
using PortraitManager.sources;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

using SharpCompress.Archives;
using SharpCompress.Common;

namespace PortraitManager
{
    public partial class MainForm : Form
    {

        public void ParentLayoutsDisable()
        {
            RootFunctions.LayoutDisable(LayoutMainPage);
            RootFunctions.LayoutDisable(LayoutExtractPage);
            RootFunctions.LayoutDisable(LayoutGalleryPage);
            RootFunctions.LayoutDisable(LayoutStartMenu);
            RootFunctions.LayoutDisable(LayoutPathPage);
            RootFunctions.LayoutDisable(LayoutKingCreatePortrait);
        }

        public void ParentLayoutsSetDockFill()
        {
            foreach (Control control in Controls)
            {
                RootFunctions.LayoutsSetDockFill(control);
            }
        }

        class RootFunctions
        {
            static public void LayoutEnable(TableLayoutPanel table)
            {
                if (table.Visible == false && table.Enabled == false)
                {
                    table.Visible = true;
                    table.Enabled = true;
                }
            }

            static public void LayoutDisable(TableLayoutPanel table)
            {
                if (table.Visible == true && table.Enabled == true)
                {
                    table.Visible = false;
                    table.Enabled = false;
                }
            }

            static public void LayoutsSetDockFill(Control control)
            {
                if (control is TableLayoutPanel)
                {
                    control.Dock = DockStyle.Fill;
                }

                foreach (Control subCtrl in control.Controls)
                {
                    LayoutsSetDockFill(subCtrl);
                }
            }
        }

        public void ReplacePictureBoxImagesToDefault()
        {

            try
            {

                if (PicKingLrg != null && PicKingLrg.Image != null)
                {

                    if (_originalImageLrg == null)
                        _originalImageLrg = new Bitmap(PicKingLrg.Image);

                    var scaled = ImageControl.PortraitCrop.ResizeCover(_originalImageLrg, PicKingLrg.Width, PicKingLrg.Height);

                    PicKingLrg.Dock = DockStyle.None;
                    PicKingLrg.SizeMode = PictureBoxSizeMode.Normal;
                    PicKingLrg.Size = new Size(scaled.Width, scaled.Height);

                    if (PicKingLrg.Image != null && !object.ReferenceEquals(PicKingLrg.Image, _originalImageLrg))
                    {
                        try { PicKingLrg.Image.Dispose(); } catch { }
                    }
                    PicKingLrg.Image = scaled;
                }

                if (PicKingMed != null && PicKingMed.Image != null)
                {
                    if (_originalImageMed == null)
                        _originalImageMed = new Bitmap(PicKingMed.Image);

                    var scaled = ImageControl.PortraitCrop.ResizeCover(_originalImageMed, PicKingMed.Width, PicKingMed.Height);
                    PicKingMed.Dock = DockStyle.None;
                    PicKingMed.SizeMode = PictureBoxSizeMode.Normal;
                    PicKingMed.Size = new Size(scaled.Width, scaled.Height);
                    if (PicKingMed.Image != null && !object.ReferenceEquals(PicKingMed.Image, _originalImageMed))
                    {
                        try { PicKingMed.Image.Dispose(); } catch { }
                    }
                    PicKingMed.Image = scaled;
                }

                if (PicKingSml != null && PicKingSml.Image != null)
                {
                    if (_originalImageSml == null)
                        _originalImageSml = new Bitmap(PicKingSml.Image);

                    var scaled = ImageControl.PortraitCrop.ResizeCover(_originalImageSml, PicKingSml.Width, PicKingSml.Height);
                    PicKingSml.Dock = DockStyle.None;
                    PicKingSml.SizeMode = PictureBoxSizeMode.Normal;
                    PicKingSml.Size = new Size(scaled.Width, scaled.Height);
                    if (PicKingSml.Image != null && !object.ReferenceEquals(PicKingSml.Image, _originalImageSml))
                    {
                        try { PicKingSml.Image.Dispose(); } catch { }
                    }
                    PicKingSml.Image = scaled;
                }

                if (PicKingSml2 != null && PicKingSml2.Image != null)
                {
                    if (_originalImageSml2 == null)
                        _originalImageSml2 = new Bitmap(PicKingSml2.Image);

                    var scaled = ImageControl.PortraitCrop.ResizeCover(_originalImageSml2, PicKingSml2.Width, PicKingSml2.Height);
                    PicKingSml2.Dock = DockStyle.None;
                    PicKingSml2.SizeMode = PictureBoxSizeMode.Normal;
                    PicKingSml2.Size = new Size(scaled.Width, scaled.Height);
                    if (PicKingSml2.Image != null && !object.ReferenceEquals(PicKingSml2.Image, _originalImageSml2))
                    {
                        try { PicKingSml2.Image.Dispose(); } catch { }
                    }
                    PicKingSml2.Image = scaled;
                }
            }
            catch
            {

            }
        }

        private void OpenPathSelectPage()
        {
            ParentLayoutsDisable();
            LabelSelectPathResetPath_Click(this, new EventArgs());
            RootFunctions.LayoutEnable(LayoutPathPage);
        }

        private Image LoadImageFromBytes(byte[] data)
        {
            using (MemoryStream ms = new MemoryStream(data))
            using (Image temp = Image.FromStream(ms))
            {
                return new Bitmap(temp);
            }
        }

        private byte[] ReadEntryBytes(ZipArchiveEntry entry)
        {
            using (var stream = entry.Open())
            using (MemoryStream ms = new MemoryStream())
            {
                stream.CopyTo(ms);
                return ms.ToArray();
            }
        }

        // WebP is deliberately excluded: GDI+ has no built-in WebP decoder, so Image.FromFile
        // throws OutOfMemoryException (GDI+'s generic failure signal for any format it can't
        // decode) instead of a normal load error.
        private bool IsImageFile(string name)
        {
            string ext = Path.GetExtension(name);
            return ext.Equals(".jpg", StringComparison.OrdinalIgnoreCase) ||
                   ext.Equals(".jpeg", StringComparison.OrdinalIgnoreCase) ||
                   ext.Equals(".png", StringComparison.OrdinalIgnoreCase) ||
                   ext.Equals(".bmp", StringComparison.OrdinalIgnoreCase) ||
                   ext.Equals(".gif", StringComparison.OrdinalIgnoreCase);
        }

        // The gallery grid accepts any image format via IsImageFile, but every game's custom
        // portraits folder only recognizes .png - a straight File.Copy of a non-png source
        // (e.g. a .jpg mod pack) would silently produce a file the game can't read. Copy .png
        // sources directly; convert anything else on the way out.
        private static void CopyOrConvertToPng(string srcFile, string destPath)
        {
            if (Path.GetExtension(srcFile).Equals(".png", StringComparison.OrdinalIgnoreCase))
            {
                File.Copy(srcFile, destPath, overwrite: true);
                return;
            }

            using (Image img = Image.FromFile(srcFile))
                img.Save(destPath, ImageFormat.Png);
        }

        private static Size FitSize(Size original, int maxSize)
        {
            double ratio = Math.Min((double)maxSize / original.Width, (double)maxSize / original.Height);
            if (ratio >= 1.0) return original;
            return new Size((int)(original.Width * ratio), (int)(original.Height * ratio));
        }

        private void SizeThumbnail(ButtonBase card, Image source)
        {
            bool gallery = card is RadioButton;
            int maxSize = UiPixels(_gameSelected == 'l' ? 115 : 140);
            int galleryCardWidth = 0;
            if (gallery)
            {
                // Three columns centered in the gallery. Its scroll bar is hidden (ShowScrollBar) but
                // WinForms may still reserve its width, so the row is sized to fit in the width less two
                // bars: it then never wraps or scrolls sideways, whichever way the bar is counted, and
                // card sizes do not depend on when they were sized.
                int bar = SystemInformation.VerticalScrollBarWidth;
                int full = FlowLayoutPanelGallery.Width;
                int column = (full - 2 * bar) / 3;
                galleryCardWidth = column - card.Margin.Horizontal;
                int thumbWidth = galleryCardWidth - UiPixels(20);
                maxSize = Math.Max(UiPixels(100), (int)(thumbWidth * Math.Max(1f, (float)source.Height / source.Width)));
                int left = Math.Max(0, (full - 3 * column) / 2);
                if (FlowLayoutPanelGallery.Padding.Left != left)
                    FlowLayoutPanelGallery.Padding = new Padding(left, 0, 0, 0);
            }

            Size thumb = FitSize(source.Size, maxSize);
            int cardWidth = gallery ? Math.Max(thumb.Width + UiPixels(20), galleryCardWidth)
                                    : Math.Max(thumb.Width + UiPixels(20), UiPixels(_gameSelected == 'l' ? 126 : 145));
            card.Padding = ScaledPadding(new Padding(8, 8, 8, 4));
            card.Font = gallery ? _galleryCardFont : _archiveCardFont;
            // Room under the picture for a two-line name, so the name never covers the picture.
            int nameHeight = gallery ? UiPixels(60) : card.Padding.Vertical + 2 * card.Font.Height + card.Font.Height / 2 + 6;
            card.Size = new Size(cardWidth, thumb.Height + nameHeight);
            if (!gallery && !_extractCentered)
            {
                _extractCentered = true;
                FlowLayoutPanelExtract.Layout += (s, e) => CenterExtractColumns();
            }
            if (card.Image?.Size == thumb) return;
            Image old = card.Image;
            card.Image = new Bitmap(source, thumb);
            old?.Dispose();
        }

        // Pack cards keep a fixed width, so a row leaves spare room; it is split on both sides, as the
        // gallery centers its grid. Uses the client width, which excludes a visible scroll bar.
        private bool _extractCentered;

        private void CenterExtractColumns()
        {
            Control first = null;
            foreach (Control c in FlowLayoutPanelExtract.Controls)
                if (c is CheckBox) { first = c; break; }
            int left = 0;
            if (first != null)
            {
                int client = FlowLayoutPanelExtract.ClientSize.Width, outer = first.Width + first.Margin.Horizontal;
                int columns = Math.Max(1, client / Math.Max(1, outer));
                // The bar is hidden (ShowScrollBar) yet may still be taken out of the client width:
                // center on the full width when the row still fits beside it.
                left = Math.Max(0, Math.Min((FlowLayoutPanelExtract.Width - columns * outer) / 2, client - columns * outer));
            }
            Padding p = FlowLayoutPanelExtract.Padding;
            if (p.Left != left) FlowLayoutPanelExtract.Padding = new Padding(left, p.Top, 0, p.Bottom);
        }

        private void ResizeThumbnailCards()
        {
            ResizeCards(FlowLayoutPanelGallery, _galleryEntries);
            ResizeCards(FlowLayoutPanelExtract, _archiveEntries);

            void ResizeCards(FlowLayoutPanel panel, List<Tuple<string, Image>> entries)
            {
                if (entries == null) return;
                panel.SuspendLayout();
                try
                {
                    for (int i = 0; i < panel.Controls.Count && i < entries.Count; i++)
                        if (panel.Controls[i] is ButtonBase card) SizeThumbnail(card, entries[i].Item2);
                }
                finally { panel.ResumeLayout(true); }
            }
        }

        private void AddArchiveThumbnail(string folderKey, Image image, bool complete = true)
        {
            Bitmap memImage = new Bitmap(image);

            _archiveEntries.Add(Tuple.Create<string, Image>(folderKey, memImage));

            Color gameBack, gameFore;
            try { gameBack = GameTypes[_gameSelected].BackColor; gameFore = GameTypes[_gameSelected].ForeColor; }
            catch { gameBack = Color.FromArgb(12, 12, 12); gameFore = Color.White; }

            string displayText = complete ? Path.GetFileName(folderKey) : Path.GetFileName(folderKey) + " (partial)";
            Color borderColor = complete ? gameBack : Color.FromArgb(230, 180, 40);

            CheckBox cb = new CheckBox
            {
                Text = displayText,
                Tag = folderKey,
                Checked = false,
                ForeColor = Color.White,
                BackColor = gameBack,
                FlatStyle = FlatStyle.Flat,
                TextAlign = ContentAlignment.BottomCenter,
                ImageAlign = ContentAlignment.TopCenter
            };

            cb.FlatAppearance.BorderSize = 3;
            cb.FlatAppearance.BorderColor = borderColor;
            cb.FlatAppearance.CheckedBackColor = ControlPaint.Light(gameBack, 0.3f);
            cb.FlatAppearance.MouseOverBackColor = ControlPaint.Light(gameBack, 0.15f);

            cb.MouseEnter += (s, args) => { cb.ForeColor = gameFore; };
            cb.MouseLeave += (s, args) => { cb.ForeColor = Color.White; };
            cb.CheckedChanged += (s, args) =>
            {
                cb.FlatAppearance.BorderColor = cb.Checked ? gameFore : borderColor;
                UpdateExtractCounter();
            };

            SizeThumbnail(cb, memImage);
            cb.Appearance = Appearance.Button;

            FlowLayoutPanelExtract.Controls.Add(cb);
        }

        private bool IsValidPortraitSize(Size imageSize)
        {
            return IsValidPortraitSize(imageSize, _gameSelected);
        }

        private bool IsValidPortraitSize(Size imageSize, char gameSelected)
        {
            if (gameSelected != 'k' && gameSelected != 'w' && gameSelected != 'r' && gameSelected != 't' && gameSelected != 'l' && gameSelected != 'p' && gameSelected != 'd')
                return true;

            try
            {
                var gt = GameTypes[gameSelected];

                if (gameSelected == 'l')
                {
                    // Wasteland 3 scales custom portraits at load time, so any resolution works
                    // as long as its aspect ratio matches the expected crop - unlike the other
                    // games, an exact pixel match isn't required.
                    float expectedAR = gt.GetPortraitSpecific("SMALL_AR");
                    float actualAR = (float)imageSize.Width / imageSize.Height;
                    return Math.Abs(actualAR - expectedAR) <= 0.05f;
                }

                var expected = new List<Size>();
                try { expected.Add(new Size((int)gt.GetPortraitSpecific("SMALL_WIDTH"), (int)gt.GetPortraitSpecific("SMALL_HEIGHT"))); } catch { }
                try { expected.Add(new Size((int)gt.GetPortraitSpecific("MEDIUM_WIDTH"), (int)gt.GetPortraitSpecific("MEDIUM_HEIGHT"))); } catch { }
                try { expected.Add(new Size((int)gt.GetPortraitSpecific("LARGE_WIDTH"), (int)gt.GetPortraitSpecific("LARGE_HEIGHT"))); } catch { }
                try { expected.Add(new Size((int)gt.GetPortraitSpecific("SML2_WIDTH"), (int)gt.GetPortraitSpecific("SML2_HEIGHT"))); } catch { }

                foreach (var exp in expected)
                {
                    if (Math.Abs(imageSize.Width - exp.Width) <= 2 &&
                        Math.Abs(imageSize.Height - exp.Height) <= 3)
                        return true;
                }
                return false;
            }
            catch { return true; }
        }

        private void ValidatePortraitSize(string filePath, ref bool hadInvalid)
        {
            try
            {
                using (var bmp = new Bitmap(filePath))
                {
                    if (!IsValidPortraitSize(bmp.Size))
                    {
                        File.Delete(filePath);
                        hadInvalid = true;
                    }
                }
            }
            catch
            {
                hadInvalid = true;
            }
        }

        private void ClearArchiveEntries()
        {
            if (_archiveEntries != null)
            {
                foreach (var entry in _archiveEntries)
                    entry.Item2?.Dispose();
                _archiveEntries = null;
            }
            foreach (Control c in FlowLayoutPanelExtract.Controls)
            {
                if (c is CheckBox cb && cb.Image != null)
                {
                    cb.Image.Dispose();
                    cb.Image = null;
                }
            }
            FlowLayoutPanelExtract.Controls.Clear();
            UpdateExtractCounter();
        }

        private string GetGameDirectory()
        {
            string basePath = CoreSettings.Default.GamePath;
            if (string.IsNullOrEmpty(basePath) || basePath == "0")
                return null;
            basePath = basePath.TrimEnd(Path.DirectorySeparatorChar);

            string path;
            switch (_gameSelected)
            {
                case 'p':
                    path = Path.Combine(basePath, "PillarsOfEternity_Data", "data", "art", "gui", "portraits", "player", "male");
                    break;
                case 'd':
                    path = Path.Combine(basePath, "PillarsOfEternityII_Data", "gui", "portraits", "player", "male");
                    break;
                case 't':
                    path = Path.Combine(basePath, "Data", "data", "art", "gui", "portraits", "player", "male");
                    break;
                case 'l':
                    path = Path.Combine(basePath, "Custom Portraits");
                    break;
                default:
                    path = Path.Combine(basePath, "Portraits");
                    break;
            }

            try { Directory.CreateDirectory(path); } catch { }
            return path;
        }

        private void ClearGalleryEntries()
        {
            _selectedGalleryEntry = null;
            if (_galleryEntries != null)
            {
                foreach (var entry in _galleryEntries)
                    entry.Item2?.Dispose();
                _galleryEntries = null;
            }
            foreach (Control c in FlowLayoutPanelGallery.Controls)
            {
                if (c is CheckBox cb && cb.Image != null)
                {
                    cb.Image.Dispose();
                    cb.Image = null;
                }
            }
            FlowLayoutPanelGallery.Controls.Clear();
        }

        private void AddGalleryThumbnail(string folderKey, Image image, string displayNameOverride = null)
        {
            Bitmap memImage = new Bitmap(image);

            _galleryEntries.Add(Tuple.Create<string, Image>(folderKey, memImage));

            if (memImage.Width > 0 && memImage.Height > 0)
            {
                Color gameBack, gameFore;
                try { gameBack = GameTypes[_gameSelected].BackColor; gameFore = GameTypes[_gameSelected].ForeColor; }
                catch { gameBack = Color.FromArgb(12, 12, 12); gameFore = Color.White; }

                RadioButton rb = new RadioButton
                {
                    Text = displayNameOverride ?? DisplayNameForGalleryFolder(Path.GetFileName(folderKey)),
                    Tag = folderKey,
                    Checked = false,
                    ForeColor = Color.White,
                    BackColor = gameBack,
                    FlatStyle = FlatStyle.Flat,
                    TextAlign = ContentAlignment.BottomCenter,
                    ImageAlign = ContentAlignment.TopCenter,
                    Appearance = Appearance.Button,
                    Cursor = _isCustomNpcMode ? Cursors.Default : Cursors.Hand,
                };

                rb.FlatAppearance.BorderSize = 3;
                rb.FlatAppearance.BorderColor = gameBack;
                rb.FlatAppearance.CheckedBackColor = ControlPaint.Light(gameBack, 0.3f);
                rb.FlatAppearance.MouseOverBackColor = ControlPaint.Light(gameBack, 0.15f);

                rb.MouseEnter += (s, args) => { rb.ForeColor = gameFore; };
                rb.MouseLeave += (s, args) => { rb.ForeColor = Color.White; };
                rb.CheckedChanged += (s, args) =>
                {
                    if (rb.Checked)
                    {
                        _selectedGalleryEntry = folderKey;
                    }
                    rb.FlatAppearance.BorderColor = rb.Checked ? gameFore : gameBack;
                    UpdateGalleryRightPanel();
                };

                SizeThumbnail(rb, memImage);

                FlowLayoutPanelGallery.Controls.Add(rb);
            }
        }

        private string FindBestGalleryImage(string folderPath)
        {
            bool isOwlcat = _gameSelected == 'k' || _gameSelected == 'w' || _gameSelected == 'r';

            if (isOwlcat)
            {
                if (!Directory.Exists(folderPath)) return null;
                string[] files = GetPngFilesWithBackupFallback(folderPath);
                if (files.Length == 0) return null;
                string match;
                match = files.FirstOrDefault(f => Path.GetFileName(f).Equals("Fulllength.png", StringComparison.OrdinalIgnoreCase));
                if (match != null) return match;
                match = files.FirstOrDefault(f => Path.GetFileName(f).Equals("Medium.png", StringComparison.OrdinalIgnoreCase));
                if (match != null) return match;
                match = files.FirstOrDefault(f => Path.GetFileName(f).Equals("Small.png", StringComparison.OrdinalIgnoreCase));
                if (match != null) return match;
                return files[0];
            }
            else
            {
                string dir = Path.GetDirectoryName(folderPath);
                string prefix = Path.GetFileName(folderPath);

                if (_gameSelected == 'l')
                {
                    string path = folderPath + ".png";
                    return File.Exists(path) ? path : null;
                }
                else
                {
                    string[] prio = { "_lg", "_med", "_sm", "_convo" };
                    foreach (string suf in prio)
                    {
                        string path = Path.Combine(dir, prefix + suf + ".png");
                        if (File.Exists(path)) return path;
                    }
                    return null;
                }
            }
        }

        // Delete in the gallery moves the files to the Recycle Bin, so a wrong click can be undone.
        private static void RecycleFile(string path) =>
            Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(path,
                Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);

        private static void RecycleDirectory(string path) =>
            Microsoft.VisualBasic.FileIO.FileSystem.DeleteDirectory(path,
                Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);

        private void DeleteGalleryPortraitSet(string path)
        {
            if (string.IsNullOrEmpty(path)) return;

            try
            {
                if (_gameSelected == 'k' || _gameSelected == 'w' || _gameSelected == 'r')
                {
                    if (Directory.Exists(path))
                        RecycleDirectory(path);
                }
                else if (_gameSelected == 'l')
                {
                    string filePath = path + ".png";
                    if (File.Exists(filePath))
                        RecycleFile(filePath);
                }
                else
                {
                    string dir = Path.GetDirectoryName(path);
                    string prefix = Path.GetFileName(path);
                    string[] suffixes = { "_lg", "_sm", "_si", "_convo" };
                    foreach (string suf in suffixes)
                    {
                        string filePath = Path.Combine(dir, prefix + suf + ".png");
                        if (File.Exists(filePath))
                            RecycleFile(filePath);
                        string backupPath = filePath + ".backup";
                        if (File.Exists(backupPath))
                            RecycleFile(backupPath);
                    }
                    string femaleDir = Path.Combine(Path.GetDirectoryName(dir), "female");
                    if (Directory.Exists(femaleDir))
                    {
                        foreach (string suf in suffixes)
                        {
                            string filePath = Path.Combine(femaleDir, prefix + suf + ".png");
                            if (File.Exists(filePath))
                                RecycleFile(filePath);
                            string backupPath = filePath + ".backup";
                            if (File.Exists(backupPath))
                                RecycleFile(backupPath);
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // The user cancelled a Windows dialog (a locked or very large file); nothing to report.
            }
            catch (Exception ex)
            {
                AppLog.Warn($"Could not delete {path}", ex);
                using (var dlg = new forms.MyMessageDialog(string.Format(TextVariables.MESG_DELETE_PORTRAIT_FAILED, ex.Message)))
                {
                    dlg.StartPosition = FormStartPosition.CenterParent;
                    dlg.ShowDialog(this);
                }
            }
        }

        private const string VanillaCompanionPortraitPrefix = "CompanionCustomPortrait - ";
        private const string ModCompanionPortraitPrefix = "CustomNpcPortraits - ";

        private string GetCompanionPrefixForCurrentGame()
        {
            return _gameSelected == 'w' ? ModCompanionPortraitPrefix : VanillaCompanionPortraitPrefix;
        }

        private static string[] GetPngFilesWithBackupFallback(string folderPath)
        {
            string[] files;
            try { files = Directory.GetFiles(folderPath, "*.png"); }
            catch { files = new string[0]; }
            if (files.Length > 0) return files;

            string backupDir = Path.Combine(folderPath, "Backup of Game Default Portraits");
            try { return Directory.Exists(backupDir) ? Directory.GetFiles(backupDir, "*.png") : new string[0]; }
            catch { return new string[0]; }
        }

        private static string DisplayNameForGalleryFolder(string folderName)
        {
            if (folderName.StartsWith(VanillaCompanionPortraitPrefix, StringComparison.OrdinalIgnoreCase))
                return folderName.Substring(VanillaCompanionPortraitPrefix.Length);
            if (folderName.StartsWith(ModCompanionPortraitPrefix, StringComparison.OrdinalIgnoreCase))
                return folderName.Substring(ModCompanionPortraitPrefix.Length);
            return folderName;
        }

        private void LoadGalleryImages()
        {
            ClearGalleryEntries();
            _galleryEntries = new List<Tuple<string, Image>>();
            FlowLayoutPanelGallery.Visible = true;

            string gamePath = CoreSettings.Default.GamePath;
            if (string.IsNullOrEmpty(gamePath) || !Directory.Exists(gamePath))
                return;

            if (_galleryTabSelected == "nonplayer" && (_gameSelected == 't' || _gameSelected == 'p'))
            {
                LoadNonPlayerGalleryImages(gamePath);
                return;
            }

            // Deadfire is the only game where the base install already splits companion and
            // NPC portraits into separate "companion"/"npcs" subfolders, so it gets its own
            // pair of Companions/Characters tabs instead of the single merged one PoE1/Tyranny use.
            if (_galleryTabSelected == "companions" && _gameSelected == 'd')
            {
                LoadNonPlayerGalleryImages(gamePath, new[] { "companion" });
                return;
            }

            if (_galleryTabSelected == "customnpc")
            {
                string npcRoot = GetCustomNpcPortraitsDir(gamePath);
                if (string.IsNullOrEmpty(npcRoot) || !Directory.Exists(npcRoot)) return;
                _cancellationTokenSource?.Cancel();
                _cancellationTokenSource = new CancellationTokenSource();
                var npcToken = _cancellationTokenSource.Token;
                string capturedNpcRoot = npcRoot;
                Task.Run(() =>
                {
                    LoadSubfolderGalleryGradual(capturedNpcRoot, _gameSelected, npcToken);
                    BeginInvoke(new Action(() =>
                    {
                        if (_galleryEntries.Count > 0)
                            ShowScrollBar(FlowLayoutPanelGallery.Handle, 3, false);
                        UpdateGalleryRightPanel();
                    }));
                }, npcToken);
                return;
            }

            if (_galleryTabSelected == "characters" && _gameSelected == 'd')
            {
                LoadNonPlayerGalleryImages(gamePath, new[] { "npcs" });
                return;
            }

            if (_galleryTabSelected == "characters")
            {
                var charactersRoots = GetCharactersPortraitsRoots(gamePath)
                    .Where(Directory.Exists)
                    .ToList();
                if (charactersRoots.Count == 0) return;
                _cancellationTokenSource?.Cancel();
                _cancellationTokenSource = new CancellationTokenSource();
                var charToken = _cancellationTokenSource.Token;
                Task.Run(() =>
                {
                    foreach (string root in charactersRoots)
                    {
                        if (charToken.IsCancellationRequested) return;
                        LoadCharactersGalleryRecursive(root, charToken);
                    }
                    BeginInvoke(new Action(() =>
                    {
                        if (_galleryEntries.Count > 0)
                            ShowScrollBar(FlowLayoutPanelGallery.Handle, 3, false);
                        UpdateGalleryRightPanel();
                    }));
                }, charToken);
                return;
            }

            string portraitsDir;
            bool flatFile = false;
            Func<string, bool> subfolderFilter = null;

            if (_gameSelected == 'k' || _gameSelected == 'w' || _gameSelected == 'r')
            {
                portraitsDir = Path.Combine(gamePath, "Portraits");

                if (_galleryTabSelected == "companions")
                {
                    string prefix = GetCompanionPrefixForCurrentGame();
                    subfolderFilter = name => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
                }
                else
                    subfolderFilter = name => !name.StartsWith(VanillaCompanionPortraitPrefix, StringComparison.OrdinalIgnoreCase) &&
                                               !name.StartsWith(ModCompanionPortraitPrefix, StringComparison.OrdinalIgnoreCase);
            }
            else if (_gameSelected == 'p')
            {
                portraitsDir = Path.Combine(gamePath, "PillarsOfEternity_Data", "data", "art", "gui", "portraits", "player", "male");
                flatFile = true;
            }
            else if (_gameSelected == 'd')
            {
                portraitsDir = Path.Combine(gamePath, "PillarsOfEternityII_Data", "gui", "portraits", "player", "male");
                flatFile = true;
            }
            else if (_gameSelected == 't')
            {
                portraitsDir = Path.Combine(gamePath, "Data", "data", "art", "gui", "portraits", "player", "male");
                flatFile = true;
            }
            else if (_gameSelected == 'l')
            {
                portraitsDir = Path.Combine(gamePath, "Custom Portraits");
                flatFile = true;
            }
            else
            {
                return;
            }

            if (!Directory.Exists(portraitsDir))
                return;

            _cancellationTokenSource?.Cancel();
            _cancellationTokenSource = new CancellationTokenSource();
            var token = _cancellationTokenSource.Token;

            string capturedPortraitsDir = portraitsDir;
            bool capturedFlatFile = flatFile;
            char capturedGame = _gameSelected;
            Func<string, bool> capturedFilter = subfolderFilter;

            Task.Run(() =>
            {
                if (capturedFlatFile)
                    LoadFlatGalleryGradual(capturedPortraitsDir, capturedGame, token);
                else
                    LoadSubfolderGalleryGradual(capturedPortraitsDir, capturedGame, token, capturedFilter);

                BeginInvoke(new Action(() =>
                {
                    if (_galleryEntries.Count > 0)
                        ShowScrollBar(FlowLayoutPanelGallery.Handle, 3, false);
                    UpdateGalleryRightPanel();
                }));
            }, token);
        }

        private void LoadNonPlayerGalleryImages(string gamePath, string[] subDirsOverride = null)
        {
            string portraitsRoot = GetNonPlayerPortraitsRoot(gamePath);
            if (portraitsRoot == null) return;

            string[] subDirs;
            if (subDirsOverride != null) subDirs = subDirsOverride;
            else if (_gameSelected == 't') subDirs = new[] { "companion" };
            else if (_gameSelected == 'p' || _gameSelected == 'd') subDirs = new[] { "companion", "npcs" };
            else subDirs = new[] { "npc", "companions" };

            var allFiles = new List<string>();
            foreach (string sub in subDirs)
            {
                string dir = Path.Combine(portraitsRoot, sub);
                if (!Directory.Exists(dir)) continue;
                try
                {
                    allFiles.AddRange(Directory.GetFiles(dir, "*.png", SearchOption.AllDirectories));
                }
                catch { }
            }

            if (allFiles.Count == 0) return;

            _cancellationTokenSource?.Cancel();
            _cancellationTokenSource = new CancellationTokenSource();
            var token = _cancellationTokenSource.Token;

            string[] sizePriority = { "_convo", "_sm", "_si", "_med", "_lg" };

            var groupBest = new Dictionary<string, string>();
            foreach (string file in allFiles)
            {
                if (token.IsCancellationRequested) return;
                string name = Path.GetFileNameWithoutExtension(file);
                string prefix = name;
                foreach (string suf in sizePriority)
                {
                    if (name.EndsWith(suf, StringComparison.OrdinalIgnoreCase))
                    {
                        prefix = name.Substring(0, name.Length - suf.Length);
                        break;
                    }
                }

                string key = prefix + "|" + Path.GetDirectoryName(file);
                if (!groupBest.ContainsKey(key))
                {
                    groupBest[key] = file;
                }
                else
                {
                    string existingName = Path.GetFileNameWithoutExtension(groupBest[key]);
                    int existingPrio = -1, newPrio = -1;
                    for (int i = 0; i < sizePriority.Length; i++)
                    {
                        if (existingName.EndsWith(sizePriority[i], StringComparison.OrdinalIgnoreCase)) existingPrio = i;
                        if (name.EndsWith(sizePriority[i], StringComparison.OrdinalIgnoreCase)) newPrio = i;
                    }
                    if (newPrio > existingPrio)
                        groupBest[key] = file;
                }
            }

            Task.Run(() =>
            {
                foreach (var kvp in groupBest)
                {
                    if (token.IsCancellationRequested) return;
                    try
                    {
                        using (Image img = Image.FromFile(kvp.Value))
                        {
                            if (token.IsCancellationRequested) return;
                            Bitmap memImage = new Bitmap(img);
                            string dir = Path.GetDirectoryName(kvp.Value);
                            string prefix = Path.GetFileNameWithoutExtension(kvp.Value);
                            foreach (string suf in sizePriority)
                            {
                                if (prefix.EndsWith(suf, StringComparison.OrdinalIgnoreCase))
                                {
                                    prefix = prefix.Substring(0, prefix.Length - suf.Length);
                                    break;
                                }
                            }
                            string capturedKey = Path.Combine(dir, prefix);
                            BeginInvoke(new Action(() =>
                            {
                                if (token.IsCancellationRequested)
                                {
                                    memImage.Dispose();
                                    return;
                                }
                                AddGalleryThumbnail(capturedKey, memImage);
                                memImage.Dispose();
                            }));
                        }
                    }
                    catch { }
                }

                BeginInvoke(new Action(() =>
                {
                    if (_galleryEntries.Count > 0)
                        ShowScrollBar(FlowLayoutPanelGallery.Handle, 3, false);
                    UpdateGalleryRightPanel();
                }));
            }, token);
        }

        private void LoadSubfolderGalleryGradual(string portraitsDir, char gameSelected, CancellationToken token, Func<string, bool> subfolderFilter = null)
        {
            string[] subDirs;
            try { subDirs = Directory.GetDirectories(portraitsDir); }
            catch { return; }

            foreach (string subDir in subDirs)
            {
                if (token.IsCancellationRequested) return;
                if (!Directory.Exists(subDir)) continue;
                if (subfolderFilter != null && !subfolderFilter(Path.GetFileName(subDir))) continue;
                string[] files = GetPngFilesWithBackupFallback(subDir);
                if (files.Length == 0) continue;

                string bestFile = null;
                if (files.Any(f => Path.GetFileName(f).Equals("Fulllength.png", StringComparison.OrdinalIgnoreCase)))
                    bestFile = files.First(f => Path.GetFileName(f).Equals("Fulllength.png", StringComparison.OrdinalIgnoreCase));
                else if (files.Any(f => Path.GetFileName(f).Equals("Medium.png", StringComparison.OrdinalIgnoreCase)))
                    bestFile = files.First(f => Path.GetFileName(f).Equals("Medium.png", StringComparison.OrdinalIgnoreCase));
                else if (files.Any(f => Path.GetFileName(f).Equals("Small.png", StringComparison.OrdinalIgnoreCase)))
                    bestFile = files.First(f => Path.GetFileName(f).Equals("Small.png", StringComparison.OrdinalIgnoreCase));
                else
                    bestFile = files[0];

                try
                {
                    using (Image img = Image.FromFile(bestFile))
                    {
                        if (token.IsCancellationRequested) return;
                        Bitmap memImage = new Bitmap(img);
                        string capturedKey = subDir;
                        BeginInvoke(new Action(() =>
                        {
                            if (token.IsCancellationRequested)
                            {
                                memImage.Dispose();
                                return;
                            }
                            AddGalleryThumbnail(capturedKey, memImage);
                            memImage.Dispose();
                        }));
                    }
                }
                catch { }
            }
        }

        private void LoadCharactersGalleryRecursive(string dir, CancellationToken token, int depth = 0)
        {
            if (token.IsCancellationRequested || depth > 10) return;

            string[] files;
            try { files = Directory.GetFiles(dir, "*.png"); }
            catch { return; }

            if (files.Length > 0)
            {
                string bestFile = files.FirstOrDefault(f => Path.GetFileName(f).Equals("Fulllength.png", StringComparison.OrdinalIgnoreCase))
                    ?? files.FirstOrDefault(f => Path.GetFileName(f).Equals("Medium.png", StringComparison.OrdinalIgnoreCase))
                    ?? files.FirstOrDefault(f => Path.GetFileName(f).Equals("Small.png", StringComparison.OrdinalIgnoreCase))
                    ?? files[0];

                string displayName = depth <= 1
                    ? Path.GetFileName(dir)
                    : Path.GetFileName(Path.GetDirectoryName(dir)) + " (" + Path.GetFileName(dir) + ")";

                try
                {
                    using (Image img = Image.FromFile(bestFile))
                    {
                        if (token.IsCancellationRequested) return;
                        Bitmap memImage = new Bitmap(img);
                        string capturedKey = dir;
                        string capturedDisplayName = displayName;
                        BeginInvoke(new Action(() =>
                        {
                            if (token.IsCancellationRequested)
                            {
                                memImage.Dispose();
                                return;
                            }
                            AddGalleryThumbnail(capturedKey, memImage, capturedDisplayName);
                            memImage.Dispose();
                        }));
                    }
                }
                catch { }
                return;
            }

            string[] subDirs;
            try { subDirs = Directory.GetDirectories(dir); }
            catch { return; }

            var realSubDirs = new List<string>();
            foreach (string subDir in subDirs)
            {
                string subDirName = Path.GetFileName(subDir);

                if (subDirName.Equals("Backup of Game Default Portraits", StringComparison.OrdinalIgnoreCase) ||
                    subDirName.Equals("Game Default Portraits", StringComparison.OrdinalIgnoreCase))
                    continue;
                realSubDirs.Add(subDir);
            }

            if (realSubDirs.Count > 0)
            {
                foreach (string subDir in realSubDirs)
                {
                    if (token.IsCancellationRequested) return;
                    LoadCharactersGalleryRecursive(subDir, token, depth + 1);
                }
                return;
            }

            string[] backupFiles = GetPngFilesWithBackupFallback(dir);
            if (backupFiles.Length == 0) return;

            string bestBackupFile = backupFiles.FirstOrDefault(f => Path.GetFileName(f).Equals("Fulllength.png", StringComparison.OrdinalIgnoreCase))
                ?? backupFiles.FirstOrDefault(f => Path.GetFileName(f).Equals("Medium.png", StringComparison.OrdinalIgnoreCase))
                ?? backupFiles.FirstOrDefault(f => Path.GetFileName(f).Equals("Small.png", StringComparison.OrdinalIgnoreCase))
                ?? backupFiles[0];

            string fallbackDisplayName = depth <= 1
                ? Path.GetFileName(dir)
                : Path.GetFileName(Path.GetDirectoryName(dir)) + " (" + Path.GetFileName(dir) + ")";

            try
            {
                using (Image img = Image.FromFile(bestBackupFile))
                {
                    if (token.IsCancellationRequested) return;
                    Bitmap memImage = new Bitmap(img);
                    string capturedKey = dir;
                    string capturedDisplayName = fallbackDisplayName;
                    BeginInvoke(new Action(() =>
                    {
                        if (token.IsCancellationRequested)
                        {
                            memImage.Dispose();
                            return;
                        }
                        AddGalleryThumbnail(capturedKey, memImage, capturedDisplayName);
                        memImage.Dispose();
                    }));
                }
            }
            catch { }
        }

        private void LoadFlatGalleryGradual(string portraitsDir, char gameSelected, CancellationToken token)
        {
            string[] files;
            try { files = Directory.GetFiles(portraitsDir, "*.png"); }
            catch { return; }

            var groupBest = new Dictionary<string, string>();
            string[] sizePriority = { "_convo", "_sm", "_si", "_med", "_lg" };

            foreach (string file in files)
            {
                if (token.IsCancellationRequested) return;
                string name = Path.GetFileNameWithoutExtension(file);
                string prefix = name;

                foreach (string suf in sizePriority)
                {
                    if (name.EndsWith(suf, StringComparison.OrdinalIgnoreCase))
                    {
                        prefix = name.Substring(0, name.Length - suf.Length);
                        break;
                    }
                }

                if (!groupBest.ContainsKey(prefix))
                {
                    groupBest[prefix] = file;
                }
                else
                {
                    string existingName = Path.GetFileNameWithoutExtension(groupBest[prefix]);
                    int existingPrio = -1, newPrio = -1;
                    for (int i = 0; i < sizePriority.Length; i++)
                    {
                        if (existingName.EndsWith(sizePriority[i], StringComparison.OrdinalIgnoreCase)) existingPrio = i;
                        if (name.EndsWith(sizePriority[i], StringComparison.OrdinalIgnoreCase)) newPrio = i;
                    }
                    if (newPrio > existingPrio)
                        groupBest[prefix] = file;
                }
            }

            foreach (var kvp in groupBest)
            {
                if (token.IsCancellationRequested) return;
                try
                {
                    using (Image img = Image.FromFile(kvp.Value))
                    {
                        if (token.IsCancellationRequested) return;
                        Bitmap memImage = new Bitmap(img);
                        string capturedKey = Path.Combine(portraitsDir, kvp.Key);
                        BeginInvoke(new Action(() =>
                        {
                            if (token.IsCancellationRequested)
                            {
                                memImage.Dispose();
                                return;
                            }
                            AddGalleryThumbnail(capturedKey, memImage);
                            memImage.Dispose();
                        }));
                    }
                }
                catch { }
            }
        }

        private void LoadArchiveThumbnails(string archivePath)
        {
            _selectedArchivePath = archivePath;
            ClearArchiveEntries();
            _archiveEntries = new List<Tuple<string, Image>>();

            FlowLayoutPanelExtract.Visible = false;
            PanelExtractOverlay.Visible = true;

            CleanupShellTempDir();

            Task.Run(() =>
            {
                try
                {
                    string ext = Path.GetExtension(archivePath).ToLowerInvariant();

                    if (ext == ".zip")
                    {
                        if (_gameSelected == 't')
                        {
                            using (ZipArchive archive = ZipFile.OpenRead(archivePath))
                            {
                                var lgEntries = archive.Entries
                                    .Where(e => e.Name.EndsWith("_lg.png", StringComparison.OrdinalIgnoreCase))
                                    .ToList();

                                foreach (var entry in lgEntries)
                                {
                                    try
                                    {
                                        string baseName = Path.GetFileNameWithoutExtension(entry.Name);
                                        string key = baseName.EndsWith("_lg", StringComparison.OrdinalIgnoreCase)
                                            ? baseName.Substring(0, baseName.Length - 3)
                                            : baseName;
                                        byte[] data = ReadEntryBytes(entry);
                                        Image img = LoadImageFromBytes(data);
                                        if (IsValidPortraitSize(img.Size))
                                        {
                                            BeginInvoke(new Action(() =>
                                            {
                                                AddArchiveThumbnail(key, img);
                                                img.Dispose();
                                            }));
                                        }
                                        else
                                        {
                                            img.Dispose();
                                        }
                                    }
                                    catch { }
                                }
                            }
                        }
                        else if (_gameSelected == 'l')
                        {
                            using (ZipArchive archive = ZipFile.OpenRead(archivePath))
                            {
                                var imgEntries = archive.Entries
                                    .Where(e => !e.FullName.EndsWith("/") && IsImageFile(e.Name))
                                    .ToList();

                                foreach (var entry in imgEntries)
                                {
                                    try
                                    {
                                        string key = Path.GetFileNameWithoutExtension(entry.Name);
                                        byte[] data = ReadEntryBytes(entry);
                                        Image img = LoadImageFromBytes(data);
                                        if (IsValidPortraitSize(img.Size))
                                        {
                                            BeginInvoke(new Action(() =>
                                            {
                                                AddArchiveThumbnail(key, img);
                                                img.Dispose();
                                            }));
                                        }
                                        else
                                        {
                                            img.Dispose();
                                        }
                                    }
                                    catch { }
                                }
                            }
                        }
                        else if (_gameSelected == 'p' || _gameSelected == 'd')
                        {
                            using (ZipArchive archive = ZipFile.OpenRead(archivePath))
                            {
                                var allEntries = archive.Entries.ToList();
                                var lgEntries = allEntries
                                    .Where(e => e.Name.EndsWith("_lg.png", StringComparison.OrdinalIgnoreCase))
                                    .ToList();

                                foreach (var entry in lgEntries)
                                {
                                    try
                                    {
                                        string baseName = Path.GetFileNameWithoutExtension(entry.Name);
                                        string key = baseName.EndsWith("_lg", StringComparison.OrdinalIgnoreCase)
                                            ? baseName.Substring(0, baseName.Length - 3)
                                            : baseName;
                                        bool hasAllCompanions;
                                        if (_gameSelected == 'd')
                                            hasAllCompanions = allEntries.Any(e => e.Name.Equals(key + "_sm.png", StringComparison.OrdinalIgnoreCase)) &&
                                                               allEntries.Any(e => e.Name.Equals(key + "_si.png", StringComparison.OrdinalIgnoreCase)) &&
                                                               allEntries.Any(e => e.Name.Equals(key + "_convo.png", StringComparison.OrdinalIgnoreCase));
                                        else
                                            hasAllCompanions = allEntries.Any(e => e.Name.Equals(key + "_sm.png", StringComparison.OrdinalIgnoreCase));

                                        byte[] data = ReadEntryBytes(entry);
                                        Image img = LoadImageFromBytes(data);
                                        if (IsValidPortraitSize(img.Size))
                                        {
                                            BeginInvoke(new Action(() =>
                                            {
                                                AddArchiveThumbnail(key, img, hasAllCompanions);
                                                img.Dispose();
                                            }));
                                        }
                                        else
                                        {
                                            img.Dispose();
                                        }
                                    }
                                    catch { }
                                }
                            }
                        }
                        else
                        {
                            using (ZipArchive archive = ZipFile.OpenRead(archivePath))
                            {
                                var imageEntries = archive.Entries
                                    .Where(e => !e.FullName.EndsWith("/"))
                                    .GroupBy(e => Path.GetDirectoryName(e.FullName).Replace("\\", "/"))
                                    .ToList();

                                foreach (var group in imageEntries)
                                {
                                    var imgFiles = group.Where(e => IsImageFile(e.Name)).ToList();
                                    if (imgFiles.Count == 0) continue;

                                    var fileNames = imgFiles
                                        .Select(e => Path.GetFileName(e.Name))
                                        .ToHashSet(StringComparer.OrdinalIgnoreCase);
                                    if (!fileNames.Contains("Fulllength.png") ||
                                        !fileNames.Contains("Medium.png") ||
                                        !fileNames.Contains("Small.png"))
                                        continue;

                                    var firstImg = imgFiles.FirstOrDefault(f =>
                                        Path.GetFileName(f.Name).Equals("Fulllength.png", StringComparison.OrdinalIgnoreCase))
                                        ?? imgFiles.First();
                                    try
                                    {
                                        byte[] data = ReadEntryBytes(firstImg);
                                        Image img = LoadImageFromBytes(data);
                                        if (IsValidPortraitSize(img.Size))
                                        {
                                            string key = string.IsNullOrEmpty(group.Key)
                                                ? Path.GetFileNameWithoutExtension(archivePath) + "_flat"
                                                : group.Key;
                                            BeginInvoke(new Action(() =>
                                            {
                                                AddArchiveThumbnail(key, img);
                                                img.Dispose();
                                            }));
                                        }
                                        else
                                        {
                                            img.Dispose();
                                        }
                                    }
                                    catch { }
                                }
                            }
                        }

                        BeginInvoke(new Action(CompleteExtractLoad));
                    }
                    else if (ext == ".7z" || ext == ".rar")
                    {
                        string tempDir = Path.Combine(Path.GetTempPath(), "PortraitManager_Extract_" + Guid.NewGuid().ToString("N"));
                        Directory.CreateDirectory(tempDir);
                        ExtractArchive(archivePath, tempDir);
                        BeginInvoke(new Action(() =>
                        {
                            _shellTempDir = tempDir;
                            LoadFolderThumbnails(tempDir);
                            CompleteExtractLoad();
                        }));
                    }
                    else
                    {
                        BeginInvoke(new Action(() =>
                        {
                            LoadFolderThumbnails(archivePath);
                            CompleteExtractLoad();
                        }));
                    }
                }
                catch (Exception ex)
                {
                    BeginInvoke(new Action(() =>
                    {
                        using (var msg = new MyMessageDialog(string.Format(TextVariables.MESG_ARCHIVE_LOAD_FAILED, ex.Message)))
                        {
                            msg.StartPosition = FormStartPosition.CenterParent;
                            msg.ShowDialog(this);
                        }
                    }));
                }
            });
        }

        private void CompleteExtractLoad()
        {
            UpdateExtractCounter();

            if (_archiveEntries.Count > 0)
            {
                PanelExtractOverlay.Visible = false;
                FlowLayoutPanelExtract.Visible = true;
                FlowLayoutPanelExtractBottom.Visible = true;
                ButtonExtractAll.Visible = true;
                ButtonExtractSelected.Visible = true;
                ButtonExtractShowFolder.Visible = true;
                ButtonExtractShowFolder.Text = TextVariables.BUTTON_EXTRACT_OPENFOLDERS;
                LayoutExtractRight.RowStyles[0].Height = 28.57F;
                LayoutExtractRight.RowStyles[1].Height = 28.57F;
                LayoutExtractRight.RowStyles[2].Height = 28.57F;
                LayoutExtractRight.RowStyles[3].Height = 14.29F;
                ShowScrollBar(FlowLayoutPanelExtract.Handle, 3, false);
            }
            else
            {
                using (var msg = new MyMessageDialog(TextVariables.MESG_NO_MATCHING_PORTRAITS))
                {
                    msg.StartPosition = FormStartPosition.CenterParent;
                    msg.ShowDialog(this);
                }
            }
        }

        private static bool TryExtractWithNative7Zip(string archivePath, string destDir)
        {
            string exe = SystemControl.FileControl.FindNative7ZipExecutable();
            if (exe == null) return false;

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = exe,
                    Arguments = "x \"" + archivePath + "\" -o\"" + destDir + "\" -y -bd -bso0 -bse0",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                };

                using (var proc = Process.Start(psi))
                {
                    bool exited = proc.WaitForExit(120000);
                    if (!exited)
                    {
                        try { proc.Kill(); } catch { }
                        return false;
                    }
                    return proc.ExitCode == 0;
                }
            }
            catch
            {
                return false;
            }
        }

        private void ExtractArchive(string archivePath, string destDir)
        {
            string ext = Path.GetExtension(archivePath).ToLowerInvariant();
            if (ext == ".7z" && TryExtractWithNative7Zip(archivePath, destDir))
                return;

            using (var archive = ArchiveFactory.Open(archivePath))
            {
                foreach (var entry in archive.Entries.Where(e => !e.IsDirectory))
                    entry.WriteToDirectory(destDir, new ExtractionOptions
                    {
                        ExtractFullPath = true,
                        Overwrite = true
                    });
            }
        }

        private void LoadFolderThumbnails(string folderPath, int depth = 0)
        {
            if (depth > 50) return;

            if (_gameSelected == 't')
            {
                foreach (var file in Directory.GetFiles(folderPath, "*_lg.png"))
                {
                    try
                    {
                        string baseName = Path.GetFileNameWithoutExtension(file);
                        string key = baseName.EndsWith("_lg", StringComparison.OrdinalIgnoreCase)
                            ? baseName.Substring(0, baseName.Length - 3)
                            : baseName;
                        Image img = Image.FromFile(file);
                        if (IsValidPortraitSize(img.Size))
                        {
                            AddArchiveThumbnail(key, img);
                        }
                        img.Dispose();
                    }
                    catch { }
                }

                foreach (var subDir in Directory.GetDirectories(folderPath))
                    LoadFolderThumbnails(subDir, depth + 1);
            }
            else if (_gameSelected == 'l')
            {
                foreach (var file in Directory.GetFiles(folderPath).Where(f => IsImageFile(f)))
                {
                    try
                    {
                        string key = Path.GetFileNameWithoutExtension(file);
                        Image img = Image.FromFile(file);
                        if (IsValidPortraitSize(img.Size))
                        {
                            AddArchiveThumbnail(key, img);
                        }
                        img.Dispose();
                    }
                    catch { }
                }

                foreach (var subDir in Directory.GetDirectories(folderPath))
                    LoadFolderThumbnails(subDir, depth + 1);
            }
            else if (_gameSelected == 'p' || _gameSelected == 'd')
            {
                foreach (var file in Directory.GetFiles(folderPath, "*_lg.png"))
                {
                    try
                    {
                        string baseName = Path.GetFileNameWithoutExtension(file);
                        string key = baseName.EndsWith("_lg", StringComparison.OrdinalIgnoreCase)
                            ? baseName.Substring(0, baseName.Length - 3)
                            : baseName;
                        string dir = Path.GetDirectoryName(file);
                        bool hasAllCompanions;
                        if (_gameSelected == 'd')
                            hasAllCompanions = File.Exists(Path.Combine(dir, key + "_sm.png")) &&
                                               File.Exists(Path.Combine(dir, key + "_si.png")) &&
                                               File.Exists(Path.Combine(dir, key + "_convo.png"));
                        else
                            hasAllCompanions = File.Exists(Path.Combine(dir, key + "_sm.png"));

                        Image img = Image.FromFile(file);
                        if (IsValidPortraitSize(img.Size))
                        {
                            AddArchiveThumbnail(key, img, hasAllCompanions);
                        }
                        img.Dispose();
                    }
                    catch { }
                }

                foreach (var subDir in Directory.GetDirectories(folderPath))
                    LoadFolderThumbnails(subDir, depth + 1);
            }
            else
            {
                bool HasRequiredFiles(string dir)
                {
                    var names = Directory.GetFiles(dir)
                        .Select(Path.GetFileName)
                        .ToHashSet(StringComparer.OrdinalIgnoreCase);
                    return names.Contains("Fulllength.png") &&
                           names.Contains("Medium.png") &&
                           names.Contains("Small.png");
                }

                void TryAddPack(string dir)
                {
                    var imgFiles = Directory.GetFiles(dir).Where(f => IsImageFile(f)).ToList();
                    if (imgFiles.Count == 0) return;
                    string bestFile = imgFiles.FirstOrDefault(f =>
                        Path.GetFileName(f).Equals("Fulllength.png", StringComparison.OrdinalIgnoreCase))
                        ?? imgFiles[0];
                    try
                    {
                        Image img = Image.FromFile(bestFile);
                        if (IsValidPortraitSize(img.Size))
                            AddArchiveThumbnail(dir, img);
                        img.Dispose();
                    }
                    catch { }
                }

                if (HasRequiredFiles(folderPath))
                    TryAddPack(folderPath);

                foreach (var subDir in Directory.GetDirectories(folderPath))
                {
                    if (HasRequiredFiles(subDir))
                    {
                        TryAddPack(subDir);
                    }
                    else
                    {
                        LoadFolderThumbnails(subDir, depth + 1);
                    }
                }
            }
        }

        private void CleanupShellTempDir()
        {
            if (!string.IsNullOrEmpty(_shellTempDir))
            {
                try { Directory.Delete(_shellTempDir, true); } catch { }
                _shellTempDir = null;
            }
        }

        private string GetUniqueFolderPath(string baseDir, string folderName, out bool conflicted)
        {
            string path = Path.Combine(baseDir, folderName);
            if (!Directory.Exists(path))
            {
                conflicted = false;
                return path;
            }
            conflicted = true;
            string timestamp = DateTime.Now.ToString("\\_ssddMM");
            path = Path.Combine(baseDir, folderName + timestamp);
            int counter = 1;
            while (Directory.Exists(path))
            {
                path = Path.Combine(baseDir, folderName + timestamp + "_" + counter);
                counter++;
            }
            return path;
        }

        private bool ExtractTyrannyPortraits(List<string> selectedKeys, string gamePath)
        {
            string maleDir = Path.Combine(gamePath, "Data", "data", "art", "gui", "portraits", "player", "male");
            string femaleDir = Path.Combine(gamePath, "Data", "data", "art", "gui", "portraits", "player", "female");
            Directory.CreateDirectory(maleDir);
            Directory.CreateDirectory(femaleDir);

            int count = 0;
            int conflictCount = 0;
            int sizeInvalidCount = 0;
            string ext = Path.GetExtension(_selectedArchivePath).ToLowerInvariant();

            try
            {
                HashSet<string> keys = selectedKeys == null ? null : new HashSet<string>(selectedKeys);

                if (ext == ".zip")
                {
                    using (ZipArchive archive = ZipFile.OpenRead(_selectedArchivePath))
                    {
                        var entries = archive.Entries.Where(e => !e.FullName.EndsWith("/")).ToList();
                        var lgEntries = entries.Where(e => e.Name.EndsWith("_lg.png", StringComparison.OrdinalIgnoreCase)).ToList();

                        foreach (var lgEntry in lgEntries)
                        {
                            string baseName = Path.GetFileNameWithoutExtension(lgEntry.Name);
                            string key = baseName.EndsWith("_lg", StringComparison.OrdinalIgnoreCase)
                                ? baseName.Substring(0, baseName.Length - 3)
                                : baseName;

                            if (keys != null && !keys.Contains(key))
                                continue;

                            string suffix = File.Exists(Path.Combine(maleDir, lgEntry.Name))
                                ? DateTime.Now.ToString("_ssddMM") : "";
                            if (!string.IsNullOrEmpty(suffix)) conflictCount++;
                            string lgName = key + suffix + "_lg.png";
                            string smName = key + suffix + "_sm.png";

                            var smEntry = entries.FirstOrDefault(e =>
                                e.Name.Equals(key + "_sm.png", StringComparison.OrdinalIgnoreCase));

                            string lgDest = Path.Combine(maleDir, lgName);
                            lgEntry.ExtractToFile(lgDest, overwrite: true);
                            bool hadInvalid = false;
                            ValidatePortraitSize(lgDest, ref hadInvalid);

                            string smDest = null;
                            if (smEntry != null)
                            {
                                smDest = Path.Combine(maleDir, smName);
                                smEntry.ExtractToFile(smDest, overwrite: true);
                                ValidatePortraitSize(smDest, ref hadInvalid);
                            }

                            if (hadInvalid)
                            {
                                try { File.Delete(lgDest); } catch { }
                                if (smDest != null) try { File.Delete(smDest); } catch { }
                                sizeInvalidCount++;
                                continue;
                            }

                            File.Copy(lgDest, Path.Combine(femaleDir, lgName), overwrite: true);
                            if (smDest != null)
                                File.Copy(smDest, Path.Combine(femaleDir, smName), overwrite: true);
                            count++;
                        }
                    }
                }
                else if (ext == ".7z" || ext == ".rar")
                {
                    if (string.IsNullOrEmpty(_shellTempDir) || !Directory.Exists(_shellTempDir))
                    {
                        using (var msg = new MyMessageDialog(TextVariables.MESG_ARCHIVE_CONTENTS_NOT_FOUND))
                        {
                            msg.StartPosition = FormStartPosition.CenterParent;
                            msg.ShowDialog(this);
                        }
                        return false;
                    }

                    var lgFiles = Directory.GetFiles(_shellTempDir, "*_lg.png", SearchOption.AllDirectories);
                    foreach (var lgFile in lgFiles)
                    {
                        string baseName = Path.GetFileNameWithoutExtension(lgFile);
                        string key = baseName.EndsWith("_lg", StringComparison.OrdinalIgnoreCase)
                            ? baseName.Substring(0, baseName.Length - 3)
                            : baseName;

                        if (keys != null && !keys.Contains(key))
                            continue;

                        string suffix = File.Exists(Path.Combine(maleDir, key + "_lg.png"))
                            ? DateTime.Now.ToString("_ssddMM") : "";
                        if (!string.IsNullOrEmpty(suffix)) conflictCount++;
                        string lgName = key + suffix + "_lg.png";
                        string smName = key + suffix + "_sm.png";

                        string dir = Path.GetDirectoryName(lgFile);
                        string smFile = Path.Combine(dir, key + "_sm.png");

                        string lgDest = Path.Combine(maleDir, lgName);
                        File.Copy(lgFile, lgDest, overwrite: true);
                        bool hadInvalid = false;
                        ValidatePortraitSize(lgDest, ref hadInvalid);

                        string smDest = null;
                        if (File.Exists(smFile))
                        {
                            smDest = Path.Combine(maleDir, smName);
                            File.Copy(smFile, smDest, overwrite: true);
                            ValidatePortraitSize(smDest, ref hadInvalid);
                        }

                        if (hadInvalid)
                        {
                            try { File.Delete(lgDest); } catch { }
                            if (smDest != null) try { File.Delete(smDest); } catch { }
                            sizeInvalidCount++;
                            continue;
                        }

                        File.Copy(lgDest, Path.Combine(femaleDir, lgName), overwrite: true);
                        if (smDest != null)
                            File.Copy(smDest, Path.Combine(femaleDir, smName), overwrite: true);
                        count++;
                    }
                }
                else
                {
                    var lgFiles = Directory.GetFiles(_selectedArchivePath, "*_lg.png", SearchOption.AllDirectories);
                    foreach (var lgFile in lgFiles)
                    {
                        string baseName = Path.GetFileNameWithoutExtension(lgFile);
                        string key = baseName.EndsWith("_lg", StringComparison.OrdinalIgnoreCase)
                            ? baseName.Substring(0, baseName.Length - 3)
                            : baseName;

                        if (keys != null && !keys.Contains(key))
                            continue;

                        string suffix = File.Exists(Path.Combine(maleDir, key + "_lg.png"))
                            ? DateTime.Now.ToString("_ssddMM") : "";
                        if (!string.IsNullOrEmpty(suffix)) conflictCount++;
                        string lgName = key + suffix + "_lg.png";
                        string smName = key + suffix + "_sm.png";

                        string dir = Path.GetDirectoryName(lgFile);
                        string smFile = Path.Combine(dir, key + "_sm.png");

                        string lgDest = Path.Combine(maleDir, lgName);
                        File.Copy(lgFile, lgDest, overwrite: true);
                        bool hadInvalid = false;
                        ValidatePortraitSize(lgDest, ref hadInvalid);

                        string smDest = null;
                        if (File.Exists(smFile))
                        {
                            smDest = Path.Combine(maleDir, smName);
                            File.Copy(smFile, smDest, overwrite: true);
                            ValidatePortraitSize(smDest, ref hadInvalid);
                        }

                        if (hadInvalid)
                        {
                            try { File.Delete(lgDest); } catch { }
                            if (smDest != null) try { File.Delete(smDest); } catch { }
                            sizeInvalidCount++;
                            continue;
                        }

                        File.Copy(lgDest, Path.Combine(femaleDir, lgName), overwrite: true);
                        if (smDest != null)
                            File.Copy(smDest, Path.Combine(femaleDir, smName), overwrite: true);
                        count++;
                    }
                }

                string msgText;
                if (conflictCount > 0)
                    msgText = string.Format(TextVariables.MESG_EXTRACT_CONFLICT, count, conflictCount);
                else if (sizeInvalidCount > 0)
                    msgText = string.Format(TextVariables.MESG_EXTRACT_SUCCESS, count) + $"\nSkipped {sizeInvalidCount} set(s) with invalid portrait dimensions.";
                else
                    msgText = string.Format(TextVariables.MESG_EXTRACT_SUCCESS, count);
                using (var msg = new MyMessageDialog(msgText))
                {
                    msg.StartPosition = FormStartPosition.CenterParent;
                    msg.ShowDialog(this);
                }
                return count > 0;
            }
            catch (Exception ex)
            {
                using (var msg = new MyMessageDialog(string.Format(TextVariables.MESG_EXTRACTION_FAILED, ex.Message)))
                {
                    msg.StartPosition = FormStartPosition.CenterParent;
                    msg.ShowDialog(this);
                }
                return false;
            }
        }

        private bool ExtractWastelandPortraits(List<string> selectedKeys, string gamePath)
        {
            string outDir = Path.Combine(gamePath, "Custom Portraits");
            Directory.CreateDirectory(outDir);

            int count = 0;
            int conflictCount = 0;
            int sizeInvalidCount = 0;
            string ext = Path.GetExtension(_selectedArchivePath).ToLowerInvariant();

            try
            {
                HashSet<string> keys = selectedKeys == null ? null : new HashSet<string>(selectedKeys);

                if (ext == ".zip")
                {
                    using (ZipArchive archive = ZipFile.OpenRead(_selectedArchivePath))
                    {
                        var imgEntries = archive.Entries
                            .Where(e => !e.FullName.EndsWith("/") && IsImageFile(e.Name))
                            .ToList();

                        foreach (var entry in imgEntries)
                        {
                            string key = Path.GetFileNameWithoutExtension(entry.Name);

                            if (keys != null && !keys.Contains(key))
                                continue;

                            string destFile = Path.Combine(outDir, key + ".png");
                            string suffix = File.Exists(destFile)
                                ? DateTime.Now.ToString("_ssddMM") : "";
                            if (!string.IsNullOrEmpty(suffix)) conflictCount++;

                            string finalName = key + suffix + ".png";
                            string finalPath = Path.Combine(outDir, finalName);
                            if (Path.GetExtension(entry.Name).Equals(".png", StringComparison.OrdinalIgnoreCase))
                            {
                                entry.ExtractToFile(finalPath, overwrite: true);
                            }
                            else
                            {
                                using (Image img = LoadImageFromBytes(ReadEntryBytes(entry)))
                                    img.Save(finalPath, ImageFormat.Png);
                            }
                            bool hadInvalid = false;
                            ValidatePortraitSize(finalPath, ref hadInvalid);
                            if (hadInvalid)
                            {
                                sizeInvalidCount++;
                                continue;
                            }
                            count++;
                        }
                    }
                }
                else if (ext == ".7z" || ext == ".rar")
                {
                    if (string.IsNullOrEmpty(_shellTempDir) || !Directory.Exists(_shellTempDir))
                    {
                        using (var msg = new MyMessageDialog(TextVariables.MESG_ARCHIVE_CONTENTS_NOT_FOUND))
                        {
                            msg.StartPosition = FormStartPosition.CenterParent;
                            msg.ShowDialog(this);
                        }
                        return false;
                    }

                    var imgFiles = Directory.GetFiles(_shellTempDir, "*", SearchOption.AllDirectories)
                        .Where(IsImageFile).ToList();
                    foreach (var file in imgFiles)
                    {
                        string key = Path.GetFileNameWithoutExtension(file);

                        if (keys != null && !keys.Contains(key))
                            continue;

                        string destFile = Path.Combine(outDir, key + ".png");
                        string suffix = File.Exists(destFile)
                            ? DateTime.Now.ToString("_ssddMM") : "";
                        if (!string.IsNullOrEmpty(suffix)) conflictCount++;

                        string finalName = key + suffix + ".png";
                        string finalPath = Path.Combine(outDir, finalName);
                        CopyOrConvertToPng(file, finalPath);
                        bool hadInvalid = false;
                        ValidatePortraitSize(finalPath, ref hadInvalid);
                        if (hadInvalid)
                        {
                            sizeInvalidCount++;
                            continue;
                        }
                        count++;
                    }
                }
                else
                {
                    var imgFiles = Directory.GetFiles(_selectedArchivePath, "*", SearchOption.AllDirectories)
                        .Where(IsImageFile).ToList();
                    foreach (var file in imgFiles)
                    {
                        string key = Path.GetFileNameWithoutExtension(file);

                        if (keys != null && !keys.Contains(key))
                            continue;

                        string destFile = Path.Combine(outDir, key + ".png");
                        string suffix = File.Exists(destFile)
                            ? DateTime.Now.ToString("_ssddMM") : "";
                        if (!string.IsNullOrEmpty(suffix)) conflictCount++;

                        string finalName = key + suffix + ".png";
                        string finalPath = Path.Combine(outDir, finalName);
                        CopyOrConvertToPng(file, finalPath);
                        bool hadInvalid = false;
                        ValidatePortraitSize(finalPath, ref hadInvalid);
                        if (hadInvalid)
                        {
                            sizeInvalidCount++;
                            continue;
                        }
                        count++;
                    }
                }

                string msgText;
                if (conflictCount > 0)
                    msgText = string.Format(TextVariables.MESG_EXTRACT_CONFLICT, count, conflictCount);
                else if (sizeInvalidCount > 0)
                    msgText = string.Format(TextVariables.MESG_EXTRACT_SUCCESS, count) + $"\nSkipped {sizeInvalidCount} file(s) with invalid portrait dimensions.";
                else
                    msgText = string.Format(TextVariables.MESG_EXTRACT_SUCCESS, count);
                using (var msg = new MyMessageDialog(msgText))
                {
                    msg.StartPosition = FormStartPosition.CenterParent;
                    msg.ShowDialog(this);
                }
                return count > 0;
            }
            catch (Exception ex)
            {
                using (var msg = new MyMessageDialog(string.Format(TextVariables.MESG_EXTRACTION_FAILED, ex.Message)))
                {
                    msg.StartPosition = FormStartPosition.CenterParent;
                    msg.ShowDialog(this);
                }
                return false;
            }
        }

        private bool ExtractObsidianPortraits(List<string> selectedKeys, string gamePath, string dataSubPath, string[] sizeSuffixes)
        {
            string maleDir = Path.Combine(gamePath, dataSubPath, "male");
            string femaleDir = Path.Combine(gamePath, dataSubPath, "female");
            Directory.CreateDirectory(maleDir);
            Directory.CreateDirectory(femaleDir);

            int count = 0;
            int conflictCount = 0;
            int partialCount = 0;
            int sizeInvalidCount = 0;
            string ext = Path.GetExtension(_selectedArchivePath).ToLowerInvariant();

            try
            {
                HashSet<string> keys = selectedKeys == null ? null : new HashSet<string>(selectedKeys);

                if (ext == ".zip")
                {
                    using (ZipArchive archive = ZipFile.OpenRead(_selectedArchivePath))
                    {
                        var lgEntries = archive.Entries
                            .Where(e => e.Name.EndsWith("_lg.png", StringComparison.OrdinalIgnoreCase)).ToList();

                        foreach (var lgEntry in lgEntries)
                        {
                            string baseName = Path.GetFileNameWithoutExtension(lgEntry.Name);
                            string key = baseName.EndsWith("_lg", StringComparison.OrdinalIgnoreCase)
                                ? baseName.Substring(0, baseName.Length - 3)
                                : baseName;

                            if (keys != null && !keys.Contains(key))
                                continue;

                            string suffix = File.Exists(Path.Combine(maleDir, key + "_lg.png"))
                                ? DateTime.Now.ToString("_ssddMM") : "";
                            if (!string.IsNullOrEmpty(suffix)) conflictCount++;

                            bool wroteAny = false;
                            int foundCount = 0;
                            bool hadInvalid = false;
                            var writtenFiles = new List<string>();
                            foreach (var sz in sizeSuffixes)
                            {
                                var entry = archive.Entries.FirstOrDefault(e =>
                                    e.Name.Equals(key + "_" + sz + ".png", StringComparison.OrdinalIgnoreCase) &&
                                    !e.FullName.EndsWith("/"));
                                if (entry == null) continue;

                                string finalName = key + suffix + "_" + sz + ".png";
                                string malePath = Path.Combine(maleDir, finalName);
                                entry.ExtractToFile(malePath, overwrite: true);
                                ValidatePortraitSize(malePath, ref hadInvalid);
                                writtenFiles.Add(malePath);
                                wroteAny = true;
                                foundCount++;
                            }

                            if (hadInvalid)
                            {
                                foreach (var f in writtenFiles)
                                    try { File.Delete(f); } catch { }
                                sizeInvalidCount++;
                                continue;
                            }

                            foreach (var maleFile in writtenFiles)
                            {
                                string femalePath = Path.Combine(femaleDir, Path.GetFileName(maleFile));
                                File.Copy(maleFile, femalePath, overwrite: true);
                            }

                            if (wroteAny)
                            {
                                count++;
                                if (foundCount < sizeSuffixes.Length) partialCount++;
                            }
                        }
                    }
                }
                else if (ext == ".7z" || ext == ".rar")
                {
                    if (string.IsNullOrEmpty(_shellTempDir) || !Directory.Exists(_shellTempDir))
                    {
                        using (var msg = new MyMessageDialog(TextVariables.MESG_ARCHIVE_CONTENTS_NOT_FOUND))
                        {
                            msg.StartPosition = FormStartPosition.CenterParent;
                            msg.ShowDialog(this);
                        }
                        return false;
                    }

                    var lgFiles = Directory.GetFiles(_shellTempDir, "*_lg.png", SearchOption.AllDirectories);
                    foreach (var lgFile in lgFiles)
                    {
                        string baseName = Path.GetFileNameWithoutExtension(lgFile);
                        string key = baseName.EndsWith("_lg", StringComparison.OrdinalIgnoreCase)
                            ? baseName.Substring(0, baseName.Length - 3)
                            : baseName;

                        if (keys != null && !keys.Contains(key))
                            continue;

                        string suffix = File.Exists(Path.Combine(maleDir, key + "_lg.png"))
                            ? DateTime.Now.ToString("_ssddMM") : "";
                        if (!string.IsNullOrEmpty(suffix)) conflictCount++;

                        string dir = Path.GetDirectoryName(lgFile);
                        bool wroteAny = false;
                        int foundCount = 0;
                        bool hadInvalid = false;
                        var writtenFiles = new List<string>();
                        foreach (var sz in sizeSuffixes)
                        {
                            string srcFile = Path.Combine(dir, key + "_" + sz + ".png");
                            if (!File.Exists(srcFile)) continue;

                            string finalName = key + suffix + "_" + sz + ".png";
                            string malePath = Path.Combine(maleDir, finalName);
                            File.Copy(srcFile, malePath, overwrite: true);
                            ValidatePortraitSize(malePath, ref hadInvalid);
                            writtenFiles.Add(malePath);
                            wroteAny = true;
                            foundCount++;
                        }

                        if (hadInvalid)
                        {
                            foreach (var f in writtenFiles)
                                try { File.Delete(f); } catch { }
                            sizeInvalidCount++;
                            continue;
                        }

                        foreach (var maleFile in writtenFiles)
                        {
                            string femalePath = Path.Combine(femaleDir, Path.GetFileName(maleFile));
                            File.Copy(maleFile, femalePath, overwrite: true);
                        }

                        if (wroteAny)
                        {
                            count++;
                            if (foundCount < sizeSuffixes.Length) partialCount++;
                        }
                    }
                }
                else
                {
                    var lgFiles = Directory.GetFiles(_selectedArchivePath, "*_lg.png", SearchOption.AllDirectories);
                    foreach (var lgFile in lgFiles)
                    {
                        string baseName = Path.GetFileNameWithoutExtension(lgFile);
                        string key = baseName.EndsWith("_lg", StringComparison.OrdinalIgnoreCase)
                            ? baseName.Substring(0, baseName.Length - 3)
                            : baseName;

                        if (keys != null && !keys.Contains(key))
                            continue;

                        string suffix = File.Exists(Path.Combine(maleDir, key + "_lg.png"))
                            ? DateTime.Now.ToString("_ssddMM") : "";
                        if (!string.IsNullOrEmpty(suffix)) conflictCount++;

                        string dir = Path.GetDirectoryName(lgFile);
                        bool wroteAny = false;
                        int foundCount = 0;
                        bool hadInvalid = false;
                        var writtenFiles = new List<string>();
                        foreach (var sz in sizeSuffixes)
                        {
                            string srcFile = Path.Combine(dir, key + "_" + sz + ".png");
                            if (!File.Exists(srcFile)) continue;

                            string finalName = key + suffix + "_" + sz + ".png";
                            string malePath = Path.Combine(maleDir, finalName);
                            File.Copy(srcFile, malePath, overwrite: true);
                            ValidatePortraitSize(malePath, ref hadInvalid);
                            writtenFiles.Add(malePath);
                            wroteAny = true;
                            foundCount++;
                        }

                        if (hadInvalid)
                        {
                            foreach (var f in writtenFiles)
                                try { File.Delete(f); } catch { }
                            sizeInvalidCount++;
                            continue;
                        }

                        foreach (var maleFile in writtenFiles)
                        {
                            string femalePath = Path.Combine(femaleDir, Path.GetFileName(maleFile));
                            File.Copy(maleFile, femalePath, overwrite: true);
                        }

                        if (wroteAny)
                        {
                            count++;
                            if (foundCount < sizeSuffixes.Length) partialCount++;
                        }
                    }
                }

                string msgText;
                if (conflictCount > 0)
                    msgText = string.Format(TextVariables.MESG_EXTRACT_CONFLICT, count, conflictCount);
                else if (sizeInvalidCount > 0)
                    msgText = string.Format(TextVariables.MESG_EXTRACT_SUCCESS, count) + $"\nSkipped {sizeInvalidCount} set(s) with invalid portrait dimensions.";
                else if (partialCount > 0)
                    msgText = string.Format(TextVariables.MESG_EXTRACT_PARTIAL, count, partialCount);
                else
                    msgText = string.Format(TextVariables.MESG_EXTRACT_SUCCESS, count);
                using (var msg = new MyMessageDialog(msgText))
                {
                    msg.StartPosition = FormStartPosition.CenterParent;
                    msg.ShowDialog(this);
                }
                return count > 0;
            }
            catch (Exception ex)
            {
                using (var msg = new MyMessageDialog(string.Format(TextVariables.MESG_EXTRACTION_FAILED, ex.Message)))
                {
                    msg.StartPosition = FormStartPosition.CenterParent;
                    msg.ShowDialog(this);
                }
                return false;
            }
        }

        private bool ExtractPortraitsFromArchive(List<string> selectedKeys)
        {
            if (string.IsNullOrEmpty(_selectedArchivePath) || _archiveEntries == null)
                return false;

            string portraitsDir = CoreSettings.Default.GamePath;
            if (string.IsNullOrEmpty(portraitsDir) || portraitsDir == "0")
            {
                using (var msg = new MyMessageDialog(TextVariables.MESG_GAME_PATH_NOT_SET_EXTRACT))
                {
                    msg.StartPosition = FormStartPosition.CenterParent;
                    msg.ShowDialog(this);
                }
                return false;
            }

            if (_gameSelected == 't')
            {
                bool result = ExtractTyrannyPortraits(selectedKeys, portraitsDir);
                CleanupShellTempDir();
                return result;
            }

            if (_gameSelected == 'l')
            {
                bool result = ExtractWastelandPortraits(selectedKeys, portraitsDir);
                CleanupShellTempDir();
                return result;
            }

            if (_gameSelected == 'p')
            {
                bool result = ExtractObsidianPortraits(selectedKeys, portraitsDir,
                    @"PillarsOfEternity_Data\data\art\gui\portraits\player", new[] { "lg", "sm" });
                CleanupShellTempDir();
                return result;
            }

            if (_gameSelected == 'd')
            {
                bool result = ExtractObsidianPortraits(selectedKeys, portraitsDir,
                    @"PillarsOfEternityII_Data\gui\portraits\player", new[] { "lg", "sm", "si", "convo" });
                CleanupShellTempDir();
                return result;
            }

            string extractDir = Path.Combine(portraitsDir, "Portraits");
            Directory.CreateDirectory(extractDir);

            int count = 0;
            int conflictCount = 0;
            int skippedCount = 0;
            int sizeInvalidCount = 0;
            string ext = Path.GetExtension(_selectedArchivePath).ToLowerInvariant();

            try
            {
                if (ext == ".zip")
                {
                    using (ZipArchive archive = ZipFile.OpenRead(_selectedArchivePath))
                    {
                        var folders = archive.Entries
                            .Where(e => !e.FullName.EndsWith("/"))
                            .GroupBy(e => Path.GetDirectoryName(e.FullName).Replace("\\", "/"))
                            .ToList();

                        foreach (var folder in folders)
                        {
                            string rawKey = string.IsNullOrEmpty(folder.Key)
                                ? Path.GetFileNameWithoutExtension(_selectedArchivePath) + "_flat"
                                : folder.Key;
                            string folderName = Path.GetFileName(rawKey);
                            if (selectedKeys != null && !selectedKeys.Contains(rawKey))
                                continue;

                            // Completeness is checked before creating the target folder so an incomplete
                            // set (missing one of the three Owlcat sizes) doesn't leave an empty folder
                            // behind - matching the .7z/.rar path, which also checks before creating.
                            var fileNames = folder
                                .Select(e => Path.GetFileName(e.Name))
                                .Where(n => !string.IsNullOrEmpty(n))
                                .ToHashSet(StringComparer.OrdinalIgnoreCase);
                            if (!fileNames.Contains("Fulllength.png") ||
                                !fileNames.Contains("Medium.png") ||
                                !fileNames.Contains("Small.png"))
                            {
                                skippedCount++;
                                continue;
                            }

                            string targetFolder = GetUniqueFolderPath(extractDir, folderName, out bool conflicted);
                            Directory.CreateDirectory(targetFolder);
                            if (conflicted) conflictCount++;

                            bool hadInvalid = false;
                            foreach (var entry in folder.Where(e => !string.IsNullOrEmpty(Path.GetFileName(e.Name)) && IsImageFile(e.Name)))
                            {
                                string fileName = Path.GetFileName(entry.Name);
                                string destPath = Path.Combine(targetFolder, fileName);
                                entry.ExtractToFile(destPath, overwrite: true);
                                ValidatePortraitSize(destPath, ref hadInvalid);
                            }
                            if (hadInvalid)
                            {
                                try { Directory.Delete(targetFolder, true); } catch { }
                                sizeInvalidCount++;
                                continue;
                            }
                            count++;
                        }
                    }
                }
                else if (ext == ".7z" || ext == ".rar")
                {
                    if (string.IsNullOrEmpty(_shellTempDir) || !Directory.Exists(_shellTempDir))
                    {
                        using (var msg = new MyMessageDialog(TextVariables.MESG_ARCHIVE_CONTENTS_NOT_FOUND))
                        {
                            msg.StartPosition = FormStartPosition.CenterParent;
                            msg.ShowDialog(this);
                        }
                        return false;
                    }

                    void RecursiveExtractOwlcatDir(string dir)
                    {
                        var fileNames = Directory.GetFiles(dir)
                            .Select(Path.GetFileName)
                            .ToHashSet(StringComparer.OrdinalIgnoreCase);
                        bool hasAllFiles = fileNames.Contains("Fulllength.png") &&
                                           fileNames.Contains("Medium.png") &&
                                           fileNames.Contains("Small.png");

                        if (hasAllFiles)
                        {
                            string folderName = Path.GetFileName(dir);
                            if (selectedKeys == null || selectedKeys.Contains(dir))
                            {
                                string targetFolder = GetUniqueFolderPath(extractDir, folderName, out bool conflicted);
                                Directory.CreateDirectory(targetFolder);
                                if (conflicted) conflictCount++;

                                bool hadInvalid = false;
                                foreach (var file in Directory.GetFiles(dir))
                                {
                                    string destPath = Path.Combine(targetFolder, Path.GetFileName(file));
                                    File.Copy(file, destPath, overwrite: true);
                                    ValidatePortraitSize(destPath, ref hadInvalid);
                                }
                                if (hadInvalid)
                                {
                                    try { Directory.Delete(targetFolder, true); } catch { }
                                    sizeInvalidCount++;
                                    return;
                                }
                                count++;
                            }
                            return;
                        }

                        foreach (var subDir in Directory.GetDirectories(dir))
                            RecursiveExtractOwlcatDir(subDir);
                    }

                    RecursiveExtractOwlcatDir(_shellTempDir);
                }
                else
                {
                    void RecursiveExtractFolder(string folder)
                    {
                        bool hasRequired;
                        try
                        {
                            var files = Directory.GetFiles(folder).Select(Path.GetFileName).ToHashSet(StringComparer.OrdinalIgnoreCase);
                            hasRequired = files.Contains("Fulllength.png") &&
                                          files.Contains("Medium.png") &&
                                          files.Contains("Small.png");
                        }
                        catch
                        {
                            hasRequired = false;
                        }

                        if (hasRequired)
                        {
                            if (selectedKeys != null && !selectedKeys.Contains(folder))
                                return;

                            string folderName = Path.GetFileName(folder);
                            string targetFolder = GetUniqueFolderPath(extractDir, folderName, out bool conflicted);
                            Directory.CreateDirectory(targetFolder);
                            if (conflicted) conflictCount++;

                            bool hadInvalid = false;
                            foreach (var file in Directory.GetFiles(folder).Where(f => IsImageFile(f)))
                            {
                                string destPath = Path.Combine(targetFolder, Path.GetFileName(file));
                                File.Copy(file, destPath, overwrite: true);
                                ValidatePortraitSize(destPath, ref hadInvalid);
                            }
                            if (hadInvalid)
                            {
                                try { Directory.Delete(targetFolder, true); } catch { }
                                sizeInvalidCount++;
                                return;
                            }
                            count++;
                            return;
                        }

                        foreach (var subDir in Directory.GetDirectories(folder))
                            RecursiveExtractFolder(subDir);
                    }

                    RecursiveExtractFolder(_selectedArchivePath);
                }

                string conflictMsg = conflictCount > 0
                    ? string.Format(TextVariables.MESG_EXTRACT_CONFLICT, count, conflictCount)
                    : string.Format(TextVariables.MESG_EXTRACT_SUCCESS, count);
                string msgText = conflictMsg;
                if (skippedCount > 0)
                    msgText += $"\nSkipped {skippedCount} incomplete set(s) (missing Fulllength.png, Medium.png, or Small.png).";
                if (sizeInvalidCount > 0)
                    msgText += $"\nSkipped {sizeInvalidCount} set(s) with invalid portrait dimensions.";
                using (var msg = new MyMessageDialog(msgText))
                {
                    msg.StartPosition = FormStartPosition.CenterParent;
                    msg.ShowDialog(this);
                }
                return count > 0;
            }
            catch (Exception ex)
            {
                using (var msg = new MyMessageDialog(string.Format(TextVariables.MESG_EXTRACTION_FAILED, ex.Message)))
                {
                    msg.StartPosition = FormStartPosition.CenterParent;
                    msg.ShowDialog(this);
                }
                return false;
            }
            finally
            {
                CleanupShellTempDir();
            }
        }

        private void DrawGroupBorder(Control group, PaintEventArgs e, Label label)
        {
            if (group == null) return;
            Color col = Color.White;
            try { col = GameTypes[_gameSelected].ForeColor; } catch { if (label != null) col = label.ForeColor; }
            using (var pen = new Pen(col))
            {
                int w = group.ClientSize.Width;
                int h = group.ClientSize.Height;
                e.Graphics.DrawLine(pen, 0, 0, 0, h - 1);
                e.Graphics.DrawLine(pen, w - 1, 0, w - 1, h - 1);
                e.Graphics.DrawLine(pen, 0, h - 1, w - 1, h - 1);

                if (label != null && label.Visible)
                {
                    Point join = group.PointToClient(label.PointToScreen(new Point(0, label.Height)));
                    if (join.Y == 0)
                    {
                        e.Graphics.DrawLine(pen, 0, 0, join.X, 0);
                        e.Graphics.DrawLine(pen, join.X + label.Width - 1, 0, w - 1, 0);
                        return;
                    }
                }
                e.Graphics.DrawLine(pen, 0, 0, w - 1, 0);
            }
        }

        private void LoadImageIntoPortraitBox(PictureBox pic, Image img, PortraitGroupSelection group)
        {
            StoreOriginalImage(pic, img);
            if (group == _activeKingPortraitGroup)
            {
                FitImageToPanel(pic);
                MarkGroupInitialized(pic);
            }
            else
            {

                if (pic.Image == null)
                    pic.Image = img;

                if (pic.Name == "PicKingLrg") _groupLrgInitialized = false;
                else if (pic.Name == "PicKingMed") _groupMedInitialized = false;
                else if (pic.Name == "PicKingSml") _groupSmlInitialized = false;
                else if (pic.Name == "PicKingSml2") _groupSml2Initialized = false;
            }
        }

        private void LoadGalleryImageIntoCreatePage(string folderPath)
        {
            if (_gameSelected == 'd')
            {
                LoadDeadfireGalleryIntoCreatePage(folderPath);
                return;
            }

            if (_gameSelected == 't')
            {
                LoadTyrannyGalleryIntoCreatePage(folderPath, fromBackup: false);
                return;
            }

            if (_gameSelected == 'p')
            {
                LoadPillarsGalleryIntoCreatePage(folderPath, fromBackup: false);
                return;
            }

            string bestFile = FindBestGalleryImage(folderPath);
            if (bestFile == null) return;

            try
            {
                using (Image fileImg = Image.FromFile(bestFile))
                {
                    Bitmap copy = ImageControl.Direct.Resize(fileImg, fileImg.Width, fileImg.Height);

                    LoadImageIntoPortraitBox(PicKingLrg, new Bitmap(copy), PortraitGroupSelection.Large);

                    if (GameTypes.TryGetValue(_gameSelected, out var gt) &&
                        HasPortraitSpecific(gt, "MEDIUM_WIDTH") &&
                        HasPortraitSpecific(gt, "MEDIUM_HEIGHT"))
                    {
                        LoadImageIntoPortraitBox(PicKingMed, new Bitmap(copy), PortraitGroupSelection.Medium);
                    }

                    LoadImageIntoPortraitBox(PicKingSml, new Bitmap(copy), PortraitGroupSelection.Small);
                    LoadImageIntoPortraitBox(PicKingSml2, new Bitmap(copy), PortraitGroupSelection.Sml2);

                    copy.Dispose();
                }
            }
            catch (Exception ex)
            {
                using (var dlg = new forms.MyMessageDialog(string.Format(TextVariables.MESG_IMAGE_LOAD_FAILED, ex.Message)))
                {
                    dlg.StartPosition = FormStartPosition.CenterParent;
                    dlg.ShowDialog(this);
                }
            }
        }

        private void LoadDeadfireGalleryIntoCreatePage(string folderPath, bool fromBackup = false)
        {
            string dir = Path.GetDirectoryName(folderPath);
            string prefix = Path.GetFileName(folderPath);
            string suffix = fromBackup ? ".png.backup" : ".png";

            try
            {
                string lgPath = Path.Combine(dir, prefix + "_lg" + suffix);
                if (!fromBackup && !File.Exists(lgPath))
                {
                    string fallback = FindBestGalleryImage(folderPath);
                    if (fallback != null) lgPath = fallback;
                }
                if (File.Exists(lgPath))
                {
                    using (Image lgImg = Image.FromFile(lgPath))
                    {
                        Bitmap lgCopy = ImageControl.Direct.Resize(lgImg, lgImg.Width, lgImg.Height);
                        LoadImageIntoPortraitBox(PicKingLrg, lgCopy, PortraitGroupSelection.Large);
                    }
                }

                string convoPath = Path.Combine(dir, prefix + "_convo" + suffix);
                if (!File.Exists(convoPath)) convoPath = lgPath;
                if (File.Exists(convoPath))
                {
                    using (Image convoImg = Image.FromFile(convoPath))
                    {
                        Bitmap convoCopy = ImageControl.Direct.Resize(convoImg, convoImg.Width, convoImg.Height);
                        LoadImageIntoPortraitBox(PicKingMed, convoCopy, PortraitGroupSelection.Medium);
                    }
                }

                string smPath = Path.Combine(dir, prefix + "_sm" + suffix);
                if (!File.Exists(smPath)) smPath = lgPath;
                if (File.Exists(smPath))
                {
                    using (Image smImg = Image.FromFile(smPath))
                    {
                        Bitmap smCopy = ImageControl.Direct.Resize(smImg, smImg.Width, smImg.Height);
                        LoadImageIntoPortraitBox(PicKingSml, smCopy, PortraitGroupSelection.Small);
                    }
                }

                string siPath = Path.Combine(dir, prefix + "_si" + suffix);
                if (!File.Exists(siPath)) siPath = File.Exists(smPath) ? smPath : lgPath;
                if (File.Exists(siPath))
                {
                    using (Image siImg = Image.FromFile(siPath))
                    {
                        Bitmap siCopy = ImageControl.Direct.Resize(siImg, siImg.Width, siImg.Height);
                        LoadImageIntoPortraitBox(PicKingSml2, siCopy, PortraitGroupSelection.Sml2);
                    }
                }
            }
            catch (Exception ex)
            {
                using (var dlg = new forms.MyMessageDialog(string.Format(TextVariables.MESG_IMAGE_LOAD_FAILED, ex.Message)))
                {
                    dlg.StartPosition = FormStartPosition.CenterParent;
                    dlg.ShowDialog(this);
                }
            }
        }

        private string GetNonPlayerPortraitsRoot(string basePath)
        {
            if (_gameSelected == 'p')
                return Path.Combine(basePath, "PillarsOfEternity_Data", "data", "art", "gui", "portraits");
            if (_gameSelected == 'd')
                return Path.Combine(basePath, "PillarsOfEternityII_Data", "gui", "portraits");
            if (_gameSelected == 't')
                return Path.Combine(basePath, "Data", "data", "art", "gui", "portraits");
            return null;
        }

        private string GetCustomNpcPortraitsDir(string basePath)
        {
            if (_gameSelected == 'r') return null;
            return Path.Combine(basePath, "Portraits - Npc");
        }

        /// <summary>
        /// Mirrors the folder/file naming scheme <see cref="ButtonKingAction_Create_Click"/> uses for a
        /// brand-new portrait, so a custom name can be rejected up front instead of silently colliding.
        /// Kingmaker/WotR/Rogue Trader (and Custom NPC mode) get a dedicated folder per portrait; Obsidian
        /// games and Wasteland 3 use the name as a shared file-name prefix instead.
        /// </summary>
        private bool IsCustomPortraitNameTaken(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return false;

            string basePath = CoreSettings.Default.GamePath;
            if (string.IsNullOrWhiteSpace(basePath) || !Directory.Exists(basePath)) return false;

            bool isObsidian = _gameSelected == 'p' || _gameSelected == 'd' || _gameSelected == 't';
            bool isWasteland = _gameSelected == 'l';

            try
            {
                if (_isCustomNpcMode)
                {
                    string customNpcDir = GetCustomNpcPortraitsDir(basePath);
                    if (string.IsNullOrEmpty(customNpcDir)) return false;
                    return Directory.Exists(Path.Combine(customNpcDir, name));
                }

                if (isObsidian || isWasteland)
                {
                    string outDir;
                    if (isWasteland)
                        outDir = Path.Combine(basePath, "Custom Portraits");
                    else if (_gameSelected == 'p')
                        outDir = Path.Combine(basePath, "PillarsOfEternity_Data", "data", "art", "gui", "portraits", "player", "male");
                    else if (_gameSelected == 'd')
                        outDir = Path.Combine(basePath, "PillarsOfEternityII_Data", "gui", "portraits", "player", "male");
                    else
                        outDir = Path.Combine(basePath, "Data", "data", "art", "gui", "portraits", "player", "male");

                    if (!Directory.Exists(outDir)) return false;
                    return Directory.GetFiles(outDir, name + ".*").Length > 0
                        || Directory.GetFiles(outDir, name + "_*").Length > 0;
                }

                string portraitsRoot = basePath;
                string last = new DirectoryInfo(basePath).Name;
                if (!last.Equals("Portraits", StringComparison.OrdinalIgnoreCase))
                    portraitsRoot = Path.Combine(basePath, "Portraits");

                return Directory.Exists(Path.Combine(portraitsRoot, name));
            }
            catch
            {
                return false;
            }
        }

        private List<string> GetCharactersPortraitsRoots(string basePath)
        {
            var roots = new List<string>();
            if (_gameSelected == 'k')
            {
                roots.Add(Path.Combine(basePath, "Portraits - All Additions"));
                roots.Add(Path.Combine(basePath, "Portraits - Npc"));
            }
            else if (_gameSelected == 'w')
            {
                roots.Add(Path.Combine(basePath, "Portraits - Npc"));
                roots.Add(Path.Combine(basePath, "Portraits - Army"));
                roots.Add(Path.Combine(basePath, "Portraits - Tactical"));
            }
            return roots;
        }

        private bool BackupNonPlayerPortraitSet(string entryPath)
        {
            string dir = Path.GetDirectoryName(entryPath);
            string prefix = Path.GetFileName(entryPath);
            string[] suffixes = { "_lg", "_sm", "_si", "_convo" };
            bool hadExistingBackup = suffixes.Any(suf => File.Exists(Path.Combine(dir, prefix + suf + ".png.backup")));
            foreach (string suf in suffixes)
            {
                string srcPath = Path.Combine(dir, prefix + suf + ".png");
                string backupPath = srcPath + ".backup";
                if (File.Exists(srcPath) && !File.Exists(backupPath))
                {
                    try { File.Copy(srcPath, backupPath, overwrite: false); }
                    catch { }
                }
            }
            return hadExistingBackup;
        }

        private string FindBestNonPlayerBackupImage(string entryPath)
        {
            string dir = Path.GetDirectoryName(entryPath);
            string prefix = Path.GetFileName(entryPath);
            string[] priority = { "_lg", "_sm", "_si", "_convo" };
            foreach (string suf in priority)
            {
                string path = Path.Combine(dir, prefix + suf + ".png.backup");
                if (File.Exists(path)) return path;
            }
            return null;
        }

        private void LoadTyrannyGalleryIntoCreatePage(string folderPath, bool fromBackup)
        {
            string dir = Path.GetDirectoryName(folderPath);
            string prefix = Path.GetFileName(folderPath);
            string suffix = fromBackup ? ".png.backup" : ".png";

            try
            {
                string lgPath = Path.Combine(dir, prefix + "_lg" + suffix);
                if (File.Exists(lgPath))
                {
                    using (Image lgImg = Image.FromFile(lgPath))
                    {
                        Bitmap lgCopy = ImageControl.Direct.Resize(lgImg, lgImg.Width, lgImg.Height);
                        LoadImageIntoPortraitBox(PicKingLrg, lgCopy, PortraitGroupSelection.Large);
                    }
                }

                string smPath = Path.Combine(dir, prefix + "_sm" + suffix);
                if (!File.Exists(smPath)) smPath = lgPath;
                if (File.Exists(smPath))
                {
                    using (Image smImg = Image.FromFile(smPath))
                    {
                        Bitmap smCopy = ImageControl.Direct.Resize(smImg, smImg.Width, smImg.Height);
                        LoadImageIntoPortraitBox(PicKingSml, new Bitmap(smCopy), PortraitGroupSelection.Small);
                        LoadImageIntoPortraitBox(PicKingSml2, smCopy, PortraitGroupSelection.Sml2);
                    }
                }
            }
            catch (Exception ex)
            {
                using (var dlg = new forms.MyMessageDialog(string.Format(TextVariables.MESG_IMAGE_LOAD_FAILED, ex.Message)))
                {
                    dlg.StartPosition = FormStartPosition.CenterParent;
                    dlg.ShowDialog(this);
                }
            }
        }

        private void LoadPillarsGalleryIntoCreatePage(string folderPath, bool fromBackup)
        {
            string dir = Path.GetDirectoryName(folderPath);
            string prefix = Path.GetFileName(folderPath);
            string suffix = fromBackup ? ".png.backup" : ".png";

            try
            {
                string lgPath = Path.Combine(dir, prefix + "_lg" + suffix);
                if (File.Exists(lgPath))
                {
                    using (Image lgImg = Image.FromFile(lgPath))
                    {
                        Bitmap lgCopy = ImageControl.Direct.Resize(lgImg, lgImg.Width, lgImg.Height);
                        LoadImageIntoPortraitBox(PicKingLrg, lgCopy, PortraitGroupSelection.Large);
                    }
                }

                string smPath = Path.Combine(dir, prefix + "_sm" + suffix);
                if (!File.Exists(smPath)) smPath = lgPath;
                if (File.Exists(smPath))
                {
                    using (Image smImg = Image.FromFile(smPath))
                    {
                        Bitmap smCopy = ImageControl.Direct.Resize(smImg, smImg.Width, smImg.Height);
                        LoadImageIntoPortraitBox(PicKingSml, new Bitmap(smCopy), PortraitGroupSelection.Small);
                        LoadImageIntoPortraitBox(PicKingSml2, smCopy, PortraitGroupSelection.Sml2);
                    }
                }
            }
            catch (Exception ex)
            {
                using (var dlg = new forms.MyMessageDialog(string.Format(TextVariables.MESG_IMAGE_LOAD_FAILED, ex.Message)))
                {
                    dlg.StartPosition = FormStartPosition.CenterParent;
                    dlg.ShowDialog(this);
                }
            }
        }

        private void LoadNonPlayerBackupIntoCreatePage(string entryPath)
        {
            if (_gameSelected == 't')
            {
                LoadTyrannyGalleryIntoCreatePage(entryPath, fromBackup: true);
                return;
            }

            if (_gameSelected == 'p')
            {
                LoadPillarsGalleryIntoCreatePage(entryPath, fromBackup: true);
                return;
            }

            if (_gameSelected == 'd')
            {
                LoadDeadfireGalleryIntoCreatePage(entryPath, fromBackup: true);
                return;
            }

            string bestFile = FindBestNonPlayerBackupImage(entryPath);
            if (bestFile == null) return;

            try
            {
                using (Image fileImg = Image.FromFile(bestFile))
                {
                    Bitmap copy = ImageControl.Direct.Resize(fileImg, fileImg.Width, fileImg.Height);

                    LoadImageIntoPortraitBox(PicKingLrg, new Bitmap(copy), PortraitGroupSelection.Large);

                    if (GameTypes.TryGetValue(_gameSelected, out var gt) &&
                        HasPortraitSpecific(gt, "MEDIUM_WIDTH") &&
                        HasPortraitSpecific(gt, "MEDIUM_HEIGHT"))
                    {
                        LoadImageIntoPortraitBox(PicKingMed, new Bitmap(copy), PortraitGroupSelection.Medium);
                    }

                    LoadImageIntoPortraitBox(PicKingSml, new Bitmap(copy), PortraitGroupSelection.Small);
                    LoadImageIntoPortraitBox(PicKingSml2, new Bitmap(copy), PortraitGroupSelection.Sml2);

                    copy.Dispose();
                }
            }
            catch { }
        }

        private void UpdateGalleryTabVisuals()
        {
            if (!GameTypes.TryGetValue(_gameSelected, out var gt)) return;
            Color gameBack = gt.BackColor;
            Color gameFore = gt.ForeColor;

            LabelGalleryTab.BackColor = _galleryTabSelected == "player" ? gameBack : Color.Transparent;
            LabelGalleryTab.ForeColor = _galleryTabSelected == "player" ? gameFore : Color.White;
            LabelGalleryTab.Invalidate();

            LabelGalleryNonPlayerTab.BackColor = _galleryTabSelected == "nonplayer" ? gameBack : Color.Transparent;
            LabelGalleryNonPlayerTab.ForeColor = _galleryTabSelected == "nonplayer" ? gameFore : Color.White;
            LabelGalleryNonPlayerTab.Invalidate();

            LabelGalleryCustomNpcTab.BackColor = _galleryTabSelected == "customnpc" ? gameBack : Color.Transparent;
            LabelGalleryCustomNpcTab.ForeColor = _galleryTabSelected == "customnpc" ? gameFore : Color.White;
            LabelGalleryCustomNpcTab.Invalidate();

            LabelGalleryCompanionsTab.BackColor = _galleryTabSelected == "companions" ? gameBack : Color.Transparent;
            LabelGalleryCompanionsTab.ForeColor = _galleryTabSelected == "companions" ? gameFore : Color.White;
            LabelGalleryCompanionsTab.Invalidate();

            LabelGalleryCharactersTab.BackColor = _galleryTabSelected == "characters" ? gameBack : Color.Transparent;
            LabelGalleryCharactersTab.ForeColor = _galleryTabSelected == "characters" ? gameFore : Color.White;
            LabelGalleryCharactersTab.Invalidate();

            if ((_galleryTabSelected == "companions" || _galleryTabSelected == "characters") && _gameSelected != 'd')
            {
                LabelGalleryCredit.Text = TextVariables.MESG_GALLERY_CUSTOMNPC_CREDIT;
                LabelGalleryCredit.Visible = true;
            }
            else
            {
                LabelGalleryCredit.Visible = false;
            }
        }

        private void UpdateGalleryRightPanel()
        {
            bool hasEntries = _galleryEntries != null && _galleryEntries.Count > 0;
            bool selected = hasEntries && !string.IsNullOrEmpty(_selectedGalleryEntry);
            bool showDelete = !_isCustomNpcMode && _galleryTabSelected != "companions" &&
                               _galleryTabSelected != "characters" && _galleryTabSelected != "nonplayer";

            // The actions stay in place, dimmed until a card is selected, so the column never jumps.
            // Islands: help, Clone + Change, Delete, Folder, Back (gaps are the buttons' bottom margins).
            Color gameBack = Color.Black, gameFore = Color.White;
            try { gameBack = GameTypes[_gameSelected].BackColor; gameFore = GameTypes[_gameSelected].ForeColor; } catch { }
            foreach (var action in new[] { ButtonGalleryClone, ButtonGalleryChange, ButtonGalleryDelete })
            {
                action.Visible = action != ButtonGalleryDelete || showDelete;
                if (action.Enabled == selected) continue;
                action.Enabled = selected;
                action.BackColor = gameBack;   // a hover inversion must not outlive the disabled state
                action.ForeColor = gameFore;
            }
            ButtonGalleryShowFolder.Visible = true;
            ButtonGalleryBack.Visible = true;
            LayoutGalleryRight.RowStyles[1].Height = 20;
            LayoutGalleryRight.RowStyles[2].Height = 20;
            LayoutGalleryRight.RowStyles[3].Height = showDelete ? 20 : 0;
            LayoutGalleryRight.RowStyles[4].Height = 20;
            LayoutGalleryRight.RowStyles[5].Height = 20;

            UpdateGalleryOverlay();
        }

        private void UpdateGalleryOverlay()
        {
            if (_galleryTabSelected != "customnpc" && _galleryTabSelected != "characters" && _galleryTabSelected != "companions" && _galleryTabSelected != "player")
            {
                if (_panelGalleryOverlay != null)
                    _panelGalleryOverlay.Visible = false;
                return;
            }

            bool hasEntries = _galleryEntries != null && _galleryEntries.Count > 0;
            if (hasEntries)
            {
                if (_panelGalleryOverlay != null)
                    _panelGalleryOverlay.Visible = false;
                return;
            }

            if (_panelGalleryOverlay == null)
            {
                _panelGalleryOverlay = new Panel
                {
                    Dock = DockStyle.Fill,
                    BackColor = Color.Transparent
                };
                _panelGalleryOverlay.Paint += PanelGalleryOverlay_Paint;
                PanelGalleryContainer.Controls.Add(_panelGalleryOverlay);
                _panelGalleryOverlay.BringToFront();
            }

            _panelGalleryOverlay.Visible = true;
            _panelGalleryOverlay.Invalidate();
        }

        private string FindModDefaultBackupImage(string folderPath)
        {
            if (string.IsNullOrEmpty(folderPath)) return null;
            string backupDir = Path.Combine(folderPath, "Backup of Game Default Portraits");
            if (!Directory.Exists(backupDir)) return null;

            string[] files;
            try { files = Directory.GetFiles(backupDir, "*.png"); }
            catch { return null; }

            return files.FirstOrDefault(f => Path.GetFileName(f).Equals("Fulllength.png", StringComparison.OrdinalIgnoreCase))
                ?? files.FirstOrDefault(f => Path.GetFileName(f).Equals("Medium.png", StringComparison.OrdinalIgnoreCase))
                ?? files.FirstOrDefault(f => Path.GetFileName(f).Equals("Small.png", StringComparison.OrdinalIgnoreCase))
                ?? files.FirstOrDefault();
        }

        private bool HasModDefaultBackup(string folderPath)
        {
            return FindModDefaultBackupImage(folderPath) != null;
        }

        private void LoadImageFileIntoCreatePage(string bestFile)
        {
            if (bestFile == null) return;

            try
            {
                using (Image fileImg = Image.FromFile(bestFile))
                {
                    Bitmap copy = ImageControl.Direct.Resize(fileImg, fileImg.Width, fileImg.Height);

                    LoadImageIntoPortraitBox(PicKingLrg, new Bitmap(copy), PortraitGroupSelection.Large);

                    if (GameTypes.TryGetValue(_gameSelected, out var gt) &&
                        HasPortraitSpecific(gt, "MEDIUM_WIDTH") &&
                        HasPortraitSpecific(gt, "MEDIUM_HEIGHT"))
                    {
                        LoadImageIntoPortraitBox(PicKingMed, new Bitmap(copy), PortraitGroupSelection.Medium);
                    }

                    LoadImageIntoPortraitBox(PicKingSml, new Bitmap(copy), PortraitGroupSelection.Small);
                    LoadImageIntoPortraitBox(PicKingSml2, new Bitmap(copy), PortraitGroupSelection.Sml2);

                    copy.Dispose();
                }
            }
            catch (Exception ex)
            {
                using (var dlg = new forms.MyMessageDialog(string.Format(TextVariables.MESG_IMAGE_LOAD_FAILED, ex.Message)))
                {
                    dlg.StartPosition = FormStartPosition.CenterParent;
                    dlg.ShowDialog(this);
                }
            }
        }

        private void LoadBackupImageIntoCreatePage(string folderPath) => LoadImageFileIntoCreatePage(FindModDefaultBackupImage(folderPath));

        // Companions/Characters (Kingmaker/WotR, CustomNpcPortraits mod) folders store one flat
        // file per size (Fulllength.png/Medium.png/Small.png), unlike the "_lg"/"_sm"-suffixed
        // per-file convention BackupNonPlayerPortraitSet uses for Tyranny/PoE/Deadfire - same
        // backup-before-overwrite concept, just matched to this folder layout instead.
        private static readonly string[] OwlcatPortraitFileNames = { "Fulllength.png", "Medium.png", "Small.png" };

        // Returns true if a backup already existed for this entry before this call (i.e. this
        // is at least the second time it's been changed) - on the very first change, the backup
        // this creates is byte-identical to the present portrait, so there's nothing meaningful
        // for the caller to offer a choice between.
        private bool BackupCompanionPortraitSet(string folderPath)
        {
            if (string.IsNullOrEmpty(folderPath) || !Directory.Exists(folderPath)) return false;

            bool hadExistingBackup = OwlcatPortraitFileNames.Any(name => File.Exists(Path.Combine(folderPath, name + ".backup")));
            foreach (string name in OwlcatPortraitFileNames)
            {
                string srcPath = Path.Combine(folderPath, name);
                string backupPath = srcPath + ".backup";
                if (File.Exists(srcPath) && !File.Exists(backupPath))
                {
                    try { File.Copy(srcPath, backupPath, overwrite: false); }
                    catch { }
                }
            }
            return hadExistingBackup;
        }

        private string FindBestCompanionBackupImage(string folderPath)
        {
            if (string.IsNullOrEmpty(folderPath)) return null;
            return OwlcatPortraitFileNames
                .Select(name => Path.Combine(folderPath, name + ".backup"))
                .FirstOrDefault(File.Exists);
        }

        private void LoadCompanionBackupIntoCreatePage(string folderPath) => LoadImageFileIntoCreatePage(FindBestCompanionBackupImage(folderPath));

        private void UpdateExtractCounter()
        {
            int total = 0;
            int selected = 0;
            if (_archiveEntries != null)
            {
                total = _archiveEntries.Count;
                selected = FlowLayoutPanelExtract.Controls.OfType<CheckBox>().Count(cb => cb.Checked);
            }
            LabelExtractCounter.Text = string.Format(TextVariables.LABEL_EXTRACT_COUNTER, total, selected);
        }

        private ushort GetMainMenuIndexForCurrentGame()
        {
            if (_gameSelected == 'w') return 202;
            if (_gameSelected == 'r') return 203;
            if (_gameSelected == 'p') return 204;
            if (_gameSelected == 'd') return 205;
            if (_gameSelected == 't') return 206;
            if (_gameSelected == 'l') return 207;
            return 201;
        }

        private ushort GetCreatePortraitMenuIndexForCurrentGame()
        {
            if (_gameSelected == 'w') return 302;
            if (_gameSelected == 'r') return 303;
            if (_gameSelected == 'p') return 304;
            if (_gameSelected == 'd') return 305;
            if (_gameSelected == 't') return 306;
            if (_gameSelected == 'l') return 307;
            return 301;
        }

        private void PrepareKingCreatePortraitStyleState()
        {
            SetKingPortraitGroup(PortraitGroupSelection.Large);
            AdjustActivePortraitPanelAspect(PortraitGroupSelection.Medium);
            AdjustActivePortraitPanelAspect(PortraitGroupSelection.Small);
            AdjustActivePortraitPanelAspect(PortraitGroupSelection.Sml2);
            LayoutKingPortraitGroupLarge.Invalidate();
            LayoutKingPortraitGroupMedium.Invalidate();
            LayoutKingPortraitGroupSmall.Invalidate();
            LayoutKingPortraitGroupSml2.Invalidate();
            LayoutKingRight.Invalidate();
        }

        private void PrepareKingCreatePortraitView()
        {
            if (!GameTypes.TryGetValue(_gameSelected, out var gameType) || gameType.PlaceholderPortrait == null)
                return;

            StoreOriginalImage(PicKingLrg, new Bitmap(gameType.PlaceholderPortrait));
            StoreOriginalImage(PicKingSml, new Bitmap(gameType.PlaceholderPortrait));
            StoreOriginalImage(PicKingSml2, new Bitmap(gameType.PlaceholderPortrait));

            _groupLrgInitialized = false;
            _groupSmlInitialized = false;
            _groupSml2Initialized = false;

            bool hasMed = HasPortraitSpecific(gameType, "MEDIUM_WIDTH") &&
                          HasPortraitSpecific(gameType, "MEDIUM_HEIGHT");

            if (hasMed)
            {
                StoreOriginalImage(PicKingMed, new Bitmap(gameType.PlaceholderPortrait));
                _groupMedInitialized = false;
            }
            else
            {
                _groupMedInitialized = true;
            }

            WirePortraitDragDrop(PicKingLrg);
            WirePortraitDragDrop(PicKingSml);
            WirePortraitDragDrop(PicKingSml2);
            if (hasMed)
                WirePortraitDragDrop(PicKingMed);

            AdjustActivePortraitPanelAspect(PortraitGroupSelection.Large);
            EnsureKingGroupInitialized(PortraitGroupSelection.Large);
        }

        private float GetPortraitSpecificOrDefault(GameType gameType, string key, float fallback)
        {
            if (gameType == null) return fallback;
            try { return gameType.GetPortraitSpecific(key); }
            catch { return fallback; }
        }

        // frameHeightBefore: the frame height the zoomed picture was placed in, when the caller
        // captured it before layout ran (window resize); otherwise the frame's current height.
        private void AdjustPortraitPanelAspect(Panel panel, float ar, float staticHeight, int frameHeightBefore = -1)
        {
            if (panel == null) return;

            PictureBox pic = null;
            foreach (Control child in panel.Controls)
                if (child is PictureBox box) { pic = box; break; }
            Rectangle picBefore = pic?.Bounds ?? Rectangle.Empty;
            int heightBefore = frameHeightBefore >= 0 ? frameHeightBefore : panel.ClientSize.Height;
            Size intendedSize = panel.ClientSize;

            panel.SuspendLayout();
            try
            {
                panel.AutoSize = false;
                panel.Dock = DockStyle.None;
                panel.Anchor = AnchorStyles.None;
                // Round the height first and derive the width from it, so the frame keeps the
                // portrait's aspect ratio at every window size (e.g. square stays square).
                int newHeight = (int)Math.Round(staticHeight * UiScale);
                int newWidth = (int)Math.Round(newHeight / ar);

                // The table cell clamps a frame that is too wide. Shrink the height to match instead,
                // so the frame keeps the portrait's shape and shows exactly what will be saved.
                if (panel.Parent is TableLayoutPanel table)
                {
                    int column = table.GetColumn(panel);
                    int[] widths = table.GetColumnWidths();
                    int availableWidth = column >= 0 && column < widths.Length
                        ? widths[column] - panel.Margin.Horizontal : 0;
                    if (availableWidth > 0 && newWidth > availableWidth)
                    {
                        newWidth = availableWidth;
                        newHeight = (int)Math.Round(availableWidth * ar);
                    }
                }

                intendedSize = new Size(newWidth, newHeight);
                _intendedFrames[panel] = intendedSize;
                panel.Size = intendedSize;
            }
            finally
            {
                panel.ResumeLayout();
            }
            // The group paints the legend frame around the crop panel (DrawCropFrame).
            panel.Parent?.Invalidate();

            // A hidden tab's table is not laid out, so its frame can be sized from stale cell widths
            // and corrected when the tab is shown again. Keep the zoomed crop through every such change.
            if (pic != null)
                KeepCrop(pic, picBefore, heightBefore, intendedSize);
        }

        private void AdjustActivePortraitPanelAspect(PortraitGroupSelection selection, int frameHeightBefore = -1)
        {
            if (!GameTypes.TryGetValue(_gameSelected, out var gameType)) return;

            if (selection == PortraitGroupSelection.Large)
            {
                if (!HasPortraitSpecific(gameType, "LARGE_WIDTH")) return;
                AdjustPortraitPanelAspect(
                    PanelKingLrg,
                    GetPortraitSpecificOrDefault(gameType, "LARGE_AR", 1.3f),
                    gameType.Profile.Slot("LARGE").FrameHeight, frameHeightBefore);
            }
            else if (selection == PortraitGroupSelection.Medium)
            {
                if (HasPortraitSpecific(gameType, "MEDIUM_WIDTH"))
                {
                    AdjustPortraitPanelAspect(
                        PanelKingMed,
                        GetPortraitSpecificOrDefault(gameType, "MEDIUM_AR", 1.3f),
                        gameType.Profile.Slot("MEDIUM").FrameHeight, frameHeightBefore);
                }
            }
            else if (selection == PortraitGroupSelection.Small)
            {
                if (!HasPortraitSpecific(gameType, "SMALL_WIDTH")) return;
                AdjustPortraitPanelAspect(
                    PanelKingSml,
                    GetPortraitSpecificOrDefault(gameType, "SMALL_AR", 1.4f),
                    gameType.Profile.Slot("SMALL").FrameHeight, frameHeightBefore);
            }
            else if (selection == PortraitGroupSelection.Sml2)
            {
                if (!HasPortraitSpecific(gameType, "SML2_WIDTH")) return;
                AdjustPortraitPanelAspect(
                    PanelKingSml2,
                    GetPortraitSpecificOrDefault(gameType, "SML2_AR", 1.4f),
                    gameType.Profile.Slot("SML2").FrameHeight, frameHeightBefore);
            }
        }

        private void WirePortraitDragDrop(PictureBox pic)
        {
            if (pic == null) return;
            pic.AllowDrop = true;
            pic.DragEnter -= PicKing_DragEnter;
            pic.DragDrop  -= PicKing_DragDrop;
            pic.DragLeave -= PicKing_DragLeave;
            pic.DragEnter += PicKing_DragEnter;
            pic.DragDrop  += PicKing_DragDrop;
            pic.DragLeave += PicKing_DragLeave;
        }

        private void EnsureKingGroupInitialized(PortraitGroupSelection selection)
        {
            if (selection == PortraitGroupSelection.Large)
            {
                if (_groupLrgInitialized) return;
                FitPictureToPanel(PicKingLrg, PanelKingLrg);
                _groupLrgInitialized = true;
            }
            else if (selection == PortraitGroupSelection.Medium)
            {
                if (_groupMedInitialized) return;
                FitPictureToPanel(PicKingMed, PanelKingMed);
                _groupMedInitialized = true;
            }
            else if (selection == PortraitGroupSelection.Small)
            {
                if (_groupSmlInitialized) return;
                FitPictureToPanel(PicKingSml, PanelKingSml);
                _groupSmlInitialized = true;
            }
            else if (selection == PortraitGroupSelection.Sml2)
            {
                if (_groupSml2Initialized) return;
                FitPictureToPanel(PicKingSml2, PanelKingSml2);
                _groupSml2Initialized = true;
            }
        }

        private void ResetPortraitToOriginalDisplay(PictureBox pic)
        {
            if (pic == null) return;

            Image original = GetOriginalImage(pic);
            if (original == null) return;

            try
            {
                if (pic.Image != null && !object.ReferenceEquals(pic.Image, original))
                    pic.Image.Dispose();
            }
            catch { }

            pic.Dock = DockStyle.Fill;
            pic.SizeMode = PictureBoxSizeMode.Zoom;
            pic.Location = new Point(0, 0);
            pic.Image = new Bitmap(original);
            SetZoomLevel(pic, 1.0f);
        }

        private void NavigateToMainPage()
        {
            try
            {
                _activeMenuIndex = GetMainMenuIndexForCurrentGame();
                ParentLayoutsDisable();
                RootFunctions.LayoutEnable(LayoutMainPage);
                Focus();
            }
            catch { }
        }

        private void StoreOriginalImage(PictureBox pic, Image img)
        {
            if (pic.Name == "PicKingLrg")
            {
                _originalImageLrg?.Dispose();
                _originalImageLrg = img;
                _zoomLevelLrg = 1.0f;
            }
            else if (pic.Name == "PicKingMed")
            {
                _originalImageMed?.Dispose();
                _originalImageMed = img;
                _zoomLevelMed = 1.0f;
            }
            else if (pic.Name == "PicKingSml")
            {
                _originalImageSml?.Dispose();
                _originalImageSml = img;
                _zoomLevelSml = 1.0f;
            }
            else if (pic.Name == "PicKingSml2")
            {
                _originalImageSml2?.Dispose();
                _originalImageSml2 = img;
                _zoomLevelSml2 = 1.0f;
            }
        }

        private Image GetOriginalImage(PictureBox pic)
        {
            if (pic.Name == "PicKingLrg") return _originalImageLrg;
            if (pic.Name == "PicKingMed") return _originalImageMed;
            if (pic.Name == "PicKingSml") return _originalImageSml;
            if (pic.Name == "PicKingSml2") return _originalImageSml2;
            return null;
        }

        private float GetZoomLevel(PictureBox pic)
        {
            if (pic.Name == "PicKingLrg") return _zoomLevelLrg;
            if (pic.Name == "PicKingMed") return _zoomLevelMed;
            if (pic.Name == "PicKingSml") return _zoomLevelSml;
            if (pic.Name == "PicKingSml2") return _zoomLevelSml2;
            return 1.0f;
        }

        private void SetZoomLevel(PictureBox pic, float zoom)
        {
            if (pic.Name == "PicKingLrg") _zoomLevelLrg = zoom;
            else if (pic.Name == "PicKingMed") _zoomLevelMed = zoom;
            else if (pic.Name == "PicKingSml") _zoomLevelSml = zoom;
            else if (pic.Name == "PicKingSml2") _zoomLevelSml2 = zoom;
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("user32.dll")]
        private static extern int ShowScrollBar(IntPtr hWnd, int wBar, bool bShow);

        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_BORDER_COLOR = 34;
        private const int DWMWA_CAPTION_COLOR = 35;
        private const int DWMWA_TEXT_COLOR = 36;

        private void ApplyGameWindowStyle()
        {
            if (!GameTypes.TryGetValue(_gameSelected, out var gameType)) return;

            Icon = gameType.ApplicationIcon ?? _defaultAppIcon;

            try
            {
                int useDark = 1;
                DwmSetWindowAttribute(Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref useDark, sizeof(int));

                int borderColor = System.Drawing.ColorTranslator.ToWin32(gameType.ForeColor);
                DwmSetWindowAttribute(Handle, DWMWA_BORDER_COLOR, ref borderColor, sizeof(int));

                int captionColor = System.Drawing.ColorTranslator.ToWin32(gameType.BackColor);
                DwmSetWindowAttribute(Handle, DWMWA_CAPTION_COLOR, ref captionColor, sizeof(int));

                int textColor = System.Drawing.ColorTranslator.ToWin32(gameType.ForeColor);
                DwmSetWindowAttribute(Handle, DWMWA_TEXT_COLOR, ref textColor, sizeof(int));
            }
            catch { }
        }

        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg != WM_MOUSEWHEEL) return false;

            Point cursor = Cursor.Position;
            if (_comparisonRow != null)
            {
                foreach (ComparisonPane pane in _comparisonRow.Controls)
                    if (pane.ZoomAtScreenPoint(cursor, (short)(m.WParam.ToInt64() >> 16))) return true;
                return false;
            }
            Panel targetPanel = null;
            PictureBox targetPic = null;

            Panel[] panels = { PanelKingLrg, PanelKingMed, PanelKingSml, PanelKingSml2 };
            PictureBox[] pics = { PicKingLrg, PicKingMed, PicKingSml, PicKingSml2 };

            for (int i = 0; i < panels.Length; i++)
            {
                if (panels[i] == null || !panels[i].Visible) continue;
                if (panels[i].RectangleToScreen(panels[i].ClientRectangle).Contains(cursor))
                {
                    targetPanel = panels[i];
                    targetPic = pics[i];
                    break;
                }
            }

            if (targetPanel == null || targetPic == null) return false;
            if (targetPic.Image == null) return false;

            int delta = (short)((m.WParam.ToInt64() >> 16) & 0xFFFF);
            Point localPos = targetPic.PointToClient(cursor);
            ZoomPortrait(targetPic, targetPanel, delta, localPos);
            return true;
        }

        private void ZoomPortrait(PictureBox pb, Panel panel, int wheelDelta, Point localPos)
        {
            Image original = GetOriginalImage(pb);

            if (original == null && pb.Image != null)
            {
                try
                {
                    var copy = new Bitmap(pb.Image);
                    StoreOriginalImage(pb, copy);
                    original = copy;
                }
                catch
                {
                    return;
                }
            }
            if (original == null || pb.Image == null) return;

            float currentZoom = GetZoomLevel(pb);
            try
            {
                if (pb.Image != null && original.Width > 0)
                {
                    currentZoom = (float)pb.ClientSize.Width / original.Width;
                }
            }
            catch { }

            float zoomStep = 0.08f;
            float newZoom = wheelDelta > 0 ? currentZoom + zoomStep : currentZoom - zoomStep;

            int panelW = panel.ClientSize.Width;
            int panelH = panel.ClientSize.Height;
            if (panelW <= 0 || panelH <= 0) return;

            float imgAspect = (float)original.Width / original.Height;
            float panelAspect = (float)panelW / panelH;
            float minZoom = imgAspect > panelAspect
                ? (float)panelH / original.Height
                : (float)panelW / original.Width;

            if (newZoom < minZoom) newZoom = minZoom;
            if (newZoom > 4.0f) newZoom = 4.0f;

            int newW = Math.Max(1, (int)(original.Width * newZoom));
            int newH = Math.Max(1, (int)(original.Height * newZoom));

            if (newW == pb.Width && newH == pb.Height)
                return;

            int oldW = pb.Width;
            int oldH = pb.Height;
            float relX = oldW <= 0 ? 0.5f : (float)localPos.X / oldW;
            float relY = oldH <= 0 ? 0.5f : (float)localPos.Y / oldH;

            Bitmap zoomed = ImageControl.Direct.Resize(original, newW, newH);
            Image old = pb.Image;
            pb.Image = zoomed;

            pb.Dock = DockStyle.None;

            pb.SizeMode = PictureBoxSizeMode.Normal;
            pb.Size = new Size(newW, newH);
            if (old != null && old != original)
                old.Dispose();
            SetZoomLevel(pb, newZoom);

            if ((pb == PicKingLrg || pb == PicKingSml2) && wheelDelta < 0 && Math.Abs(newZoom - minZoom) < 0.0001f)
            {
                pb.Location = new Point((panelW - newW) / 2, (panelH - newH) / 2);
                return;
            }

            var desired = new Point(
                pb.Location.X - (int)(relX * newW - localPos.X),
                pb.Location.Y - (int)(relY * newH - localPos.Y));
            pb.Location = ClampPictureLocation(pb, panel, desired);
        }

        private void ZoomFromButton(object sender, int wheelDelta)
        {
            var button = sender as Button;
            if (button == null) return;

            string picName = button.Tag as string;
            if (string.IsNullOrEmpty(picName)) return;

            PictureBox pb = null;
            Panel panel = null;

            if (picName == "PicKingLrg") { pb = PicKingLrg; panel = PanelKingLrg; }
            else if (picName == "PicKingMed") { pb = PicKingMed; panel = PanelKingMed; }
            else if (picName == "PicKingSml") { pb = PicKingSml; panel = PanelKingSml; }
            else if (picName == "PicKingSml2") { pb = PicKingSml2; panel = PanelKingSml2; }

            if (pb == null || panel == null || pb.Image == null) return;

            Point center = new Point(pb.Width / 2, pb.Height / 2);
            ZoomPortrait(pb, panel, wheelDelta, center);
        }

        private void FitImageToPanel(PictureBox pic)
        {
            Image original = GetOriginalImage(pic);
            if (original == null) return;

            Panel panel = pic.Parent as Panel;
            if (panel == null) return;

            int panelW = panel.ClientSize.Width;
            int panelH = panel.ClientSize.Height;
            if (panelW <= 0 || panelH <= 0) return;

            float imgAspect = (float)original.Width / original.Height;
            float panelAspect = (float)panelW / panelH;

            int newW, newH;
            if (imgAspect > panelAspect)
            {
                newH = panelH;
                newW = Math.Max(1, (int)(panelH * imgAspect));
            }
            else
            {
                newW = panelW;
                newH = Math.Max(1, (int)(panelW / imgAspect));
            }

            float zoom = (float)newW / original.Width;
            SetZoomLevel(pic, zoom);

            Bitmap resized = ImageControl.Direct.Resize(original, newW, newH);
            Image oldImg = pic.Image;
            pic.Image = resized;

            pic.Dock = DockStyle.None;
            pic.SizeMode = PictureBoxSizeMode.Normal;
            pic.Size = new Size(newW, newH);
            if (oldImg != null && oldImg != original)
                oldImg.Dispose();

            int x = (panelW - newW) / 2;
            int y = (panelH - newH) / 2;
            pic.Location = new Point(x, y);
        }

        private void SetKingPortraitGroup(PortraitGroupSelection selection)
        {
            if (LayoutKingPortraitGroupLarge == null ||
                LayoutKingPortraitGroupMedium == null ||
                LayoutKingPortraitGroupSmall == null ||
                LayoutKingPortraitGroupSml2 == null)
            {
                return;
            }

            if (!GameTypes.TryGetValue(_gameSelected, out var gameType))
            {

                _activeKingPortraitGroup = selection;
                LayoutKingPortraitGroupLarge.Visible = selection == PortraitGroupSelection.Large;
                LayoutKingPortraitGroupMedium.Visible = selection == PortraitGroupSelection.Medium;
                LayoutKingPortraitGroupSmall.Visible = selection == PortraitGroupSelection.Small;
                LayoutKingPortraitGroupSml2.Visible = selection == PortraitGroupSelection.Sml2;
                LabelKingCreatePortraitLarge.Visible = true;
                LabelKingCreatePortraitMedium.Visible = true;
                LabelKingCreatePortraitSmall.Visible = true;
                LabelKingCreatePortraitSml2.Visible = true;
                return;
            }

            bool hasMedium = HasPortraitSpecific(gameType, "MEDIUM_WIDTH") &&
                             HasPortraitSpecific(gameType, "MEDIUM_HEIGHT");
            bool hasLarge = HasPortraitSpecific(gameType, "LARGE_WIDTH") &&
                            HasPortraitSpecific(gameType, "LARGE_HEIGHT");
            bool hasSmall = HasPortraitSpecific(gameType, "SMALL_WIDTH") &&
                            HasPortraitSpecific(gameType, "SMALL_HEIGHT");
            bool hasSml2 = HasPortraitSpecific(gameType, "SML2_WIDTH") &&
                           HasPortraitSpecific(gameType, "SML2_HEIGHT");

            bool selectionAvailable =
                (selection == PortraitGroupSelection.Large && hasLarge) ||
                (selection == PortraitGroupSelection.Medium && hasMedium) ||
                (selection == PortraitGroupSelection.Small && hasSmall) ||
                (selection == PortraitGroupSelection.Sml2 && hasSml2);

            if (!selectionAvailable)
            {
                if (hasSmall) selection = PortraitGroupSelection.Small;
                else if (hasSml2) selection = PortraitGroupSelection.Sml2;
                else if (hasMedium) selection = PortraitGroupSelection.Medium;
                else if (hasLarge) selection = PortraitGroupSelection.Large;
            }

            _activeKingPortraitGroup = selection;

            LayoutKingPortraitGroupLarge.Visible = hasLarge && selection == PortraitGroupSelection.Large;
            LayoutKingPortraitGroupMedium.Visible = hasMedium && selection == PortraitGroupSelection.Medium;
            LayoutKingPortraitGroupSmall.Visible = hasSmall && selection == PortraitGroupSelection.Small;
            LayoutKingPortraitGroupSml2.Visible = hasSml2 && selection == PortraitGroupSelection.Sml2;

            LayoutKingPortraitGroupLarge.BackColor = selection == PortraitGroupSelection.Large ? gameType.BackColor : Color.Transparent;
            LayoutKingPortraitGroupMedium.BackColor = selection == PortraitGroupSelection.Medium ? gameType.BackColor : Color.Transparent;
            LayoutKingPortraitGroupSmall.BackColor = selection == PortraitGroupSelection.Small ? gameType.BackColor : Color.Transparent;
            LayoutKingPortraitGroupSml2.BackColor = selection == PortraitGroupSelection.Sml2 ? gameType.BackColor : Color.Transparent;
            LayoutKingRight.BackColor = Color.Black;   // the gaps between the islands show the page
            LayoutKingRight.ForeColor = gameType.ForeColor;

            Color selBack = gameType.BackColor;
            Color selFore = gameType.ForeColor;

            LabelKingCreatePortraitLarge.Visible = hasLarge;
            LabelKingCreatePortraitLarge.BackColor = hasLarge && selection == PortraitGroupSelection.Large ? selBack : Color.Transparent;
            LabelKingCreatePortraitLarge.ForeColor = hasLarge && selection == PortraitGroupSelection.Large ? selFore : Color.White;
            LabelKingCreatePortraitMedium.Visible = hasMedium;
            LabelKingCreatePortraitMedium.BackColor = hasMedium && selection == PortraitGroupSelection.Medium ? selBack : Color.Transparent;
            LabelKingCreatePortraitMedium.ForeColor = hasMedium && selection == PortraitGroupSelection.Medium ? selFore : Color.White;
            LabelKingCreatePortraitSmall.Visible = hasSmall;
            LabelKingCreatePortraitSmall.BackColor = hasSmall && selection == PortraitGroupSelection.Small ? selBack : Color.Transparent;
            LabelKingCreatePortraitSmall.ForeColor = hasSmall && selection == PortraitGroupSelection.Small ? selFore : Color.White;
            LabelKingCreatePortraitSml2.Visible = hasSml2;
            LabelKingCreatePortraitSml2.BackColor = hasSml2 && selection == PortraitGroupSelection.Sml2 ? selBack : Color.Transparent;
            LabelKingCreatePortraitSml2.ForeColor = hasSml2 && selection == PortraitGroupSelection.Sml2 ? selFore : Color.White;

            LabelKingCreatePortraitLarge?.Invalidate();
            LabelKingCreatePortraitMedium?.Invalidate();
            LabelKingCreatePortraitSmall?.Invalidate();
            LabelKingCreatePortraitSml2?.Invalidate();
            AdjustActivePortraitPanelAspect(selection);
            EnsureKingGroupInitialized(selection);

            UpdatePortraitButtonsStyle();

            LabelKingCreatePortraitSmall.Margin = new Padding(0, 0, 3, 0);

            ApplySmallLayoutReference();

            if (_allowAutoResize)
            {
                try
                {
                    ReplacePictureBoxImagesToDefault();
                    if (selection == PortraitGroupSelection.Medium)
                    {
                        FitPictureToPanel(PicKingMed, PanelKingMed);
                    }
                    else if (selection == PortraitGroupSelection.Small)
                    {
                        FitPictureToPanel(PicKingSml, PanelKingSml);
                    }
                    else if (selection == PortraitGroupSelection.Sml2)
                    {
                        FitPictureToPanel(PicKingSml2, PanelKingSml2);
                    }
                    else
                    {

                        FitPictureToPanel(PicKingLrg, PanelKingLrg);
                    }
                }
                catch { }
            }
        }

        private void FitPictureToPanel(PictureBox pb, Panel panel)
        {
            if (pb == null || panel == null || pb.Image == null) return;

            Image original = GetOriginalImage(pb);
            if (original == null)
            {
                try { original = new Bitmap(pb.Image); }
                catch { return; }
            }

            int panelW = panel.ClientSize.Width;
            int panelH = panel.ClientSize.Height;
            if (panelW <= 0 || panelH <= 0) return;

            float imgAspect = (float)original.Width / original.Height;
            float panelAspect = (float)panelW / panelH;
            float minZoom = imgAspect > panelAspect
                ? (float)panelH / original.Height
                : (float)panelW / original.Width;

            int newW = Math.Max(1, (int)(original.Width * minZoom));
            int newH = Math.Max(1, (int)(original.Height * minZoom));

            Bitmap fitted = ImageControl.Direct.Resize(original, newW, newH);

            try { if (pb.Image != null && !object.ReferenceEquals(pb.Image, original)) pb.Image.Dispose(); } catch { }
            pb.Image = fitted;
            pb.Dock = DockStyle.None;
            pb.SizeMode = PictureBoxSizeMode.Normal;
            pb.Size = new Size(newW, newH);
            SetZoomLevel(pb, minZoom);

            pb.Location = new Point((panelW - pb.Width) / 2, (panelH - pb.Height) / 2);
        }

        private void ApplySmallLayoutReference()
        {
            if (LayoutKingPortraitGroupSmall == null) return;
            try
            {

                var refSize = LayoutKingPortraitGroupSmall.Size;
                LayoutKingPortraitGroupLarge.Size = refSize;
                if (LayoutKingPortraitGroupMedium != null)
                    LayoutKingPortraitGroupMedium.Size = refSize;
                if (LayoutKingPortraitGroupSml2 != null)
                    LayoutKingPortraitGroupSml2.Size = refSize;

                CopyRowStyles(LayoutKingPortraitGroupSmall, LayoutKingPortraitGroupLarge);
                if (LayoutKingPortraitGroupMedium != null)
                    CopyRowStyles(LayoutKingPortraitGroupSmall, LayoutKingPortraitGroupMedium);
                if (LayoutKingPortraitGroupSml2 != null)
                    CopyRowStyles(LayoutKingPortraitGroupSmall, LayoutKingPortraitGroupSml2);

                CopyRowStyles(PanelKingSmlButtons, PanelKingLrgButtons);
                if (PanelKingMedButtons != null)
                    CopyRowStyles(PanelKingSmlButtons, PanelKingMedButtons);
                if (PanelKingSml2Buttons != null)
                    CopyRowStyles(PanelKingSmlButtons, PanelKingSml2Buttons);

                int bottomHeight = 40;
                if (LayoutKingPortraitGroupSmall.RowCount > 0)
                {
                    var last = LayoutKingPortraitGroupSmall.RowStyles[LayoutKingPortraitGroupSmall.RowCount - 1];
                    if (last.SizeType == SizeType.Absolute)
                        bottomHeight = (int)Math.Max(1, last.Height);
                }

                var zoomButtons = new Button[] {
                    ButtonKingLrgZoomIn, ButtonKingLrgZoomOut, ButtonKingLrgZoomReset,
                    ButtonKingMedZoomIn, ButtonKingMedZoomOut, ButtonKingMedZoomReset,
                    ButtonKingSmlZoomIn, ButtonKingSmlZoomOut, ButtonKingSmlZoomReset,
                    ButtonKingSml2ZoomIn, ButtonKingSml2ZoomOut, ButtonKingSml2ZoomReset
                };
                foreach (var zb in zoomButtons)
                {
                    if (zb == null) continue;
                    zb.MinimumSize = new Size(0, bottomHeight);
                    zb.Height = bottomHeight;
                    zb.Dock = DockStyle.Fill;
                }

                var handCursorButtons = new Button[] {
                    ButtonKingLrgWeb, ButtonKingLrgLocal, ButtonKingLrgZoomIn, ButtonKingLrgZoomOut, ButtonKingLrgZoomReset,
                    ButtonKingMedWeb, ButtonKingMedLocal, ButtonKingMedZoomIn, ButtonKingMedZoomOut, ButtonKingMedZoomReset,
                    ButtonKingSmlWeb, ButtonKingSmlLocal, ButtonKingSmlZoomIn, ButtonKingSmlZoomOut, ButtonKingSmlZoomReset,
                    ButtonKingSml2Web, ButtonKingSml2Local, ButtonKingSml2ZoomIn, ButtonKingSml2ZoomOut, ButtonKingSml2ZoomReset
                };
                foreach (var b in handCursorButtons)
                {
                    if (b == null) continue;
                    b.Cursor = Cursors.Hand;
                }
            }
            catch { }
        }

        private void CopyRowStyles(TableLayoutPanel from, TableLayoutPanel to)
        {
            if (from == null || to == null) return;
            try
            {
                to.SuspendLayout();
                to.RowStyles.Clear();
                to.RowCount = from.RowCount;
                for (int i = 0; i < from.RowStyles.Count; i++)
                {
                    var rs = from.RowStyles[i];
                    var ns = new RowStyle(rs.SizeType, rs.Height);
                    to.RowStyles.Add(ns);
                }
            }
            catch { }
            finally { try { to.ResumeLayout(); } catch { } }
        }

        // Slot hints: the first paragraph (slot name, size, where the game shows it) in the theme
        // font, the instructions after the blank line in the plain sans font of the path page.
        private readonly Dictionary<Label, string> _slotHints = new Dictionary<Label, string>();

        private Font SlotHintBodyFont => UiFont(FontFamily.GenericSansSerif, 8.25f);

        private void SetSlotHint(Label label, string text)
        {
            if (!_slotHints.ContainsKey(label)) label.Paint += SlotHint_Paint;
            _slotHints[label] = text;
            label.Text = string.Empty;
            label.AccessibleName = text;
            label.Invalidate();
        }

        internal static void SplitSlotHint(string text, out string lead, out string body)
        {
            string normalized = (text ?? string.Empty).Replace("\r", string.Empty).Trim();
            int split = normalized.IndexOf("\n\n", StringComparison.Ordinal);
            lead = split < 0 ? normalized : normalized.Substring(0, split).Trim();
            body = split < 0 ? string.Empty : normalized.Substring(split).Trim();
        }

        private const TextFormatFlags SlotHintFlags =
            TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl;

        // Height the hint needs at the label's width, for the layout check in tests.
        private int SlotHintHeight(Label label, Graphics g)
        {
            if (!_slotHints.TryGetValue(label, out string text)) return 0;
            SplitSlotHint(text, out string lead, out string body);
            int width = label.ClientSize.Width - label.Padding.Horizontal;
            int height = TextRenderer.MeasureText(g, lead, label.Font, new Size(width, int.MaxValue), SlotHintFlags).Height;
            if (body.Length == 0) return label.Padding.Top + height;
            Font bodyFont = SlotHintBodyFont;
            return label.Padding.Top + height + bodyFont.Height / 2 +
                   TextRenderer.MeasureText(g, body, bodyFont, new Size(width, int.MaxValue), SlotHintFlags).Height;
        }

        private void SlotHint_Paint(object sender, PaintEventArgs e)
        {
            var label = (Label)sender;
            if (!_slotHints.TryGetValue(label, out string text)) return;
            SplitSlotHint(text, out string lead, out string body);
            var area = new Rectangle(label.Padding.Left, label.Padding.Top,
                                     label.ClientSize.Width - label.Padding.Horizontal,
                                     label.ClientSize.Height - label.Padding.Vertical);
            int leadHeight = TextRenderer.MeasureText(e.Graphics, lead, label.Font, new Size(area.Width, int.MaxValue), SlotHintFlags).Height;
            TextRenderer.DrawText(e.Graphics, lead, label.Font, new Rectangle(area.X, area.Y, area.Width, leadHeight), label.ForeColor, SlotHintFlags);
            if (body.Length == 0) return;
            Font bodyFont = SlotHintBodyFont;
            int top = area.Y + leadHeight + bodyFont.Height / 2;
            TextRenderer.DrawText(e.Graphics, body, bodyFont, new Rectangle(area.X, top, area.Width, Math.Max(0, area.Bottom - top)),
                                  label.ForeColor, SlotHintFlags);
        }

        private void UpdatePortraitButtonsStyle()
        {
            Color selBack = Color.Black;
            Color selFore = Color.White;
            try { selBack = GameTypes[_gameSelected].BackColor; selFore = GameTypes[_gameSelected].ForeColor; } catch { }

            // Hint keys come from games.json; a slot the game lacks has none.
            GameProfile profile = ProfileOrDefault(_gameSelected);
            string lrgKey = profile.Slot("LARGE")?.Hint;
            string medKey = profile.Slot("MEDIUM")?.Hint;
            string smlKey = profile.Slot("SMALL")?.Hint;
            string sml2Key = profile.Slot("SML2")?.Hint;

            var hintLabels = new (System.Windows.Forms.Label lbl, string key)[]
            {
                (LabelKingLrgHint, lrgKey),
                (LabelKingMedHint, medKey),
                (LabelKingSmlHint, smlKey),
                (LabelKingSml2Hint, sml2Key),
            };
            foreach (var (lbl, key) in hintLabels)
            {
                if (lbl == null) continue;
                lbl.BackColor = selBack;
                lbl.ForeColor = selFore;
                lbl.TextAlign = ContentAlignment.TopLeft;
                try
                {
                    if (!string.IsNullOrEmpty(key))
                    {
                        var prop = typeof(TextVariables).GetProperty(key,
                            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static |
                            System.Reflection.BindingFlags.NonPublic);
                        if (prop != null)
                        {
                            var val = prop.GetValue(null) as string;
                            if (!string.IsNullOrEmpty(val)) SetSlotHint(lbl, val);
                        }
                    }
                }
                catch { }
            }

            var buttons = new Button[] {
                ButtonKingLrgWeb, ButtonKingLrgLocal, ButtonKingLrgZoomIn, ButtonKingLrgZoomOut, ButtonKingLrgZoomReset,
                ButtonKingMedWeb, ButtonKingMedLocal, ButtonKingMedZoomIn, ButtonKingMedZoomOut, ButtonKingMedZoomReset,
                ButtonKingSmlWeb, ButtonKingSmlLocal, ButtonKingSmlZoomIn, ButtonKingSmlZoomOut, ButtonKingSmlZoomReset,
                ButtonKingSml2Web, ButtonKingSml2Local, ButtonKingSml2ZoomIn, ButtonKingSml2ZoomOut, ButtonKingSml2ZoomReset,
                ButtonKingCreateNewPortrait, ButtonKingCustomName, ButtonKingBackToPathfinder, _createHelpButton
            };

            foreach (var btn in buttons)
            {
                if (btn == null) continue;
                btn.FlatStyle = FlatStyle.Flat;
                btn.FlatAppearance.BorderSize = 1;
                btn.FlatAppearance.BorderColor = selFore;
                btn.BackColor = selBack;
                btn.ForeColor = selFore;
                btn.FlatAppearance.MouseOverBackColor = selFore;
                btn.FlatAppearance.MouseDownBackColor = selFore;
                btn.TabStop = false;

                btn.MouseEnter -= PortraitButton_MouseEnter;
                btn.MouseLeave -= PortraitButton_MouseLeave;
                btn.GotFocus -= PortraitButton_GotFocus;
                btn.MouseEnter += PortraitButton_MouseEnter;
                btn.MouseLeave += PortraitButton_MouseLeave;
                btn.GotFocus += PortraitButton_GotFocus;
            }

        }
    }
}
