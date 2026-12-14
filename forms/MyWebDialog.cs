using PortraitManager.Properties;
using System;
using System.Drawing;
using System.Drawing.Text;
using System.Windows.Forms;
using PortraitManager.sources;

namespace PortraitManager.forms
{
    public partial class MyWebDialog : Form
    {
        private PrivateFontCollection _fontCollection;
        public Image DownloadedImage { get; private set; }
        private System.Threading.CancellationTokenSource _download;   // the running download, if any

        public MyWebDialog()
        {
            InitializeComponent();
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            SetStyle(ControlStyles.Selectable, false);
            Shown += MyWebDialog_Shown;

            FontInit();
            TextInit();
            TextBoxURL.Select();

            var tipLabel = new Label
            {
                ForeColor = Color.Gray,
                BackColor = Color.Transparent,
                AutoSize = false,
                Size = new Size(ClientSize.Width - 32, 20),
                Location = new Point(16, ClientSize.Height - 26),
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font(FontFamily.GenericSansSerif, 8.5f)
            };
            tipLabel.Text = TextVariables.WEBDIALOG_TIP;
            Controls.Add(tipLabel);
        }

        private void MyWebDialog_Shown(object sender, EventArgs e)
        {
            try
            {
                Form anchor = Owner;
                while (anchor != null && anchor.Owner != null)
                    anchor = anchor.Owner;
                if (anchor != null)
                {
                    if (anchor is MainForm main) main.ScaleOwnedWindow(this);
                    Width = anchor.ClientSize.Width;
                    Left = anchor.PointToScreen(System.Drawing.Point.Empty).X;
                }
            }
            catch { }
        }

        public MyWebDialog(string message) : this() { }

        public string URL => TextBoxURL?.Text?.Trim();

        private void FontInit()
        {
            _fontCollection = SystemControl.FileControl.InitCustomFont(Resources.BebasNeue_Regular);

            try
            {
                var family = _fontCollection.Families[0];

                LabelTitle.Font    = new Font(family, 18f);
                LabelHint.Font     = new Font(FontFamily.GenericSansSerif, 10f);
                TextBoxURL.Font    = new Font(FontFamily.GenericSansSerif, 19.25f);
                ButtonOK.Font      = new Font(family, 14f);
                ButtonCancel.Font  = new Font(family, 14f);
            }
            catch { }
            MyMessageDialog.FitTextBorder(PanelTextBorder, TextBoxURL);
        }

        private void TextInit()
        {
            LabelTitle.Text   = TextVariables.WEBDIALOG_TITLE;
            LabelHint.Text    = TextVariables.WEBDIALOG_HINT;
            ButtonOK.Text     = TextVariables.WEBDIALOG_BUTTON_LOAD;
            ButtonCancel.Text = TextVariables.WEBDIALOG_BUTTON_CANCEL;
        }

        private static bool IsUrlSafe(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;
            if (url.Length > 2048) return false;
            if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                return false;
            foreach (char c in url)
            {
                if (char.IsControl(c) || char.IsWhiteSpace(c)) return false;
            }
            return true;
        }

        private void TextBoxURL_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.Text) ||
                e.Data.GetDataPresent(DataFormats.UnicodeText) ||
                (LinuxSupport.IsWine && LinuxSupport.ReadBrowserLink(e.Data) != null))
            {
                e.Effect = DragDropEffects.Copy;
            }
            else
            {
                e.Effect = DragDropEffects.None;
            }
        }

        private void TextBoxURL_DragDrop(object sender, DragEventArgs e)
        {
            string text = e.Data.GetData(DataFormats.UnicodeText) as string
                       ?? e.Data.GetData(DataFormats.Text) as string
                       ?? (LinuxSupport.IsWine ? LinuxSupport.ReadBrowserLink(e.Data) : null);
            if (!string.IsNullOrWhiteSpace(text))
            {
                TextBoxURL.Text = text.Trim();
                TextBoxURL.SelectAll();
            }
        }

        // Downloads off the UI thread; while it runs the Load button is disabled and Cancel,
        // Esc or closing the dialog stops it. The server's content type and the decoder decide
        // whether the link is an image, not its extension (many end in .php or have none).
        private async void ButtonOK_Click(object sender, EventArgs e)
        {
            if (_download != null) return;
            string url = TextBoxURL?.Text?.Trim();

            if (string.IsNullOrWhiteSpace(url))
            {
                ShowError(TextVariables.WEBDIALOG_ERR_EMPTY_URL);
                return;
            }

            if (!IsUrlSafe(url) || !Uri.IsWellFormedUriString(url, UriKind.Absolute))
            {
                ShowError(TextVariables.WEBDIALOG_ERR_INVALID_URL);
                return;
            }

            var download = new System.Threading.CancellationTokenSource();
            _download = download;
            ButtonOK.Enabled = false;
            UseWaitCursor = true;
            try
            {
                byte[] data = await ImageLoading.DownloadAsync(url, download.Token);
                DownloadedImage = ImageLoading.FromBytes(data);
                if (download.IsCancellationRequested || IsDisposed) return;
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                AppLog.Warn($"Could not load the image link {url}", ex);
                if (!download.IsCancellationRequested && !IsDisposed)
                    ShowError(ImageLoading.Describe(ex, TextVariables.WEBDIALOG_ERR_LOAD_EXCEPTION));
            }
            finally
            {
                _download = null;
                download.Dispose();
                if (!IsDisposed)
                {
                    ButtonOK.Enabled = true;
                    UseWaitCursor = false;
                }
            }
        }

        private void ShowError(string message)
        {
            try
            {
                using (var dlg = new MyMessageDialog(message))
                {
                    dlg.StartPosition = FormStartPosition.CenterParent;
                    dlg.ShowDialog(this);
                }
            }
            catch
            {
                MessageBox.Show(this, message, TextVariables.DIALOG_TITLE_ERROR, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void Button_MouseEnter(object sender, EventArgs e)
        {
            if (sender is Button btn) { btn.BackColor = Color.White; btn.ForeColor = Color.Black; }
        }

        private void Button_MouseLeave(object sender, EventArgs e)
        {
            if (sender is Button btn && btn.Enabled) { btn.BackColor = Color.Black; btn.ForeColor = Color.White; }
        }

        private void MyWebDialog_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)  { e.Handled = true; ButtonOK_Click(sender, e); }
            else if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); }
        }

        private void MyWebDialog_FormClosing(object sender, FormClosingEventArgs e)
        {
            _download?.Cancel();   // Cancel, Esc and the close box all stop a running download

            Form root = Owner;
            while (root != null && root.Owner != null)
                root = root.Owner;

            if (root != null)
            {
                if (root.WindowState == FormWindowState.Minimized)
                    root.WindowState = FormWindowState.Normal;
                root.Activate();
            }
        }

        private void MyWebDialog_FormClosed(object sender, FormClosedEventArgs e)
        {
            Dispose();
        }
    }
}
