using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TriviBIM.Plugin.Views
{
    /// <summary>Original TriviBIM vector artwork shared by Reports chrome and ribbon commands.</summary>
    internal static class ReportAssets
    {
        public static readonly SolidColorBrush Navy = Brush("#0C3F76");
        public static readonly SolidColorBrush Green = Brush("#589039");
        public static readonly DrawingImage Report = CreateReport();
        public static readonly DrawingImage Settings = CreateSettings();
        public static readonly DrawingImage Copy = CreateOutline(
            "M12,10 H26 V28 H12 Z", "M20,5 H6 V23 M16,16 H22 M16,21 H22");
        public static readonly DrawingImage Issues = CreateOutline(
            "M16,4 L29,27 L3,27 Z", "M16,12 V19 M16,23 V23.2");
        public static readonly DrawingImage Tools = CreateOutline(
            "M5,5 H13 V13 H5 Z M5,19 H13 V27 H5 Z", "M18,7 H27 M18,11 H24 M18,21 H27 M18,25 H24");
        public static readonly DrawingImage Numbering = CreateOutline(
            "M4,5 H28 V27 H4 Z", "M14,9 L12,23 M20,9 L18,23 M9,13 H24 M8,19 H23");

        private static DrawingImage CreateReport()
        {
            var drawing = new DrawingGroup();
            using (var dc = drawing.Open())
            {
                dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, 32, 32));
                dc.DrawGeometry(Brushes.White, Pen(Navy), Geometry.Parse("M7,3 L20,3 L26,9 L26,28 Q26,29 25,29 L7,29 Q6,29 6,28 L6,4 Q6,3 7,3 Z"));
                dc.DrawGeometry(null, Pen(Green), Geometry.Parse("M20,3 V9 H26 M11,14 H21 M11,19 H21 M11,24 H18"));
            }
            return Freeze(drawing);
        }

        private static DrawingImage CreateOutline(string shape, string detail)
        {
            var drawing = new DrawingGroup();
            using (var dc = drawing.Open())
            {
                dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, 32, 32));
                dc.DrawGeometry(Brushes.White, Pen(Navy), Geometry.Parse(shape));
                dc.DrawGeometry(null, Pen(Green), Geometry.Parse(detail));
            }
            return Freeze(drawing);
        }

        private static DrawingImage CreateSettings()
        {
            var shape = new StreamGeometry();
            using (var path = shape.Open())
            {
                for (var i = 0; i < 64; i++)
                {
                    var angle = i * Math.PI / 32 - Math.PI / 2;
                    var radius = i % 8 < 4 ? 13 : 10.5;
                    var point = new Point(16 + Math.Cos(angle) * radius, 16 + Math.Sin(angle) * radius);
                    if (i == 0) path.BeginFigure(point, true, true);
                    else path.LineTo(point, true, false);
                }
            }
            var drawing = new DrawingGroup();
            using (var dc = drawing.Open())
            {
                dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, 32, 32));
                dc.DrawGeometry(Brushes.White, Pen(Navy), shape);
                dc.DrawEllipse(Green, null, new Point(16, 16), 4, 4);
            }
            return Freeze(drawing);
        }

        public static BitmapSource Bitmap(DrawingImage image, int size)
        {
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen()) dc.DrawImage(image, new Rect(0, 0, size, size));
            var bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            bitmap.Freeze();
            return bitmap;
        }

        private static DrawingImage Freeze(DrawingGroup drawing)
        {
            drawing.Freeze();
            var image = new DrawingImage(drawing);
            image.Freeze();
            return image;
        }
        private static Pen Pen(Brush brush) => new Pen(brush, 1.8) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        private static SolidColorBrush Brush(string hex)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            return brush;
        }
    }
}
