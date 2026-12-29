using System;
using System.Runtime.InteropServices;
partial class Corner
{
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern IntPtr CreateWindowEx(int ex, string cls, string title, uint style, int x, int y, int w, int h, IntPtr owner, IntPtr menu, IntPtr instance, IntPtr param);
    [DllImport("gdi32")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32")] static extern IntPtr CreateBitmap(int w, int h, uint planes, uint bits, byte[] pixels);
    [DllImport("gdi32")] static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
    [DllImport("gdi32")] static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32")] static extern bool DeleteDC(IntPtr dc);
    [DllImport("user32")] static extern bool UpdateLayeredWindow(IntPtr window, IntPtr dest, ref long pos, ref long size, IntPtr src, ref long origin, int key, ref int blend, int flags);
    [DllImport("user32")] static extern bool ShowWindow(IntPtr h, int cmd);
    IntPtr shadow; int shadowWidth;
    void Shadow(int left, int top, int width, int height)
    {
        if (shadow == 0) shadow = CreateWindowEx(0x080800a0, "STATIC", "", 0x80000000, 0, 0, 0, 0, 0, 0, 0, 0);
        double s = width / 194d; int pad = (int)Math.Round(32 * s), w = width + 2 * pad, h = height + 2 * pad;
        if (shadowWidth != width)
        {
            var data = new byte[w * h * 4];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    double dx = Math.Abs((x + .5 - w * .5) / s) - 89, dy = Math.Abs((y + .5 - h * .5) / s - 8) - 16.5;
                    double d = Math.Sqrt(Math.Pow(Math.Max(0, dx), 2) + Math.Pow(Math.Max(0, dy), 2)) + Math.Min(0, Math.Max(dx, dy)) - 8;
                    double z = (d + .82) / 6.0;
                    double alpha = .26 / (1 + Math.Exp(1.5976 * z + .07056 * z * z * z));
                    // Integrate the Gaussian over the rounded corner.
                    if (dx > -18 && dy > -18)
                    {
                        double sum = 0;
                        for (double row = -36; row < 7.25; row += .5)
                        {
                            double limit = Math.Sqrt(7.2 * 7.2 - Math.Pow(Math.Clamp(row, 0, 7.2), 2));
                            double u = (dx - limit) / 6;
                            sum += Math.Exp(-Math.Pow((dy - row) / 6, 2) / 2) / (1 + Math.Exp(1.5976 * u + .07056 * u * u * u));
                        }
                        alpha = .26 * sum * .5 / (6 * Math.Sqrt(2 * Math.PI));
                    }
                    double edgeY = Math.Abs((y + .5 - h * .5) / s) - 16.5;
                    double dist = Math.Sqrt(Math.Pow(Math.Max(0, dx), 2) + Math.Pow(Math.Max(0, edgeY), 2));
                    if (dist < 6) alpha = 0;
                    else if (dx > 0 && edgeY > 0 && dist < 8.5) alpha += Math.Clamp((8.16 - dist) * .18, 0, .32);
                    else if (dist <= 8.5) alpha += (.199 - .17 * alpha) * Math.Clamp(8.5 - dist, 0, 1);
                    data[(y * w + x) * 4 + 3] = (byte)Math.Round(255 * alpha);
                }
            var dc = CreateCompatibleDC(0); var bmp = CreateBitmap(w, h, 1, 32, data); var old = SelectObject(dc, bmp);
            long pos = (uint)(left - pad) | ((long)(top - pad) << 32), size = (uint)w | ((long)h << 32), zero = 0; int blend = 0x1ff0000;
            UpdateLayeredWindow(shadow, 0, ref pos, ref size, dc, ref zero, 0, ref blend, 2);
            SelectObject(dc, old); DeleteObject(bmp); DeleteDC(dc); shadowWidth = width;
        }
        SetWindowPos(shadow, -1, left - pad, top - pad, w, h, 0x50);
    }
}
