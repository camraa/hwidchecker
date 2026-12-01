// Interface : éléments visuels (tuiles, cartes, textes) et barre latérale.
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
        // ================= elements visuels =================

        static FrameworkElement Glyph(string key, double size, string brushKey, Brush brush)
        {
            var p = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse(Icons[key]), Width = 24, Height = 24, StrokeThickness = 1.9,
                StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round
            };
            if (brush != null) p.Stroke = brush; else p.SetResourceReference(Shape.StrokeProperty, brushKey);
            return new Viewbox { Width = size, Height = size, Child = p };
        }

        static Color Hex(string c) { return (Color)ColorConverter.ConvertFromString(c); }

        static Color Mix(Color a, Color b, double t)
        {
            return Color.FromArgb(255, (byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));
        }

        /// <summary>Icone coloree facon macOS : degrade, reflet et glyphe blanc.</summary>
        static FrameworkElement Tile(string icon, string color, double size)
        {
            Color c = Hex(color);
            var g = new Grid { Width = size, Height = size, VerticalAlignment = VerticalAlignment.Center };
            g.Children.Add(new Border
            {
                CornerRadius = new CornerRadius(size * .27),
                Background = new LinearGradientBrush(Mix(c, Colors.White, .22), Mix(c, Colors.Black, .06), 90)
            });
            g.Children.Add(new Border
            {
                CornerRadius = new CornerRadius(size * .27), BorderThickness = new Thickness(size > 40 ? 1.2 : .8),
                BorderBrush = new LinearGradientBrush(Color.FromArgb(150, 255, 255, 255), Color.FromArgb(25, 255, 255, 255), 80)
            });
            var gl = Glyph(icon, size * .66, null, Brushes.White);
            gl.HorizontalAlignment = HorizontalAlignment.Center;
            gl.VerticalAlignment = VerticalAlignment.Center;
            g.Children.Add(gl);
            return g;
        }

        static TextBlock Text(string t, double size, string brush, bool bold)
        {
            var b = new TextBlock { Text = L.T(t), FontSize = size, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
            if (bold) b.FontWeight = FontWeights.SemiBold;
            if (brush != null) b.SetResourceReference(TextBlock.ForegroundProperty, brush);
            return b;
        }

        static Border Card(UIElement child)
        {
            var b = new Border { CornerRadius = new CornerRadius(16), BorderThickness = new Thickness(1), Child = child };
            b.SetResourceReference(Border.BackgroundProperty, "Card");
            b.SetResourceReference(Border.BorderBrushProperty, "CardBorder");
            return b;
        }

        static Border Separator(double left)
        {
            var b = new Border { Height = 1, Margin = new Thickness(left, 0, 14, 0) };
            b.SetResourceReference(Border.BackgroundProperty, "Sep");
            return b;
        }

        Button Capsule(string text, bool accent, Action click)
        {
            var b = new Button { Content = L.T(text), Style = (Style)w.Resources[accent ? "CapsuleAccent" : "Capsule"] };
            b.Click += (s, e) => click();
            return b;
        }

        /// <summary>Point d'information : survol ou clic pour lire l'explication.</summary>
        FrameworkElement InfoDot(string title, string help)
        {
            var i = new TextBlock { Text = "i", FontSize = 10, FontWeight = FontWeights.Bold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, -1, 0, 0) };
            i.SetResourceReference(TextBlock.ForegroundProperty, "Text2");
            var dot = new Border { Width = 15, Height = 15, CornerRadius = new CornerRadius(7.5), Margin = new Thickness(6, 1, 0, 0), Child = i, Cursor = Cursors.Help, VerticalAlignment = VerticalAlignment.Center };
            dot.SetResourceReference(Border.BackgroundProperty, "Dot");

            var body = new StackPanel();
            body.Children.Add(new TextBlock { Text = L.T(title), FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 2) });
            body.Children.Add(new TextBlock { Text = L.T(help), TextWrapping = TextWrapping.Wrap, Opacity = .82, LineHeight = 17 });
            var tip = new ToolTip { Content = body, Placement = System.Windows.Controls.Primitives.PlacementMode.Right, HorizontalOffset = 6, PlacementTarget = dot };
            foreach (var k in new[] { "Tip", "CardBorder", "Text" }) tip.SetResourceReference(TagKeys(k), k);
            tip.Resources = w.Resources;
            dot.ToolTip = tip;
            ToolTipService.SetInitialShowDelay(dot, 60);
            ToolTipService.SetShowDuration(dot, 60000);
            AutomationProperties.SetHelpText(dot, L.T(help));

            dot.MouseEnter += (s, e) =>
            {
                dot.SetResourceReference(Border.BackgroundProperty, "Accent");
                i.Foreground = Brushes.White;
            };
            dot.MouseLeave += (s, e) =>
            {
                dot.SetResourceReference(Border.BackgroundProperty, "Dot");
                i.SetResourceReference(TextBlock.ForegroundProperty, "Text2");
            };
            // Le clic ne doit pas copier la ligne.
            dot.PreviewMouseLeftButtonDown += (s, e) => { tip.IsOpen = true; e.Handled = true; };
            return dot;
        }

        static DependencyProperty TagKeys(string k)
        {
            return k == "Tip" ? Control.BackgroundProperty : k == "Text" ? Control.ForegroundProperty : Control.BorderBrushProperty;
        }

        static Brush StateBrush(string state)
        {
            return new SolidColorBrush(Hex(state == "on" ? "#30D158" : state == "warn" ? "#FF9F0A" : "#FF453A"));
        }

        FrameworkElement Pill(string text, Color c)
        {
            return new Border
            {
                CornerRadius = new CornerRadius(8), Background = new SolidColorBrush(Color.FromArgb(38, c.R, c.G, c.B)),
                Padding = new Thickness(8, 1, 8, 2), Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock { Text = L.T(text), FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(dark ? Mix(c, Colors.White, .25) : Mix(c, Colors.Black, .3)) }
            };
        }

        Button Row(Field f, bool maskLabel)
        {
            string label = maskLabel && cfg.Mask ? System.Text.RegularExpressions.Regex.Replace(f.Label, @"\d", "•") : f.Label;
            var g = new Grid { Margin = new Thickness(0, 9, 0, 9) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition());
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 22, 0) };
            left.Children.Add(Text(label, 13, null, false));
            if (f.Help != null) left.Children.Add(InfoDot(f.Label, f.Help));
            if (f.Generic) left.Children.Add(Pill("Générique", Hex("#8E8E93")));
            if (f.Alert != null) left.Children.Add(Pill(f.Alert, Hex("#FF9500")));
            g.Children.Add(left);

            var right = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            FrameworkElement value;
            if (f.State != null)
            {
                right.Children.Add(Text(f.Value, 13, "Text2", false));
                right.Children.Add(new Ellipse { Width = 10, Height = 10, Fill = StateBrush(f.State), Margin = new Thickness(9, 1, 0, 0), VerticalAlignment = VerticalAlignment.Center });
                value = right;
            }
            else if (f.Url != null)
            {
                var link = Text(f.Value, 13, "Accent", false);
                link.TextDecorations = TextDecorations.Underline;
                var arrow = Glyph("link", 13, "Accent", null);
                arrow.Margin = new Thickness(7, 1, 0, 0);
                right.Children.Add(link);
                right.Children.Add(arrow);
                value = right;
            }
            else
            {
                var t = Text(Shown(f.Value, f.IsId), f.IsId ? 12.5 : 13, f.IsId && !f.Generic ? "Text" : f.Value == "Non communiqué" ? "Text3" : "Text2", false);
                if (f.IsId) t.FontFamily = Mono;
                t.TextAlignment = TextAlignment.Right;
                value = t;
            }
            Grid.SetColumn(value, 1);
            g.Children.Add(value);

            var copy = Glyph("copy", 14, "Text2", null);
            copy.Margin = new Thickness(8, 0, 0, 0);
            copy.Opacity = 0;
            left.Children.Add(copy);

            var b = new Button { Content = g, Style = (Style)w.Resources["Row"] };
            AutomationProperties.SetName(b, L.T(label) + " : " + Shown(f.IsId ? f.Value : L.T(f.Value), f.IsId));
            if (f.Help != null) AutomationProperties.SetHelpText(b, L.T(f.Help));
            if (f.Url != null)
            {
                copy.Visibility = Visibility.Collapsed;
                b.Cursor = Cursors.Hand;
                b.ToolTip = f.Url;
                b.Click += (s, e) => Open(f.Url);
                return b;
            }
            b.MouseEnter += (s, e) => copy.Opacity = 1;
            b.MouseLeave += (s, e) => copy.Opacity = 0;
            b.Click += (s, e) => Copy(f.IsId ? f.Value : L.T(f.Value), "Copié");
            return b;
        }

        void AddGroup(Panel p, string title, string sub, IEnumerable<UIElement> rows)
        {
            if (title != null)
            {
                var h = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(14, 22, 14, 8) };
                h.Children.Add(Text(title, 14, null, true));
                if (!string.IsNullOrEmpty(sub))
                {
                    var t = Text(sub, 12.5, "Text2", false);
                    t.Margin = new Thickness(9, 1, 0, 0);
                    h.Children.Add(t);
                }
                p.Children.Add(h);
            }
            var list = new StackPanel { Margin = new Thickness(0, 4, 0, 4) };
            foreach (var r in rows)
            {
                if (list.Children.Count > 0) list.Children.Add(Separator(14));
                list.Children.Add(r);
            }
            p.Children.Add(Card(list));
        }

        static StackPanel PageRoot()
        {
            return new StackPanel { Margin = new Thickness(26, 68, 26, 28), MaxWidth = 860 };
        }

        // ================= barre laterale =================

        void BuildSidebar()
        {
            side.Children.Clear();
            items.Clear();
            AddItem("overview", "Vue d’ensemble", "overview", "#5E5CE6");
            string cat = null;
            if (report != null)
                foreach (var s in report.Sections)
                {
                    if (s.Category != cat) AddHeader(cat = s.Category);
                    AddItem(s.Key, s.Title, s.Icon, s.Color);
                    if (s.Key == "arp") AddItem("net", "Test réseau", "ping", "#34C759");
                }
            if (report != null)
            {
                AddItem("anticheat", "Anti-triche", "game", "#BF5AF2");
                AddItem("live", "En direct", "live", "#FF9500");
            }
            AddHeader("Outils");
            AddItem("drivers", "Pilotes", "refresh", "#FF375F");
            AddItem("compare", "Historique", "compare", "#FF9F0A");
            if (report != null) AddItem("share", "Partager", "export", "#30B0C7");
            AddItem("resources", "Ressources", "link", "#0A84FF");
            AddItem("appearance", "Apparence", "appearance", "#636366");
        }

        void AddHeader(string t)
        {
            var b = Text(t, 11.5, "Text2", true);
            b.Margin = new Thickness(8, 8, 0, 3);
            side.Children.Add(b);
        }

        void AddItem(string key, string title, string icon, string color)
        {
            var p = new StackPanel { Orientation = Orientation.Horizontal };
            p.Children.Add(Tile(icon, color, 20));
            p.Children.Add(new TextBlock { Text = L.T(title), Margin = new Thickness(9, 0, 0, 1), VerticalAlignment = VerticalAlignment.Center });
            var r = new RadioButton { Content = p, Style = (Style)w.Resources["SideItem"] };
            AutomationProperties.SetName(r, L.T(title));
            AutomationProperties.SetAutomationId(r, "nav-" + key);
            r.IsChecked = key == page && search.Text.Length == 0;
            r.Checked += (s, e) => Go(key);
            items[key] = r;
            side.Children.Add(r);
        }

        void Go(string key)
        {
            page = key;
            if (search.Text.Length > 0) search.Clear(); // declenche Render
            scroller.ScrollToTop();
            Render(true);
        }
    }
}
