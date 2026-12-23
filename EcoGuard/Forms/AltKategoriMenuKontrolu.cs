using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace EcoGuard.Forms
{
    public class AltMenuOge
    {
        public string Kod;
        public string Baslik;
        public string AltYazi;
        public Color Vurgu;
        public bool EylemMi;
        public bool SeciliMi;
        public Rectangle Alan;
    }

    /// <summary>
    /// Alt HUD kategori ikonlarına tıklandığında hemen üstte açılan modern,
    /// yarı saydam koyu cam kapsüllü ve vektör ikonlu GDI+ DoubleBuffered alt menü.
    /// </summary>
    public class AltKategoriMenuKontrolu : UserControl
    {
        private readonly List<AltMenuOge> ogeler = new List<AltMenuOge>();
        private int hoverIndex = -1;
        private readonly ToolTip toolTip = new ToolTip();
        private string sonTip;

        public event Action<AltMenuOge> OgeTiklandi;

        public int OgeSayisi
        {
            get { return ogeler.Count; }
        }

        public AltKategoriMenuKontrolu()
        {
            this.DoubleBuffered = true;
            this.SetStyle(
                ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.UserPaint
                | ControlStyles.ResizeRedraw
                | ControlStyles.SupportsTransparentBackColor,
                true);
            this.BackColor = Color.Transparent;
            this.Height = 56;
            this.Cursor = Cursors.Hand;

            toolTip.InitialDelay = 150;
            toolTip.ReshowDelay = 60;
            toolTip.AutoPopDelay = 5000;
            toolTip.ShowAlways = true;
        }

        public void OgeleriAyarla(IEnumerable<AltMenuOge> yeniOgeler, int maxGenislik)
        {
            ogeler.Clear();
            hoverIndex = -1;
            foreach (AltMenuOge o in yeniOgeler)
            {
                ogeler.Add(o);
            }
            YerlesimiHesapla(maxGenislik);
            Invalidate();
        }

        public void SeciliGuncelle(string aktifKod)
        {
            bool degisti = false;
            for (int i = 0; i < ogeler.Count; i++)
            {
                bool yeni = !ogeler[i].EylemMi && ogeler[i].Kod == aktifKod;
                if (ogeler[i].SeciliMi != yeni)
                {
                    ogeler[i].SeciliMi = yeni;
                    degisti = true;
                }
            }
            if (degisti) Invalidate();
        }

        public void YerlesimiHesapla(int maxGenislik)
        {
            if (ogeler.Count == 0)
            {
                this.Width = 100;
                return;
            }

            int padX = 6;
            int gap = 7;
            int maxW = Math.Max(300, maxGenislik);

            // Kart genişliğini ideal 136px'ten başlat; sığmıyorsa orantılı küçült
            int kartW = 136;
            int toplamW = padX * 2 + ogeler.Count * kartW + (ogeler.Count - 1) * gap;

            if (toplamW > maxW)
            {
                gap = 5;
                kartW = Math.Max(96, (maxW - padX * 2 - (ogeler.Count - 1) * gap) / ogeler.Count);
                toplamW = padX * 2 + ogeler.Count * kartW + (ogeler.Count - 1) * gap;
            }

            this.Width = toplamW;
            this.Height = 56;

            int x = padX;
            int kartH = 44;
            int y = (this.Height - kartH) / 2;

            for (int i = 0; i < ogeler.Count; i++)
            {
                ogeler[i].Alan = new Rectangle(x, y, kartW, kartH);
                x += kartW + gap;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            // Arka plan tamamen şeffaf — yalnızca her öğe için şık koyu cam kapsül çizilir
            for (int i = 0; i < ogeler.Count; i++)
            {
                KartCiz(g, ogeler[i], i == hoverIndex);
            }
        }

        private void KartCiz(Graphics g, AltMenuOge o, bool hover)
        {
            Rectangle r = o.Alan;
            int radius = 14;

            Color vurgu = o.SeciliMi ? Color.FromArgb(94, 234, 212) : o.Vurgu;

            // Dış yumuşak halo (seçili veya hover)
            if (o.SeciliMi || hover)
            {
                using (GraphicsPath haloYol = YuvarlakYol(new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), radius + 1))
                using (Pen halo = new Pen(Color.FromArgb(o.SeciliMi ? 85 : 50, vurgu), 2.8f))
                {
                    g.DrawPath(halo, haloYol);
                }
            }

            // Koyu cam gövde
            Color ustRenk = o.SeciliMi
                ? Color.FromArgb(220, 22, 74, 88)
                : (hover ? Color.FromArgb(215, 28, 44, 58) : Color.FromArgb(175, 13, 22, 31));
            Color altRenk = o.SeciliMi
                ? Color.FromArgb(230, 14, 50, 62)
                : (hover ? Color.FromArgb(225, 17, 29, 40) : Color.FromArgb(190, 9, 16, 23));
            Color kenarRenk = o.SeciliMi
                ? Color.FromArgb(235, 94, 234, 212)
                : (hover ? Color.FromArgb(210, vurgu) : Color.FromArgb(120, 148, 163, 184));

            using (GraphicsPath yol = YuvarlakYol(r, radius))
            using (LinearGradientBrush bg = new LinearGradientBrush(r, ustRenk, altRenk, LinearGradientMode.Vertical))
            using (Pen kenar = new Pen(kenarRenk, o.SeciliMi ? 1.8f : 1.15f))
            {
                g.FillPath(bg, yol);
                g.DrawPath(kenar, yol);
            }

            // Sol dairesel ikon rozeti
            int ikonCap = r.Width < 112 ? 26 : 30;
            Rectangle ikonRect = new Rectangle(r.X + 7, r.Y + (r.Height - ikonCap) / 2, ikonCap, ikonCap);
            using (SolidBrush ikonBg = new SolidBrush(Color.FromArgb(o.SeciliMi ? 70 : 42, vurgu)))
            using (Pen ikonKenar = new Pen(Color.FromArgb(o.SeciliMi ? 180 : 110, vurgu), 1.0f))
            {
                g.FillEllipse(ikonBg, ikonRect);
                g.DrawEllipse(ikonKenar, ikonRect);
            }
            IkonCiz(g, o.Kod, ikonRect, vurgu);

            // Sağ başlık + alt yazı (fiyat / ipucu)
            int tx = ikonRect.Right + 6;
            int tw = Math.Max(20, r.Right - tx - 7);
            Rectangle baslikRect = new Rectangle(tx, r.Y + 6, tw, 17);
            Rectangle altRect = new Rectangle(tx, r.Y + 23, tw, 14);

            float baslikPt = r.Width < 112 ? 7.2F : 8.0F;
            using (Font fBaslik = new Font("Segoe UI", baslikPt, FontStyle.Bold))
            using (Font fAlt = new Font("Segoe UI", 7.0F, FontStyle.Regular))
            using (SolidBrush bBaslik = new SolidBrush(Color.White))
            using (SolidBrush bAlt = new SolidBrush(o.SeciliMi ? Color.FromArgb(167, 243, 208) : Color.FromArgb(205, o.Vurgu)))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                g.DrawString(o.Baslik, fBaslik, bBaslik, baslikRect, sf);
                g.DrawString(o.AltYazi, fAlt, bAlt, altRect, sf);
            }
        }

        private void IkonCiz(Graphics g, string kod, Rectangle r, Color vurgu)
        {
            float cx = r.X + r.Width / 2f;
            float cy = r.Y + r.Height / 2f;
            float s = r.Width / 30f;

            using (SolidBrush vb = new SolidBrush(vurgu))
            using (SolidBrush beyaz = new SolidBrush(Color.FromArgb(240, 248, 255)))
            using (Pen vp = new Pen(vurgu, Math.Max(1.4f, 1.8f * s)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (Pen bp = new Pen(Color.FromArgb(235, 248, 255), Math.Max(1.4f, 1.8f * s)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                switch (kod)
                {
                    case "YOL_TEK":
                        {
                            PointF[] yol = { new PointF(cx - 3.2f * s, cy - 6.5f * s), new PointF(cx + 3.2f * s, cy - 6.5f * s), new PointF(cx + 7f * s, cy + 6.5f * s), new PointF(cx - 7f * s, cy + 6.5f * s) };
                            using (SolidBrush asfalt = new SolidBrush(Color.FromArgb(148, 163, 184)))
                            using (Pen cizgi = new Pen(Color.White, 1.3f * s) { DashStyle = DashStyle.Dash })
                            {
                                g.FillPolygon(asfalt, yol);
                                g.DrawLine(cizgi, cx, cy - 5 * s, cx, cy + 5.5f * s);
                            }
                            break;
                        }
                    case "YOL_CIFT":
                        {
                            PointF[] yol = { new PointF(cx - 4.2f * s, cy - 6.5f * s), new PointF(cx + 4.2f * s, cy - 6.5f * s), new PointF(cx + 8f * s, cy + 6.5f * s), new PointF(cx - 8f * s, cy + 6.5f * s) };
                            using (SolidBrush asfalt = new SolidBrush(Color.FromArgb(100, 116, 139)))
                            using (Pen sari = new Pen(Color.FromArgb(250, 204, 21), 1.4f * s))
                            {
                                g.FillPolygon(asfalt, yol);
                                g.DrawLine(sari, cx - 1.2f * s, cy - 5.5f * s, cx - 1.2f * s, cy + 5.5f * s);
                                g.DrawLine(sari, cx + 1.2f * s, cy - 5.5f * s, cx + 1.2f * s, cy + 5.5f * s);
                            }
                            break;
                        }
                    case "YOL_YON_CIFT":
                        g.DrawLine(bp, cx, cy - 6 * s, cx, cy + 6 * s);
                        g.DrawLine(bp, cx - 3 * s, cy - 3 * s, cx, cy - 6 * s);
                        g.DrawLine(bp, cx + 3 * s, cy - 3 * s, cx, cy - 6 * s);
                        g.DrawLine(bp, cx - 3 * s, cy + 3 * s, cx, cy + 6 * s);
                        g.DrawLine(bp, cx + 3 * s, cy + 3 * s, cx, cy + 6 * s);
                        break;
                    case "YOL_YON_KUZEY":
                        g.DrawLine(vp, cx, cy + 6 * s, cx, cy - 6 * s);
                        g.DrawLine(vp, cx - 4 * s, cy - 1.5f * s, cx, cy - 6 * s);
                        g.DrawLine(vp, cx + 4 * s, cy - 1.5f * s, cx, cy - 6 * s);
                        break;
                    case "YOL_YON_GUNEY":
                        g.DrawLine(vp, cx, cy - 6 * s, cx, cy + 6 * s);
                        g.DrawLine(vp, cx - 4 * s, cy + 1.5f * s, cx, cy + 6 * s);
                        g.DrawLine(vp, cx + 4 * s, cy + 1.5f * s, cx, cy + 6 * s);
                        break;
                    case "YOL_YON_DOGU":
                        g.DrawLine(vp, cx - 6 * s, cy, cx + 6 * s, cy);
                        g.DrawLine(vp, cx + 1.5f * s, cy - 4 * s, cx + 6 * s, cy);
                        g.DrawLine(vp, cx + 1.5f * s, cy + 4 * s, cx + 6 * s, cy);
                        break;
                    case "YOL_YON_BATI":
                        g.DrawLine(vp, cx + 6 * s, cy, cx - 6 * s, cy);
                        g.DrawLine(vp, cx - 1.5f * s, cy - 4 * s, cx - 6 * s, cy);
                        g.DrawLine(vp, cx - 1.5f * s, cy + 4 * s, cx - 6 * s, cy);
                        break;
                    case "EV":
                        {
                            PointF[] cati = { new PointF(cx, cy - 6.5f * s), new PointF(cx + 7 * s, cy - 0.5f * s), new PointF(cx - 7 * s, cy - 0.5f * s) };
                            g.FillPolygon(vb, cati);
                            g.FillRectangle(beyaz, cx - 5 * s, cy - 0.5f * s, 10 * s, 6.5f * s);
                            g.FillRectangle(vb, cx - 1.5f * s, cy + 2.5f * s, 3 * s, 3.5f * s);
                            break;
                        }
                    case "APARTMAN":
                        g.FillRectangle(vb, cx - 5.5f * s, cy - 6 * s, 11 * s, 12.5f * s);
                        for (int row = 0; row < 3; row++)
                        {
                            g.FillRectangle(beyaz, cx - 3.5f * s, cy - 4 * s + row * 3.4f * s, 2.2f * s, 2 * s);
                            g.FillRectangle(beyaz, cx + 1.3f * s, cy - 4 * s + row * 3.4f * s, 2.2f * s, 2 * s);
                        }
                        break;
                    case "GOKDELEN":
                        g.FillRectangle(vb, cx - 4 * s, cy - 7.5f * s, 8 * s, 14.5f * s);
                        g.FillRectangle(beyaz, cx - 1.5f * s, cy - 6 * s, 3 * s, 11.5f * s);
                        g.DrawLine(bp, cx, cy - 9 * s, cx, cy - 7.5f * s);
                        break;
                    case "SEBEKE_YUKSELT":
                        {
                            PointF[] simsek = { new PointF(cx + 1.5f * s, cy - 7 * s), new PointF(cx - 4.5f * s, cy + 0.8f * s), new PointF(cx - 0.6f * s, cy + 0.8f * s), new PointF(cx - 2 * s, cy + 7 * s), new PointF(cx + 4.5f * s, cy - 0.8f * s), new PointF(cx + 0.6f * s, cy - 0.8f * s) };
                            g.FillPolygon(vb, simsek);
                            break;
                        }
                    case "BORU":
                        g.DrawLine(vp, cx - 6.5f * s, cy + 1 * s, cx + 6.5f * s, cy + 1 * s);
                        g.FillRectangle(beyaz, cx - 2 * s, cy - 3 * s, 4 * s, 8 * s);
                        break;
                    case "SU_POMPASI":
                        {
                            PointF[] damla = { new PointF(cx, cy - 7 * s), new PointF(cx + 5 * s, cy + 1.5f * s), new PointF(cx, cy + 6.5f * s), new PointF(cx - 5 * s, cy + 1.5f * s) };
                            g.FillPolygon(vb, damla);
                            g.FillEllipse(beyaz, cx - 1.5f * s, cy + 0.5f * s, 2.2f * s, 2.2f * s);
                            break;
                        }
                    case "TURBIN":
                        g.DrawLine(bp, cx, cy - 1 * s, cx, cy + 7 * s);
                        g.DrawLine(vp, cx, cy - 1 * s, cx, cy - 7.5f * s);
                        g.DrawLine(vp, cx, cy - 1 * s, cx + 5.5f * s, cy + 2.5f * s);
                        g.DrawLine(vp, cx, cy - 1 * s, cx - 5.5f * s, cy + 2.5f * s);
                        g.FillEllipse(beyaz, cx - 1.6f * s, cy - 2.6f * s, 3.2f * s, 3.2f * s);
                        break;
                    case "DONUSUM":
                        g.DrawArc(vp, cx - 5.5f * s, cy - 5.5f * s, 11 * s, 11 * s, -40, 260);
                        g.FillEllipse(beyaz, cx - 1.6f * s, cy - 1.6f * s, 3.2f * s, 3.2f * s);
                        break;
                    case "TICARET":
                        g.FillRectangle(vb, cx - 6 * s, cy - 5 * s, 12 * s, 4 * s);
                        g.FillRectangle(beyaz, cx - 5 * s, cy - 1 * s, 10 * s, 7 * s);
                        g.FillRectangle(vb, cx - 2 * s, cy + 2 * s, 4 * s, 4 * s);
                        break;
                    case "IS_MERKEZI":
                        g.FillRectangle(vb, cx - 6 * s, cy - 5 * s, 6 * s, 11.5f * s);
                        g.FillRectangle(beyaz, cx + 0.5f * s, cy - 7.5f * s, 5.5f * s, 14 * s);
                        break;
                    case "ATOLYE":
                        g.FillRectangle(vb, cx - 6 * s, cy - 2 * s, 12 * s, 8 * s);
                        g.FillRectangle(beyaz, cx - 4 * s, cy - 5.5f * s, 3 * s, 4 * s);
                        g.FillRectangle(beyaz, cx + 1 * s, cy - 5.5f * s, 3 * s, 4 * s);
                        break;
                    case "FABRIKA":
                        g.FillRectangle(vb, cx - 6.5f * s, cy - 1 * s, 13 * s, 7.5f * s);
                        g.FillRectangle(beyaz, cx - 4.5f * s, cy - 6.5f * s, 2.6f * s, 6 * s);
                        g.FillRectangle(beyaz, cx + 0.5f * s, cy - 5 * s, 2.6f * s, 4.5f * s);
                        break;
                    case "POLIS":
                        {
                            PointF[] kalkan = { new PointF(cx, cy - 7 * s), new PointF(cx + 6 * s, cy - 3.5f * s), new PointF(cx + 4.5f * s, cy + 3.5f * s), new PointF(cx, cy + 7 * s), new PointF(cx - 4.5f * s, cy + 3.5f * s), new PointF(cx - 6 * s, cy - 3.5f * s) };
                            g.FillPolygon(vb, kalkan);
                            g.FillEllipse(beyaz, cx - 2 * s, cy - 2 * s, 4 * s, 4 * s);
                            break;
                        }
                    case "ITFAIYE":
                        {
                            PointF[] alev = { new PointF(cx, cy - 7 * s), new PointF(cx + 5 * s, cy + 1 * s), new PointF(cx + 3 * s, cy + 6.5f * s), new PointF(cx, cy + 4 * s), new PointF(cx - 3 * s, cy + 6.5f * s), new PointF(cx - 5 * s, cy + 1 * s) };
                            g.FillPolygon(vb, alev);
                            g.FillEllipse(beyaz, cx - 1.6f * s, cy + 0.5f * s, 3.2f * s, 3.2f * s);
                            break;
                        }
                    case "ASKERI":
                        {
                            PointF[] yildiz = new PointF[10];
                            for (int i = 0; i < 10; i++)
                            {
                                double ang = -Math.PI / 2 + i * Math.PI / 5;
                                float rad = (i % 2 == 0) ? 7 * s : 3.2f * s;
                                yildiz[i] = new PointF(cx + (float)Math.Cos(ang) * rad, cy + (float)Math.Sin(ang) * rad);
                            }
                            g.FillPolygon(vb, yildiz);
                            break;
                        }
                    case "GUVENLIK_TEST":
                        {
                            PointF[] ucgen = { new PointF(cx, cy - 6.5f * s), new PointF(cx + 6.5f * s, cy + 5.5f * s), new PointF(cx - 6.5f * s, cy + 5.5f * s) };
                            g.DrawPolygon(vp, ucgen);
                            g.DrawLine(bp, cx, cy - 2 * s, cx, cy + 1.8f * s);
                            g.FillEllipse(beyaz, cx - 1 * s, cy + 3 * s, 2 * s, 2 * s);
                            break;
                        }
                    default:
                        g.FillEllipse(vb, cx - 4 * s, cy - 4 * s, 8 * s, 8 * s);
                        break;
                }
            }
        }

        private GraphicsPath YuvarlakYol(Rectangle r, int yaricap)
        {
            GraphicsPath path = new GraphicsPath();
            int d = Math.Min(yaricap * 2, Math.Min(r.Width, r.Height));
            if (d <= 0)
            {
                path.AddRectangle(r);
                return path;
            }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int yeniHover = -1;
            string tip = null;

            for (int i = 0; i < ogeler.Count; i++)
            {
                if (ogeler[i].Alan.Contains(e.Location))
                {
                    yeniHover = i;
                    tip = ogeler[i].Baslik + " · " + ogeler[i].AltYazi;
                    break;
                }
            }

            if (yeniHover != hoverIndex)
            {
                hoverIndex = yeniHover;
                this.Cursor = (hoverIndex >= 0) ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
            if (tip != sonTip)
            {
                sonTip = tip;
                toolTip.SetToolTip(this, tip ?? "");
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoverIndex != -1)
            {
                hoverIndex = -1;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;

            for (int i = 0; i < ogeler.Count; i++)
            {
                if (ogeler[i].Alan.Contains(e.Location))
                {
                    OgeTiklandi?.Invoke(ogeler[i]);
                    return;
                }
            }
        }
    }
}
