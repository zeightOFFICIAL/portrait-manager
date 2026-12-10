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
using PortraitManager.Properties;
using System;
using System.Drawing;
using System.Drawing.Text;
using System.Windows.Forms;

namespace PortraitManager.forms
{
    public partial class MyMessageDialog : Form
    {
        private PrivateFontCollection _fontCollection;

        // title: the heading above the message; null for the generic "Notice".
        public MyMessageDialog(string message, string title = null)
        {
            InitializeComponent();
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            SetStyle(ControlStyles.Selectable, false);
            Shown += MyMessageDialog_Shown;

            FontInit();
            TextInit();
            LabelMesg.Text = message;
            InsertTitle(this, LayoutRoot, title ?? TextVariables.DIALOG_TITLE_MESSAGE, _fontCollection.Families[0]);

            Focus();
        }

        // The name and web dialogs wrap their text box in a 1 px white frame. A single-line text box
        // is as tall as its font needs, taller than the designed frame, which cut off its bottom edge;
        // the frame follows the box instead, including when the dialog is scaled with the window.
        internal static void FitTextBorder(Panel frame, TextBox box)
        {
            void Fit()
            {
                frame.Padding = new Padding(1);
                frame.Height = box.PreferredHeight + 2;
            }
            box.FontChanged += (s, e) => Fit();
            Fit();
        }

        // Title, body, buttons, as in the name and web dialogs: a title row in the theme font is
        // put above the root table's rows, and the dialog grows by its height so the body keeps its room.
        internal static void InsertTitle(Form dialog, TableLayoutPanel root, string text, FontFamily family)
        {
            var title = new Label
            {
                Name = "LabelTitle",
                Text = text,
                AutoSize = true,
                Anchor = AnchorStyles.None,
                BackColor = Color.Transparent,
                ForeColor = Color.White,
                Font = new Font(family, 18f),
                Margin = new Padding(0, 0, 0, 6),
            };
            root.SuspendLayout();
            root.RowCount += 1;
            root.RowStyles.Insert(0, new RowStyle(SizeType.AutoSize));
            foreach (Control child in root.Controls) root.SetRow(child, root.GetRow(child) + 1);
            root.Controls.Add(title, 1, 0);
            root.ResumeLayout();
            dialog.Height += title.PreferredHeight + title.Margin.Vertical;
        }

        private void FontInit()
        {
            _fontCollection = SystemControl.FileControl.InitCustomFont(Resources.BebasNeue_Regular);
            var family = _fontCollection.Families[0];

            LabelMesg.Font = new Font(FontFamily.GenericSansSerif, 14.4f);
            ButtonClose.Font = new Font(family, 16f);
        }

        private void TextInit()
        {
            ButtonClose.Text = TextVariables.DIALOG_BUTTON_CLOSE;
        }

        private void MyMessageDialog_FormClosing(object sender, FormClosingEventArgs e)
        {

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

        private void MyMessageDialog_FormClosed(object sender, FormClosedEventArgs e)
        {
            Dispose();
        }

        private void ButtonClose_MouseEnter(object sender, System.EventArgs e)
        {
            if (sender is Button btn) { btn.BackColor = Color.White; btn.ForeColor = Color.Black; }
        }

        private void ButtonClose_MouseLeave(object sender, System.EventArgs e)
        {
            if (sender is Button btn && btn.Enabled) { btn.BackColor = Color.Black; btn.ForeColor = Color.White; }
        }

        private void MyMessageDialog_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Escape)
                Close();
        }

        private void MyMessageDialog_Shown(object sender, EventArgs e)
        {
            try
            {
                Form anchor = Owner;
                while (anchor != null && anchor.Owner != null)
                    anchor = anchor.Owner;

                if (anchor == null)
                {
                    foreach (Form f in Application.OpenForms)
                    {
                        anchor = f;
                        break;
                    }
                }

                if (anchor != null)
                {
                    if (anchor is MainForm main) main.ScaleOwnedWindow(this);
                    Width = anchor.ClientSize.Width;
                    Left = anchor.PointToScreen(Point.Empty).X;
                }
                FitMessageHeight();
            }
            catch { }
        }

        // The designed height holds a short notice. A longer text (the page help) grows the dialog,
        // keeping a line's worth of room around it, and the dialog stays centered where it was placed.
        private void FitMessageHeight()
        {
            LayoutRoot.PerformLayout();
            int need = LabelMesg.GetPreferredSize(new Size(LabelMesg.Width, 0)).Height + LabelMesg.Font.Height;
            if (need <= LabelMesg.Height) return;
            int grow = need - LabelMesg.Height;
            Height += grow;
            Top -= grow / 2;
        }
    }
}
