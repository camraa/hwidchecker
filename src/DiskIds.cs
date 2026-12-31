// Identifiants détaillés de chaque disque, en lecture seule (IOCTL et WMI). Rien n'est modifié sur le disque.
// Tout est défensif : la moindre erreur renvoie une valeur vide, jamais d'exception qui remonte.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace HwidChecker
{
    public static partial class Hardware
    {
        const uint IOCTL_STORAGE_QUERY_PROPERTY = 0x2D1400;
        const uint IOCTL_DISK_GET_DRIVE_LAYOUT_EX = 0x00070050;
        const uint FSCTL_GET_NTFS_VOLUME_DATA = 0x00090064;

        public class DiskDetail
        {
            public List<string[]> Volumes = new List<string[]>();   // lettre, numéro de volume, numéro NTFS
            public string AtaSerial, AtaModel, AtaFirmware;
            public string NvmeSerial, NvmeEui;
            public string AdapterSerial;
            public string UidIoctl, UidIoctlDecoded;
            public string UidWmi, UidWmiDecoded;
            public string PartitionStyle, DiskGuid;
            public List<string> PartitionGuids = new List<string>();
        }

        static byte[] Sub(byte[] b, int off, int len)
        {
            var r = new byte[len];
            Array.Copy(b, off, r, 0, Math.Min(len, b.Length - off));
            return r;
        }

        const uint GENERIC_READ = 0x80000000, GENERIC_WRITE = 0x40000000;

        // access = 0 suffit pour interroger les propriétés ; ATA pass-through exige lecture + écriture.
        static SafeFileHandle OpenDrive(string index, uint access = 0)
        {
            return CreateFile(@"\\.\PhysicalDrive" + index, access, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
        }

        /// <summary>Rassemble tous les identifiants détaillés d'un disque physique.</summary>
        public static DiskDetail Detail(string index, ulong busType)
        {
            var d = new DiskDetail();
            try { d.Volumes = DriveVolumes(index); } catch (Exception e) { Diag.Error("DriveVolumes", e); }
            try { ReadLayout(index, d); } catch (Exception e) { Diag.Error("DiskLayout", e); }
            try { ReadDeviceId(index, d); } catch (Exception e) { Diag.Error("DeviceId", e); }
            try { ReadWmiUnique(index, d); } catch (Exception e) { Diag.Error("WmiUnique", e); }
            try { if (busType == 17) ReadNvme(index, d); } catch (Exception e) { Diag.Error("NvmeId", e); }
            try { if (busType == 11 && IntPtr.Size == 8) ReadAta(index, d); } catch (Exception e) { Diag.Error("AtaId", e); }
            return d;
        }

        // ---------- volumes (lettre, numéro de volume FAT/NTFS, numéro NTFS 64 bits) ----------

        static List<string[]> DriveVolumes(string index)
        {
            var res = new List<string[]>();
            foreach (var part in Query("ASSOCIATORS OF {Win32_DiskDrive.DeviceID='\\\\.\\PHYSICALDRIVE" + index + "'} WHERE AssocClass=Win32_DiskDriveToDiskPartition"))
                foreach (var ld in Query("ASSOCIATORS OF {Win32_DiskPartition.DeviceID='" + Str(part, "DeviceID").Replace("\\", "\\\\") + "'} WHERE AssocClass=Win32_LogicalDiskToPartition"))
                {
                    string letter = Str(ld, "DeviceID"), vsn = Str(ld, "VolumeSerialNumber");
                    if (vsn.Length == 8) vsn = vsn.Substring(0, 4) + "-" + vsn.Substring(4);
                    res.Add(new[] { letter, vsn, NtfsSerial(letter) });
                }
            return res;
        }

        static string NtfsSerial(string letter)
        {
            try
            {
                using (var h = CreateFile(@"\\.\" + letter.TrimEnd('\\'), GENERIC_READ, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
                {
                    if (h.IsInvalid) return "";
                    var buf = new byte[128];
                    int n;
                    if (!DeviceIoControl(h, FSCTL_GET_NTFS_VOLUME_DATA, null, 0, buf, buf.Length, out n, IntPtr.Zero) || n < 8) return "";
                    return BitConverter.ToUInt64(buf, 0).ToString("X16");   // VolumeSerialNumber (64 bits)
                }
            }
            catch { return ""; }
        }

        // ---------- disposition des partitions (style, GUID du disque, GUID de chaque partition) ----------

        static void ReadLayout(string index, DiskDetail d)
        {
            using (var h = OpenDrive(index))
            {
                if (h.IsInvalid) return;
                var buf = new byte[16384];
                int n;
                if (!DeviceIoControl(h, IOCTL_DISK_GET_DRIVE_LAYOUT_EX, null, 0, buf, buf.Length, out n, IntPtr.Zero) || n < 48) return;
                int style = BitConverter.ToInt32(buf, 0), count = BitConverter.ToInt32(buf, 4);
                if (style == 0) { d.PartitionStyle = "MBR"; d.DiskGuid = BitConverter.ToUInt32(buf, 8).ToString("X8"); }
                else if (style == 1) { d.PartitionStyle = "GPT"; d.DiskGuid = new Guid(Sub(buf, 8, 16)).ToString().ToUpperInvariant(); }
                else { d.PartitionStyle = "RAW"; }
                const int header = 48, rec = 144;      // DRIVE_LAYOUT_INFORMATION_EX puis PARTITION_INFORMATION_EX (x64)
                for (int i = 0; i < count && i < 128; i++)
                {
                    int off = header + i * rec;
                    if (off + 64 > n) break;
                    if (BitConverter.ToInt32(buf, off) != 1) continue;       // seulement GPT
                    var pid = new Guid(Sub(buf, off + 48, 16));
                    if (pid != Guid.Empty) d.PartitionGuids.Add(pid.ToString().ToUpperInvariant());
                }
            }
        }

        // ---------- identifiant unique rapporté par le pilote (STORAGE_DEVICE_ID_DESCRIPTOR) ----------

        static void ReadDeviceId(string index, DiskDetail d)
        {
            using (var h = OpenDrive(index))
            {
                if (h.IsInvalid) return;
                var q = new byte[12];
                BitConverter.GetBytes(2).CopyTo(q, 0);   // StorageDeviceIdProperty, PropertyStandardQuery
                var buf = new byte[4096];
                int n;
                if (!DeviceIoControl(h, IOCTL_STORAGE_QUERY_PROPERTY, q, q.Length, buf, buf.Length, out n, IntPtr.Zero) || n < 12) return;
                int num = BitConverter.ToInt32(buf, 8), off = 12, bestScore = -1;
                for (int i = 0; i < num && off + 16 <= n; i++)
                {
                    int codeSet = BitConverter.ToInt32(buf, off), type = BitConverter.ToInt32(buf, off + 4);
                    int idSize = BitConverter.ToUInt16(buf, off + 8), next = BitConverter.ToUInt16(buf, off + 10);
                    int idOff = off + 16;
                    if (idOff + idSize <= n && idSize > 0)
                    {
                        var id = Sub(buf, idOff, idSize);
                        if (type >= bestScore)   // on garde l'identifiant le plus fort (nom SCSI > NAA > EUI > …)
                        {
                            bestScore = type;
                            d.UidIoctl = string.Join(":", id.Select(b => b.ToString("X2")));
                            d.UidIoctlDecoded = DecodeId(codeSet, type, id);
                        }
                    }
                    off += next > 0 ? next : 16 + idSize;
                }
            }
        }

        static string DecodeId(int codeSet, int type, byte[] id)
        {
            string hex = string.Concat(id.Select(b => b.ToString("x2")));
            if (codeSet == 2 || codeSet == 3)   // ASCII ou UTF-8
            {
                string s = Encoding.ASCII.GetString(id).Trim('\0', ' ');
                if (s.Length > 0) return s;
            }
            return type == 2 ? "eui." + hex : type == 3 ? "naa." + hex : hex;
        }

        // ---------- identifiant unique vu par Windows (MSFT_Disk) ----------

        static void ReadWmiUnique(string index, DiskDetail d)
        {
            var o = Query("SELECT UniqueId, UniqueIdFormat, SerialNumber FROM MSFT_Disk WHERE Number=" + index, @"root\Microsoft\Windows\Storage").FirstOrDefault();
            if (o == null) return;
            string uid = Str(o, "UniqueId");
            if (uid.Length == 0) return;
            string[] fmt = { "Vendeur", "ID vendeur", "EUI-64", "FQWWN", "Nom SCSI" };
            ulong f = Num(o, "UniqueIdFormat");
            d.UidWmiDecoded = (f < (ulong)fmt.Length ? fmt[f] : "Format " + f) + " : " + uid;
            // forme brute : octets séparés par « : » si l'identifiant est hexadécimal, sinon tel quel
            d.UidWmi = System.Text.RegularExpressions.Regex.IsMatch(uid, "^[0-9A-Fa-f]+$") && uid.Length % 2 == 0
                ? string.Join(":", Enumerable.Range(0, uid.Length / 2).Select(i => uid.Substring(i * 2, 2))) : uid;
        }

        // ---------- NVMe : numéro de série du contrôleur et EUI-64 de l'espace de noms ----------

        static byte[] NvmeIdentify(SafeFileHandle h, int cns, int nsid)
        {
            foreach (int property in new[] { 49, 50 })   // propre à l'adaptateur, puis au périphérique
            {
                var b = new byte[8 + 40 + 4096];
                BitConverter.GetBytes(property).CopyTo(b, 0);
                int[] v = { 3 /* NVMe */, 1 /* Identify */, cns, nsid, 40, 4096, 0, 0, 0, 0 };
                for (int i = 0; i < v.Length; i++) BitConverter.GetBytes(v[i]).CopyTo(b, 8 + i * 4);
                var o = new byte[b.Length];
                int n;
                if (DeviceIoControl(h, IOCTL_STORAGE_QUERY_PROPERTY, b, b.Length, o, o.Length, out n, IntPtr.Zero) && n >= 8 + 40 + 128)
                    return o.Skip(48).ToArray();
            }
            return null;
        }

        static void ReadNvme(string index, DiskDetail d)
        {
            using (var h = OpenDrive(index))
            {
                if (h.IsInvalid) return;
                var ctrl = NvmeIdentify(h, 1, 0);        // Identify Controller
                if (ctrl != null) d.NvmeSerial = Encoding.ASCII.GetString(ctrl, 4, 20).Trim('\0', ' ');
                var nsp = NvmeIdentify(h, 0, 1);         // Identify Namespace n° 1
                if (nsp != null)
                {
                    string eui = string.Concat(Sub(nsp, 120, 8).Select(b => b.ToString("X2")));
                    if (eui.Any(c => c != '0')) d.NvmeEui = eui;
                    else
                    {
                        string nguid = string.Concat(Sub(nsp, 104, 16).Select(b => b.ToString("X2")));
                        if (nguid.Any(c => c != '0')) d.NvmeEui = nguid;
                    }
                }
            }
        }

        // ---------- SATA : données ATA IDENTIFY DEVICE (numéro de série, modèle, micrologiciel) ----------

        static void ReadAta(string index, DiskDetail d)
        {
            using (var h = OpenDrive(index, GENERIC_READ | GENERIC_WRITE))
            {
                if (h.IsInvalid) return;
                const int head = 48;                     // ATA_PASS_THROUGH_EX (x64)
                var b = new byte[head + 512];
                BitConverter.GetBytes((ushort)head).CopyTo(b, 0);        // Length
                BitConverter.GetBytes((ushort)0x02).CopyTo(b, 2);        // AtaFlags = ATA_FLAGS_DATA_IN
                BitConverter.GetBytes(512).CopyTo(b, 8);                 // DataTransferLength
                BitConverter.GetBytes(10).CopyTo(b, 12);                 // TimeOutValue (s)
                BitConverter.GetBytes((long)head).CopyTo(b, 24);         // DataBufferOffset
                b[40 + 6] = 0xEC;                                        // CurrentTaskFile[6] = IDENTIFY DEVICE
                var o = new byte[b.Length];
                int n;
                if (!DeviceIoControl(h, 0x0004D02C /* IOCTL_ATA_PASS_THROUGH */, b, b.Length, o, o.Length, out n, IntPtr.Zero)) return;
                d.AtaSerial = AtaString(o, head, 10, 10);     // mots 10-19
                d.AtaFirmware = AtaString(o, head, 23, 4);     // mots 23-26
                d.AtaModel = AtaString(o, head, 27, 20);       // mots 27-46
            }
        }

        // Une chaîne ATA IDENTIFY : octets inversés par paire (mots 16 bits).
        static string AtaString(byte[] buf, int dataOffset, int word, int words)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < words; i++)
            {
                int p = dataOffset + (word + i) * 2;
                if (p + 1 >= buf.Length) break;
                sb.Append((char)buf[p + 1]).Append((char)buf[p]);
            }
            return sb.ToString().Trim('\0', ' ');
        }

        /// <summary>Ajoute au groupe d'un disque tous les identifiants détaillés lus par <see cref="Detail"/>.</summary>
        static void AddDiskDetail(Group g, string index, ulong bus, string adapterSerial)
        {
            var d = Detail(index, bus);
            foreach (var v in d.Volumes)
            {
                g.Id("Volume-SN (" + v[0] + ")", v[1]);
                if (v[2].Length > 0) g.Id("Numéro NTFS (" + v[0] + ")", v[2]);
            }
            if (d.AtaSerial != null && (d.AtaSerial.Length > 0 || d.AtaModel.Length > 0))
            {
                g.Id("Numéro de série ATA (Identify)", d.AtaSerial);
                g.Info("Modèle ATA (Identify)", d.AtaModel);
                g.Info("Micrologiciel ATA (Identify)", d.AtaFirmware);
            }
            if (!string.IsNullOrEmpty(d.NvmeSerial)) g.Id("Numéro de série du contrôleur NVMe", d.NvmeSerial);
            if (!string.IsNullOrEmpty(d.NvmeEui)) g.Id("EUI-64 de l’espace de noms NVMe", d.NvmeEui);
            string mainSn = g.Fields.Count > 0 ? g.Fields[0].Value : "";
            string adapter = System.Text.RegularExpressions.Regex.Replace(adapterSerial ?? "", @"\s+_\d+$", "").Trim();
            if (adapter.Length > 0 && !IsPlaceholder(adapter) && adapter != mainSn && adapter != d.NvmeSerial)
                g.Id("Numéro de série de l’adaptateur", adapter);
            if (!string.IsNullOrEmpty(d.UidIoctl))
            {
                g.Id("UniqueId (IOCTL)", d.UidIoctl);
                if (!string.IsNullOrEmpty(d.UidIoctlDecoded)) g.Info("UniqueId (IOCTL) décodé", d.UidIoctlDecoded);
            }
            if (!string.IsNullOrEmpty(d.UidWmi))
            {
                g.Id("UniqueId (WMI)", d.UidWmi);
                if (!string.IsNullOrEmpty(d.UidWmiDecoded)) g.Info("UniqueId (WMI) décodé", d.UidWmiDecoded);
            }
            if (!string.IsNullOrEmpty(d.PartitionStyle)) g.Info("Style de partition", d.PartitionStyle);
            if (!string.IsNullOrEmpty(d.DiskGuid)) g.Id("GUID du disque", d.DiskGuid);
            foreach (var pg in d.PartitionGuids) g.Id("GUID de partition", pg);
        }
    }
}
