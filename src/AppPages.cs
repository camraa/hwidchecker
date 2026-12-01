// Interface : contenu des pages.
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

namespace HwidChecker
{
    public partial class App
    {
        // ================= pages =================

        void Render(bool animate)
        {
            string q = search.Text.Trim();
            Panel p;
            string title;
            if (q.Length > 0)
            {
                foreach (var i in items.Values) i.IsChecked = false;
                p = SearchPage(q);
                title = "Résultats";
            }
            else
            {
                RadioButton item;
                if (items.TryGetValue(page, out item) && item.IsChecked != true) item.IsChecked = true;
                if (page == "appearance") { p = AppearancePage(); title = "Apparence"; }
                else if (page == "drivers") { p = DriversPage(); title = "Pilotes"; }
                else if (page == "resources") { p = ResourcesPage(); title = "Ressources"; }
                else if (report == null) { p = LoadingPage(); title = "Vue d’ensemble"; }
                else if (page == "compare") { p = ComparePage(); title = "Historique"; }
                else if (page == "anticheat") { p = AntiCheatPage(); title = "Anti-triche"; }
                else if (page == "live") { p = LivePage(); title = "En direct"; }
                else if (page == "net") { p = NetPage(); title = "Test réseau"; }
                else if (page == "share") { p = SharePage(); title = "Partager"; }
                else
                {
                    var s = report.Sections.FirstOrDefault(x => x.Key == page);
                    p = s == null ? OverviewPage() : SectionPage(s);
                    title = s == null ? "Vue d’ensemble" : s.Title;
                }
            }
            Get<TextBlock>("PageTitle").Text = L.T(title);
            host.Children.Clear();
            host.Children.Add(p);
            if (animate && SystemParameters.ClientAreaAnimation)
            {
                var t = new TranslateTransform();
                p.RenderTransform = t;
                var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
                p.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220)));
                t.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(10, 0, TimeSpan.FromMilliseconds(260)) { EasingFunction = ease });
            }
        }

        Panel LoadingPage()
        {
            var p = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 250, 0, 0) };
            var spin = new Grid { Width = 30, Height = 30, HorizontalAlignment = HorizontalAlignment.Center };
            for (int i = 0; i < 8; i++)
            {
                var r = new Rectangle { Width = 3, Height = 8, RadiusX = 1.5, RadiusY = 1.5, Opacity = .15 + i * .11, VerticalAlignment = VerticalAlignment.Top, RenderTransformOrigin = new Point(.5, 15.0 / 8) };
                r.SetResourceReference(Shape.FillProperty, "Text2");
                r.RenderTransform = new RotateTransform(i * 45);
                spin.Children.Add(r);
            }
            var rot = new RotateTransform();
            spin.RenderTransformOrigin = new Point(.5, .5);
            spin.RenderTransform = rot;
            var a = new DoubleAnimationUsingKeyFrames { RepeatBehavior = RepeatBehavior.Forever, Duration = TimeSpan.FromMilliseconds(800) };
            for (int i = 0; i < 8; i++) a.KeyFrames.Add(new DiscreteDoubleKeyFrame(i * 45, TimeSpan.FromMilliseconds(i * 100)));
            rot.BeginAnimation(RotateTransform.AngleProperty, a);
            p.Children.Add(spin);
            var t = Text("Lecture du matériel…", 13, "Text2", false);
            t.HorizontalAlignment = HorizontalAlignment.Center;
            t.Margin = new Thickness(0, 14, 0, 0);
            p.Children.Add(t);
            return p;
        }

        Panel OverviewPage()
        {
            var p = PageRoot();

            if (newVersion != null) p.Children.Add(UpdateBanner());

            // En-tete : machine + empreinte
            var hero = new StackPanel { Margin = new Thickness(20) };
            var top = new StackPanel { Orientation = Orientation.Horizontal };
            top.Children.Add(Tile(report.IsLaptop ? "laptop" : "desktop", "#5E5CE6", 60));
            var names = new StackPanel { Margin = new Thickness(16, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            names.Children.Add(Text(Shown(report.PcName, true), 20, null, true));
            names.Children.Add(Text(report.Model, 13, "Text2", false));
            top.Children.Add(names);
            hero.Children.Add(top);

            var line = Separator(0);
            line.Margin = new Thickness(0, 18, 0, 16);
            hero.Children.Add(line);

            var fp = new Grid();
            fp.ColumnDefinitions.Add(new ColumnDefinition());
            fp.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var ft = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var fl = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            fl.Children.Add(Text("Empreinte matérielle", 12.5, "Text2", false));
            fl.Children.Add(InfoDot("Empreinte matérielle", Help.For("", "Empreinte")));
            ft.Children.Add(fl);
            var groups = Enumerable.Range(0, 8).Select(i => report.Fingerprint.Substring(i * 8, 8)).ToArray();
            for (int i = 0; i < 2; i++)
            {
                var t = Text(Shown(string.Join("  ", groups.Skip(i * 4).Take(4)), true), 15.5, null, false);
                t.FontFamily = Mono;
                t.TextWrapping = TextWrapping.NoWrap;
                t.Margin = new Thickness(0, 1, 0, 1);
                ft.Children.Add(t);
            }
            fp.Children.Add(ft);
            var copy = Capsule("Copier", true, () => Copy(report.Fingerprint, "Empreinte copiée"));
            copy.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(copy, 1);
            fp.Children.Add(copy);
            hero.Children.Add(fp);
            p.Children.Add(Card(hero));

            if (alerts.Count > 0) AddGroup(p, "Alertes", null, alerts.Select(a => (UIElement)Row(a, false)));

            AddGroup(p, "Identifiants principaux", null, report.Summary.Select(s => SummaryRow(s)));

            string[] sys = { "Version de Windows", "Build", "Type de licence", "Activation", "Version du BIOS", "Date du firmware actuel", "Dernière mise à jour" };
            var all = report.Sections.Where(s => s.Key == "windows" || s.Key == "board").SelectMany(s => s.Groups).SelectMany(g => g.Fields).ToList();
            AddGroup(p, "Windows et BIOS", null, sys.Select(k => all.FirstOrDefault(f => f.Label == k)).Where(f => f != null).Select(f => (UIElement)Row(f, false)));

            var disks = report.Sections.Where(s => s.Key == "storage").SelectMany(s => s.Groups)
                .Select(g => new { g, f = g.Fields.FirstOrDefault(x => x.Label == "Santé") }).Where(x => x.f != null).ToList();
            if (disks.Count > 0)
                AddGroup(p, "Santé des disques", null, disks.Select(x => (UIElement)Row(new Field
                {
                    Label = x.g.Title + " · " + x.g.Sub, Value = x.f.Value, State = x.f.State, Help = x.f.Help
                }, false)));

            var sec = report.Sections.FirstOrDefault(s => s.Key == "security");
            if (sec != null)
            {
                string[] keep = { "TPM 2.0", "Secure Boot", "HVCI", "Intégrité de la mémoire", "IOMMU / VT-d", "Hyperviseur", "Windows Defender" };
                var states = sec.Groups.SelectMany(g => g.Fields).Where(f => f.State != null).ToList();
                AddGroup(p, "Sécurité", null, keep.Select(k => states.FirstOrDefault(f => f.Label == k)).Where(f => f != null).Select(f => (UIElement)Row(f, false)));
            }

            AddGroup(p, "Composition de l’empreinte", null, report.Components.Select(c => (UIElement)Row(new Field
            {
                Label = c.Name, Value = c.Value, IsId = c.Used, Generic = !c.Used && c.Value != "Non communiqué",
                Help = c.Used ? "Cette valeur entre dans le calcul de l’empreinte." : "Valeur absente ou générique : elle est ignorée dans le calcul."
            }, false)));
            return p;
        }

        UIElement SummaryRow(Summary s)
        {
            var sec = report.Sections.First(x => x.Key == s.Section);
            var g = new Grid { Margin = new Thickness(0, 9, 0, 9) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(340) });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.Children.Add(Tile(sec.Icon, sec.Color, 30));

            var mid = new StackPanel { Margin = new Thickness(12, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center };
            var head = new StackPanel { Orientation = Orientation.Horizontal };
            head.Children.Add(Text(s.Label, 13, null, true));
            if (s.Help != null) head.Children.Add(InfoDot(s.Label, s.Help));
            mid.Children.Add(head);
            var sub = Text(s.Sub, 11.5, "Text2", false);
            sub.TextWrapping = TextWrapping.NoWrap;
            sub.TextTrimming = TextTrimming.CharacterEllipsis;
            mid.Children.Add(sub);
            Grid.SetColumn(mid, 1);
            g.Children.Add(mid);

            var v = Text(Shown(s.Value, s.IsId), 12.5, s.IsId ? "Text" : "Text3", false);
            if (s.IsId) v.FontFamily = Mono;
            v.TextAlignment = TextAlignment.Right;
            v.TextWrapping = TextWrapping.NoWrap;
            v.TextTrimming = TextTrimming.CharacterEllipsis;
            Grid.SetColumn(v, 2);
            g.Children.Add(v);

            var b = new Button { Content = g, Style = (Style)w.Resources["Row"] };
            AutomationProperties.SetName(b, L.T(s.Label) + " : " + Shown(s.Value, s.IsId));
            b.Click += (o, e) => Copy(s.Value, "Copié");
            return b;
        }

        Panel SectionPage(Section s)
        {
            var p = PageRoot();
            var h = new StackPanel { Margin = new Thickness(20, 20, 20, 18) };
            var tile = Tile(s.Icon, s.Color, 56);
            tile.HorizontalAlignment = HorizontalAlignment.Center;
            h.Children.Add(tile);
            var t = Text(s.Title, 19, null, true);
            t.HorizontalAlignment = HorizontalAlignment.Center;
            t.Margin = new Thickness(0, 10, 0, 3);
            h.Children.Add(t);
            var d = Text(s.Description, 13, "Text2", false);
            d.TextAlignment = TextAlignment.Center;
            h.Children.Add(d);
            p.Children.Add(Card(h));

            foreach (var g in s.Groups)
                AddGroup(p, g.Title, g.Sub, g.Fields.Select(f => (UIElement)Row(f, s.Key == "arp")));
            if (s.Groups.Count == 0) p.Children.Add(Note(s.Empty));
            if (s.Key == "arp") p.Children.Insert(1, OuiCard());
            if (s.Key == "startup") p.Children.Insert(1, StartupCard());
            return p;
        }

        static TextBlock Note(string text)
        {
            var t = Text(text, 13, "Text2", false);
            t.TextAlignment = TextAlignment.Center;
            t.Margin = new Thickness(0, 40, 0, 0);
            return t;
        }

        Panel SearchPage(string q)
        {
            var p = PageRoot();
            if (report == null) return p;
            int n = 0;
            foreach (var s in report.Sections)
                foreach (var g in s.Groups)
                {
                    // Valeurs masquees exclues : la recherche ne doit pas les reveler.
                    bool whole = Has(L.T(g.Title), q) || Has(g.Sub, q) || Has(L.T(s.Title), q);
                    var hits = g.Fields.Where(f => whole || Has(L.T(f.Label), q) || (!(cfg.Mask && f.IsId) && Has(f.IsId ? f.Value : L.T(f.Value), q))).ToList();
                    if (hits.Count == 0) continue;
                    n += hits.Count;
                    AddGroup(p, s.Title, g.Title, hits.Select(f => (UIElement)Row(f, s.Key == "arp")));
                }
            if (n == 0) p.Children.Add(Note("Aucun résultat pour « " + q + " »."));
            return p;
        }

        static bool Has(string text, string q)
        {
            return text != null && System.Globalization.CultureInfo.CurrentCulture.CompareInfo.IndexOf(text, q,
                System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) >= 0;
        }

        Panel ComparePage()
        {
            var p = PageRoot();
            var h = new StackPanel { Margin = new Thickness(20, 20, 20, 20) };
            var tile = Tile("compare", "#FF9F0A", 56);
            tile.HorizontalAlignment = HorizontalAlignment.Center;
            h.Children.Add(tile);

            string title, desc;
            var diffs = new List<string[]>(); // chemin, avant, maintenant
            if (cfg.Reference == null)
            {
                title = "Aucune référence";
                desc = "Enregistrez l’état actuel pour repérer plus tard tout identifiant modifié.";
            }
            else
            {
                var now = report.Flatten();
                foreach (var k in cfg.Reference.Keys.Union(now.Keys))
                {
                    string a, b;
                    cfg.Reference.TryGetValue(k, out a);
                    now.TryGetValue(k, out b);
                    if (a != b) diffs.Add(new[] { k, a, b });
                }
                title = diffs.Count == 0 ? "Aucun changement" : diffs.Count == 1 ? "1 changement" : diffs.Count + " changements";
                desc = "Référence enregistrée le " + cfg.ReferenceDate + ".";
            }
            var t = Text(title, 19, null, true);
            t.HorizontalAlignment = HorizontalAlignment.Center;
            t.Margin = new Thickness(0, 10, 0, 3);
            h.Children.Add(t);
            var d = Text(desc, 13, "Text2", false);
            d.TextAlignment = TextAlignment.Center;
            h.Children.Add(d);
            var save = Capsule(cfg.Reference == null ? "Enregistrer la référence" : "Remplacer la référence", true, () =>
            {
                cfg.Reference = report.Flatten();
                cfg.ReferenceDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                ShowToast(cfg.Save() ? "Référence enregistrée" : "Impossible d’enregistrer la référence");
                Render(false);
            });
            save.HorizontalAlignment = HorizontalAlignment.Center;
            save.Margin = new Thickness(0, 16, 0, 0);
            h.Children.Add(save);
            p.Children.Add(Card(h));

            foreach (var x in diffs)
                AddGroup(p, x[0], null, new UIElement[]
                {
                    Row(new Field { Label = "Avant", Value = x[1] ?? "Absent", IsId = x[1] != null }, false),
                    Row(new Field { Label = "Maintenant", Value = x[2] ?? "Absent", IsId = x[2] != null }, false)
                });
            ComparePcCard(p);
            HistoryList(p);
            return p;
        }

        Panel DriversPage()
        {
            var p = PageRoot();
            var h = new StackPanel { Margin = new Thickness(24, 20, 24, 20) };
            var tile = Tile("refresh", "#FF375F", 56);
            tile.HorizontalAlignment = HorizontalAlignment.Center;
            h.Children.Add(tile);
            var list = drivers ?? new List<Driver>();
            string title = scanning ? scanText : !scanned ? "Pilotes"
                : list.Any(d => d.State == "error") && !list.Any(d => d.State == "update") ? "Vérification impossible"
                : list.Any(d => d.State == "update") ? list.Count(d => d.State == "update") + " à mettre à jour" : "Aucune mise à jour";
            var t = Text(title, 19, null, true);
            t.HorizontalAlignment = HorizontalAlignment.Center;
            t.Margin = new Thickness(0, 10, 0, 3);
            if (scanning) scanLabel = t;
            h.Children.Add(t);
            var desc = Text("Compare les pilotes installés à Windows Update, au catalogue Microsoft et à NVIDIA. Seuls les modèles de composants sont envoyés, jamais les numéros de série.", 13, "Text2", false);
            desc.TextAlignment = TextAlignment.Center;
            desc.MaxWidth = 560;
            h.Children.Add(desc);
            var go = Capsule(scanned ? "Relancer l’analyse" : "Lancer l’analyse", true, ScanDrivers);
            go.IsEnabled = !scanning;
            go.HorizontalAlignment = HorizontalAlignment.Center;
            go.Margin = new Thickness(0, 16, 0, 0);
            AutomationProperties.SetAutomationId(go, "scan");
            h.Children.Add(go);
            p.Children.Add(Card(h));

            if (scanning) return p;
            if (drivers == null && !scanned) LoadDrivers();
            DriverGroup(p, "À mettre à jour", list.Where(d => d.State == "update"));
            DriverGroup(p, "À jour", list.Where(d => d.State == "ok"));
            DriverGroup(p, "Sans source vérifiée", list.Where(d => d.State == "none"));
            DriverGroup(p, scanned ? "Vérification impossible" : "Non vérifiés", list.Where(d => d.State == "unknown" || d.State == "error"));
            DriverGroup(p, "Fournis par Windows", list.Where(d => d.State == "windows"));
            return p;
        }

        async void LoadDrivers()
        {
            var l = await Task.Run(() => Hardware.InstalledDrivers());
            if (drivers != null) return;
            drivers = l;
            if (page == "drivers" && !scanning && search.Text.Length == 0) Render(false);
        }

        void DriverGroup(Panel p, string title, IEnumerable<Driver> set)
        {
            var l = set.ToList();
            if (l.Count > 0) AddGroup(p, title, l.Count.ToString(), l.Select(d => DriverRow(d)));
        }

        UIElement DriverRow(Driver d)
        {
            var g = new Grid { Margin = new Thickness(0, 9, 0, 9) };
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            string help = d.State == "update" ? (d.Url != null ? "Une version plus récente existe pour cet identifiant matériel exact. La ligne ouvre sa page officielle."
                                                              : "Une version plus récente existe, mais sa page officielle n’a pas pu être confirmée : aucun lien n’est donné.")
                : d.State == "ok" ? "La source officielle ne propose rien de plus récent pour cet identifiant matériel. La ligne ouvre la dernière version publiée."
                : d.State == "none" ? "Aucune page officielle n’a pu être confirmée pour cet appareil : aucun lien n’est donné. Voyez le logiciel ou le site de son fabricant."
                : d.State == "windows" ? "Pilote Microsoft, mis à jour avec Windows lui-même. Sa date est souvent fixée à 2006-06-21 par Microsoft."
                : d.State == "error" ? "La source n’a pas répondu. Vérifiez la connexion, puis relancez l’analyse."
                : "Cliquez sur Lancer l’analyse pour chercher une version plus récente.";
            var left = new StackPanel { Margin = new Thickness(0, 0, 16, 0), VerticalAlignment = VerticalAlignment.Center };
            var name = new DockPanel { HorizontalAlignment = HorizontalAlignment.Left };
            var dot = InfoDot(d.Name, help);
            DockPanel.SetDock(dot, Dock.Right);
            name.Children.Add(dot);
            var n = new TextBlock { Text = d.Name, TextTrimming = TextTrimming.CharacterEllipsis };
            name.Children.Add(n);
            left.Children.Add(name);
            string date = d.Date == DateTime.MinValue ? "" : " (" + d.Date.ToString("yyyy-MM-dd") + ")";
            string sub = d.Provider + (d.Version.Length == 0 ? "" : " · " + L.T("Installée") + (L.English ? ": " : " : ") + d.Version + date);
            if (d.NewVersion != null)
                sub += " · " + L.T("Publiée") + (L.English ? ": " : " : ") + d.NewVersion + (d.NewDate == DateTime.MinValue ? "" : " (" + d.NewDate.ToString("yyyy-MM-dd") + ")");
            var st = new TextBlock { Text = sub, FontSize = 11.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 1, 0, 0) };
            st.SetResourceReference(TextBlock.ForegroundProperty, "Text2");
            left.Children.Add(st);
            g.Children.Add(left);

            var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(right, 1);
            if (d.Url != null)
            {
                var link = Text(d.Source, 13, "Accent", false);
                link.TextDecorations = TextDecorations.Underline;
                var arrow = Glyph("link", 13, "Accent", null);
                arrow.Margin = new Thickness(6, 1, 0, 0);
                right.Children.Add(link);
                right.Children.Add(arrow);
            }
            else if (d.State == "none" || d.State == "update")
                right.Children.Add(Text(d.State == "none" ? "Mise à jour non disponible" : "Lien non disponible", 12.5, "Text3", false));
            else if (d.State == "windows") right.Children.Add(Text("Via Windows Update", 12.5, "Text3", false));
            right.Children.Add(new Ellipse
            {
                Width = 10, Height = 10, Margin = new Thickness(10, 1, 0, 0), VerticalAlignment = VerticalAlignment.Center,
                Fill = d.State == "ok" ? StateBrush("on") : d.State == "update" ? StateBrush("warn") : new SolidColorBrush(Hex("#8E8E93"))
            });
            g.Children.Add(right);

            var b = new Button { Content = g, Style = (Style)w.Resources["Row"] };
            AutomationProperties.SetName(b, d.Name);
            AutomationProperties.SetHelpText(b, L.T(help));
            if (d.Url != null)
            {
                b.Cursor = Cursors.Hand;
                b.ToolTip = d.Url;
                b.Click += (s, e) => Open(d.Url);
            }
            else b.Click += (s, e) => Copy(d.Name + " " + d.Version, "Copié");
            return b;
        }

        Panel ResourcesPage()
        {
            var p = PageRoot();
            AddGroup(p, "Sordum", "Réglages de Windows", new UIElement[]
            {
                Row(new Field { Label = "Windows Defender Blocker", Value = "Defender Control", Url = "https://www.sordum.org/9480/defender-control-v2-1/",
                    Help = "Defender Control de Sordum : active ou désactive Windows Defender. Sans Defender ni autre antivirus, ce PC n’est plus protégé, et l’outil est parfois signalé par les antivirus." }, false),
                Row(new Field { Label = "Windows Update Blocker", Value = "Windows Update Blocker", Url = "https://www.sordum.org/9470/windows-update-blocker-v1-8/",
                    Help = "Active ou désactive les mises à jour automatiques de Windows. Bloquées, les corrections de sécurité ne sont plus installées." }, false)
            });
            AddGroup(p, "Utilitaires", null, new UIElement[]
            {
                Row(new Field { Label = "WinRAR", Value = "win-rar.com", Url = "https://www.win-rar.com/download.html",
                    Help = "Création et extraction d’archives RAR et ZIP. Page de téléchargement officielle." }, false),
                Row(new Field { Label = "Chris Titus Tech", Value = "christitus.com", Url = "https://christitus.com/windows-tool/",
                    Help = "Présentation officielle de WinUtil : installation de programmes, réglages et réparation de Windows." }, false),
                Row(new Field { Label = "WinUtil (code source)", Value = "GitHub", Url = "https://github.com/ChrisTitusTech/winutil",
                    Help = "Dépôt GitHub officiel de l’outil de Chris Titus." }, false)
            });
            return p;
        }

        UIElement SettingRow(string label, string help, FrameworkElement control)
        {
            var g = new Grid { Margin = new Thickness(14, 0, 14, 0), MinHeight = 48 };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            var l = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            l.Children.Add(Text(label, 13, null, false));
            l.Children.Add(InfoDot(label, help));
            g.Children.Add(l);
            control.HorizontalAlignment = HorizontalAlignment.Right;
            control.VerticalAlignment = VerticalAlignment.Center;
            AutomationProperties.SetName(control, L.T(label));
            Grid.SetColumn(control, 1);
            g.Children.Add(control);
            return g;
        }

        Panel AppearancePage()
        {
            var p = PageRoot();

            var seg = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(2) };
            foreach (var o in new[] { new[] { "auto", "Automatique" }, new[] { "light", "Clair" }, new[] { "dark", "Sombre" } })
            {
                string key = o[0];
                var r = new RadioButton { Content = L.T(o[1]), GroupName = "theme", Style = (Style)w.Resources["Segment"], IsChecked = cfg.Theme == key };
                r.Checked += (s, e) => { cfg.Theme = key; cfg.Save(); ApplyTheme(); };
                seg.Children.Add(r);
            }
            var segBox = new Border { CornerRadius = new CornerRadius(15), Child = seg };
            segBox.SetResourceReference(Border.BackgroundProperty, "Control");

            var slide = new StackPanel { Orientation = Orientation.Horizontal };
            var a = Text("Transparent", 12, "Text2", false);
            var b = Text("Teinté", 12, "Text2", false);
            var sl = new Slider { Minimum = 0, Maximum = 1, Value = cfg.Glass, Width = 190, Margin = new Thickness(10, 0, 10, 0), SmallChange = .05, LargeChange = .1 };
            AutomationProperties.SetName(sl, "Verre");
            sl.ValueChanged += (s, e) => { cfg.Glass = sl.Value; ApplyTheme(); };
            sl.LostMouseCapture += (s, e) => cfg.Save();
            sl.LostKeyboardFocus += (s, e) => cfg.Save();
            slide.Children.Add(a); slide.Children.Add(sl); slide.Children.Add(b);

            var sw = new CheckBox { Style = (Style)w.Resources["Switch"], IsChecked = cfg.Mask };
            sw.Click += (s, e) =>
            {
                cfg.Mask = sw.IsChecked == true;
                cfg.Save();
                SetIcon("BtnMask", cfg.Mask ? "eyeoff" : "eye");
            };

            var lang = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(2) };
            foreach (var o in new[] { new[] { "fr", "Français" }, new[] { "en", "English" } })
            {
                string key = o[0];
                var r = new RadioButton { Content = o[1], GroupName = "lang", Style = (Style)w.Resources["Segment"], IsChecked = cfg.Lang == key };
                r.Checked += (s, e) => SetLang(key);
                lang.Children.Add(r);
            }
            var langBox = new Border { CornerRadius = new CornerRadius(15), Child = lang };
            langBox.SetResourceReference(Border.BackgroundProperty, "Control");

            AddGroup(p, "Affichage", null, new[]
            {
                SettingRow("Langue", "Langue de l’interface et des explications.", langBox),
                SettingRow("Thème", "Automatique suit le réglage clair ou sombre de Windows.", segBox),
                SettingRow("Verre", "Règle la transparence de la fenêtre, qui laisse apparaître les couleurs du fond d’écran.", slide)
            });
            var up = new StackPanel { Orientation = Orientation.Horizontal };
            var st = Text(VersionText + " · " + L.T(updateState), 12.5, "Text2", false);
            st.Margin = new Thickness(0, 0, 12, 0);
            up.Children.Add(st);
            up.Children.Add(Capsule("Vérifier", false, () => { CheckUpdate(true); Render(false); }));
            var auto = new CheckBox { Style = (Style)w.Resources["Switch"], IsChecked = !cfg.SkipUpdateCheck };
            auto.Click += (s, e) => { cfg.SkipUpdateCheck = auto.IsChecked != true; cfg.Save(); };
            AddGroup(p, "Mises à jour", null, new[]
            {
                SettingRow("Version de HWID Checker", "Compare cette version à celles publiées sur GitHub. Rien n’est téléchargé ni installé sans vous.", up),
                SettingRow("Vérifier au démarrage", "Interroge GitHub une fois à chaque lancement.", auto)
            });
            var al = new CheckBox { Style = (Style)w.Resources["Switch"], IsChecked = !cfg.NoAlerts };
            al.Click += (s, e) => { cfg.NoAlerts = al.IsChecked != true; cfg.Save(); if (report != null) BuildAlerts(); };
            var diag = Capsule("Copier le diagnostic", false, CopyDiagnostic);
            AutomationProperties.SetAutomationId(diag, "diag");
            AddGroup(p, "Alertes et aide", null, new[]
            {
                SettingRow("Alertes", "Prévient si un disque faiblit, si un composant chauffe trop, ou si une adresse MAC ou un identifiant change. Actif tant que l’application est ouverte.", al),
                SettingRow("Diagnostic", "Rapport technique à envoyer en cas de bug : versions, mesures et erreurs. Il ne contient aucun identifiant, nom ni adresse.", diag)
            });
            AddGroup(p, "Confidentialité", null, new[]
            {
                SettingRow("Masquer les identifiants", "Remplace les identifiants par des points à l’écran, pour une capture ou un partage. La copie et l’export gardent les vraies valeurs.", sw)
            });
            return p;
        }
    }
}
