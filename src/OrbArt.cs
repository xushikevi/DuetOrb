using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

internal static class OrbArt
{
    // The two strokes share the same center line at the crossover.
    public static Bitmap Render(int side, float focus)
    {
        int large = Math.Max(176, side);
        var output = new Bitmap(side, side, PixelFormat.Format32bppPArgb);
        using (var canvas = new Bitmap(large, large, PixelFormat.Format32bppPArgb))
        using (var g = Graphics.FromImage(canvas))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.ScaleTransform(large / 44f, large / 44f);
            for (int i = 0; i < 4; i++)
                using (var shade = new SolidBrush(Color.FromArgb(14 + i * 5, 6, 10, 35)))
                    g.FillEllipse(shade, i + .5f, i + 1.2f, 43 - 2 * i, 42.6f - 2 * i);
            using (var shell = new LinearGradientBrush(new Rectangle(2, 2, 40, 40), Color.White, Color.Black, 57))
            {
                shell.InterpolationColors = new ColorBlend
                {
                    Positions = new float[]
                    {
                        0,
                        .38f,
                        .66f,
                        1
                    },
                    Colors = new[]
                    {
                        Color.FromArgb(89, 86, 199),
                        Color.FromArgb(29, 35, 83),
                        Color.FromArgb(11, 21, 49),
                        Color.FromArgb(14, 142, 153)
                    }
                };
                g.FillEllipse(shell, 2, 2, 40, 40);
            }

            using (var light = new LinearGradientBrush(new Rectangle(0, 1, 44, 38), Color.FromArgb((int)(90 + focus * 90), 183, 230, 255), Color.Transparent, 80))
                g.FillEllipse(light, 5, 3.1f, 32, 19);
            using (var rim = new LinearGradientBrush(new Rectangle(2, 2, 40, 40), Color.White, Color.FromArgb(76, 252, 234), 32 + focus * 80))
            using (var pen = new Pen(rim, .8f + focus * .45f))
                g.DrawEllipse(pen, 2.5f, 2.5f, 39, 39);
            g.TranslateTransform(22, 22);
            g.RotateTransform(-22 + focus * 15);
            g.TranslateTransform(-22, -22);
            using (var cyan = new LinearGradientBrush(new Rectangle(6, 13, 32, 18), Color.FromArgb(96, 241, 231), Color.FromArgb(118, 144, 255), 9))
            using (var pearl = new LinearGradientBrush(new Rectangle(9, 12, 27, 21), Color.FromArgb(168, 171, 255), Color.White, 40))
            using (var a = new Pen(cyan, 3.65f))
            using (var b = new Pen(pearl, 3.65f))
            {
                a.StartCap = a.EndCap = b.StartCap = b.EndCap = LineCap.Round;
                g.DrawBezier(a, 16, 16, 5, 12, 4, 33, 16, 28);
                g.DrawBezier(a, 16, 28, 21, 26, 23, 18, 28, 16);
                g.DrawBezier(b, 28, 28, 39, 32, 40, 11, 28, 16);
                g.DrawBezier(b, 28, 28, 23, 26, 21, 18, 16, 16);
            }

            using (var dest = Graphics.FromImage(output))
            {
                dest.InterpolationMode = InterpolationMode.HighQualityBicubic;
                dest.PixelOffsetMode = PixelOffsetMode.HighQuality;
                dest.DrawImage(canvas, 0, 0, side, side);
            }
        }

        return output;
    }
}
