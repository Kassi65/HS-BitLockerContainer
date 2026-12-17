using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HubeSoft.Design;
using static HubeSoft.BitLockerContainer.Texte;

namespace HubeSoft.BitLockerContainer
{
    public enum Operation { Erstellen, Oeffnen, Schliessen, Schuetzen }

    public enum Outcome { Laeuft, Erfolgreich, Fehler, Abgebrochen }

    /// <summary>
    /// Aufzeichnung eines Vorgangs für das Protokoll. Sie nimmt bewusst nur Angaben ohne Geheimnisse auf:
    /// Zugangscode und Wiederherstellungsschlüssel kommen hier nie hinein, nur die Kennung des Schlüssels.
    /// </summary>
    public sealed class OperationLog
    {
        private readonly List<(DateTime Time, Func<string> Text)> steps = new List<(DateTime, Func<string>)>();
        private readonly List<(string LabelKey, string Value)> details = new List<(string, string)>();

        public OperationLog(Operation operation, string containerPath)
        {
            Operation = operation;
            ContainerPath = containerPath;
            Start = DateTime.Now;
        }

        public Operation Operation { get; }
        public string ContainerPath { get; }
        public DateTime Start { get; }
        public DateTime End { get; private set; }
        public Outcome Outcome { get; private set; } = Outcome.Laeuft;
        public string ErrorText { get; private set; }

        public IReadOnlyList<(DateTime Time, Func<string> Text)> Steps => steps;
        public IReadOnlyList<(string LabelKey, string Value)> Details => details;

        /// <summary>Angabe zum Vorgang (Größe, Dateisystem …). Nie für Geheimnisse verwenden.</summary>
        public void Detail(string labelKey, string value) => details.Add((labelKey, value));

        /// <summary>Arbeitsschritt mit Uhrzeit.</summary>
        public void Step(string key, params object[] values) =>
            steps.Add((DateTime.Now, () => values.Length == 0 ? T(key) : F(key, values)));

        public void Finish(Outcome outcome, string errorText = null)
        {
            Outcome = outcome;
            ErrorText = errorText;
            End = DateTime.Now;
        }
    }

    /// <summary>
    /// Protokoll je Vorgang als Textdatei in %LOCALAPPDATA%\HubeSoft\HS-BitLockerContainer\Protokolle
    /// (Name: Datum_Uhrzeit_Vorgang.txt). Es werden höchstens <see cref="Keep"/> Protokolle aufbewahrt.
    /// </summary>
    public static class ContainerLog
    {
        /// <summary>Fehlertext für Meldung und Protokoll; Ausnahmen ohne Text (z. B. von WMI) mit Typ und Fehlercode.</summary>
        public static string Describe(Exception ex)
        {
            if (ex == null) return "";
            if (!string.IsNullOrWhiteSpace(ex.Message)) return ex.Message;
            string code = ex is System.Management.ManagementException me ? me.ErrorCode.ToString() : "0x" + ex.HResult.ToString("X8");
            return $"{ex.GetType().Name} ({code})" + (ex.InnerException != null ? ": " + Describe(ex.InnerException) : "");
        }

        public const int Keep = 200;

        /// <summary>Schreibt das Protokoll und liefert den Pfad (null, wenn das Schreiben scheitert).</summary>
        public static string Write(OperationLog log, string folder = null)
        {
            try
            {
                folder = folder ?? AppInfo.LogFolder;
                Directory.CreateDirectory(folder);
                string name = log.Operation.ToString();
                string stamp = log.Start.ToString("yyyy-MM-dd_HH-mm-ss");
                string file = Path.Combine(folder, $"{stamp}_{name}.txt");
                for (int i = 2; File.Exists(file); i++) file = Path.Combine(folder, $"{stamp}_{name}_{i}.txt");
                File.WriteAllText(file, Text(log), new UTF8Encoding(true));
                Cleanup(folder);
                return file;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return null;
            }
        }

        public static string Text(OperationLog log)
        {
            var sb = new StringBuilder();
            string title = F("Log_Titel", AppInfo.Name, AppInfo.Version);
            sb.Append(title).Append("\r\n").Append(new string('=', title.Length)).Append("\r\n");
            Line(sb, T("Log_Vorgang"), T("Log_Op_" + log.Operation));
            Line(sb, T("Log_Container"), log.ContainerPath ?? "–");
            Line(sb, T("Log_Windows"), $"{BitLocker.ProductName} ({BitLocker.EditionId}), {Environment.OSVersion.Version}");
            Line(sb, T("Log_Gestartet"), log.Start.ToString("G", Sprache.Kultur));
            if (log.End != default)
            {
                Line(sb, T("Log_Beendet"), log.End.ToString("G", Sprache.Kultur));
                Line(sb, T("Log_Dauer"), Format.Duration(log.End - log.Start));
            }
            foreach (var d in log.Details) Line(sb, T(d.LabelKey), d.Value);
            sb.Append("\r\n").Append(T("Log_Schritte")).Append("\r\n");
            foreach (var s in log.Steps)
                sb.Append("  ").Append(s.Time.ToString("T", Sprache.Kultur)).Append("  ").Append(s.Text()).Append("\r\n");
            sb.Append("\r\n").Append(F("Log_Ergebnis", T("Log_Ausgang_" + log.Outcome))).Append("\r\n");
            if (!string.IsNullOrEmpty(log.ErrorText)) sb.Append("  ").Append(log.ErrorText.Trim()).Append("\r\n");
            sb.Append("\r\n").Append(T("Log_KeineGeheimnisse")).Append("\r\n");
            return sb.ToString();
        }

        private static void Line(StringBuilder sb, string label, string value) =>
            sb.Append((label + ":").PadRight(26)).Append(value).Append("\r\n");

        /// <summary>Neuestes Protokoll (oder null).</summary>
        public static string Latest(string folder = null)
        {
            folder = folder ?? AppInfo.LogFolder;
            if (!Directory.Exists(folder)) return null;
            return new DirectoryInfo(folder).GetFiles("*.txt").OrderByDescending(f => f.LastWriteTimeUtc).FirstOrDefault()?.FullName;
        }

        internal static void Cleanup(string folder)
        {
            foreach (FileInfo f in new DirectoryInfo(folder).GetFiles("*.txt").OrderByDescending(f => f.LastWriteTimeUtc).Skip(Keep))
                try { f.Delete(); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }
}
