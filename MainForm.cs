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
using PortraitManager.sources;
using PortraitManager.Properties;

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;

namespace PortraitManager
{
    public partial class MainForm : Form, IMessageFilter
    {
        private const int WM_MOUSEWHEEL = 0x020A;
        private static char _gameSelected;
        private static ushort _activeMenuIndex = 0;

        private enum PortraitGroupSelection
        {
            Large,
            Medium,
            Small,
            Sml2
        }

        private PortraitGroupSelection _activeKingPortraitGroup = PortraitGroupSelection.Large;

        private static ushort _isDraggingMouse = 0;
        private static Point _mousePosition = new Point();
        private static Point _pictureDragStart = new Point();

        private static Image _originalImageLrg;
        private static Image _originalImageMed;
        private static Image _originalImageSml;
        private static Image _originalImageSml2;
        private bool _allowAutoResize = false;
        private static float _zoomLevelLrg = 1.0f;
        private static float _zoomLevelMed = 1.0f;
        private static float _zoomLevelSml = 1.0f;
        private static float _zoomLevelSml2 = 1.0f;
        private bool _groupLrgInitialized;
        private bool _groupMedInitialized;
        private bool _groupSmlInitialized;
        private bool _groupSml2Initialized;

        private static PrivateFontCollection _fontCollection;
        private static PrivateFontCollection _fontCollectionCyrillic;
        private static CancellationTokenSource _cancellationTokenSource;
        private Icon _defaultAppIcon;

        private static char _currentLanguage = 'e';
        private PictureBox _flagEng;
        private PictureBox _flagDe;
        private PictureBox _flagRus;
        private Button _galleryHelpButton, _createHelpButton, _extractHelpButton;
        private System.Threading.CancellationTokenSource _urlDownload;   // the pending image link download, if any
        private string _customPortraitName;

        private string _selectedArchivePath;
        private List<Tuple<string, Image>> _archiveEntries;
        private bool _overlayHovered;
        private PortraitPack _pack;                    // the pack shown on the Extract page
        private CancellationTokenSource _packLoad;     // its loading, to cancel
        private bool _extracting;                      // its sets are being written (ExtractPortraitsFromArchive)
        private List<Tuple<string, Image>> _galleryEntries;
        private string _selectedGalleryEntry;
        private string _overrideGallerySaveDir;
        private string _galleryTabSelected = "player";
        private bool _isCustomNpcMode = false;
        private Panel _panelGalleryOverlay;
        private Font _galleryCardFont, _archiveCardFont;
        private readonly Dictionary<(string Family, bool Cyrillic, float Points, FontStyle Style), Font> _uiFonts =
            new Dictionary<(string, bool, float, FontStyle), Font>();

        private Font UiFont(FontFamily family, float points, FontStyle style = FontStyle.Regular, bool cyrillic = false)
        {
            float scaledPoints = points * FontScale;
            var key = (family.Name, cyrillic, scaledPoints, style);
            if (!_uiFonts.TryGetValue(key, out Font font))
            {
                font = new Font(family, scaledPoints, style);
                _uiFonts.Add(key, font);
            }
            return font;
        }

