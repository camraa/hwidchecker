// Mises à jour : lecture des tags GitHub, comparaison des versions, téléchargement vérifié et remplacement de l'exe.
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("HwidChecker.Tests")]

namespace HwidChecker
{
    internal static class Versions
    {
        internal const string Repo = "camraa/hwidchecker";
        internal const string Asset = "HWID-Checker.exe";

        /// <summary>Plus haute version x.y.z parmi les tags de la réponse GitHub (« v1.2.0 » ou « 1.2.0 ») ; « 0.0.0 » s'il n'y en a pas.</summary>
        internal static string NewestTag(string json)
        {
            return Regex.Matches(json ?? "", "\"name\"\\s*:\\s*\"v?(\\d+\\.\\d+\\.\\d+)\"").Cast<Match>()
                .Select(m => new Version(m.Groups[1].Value)).OrderByDescending(v => v).Select(v => v.ToString()).FirstOrDefault() ?? "0.0.0";
        }

        /// <summary>Vrai si « found » est une version plus récente que « current ».</summary>
        internal static bool IsNewer(string found, string current)
        {
            Version a, b;
            return Version.TryParse(found, out a) && Version.TryParse(current, out b) && a > b;
        }

        /// <summary>Empreinte (minuscules) d'un fichier dans un fichier .sha256 au format de sha256sum ; null s'il n'y est pas.</summary>
        internal static string ExpectedHash(string sums, string name)
        {
            foreach (string line in (sums ?? "").Split('\n'))
            {
                var m = Regex.Match(line.Trim(), @"^([0-9a-fA-F]{64}) [ *](.+)$");
                if (m.Success && m.Groups[2].Value.Trim() == name) return m.Groups[1].Value.ToLowerInvariant();
            }
            return null;
        }

        internal static string Sha256File(string path)
        {
            using (var sha = SHA256.Create())
            using (var f = File.OpenRead(path))
                return string.Concat(sha.ComputeHash(f).Select(b => b.ToString("x2")));
        }

        static string ExePath() { return Process.GetCurrentProcess().MainModule.FileName; }

        /// <summary>Efface l'ancien exe laissé par la mise à jour précédente.</summary>
        internal static void CleanupOld()
        {
            try { File.Delete(ExePath() + ".old"); } catch { }
        }

        /// <summary>
        /// Télécharge la version demandée, la vérifie avec son fichier .sha256 et la met à la place de l'exe
        /// (l'ancien devient .old). Renvoie null si tout est prêt (il reste à redémarrer), sinon la raison.
        /// </summary>
        internal static string Install(string version, string currentVersion)
        {
            string exe = ExePath(), part = exe + ".new", old = exe + ".old";
            string baseUrl = "https://github.com/" + Repo + "/releases/download/v" + version + "/";
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                string expected;
                using (var wc = new WebClient())
                {
                    wc.Headers[HttpRequestHeader.UserAgent] = "HWID-Checker/" + currentVersion;
                    expected = ExpectedHash(wc.DownloadString(baseUrl + Asset + ".sha256"), Asset);
                    if (expected == null) return "empreinte de " + Asset + " introuvable";
                    wc.DownloadFile(baseUrl + Asset, part);
                }
                if (Sha256File(part) != expected)
                {
                    File.Delete(part);
                    return "fichier téléchargé modifié ou abîmé (empreinte différente)";
                }
                // Windows permet de renommer un exe en cours d'exécution : l'ancien devient .old
                if (File.Exists(old)) File.Delete(old);
                File.Move(exe, old);
                try { File.Move(part, exe); }
                catch { File.Move(old, exe); throw; }
                return null;
            }
            catch (Exception ex)
            {
                try { if (File.Exists(part)) File.Delete(part); } catch { }
                return ex is UnauthorizedAccessException || ex is IOException
                    ? "dossier de l'exe protégé ou fichier bloqué"
                    : ex.GetBaseException().Message;
            }
        }

        /// <summary>Lance la nouvelle version (mêmes droits administrateur que celle-ci).</summary>
        internal static void StartNewVersion()
        {
            Process.Start(new ProcessStartInfo(ExePath()) { UseShellExecute = false });
        }
    }
}
