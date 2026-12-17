using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace HubeSoft.BitLockerContainer
{
    /// <summary>
    /// Virtuelle Festplatten (VHDX) über die Windows-API virtdisk.dll: anlegen, anhängen, abhängen.
    /// Alle Aufrufe außer <see cref="IsAttached"/> brauchen Administratorrechte.
    /// </summary>
    public static class VirtualDisk
    {
        /// <summary>Fortschritt beim Anlegen (0–1); null = unbekannt.</summary>
        public delegate void ProgressHandler(double? fraction);

        /// <summary>
        /// Legt eine neue VHDX-Datei an. <paramref name="fixedSize"/> = gesamten Platz sofort belegen
        /// (dauert je nach Datenträger Minuten, mit Fortschritt). Bei Abbruch oder Fehler wird die
        /// angefangene Datei gelöscht.
        /// </summary>
        public static void Create(string path, ulong sizeBytes, bool fixedSize, ProgressHandler progress, CancellationToken token)
        {
            var type = new VirtualStorageType { DeviceId = VIRTUAL_STORAGE_TYPE_DEVICE_VHDX, VendorId = VendorMicrosoft };

            // CREATE_VIRTUAL_DISK_PARAMETERS, Version 2 (x64): Version @0, Union @8:
            // UniqueId @8, MaximumSize @24, BlockSize @32, SectorSize @36, PhysicalSectorSize @40 … (Rest 0)
            IntPtr parameters = Alloc(256);
            IntPtr overlapped = Alloc(32);
            using (var done = new ManualResetEvent(false))
            {
                try
                {
                    Marshal.WriteInt32(parameters, 0, 2);
                    Marshal.WriteInt64(parameters, 24, (long)sizeBytes);
                    Marshal.WriteIntPtr(overlapped, 24, done.SafeWaitHandle.DangerousGetHandle());   // hEvent

                    int flags = fixedSize ? CREATE_VIRTUAL_DISK_FLAG_FULL_PHYSICAL_ALLOCATION : 0;
                    int rc = CreateVirtualDisk(ref type, path, 0, IntPtr.Zero, flags, 0, parameters, overlapped, out SafeFileHandle handle);
                    if (rc != 0 && rc != ERROR_IO_PENDING) throw Error(rc, "Fehler_VhdAnlegen");
                    using (handle)
                    {
                        if (rc == ERROR_IO_PENDING) Wait(handle, overlapped, done, progress, token);
                    }
                }
                catch
                {
                    TryDelete(path);
                    throw;
                }
                finally
                {
                    Marshal.FreeHGlobal(parameters);
                    Marshal.FreeHGlobal(overlapped);
                }
            }
            progress?.Invoke(1);
        }

        /// <summary>Wartet auf das Ende eines asynchronen Vorgangs; bricht ihn bei Bedarf ab.</summary>
        private static void Wait(SafeFileHandle handle, IntPtr overlapped, ManualResetEvent done, ProgressHandler progress, CancellationToken token)
        {
            bool canceled = false;
            while (!done.WaitOne(200))
            {
                if (GetVirtualDiskOperationProgress(handle, overlapped, out VirtualDiskProgress p) == 0 && p.CompletionValue > 0)
                    progress?.Invoke((double)p.CurrentValue / p.CompletionValue);
                if (token.IsCancellationRequested && !canceled)
                {
                    canceled = true;
                    CancelIoEx(handle, overlapped);
                }
            }
            if (GetOverlappedResult(handle, overlapped, out _, false)) return;
            int rc = Marshal.GetLastWin32Error();
            if (canceled || rc == ERROR_OPERATION_ABORTED) throw new OperationCanceledException(token);
            throw Error(rc, "Fehler_VhdAnlegen");
        }

        /// <summary>Öffnet die VHD(X)-Datei für Anhängen, Abhängen und Abfragen.</summary>
        private static SafeFileHandle Open(string path, string errorKey)
        {
            var type = new VirtualStorageType();   // Typ aus der Dateiendung (.vhd oder .vhdx)
            IntPtr parameters = Alloc(64);
            try
            {
                Marshal.WriteInt32(parameters, 0, 2);   // OPEN_VIRTUAL_DISK_PARAMETERS Version 2, Rest 0
                int rc = OpenVirtualDisk(ref type, path, 0, 0, parameters, out SafeFileHandle handle);
                if (rc != 0) throw Error(rc, errorKey);
                return handle;
            }
            finally { Marshal.FreeHGlobal(parameters); }
        }

        /// <summary>
        /// Hängt die Datei als Datenträger an. Er bleibt angehängt, bis <see cref="Detach"/> ihn abhängt
        /// (oder Windows neu startet). Liefert die Datenträgernummer.
        /// <paramref name="noDriveLetter"/>: Windows vergibt keine Laufwerksbuchstaben von selbst. Beim Erstellen nötig,
        /// sonst erscheint die neue, noch unformatierte Partition kurz als Laufwerk und der Explorer fragt
        /// „Datenträger formatieren?“. Den Buchstaben setzt dann DiskSetup nach dem Formatieren.
        /// </summary>
        public static int Attach(string path, bool noDriveLetter = false)
        {
            using (SafeFileHandle handle = Open(path, "Fehler_VhdAnhaengen"))
            {
                if (TryGetDiskNumber(handle, out int number)) return number;   // bereits angehängt
                IntPtr parameters = Alloc(16);
                try
                {
                    Marshal.WriteInt32(parameters, 0, 1);   // ATTACH_VIRTUAL_DISK_PARAMETERS Version 1
                    int rc = AttachVirtualDisk(handle, IntPtr.Zero,
                        ATTACH_VIRTUAL_DISK_FLAG_PERMANENT_LIFETIME | (noDriveLetter ? ATTACH_VIRTUAL_DISK_FLAG_NO_DRIVE_LETTER : 0), 0, parameters, IntPtr.Zero);
                    if (rc != 0) throw Error(rc, "Fehler_VhdAnhaengen");
                }
                finally { Marshal.FreeHGlobal(parameters); }

                // Die Datenträgernummer steht manchmal erst kurz nach dem Anhängen fest
                for (int i = 0; i < 50; i++)
                {
                    if (TryGetDiskNumber(handle, out number)) return number;
                    Thread.Sleep(100);
                }
                throw new ContainerException("Fehler_KeineDatentraegernummer");
            }
        }

        /// <summary>Hängt den Datenträger ab. Ist er nicht angehängt, passiert nichts.</summary>
        public static void Detach(string path)
        {
            using (SafeFileHandle handle = Open(path, "Fehler_VhdAbhaengen"))
            {
                int rc = DetachVirtualDisk(handle, 0, 0);
                if (rc != 0 && rc != ERROR_NOT_READY && rc != ERROR_DEV_NOT_EXIST) throw Error(rc, "Fehler_VhdAbhaengen");
            }
        }

        /// <summary>Datenträgernummer, wenn die Datei angehängt ist; sonst null (auch, wenn sie fehlt oder gesperrt ist).</summary>
        public static int? AttachedDiskNumber(string path)
        {
            try
            {
                using (SafeFileHandle handle = Open(path, "Fehler_VhdAnhaengen"))
                    return TryGetDiskNumber(handle, out int number) ? number : (int?)null;
            }
            catch (ContainerException) { return null; }
        }

        public static bool IsAttached(string path) => AttachedDiskNumber(path).HasValue;

        private static bool TryGetDiskNumber(SafeFileHandle handle, out int number)
        {
            number = -1;
            var buffer = new StringBuilder(260);
            int size = buffer.Capacity * 2;
            if (GetVirtualDiskPhysicalPath(handle, ref size, buffer) != 0) return false;
            Match m = Regex.Match(buffer.ToString(), @"PhysicalDrive(\d+)$", RegexOptions.IgnoreCase);   // \\.\PhysicalDrive3
            return m.Success && int.TryParse(m.Groups[1].Value, out number);
        }

        private static void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        /// <summary>Fehler mit der Meldung von Windows (in der Sprache von Windows) und dem Code.</summary>
        internal static Exception Error(int code, string key)
        {
            switch (code)
            {
                case ERROR_OPERATION_ABORTED:
                case ERROR_CANCELLED:
                    return new OperationCanceledException();
                case ERROR_SHARING_VIOLATION:
                    return new ContainerException("Fehler_DateiInBenutzung");
                case ERROR_FILE_NOT_FOUND:
                case ERROR_PATH_NOT_FOUND:
                    return new ContainerException("Fehler_DateiFehlt");
                case ERROR_FILE_EXISTS:
                    return new ContainerException("Fehler_DateiVorhanden");
                case ERROR_DISK_FULL:
                    return new ContainerException("Fehler_KeinPlatz");
                default:
                    return new ContainerException(key, new Win32Exception(code).Message, "0x" + code.ToString("X8"));
            }
        }

        private static IntPtr Alloc(int size)
        {
            IntPtr p = Marshal.AllocHGlobal(size);
            for (int i = 0; i < size; i++) Marshal.WriteByte(p, i, 0);
            return p;
        }

        // ------------------------------------------------------------------ Windows-API

        private const int VIRTUAL_STORAGE_TYPE_DEVICE_VHDX = 3;
        private static readonly Guid VendorMicrosoft = new Guid("EC984AEC-A0F9-47e9-901F-71415A66345B");
        private const int CREATE_VIRTUAL_DISK_FLAG_FULL_PHYSICAL_ALLOCATION = 0x1;
        private const int ATTACH_VIRTUAL_DISK_FLAG_NO_DRIVE_LETTER = 0x2;
        private const int ATTACH_VIRTUAL_DISK_FLAG_PERMANENT_LIFETIME = 0x4;

        private const int ERROR_FILE_NOT_FOUND = 2;
        private const int ERROR_PATH_NOT_FOUND = 3;
        private const int ERROR_SHARING_VIOLATION = 32;
        private const int ERROR_DEV_NOT_EXIST = 55;
        private const int ERROR_NOT_READY = 21;
        private const int ERROR_FILE_EXISTS = 80;
        private const int ERROR_DISK_FULL = 112;
        private const int ERROR_OPERATION_ABORTED = 995;
        private const int ERROR_IO_PENDING = 997;
        private const int ERROR_CANCELLED = 1223;

        [StructLayout(LayoutKind.Sequential)]
        private struct VirtualStorageType
        {
            public int DeviceId;
            public Guid VendorId;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct VirtualDiskProgress
        {
            public int OperationStatus;
            public ulong CurrentValue;
            public ulong CompletionValue;
        }

        [DllImport("virtdisk.dll", CharSet = CharSet.Unicode)]
        private static extern int CreateVirtualDisk(ref VirtualStorageType type, string path, int accessMask, IntPtr securityDescriptor,
            int flags, int providerFlags, IntPtr parameters, IntPtr overlapped, out SafeFileHandle handle);

        [DllImport("virtdisk.dll", CharSet = CharSet.Unicode)]
        private static extern int OpenVirtualDisk(ref VirtualStorageType type, string path, int accessMask, int flags,
            IntPtr parameters, out SafeFileHandle handle);

        [DllImport("virtdisk.dll")]
        private static extern int AttachVirtualDisk(SafeFileHandle handle, IntPtr securityDescriptor, int flags, int providerFlags,
            IntPtr parameters, IntPtr overlapped);

        [DllImport("virtdisk.dll")]
        private static extern int DetachVirtualDisk(SafeFileHandle handle, int flags, int providerFlags);

        [DllImport("virtdisk.dll", CharSet = CharSet.Unicode)]
        private static extern int GetVirtualDiskPhysicalPath(SafeFileHandle handle, ref int sizeInBytes, StringBuilder path);

        [DllImport("virtdisk.dll")]
        private static extern int GetVirtualDiskOperationProgress(SafeFileHandle handle, IntPtr overlapped, out VirtualDiskProgress progress);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CancelIoEx(SafeFileHandle handle, IntPtr overlapped);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetOverlappedResult(SafeFileHandle handle, IntPtr overlapped, out int bytes, bool wait);
    }
}