        private void FontInit()
        {
            // English and German both use the Latin BebasNeue face; only Russian needs the Cyrillic-hinted variant.
            // Both are loaded once at startup — the gallery also renders Cyrillic folder names via _fontCollectionCyrillic
            // regardless of the currently selected UI language.
            if (_fontCollection == null)
                _fontCollection = SystemControl.FileControl.InitCustomFont(Resources.BebasNeue_Regular);
            if (_fontCollectionCyrillic == null)
                _fontCollectionCyrillic = SystemControl.FileControl.InitCustomFont(Resources.BebasNeue_Regular_RU);

            PrivateFontCollection activeFontCollection = (_currentLanguage == 'r') ? _fontCollectionCyrillic : _fontCollection;
            Font ThemeFont(float points) => UiFont(activeFontCollection.Families[0], points, cyrillic: _currentLanguage == 'r');
            _galleryCardFont = UiFont(_fontCollectionCyrillic.Families[0], 12, cyrillic: true);
            _archiveCardFont = UiFont(_fontCollection.Families[0], 12);

            Font = UiFont(Control.DefaultFont.FontFamily, Control.DefaultFont.Size);
            LabelSelectPathBackToStart.Font = UiFont(Font.FontFamily, 48);
            LabelSelectPathNextToMain.Font = LabelSelectPathBackToStart.Font;
            foreach (var help in new[] { _galleryHelpButton, _createHelpButton, _extractHelpButton })
                if (help != null) help.Font = UiFont(_fontCollection.Families[0], 21f);

            Font bebasNeueMainPage = ThemeFont(44),
                 bebasNeueMainPage2 = ThemeFont(30),
                 bebasNeueFullHeader = ThemeFont(25),

                 bebasNeueHead = ThemeFont(21),
                 bebasNeueUnder = ThemeFont(17),
                 bebasNeueButton16 = ThemeFont(16f),
                 bebasNeueZoom = ThemeFont(14.85f),
                 bebasNeueMedium = ThemeFont(13),

                 bebasNeue10 = ThemeFont(10f);


            ButtonStartKing.Font = bebasNeueMedium;
            ButtonStartWotr.Font = bebasNeueMedium;
            ButtonStartRt.Font = bebasNeueMedium;
            ButtonStartPoe.Font = bebasNeueMedium;
            ButtonStartPoed.Font = bebasNeueMedium;
            ButtonStartTyr.Font = bebasNeueMedium;
            ButtonStartW3.Font = bebasNeueMedium;
            LabelSelectPathTitle.Font = bebasNeueFullHeader;
            LabelSelectPathChoosePath.Font = bebasNeueUnder;
            LabelSelectPathResetPath.Font = bebasNeueUnder;
            LabelCreatePortrait.Font = bebasNeueMainPage;
            LabelExtract.Font = bebasNeueMainPage2;
            LabelBrowse.Font = bebasNeueMainPage2;
            LabelSettingsPage.Font = bebasNeueMainPage2;
            LabelExit.Font = bebasNeueMainPage2;
            LabelKingCreatePortraitLarge.Font = bebasNeueHead;
            LabelKingCreatePortraitMedium.Font = bebasNeueHead;
            LabelKingCreatePortraitSmall.Font = bebasNeueHead;
            LabelKingCreatePortraitSml2.Font = bebasNeueHead;
            ButtonKingCreateNewPortrait.Font = bebasNeueHead;
            ButtonKingCustomName.Font = ThemeFont(21 * 0.7f);
            ButtonKingBackToPathfinder.Font = bebasNeueHead;
            ButtonExtractAll.Font = bebasNeueHead;
            ButtonExtractSelected.Font = bebasNeueHead;
            ButtonExtractBack.Font = bebasNeueHead;
            ButtonExtractShowFolder.Font = bebasNeueHead;
            LabelGalleryTab.Font = bebasNeueHead;
            LabelGalleryNonPlayerTab.Font = bebasNeueHead;
            LabelGalleryCustomNpcTab.Font = bebasNeueHead;
            LabelGalleryCompanionsTab.Font = bebasNeueHead;
            LabelGalleryCharactersTab.Font = bebasNeueHead;
            ButtonGalleryBack.Font = bebasNeueHead;
            ButtonGalleryClone.Font = bebasNeueHead;
            ButtonGalleryChange.Font = bebasNeueHead;
            ButtonGalleryDelete.Font = bebasNeueHead;
            ButtonGalleryShowFolder.Font = bebasNeueHead;

            Font arialSmall = UiFont(FontFamily.GenericSansSerif, 8f);
            Font arialSmallUnderline = UiFont(FontFamily.GenericSansSerif, 8f, FontStyle.Underline);

            LabelSelectPathExplain.Font = UiFont(FontFamily.GenericSansSerif, 12f * 0.8f);
            LabelSelectPathSelected.Font = UiFont(FontFamily.GenericSansSerif, 8f * 1.5f);
            LabelMainPageFooter.Font = UiFont(FontFamily.GenericSansSerif, 8f, FontStyle.Italic);
            LabelExtractCounter.Font = arialSmall;
            LabelGalleryCredit.Font = arialSmall;
            LabelExtractClearSelection.Font = arialSmallUnderline;
            LabelExtractClose.Font = arialSmallUnderline;

            Font btnFont16 = bebasNeueButton16;
            Font btnFontZoom = bebasNeueZoom;

            var allPortraitButtons = new Button[] {
                ButtonKingLrgWeb, ButtonKingLrgLocal, ButtonKingLrgZoomIn, ButtonKingLrgZoomOut, ButtonKingLrgZoomReset,
                ButtonKingMedWeb, ButtonKingMedLocal, ButtonKingMedZoomIn, ButtonKingMedZoomOut, ButtonKingMedZoomReset,
                ButtonKingSmlWeb, ButtonKingSmlLocal, ButtonKingSmlZoomIn, ButtonKingSmlZoomOut, ButtonKingSmlZoomReset,
                ButtonKingSml2Web, ButtonKingSml2Local, ButtonKingSml2ZoomIn, ButtonKingSml2ZoomOut, ButtonKingSml2ZoomReset
            };
            foreach (var b in allPortraitButtons)
            {
                if (b == null) continue;
                b.Font = btnFont16;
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
                zb.Font = btnFontZoom;
            }

            Font hintFont = bebasNeue10;
            var hintLabels = new Label[] {
                LabelKingLrgHint, LabelKingMedHint, LabelKingSmlHint, LabelKingSml2Hint
            };
            foreach (var lbl in hintLabels)
            {
                if (lbl == null) continue;
                lbl.Font = hintFont;
            }
        }

