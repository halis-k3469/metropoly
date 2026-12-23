using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using EcoGuard.Models;

namespace EcoGuard.Rendering
{
    /// <summary>
    /// EcoGuard için gece/akşam atmosferi, araç far konileri, polis/itfaiye çakar haleleri,
    /// fabrika baca dumanı, yağmur sıçrama halkaları ve fırtına şimşek parlamalarını çizer.
    /// </summary>
    internal static class AtmosferEfektRenderer
    {
        /// <summary>
        /// Gece ve akşam saatlerinde aracın gidiş yönüne göre yumuşak far konileri ve
        /// acil durum araçlarında (Polis, İtfaiye, Ambulans) titreşimli çakar ışık havuzu çizer.
        /// </summary>
        public static void AracIsikEfektiCiz(Graphics g, PointF aracMerkez, float aciRadyan,
            string aracTipi, GunZamani gunZamani, float zoom, int animasyonAdimi)
        {
            if (gunZamani == GunZamani.Gunduz && aracTipi != "POLIS" && aracTipi != "ITFAIYE")
                return;

            bool gece = (gunZamani == GunZamani.Gece);
            bool aksam = (gunZamani == GunZamani.Aksam);
            float dirX = (float)Math.Cos(aciRadyan);
            float dirY = (float)Math.Sin(aciRadyan);
            float perpX = -dirY;
            float perpY = dirX;

            // Akşam/gece çift ön far konisi
            if (gece || aksam)
            {
                float s = Math.Max(0.35f, zoom);
                float basMesafe = 6.5f * s;
                float koniBoy = (gece ? 30f : 20f) * s;
                float koniYariEn = (gece ? 10.5f : 8.0f) * s;
                int alfa = gece ? 88 : 44;

                PointF farBas = new PointF(aracMerkez.X + dirX * basMesafe, aracMerkez.Y + dirY * basMesafe);
                PointF farSon = new PointF(farBas.X + dirX * koniBoy, farBas.Y + dirY * koniBoy);

                PointF[] koni = new PointF[]
                {
                    new PointF(farBas.X + perpX * 2.4f * s, farBas.Y + perpY * 2.4f * s),
                    new PointF(farBas.X - perpX * 2.4f * s, farBas.Y - perpY * 2.4f * s),
                    new PointF(farSon.X - perpX * koniYariEn, farSon.Y - perpY * koniYariEn),
                    new PointF(farSon.X + perpX * koniYariEn, farSon.Y + perpY * koniYariEn)
                };

                using (LinearGradientBrush farFirca = new LinearGradientBrush(
                    farBas, farSon,
                    Color.FromArgb(alfa, 255, 244, 186),
                    Color.FromArgb(0, 255, 232, 140)))
                {
                    g.FillPolygon(farFirca, koni);
                }
            }

            // Polis / İtfaiye / Ambulans acil çakar ışık havuzu
            if (aracTipi == "POLIS" || aracTipi == "ITFAIYE" || aracTipi == "AMBULANS")
            {
                bool faz = ((animasyonAdimi / 2) % 2 == 0);
                Color haloRenk;
                if (aracTipi == "POLIS")
                    haloRenk = faz ? Color.FromArgb(239, 68, 68) : Color.FromArgb(59, 130, 246);
                else if (aracTipi == "ITFAIYE")
                    haloRenk = faz ? Color.FromArgb(239, 68, 68) : Color.FromArgb(251, 146, 60);
                else
                    haloRenk = faz ? Color.FromArgb(239, 68, 68) : Color.FromArgb(248, 250, 252);

                int haloAlfa = gece ? 115 : (aksam ? 78 : 42);
                float r = (gece ? 19f : 13f) * Math.Max(0.4f, zoom);
                using (GraphicsPath gp = new GraphicsPath())
                {
                    gp.AddEllipse(aracMerkez.X - r, aracMerkez.Y - r * 0.65f, r * 2f, r * 1.3f);
                    using (PathGradientBrush pgb = new PathGradientBrush(gp))
                    {
                        pgb.CenterColor = Color.FromArgb(haloAlfa, haloRenk.R, haloRenk.G, haloRenk.B);
                        pgb.SurroundColors = new Color[] { Color.FromArgb(0, haloRenk.R, haloRenk.G, haloRenk.B) };
                        g.FillPath(pgb, gp);
                    }
                }
            }
        }

        /// <summary>
        /// Çalışan fabrikaların bacalarından yükselen yumuşak rüzgarlı duman halkaları çizer.
        /// </summary>
        public static void FabrikaDumanCiz(Graphics g, PointF bacaUst, float zoom, int animasyonAdimi, int tohum, GunZamani gunZamani)
        {
            if (zoom < 0.28f) return;
            float s = zoom;
            bool gece = (gunZamani == GunZamani.Gece);
            byte bazGri = gece ? (byte)132 : (byte)226;

            for (int i = 0; i < 4; i++)
            {
                float faz = ((animasyonAdimi * 0.08f + i * 0.25f + (tohum % 7) * 0.13f) % 1.0f);
                float yuk = faz * 34f * s;
                float ruzgarX = faz * (16f + (float)Math.Sin(faz * 4.5f + tohum) * 3.5f) * s;
                float yaricap = (3.4f + faz * 9.0f) * s;
                int alfa = (int)((1.0f - faz) * (gece ? 88 : 112));
                if (alfa <= 4) continue;

                using (SolidBrush b = new SolidBrush(Color.FromArgb(alfa, bazGri, (byte)(bazGri + 4), (byte)Math.Min(255, bazGri + 10))))
                {
                    g.FillEllipse(b,
                        bacaUst.X + ruzgarX - yaricap,
                        bacaUst.Y - yuk - yaricap * 0.65f,
                        yaricap * 2f,
                        yaricap * 1.3f);
                }
            }
        }

