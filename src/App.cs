// Interface : démarrage, réglages, données et fenêtre (le reste : AppVisuels, AppPages, AppTheme).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Microsoft.Win32;

[assembly: AssemblyTitle("HWID Checker")]
[assembly: AssemblyProduct("HWID Checker")]
[assembly: AssemblyCompany("1skf")]
[assembly: AssemblyCopyright("Made by 1skf (Discord)")]
[assembly: AssemblyVersion("1.3.0.0")]
[assembly: AssemblyFileVersion("1.3.0.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]

namespace HwidChecker
{
    public class Settings
    {
        public string Theme { get; set; }   // auto, light, dark
        public double Glass { get; set; }   // 0 = transparent, 1 = teinte
        public bool Mask { get; set; }
        public string Lang { get; set; }    // fr ou en ; vide = langue de Windows
        public bool SkipUpdateCheck { get; set; }
        public bool NoAlerts { get; set; }
        public string ReferenceDate { get; set; }
        public Dictionary<string, string> Reference { get; set; }

        public Settings() { Theme = "auto"; Glass = 0.5; }

        static string Folder
        {
            get { return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HWID Checker"); }
        }

        public static Settings Load()
        {
            try
            {
                var s = new JavaScriptSerializer().Deserialize<Settings>(File.ReadAllText(System.IO.Path.Combine(Folder, "settings.json")));
                if (s != null)
                {
                    s.Glass = Math.Max(0, Math.Min(1, s.Glass));
                    return s;
                }
            }
            catch { /* premier lancement ou fichier illisible */ }
            return new Settings();
        }

        public bool Save()
        {
            try
            {
                Directory.CreateDirectory(Folder);
                File.WriteAllText(System.IO.Path.Combine(Folder, "settings.json"), new JavaScriptSerializer().Serialize(this));
                return true;
            }
            catch { return false; }
        }
    }

    public partial class App
    {
        static readonly FontFamily Mono = new FontFamily("SF Mono, Cascadia Mono, Consolas");

        static readonly Dictionary<string, string> Icons = new Dictionary<string, string>
        {
            { "overview", "M12 11 V14 C12 16.5 11.5 18.7 10.6 20.6 M8.2 19.2 C8.9 17.5 9.2 15.7 9.2 14 V11 A2.8 2.8 0 0 1 14.8 11 V13.5 C14.8 16.1 14.4 18.5 13.6 20.7 M5.4 16.6 C5.8 15.6 6 14.5 6 13.4 V11 A6 6 0 0 1 18 11 V13 C18 14.9 17.8 16.7 17.4 18.5 M3.4 8.2 A9.2 9.2 0 0 1 17.2 3.4 M20.4 7.4 C20.9 8.5 21.2 9.7 21.2 11 V13.5" },
            { "desktop", "M4.5 4.5 H19.5 A1.5 1.5 0 0 1 21 6 V14.5 A1.5 1.5 0 0 1 19.5 16 H4.5 A1.5 1.5 0 0 1 3 14.5 V6 A1.5 1.5 0 0 1 4.5 4.5 Z M8.5 20 H15.5 M12 16 V20" },
            { "display", "M4.5 4.5 H19.5 A1.5 1.5 0 0 1 21 6 V14.5 A1.5 1.5 0 0 1 19.5 16 H4.5 A1.5 1.5 0 0 1 3 14.5 V6 A1.5 1.5 0 0 1 4.5 4.5 Z M8.5 20 H15.5 M12 16 V20" },
            { "laptop", "M6 5 H18 A1.5 1.5 0 0 1 19.5 6.5 V15.5 H4.5 V6.5 A1.5 1.5 0 0 1 6 5 Z M2.5 19 H21.5" },
            { "board", "M5.5 3.5 H18.5 A2 2 0 0 1 20.5 5.5 V18.5 A2 2 0 0 1 18.5 20.5 H5.5 A2 2 0 0 1 3.5 18.5 V5.5 A2 2 0 0 1 5.5 3.5 Z M7.5 7.5 H12.5 V12.5 H7.5 Z M16.3 7.5 V12.5 M7.5 16.3 H10.5 M13.5 16.3 H16.5" },
            { "cpu", "M8 5.5 H16 A2.5 2.5 0 0 1 18.5 8 V16 A2.5 2.5 0 0 1 16 18.5 H8 A2.5 2.5 0 0 1 5.5 16 V8 A2.5 2.5 0 0 1 8 5.5 Z M10 10 H14 V14 H10 Z M9.3 2.5 V5.5 M14.7 2.5 V5.5 M9.3 18.5 V21.5 M14.7 18.5 V21.5 M2.5 9.3 H5.5 M2.5 14.7 H5.5 M18.5 9.3 H21.5 M18.5 14.7 H21.5" },
            { "memory", "M3.5 7 H20.5 A1 1 0 0 1 21.5 8 V16.5 H2.5 V8 A1 1 0 0 1 3.5 7 Z M7 10 V13 M12 10 V13 M17 10 V13 M6 16.5 V19 M10 16.5 V19 M14 16.5 V19 M18 16.5 V19" },
            { "storage", "M6.5 5 H17.5 L21 13 V17.5 A2 2 0 0 1 19 19.5 H5 A2 2 0 0 1 3 17.5 V13 Z M3 13 H21 M16.8 16.3 H17.2 M7 16.3 H12" },
            { "gpu", "M3 6 H20 A1.5 1.5 0 0 1 21.5 7.5 V15 A1.5 1.5 0 0 1 20 16.5 H3 M3 4 V20 M14.5 8.2 A3 3 0 1 1 14.5 14.2 A3 3 0 1 1 14.5 8.2 Z M6.5 9.5 H8.5 M6.5 13 H8.5 M7 16.5 V19 M12 16.5 V19" },
            { "network", "M2.8 9.3 A13.2 13.2 0 0 1 21.2 9.3 M5.9 12.7 A8.8 8.8 0 0 1 18.1 12.7 M9 16 A4.4 4.4 0 0 1 15 16 M12 19.4 V19.5" },
            { "globe", "M12 3 A9 9 0 1 1 12 21 A9 9 0 1 1 12 3 Z M3 12 H21 M12 3 C17 8 17 16 12 21 M12 3 C7 8 7 16 12 21" },
            { "arp", "M9 3.5 H15 V8.5 H9 Z M3 15.5 H9 V20.5 H3 Z M15 15.5 H21 V20.5 H15 Z M12 8.5 V12 M6 15.5 V12 H18 V15.5" },
            { "usb", "M12 20.5 V4 M9.5 6.5 L12 3.5 L14.5 6.5 M12 17 L7 14 V10.5 M12 14 L17 11.5 V9 M5.7 8 H8.3 V10.5 H5.7 Z M17 6.2 A1.3 1.3 0 1 1 17 8.8 A1.3 1.3 0 1 1 17 6.2 Z" },
            { "security", "M12 3 L19.5 5.8 V11.5 C19.5 16 16.5 19.3 12 21 C7.5 19.3 4.5 16 4.5 11.5 V5.8 Z M8.8 12 L11.2 14.4 L15.4 9.8" },
            { "windows", "M4.5 4.5 H10.5 V10.5 H4.5 Z M13.5 4.5 H19.5 V10.5 H13.5 Z M4.5 13.5 H10.5 V19.5 H4.5 Z M13.5 13.5 H19.5 V19.5 H13.5 Z" },
            { "compare", "M4 8.5 H19 M15.5 5 L19 8.5 L15.5 12 M20 15.5 H5 M8.5 12 L5 15.5 L8.5 19" },
            { "appearance", "M4 7 H11 M17 7 H20 M14 4.3 A2.7 2.7 0 1 1 14 9.7 A2.7 2.7 0 1 1 14 4.3 Z M4 17 H7 M13 17 H20 M10 14.3 A2.7 2.7 0 1 1 10 19.7 A2.7 2.7 0 1 1 10 14.3 Z" },
            { "link", "M10 14 L20 4 M14 4 H20 V10 M17.5 14 V18.5 A1.5 1.5 0 0 1 16 20 H5.5 A1.5 1.5 0 0 1 4 18.5 V8 A1.5 1.5 0 0 1 5.5 6.5 H10" },
            { "game", "M8 8 H16 A5 5 0 0 1 21 13 V14.5 A3 3 0 0 1 15.6 16.3 L15 15.5 H9 L8.4 16.3 A3 3 0 0 1 3 14.5 V13 A5 5 0 0 1 8 8 Z M8.5 10.5 V13.5 M7 12 H10 M15.5 11 V11.1 M17.3 13 V13.1" },
            { "live", "M3 12.5 H7 L9.5 6 L14 18 L16.5 12.5 H21" },
            { "battery", "M4.5 7.5 H16.5 A2 2 0 0 1 18.5 9.5 V14.5 A2 2 0 0 1 16.5 16.5 H4.5 A2 2 0 0 1 2.5 14.5 V9.5 A2 2 0 0 1 4.5 7.5 Z M21.5 10.8 V13.2 M6 10.5 V13.5 M9.5 10.5 V13.5 M13 10.5 V13.5" },
            { "startup", "M12 3.5 V12 M7.2 6.2 A8 8 0 1 0 16.8 6.2" },
            { "ping", "M4 20 V16 M9.3 20 V12.5 M14.6 20 V9 M20 20 V4.5" },
            { "search", "M10.5 4 A6.5 6.5 0 1 1 10.5 17 A6.5 6.5 0 1 1 10.5 4 Z M15.5 15.5 L20.5 20.5" },
            { "eye", "M2.5 12 C5 7.5 8.2 5.5 12 5.5 C15.8 5.5 19 7.5 21.5 12 C19 16.5 15.8 18.5 12 18.5 C8.2 18.5 5 16.5 2.5 12 Z M12 9 A3 3 0 1 1 12 15 A3 3 0 1 1 12 9 Z" },
            { "eyeoff", "M2.5 12 C5 7.5 8.2 5.5 12 5.5 C15.8 5.5 19 7.5 21.5 12 C19 16.5 15.8 18.5 12 18.5 C8.2 18.5 5 16.5 2.5 12 Z M12 9 A3 3 0 1 1 12 15 A3 3 0 1 1 12 9 Z M4.5 20 L19.5 4" },
            { "refresh", "M20 12 A8 8 0 1 1 17.5 6.2 M17.8 2.8 V6.5 H14" },
            { "copy", "M10 8.5 H18 A2 2 0 0 1 20 10.5 V18.5 A2 2 0 0 1 18 20.5 H10 A2 2 0 0 1 8 18.5 V10.5 A2 2 0 0 1 10 8.5 Z M5 15.5 A1.5 1.5 0 0 1 4 14 V5.5 A2 2 0 0 1 6 3.5 H14 A1.5 1.5 0 0 1 15.5 4.6" },
            { "export", "M12 15 V3.5 M7.8 7.5 L12 3.3 L16.2 7.5 M7 11 H6 A1.5 1.5 0 0 0 4.5 12.5 V19 A1.5 1.5 0 0 0 6 20.5 H18 A1.5 1.5 0 0 0 19.5 19 V12.5 A1.5 1.5 0 0 0 18 11 H17" }
        };

        Window w;
        Settings cfg;
        Report report;
        string page = "overview";
        bool loading, dark, scanning, scanned;
        List<Driver> drivers;
        Driver bios;
        string scanText;
        TextBlock scanLabel;
        Grid outer, shell, host, toast;
        Border shadow, rim;
        StackPanel side;
        ScrollViewer scroller;
        TextBox search;
        Rectangle wall;
        ImageBrush wallBrush;
        readonly List<VisualBrush> lenses = new List<VisualBrush>();
        readonly List<Grid> lensHosts = new List<Grid>();
        readonly Dictionary<string, RadioButton> items = new Dictionary<string, RadioButton>();

        [STAThread]
        public static void Main()
        {
            Versions.CleanupOld();      // ancien exe laissé par la mise à jour précédente
            var app = new Application();
            app.DispatcherUnhandledException += (s, e) =>
            {
                MessageBox.Show(e.Exception.Message, "HWID Checker", MessageBoxButton.OK, MessageBoxImage.Error);
                e.Handled = true;
            };
            app.Run(new App().Build());
        }

        T Get<T>(string name) where T : class { return w.FindName(name) as T; }

        Window Build()
        {
            cfg = Settings.Load();
            if (string.IsNullOrEmpty(cfg.Lang))
                cfg.Lang = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "fr" ? "fr" : "en";
            L.English = cfg.Lang == "en";
            var asm = Assembly.GetExecutingAssembly();
            using (var xaml = asm.GetManifestResourceStream("MainWindow.xaml"))
                w = (Window)XamlReader.Load(xaml);
            using (var ico = asm.GetManifestResourceStream("app.ico"))
                w.Icon = BitmapFrame.Create(ico, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);

            outer = Get<Grid>("Outer"); shell = Get<Grid>("Shell"); host = Get<Grid>("PageHost"); toast = Get<Grid>("Toast");
            shadow = Get<Border>("Shadow"); rim = Get<Border>("Rim"); side = Get<StackPanel>("Side");
            scroller = Get<ScrollViewer>("Scroller"); search = Get<TextBox>("SearchBox"); wall = Get<Rectangle>("Wall");

            ApplyTheme();
            SetupWindow();
            SetupLens("Lens1");
            SetupLens("Lens2");

            SetIcon("BtnMask", cfg.Mask ? "eyeoff" : "eye");
            SetIcon("BtnRefresh", "refresh"); SetIcon("BtnCopy", "copy"); SetIcon("BtnExport", "export");
            Get<Button>("BtnCredit").Click += (s, e) => Copy("1skf", "Pseudo Discord copié");
            Get<Button>("BtnLang").Click += (s, e) => SetLang(L.English ? "fr" : "en");
            Get<Button>("BtnMask").Click += (s, e) => ToggleMask();
            Get<Button>("BtnRefresh").Click += (s, e) => Refresh();
            Get<Button>("BtnCopy").Click += (s, e) => CopyAll();
            Get<Button>("BtnExport").Click += (s, e) => Export();
            search.TextChanged += (s, e) => Render(false);
            w.PreviewKeyDown += Keys;

            LocalizeChrome();
            BuildSidebar();
            Render(false);
            // Le contexte de synchronisation n'existe qu'une fois la boucle de messages lancee.
            w.Loaded += (s, e) => Refresh();
            return w;
        }

        void Keys(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && search.Text.Length > 0) { search.Clear(); e.Handled = true; return; }
            if (Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift) && e.Key == Key.C) { CopyAll(); e.Handled = true; return; }
            if (Keyboard.Modifiers != ModifierKeys.Control) return;
            if (e.Key == Key.F) { search.Focus(); search.SelectAll(); }
            else if (e.Key == Key.R) Refresh();
            else if (e.Key == Key.E) Export();
            else if (e.Key == Key.H) ToggleMask();
            else if (e.Key == Key.W || e.Key == Key.Q) w.Close();
            else return;
            e.Handled = true;
        }

        void SetIcon(string button, string icon) { Get<Button>(button).Tag = Geometry.Parse(Icons[icon]); }

        void SetLang(string lang)
        {
            cfg.Lang = lang;
            cfg.Save();
            L.English = lang == "en";
            LocalizeChrome();
            BuildSidebar();
            Render(false);
        }

        void LocalizeChrome()
        {
            search.Tag = L.T("Rechercher");
            AutomationProperties.SetName(search, L.T("Rechercher"));
            Get<Button>("BtnLang").Content = L.English ? "EN" : "FR";
            string[,] tips =
            {
                { "BtnLang", "Langue" }, { "BtnMask", "Afficher ou masquer les identifiants (Ctrl+H)" }, { "BtnRefresh", "Actualiser (Ctrl+R)" },
                { "BtnCopy", "Tout copier (Ctrl+Maj+C)" }, { "BtnExport", "Exporter (Ctrl+E)" }
            };
            for (int i = 0; i < tips.GetLength(0); i++)
            {
                var b = Get<Button>(tips[i, 0]);
                string t = tips[i, 0] == "BtnLang" ? (L.English ? "Français" : "English") : L.T(tips[i, 1]);
                b.ToolTip = t;
                AutomationProperties.SetName(b, t);
            }
            var credit = Get<Button>("BtnCredit");
            credit.ToolTip = L.T("Copier le pseudo Discord");
            AutomationProperties.SetName(credit, "Made by 1skf (Discord)");
            AutomationProperties.SetName(Get<Button>("BtnClose"), L.T("Fermer"));
            AutomationProperties.SetName(Get<Button>("BtnMin"), L.T("Réduire"));
            AutomationProperties.SetName(Get<Button>("BtnMax"), L.T("Agrandir"));
        }

        // ================= donnees =================

        async void Refresh()
        {
            if (loading) return;
            loading = true;
            var btn = Get<Button>("BtnRefresh");
            btn.IsEnabled = Get<Button>("BtnCopy").IsEnabled = Get<Button>("BtnExport").IsEnabled = false;
            bool first = report == null;
            if (first) Render(false);
            try { report = await Task.Run(() => Hardware.Collect()); }
            finally
            {
                loading = false;
                btn.IsEnabled = Get<Button>("BtnCopy").IsEnabled = Get<Button>("BtnExport").IsEnabled = true;
            }
            if (first) history.Record(report.Flatten(), report.Date);
            BuildAlerts();
            StartWatch();
            BuildSidebar();
            Render(first);
            CheckBios();
            if (first && !cfg.SkipUpdateCheck) CheckUpdate(false);
            if (!first) ShowToast("Informations actualisées");
        }

        Field BiosField()
        {
            return report.Sections.Where(x => x.Key == "board").SelectMany(x => x.Groups).SelectMany(g => g.Fields).FirstOrDefault(f => f.Label == "Dernière mise à jour");
        }

        async void CheckBios()
        {
            var r = report;
            var d = bios ?? await Task.Run(() => { try { return Hardware.CheckBios(); } catch { return null; } });
            if (r != report) return; // actualise entre-temps
            var f = BiosField();
            if (f == null) return;
            if (d != null && d.State == "error") f.Value = "Vérification impossible";
            else if (d == null || d.Url == null) f.Value = "Non disponible : aucune source officielle confirmée";
            else
            {
                bios = d;
                f.Value = d.State == "update" ? "Version " + d.NewVersion + " disponible (" + d.NewDate.ToString("yyyy-MM-dd") + ")" : "À jour (" + d.NewVersion + ")";
                f.Url = d.Url;
            }
            if (page == "overview" || page == "board") Render(false);
        }

        async void ScanDrivers()
        {
            if (scanning) return;
            scanning = true;
            scanText = "Analyse : 0 sur 0";
            Render(false);
            try
            {
                drivers = await Task.Run(() => Hardware.CheckDrivers((i, n) => w.Dispatcher.BeginInvoke(new Action(() =>
                {
                    scanText = "Analyse : " + i + " sur " + n;
                    if (scanLabel != null) scanLabel.Text = L.T(scanText);
                }))));
                scanned = true;
            }
            finally { scanning = false; }
            if (page == "drivers") Render(true);
        }

        void ToggleMask()
        {
            cfg.Mask = !cfg.Mask;
            cfg.Save();
            SetIcon("BtnMask", cfg.Mask ? "eyeoff" : "eye");
            Render(false);
        }

        string Shown(string value, bool id)
        {
            return id && cfg.Mask ? new string(value.Select(c => char.IsLetterOrDigit(c) ? '•' : c).ToArray()) : value;
        }

        void Copy(string text, string message)
        {
            try { Clipboard.SetDataObject(text, true); ShowToast(message); }
            catch { ShowToast("Presse-papiers occupé, réessayez"); }
        }

        void Open(string url)
        {
            try { System.Diagnostics.Process.Start("explorer.exe", "\"" + url + "\""); } // l'explorateur ouvre le navigateur sans droits administrateur
            catch { Copy(url, "Aucun navigateur trouvé, lien copié"); }
        }

        string AsText()
        {
            var sb = new StringBuilder();
            sb.AppendLine("HWID Checker, " + report.Date.ToString("yyyy-MM-dd HH:mm"));
            sb.AppendLine(report.PcName + ", " + report.Model);
            sb.AppendLine(L.T("Empreinte matérielle") + ": " + report.Fingerprint);
            foreach (var s in report.Sections)
            {
                sb.AppendLine().AppendLine("== " + L.T(s.Title) + " ==");
                foreach (var g in s.Groups)
                {
                    sb.AppendLine("[" + L.T(g.Title) + (string.IsNullOrEmpty(g.Sub) ? "" : " / " + L.T(g.Sub)) + "]");
                    foreach (var f in g.Fields) sb.AppendLine("  " + L.T(f.Label) + ": " + (f.IsId ? f.Value : L.T(f.Value)) + (f.Url == null ? "" : " <" + f.Url + ">"));
                }
            }
            return sb.ToString();
        }

        string AsJson()
        {
            return new JavaScriptSerializer().Serialize(new
            {
                date = report.Date.ToString("s"), ordinateur = report.PcName, modele = report.Model, empreinte = report.Fingerprint,
                comparaison = Comparable(true).ToDictionary(x => x.Key, x => x.Value[0]),
                sections = report.Sections.Select(s => new
                {
                    titre = L.T(s.Title),
                    groupes = s.Groups.Select(g => new { titre = L.T(g.Title), detail = L.T(g.Sub), donnees = g.Fields.Select(f => new { nom = L.T(f.Label), valeur = f.IsId ? f.Value : L.T(f.Value) }) })
                })
            });
        }

        void CopyAll()
        {
            if (report != null) Copy(AsText(), "Rapport complet copié");
        }

        void Export()
        {
            if (report == null) return;
            var d = new SaveFileDialog
            {
                FileName = "HWID " + report.Date.ToString("yyyy-MM-dd"), Filter = L.T("Texte") + " (*.txt)|*.txt|JSON (*.json)|*.json"
            };
            if (d.ShowDialog(w) != true) return;
            try
            {
                File.WriteAllText(d.FileName, d.FileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase) ? AsJson() : AsText(), new UTF8Encoding(true));
                ShowToast("Rapport enregistré");
            }
            catch { ShowToast("Échec de l’enregistrement"); }
        }

        // ================= fenetre =================

        void SetupWindow()
        {
            // Ecrans plus petits que la taille par defaut
            w.Width = Math.Min(w.Width, SystemParameters.WorkArea.Width);
            w.Height = Math.Min(w.Height, SystemParameters.WorkArea.Height);

            Get<Button>("BtnClose").Click += (s, e) => w.Close();
            Get<Button>("BtnMin").Click += (s, e) => w.WindowState = WindowState.Minimized;
            Get<Button>("BtnMax").Click += (s, e) => ToggleMax();
            MouseButtonEventHandler drag = (s, e) =>
            {
                if (e.ClickCount == 2) ToggleMax();
                else if (e.ButtonState == MouseButtonState.Pressed) w.DragMove();
            };
            Get<Grid>("SideDrag").MouseLeftButtonDown += drag;
            Get<Grid>("Toolbar").MouseLeftButtonDown += drag;

            w.SourceInitialized += (s, e) => HwndSource.FromHwnd(new WindowInteropHelper(w).Handle).AddHook(Hook);
            w.Loaded += (s, e) =>
            {
                LoadWallpaper();
                if (!SystemParameters.ClientAreaAnimation) return;
                var t = new ScaleTransform(1, 1);
                outer.RenderTransform = t;
                var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
                var z = new DoubleAnimation(.96, 1, TimeSpan.FromMilliseconds(240)) { EasingFunction = ease };
                t.BeginAnimation(ScaleTransform.ScaleXProperty, z);
                t.BeginAnimation(ScaleTransform.ScaleYProperty, z);
                outer.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180)));
            };
            w.LocationChanged += (s, e) => UpdateWallpaper();
            w.StateChanged += (s, e) => Shape_();
            shell.SizeChanged += (s, e) => { Shape_(); UpdateWallpaper(); };
            w.Activated += (s, e) => { shadow.Opacity = 1; ApplySelection(); };
            w.Deactivated += (s, e) => ApplySelection();
            SystemEvents.UserPreferenceChanged += OnPreference;
            w.Closed += (s, e) => SystemEvents.UserPreferenceChanged -= OnPreference;
        }

        void OnPreference(object s, UserPreferenceChangedEventArgs e)
        {
            if (e.Category != UserPreferenceCategory.General && e.Category != UserPreferenceCategory.Desktop) return;
            w.Dispatcher.BeginInvoke(new Action(() =>
            {
                ApplyTheme();
                if (e.Category == UserPreferenceCategory.Desktop) LoadWallpaper();
            }));
        }

        void ToggleMax() { w.WindowState = w.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized; }

        void Shape_()
        {
            bool max = w.WindowState == WindowState.Maximized;
            double r = max ? 0 : 20;
            shell.Margin = shadow.Margin = new Thickness(max ? 0 : 28);
            shadow.Visibility = rim.Visibility = max ? Visibility.Collapsed : Visibility.Visible;
            shell.Clip = new RectangleGeometry(new Rect(shell.RenderSize), r, r);
        }

        IntPtr Hook(IntPtr hwnd, int msg, IntPtr wp, IntPtr lp, ref bool handled)
        {
            if (msg == 0x0024) // WM_GETMINMAXINFO : ne pas recouvrir la barre des taches
            {
                var scr = System.Windows.Forms.Screen.FromHandle(hwnd);
                var m = (MinMax)Marshal.PtrToStructure(lp, typeof(MinMax));
                m.maxPos.x = scr.WorkingArea.X - scr.Bounds.X;
                m.maxPos.y = scr.WorkingArea.Y - scr.Bounds.Y;
                m.maxSize.x = scr.WorkingArea.Width;
                m.maxSize.y = scr.WorkingArea.Height;
                var src = PresentationSource.FromVisual(w);
                double k = src == null ? 1 : src.CompositionTarget.TransformToDevice.M11;
                m.minTrack.x = (int)(w.MinWidth * k);
                m.minTrack.y = (int)(w.MinHeight * k);
                Marshal.StructureToPtr(m, lp, true);
                handled = true;
            }
            else if (msg == 0x0084 && w.WindowState == WindowState.Normal) // WM_NCHITTEST : bords de redimensionnement
            {
                long v = lp.ToInt64();
                var p = shell.PointFromScreen(new Point((short)(v & 0xFFFF), (short)((v >> 16) & 0xFFFF)));
                double W = shell.ActualWidth, H = shell.ActualHeight;
                if (p.X < -6 || p.Y < -6 || p.X > W + 6 || p.Y > H + 6) return IntPtr.Zero;
                bool near = p.X < 4 || p.Y < 4 || p.X > W - 4 || p.Y > H - 4;
                if (!near) return IntPtr.Zero;
                bool l = p.X < 16, r = p.X > W - 16, t = p.Y < 16, b = p.Y > H - 16;
                int hit = t && l ? 13 : t && r ? 14 : b && l ? 16 : b && r ? 17 : p.X < 4 ? 10 : p.X > W - 4 ? 11 : p.Y < 4 ? 12 : 15;
                handled = true;
                return new IntPtr(hit);
            }
            return IntPtr.Zero;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Pt { public int x, y; }
        [StructLayout(LayoutKind.Sequential)]
        struct MinMax { public Pt reserved, maxSize, maxPos, minTrack, maxTrack; }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern bool SystemParametersInfo(int action, int size, StringBuilder buf, int flags);
    }
}
