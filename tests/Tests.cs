// Tests de HWID Checker : les fonctions qui ne lisent pas le PC (formats, comparaisons, versions).
// Lancés par : build.ps1 -Tests (et par GitHub à chaque envoi). Code compatible avec le compilateur C# de Windows.
using System;
using HwidChecker;

static class Tests
{
    static int fails;

    static void Check(string what, bool ok)
    {
        Console.WriteLine((ok ? "[OK]     " : "[ECHEC]  ") + what);
        if (!ok) fails++;
    }

    static int Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        // ---------- Identifiants factices des fabricants ----------
        Check("« To be filled by O.E.M. » est un faux numéro", Hardware.IsPlaceholder("To be filled by O.E.M."));
        Check("« Default string » est un faux numéro", Hardware.IsPlaceholder("  Default string "));
        Check("UUID tout à zéro : faux", Hardware.IsPlaceholder("00000000-0000-0000-0000-000000000000"));
        Check("FFFFFFFF : faux", Hardware.IsPlaceholder("FFFFFFFF"));
        Check("vide : faux", Hardware.IsPlaceholder("") && Hardware.IsPlaceholder(null));
        Check("vrai numéro de série : gardé", !Hardware.IsPlaceholder("PF3ABC12"));
        Check("UUID réel : gardé", !Hardware.IsPlaceholder("4C4C4544-0035-3910-8052-B4C04F4E3332"));
        Check("Clean : faux numéro effacé, vrai numéro sans espaces", Hardware.Clean("None") == "" && Hardware.Clean("  PF3ABC12 ") == "PF3ABC12");

        // ---------- Formats ----------
        Check("taille : 16 Go (binaire)", Hardware.Size(17179869184UL, true) == "16 Go");
        Check("taille : 1,5 Ko", Hardware.Size(1536UL, true) == "1,5 Ko");
        Check("taille : 500 Go (disque, décimal)", Hardware.Size(500107862016UL, false) == "500 Go");
        Check("taille nulle : rien", Hardware.Size(0UL, true) == "");
        Check("adresse MAC remise en forme", Hardware.Mac("aa-bb-cc-dd-ee-0f") == "AA:BB:CC:DD:EE:0F");
        Check("adresse MAC illisible : laissée telle quelle", Hardware.Mac(" xyz ") == "xyz");
        Check("Join ignore les morceaux vides", Hardware.Join(" · ", "Intel", "", null, "8 cœurs") == "Intel · 8 cœurs");
        Check("date WMI lue", Hardware.WmiDate("20241105000000.000000+060") == "2024-11-05");
        Check("date WMI invalide : rien", Hardware.WmiDate("abc") == "" && Hardware.WmiDay("") == DateTime.MinValue);

        // ---------- Pilotes ----------
        Check("version NVIDIA : 32.0.15.8278 -> 582.78", Hardware.NvidiaVersion("32.0.15.8278") == "582.78");
        Check("version NVIDIA courte : inchangée", Hardware.NvidiaVersion("1.2") == "1.2");
        Check("pilote plus récent détecté", Hardware.Newer("31.0.101.5592", "31.0.101.5590"));
        Check("même version : pas plus récent", !Hardware.Newer("1.0.0", "1.0.0"));
        Check("version illisible : pas plus récent", !Hardware.Newer("abc", "1.0"));
        Check("même fabricant (casse ignorée)", Hardware.SameMaker("NVIDIA GeForce", "nvidia"));
        Check("fabricants différents", !Hardware.SameMaker("Intel", "Realtek"));
        Check("identifiant ACPI générique : ignoré", !Hardware.Specific(@"ACPI\PNP0C0A"));
        Check("carte PCI précise : gardée", Hardware.Specific(@"PCI\VEN_10DE&DEV_2684&SUBSYS_16F310DE"));
        Check("PCI sans DEV : ignoré", !Hardware.Specific(@"PCI\VEN_10DE"));
        Check("périphérique USB précis : gardé", Hardware.Specific(@"USB\VID_046D&PID_C52B"));

        // ---------- Mises à jour de HWID Checker ----------
        string tags = "[{\"name\":\"v1.1.0\"},{\"name\":\"v1.10.0\"},{\"name\":\"v1.2.0\"},{\"name\":\"installateur\"}]";
        Check("plus haute version parmi les tags (1.10.0 > 1.2.0)", Versions.NewestTag(tags) == "1.10.0");
        Check("aucun tag : 0.0.0", Versions.NewestTag("[]") == "0.0.0" && Versions.NewestTag(null) == "0.0.0");
        Check("1.3.0 plus récente que 1.2.0", Versions.IsNewer("1.3.0", "1.2.0"));
        Check("même version : à jour", !Versions.IsNewer("1.2.0", "1.2.0"));
        Check("version publiée plus ancienne : à jour", !Versions.IsNewer("1.1.1", "1.2.0"));
        Check("réponse illisible : à jour", !Versions.IsNewer("abc", "1.2.0"));
        Check("version de l'app bien formée", Version.Parse(App.VersionText) >= new Version(1, 0, 0));

        // ---------- Installation des mises à jour ----------
        string h1 = new string('a', 64), h2 = new string('B', 63) + "c";
        Check("empreinte lue dans le fichier .sha256", Versions.ExpectedHash(h1 + "  HWID-Checker.exe\n", "HWID-Checker.exe") == h1);
        Check("empreinte (mode binaire *) mise en minuscules", Versions.ExpectedHash(h2 + " *HWID-Checker.exe\r\n", "HWID-Checker.exe") == new string('b', 63) + "c");
        Check("autre fichier : rien", Versions.ExpectedHash(h1 + "  Autre.exe\n", "HWID-Checker.exe") == null);
        Check("empreinte non hexadécimale refusée", Versions.ExpectedHash(new string('z', 64) + "  HWID-Checker.exe", "HWID-Checker.exe") == null);
        string tmp = System.IO.Path.GetTempFileName();
        System.IO.File.WriteAllText(tmp, "abc");
        Check("SHA-256 d'un fichier", Versions.Sha256File(tmp) == "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad");
        System.IO.File.Delete(tmp);

        Console.WriteLine();
        Console.WriteLine(fails == 0 ? "TOUT EST OK" : fails + " ECHEC(S)");
        return fails == 0 ? 0 : 1;
    }
}
