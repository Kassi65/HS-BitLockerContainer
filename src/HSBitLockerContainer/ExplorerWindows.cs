using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace HubeSoft.BitLockerContainer
{
    /// <summary>
    /// Explorer-Fenster, die ein Laufwerk anzeigen, schließen – sonst hält der Explorer das Laufwerk offen
    /// und BitLocker kann es nicht ohne Erzwingen sperren (das Programm öffnet nach dem Entsperren selbst eines).
    /// Über Shell.Application (ShellWindows); auf dem UI-Thread (STA) aufrufen.
    /// </summary>
    internal static class ExplorerWindows
    {
        /// <returns>Anzahl der geschlossenen Fenster.</returns>
        public static int CloseFor(string drive)
        {
            if (string.IsNullOrEmpty(drive)) return 0;
            string root = drive.TrimEnd('\\') + "\\";
            int closed = 0;
            try
            {
                Type type = Type.GetTypeFromProgID("Shell.Application");
                if (type == null) return 0;
                object shell = Activator.CreateInstance(type);
                object windows = Call(shell, "Windows");
                int count = (int)Get(windows, "Count");
                for (int i = count - 1; i >= 0; i--)
                {
                    try
                    {
                        object window = Call(windows, "Item", i);
                        if (window == null) continue;
                        object folder = Get(Get(window, "Document"), "Folder");
                        string path = Get(Get(folder, "Self"), "Path") as string;
                        if (path == null || !(path + "\\").StartsWith(root, StringComparison.OrdinalIgnoreCase)) continue;
                        Call(window, "Quit");
                        closed++;
                    }
                    catch (Exception) { /* Fenster ohne Ordneransicht (z. B. Internet-Seite) oder schon geschlossen */ }
                }
            }
            catch (Exception) { /* ohne Shell-Zugriff bleibt die Rückfrage „trotzdem schließen?“ */ }
            return closed;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern void SHChangeNotify(int eventId, uint flags, string item1, IntPtr item2);
        private const int SHCNE_DRIVEADD = 0x100;
        private const uint SHCNF_PATHW = 0x0005, SHCNF_FLUSH = 0x1000;

        /// <summary>
        /// Zeigt ein gerade eingebundenes Laufwerk im Explorer. Ohne Hinweis an die Shell kennt der (nicht erhöhte)
        /// Explorer den neuen Buchstaben noch nicht und öffnet stattdessen „Start“.
        /// </summary>
        public static async Task ShowNewDriveAsync(string drive)
        {
            string root = drive.TrimEnd('\\') + "\\";
            SHChangeNotify(SHCNE_DRIVEADD, SHCNF_PATHW | SHCNF_FLUSH, root, IntPtr.Zero);
            for (int i = 0; i < 20 && !Directory.Exists(root); i++) await Task.Delay(150);
            await Task.Delay(300);
            Process.Start(new ProcessStartInfo("explorer.exe", "\"" + root + "\"") { UseShellExecute = true });
        }

        private static object Get(object o, string name) =>
            o?.GetType().InvokeMember(name, BindingFlags.GetProperty, null, o, null);

        private static object Call(object o, string name, params object[] args) =>
            o?.GetType().InvokeMember(name, BindingFlags.InvokeMethod, null, o, args);
    }
}
