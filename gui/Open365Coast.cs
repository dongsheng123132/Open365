// 自绘灯塔，跟随窗口和 DPI 缩放，不加载外部资源。
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Open365
{
    internal sealed class Coast : Panel
    {
        internal Coast()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Theme.Canvas;
        }

        static Point[] Points(params int[] xy)
        {
            var pts = new Point[xy.Length / 2];
            for (int i = 0; i < pts.Length; ++i) pts[i] = new Point(xy[2*i], xy[2*i+1]);
            return pts;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            // 保留按钮所需宽度，窄屏时让灯塔缩到右下角。
            float s = Math.Min(Height / 230f, (Width - Dpi.Px(296)) / 300f);
            if (s < .32f * Dpi.Factor) return;
            g.TranslateTransform(Width - 300*s, Height - 230*s);
            g.ScaleTransform(s, s);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var fog = new LinearGradientBrush(new Point(-1,0),new Point(301,0),Theme.Canvas,Theme.BrandSoft))
            using (var sea = new LinearGradientBrush(new Point(28,0),new Point(301,0),Theme.Canvas,Theme.BrandLite))
            using (var mountains = new SolidBrush(Color.FromArgb(207,227,242)))
            using (var navy = new SolidBrush(Theme.NavBg))
            using (var blue = new SolidBrush(Theme.Brand))
            using (var beacon = new SolidBrush(Theme.Signal))
            using (var line = new Pen(Theme.NavBg,1.7f))
            using (var glint = new Pen(Color.White,2))
            using (var wave = new GraphicsPath())
            {
                g.FillEllipse(fog,118,20,184,184);
                g.FillEllipse(Brushes.White,225,45,46,46);
                g.FillPolygon(mountains, Points(102,142,151,117,185,136,222,124,253,132,300,111,300,177,87,177));
                g.FillRectangle(sea,42,154,258,67);
                line.StartCap = line.EndCap = LineCap.Round;
                g.DrawBeziers(line, Points(86,78,91,77,94,78,97,82,99,77,103,73,108,72));
                g.DrawBeziers(line, Points(120,57,124,56,126,58,128,61,129,57,132,55,135,54));
                g.DrawLine(line,197,48,197,33);
                g.FillPolygon(navy,Points(179,62,197,46,215,62));
                g.FillRectangle(Brushes.White,185,62,24,17);
                g.DrawRectangle(line,185,62,24,17);
                var tower = Points(188,77,178,154,216,154,206,77);
                g.FillPolygon(Brushes.White,tower);
                g.FillPolygon(blue,Points(187,88,208,88,211,108,184,108));
                g.FillPolygon(blue,Points(181,130,213,130,216,153,178,153));
                g.DrawPolygon(line,tower);
                g.FillRectangle(navy,177,77,40,5);
                g.FillRectangle(navy,195,112,5,10);
                g.FillRectangle(navy,194,139,7,16);
                g.FillEllipse(beacon,192,64,10,10);
                g.FillPolygon(Brushes.White,Points(55,101,183,65,183,74));
                g.FillPolygon(navy,Points(115,174,167,152,186,150,199,156,226,146,244,154,274,176));
                wave.AddBeziers(Points(0,181,45,166,91,163,136,174,181,185,236,182,300,166));
                wave.AddLines(Points(300,230,0,230));
                g.FillPath(fog,wave);
                wave.Reset();
                wave.AddBeziers(Points(28,209,75,180,120,174,163,191,206,208,251,205,300,184));
                wave.AddLines(Points(300,230,28,230));
                g.FillPath(sea,wave);
                wave.Reset();
                wave.AddBezier(120,207,172,220,232,217,300,199);
                wave.AddLines(Points(300,230,60,230));
                g.FillPath(fog,wave);
                g.DrawLine(glint,88,163,127,163);
                g.DrawLine(glint,265,154,293,154);
                g.DrawLine(glint,143,198,166,198);
                g.DrawLine(glint,220,182,257,182);
            }
        }
    }
}
