using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WellPaper.Models;

namespace WellPaper.Helpers
{
    internal static class BuiltInPreviewGenerator
    {
        private const int PreviewWidth = 320;
        private const int PreviewHeight = 180;

        private static readonly Dictionary<string, BitmapSource> Cache = new Dictionary<string, BitmapSource>(StringComparer.OrdinalIgnoreCase);

        private static readonly Dictionary<string, string> PreviewImageFiles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["builtin-ascii-eye"] = "ascii-eye.png",
            ["builtin-ascii-scorpion"] = "ascii-scorpion.png",
            ["builtin-ascii-butterfly"] = "ascii-butterfly.png",
            ["builtin-ascii-sakura-volcano"] = "ascii-sakura-volcano.png"
        };

        public static void PopulateMissingBuiltInThumbnails(IEnumerable<WallpaperItem> items)
        {
            foreach (WallpaperItem item in items)
            {
                if (item.IsBuiltIn && item.Thumbnail == null)
                {
                    item.Thumbnail = GetOrCreate(item.Id);
                }
            }
        }

        public static BitmapSource GetPreviewById(string id)
        {
            return GetOrCreate(id);
        }

        public static void ClearCache()
        {
            Cache.Clear();
        }

        private static BitmapSource GetOrCreate(string id)
        {
            if (Cache.TryGetValue(id, out BitmapSource? cached))
            {
                return cached;
            }

            BitmapSource? loadedImage = TryLoadPreviewImage(id);
            if (loadedImage != null)
            {
                Cache[id] = loadedImage;
                return loadedImage;
            }

            var visual = new DrawingVisual();
            using (DrawingContext dc = visual.RenderOpen())
            {
                dc.PushClip(new RectangleGeometry(new Rect(0, 0, PreviewWidth, PreviewHeight)));
                DrawPreview(dc, id);
                dc.Pop();
            }

            var rtb = new RenderTargetBitmap(PreviewWidth, PreviewHeight, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(visual);

            int stride = PreviewWidth * 4;
            byte[] pixels = new byte[PreviewHeight * stride];
            rtb.CopyPixels(pixels, stride, 0);

            BitmapSource frozen = BitmapSource.Create(
                PreviewWidth,
                PreviewHeight,
                96,
                96,
                PixelFormats.Pbgra32,
                null,
                pixels,
                stride);
            frozen.Freeze();

            Cache[id] = frozen;
            return frozen;
        }

        private static BitmapSource? TryLoadPreviewImage(string id)
        {
            if (!PreviewImageFiles.TryGetValue(id, out string? fileName))
            {
                return null;
            }

            string path = Path.Combine(AppContext.BaseDirectory, "Assets", "Previews", fileName);
            if (!File.Exists(path))
            {
                return null;
            }

            try
            {
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.DecodePixelWidth = 360;
                bmp.UriSource = new Uri(path, UriKind.Absolute);
                bmp.EndInit();
                bmp.Freeze();
                return bmp;
            }
            catch
            {
                return null;
            }
        }

        private static void DrawPreview(DrawingContext dc, string id)
        {
            switch (id)
            {
                case "builtin-aurora-particles": DrawAurora(dc); break;
                case "builtin-cyber-matrix": DrawMatrix(dc); break;
                case "builtin-neon-waves": DrawWaves(dc); break;
                case "builtin-starfield": DrawStarfield(dc); break;
                case "builtin-just-clock": DrawClock(dc); break;
                case "builtin-synthwave-sunset": DrawSynthwave(dc); break;
                case "builtin-rainy-window": DrawRainy(dc); break;
                case "builtin-fireflies": DrawFireflies(dc); break;
                case "builtin-ocean-bokeh": DrawOcean(dc); break;
                case "builtin-geometric-mesh": DrawMesh(dc); break;
                case "builtin-lava-lamp": DrawLava(dc); break;
                case "builtin-snowfall": DrawSnow(dc); break;
                case "builtin-hexagon-pulse": DrawHexagon(dc); break;
                case "builtin-sakura-petals": DrawSakura(dc); break;
                case "builtin-solar-system": DrawSolar(dc); break;
                case "ws-cyber-tokyo": DrawWsCyberTokyo(dc); break;
                case "ws-anime-sunset": DrawWsAnimeSunset(dc); break;
                case "ws-emerald-forest": DrawWsEmeraldForest(dc); break;
                case "ws-zen-ripples": DrawWsZenRipples(dc); break;
                case "ws-nebula-drift": DrawWsNebulaDrift(dc); break;
                case "ws-obsidian-glass": DrawWsObsidianGlass(dc); break;
                default: DrawAurora(dc); break;
            }
        }

        private static Brush Solid(byte a, byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
            brush.Freeze();
            return brush;
        }

        private static Pen PenOf(byte a, byte r, byte g, byte b, double thickness)
        {
            var pen = new Pen(Solid(a, r, g, b), thickness)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round,
                LineJoin = PenLineJoin.Round
            };
            pen.Freeze();
            return pen;
        }