        // Called from a dialog's Shown, after WinForms has already scaled it for the display's DPI
        // (AutoScaleMode.Font). Bounds take the rest of the window scale; explicitly set fonts are in
        // points, which the DPI already enlarges, so they take FontScale.
        internal void ScaleOwnedWindow(Form dialog)
        {
            SizeF designed = dialog.AutoScaleDimensions, actual = dialog.CurrentAutoScaleDimensions;
            float autoX = designed.Width > 0 && actual.Width > 0 ? actual.Width / designed.Width : 1f;
            float autoY = designed.Height > 0 && actual.Height > 0 ? actual.Height / designed.Height : 1f;
            var bounds = new SizeF(UiScale / autoX, UiScale / autoY);
            if (Math.Abs(bounds.Width - 1f) < 0.01f && Math.Abs(bounds.Height - 1f) < 0.01f && Math.Abs(FontScale - 1f) < 0.01f) return;

            dialog.AutoScaleMode = AutoScaleMode.None;
            dialog.Scale(bounds);
            var fontProperty = System.ComponentModel.TypeDescriptor.GetProperties(typeof(Control))["Font"];
            ScaleFonts(dialog);

            void ScaleFonts(Control control)
            {
                // Visit children first so inherited fonts pick up the new parent size once.
                foreach (Control child in control.Controls)
                    ScaleFonts(child);
                // Skip only fonts inherited from the parent; an explicitly set font is scaled
                // even when it happens to equal the parent's.
                if (control.Parent != null && !fontProperty.ShouldSerializeValue(control)) return;

                Font current = control.Font;
                var scaled = new Font(current.FontFamily, current.Size * FontScale, current.Style, current.Unit);
                control.Font = scaled;
                control.Disposed += (sender, args) => scaled.Dispose();
            }
        }

