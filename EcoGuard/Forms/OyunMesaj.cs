using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace EcoGuard.Forms
{
    public enum OyunMesajTipi
    {
        Bilgi,
        Basari,
        Uyari,
        Hata,
        Soru
    }

    /// <summary>
    /// Windows MessageBox yerine oyunun koyu cam / yuvarlatılmış tasarım dilinde çalışan
    /// modern vektör ikonlu Türkçe iletişim ve onay kutusu.
    /// </summary>
    public class OyunMesaj : Form
    {
        private readonly string baslik;
        private readonly string mesaj;
        private readonly OyunMesajTipi tip;
        private readonly bool onayModu;
        private readonly string evetYazi;
        private readonly string hayirYazi;

        private Rectangle rectKapat;
        private Rectangle rectEvet;
        private Rectangle rectHayir;
        private string hoverId;
        private Form karartmaFormu;

        private OyunMesaj(string mesaj, string baslik, OyunMesajTipi tip, bool onayModu, string evetYazi, string hayirYazi)
        {
            this.mesaj = mesaj ?? "";
            this.baslik = string.IsNullOrEmpty(baslik) ? "METROPOLY" : baslik;
            this.tip = tip;
            this.onayModu = onayModu;
            this.evetYazi = evetYazi;
            this.hayirYazi = hayirYazi;

            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterParent;
            this.ShowInTaskbar = false;
            this.KeyPreview = true;
            this.BackColor = Color.FromArgb(14, 24, 34);
            this.DoubleBuffered = true;
            this.SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.UserPaint |
                ControlStyles.ResizeRedraw, true);

            // Metin boyutuna göre ferah ve dengeli pencere boyutu hesapla
            int pencereW = 430;
            int metinW = pencereW - 24 * 2 - 58;
            int metinH;
            using (Font mf = new Font("Segoe UI", 9.5F, FontStyle.Regular))
            {
                Size olcu = TextRenderer.MeasureText(this.mesaj, mf, new Size(metinW, 420),
                    TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
                metinH = Math.Max(42, Math.Min(260, olcu.Height + 6));
            }
            int pencereH = 68 + metinH + 74;
            this.ClientSize = new Size(pencereW, pencereH);

            using (GraphicsPath rgn = YuvarlakYol(new Rectangle(0, 0, pencereW, pencereH), 16))
            {
                this.Region = new Region(rgn);
            }

            rectKapat = new Rectangle(pencereW - 48, 16, 30, 30);
            int btnY = pencereH - 54;
            if (onayModu)
            {
                rectEvet = new Rectangle(pencereW - 24 - 110, btnY, 110, 36);
                rectHayir = new Rectangle(rectEvet.X - 10 - 106, btnY, 106, 36);
            }
            else
            {
                rectEvet = new Rectangle(pencereW - 24 - 116, btnY, 116, 36);
                rectHayir = Rectangle.Empty;
            }

            this.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape)
                {
                    DialogResult = onayModu ? DialogResult.No : DialogResult.OK;
                    Close();
                }
                else if (e.KeyCode == Keys.Enter)
                {
                    DialogResult = onayModu ? DialogResult.Yes : DialogResult.OK;
                    Close();
                }
            };
        }

        public static void Goster(IWin32Window owner, string mesaj, string baslik = "Bilgi", OyunMesajTipi tip = OyunMesajTipi.Bilgi)
        {
            using (OyunMesaj dlg = new OyunMesaj(mesaj, baslik, tip, false, "Tamam", ""))
            {
                dlg.ShowDialog(owner);
            }
        }

        public static void Bilgi(IWin32Window owner, string mesaj, string baslik = "Bilgi")
        {
            Goster(owner, mesaj, baslik, OyunMesajTipi.Bilgi);
        }

        public static void Basari(IWin32Window owner, string mesaj, string baslik = "Başarılı")
        {
            Goster(owner, mesaj, baslik, OyunMesajTipi.Basari);
        }

        public static void Uyari(IWin32Window owner, string mesaj, string baslik = "Uyarı")
        {
            Goster(owner, mesaj, baslik, OyunMesajTipi.Uyari);
        }

        public static void Hata(IWin32Window owner, string mesaj, string baslik = "Hata")
        {
            Goster(owner, mesaj, baslik, OyunMesajTipi.Hata);
        }

        public static bool OnaySor(IWin32Window owner, string mesaj, string baslik = "Onay", string evetYazi = "Evet", string hayirYazi = "Hayır")
        {
            using (OyunMesaj dlg = new OyunMesaj(mesaj, baslik, OyunMesajTipi.Soru, true, evetYazi, hayirYazi))
            {
                return dlg.ShowDialog(owner) == DialogResult.Yes;
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (Owner != null && !Owner.IsDisposed)
            {
                try
                {
                    Rectangle ownerRect = Owner.RectangleToScreen(Owner.ClientRectangle);
                    karartmaFormu = new Form();
                    karartmaFormu.FormBorderStyle = FormBorderStyle.None;
                    karartmaFormu.ShowInTaskbar = false;
                    karartmaFormu.StartPosition = FormStartPosition.Manual;
                    karartmaFormu.Bounds = ownerRect;
                    karartmaFormu.BackColor = Color.FromArgb(6, 12, 18);
                    karartmaFormu.Opacity = 0.42;
                    karartmaFormu.Owner = Owner;
                    karartmaFormu.Enabled = false;
                    karartmaFormu.Show();
                    this.BringToFront();
                    this.Activate();
                }
                catch
                {
                    karartmaFormu = null;
                }
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (karartmaFormu != null)
            {
                try
                {
                    karartmaFormu.Close();
                    karartmaFormu.Dispose();
                }
                catch { }
                karartmaFormu = null;
            }
            base.OnFormClosed(e);
        }

        private Color VurguRengiGetir()
        {
            switch (tip)
            {
                case OyunMesajTipi.Basari: return Color.FromArgb(52, 211, 153);
                case OyunMesajTipi.Uyari: return Color.FromArgb(250, 204, 21);
                case OyunMesajTipi.Hata: return Color.FromArgb(248, 113, 113);
                case OyunMesajTipi.Soru: return Color.FromArgb(56, 189, 248);
                default: return Color.FromArgb(45, 212, 191);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            int w = ClientSize.Width;
            int h = ClientSize.Height;
            Color vurgu = VurguRengiGetir();

            // Arka plan gradyanı
            using (LinearGradientBrush bg = new LinearGradientBrush(
                new Rectangle(0, 0, w, h),
                Color.FromArgb(22, 38, 52),
                Color.FromArgb(11, 20, 28),
                90f))
            {
                g.FillRectangle(bg, 0, 0, w, h);
            }

            // Üst ince vurgu şeridi
            using (SolidBrush serit = new SolidBrush(vurgu))
            {
                g.FillRectangle(serit, 0, 0, w, 4);
            }

            // İnce dış çerçeve
            using (GraphicsPath dis = YuvarlakYol(new Rectangle(1, 1, w - 3, h - 3), 15))
            using (Pen kp = new Pen(Color.FromArgb(115, vurgu), 1.4f))
            {
                g.DrawPath(kp, dis);
            }

            // Başlık
            using (Font bf = new Font("Segoe UI", 12F, FontStyle.Bold))
            using (SolidBrush bb = new SolidBrush(Color.FromArgb(242, 247, 252)))
            {
                g.DrawString(baslik, bf, bb, 24, 19);
            }

            // Kapatma dairesi (×)
            bool kHover = (hoverId == "KAPAT");
            using (SolidBrush kb = new SolidBrush(kHover ? Color.FromArgb(58, 78, 94) : Color.FromArgb(28, 44, 58)))
            using (Pen xp = new Pen(kHover ? Color.White : Color.FromArgb(182, 200, 214), 1.7f))
            {
                xp.StartCap = LineCap.Round;
                xp.EndCap = LineCap.Round;
                g.FillEllipse(kb, rectKapat);
                int cx = rectKapat.X + rectKapat.Width / 2;
                int cy = rectKapat.Y + rectKapat.Height / 2;
                g.DrawLine(xp, cx - 4, cy - 4, cx + 4, cy + 4);
                g.DrawLine(xp, cx + 4, cy - 4, cx - 4, cy + 4);
            }

            // İnce ayraç
            using (Pen ap = new Pen(Color.FromArgb(44, 66, 84), 1f))
            {
                g.DrawLine(ap, 24, 54, w - 24, 54);
            }

            // Sol vektör durum ikonu
            Rectangle ikonDaire = new Rectangle(24, 70, 42, 42);
            using (SolidBrush idb = new SolidBrush(Color.FromArgb(34, vurgu)))
            using (Pen idp = new Pen(Color.FromArgb(150, vurgu), 1.5f))
            {
                g.FillEllipse(idb, ikonDaire);
                g.DrawEllipse(idp, ikonDaire);
            }
            IkonCiz(g, ikonDaire, vurgu);

            // Mesaj metni
            int metinW = w - 24 * 2 - 58;
            int metinH = h - 70 - 70;
            Rectangle metinAlan = new Rectangle(80, 70, metinW, Math.Max(38, metinH));
            using (Font mf = new Font("Segoe UI", 9.5F, FontStyle.Regular))
            {
                TextRenderer.DrawText(g, mesaj, mf, metinAlan, Color.FromArgb(218, 230, 240),
                    TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
            }

            // Alt buton bölgesi hafif koyu şerit
            using (SolidBrush altBg = new SolidBrush(Color.FromArgb(10, 17, 24)))
            {
                g.FillRectangle(altBg, 0, h - 68, w, 68);
            }
            using (Pen ap2 = new Pen(Color.FromArgb(38, 56, 72), 1f))
            {
                g.DrawLine(ap2, 0, h - 68, w, h - 68);
            }

            // Butonlar
            if (onayModu)
            {
                ButonCiz(g, rectHayir, "HAYIR", hayirYazi,
                    Color.FromArgb(30, 46, 60), Color.FromArgb(22, 34, 46), Color.FromArgb(100, 130, 152), false);
                ButonCiz(g, rectEvet, "EVET", evetYazi,
                    Color.FromArgb(20, 146, 132), Color.FromArgb(14, 112, 112), Color.FromArgb(94, 234, 212), true);
            }
            else
            {
                Color c1 = (tip == OyunMesajTipi.Hata) ? Color.FromArgb(182, 56, 66) : Color.FromArgb(20, 146, 132);
                Color c2 = (tip == OyunMesajTipi.Hata) ? Color.FromArgb(144, 40, 50) : Color.FromArgb(14, 112, 112);
                ButonCiz(g, rectEvet, "EVET", evetYazi, c1, c2, vurgu, true);
            }
        }

        private void IkonCiz(Graphics g, Rectangle r, Color renk)
        {
            int cx = r.X + r.Width / 2;
            int cy = r.Y + r.Height / 2;
            using (Pen p = new Pen(renk, 2.4f))
            using (SolidBrush b = new SolidBrush(renk))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                p.LineJoin = LineJoin.Round;

                if (tip == OyunMesajTipi.Basari)
                {
                    g.DrawLine(p, cx - 8, cy, cx - 2, cy + 6);
                    g.DrawLine(p, cx - 2, cy + 6, cx + 8, cy - 6);
                }
                else if (tip == OyunMesajTipi.Hata)
                {
                    g.DrawLine(p, cx - 6, cy - 6, cx + 6, cy + 6);
                    g.DrawLine(p, cx + 6, cy - 6, cx - 6, cy + 6);
                }
                else if (tip == OyunMesajTipi.Uyari)
                {
                    g.DrawLine(p, cx, cy - 8, cx, cy + 2);
                    g.FillEllipse(b, cx - 2, cy + 6, 4, 4);
                }
                else if (tip == OyunMesajTipi.Soru)
                {
                    using (Font qf = new Font("Segoe UI", 16F, FontStyle.Bold))
                    using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    {
                        g.DrawString("?", qf, b, new RectangleF(r.X, r.Y + 1, r.Width, r.Height), sf);
                    }
                }
                else
                {
                    g.FillEllipse(b, cx - 2, cy - 8, 4, 4);
                    g.DrawLine(p, cx, cy - 1, cx, cy + 8);
                }
            }
        }

        private void ButonCiz(Graphics g, Rectangle r, string id, string yazi, Color c1, Color c2, Color kenar, bool ana)
        {
            bool hover = (hoverId == id);
            Color u = hover ? Color.FromArgb(Math.Min(255, c1.R + 18), Math.Min(255, c1.G + 18), Math.Min(255, c1.B + 18)) : c1;
            Color a = hover ? Color.FromArgb(Math.Min(255, c2.R + 18), Math.Min(255, c2.G + 18), Math.Min(255, c2.B + 18)) : c2;

            using (GraphicsPath bp = YuvarlakYol(r, 9))
            using (LinearGradientBrush bb = new LinearGradientBrush(r, u, a, 90f))
            using (Pen kp = new Pen(hover ? kenar : Color.FromArgb(ana ? 185 : 110, kenar), hover ? 1.8f : 1.1f))
            {
                g.FillPath(bb, bp);
                g.DrawPath(kp, bp);
            }

            using (Font f = new Font("Segoe UI", 9.5F, FontStyle.Bold))
            using (SolidBrush yb = new SolidBrush(Color.White))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.DrawString(yazi, f, yb, r, sf);
            }
        }

        private static GraphicsPath YuvarlakYol(Rectangle r, int yaricap)
        {
            GraphicsPath path = new GraphicsPath();
            int d = Math.Min(yaricap * 2, Math.Min(r.Width, r.Height));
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
            string yeni = null;
            if (rectKapat.Contains(e.Location)) yeni = "KAPAT";
            else if (rectEvet.Contains(e.Location)) yeni = "EVET";
            else if (onayModu && rectHayir.Contains(e.Location)) yeni = "HAYIR";

            if (yeni != hoverId)
            {
                hoverId = yeni;
                this.Cursor = (yeni != null) ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoverId != null)
            {
                hoverId = null;
                this.Cursor = Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;

            if (rectEvet.Contains(e.Location))
            {
                DialogResult = onayModu ? DialogResult.Yes : DialogResult.OK;
                Close();
            }
            else if (rectKapat.Contains(e.Location) || (onayModu && rectHayir.Contains(e.Location)))
            {
                DialogResult = onayModu ? DialogResult.No : DialogResult.OK;
                Close();
            }
        }
    }
}