        private static LinearGradientBrush Linear(Color c1, Color c2, double x1 = 0, double y1 = 0, double x2 = 1, double y2 = 1)
        {
            var brush = new LinearGradientBrush(c1, c2, new Point(x1, y1), new Point(x2, y2));
            brush.Freeze();
            return brush;
        }

        private static RadialGradientBrush RadialGlow(byte a, byte r, byte g, byte b)
        {
            var brush = new RadialGradientBrush(Color.FromArgb(a, r, g, b), Color.FromArgb(0, r, g, b));
            brush.Freeze();
            return brush;
        }

        private static void FillBg(DrawingContext dc, Brush brush)
        {
            dc.DrawRectangle(brush, null, new Rect(0, 0, PreviewWidth, PreviewHeight));
        }

        private static void DrawGlow(DrawingContext dc, double cx, double cy, double rx, double ry, byte a, byte r, byte g, byte b)
        {
            dc.DrawEllipse(RadialGlow(a, r, g, b), null, new Point(cx, cy), rx, ry);
        }

        private static void DrawAurora(DrawingContext dc)
        {
            FillBg(dc, Linear(Color.FromRgb(0x10, 0x16, 0x2F), Color.FromRgb(0x06, 0x09, 0x14)));
            DrawGlow(dc, 68, 48, 128, 92, 185, 0, 212, 255);
            DrawGlow(dc, 248, 108, 134, 102, 175, 139, 92, 246);
            DrawGlow(dc, 128, 148, 112, 76, 150, 16, 185, 129);

            var pts = new[]
            {
                new Point(64, 68),
                new Point(156, 48),
                new Point(226, 104),
                new Point(122, 124),
                new Point(268, 42),
                new Point(42, 136)
            };
            dc.DrawLine(PenOf(90, 103, 232, 249, 1.4), pts[0], pts[1]);
            dc.DrawLine(PenOf(90, 167, 139, 250, 1.4), pts[1], pts[2]);
            dc.DrawLine(PenOf(80, 110, 231, 183, 1.4), pts[0], pts[3]);
            dc.DrawLine(PenOf(70, 167, 139, 250, 1.1), pts[1], pts[4]);

            dc.DrawEllipse(Solid(235, 221, 244, 255), null, pts[0], 3.8, 3.8);
            dc.DrawEllipse(Solid(235, 233, 213, 255), null, pts[1], 3.2, 3.2);
            dc.DrawEllipse(Solid(235, 251, 207, 232), null, pts[2], 3.6, 3.6);
            dc.DrawEllipse(Solid(235, 167, 243, 208), null, pts[3], 4.2, 4.2);
            dc.DrawEllipse(Solid(215, 255, 255, 255), null, pts[4], 2.5, 2.5);
            dc.DrawEllipse(Solid(180, 255, 255, 255), null, pts[5], 2.4, 2.4);
        }

        private static void DrawMatrix(DrawingContext dc)
        {
            FillBg(dc, Solid(255, 4, 10, 7));
            int[] xs = { 26, 56, 88, 122, 156, 190, 224, 258, 290 };
            int[] ys = { 102, 148, 84, 128, 158, 96, 140, 112, 152 };
            for (int i = 0; i < xs.Length; i++)
            {
                double len = 72 + (i % 3) * 28;
                var trail = Linear(Color.FromArgb(0, 16, 185, 129), Color.FromArgb(220, 74, 222, 128), 0, 0, 0, 1);
                dc.DrawRectangle(trail, null, new Rect(xs[i] - 1.5, ys[i] - len, 3, len));
                DrawGlow(dc, xs[i], ys[i], 10, 10, 120, 74, 222, 128);
                dc.DrawEllipse(Solid(240, 220, 255, 236), null, new Point(xs[i], ys[i]), 2.6, 2.6);
            }

            var tf = new Typeface("Consolas");
            string[] lines = { "01 10 ア ウ カ キ 09 4F", "1F 7A セ タ チ テ 4C 10", "A4 01 ハ ヒ フ ヘ 8E 0B" };
            for (int i = 0; i < lines.Length; i++)
            {
                var ft = new FormattedText(lines[i], CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, 13, Solid(75, 74, 222, 128), 1.0);
                dc.DrawText(ft, new Point(18 + i * 16, 22 + i * 48));
            }
        }