        private void TextInit()
        {
            Text = TextVariables.MAIN_MENU_TITLE;
            ButtonStartKing.Text = TextVariables.NAME_KING;
            ButtonStartWotr.Text = TextVariables.NAME_WOTR;
            ButtonStartRt.Text = TextVariables.NAME_ROGUE;
            ButtonStartPoe.Text = TextVariables.NAME_PILLARS;
            ButtonStartPoed.Text = TextVariables.NAME_DEADFIRE;
            ButtonStartTyr.Text = TextVariables.NAME_TYR;
            ButtonStartW3.Text = TextVariables.NAME_WASTE;
            LabelStartAuthor.Text = TextVariables.MAIN_MENU_AUTHOR;
            LabelSelectPathTitle.Text = TextVariables.NAME_KING;
            LabelSelectPathChoosePath.Text = TextVariables.BUTTON_CHOOSE;
            LabelSelectPathResetPath.Text = TextVariables.BUTTON_RESET;
            LabelCreatePortrait.Text = TextVariables.BUTTON_CREATE;
            LabelExtract.Text = TextVariables.BUTTON_EXTRACT;
            LabelBrowse.Text = TextVariables.BUTTON_BROWSE;
            LabelSettingsPage.Text = TextVariables.BUTTON_SETTINGS;
            LabelExit.Text = TextVariables.BUTTON_EXIT;

            // Slot tab names come from games.json; a slot the game lacks keeps the generic name.
            GameProfile tabProfile = GameTypes.TryGetValue(_gameSelected, out GameType tabGame) ? tabGame.Profile : null;
            string TabText(string slot, string fallbackKey) => ProfileText(tabProfile?.Slot(slot)?.Tab ?? fallbackKey);
            LabelKingCreatePortraitLarge.Text = TabText("LARGE", "BUTTON_KINGCREATEPAGELRG");
            LabelKingCreatePortraitMedium.Text = TabText("MEDIUM", "BUTTON_KINGCREATEPAGEMID");
            LabelKingCreatePortraitSmall.Text = TabText("SMALL", "BUTTON_KINGCREATEPAGESML");
            LabelKingCreatePortraitSml2.Text = TabText("SML2", "BUTTON_KINGCREATEPAGESML2");

            ButtonKingCreateNewPortrait.Text = TextVariables.BUTTON_CREATE_NEW;
            RefreshComparisonAppearance();
            RefreshCustomNameButtonText();
            ButtonKingBackToPathfinder.Text = TextVariables.BUTTON_BACK_TO_PATHFINDER;
            ButtonExtractAll.Text = TextVariables.BUTTON_EXTRACT_ALL;
            ButtonExtractSelected.Text = TextVariables.BUTTON_EXTRACT_SELECTED;
            ButtonExtractBack.Text = TextVariables.BUTTON_EXTRACT_BACK;
            ButtonExtractShowFolder.Text = TextVariables.BUTTON_EXTRACT_OPENFOLDER;
            LabelGalleryTab.Text = TextVariables.BUTTON_GALLERY;
            LabelGalleryNonPlayerTab.Text = TextVariables.LABEL_GALLERY_NONPLAYER;
            LabelGalleryCustomNpcTab.Text = TextVariables.LABEL_GALLERY_CUSTOMNPC;
            LabelGalleryCompanionsTab.Text = TextVariables.LABEL_GALLERY_COMPANIONS;
            LabelGalleryCharactersTab.Text = TextVariables.LABEL_GALLERY_CHARACTERS;
            ButtonGalleryBack.Text = TextVariables.BUTTON_GALLERY_BACK;
            ButtonGalleryClone.Text = TextVariables.BUTTON_GALLERY_CLONE;
            ButtonGalleryChange.Text = TextVariables.BUTTON_GALLERY_CHANGE;
            ButtonGalleryDelete.Text = TextVariables.BUTTON_GALLERY_DELETE;
            ButtonGalleryShowFolder.Text = TextVariables.BUTTON_GALLERY_SHOWFOLDER;

            LabelSelectPathExplain.Text = TextVariables.TEXT_EXPLAIN_PATH_KING;

            var webLocalButtons = new Button[] {
                ButtonKingLrgWeb, ButtonKingLrgLocal,
                ButtonKingMedWeb, ButtonKingMedLocal,
                ButtonKingSmlWeb, ButtonKingSmlLocal,
                ButtonKingSml2Web, ButtonKingSml2Local
            };
            foreach (var btn in webLocalButtons)
            {
                if (btn == null) continue;
                if (btn.Name != null && btn.Name.IndexOf("Web", StringComparison.OrdinalIgnoreCase) >= 0)
                    btn.Text = TextVariables.BUTTON_SELECT_WEB;
                else if (btn.Name != null && btn.Name.IndexOf("Local", StringComparison.OrdinalIgnoreCase) >= 0)
                    btn.Text = TextVariables.BUTTON_SELECT_LOCAL;
            }

            // Labels ending in an emoji (📁 🌐 🔄 ▉ ▞) draw a vector icon in its place; the theme
            // font has none, and how Windows substitutes them varies. A label without one stays text.
            foreach (var btn in webLocalButtons)
                if (btn != null) UiIcons.AttachText(btn, btn.Name.IndexOf("Web", StringComparison.OrdinalIgnoreCase) >= 0 ? UiIcon.Globe : UiIcon.Folder);
            UiIcons.AttachText(LabelSelectPathChoosePath, UiIcon.Folder);
            // Slot tabs (⍞ ⌻ ⌼ ▣) and the menu's hover marker (◈) start with a symbol: a vector icon replaces it.
            foreach (var leading in new[] { LabelKingCreatePortraitLarge, LabelKingCreatePortraitMedium, LabelKingCreatePortraitSmall,
                                            LabelKingCreatePortraitSml2, LabelCreatePortrait, LabelExtract, LabelBrowse, LabelSettingsPage, LabelExit })
                UiIcons.AttachLeading(leading);
            UiIcons.AttachText(LabelSelectPathResetPath, UiIcon.Refresh);
            UiIcons.AttachText(ButtonGalleryShowFolder, UiIcon.Folder);
            UiIcons.AttachText(ButtonExtractShowFolder, UiIcon.Folder);
            UiIcons.AttachText(ButtonExtractAll, UiIcon.ExtractAll);
            UiIcons.AttachText(ButtonExtractSelected, UiIcon.ExtractSelected);
            // "< Back", "Create +", "with name ✎", "Clone >", "Delete ✕": the symbol becomes a vector icon.
            // Gallery actions are also dimmed, not hidden, until a card is selected.
            foreach (var action in new Button[] { ButtonGalleryClone, ButtonGalleryChange, ButtonGalleryDelete,
                                                  ButtonGalleryBack, ButtonExtractBack, ButtonKingBackToPathfinder,
                                                  ButtonKingCreateNewPortrait, ButtonKingCustomName })
                UiIcons.AttachText(action);
            // The path page's arrows were ❮ ❯ in a system font.
            UiIcons.Attach(LabelSelectPathBackToStart, UiIcon.ChevronLeft,
                           UiIcons.WithoutLeadingSymbol(TextVariables.BUTTON_BACK_TO_PATHFINDER, out _), 1f);
            UiIcons.Attach(LabelSelectPathNextToMain, UiIcon.ChevronRight, null, 1f);

            // Zoom buttons draw vector icons (UiIcons): the theme font has no emoji glyphs.
            foreach (var zb in new Button[] { ButtonKingLrgZoomIn, ButtonKingMedZoomIn, ButtonKingSmlZoomIn, ButtonKingSml2ZoomIn })
                if (zb != null) UiIcons.Attach(zb, UiIcon.ZoomIn, TextVariables.ICON_ZOOM_IN);
            foreach (var zb in new Button[] { ButtonKingLrgZoomOut, ButtonKingMedZoomOut, ButtonKingSmlZoomOut, ButtonKingSml2ZoomOut })
                if (zb != null) UiIcons.Attach(zb, UiIcon.ZoomOut, TextVariables.ICON_ZOOM_OUT);
            foreach (var zb in new Button[] { ButtonKingLrgZoomReset, ButtonKingMedZoomReset, ButtonKingSmlZoomReset, ButtonKingSml2ZoomReset })
                if (zb != null) UiIcons.Attach(zb, UiIcon.ZoomReset, TextVariables.ICON_ZOOM_RESET);
        }

