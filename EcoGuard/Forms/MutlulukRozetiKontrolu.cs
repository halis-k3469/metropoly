using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace EcoGuard.Forms
{
    /// <summary>
    /// Haritanın orta üst noktasında gösterilen tekli, koyu cam çerçeveli mutluluk emoji rozeti.
    /// Yalnızca 5 kademeli yüksek kaliteli vektörel emojiyi çizer; yüzde ve durum bilgisi fare üzerine gelindiğinde tooltip ile gösterilir.
    /// Tamamen GDI+ DoubleBuffered olarak render edilir.
    /// </summary>
    public class MutlulukRozetiKontrolu : UserControl
    {
        private double mutluluk = 74.0;
        private bool hover;
        private readonly ToolTip toolTip = new ToolTip();
        private string sonTooltip;

        public double Mutluluk
        {
            get { return mutluluk; }
        }

        public MutlulukRozetiKontrolu()
        {
            this.DoubleBuffered = true;
            this.SetStyle(
                ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.UserPaint
                | ControlStyles.ResizeRedraw
                | ControlStyles.SupportsTransparentBackColor,
                true);

            this.Size = new Size(56, 56);
            this.MinimumSize = new Size(44, 44);
            this.BackColor = Color.Transparent;
            this.Cursor = Cursors.Default;

            toolTip.InitialDelay = 80;
            toolTip.ReshowDelay = 50;
            toolTip.AutoPopDelay = 5000;
            toolTip.ShowAlways = true;

            TooltipGuncelle();
        }

        /// <summary>
        /// Rozette gösterilen mutluluk değerini günceller (0..100 aralığına sabitlenir).
        /// </summary>
        public void MutlulukGuncelle(double yeniMutluluk)
        {
            double clamped = Math.Max(0.0, Math.Min(100.0, yeniMutluluk));
            if (Math.Abs(clamped - mutluluk) >= 0.05 || string.IsNullOrEmpty(sonTooltip))
            {
                mutluluk = clamped;
                TooltipGuncelle();
                Invalidate();
            }
        }

        private int KademeIndeksi()
        {
            if (mutluluk < 25) return 0; // Çok mutsuz
            if (mutluluk < 45) return 1; // Mutsuz
            if (mutluluk < 65) return 2; // Nötr
            if (mutluluk < 85) return 3; // Mutlu
            return 4;                    // Çok mutlu
        }

        private Color KademeAnaRenk(int kademe)
        {
            switch (kademe)
            {
                case 0: return Color.FromArgb(239, 68, 68);   // Kırmızı
                case 1: return Color.FromArgb(249, 115, 22);  // Turuncu
                case 2: return Color.FromArgb(250, 204, 21);  // Altın Sarı
                case 3: return Color.FromArgb(132, 204, 22);  // Açık Yeşil
                default: return Color.FromArgb(16, 215, 128); // Parlak Zümrüt Yeşili
            }
        }

        private void KademePaleti(int kademe, out Color merkez, out Color orta, out Color kenar, out Color ozellik)
        {
            switch (kademe)
            {
                case 0: // Çok mutsuz (kırmızı-mercan)
                    merkez = Color.FromArgb(255, 145, 135);
                    orta = Color.FromArgb(239, 68, 68);
                    kenar = Color.FromArgb(165, 28, 36);
                    ozellik = Color.FromArgb(64, 14, 18);
                    break;
                case 1: // Mutsuz (turuncu)
                    merkez = Color.FromArgb(255, 198, 130);
                    orta = Color.FromArgb(249, 115, 22);
                    kenar = Color.FromArgb(182, 68, 10);
                    ozellik = Color.FromArgb(72, 28, 8);
                    break;
                case 2: // Nötr (sarı/altın)
                    merkez = Color.FromArgb(255, 246, 170);
                    orta = Color.FromArgb(250, 198, 28);
                    kenar = Color.FromArgb(202, 132, 8);
                    ozellik = Color.FromArgb(76, 48, 8);
                    break;
                case 3: // Mutlu (açık yeşil)
                    merkez = Color.FromArgb(215, 250, 145);
                    orta = Color.FromArgb(124, 205, 32);
                    kenar = Color.FromArgb(65, 138, 18);
                    ozellik = Color.FromArgb(26, 58, 14);
                    break;
                default: // Çok mutlu (parlak zümrüt)
                    merkez = Color.FromArgb(158, 255, 212);
                    orta = Color.FromArgb(22, 208, 128);
                    kenar = Color.FromArgb(6, 128, 82);
                    ozellik = Color.FromArgb(10, 52, 36);
                    break;
            }
        }

        private string KademeEtiketi(int kademe)
        {
            switch (kademe)
            {
                case 0: return "Çok Mutsuz";
                case 1: return "Mutsuz";
                case 2: return "Nötr";
                case 3: return "Mutlu";
                default: return "Çok Mutlu";
            }
        }

        private void TooltipGuncelle()
        {
            int kademe = KademeIndeksi();
            string metin = string.Format("Mutluluk: %{0:F0} · {1}", Math.Round(mutluluk), KademeEtiketi(kademe));
            if (metin != sonTooltip)
            {
                sonTooltip = metin;
                toolTip.SetToolTip(this, metin);
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            hover = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            hover = false;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;

            int kademe = KademeIndeksi();
            Color anaRenk = KademeAnaRenk(kademe);

            // Tam ortalanmış dairesel alan
            float boyut = Math.Min(Width, Height) - 6f;
            RectangleF zemin = new RectangleF(
                (Width - boyut) / 2f,
                (Height - boyut) / 2f,
                boyut,
                boyut);

            // İnce koyu cam dış halka (harita üstünde her tonda net okunur)
            using (SolidBrush halo = new SolidBrush(Color.FromArgb(hover ? 65 : 32, anaRenk)))
            {
                g.FillEllipse(halo, zemin.X - 2f, zemin.Y - 2f, zemin.Width + 4f, zemin.Height + 4f);
            }
            using (SolidBrush camArka = new SolidBrush(Color.FromArgb(hover ? 215 : 185, 14, 24, 34)))
            using (Pen camKenar = new Pen(Color.FromArgb(hover ? 215 : 120, anaRenk), hover ? 1.8f : 1.3f))
            {
                g.FillEllipse(camArka, zemin);
                g.DrawEllipse(camKenar, zemin);
            }

            // Emoji küresi
            float pad = Math.Max(4.5f, boyut * 0.11f);
            RectangleF yuz = new RectangleF(
                zemin.X + pad,
                zemin.Y + pad,
                zemin.Width - pad * 2f,
                zemin.Height - pad * 2f);

            EmojiCiz(g, yuz, kademe);
        }

        private void EmojiCiz(Graphics g, RectangleF r, int kademe)
        {
            Color merkez, orta, kenar, ozellik;
            KademePaleti(kademe, out merkez, out orta, out kenar, out ozellik);

            // 1) Yumuşak alt gölge
            using (SolidBrush golge = new SolidBrush(Color.FromArgb(70, 0, 0, 0)))
            {
                g.FillEllipse(golge, r.X + 1f, r.Y + 2.2f, r.Width - 2f, r.Height - 1.2f);
            }

            // 2) 3D Radial gradyan yüz küresi
            using (GraphicsPath yol = new GraphicsPath())
            {
                yol.AddEllipse(r);
                using (PathGradientBrush pgb = new PathGradientBrush(yol))
                {
                    pgb.CenterPoint = new PointF(r.X + r.Width * 0.36f, r.Y + r.Height * 0.30f);
                    pgb.CenterColor = merkez;
                    pgb.SurroundColors = new Color[] { kenar };

                    ColorBlend blend = new ColorBlend(3);
                    blend.Colors = new Color[] { kenar, orta, merkez };
                    blend.Positions = new float[] { 0.0f, 0.52f, 1.0f };
                    pgb.InterpolationColors = blend;

                    g.FillEllipse(pgb, r);
                }
            }

            // 3) İnce kenar konturu ve üst cam parlama
            using (Pen kontur = new Pen(Color.FromArgb(80, kenar), 1.1f))
            {
                g.DrawEllipse(kontur, r);
            }

            RectangleF parlama = new RectangleF(
                r.X + r.Width * 0.20f,
                r.Y + r.Height * 0.10f,
                r.Width * 0.44f,
                r.Height * 0.24f);
            using (GraphicsPath pYol = new GraphicsPath())
            {
                pYol.AddEllipse(parlama);
                using (LinearGradientBrush pb = new LinearGradientBrush(
                    parlama,
                    Color.FromArgb(115, 255, 255, 255),
                    Color.FromArgb(0, 255, 255, 255),
                    LinearGradientMode.Vertical))
                {
                    g.FillPath(pb, pYol);
                }
            }

            // 4) Orantılı yüz özellikleri
            float cx = r.X + r.Width / 2f;
            float cy = r.Y + r.Height / 2f;
            float s = r.Width / 36f;

            // Hafif yanak allığı (nötr hariç üst kademelerde sıcak ifade verir)
            if (kademe >= 3)
            {
                using (SolidBrush allik = new SolidBrush(Color.FromArgb(kademe == 4 ? 72 : 50, 255, 115, 130)))
                {
                    g.FillEllipse(allik, cx - 13.5f * s, cy + 0.5f * s, 6.2f * s, 3.8f * s);
                    g.FillEllipse(allik, cx + 7.3f * s, cy + 0.5f * s, 6.2f * s, 3.8f * s);
                }
            }

            using (SolidBrush ob = new SolidBrush(ozellik))
            using (SolidBrush parilti = new SolidBrush(Color.FromArgb(235, 255, 255, 255)))
            using (Pen agizPen = new Pen(ozellik, Math.Max(1.8f, 2.3f * s)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (Pen kasPen = new Pen(ozellik, Math.Max(1.3f, 1.75f * s)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                if (kademe == 0)
                {
                    // Çok mutsuz: Çatık kaşlar + parlak üzgün gözler + gözyaşı + derin somurtma
                    g.DrawLine(kasPen, cx - 10.5f * s, cy - 8.2f * s, cx - 3.6f * s, cy - 5.4f * s);
                    g.DrawLine(kasPen, cx + 10.5f * s, cy - 8.2f * s, cx + 3.6f * s, cy - 5.4f * s);

                    GozCiz(g, ob, parilti, cx - 6.6f * s, cy - 2.2f * s, 2.4f * s, 2.7f * s, s);
                    GozCiz(g, ob, parilti, cx + 6.6f * s, cy - 2.2f * s, 2.4f * s, 2.7f * s, s);

                    // Minik gözyaşı damlası
                    using (GraphicsPath damla = new GraphicsPath())
                    {
                        float tx = cx + 9.2f * s;
                        float ty = cy + 0.8f * s;
                        damla.AddBezier(
                            tx, ty,
                            tx + 2.6f * s, ty + 3.6f * s,
                            tx + 2.2f * s, ty + 5.6f * s,
                            tx, ty + 5.6f * s);
                        damla.AddBezier(
                            tx, ty + 5.6f * s,
                            tx - 2.2f * s, ty + 5.6f * s,
                            tx - 2.6f * s, ty + 3.6f * s,
                            tx, ty);
                        using (SolidBrush tb = new SolidBrush(Color.FromArgb(220, 125, 211, 252)))
                        {
                            g.FillPath(tb, damla);
                        }
                    }

                    g.DrawArc(agizPen, cx - 7.8f * s, cy + 5.2f * s, 15.6f * s, 10.5f * s, 198, 144);
                }
                else if (kademe == 1)
                {
                    // Mutsuz: Hafif eğik üzgün kaşlar + gözler + aşağı kıvrımlı ağız
                    g.DrawLine(kasPen, cx - 9.8f * s, cy - 6.8f * s, cx - 4.0f * s, cy - 8.4f * s);
                    g.DrawLine(kasPen, cx + 9.8f * s, cy - 6.8f * s, cx + 4.0f * s, cy - 8.4f * s);

                    GozCiz(g, ob, parilti, cx - 6.6f * s, cy - 2.8f * s, 2.4f * s, 2.8f * s, s);
                    GozCiz(g, ob, parilti, cx + 6.6f * s, cy - 2.8f * s, 2.4f * s, 2.8f * s, s);

                    g.DrawArc(agizPen, cx - 7.2f * s, cy + 5.8f * s, 14.4f * s, 8.2f * s, 200, 140);
                }
                else if (kademe == 2)
                {
                    // Nötr: Dengeli gözler + yumuşak düz ağız
                    GozCiz(g, ob, parilti, cx - 6.6f * s, cy - 3.6f * s, 2.5f * s, 2.9f * s, s);
                    GozCiz(g, ob, parilti, cx + 6.6f * s, cy - 3.6f * s, 2.5f * s, 2.9f * s, s);

                    g.DrawLine(agizPen, cx - 6.8f * s, cy + 6.6f * s, cx + 6.8f * s, cy + 6.6f * s);
                }
                else if (kademe == 3)
                {
                    // Mutlu: Parlak gözler + yumuşak sıcak gülümseme
                    GozCiz(g, ob, parilti, cx - 6.8f * s, cy - 4.0f * s, 2.5f * s, 3.0f * s, s);
                    GozCiz(g, ob, parilti, cx + 6.8f * s, cy - 4.0f * s, 2.5f * s, 3.0f * s, s);

                    g.DrawArc(agizPen, cx - 8.2f * s, cy - 1.2f * s, 16.4f * s, 11.4f * s, 20, 140);
                }
                else
                {
                    // Çok mutlu: Gülen yay gözler + geniş neşeli ağız (diş + dil)
                    using (Pen gozYay = new Pen(ozellik, Math.Max(1.8f, 2.4f * s)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    {
                        g.DrawArc(gozYay, cx - 10.2f * s, cy - 6.2f * s, 6.8f * s, 6.2f * s, 200, 140);
                        g.DrawArc(gozYay, cx + 3.4f * s, cy - 6.2f * s, 6.8f * s, 6.2f * s, 200, 140);
                    }

                    RectangleF agiz = new RectangleF(cx - 8.8f * s, cy + 0.2f * s, 17.6f * s, 12.2f * s);
                    using (GraphicsPath agizYol = new GraphicsPath())
                    {
                        agizYol.AddArc(agiz, 0, 180);
                        agizYol.CloseFigure();

                        g.FillPath(ob, agizYol);

                        Region eskiKlip = g.Clip;
                        g.SetClip(agizYol, CombineMode.Intersect);

                        // Üst diş şeridi
                        using (SolidBrush dis = new SolidBrush(Color.FromArgb(245, 252, 255, 252)))
                        {
                            g.FillRectangle(dis, agiz.X - 1f, agiz.Y + agiz.Height * 0.44f, agiz.Width + 2f, 2.4f * s);
                        }
                        // Yumuşak dil
                        using (SolidBrush dil = new SolidBrush(Color.FromArgb(245, 251, 130, 145)))
                        {
                            g.FillEllipse(dil, cx - 5.2f * s, agiz.Y + agiz.Height * 0.68f, 10.4f * s, 6.2f * s);
                        }

                        g.Clip = eskiKlip;
                    }
                }
            }
        }

        private void GozCiz(Graphics g, SolidBrush koyu, SolidBrush parilti, float cx, float cy, float rx, float ry, float s)
        {
            g.FillEllipse(koyu, cx - rx, cy - ry, rx * 2f, ry * 2f);
            float pr = Math.Max(0.9f, 1.05f * s);
            g.FillEllipse(parilti, cx - rx * 0.45f, cy - ry * 0.60f, pr, pr);
        }
    }
}