        private static void DrawWaves(DrawingContext dc)
        {
            FillBg(dc, Linear(Color.FromRgb(0x13, 0x16, 0x36), Color.FromRgb(0x05, 0x06, 0x12), 0, 0, 0, 1));
            DrawWaveRibbon(dc, 98, 36, 0.0, Color.FromRgb(34, 211, 238), Color.FromRgb(244, 114, 182), 14, 3.2, 110);
            DrawWaveRibbon(dc, 112, -32, 1.3, Color.FromRgb(168, 85, 247), Color.FromRgb(45, 212, 191), 11, 2.8, 100);
            DrawWaveRibbon(dc, 86, 24, 2.6, Color.FromRgb(244, 114, 182), Color.FromRgb(56, 189, 248), 8, 2.2, 85);
        }

        private static void DrawWaveRibbon(DrawingContext dc, double baseY, double amp, double phase, Color c1, Color c2, double glowW, double coreW, byte glowA)
        {
            var geo = new StreamGeometry();
            using (StreamGeometryContext ctx = geo.Open())
            {
                ctx.BeginFigure(new Point(-10, baseY + Math.Sin(phase) * amp), false, false);
                for (int x = 0; x <= PreviewWidth + 10; x += 12)
                {
                    double nx = x / (double)PreviewWidth;
                    double y = baseY + Math.Sin(nx * Math.PI * 2.2 + phase) * amp + Math.Cos(nx * Math.PI * 3.4 - phase) * amp * 0.25;
                    ctx.LineTo(new Point(x, y), true, false);
                }
            }
            geo.Freeze();

            var gGlow = Linear(Color.FromArgb(glowA, c1.R, c1.G, c1.B), Color.FromArgb(glowA, c2.R, c2.G, c2.B), 0, 0.5, 1, 0.5);
            var gCore = Linear(c1, c2, 0, 0.5, 1, 0.5);
            var pGlow = new Pen(gGlow, glowW) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            var pCore = new Pen(gCore, coreW) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            pGlow.Freeze();
            pCore.Freeze();
            dc.DrawGeometry(null, pGlow, geo);
            dc.DrawGeometry(null, pCore, geo);
        }

        private static void DrawStarfield(DrawingContext dc)
        {
            FillBg(dc, Linear(Color.FromRgb(0x0B, 0x13, 0x2C), Color.FromRgb(0x02, 0x03, 0x08), 0, 0, 0, 1));
            DrawGlow(dc, 108, 66, 110, 74, 58, 56, 189, 248);
            DrawGlow(dc, 224, 116, 104, 72, 54, 139, 92, 246);

            var center = new Point(160, 90);
            var rng = new Random(42);
            for (int i = 0; i < 42; i++)
            {
                double angle = rng.NextDouble() * Math.PI * 2;
                double dist = 20 + rng.NextDouble() * 145;
                double len = 4 + (dist / 165.0) * 28;
                var p1 = new Point(center.X + Math.Cos(angle) * dist, center.Y + Math.Sin(angle) * dist * 0.72);
                var p2 = new Point(center.X + Math.Cos(angle) * (dist + len), center.Y + Math.Sin(angle) * (dist + len) * 0.72);
                byte a = (byte)(90 + (dist / 165.0) * 155);
                dc.DrawLine(PenOf(a, 224, 242, 254, 1.0 + dist / 140.0), p1, p2);
                dc.DrawEllipse(Solid(a, 255, 255, 255), null, p2, 1.2 + dist / 120.0, 1.2 + dist / 120.0);
            }
        }