        private void LanguageFlagsInit()
        {
            const int flagWidth = 20;
            const int flagHeight = 13;
            const int flagGap = 3;

            // Each flag is a fully opaque rectangular bitmap sized exactly to its PictureBox, so there is
            // no background chip behind them — they sit flush against the top-right corner of the Form,
            // directly on top of whichever Dock=Fill page panel is currently showing.
            _flagEng = new PictureBox
            {
                Size = new Size(flagWidth, flagHeight),
                Location = new Point(ClientSize.Width - flagWidth * 3 - flagGap * 2, 0),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Image = Resources.eng_flag,
                SizeMode = PictureBoxSizeMode.StretchImage,
                Cursor = Cursors.Hand,
                Tag = 'e'
            };
            _flagDe = new PictureBox
            {
                Size = new Size(flagWidth, flagHeight),
                Location = new Point(ClientSize.Width - flagWidth * 2 - flagGap, 0),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Image = Resources.de_flag,
                SizeMode = PictureBoxSizeMode.StretchImage,
                Cursor = Cursors.Hand,
                Tag = 'd'
            };
            _flagRus = new PictureBox
            {
                Size = new Size(flagWidth, flagHeight),
                Location = new Point(ClientSize.Width - flagWidth, 0),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Image = Resources.rus_flag,
                SizeMode = PictureBoxSizeMode.StretchImage,
                Cursor = Cursors.Hand,
                Tag = 'r'
            };

            foreach (var flag in new[] { _flagEng, _flagDe, _flagRus })
            {
                flag.Click += FlagPictureBox_Click;
                flag.Paint += FlagPictureBox_Paint;
                Controls.Add(flag);
                flag.BringToFront();
            }

            RefreshFlagHighlight();
        }