        /// <summary>
        /// Düz renk örtü yerine akşam gün batımı gradyanı ve gece yıldızlı vinyet atmosferi çizer.
        /// </summary>
        public static void GeceAksamAtmosferiCiz(Graphics g, int w, int h, GunZamani gunZamani, int animasyonAdimi)
        {
            if (w <= 0 || h <= 0) return;

            if (gunZamani == GunZamani.Aksam)
            {
                using (LinearGradientBrush grad = new LinearGradientBrush(
                    new Rectangle(0, 0, w, h),
                    Color.FromArgb(44, 158, 72, 68),
                    Color.FromArgb(30, 32, 46, 86),
                    LinearGradientMode.Vertical))
                {
                    g.FillRectangle(grad, 0, 0, w, h);
                }
                return;
            }

            if (gunZamani == GunZamani.Gece)
            {
                // Merkezde şehir ışıklarından dolayı daha açık, kenarlarda derin lacivert vinyet
                using (SolidBrush temel = new SolidBrush(Color.FromArgb(52, 8, 16, 40)))
                {
                    g.FillRectangle(temel, 0, 0, w, h);
                }

                using (GraphicsPath gp = new GraphicsPath())
                {
                    float padX = w * 0.14f;
                    float padY = h * 0.14f;
                    gp.AddEllipse(-padX, -padY, w + padX * 2f, h + padY * 2f);
                    using (PathGradientBrush vinyet = new PathGradientBrush(gp))
                    {
                        vinyet.CenterColor = Color.FromArgb(0, 6, 12, 32);
                        vinyet.SurroundColors = new Color[] { Color.FromArgb(72, 4, 8, 24) };
                        g.FillRectangle(vinyet, 0, 0, w, h);
                    }
                }

                // Ekranın üst kuşağında hafif parıldayan yıldızlar
                int ustSinir = Math.Max(48, h / 5);
                for (int i = 0; i < 22; i++)
                {
                    int sx = ((i * 197 + 43) * 31) % Math.Max(1, w);
                    int sy = ((i * 89 + 19) * 17) % Math.Max(1, ustSinir);
                    int parilti = 90 + (int)(Math.Abs(Math.Sin(animasyonAdimi * 0.14 + i * 1.7)) * 125);
                    float r = (i % 5 == 0) ? 2.1f : 1.3f;
                    using (SolidBrush sb = new SolidBrush(Color.FromArgb(parilti, 232, 242, 255)))
                    {
                        g.FillEllipse(sb, sx, sy, r, r);
                    }
                }
            }
        }

        /// <summary>
        /// Yağmur ve fırtına için çift katmanlı yağış + zemin su sıçrama halkaları ve ara sıra şimşek parlaması çizer.
        /// </summary>
        public static void YagmurVeFirtinaCiz(Graphics g, int w, int h, bool firtina, int animasyonAdimi)
        {
            int adimX = firtina ? 34 : 42;
            int adimY = firtina ? 38 : 44;
            int hizY = firtina ? 13 : 9;
            int egimX = firtina ? 12 : 8;
            int uzunlukY = firtina ? 19 : 16;
            int kayma = (animasyonAdimi * hizY) % adimY;

            Color yagmurRenk = firtina
                ? Color.FromArgb(135, 224, 242, 254)
                : Color.FromArgb(95, 224, 242, 254);

            using (Pen yp = new Pen(yagmurRenk, firtina ? 1.6f : 1.4f))
            {
                for (int x = 10; x < w + 48; x += adimX)
                {
                    for (int y = -adimY + kayma; y < h; y += adimY)
                    {
                        g.DrawLine(yp, x, y, x - egimX, y + uzunlukY);
                    }
                }
            }

            // Canlı su sıçrama halkaları (ripple)
            int rippleSayisi = firtina ? 14 : 8;
            for (int i = 0; i < rippleSayisi; i++)
            {
                int faz = (animasyonAdimi + i * 7) % 18;
                if (faz > 10) continue;
                int rx = ((i * 233 + (animasyonAdimi / 18) * 97 + 31) % Math.Max(1, w));
                int ry = ((i * 151 + (animasyonAdimi / 18) * 53 + 71) % Math.Max(1, h));
                float r = 2.0f + faz * 1.15f;
                int alfa = Math.Max(0, 105 - faz * 10);
                using (Pen rp = new Pen(Color.FromArgb(alfa, 224, 242, 254), 1.0f))
                {
                    g.DrawEllipse(rp, rx - r, ry - r * 0.45f, r * 2f, r * 0.9f);
                }
            }

            // Fırtınada ara sıra yumuşak şimşek parlaması
            if (firtina)
            {
                int simsekFaz = animasyonAdimi % 135;
                if (simsekFaz == 0 || simsekFaz == 2)
                {
                    int alfa = (simsekFaz == 0) ? 58 : 30;
                    using (SolidBrush flash = new SolidBrush(Color.FromArgb(alfa, 226, 242, 255)))
                    {
                        g.FillRectangle(flash, 0, 0, w, h);
                    }
                }
            }
        }
    }
}