        private static void DrawClock(DrawingContext dc)
        {
            FillBg(dc, Linear(Color.FromRgb(0x13, 0x1A, 0x2F), Color.FromRgb(0x07, 0x0A, 0x12)));
            DrawGlow(dc, 62, 42, 104, 88, 95, 56, 189, 248);
            DrawGlow(dc, 260, 144, 104, 88, 92, 139, 92, 246);

            var card = new Rect(84, 42, 152, 96);
            dc.DrawRoundedRectangle(Solid(120, 18, 22, 36), PenOf(42, 255, 255, 255, 1), card, 14, 14);

            var tf = new Typeface(new FontFamily("Segoe UI Variable Display, Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
            var ft = new FormattedText("12:45", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, 38, Solid(245, 242, 246, 255), 1.0);
            dc.DrawText(ft, new Point((PreviewWidth - ft.Width) / 2, 54));

            dc.DrawRoundedRectangle(Solid(175, 96, 205, 255), null, new Rect(136, 106, 48, 2), 1, 1);
            dc.DrawRoundedRectangle(Solid(90, 226, 232, 240), null, new Rect(112, 118, 96, 6), 3, 3);
        }

        private static void DrawSynthwave(DrawingContext dc)
        {
            double horizon = 108;
            FillBg(dc, Linear(Color.FromRgb(0x0D, 0x04, 0x24), Color.FromRgb(0xE8, 0x43, 0x8D), 0, 0, 0, 0.6));
            dc.DrawRectangle(Linear(Color.FromRgb(0x20, 0x06, 0x3B), Color.FromRgb(0x07, 0x01, 0x12), 0, 0, 0, 1), null, new Rect(0, horizon, PreviewWidth, PreviewHeight - horizon));

            // Sun
            DrawGlow(dc, 160, 78, 86, 86, 130, 255, 92, 168);
            var sunRect = new Rect(118, 36, 84, 84);
            dc.PushClip(new EllipseGeometry(new Point(160, 78), 42, 42));
            dc.DrawRectangle(Linear(Color.FromRgb(0xFF, 0xF2, 0x75), Color.FromRgb(0xFF, 0x2A, 0x85), 0, 0, 0, 1), null, sunRect);
            dc.DrawRectangle(Solid(255, 0x4A, 0x14, 0x58), null, new Rect(116, 78, 88, 4));
            dc.DrawRectangle(Solid(255, 0x4A, 0x14, 0x58), null, new Rect(116, 88, 88, 5));
            dc.DrawRectangle(Solid(255, 0x4A, 0x14, 0x58), null, new Rect(116, 99, 88, 6));
            dc.Pop();

            // Mountains
            var mtn = new StreamGeometry();
            using (StreamGeometryContext ctx = mtn.Open())
            {
                ctx.BeginFigure(new Point(0, horizon), true, true);
                ctx.LineTo(new Point(52, 74), true, false);
                ctx.LineTo(new Point(98, 102), true, false);
                ctx.LineTo(new Point(160, 94), true, false);
                ctx.LineTo(new Point(222, 102), true, false);
                ctx.LineTo(new Point(272, 72), true, false);
                ctx.LineTo(new Point(320, horizon), true, false);
            }
            mtn.Freeze();
            dc.DrawGeometry(Solid(255, 0x14, 0x06, 0x2B), PenOf(160, 255, 92, 180, 1.4), mtn);

            // Perspective grid
            dc.DrawLine(PenOf(240, 255, 94, 200, 2.2), new Point(0, horizon), new Point(PreviewWidth, horizon));
            for (int i = -5; i <= 5; i++)
            {
                dc.DrawLine(PenOf(125, 56, 224, 255, 1.2), new Point(160 + i * 10, horizon), new Point(160 + i * 68, PreviewHeight));
            }
            double[] ys = { 118, 132, 149, 169 };
            for (int i = 0; i < ys.Length; i++)
            {
                dc.DrawLine(PenOf((byte)(110 + i * 30), 255, 74, 198, 1.0 + i * 0.25), new Point(0, ys[i]), new Point(PreviewWidth, ys[i]));
            }
        }

        private static void DrawRainy(DrawingContext dc)
        {
            FillBg(dc, Linear(Color.FromRgb(0x07, 0x0C, 0x17), Color.FromRgb(0x0F, 0x1B, 0x30), 0, 0, 0, 1));
            DrawGlow(dc, 68, 92, 54, 54, 62, 255, 196, 120);
            DrawGlow(dc, 182, 84, 64, 64, 62, 100, 185, 255);
            DrawGlow(dc, 252, 128, 48, 48, 56, 255, 118, 145);

            int[] xs = { 56, 112, 168, 222, 268 };
            int[] ys = { 102, 144, 118, 86, 132 };
            for (int i = 0; i < xs.Length; i++)
            {
                dc.DrawLine(PenOf(82, 180, 220, 255, 2.8), new Point(xs[i], ys[i] - 78), new Point(xs[i], ys[i]));
                dc.DrawEllipse(Solid(185, 215, 238, 255), null, new Point(xs[i], ys[i]), 4.4, 5.8);
                dc.DrawEllipse(Solid(235, 255, 255, 255), null, new Point(xs[i] - 1.4, ys[i] - 2.0), 1.4, 1.4);
            }
        }

        private static void DrawFireflies(DrawingContext dc)
        {
            FillBg(dc, Linear(Color.FromRgb(0x04, 0x0A, 0x10), Color.FromRgb(0x0C, 0x22, 0x1D), 0, 0, 0, 1));
            DrawGlow(dc, 112, 128, 140, 74, 78, 31, 98, 88);

            var pts = new[]
            {
                new Point(68, 62), new Point(178, 82), new Point(252, 48),
                new Point(124, 128), new Point(228, 136), new Point(44, 118)
            };
            for (int i = 0; i < pts.Length; i++)
            {
                byte r = i % 3 == 2 ? (byte)206 : (byte)255;
                byte g = i % 3 == 2 ? (byte)250 : (byte)214;
                byte b = i % 3 == 2 ? (byte)128 : (byte)102;
                double rad = 22 + (i % 3) * 10;
                DrawGlow(dc, pts[i].X, pts[i].Y, rad, rad, 225, r, g, b);
                dc.DrawEllipse(Solid(245, 255, 252, 224), null, pts[i], 3.0, 3.0);
            }
        }

        private static void DrawOcean(DrawingContext dc)
        {
            FillBg(dc, Linear(Color.FromRgb(0x09, 0x30, 0x5C), Color.FromRgb(0x03, 0x11, 0x26), 0, 0, 0, 1));
            DrawGlow(dc, 76, 68, 68, 68, 110, 56, 189, 248);
            DrawGlow(dc, 222, 102, 58, 58, 95, 45, 212, 191);
            DrawGlow(dc, 118, 140, 54, 54, 80, 96, 165, 250);
            dc.DrawEllipse(Solid(24, 56, 189, 248), PenOf(78, 125, 211, 252, 2.2), new Point(156, 48), 28, 28);
            dc.DrawEllipse(Solid(20, 34, 211, 238), PenOf(66, 45, 212, 191, 1.8), new Point(268, 56), 22, 22);
        }

        private static void DrawMesh(DrawingContext dc)
        {
            FillBg(dc, Linear(Color.FromRgb(0x14, 0x1E, 0x36), Color.FromRgb(0x07, 0x0A, 0x13)));
            var pts = new[]
            {
                new Point(54, 52), new Point(142, 32), new Point(108, 120),
                new Point(234, 56), new Point(194, 138), new Point(288, 122), new Point(26, 140)
            };
            DrawTri(dc, pts[0], pts[1], pts[2], 24);
            DrawTri(dc, pts[1], pts[3], pts[4], 18);
            DrawTri(dc, pts[2], pts[1], pts[4], 26);
            DrawTri(dc, pts[3], pts[4], pts[5], 16);
            dc.DrawLine(PenOf(76, 96, 205, 255, 1.2), pts[0], pts[6]);
            dc.DrawLine(PenOf(76, 96, 205, 255, 1.2), pts[2], pts[6]);
            foreach (Point p in pts)
            {
                dc.DrawEllipse(Solid(225, 180, 232, 255), null, p, 3.6, 3.6);
            }
        }

        private static void DrawTri(DrawingContext dc, Point a, Point b, Point c, byte fillA)
        {
            var g = new StreamGeometry();
            using (StreamGeometryContext ctx = g.Open())
            {
                ctx.BeginFigure(a, true, true);
                ctx.LineTo(b, true, false);
                ctx.LineTo(c, true, false);
            }
            g.Freeze();
            dc.DrawGeometry(Solid(fillA, 88, 150, 255), PenOf(90, 96, 205, 255, 1.2), g);
        }

        private static void DrawLava(DrawingContext dc)
        {
            FillBg(dc, Solid(255, 0x11, 0x07, 0x22));
            DrawGlow(dc, 56, 86, 84, 84, 240, 255, 64, 150);
            DrawGlow(dc, 198, 46, 94, 94, 235, 139, 92, 246);
            DrawGlow(dc, 256, 128, 78, 78, 225, 255, 115, 76);
            DrawGlow(dc, 128, 134, 72, 72, 210, 56, 189, 248);
        }

        private static void DrawSnow(DrawingContext dc)
        {
            FillBg(dc, Linear(Color.FromRgb(0x09, 0x11, 0x22), Color.FromRgb(0x1A, 0x2C, 0x4A), 0, 0, 0, 1));
            DrawGlow(dc, 260, 28, 92, 92, 70, 186, 230, 253);

            var rng = new Random(7);
            for (int i = 0; i < 34; i++)
            {
                double x = 14 + rng.NextDouble() * (PreviewWidth - 28);
                double y = 12 + rng.NextDouble() * (PreviewHeight - 24);
                double r = 1.6 + rng.NextDouble() * 4.2;
                byte a = (byte)(120 + rng.Next(125));
                dc.DrawEllipse(Solid(a, 240, 248, 255), null, new Point(x, y), r, r);
            }
        }

        private static void DrawHexagon(DrawingContext dc)
        {
            FillBg(dc, Solid(255, 7, 10, 17));
            double r = 30;
            double dx = r * 1.5;
            double dy = r * Math.Sqrt(3);
            for (int c = 0; c <= 7; c++)
            {
                for (int row = 0; row <= 4; row++)
                {
                    double cx = c * dx;
                    double cy = row * dy + (c % 2 != 0 ? dy / 2 : 0);
                    double dist = Hypot(cx - 160, cy - 90);
                    var g = new StreamGeometry();
                    using (StreamGeometryContext ctx = g.Open())
                    {
                        for (int i = 0; i < 6; i++)
                        {
                            double ang = Math.PI / 3.0 * i;
                            var pt = new Point(cx + Math.Cos(ang) * (r - 2), cy + Math.Sin(ang) * (r - 2));
                            if (i == 0) ctx.BeginFigure(pt, true, true);
                            else ctx.LineTo(pt, true, false);
                        }
                    }
                    g.Freeze();

                    if (dist < 62)
                    {
                        dc.DrawGeometry(Solid(255, 22, 36, 62), PenOf(185, 56, 189, 248, 1.8), g);
                    }
                    else if (dist < 112)
                    {
                        dc.DrawGeometry(Solid(255, 20, 24, 48), PenOf(145, 139, 92, 246, 1.4), g);
                    }
                    else
                    {
                        dc.DrawGeometry(Solid(255, 13, 18, 30), PenOf(38, 255, 255, 255, 1.0), g);
                    }
                }
            }
        }

        private static double Hypot(double dx, double dy) => Math.Sqrt(dx * dx + dy * dy);

        private static void DrawSakura(DrawingContext dc)
        {
            FillBg(dc, Linear(Color.FromRgb(0x1A, 0x0C, 0x30), Color.FromRgb(0x2B, 0x14, 0x45)));
            DrawGlow(dc, 232, 46, 108, 78, 66, 244, 114, 182);

            var petals = new[]
            {
                (54d, 38d, -28d, 10d), (142d, 62d, 32d, 11d), (226d, 42d, -40d, 9d),
                (98d, 116d, 18d, 10.5), (204d, 128d, -22d, 10d), (268d, 94d, 42d, 8.5),
                (44d, 144d, -16d, 8d)
            };
            foreach (var (x, y, ang, size) in petals)
            {
                dc.PushTransform(new TranslateTransform(x, y));
                dc.PushTransform(new RotateTransform(ang));
                dc.DrawEllipse(Solid(220, 255, 192, 218), null, new Point(0, 0), size, size * 0.52);
                dc.Pop();
                dc.Pop();
            }
        }

        private static void DrawSolar(DrawingContext dc)
        {
            FillBg(dc, Linear(Color.FromRgb(0x0D, 0x14, 0x2C), Color.FromRgb(0x03, 0x05, 0x0C)));
            var c = new Point(160, 90);
            dc.DrawEllipse(null, PenOf(44, 255, 255, 255, 1.0), c, 46, 26);
            dc.DrawEllipse(null, PenOf(38, 255, 255, 255, 1.0), c, 82, 46);
            dc.DrawEllipse(null, PenOf(32, 255, 255, 255, 1.0), c, 122, 68);

            DrawGlow(dc, c.X, c.Y, 34, 34, 175, 255, 192, 92);
            dc.DrawEllipse(RadialGlow(255, 255, 224, 130), null, c, 13, 13);
            dc.DrawEllipse(Solid(255, 251, 191, 36), null, c, 11, 11);

            dc.DrawEllipse(Solid(255, 78, 168, 222), null, new Point(204, 80), 4.6, 4.6);
            dc.DrawEllipse(Solid(255, 216, 180, 138), null, new Point(88, 66), 6.2, 6.2);

            dc.PushTransform(new TranslateTransform(262, 120));
            dc.PushTransform(new RotateTransform(-18));
            dc.DrawEllipse(null, PenOf(175, 232, 208, 154, 1.8), new Point(0, 0), 12, 3.8);
            dc.DrawEllipse(Solid(255, 232, 208, 154), null, new Point(0, 0), 5.6, 5.6);
            dc.Pop();
            dc.Pop();
        }

        private static void DrawWsCyberTokyo(DrawingContext dc)
        {
            FillBg(dc, Linear(Color.FromRgb(0x0A, 0x06, 0x1D), Color.FromRgb(0x16, 0x0D, 0x35), 0, 0, 0, 1));
            DrawGlow(dc, 78, 108, 92, 62, 125, 0, 224, 255);
            DrawGlow(dc, 240, 96, 98, 66, 130, 255, 42, 133);

            int[] bx = { 10, 48, 86, 128, 174, 212, 252, 286 };
            int[] bh = { 96, 132, 82, 142, 114, 150, 94, 120 };
            for (int i = 0; i < bx.Length; i++)
            {
                dc.DrawRectangle(Solid(255, 11, 10, 24), PenOf(40, 96, 205, 255, 1), new Rect(bx[i], PreviewHeight - bh[i], 32, bh[i]));
                if (i % 2 == 0)
                {
                    dc.DrawRectangle(Solid(215, 0, 229, 255), null, new Rect(bx[i] + 5, PreviewHeight - bh[i] + 18, 4, 22));
                }
                else
                {
                    dc.DrawRectangle(Solid(215, 255, 64, 150), null, new Rect(bx[i] + 22, PreviewHeight - bh[i] + 14, 4, 28));
                }
            }

            // Rain streaks
            for (int i = 0; i < 18; i++)
            {
                double x = 14 + i * 18;
                double y = (i * 37) % 130;
                dc.DrawLine(PenOf(95, 185, 232, 255, 1.1), new Point(x, y), new Point(x - 6, y + 26));
            }
        }

        private static void DrawWsAnimeSunset(DrawingContext dc)
        {
            FillBg(dc, Linear(Color.FromRgb(0x28, 0x10, 0x4E), Color.FromRgb(0xFF, 0x7E, 0x5F), 0, 0, 0, 0.7));
            dc.DrawRectangle(Linear(Color.FromRgb(0x45, 0x1A, 0x4D), Color.FromRgb(0x16, 0x0A, 0x24), 0, 0, 0, 1), null, new Rect(0, 118, PreviewWidth, 62));
            DrawGlow(dc, 160, 112, 92, 54, 175, 255, 198, 108);
            dc.DrawEllipse(Solid(245, 255, 234, 168), null, new Point(160, 110), 28, 28);

            // Stylized Torii gate silhouette
            Brush gate = Solid(255, 0xD9, 0x26, 0x44);
            dc.DrawRectangle(gate, null, new Rect(122, 68, 76, 8));
            dc.DrawRectangle(gate, null, new Rect(130, 82, 60, 5));
            dc.DrawRectangle(gate, null, new Rect(134, 72, 7, 48));
            dc.DrawRectangle(gate, null, new Rect(179, 72, 7, 48));
            dc.DrawRectangle(Solid(90, 255, 168, 120), null, new Rect(112, 126, 96, 3));
            dc.DrawRectangle(Solid(65, 255, 148, 110), null, new Rect(128, 138, 64, 2.5));
        }

        private static void DrawWsEmeraldForest(DrawingContext dc)
        {
            FillBg(dc, Linear(Color.FromRgb(0x07, 0x1B, 0x1D), Color.FromRgb(0x12, 0x3D, 0x36), 0, 0, 0, 1));
            DrawGlow(dc, 160, 54, 120, 68, 115, 110, 231, 183);

            double[] layersY = { 96, 118, 140 };
            Color[] colors = { Color.FromRgb(0x0D, 0x2E, 0x2C), Color.FromRgb(0x08, 0x22, 0x21), Color.FromRgb(0x05, 0x14, 0x15) };
            for (int l = 0; l < 3; l++)
            {
                var g = new StreamGeometry();
                using (StreamGeometryContext ctx = g.Open())
                {
                    ctx.BeginFigure(new Point(0, PreviewHeight), true, true);
                    for (int x = 0; x <= PreviewWidth; x += 24)
                    {
                        double h = layersY[l] - ((x / 24 + l) % 3) * 14 - ((x / 48) % 2) * 8;
                        ctx.LineTo(new Point(x, h), true, false);
                    }
                    ctx.LineTo(new Point(PreviewWidth, PreviewHeight), true, false);
                }
                g.Freeze();
                dc.DrawGeometry(Solid(255, colors[l].R, colors[l].G, colors[l].B), null, g);
            }
            DrawGlow(dc, 160, 140, 170, 38, 70, 167, 243, 208);
        }

        private static void DrawWsZenRipples(DrawingContext dc)
        {
            FillBg(dc, Linear(Color.FromRgb(0x0D, 0x14, 0x1F), Color.FromRgb(0x07, 0x0A, 0x10)));
            var c = new Point(160, 90);
            DrawGlow(dc, 160, 90, 95, 65, 62, 96, 205, 255);
            double[] radii = { 18, 36, 56, 78, 102 };
            for (int i = 0; i < radii.Length; i++)
            {
                byte a = (byte)(185 - i * 32);
                dc.DrawEllipse(null, PenOf(a, 140, 220, 255, 1.6 - i * 0.18), c, radii[i], radii[i] * 0.58);
            }
            dc.DrawEllipse(Solid(220, 220, 246, 255), null, c, 3.2, 3.2);
        }

        private static void DrawWsNebulaDrift(DrawingContext dc)
        {
            FillBg(dc, Linear(Color.FromRgb(0x08, 0x05, 0x18), Color.FromRgb(0x03, 0x07, 0x14)));
            DrawGlow(dc, 94, 72, 118, 84, 155, 124, 58, 237);
            DrawGlow(dc, 224, 108, 112, 78, 145, 6, 182, 212);
            DrawGlow(dc, 164, 86, 86, 56, 95, 244, 114, 182);

            // Shooting star
            dc.DrawLine(PenOf(220, 235, 248, 255, 2.2), new Point(260, 32), new Point(182, 66));
            dc.DrawEllipse(Solid(255, 255, 255, 255), null, new Point(260, 32), 2.8, 2.8);

            var rng = new Random(99);
            for (int i = 0; i < 30; i++)
            {
                dc.DrawEllipse(Solid((byte)(120 + rng.Next(120)), 255, 255, 255), null, new Point(rng.Next(PreviewWidth), rng.Next(PreviewHeight)), 1.0 + rng.NextDouble(), 1.0 + rng.NextDouble());
            }
        }

        private static void DrawWsObsidianGlass(DrawingContext dc)
        {
            FillBg(dc, Linear(Color.FromRgb(0x11, 0x13, 0x18), Color.FromRgb(0x07, 0x08, 0x0C)));
            for (int i = 0; i < 6; i++)
            {
                double baseY = 34 + i * 24;
                var geo = new StreamGeometry();
                using (StreamGeometryContext ctx = geo.Open())
                {
                    ctx.BeginFigure(new Point(-10, baseY), false, false);
                    for (int x = 0; x <= PreviewWidth + 10; x += 16)
                    {
                        double y = baseY + Math.Sin(x * 0.022 + i * 0.6) * 18;
                        ctx.LineTo(new Point(x, y), true, false);
                    }
                }
                geo.Freeze();
                byte a = (byte)(45 + i * 20);
                dc.DrawGeometry(null, PenOf(a, 180, 196, 224, 1.4), geo);
            }
        }

    }
}