        private void FlagPictureBox_Click(object sender, EventArgs e)
        {
            if (!(sender is PictureBox flag) || !(flag.Tag is char lang)) return;
            SetLanguage(lang);
        }

        private void FlagPictureBox_Paint(object sender, PaintEventArgs e)
        {
            if (!(sender is PictureBox flag) || !(flag.Tag is char lang)) return;
            if (lang == _currentLanguage)
            {
                using (var pen = new Pen(Color.White, 1))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, flag.Width - 1, flag.Height - 1);
                }
            }
        }

        private void RefreshFlagHighlight()
        {
            foreach (var flag in new[] { _flagEng, _flagDe, _flagRus })
                flag?.Invalidate();
        }

        // Profile of the given game, or Kingmaker's when no game is chosen yet (the earlier default).
        private static GameProfile ProfileOrDefault(char gameSelected)
        {
            return (GameTypes.TryGetValue(gameSelected, out GameType game) ? game : GameTypes['k']).Profile;
        }

        // A TextVariables string by the key games.json names, in the current UI language.
        private static string ProfileText(string key)
        {
            return TextVariables.ResourceManager.GetString(key, TextVariables.Culture);
        }

        private static string GetPathExplainText(char gameSelected) => ProfileText(ProfileOrDefault(gameSelected).Text.PathHelp);

        private static string GetGameDisplayName(char gameSelected) => ProfileText(ProfileOrDefault(gameSelected).Text.Name);

        // Longer names get a smaller size so they still fit the title area. The LabelStartXXX_Click
        // handlers set the same sizes directly.
        private static float GetGameTitleFontSize(char gameSelected) => ProfileOrDefault(gameSelected).TitleFontSize;

        private static string GetGalleryHelpText(char gameSelected) => ProfileText(ProfileOrDefault(gameSelected).Text.GalleryHelp);

        private void RefreshCustomNameButtonText()
        {
            ButtonKingCustomName.Text = string.IsNullOrEmpty(_customPortraitName)
                ? TextVariables.BUTTON_CUSTOM_NAME
                : _customPortraitName;
        }

        // Behaves exactly like ButtonKingCreateNewPortrait's own click, except it asks for a name first.
        // If the name is denied (cancelled, invalid, or a duplicate caught on re-check during creation),
        // ButtonKingAction_Create_Click's own early-return paths already show a MyMessageDialog and leave
        // the user on the Create Portrait page - nothing extra is needed here for that case.
        private void ButtonKingCustomName_Click(object sender, EventArgs e)
        {
            using (var dlg = new forms.MyNameDialog(_customPortraitName, IsCustomPortraitNameTaken))
            {
                dlg.StartPosition = FormStartPosition.CenterParent;
                if (dlg.ShowDialog(this) != DialogResult.OK)
                    return;

                _customPortraitName = dlg.ChosenName;
                RefreshCustomNameButtonText();
            }

            ButtonKingAction_Create_Click(sender, e);
        }

        // The "?" island at the bottom of the right column on the Gallery, Create and Extract pages,
        // under Back: a fixed design height (scaled with the window) stretched to the column width.
        // Runs before InitializeWindowSize, so the new rows and sizes are recorded and scaled like
        // designed ones. The rows above keep their indices.
        private void HelpButtonsInit()
        {
            _galleryHelpButton = NewHelpButton("ButtonGalleryHelp", () => GetGalleryHelpText(_gameSelected));
            AppendBottomRow(LayoutGalleryRight, _galleryHelpButton);
            _createHelpButton = NewHelpButton("ButtonCreateHelp", () => TextVariables.CREATE_HELP);
            AppendBottomRow(LayoutKingRight, _createHelpButton);
            _extractHelpButton = NewHelpButton("ButtonExtractHelp", () => TextVariables.EXTRACT_HELP);
            AppendBottomRow(LayoutExtractRight, _extractHelpButton);
        }

        // The menu footer takes its version from the assembly (AssemblyVersion in AssemblyInfo.cs),
        // and its two links are placed by finding their words, not by fixed character offsets.
        private void FooterInit()
        {
            Version v = typeof(MainForm).Assembly.GetName().Version;
            string version = v.Revision > 0 ? v.ToString(4) : v.Build > 0 ? v.ToString(3) : v.ToString(2);
            const string github = "GitHub", nexus = "NexusMods";
            string text = $"Portrait Manager v{version} © 2023-{Math.Max(2026, DateTime.Now.Year)} Zeight | {github} | {nexus}";
            LabelMainPageFooter.Text = text;
            LabelMainPageFooter.Links.Clear();
            LabelMainPageFooter.Links.Add(text.IndexOf(github, StringComparison.Ordinal), github.Length, "github");
            LabelMainPageFooter.Links.Add(text.IndexOf(nexus, StringComparison.Ordinal), nexus.Length, "nexus");
        }

        private Button NewHelpButton(string name, Func<string> text)
        {
            var button = new Button
            {
                Name = name,
                Size = new Size(140, 40),
                Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
                Margin = new Padding(0, 8, 0, 0),   // the gap to the island above it
                Text = "?",
                AccessibleName = "?",
                Font = UiFont(_fontCollection.Families[0], 21f),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                TabStop = false,
            };
            button.FlatAppearance.BorderSize = 1;
            button.Click += (s, e) =>
            {
                using (var dlg = new forms.MyMessageDialog(text(), TextVariables.DIALOG_TITLE_HELP))
                {
                    dlg.StartPosition = FormStartPosition.CenterParent;
                    dlg.ShowDialog(this);
                }
            };
            button.MouseEnter += PortraitButton_MouseEnter;
            button.MouseLeave += PortraitButton_MouseLeave;
            return button;
        }

        // Adds an AutoSize row under the table's rows and puts the control in it.
        private static void AppendBottomRow(TableLayoutPanel table, Control control)
        {
            table.SuspendLayout();
            int row = table.RowCount;
            table.RowCount++;
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            table.Controls.Add(control, 0, row);
            table.ResumeLayout();
        }

        /// <summary>
        /// Switches the active UI language. Not auto-detected: the user always picks it explicitly by
        /// clicking a flag, or it is restored from the previously chosen value in CoreSettings.
        /// Resolving the culture's satellite resource assembly (and, for Russian, the Cyrillic font)
        /// touches disk on first use, so that lookup happens on a background thread; only the resulting
        /// property assignments run back on the UI thread via Invoke.
        /// </summary>
        private void SetLanguage(char lang, bool persist = true)
        {
            if (lang == _currentLanguage) return;

            foreach (var flag in new[] { _flagEng, _flagDe, _flagRus })
                if (flag != null) flag.Enabled = false;
            Cursor priorCursor = Cursor;
            Cursor = Cursors.WaitCursor;

            var thread = new Thread(() =>
            {
                CultureInfo culture = lang == 'd' ? new CultureInfo("de")
                                     : lang == 'r' ? new CultureInfo("ru")
                                     : CultureInfo.InvariantCulture;

                // Forces the satellite resource assembly for this culture to load off the UI thread.
                TextVariables.ResourceManager.GetResourceSet(culture, true, true);

                void ApplyLanguage()
                {
                    _currentLanguage = lang;
                    TextVariables.Culture = culture;

                    FontInit();
                    TextInit();
                    LabelSelectPathTitle.Text = GetGameDisplayName(_gameSelected);
                    LabelSelectPathTitle.Font = UiFont(LabelSelectPathTitle.Font.FontFamily, GetGameTitleFontSize(_gameSelected), cyrillic: _currentLanguage == 'r');
                    LabelSelectPathExplain.Text = GetPathExplainText(_gameSelected);
                    UpdatePortraitButtonsStyle();
                    RefreshFlagHighlight();
                    ReleaseUnusedUiFonts();

                    if (persist)
                    {
                        CoreSettings.Default.Language = lang;
                        CoreSettings.Default.Save();
                    }

                    Cursor = priorCursor;
                    foreach (var flag in new[] { _flagEng, _flagDe, _flagRus })
                        if (flag != null) flag.Enabled = true;
                }

                if (IsHandleCreated)
                    Invoke((MethodInvoker)ApplyLanguage);
            })
            { IsBackground = true };
            thread.Start();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams handleParam = base.CreateParams;
                handleParam.ExStyle |= 0x02000000;
                return handleParam;
            }
        }

        public MainForm()
        {
            InitializeComponent();
            InitializeSideBySideEditor();
            Disposed += (sender, args) =>
            {
                foreach (Font font in _uiFonts.Values) font.Dispose();
            };
            _defaultAppIcon = Icon;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
            SetStyle(ControlStyles.Selectable, false);
            Application.AddMessageFilter(this);
        }
    }
}
