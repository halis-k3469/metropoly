using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using EcoGuard.Engine;
using EcoGuard.Models;

namespace EcoGuard.Rendering
{
    /// <summary>
    /// Aktif veri katmanını (Su, Kirlilik, Arazi Değeri, Trafik, Güvenlik) izometrik harita üzerinde
    /// yarı saydam renkli karolar ve sol üstte kompakt bir lejant kutusuyla çizer.
    /// </summary>
    internal sealed class OverlayRenderer
    {
        private VeriKatmani sonKatman = VeriKatmani.Yok;
        private float[,] veriCache;
        private double sonGuncellemeSn = -10.0;
        private readonly System.Diagnostics.Stopwatch saat = System.Diagnostics.Stopwatch.StartNew();

        public void OnbellegiTemizle()
        {
            sonGuncellemeSn = -10.0;
        }

        public void Ciz(Graphics g, int w, int h, SehirMotoru motor, VeriKatmani katman,
            float kokX, float kokY, float zoom,
            Func<float, float, float, float, float, PointF> izometrikNokta,
            Func<int, int, float> yukseklikGetir)
        {
            if (katman == VeriKatmani.Yok) return;

            double simdi = saat.Elapsed.TotalSeconds;
            if (veriCache == null || sonKatman != katman || (simdi - sonGuncellemeSn) > 0.65)
            {
                veriCache = VeriKatmaniHesaplayici.Hesapla(motor, katman);
                sonKatman = katman;
                sonGuncellemeSn = simdi;
            }

            int n = Sabitler.HARITA_SATIR;
            float marj = 60f * zoom + 40f;
            PointF[] quad = new PointF[4];

            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    float val = veriCache[r, c];
                    if (val < 0.08f) continue;

                    float z = yukseklikGetir(r, c);
                    PointF merkez = izometrikNokta(r + 0.5f, c + 0.5f, z, kokX, kokY);
                    if (merkez.X < -marj || merkez.X > w + marj || merkez.Y < -marj || merkez.Y > h + marj)
                        continue;

                    quad[0] = izometrikNokta(r, c, z + 0.25f, kokX, kokY);
                    quad[1] = izometrikNokta(r, c + 1, z + 0.25f, kokX, kokY);
                    quad[2] = izometrikNokta(r + 1, c + 1, z + 0.25f, kokX, kokY);
                    quad[3] = izometrikNokta(r + 1, c, z + 0.25f, kokX, kokY);

                    Color renk = KatmanRengi(katman, val);
                    using (SolidBrush sb = new SolidBrush(renk))
                    {
                        g.FillPolygon(sb, quad);
                    }
                }
            }

            LejantCiz(g, katman);
        }

        private static Color KatmanRengi(VeriKatmani katman, float t)
        {
            if (t < 0f) t = 0f;
            if (t > 1f) t = 1f;
            int alfa = (int)(45 + t * 125);

            switch (katman)
            {
                case VeriKatmani.Su:
                    return Color.FromArgb(alfa, 14, 165, 233);
                case VeriKatmani.Kirlilik:
                    return RenkGecis(Color.FromArgb(alfa, 250, 204, 21), Color.FromArgb(alfa, 220, 38, 38), t);
                case VeriKatmani.AraziDegeri:
                    return RenkGecis(Color.FromArgb(alfa, 148, 163, 184), Color.FromArgb(alfa, 16, 185, 129), t);
                case VeriKatmani.Trafik:
                    return RenkGecis(Color.FromArgb(alfa, 34, 197, 94), Color.FromArgb(alfa, 239, 68, 68), t);
                case VeriKatmani.GuvenlikKapsama:
                    return Color.FromArgb(alfa, 59, 130, 246);
                default:
                    return Color.Transparent;
            }
        }

        private static Color RenkGecis(Color a, Color b, float t)
        {
            int rr = (int)(a.R + (b.R - a.R) * t);
            int gg = (int)(a.G + (b.G - a.G) * t);
            int bb = (int)(a.B + (b.B - a.B) * t);
            return Color.FromArgb(a.A, rr, gg, bb);
        }

        private static void LejantCiz(Graphics g, VeriKatmani katman)
        {
            Rectangle kutu = new Rectangle(14, 14, 196, 56);
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(205, 15, 23, 42)))
            using (Pen kenar = new Pen(Color.FromArgb(140, 148, 163, 184), 1.2f))
            using (Font baslikFont = new Font("Segoe UI", 8.5f, FontStyle.Bold))
            using (Font altFont = new Font("Segoe UI", 7.2f, FontStyle.Regular))
            {
                g.FillRectangle(bg, kutu);
                g.DrawRectangle(kenar, kutu);

                string baslik = "Katman: " + VeriKatmaniHesaplayici.KatmanAdi(katman);
                g.DrawString(baslik, baslikFont, Brushes.White, kutu.X + 10, kutu.Y + 7);

                Rectangle bar = new Rectangle(kutu.X + 10, kutu.Y + 29, kutu.Width - 20, 10);
                Color sol = KatmanRengi(katman, 0.15f);
                Color sag = KatmanRengi(katman, 1.0f);
                using (LinearGradientBrush lgb = new LinearGradientBrush(
                    bar,
                    Color.FromArgb(230, sol.R, sol.G, sol.B),
                    Color.FromArgb(230, sag.R, sag.G, sag.B),
                    LinearGradientMode.Horizontal))
                {
                    g.FillRectangle(lgb, bar);
                    g.DrawRectangle(Pens.White, bar);
                }

                g.DrawString("Düşük", altFont, Brushes.LightGray, bar.X, bar.Bottom + 1);
                g.DrawString("Yüksek  [O]", altFont, Brushes.LightGray, bar.Right - 58, bar.Bottom + 1);
            }
        }
    }
}
