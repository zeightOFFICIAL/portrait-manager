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

    This program is free software; you can redistribute it and/or modify
    it under the terms of the GNU General Public License as published by
    the Free Software Foundation; either version 2 of the License, or
    (at your option) any later version.

    This program is distributed in the hope that it will be useful,
    but WITHOUT ANY WARRANTY; without even the implied warranty of
    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
    GNU General Public License for more details.

    You should have received a copy of the GNU General Public License along
    with this program; if not, write to the Free Software Foundation, Inc.,
    51 Franklin Street, Fifth Floor, Boston, MA 02110-1301 USA.

    GPL-2.0 license terms are listed in LICENSE file.
    This is a license header for this project.

    Contact artemsaganenko@hotmail.com considering
    cooperation and copyright rights.
*/


using System;
using System.Windows.Forms;
using PortraitManager.sources;

namespace PortraitManager
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
                AppLog.Error("Unhandled exception" + (e.IsTerminating ? " (terminating)" : ""), e.ExceptionObject as Exception);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += OnThreadException;

            // Before anything reads CoreSettings (MainForm's static fields do).
            SettingsMigration.Run();
            PortraitPack.DeleteAbandoned();
            AppLog.Info($"Started {Application.ProductVersion} on {Environment.OSVersion}, {(Environment.Is64BitProcess ? "64" : "32")}-bit");

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }

        // An error on the UI thread is reported (and logged in Debug), and the app keeps running, as it did
        // with WinForms' own error dialog (which offered Continue).
        private static void OnThreadException(object sender, System.Threading.ThreadExceptionEventArgs e)
        {
            AppLog.Error("Unhandled UI exception", e.Exception);
            try
            {
                string text = string.Format(Properties.TextVariables.MESG_UNEXPECTED_ERROR, e.Exception.Message);
#if DEBUG
                text += "\n\n" + AppLog.Folder;
#endif
                using (var dlg = new forms.MyMessageDialog(text))
                {
                    dlg.StartPosition = FormStartPosition.CenterParent;
                    dlg.ShowDialog(Form.ActiveForm);
                }
            }
            catch (Exception ex) { AppLog.Error("Could not show the error dialog", ex); }
        }
    }
}
