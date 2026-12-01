// Interface : notification, thème clair / sombre et effets de verre.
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
        // ================= notification =================

        void ShowToast(string text)
        {
            Get<TextBlock>("ToastText").Text = L.T(text);
            var a = new DoubleAnimationUsingKeyFrames();
            a.KeyFrames.Add(new LinearDoubleKeyFrame(1, TimeSpan.FromMilliseconds(150)));
            a.KeyFrames.Add(new LinearDoubleKeyFrame(1, TimeSpan.FromMilliseconds(1700)));
            a.KeyFrames.Add(new LinearDoubleKeyFrame(0, TimeSpan.FromMilliseconds(2100)));
            toast.BeginAnimation(UIElement.OpacityProperty, a);
        }

        // ================= theme =================

        static bool SystemDark()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                    return k != null && Convert.ToInt32(k.GetValue("AppsUseLightTheme", 1)) == 0;
            }
            catch { return false; }
        }

        void Set(string key, string color) { Set(key, Hex(color)); }

        void Set(string key, Color c)
        {
            var b = new SolidColorBrush(c);
            b.Freeze();
            w.Resources[key] = b;
        }

        static Color Alpha(string c, double a)
        {
            Color x = Hex(c);
            return Color.FromArgb((byte)(255 * a), x.R, x.G, x.B);
        }

        void ApplyTheme()
        {
            bool was = dark;
            dark = cfg.Theme == "dark" || (cfg.Theme == "auto" && SystemDark());
            double g = cfg.Glass;
            if (dark)
            {
                Set("Text", "#F2FFFFFF"); Set("Text2", "#A3FFFFFF"); Set("Text3", "#6EFFFFFF");
                Set("Accent", "#0A84FF"); Set("Card", "#0FFFFFFF"); Set("CardBorder", "#12FFFFFF"); Set("Sep", "#17FFFFFF");
                Set("Hover", "#14FFFFFF"); Set("Control", "#1FFFFFFF"); Set("Field", "#14FFFFFF"); Set("Dot", "#24FFFFFF");
                Set("SwitchOff", "#33FFFFFF"); Set("Scroll", "#59FFFFFF"); Set("Tip", "#FF3A3A3D"); Set("LightOff", "#4DFFFFFF"); Set("Surface", "#FF29292B");
                Set("Glass", "#1AFFFFFF"); Set("GlassBase", "#8C2B2B2E"); Set("WindowRim", "#38FFFFFF");
                Set("SidebarTint", Alpha("#2A2A2D", .45 + .53 * g)); Set("ContentTint", Alpha("#1C1C1E", .72 + .28 * g));
                Rim("#66FFFFFF", "#14FFFFFF", "#33FFFFFF");
            }
            else
            {
                Set("Text", "#E6000000"); Set("Text2", "#A8000000"); Set("Text3", "#80000000");
                Set("Accent", "#0A7AFF"); Set("Card", "#99FFFFFF"); Set("CardBorder", "#0F000000"); Set("Sep", "#14000000");
                Set("Hover", "#0D000000"); Set("Control", "#14000000"); Set("Field", "#80FFFFFF"); Set("Dot", "#17000000");
                Set("SwitchOff", "#26000000"); Set("Scroll", "#4D000000"); Set("Tip", "#FFFFFFFF"); Set("LightOff", "#2E000000"); Set("Surface", "#FFFAFAFB");
                Set("Glass", "#66FFFFFF"); Set("GlassBase", "#99FFFFFF"); Set("WindowRim", "#33000000");
                Set("SidebarTint", Alpha("#F0F0F4", .68 + .31 * g)); Set("ContentTint", Alpha("#F7F7F9", .84 + .16 * g));
                Rim("#FFFFFFFF", "#26000000", "#B3FFFFFF");
            }
            ApplySelection();
            // Les pastilles calculent leur couleur a la construction.
            if (was != dark && host != null && host.Children.Count > 0 && page != "appearance") Render(false);
        }

        void Rim(string a, string b, string c)
        {
            var l = new LinearGradientBrush { StartPoint = new Point(.2, 0), EndPoint = new Point(.8, 1) };
            l.GradientStops.Add(new GradientStop(Hex(a), 0));
            l.GradientStops.Add(new GradientStop(Hex(b), .5));
            l.GradientStops.Add(new GradientStop(Hex(c), 1));
            l.Freeze();
            w.Resources["GlassRim"] = l;
        }

        void ApplySelection()
        {
            bool on = w.IsActive;
            w.Resources["Selection"] = w.Resources[on ? "Accent" : "Control"];
            w.Resources["SelectionText"] = on ? Brushes.White : w.Resources["Text"];
        }

        // ================= verre =================

        /// <summary>Pastille qui floute le contenu passant dessous.</summary>
        void SetupLens(string name)
        {
            var g = Get<Grid>(name);
            var brush = new VisualBrush(host) { ViewboxUnits = BrushMappingMode.Absolute, ViewportUnits = BrushMappingMode.RelativeToBoundingBox, Stretch = Stretch.Fill };
            g.Children.Add(new Rectangle { Fill = brush, Opacity = .55, Effect = new BlurEffect { Radius = 9, KernelType = KernelType.Gaussian } });
            lenses.Add(brush);
            lensHosts.Add(g);
            g.SizeChanged += (s, e) => { g.Clip = new RectangleGeometry(new Rect(g.RenderSize), 18, 18); UpdateLenses(); };
            scroller.ScrollChanged += (s, e) => UpdateLenses();
        }

        void UpdateLenses()
        {
            for (int i = 0; i < lenses.Count; i++)
            {
                var g = lensHosts[i];
                if (g.ActualWidth < 1 || !g.IsVisible) continue;
                Point o = g.TranslatePoint(new Point(0, 0), host);
                lenses[i].Viewbox = new Rect(o, g.RenderSize);
            }
        }

        /// <summary>Fond d'ecran fortement floute, aligne sur la position de la fenetre.</summary>
        void LoadWallpaper()
        {
            try
            {
                var sb = new StringBuilder(520);
                SystemParametersInfo(0x73, sb.Capacity, sb, 0); // SPI_GETDESKWALLPAPER
                string path = sb.ToString();
                if (!File.Exists(path))
                    path = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Themes\TranscodedWallpaper");
                BitmapSource img = null;
                if (File.Exists(path))
                {
                    var bi = new BitmapImage();
                    bi.BeginInit();
                    bi.CacheOption = BitmapCacheOption.OnLoad;
                    bi.DecodePixelWidth = 192;
                    bi.UriSource = new Uri(path);
                    bi.EndInit();
                    img = bi;
                }
                wallBrush = new ImageBrush(img == null ? Fallback() : Blur(img)) { Stretch = Stretch.Fill, ViewboxUnits = BrushMappingMode.RelativeToBoundingBox };
            }
            catch { wallBrush = new ImageBrush(Fallback()) { Stretch = Stretch.Fill }; }
            RenderOptions.SetBitmapScalingMode(wallBrush, BitmapScalingMode.HighQuality);
            wall.Fill = wallBrush;
            UpdateWallpaper();
        }

        static BitmapSource Fallback()
        {
            var v = new DrawingVisual();
            using (var d = v.RenderOpen())
            {
                d.DrawRectangle(new LinearGradientBrush(Hex("#3B6FD8"), Hex("#E0729A"), 35), null, new Rect(0, 0, 192, 108));
                d.DrawEllipse(new RadialGradientBrush(Hex("#CCFFB26B"), Hex("#00FFB26B")), null, new Point(150, 20), 90, 70);
            }
            var r = new RenderTargetBitmap(192, 108, 96, 96, PixelFormats.Pbgra32);
            r.Render(v);
            return r;
        }

        static BitmapSource Blur(BitmapSource src)
        {
            // Recadrage comme le mode "Remplir" de Windows
            double ratio = SystemParameters.PrimaryScreenWidth / SystemParameters.PrimaryScreenHeight;
            int cw = Math.Min(src.PixelWidth, (int)(src.PixelHeight * ratio)), ch = Math.Min(src.PixelHeight, (int)(src.PixelWidth / ratio));
            var crop = new CroppedBitmap(src, new Int32Rect((src.PixelWidth - cw) / 2, (src.PixelHeight - ch) / 2, cw, ch));
            var conv = new FormatConvertedBitmap(crop, PixelFormats.Bgr32, null, 0);
            int W = conv.PixelWidth, H = conv.PixelHeight, R = 9;
            var px = new byte[W * H * 4];
            conv.CopyPixels(px, W * 4, 0);
            var tmp = new byte[px.Length];
            for (int pass = 0; pass < 3; pass++)
            {
                Box(px, tmp, W, H, R, true);
                Box(tmp, px, W, H, R, false);
            }
            for (int i = 0; i < px.Length; i += 4) // couleurs un peu plus vives, comme le verre macOS
            {
                double l = px[i] * .114 + px[i + 1] * .587 + px[i + 2] * .299;
                for (int c = 0; c < 3; c++) px[i + c] = (byte)Math.Max(0, Math.Min(255, l + (px[i + c] - l) * 1.5));
            }
            var b = BitmapSource.Create(W, H, 96, 96, PixelFormats.Bgr32, null, px, W * 4);
            b.Freeze();
            return b;
        }

        static void Box(byte[] a, byte[] o, int W, int H, int R, bool horizontal)
        {
            int n = horizontal ? W : H, m = horizontal ? H : W;
            int step = horizontal ? 4 : W * 4, row = horizontal ? W * 4 : 4;
            for (int j = 0; j < m; j++)
                for (int c = 0; c < 3; c++)
                {
                    int sum = 0, s = j * row + c;
                    for (int k = -R; k <= R; k++) sum += a[s + Math.Max(0, Math.Min(n - 1, k)) * step];
                    for (int i = 0; i < n; i++)
                    {
                        o[s + i * step] = (byte)(sum / (2 * R + 1));
                        sum += a[s + Math.Min(n - 1, i + R + 1) * step] - a[s + Math.Max(0, i - R) * step];
                    }
                }
        }

        void UpdateWallpaper()
        {
            if (wallBrush == null || w.WindowState == WindowState.Minimized || PresentationSource.FromVisual(shell) == null || shell.ActualWidth < 1) return;
            var a = shell.PointToScreen(new Point(0, 0));
            var b = shell.PointToScreen(new Point(shell.ActualWidth, shell.ActualHeight));
            var scr = System.Windows.Forms.Screen.FromHandle(new WindowInteropHelper(w).Handle).Bounds;
            double vw = Math.Min(1, (b.X - a.X) / scr.Width), vh = Math.Min(1, (b.Y - a.Y) / scr.Height);
            double x = Math.Max(0, Math.Min(1 - vw, (a.X - scr.X) / scr.Width)), y = Math.Max(0, Math.Min(1 - vh, (a.Y - scr.Y) / scr.Height));
            wallBrush.Viewbox = new Rect(x, y, vw, vh);
        }
    }
}
