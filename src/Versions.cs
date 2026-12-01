// Numéros de version : lecture des tags GitHub et comparaison (utilisé par la recherche de mise à jour).
using System;
using System.Linq;
using System.Text.RegularExpressions;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("HwidChecker.Tests")]

namespace HwidChecker
{
    internal static class Versions
    {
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
    }
}
