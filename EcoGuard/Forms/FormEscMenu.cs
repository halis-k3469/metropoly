using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using EcoGuard.Engine;

namespace EcoGuard.Forms
{
    public enum EscMenuSonucu
    {
        DevamEt,
        Kaydet,
        Yukle,
        AnaMenuyeDon
    }

    /// <summary>
    /// Modern, koyu buzlu-cam temalı, tamamen GDI+ vektörel çizimli Duraklatma / Ayarlar menüsü.
    /// Emoji veya ham WinForms butonları içermez; segmented control, modern toggle switch'ler
    /// ve özel vektör ikonlu yuvarlatılmış aksiyon kapsülleri kullanır.
    /// </summary>
    public class FormEscMenu : Form
    {
        private class HitAlan
        {
            public string Id;
            public Rectangle Alan;
            public bool AktifMi = true;
        }

        private readonly bool oyunIciMod;
        private readonly List<HitAlan> hitAlanlar = new List<HitAlan>();
        private string hoverId;
        private Rectangle kartRect;
        private Form karartmaFormu;

        public EscMenuSonucu Sonuc { get; private set; }

        public FormEscMenu(bool oyunIciMod)
        {
            this.oyunIciMod = oyunIciMod;
            this.Sonuc = EscMenuSonucu.DevamEt;

            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterParent;
            this.ShowInTaskbar = false;
            this.KeyPreview = true;
            this.BackColor = Color.FromArgb(14, 24, 34);
            this.ClientSize = new Size(448, oyunIciMod ? 526 : 458);
            this.DoubleBuffered = true;
            this.SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.UserPaint |
                ControlStyles.ResizeRedraw, true);

            // Yuvarlatılmış pencere köşeleri
            using (GraphicsPath rgn = YuvarlakYol(new Rectangle(0, 0, ClientSize.Width, ClientSize.Height), 20))
            {
                this.Region = new Region(rgn);
            }

            kartRect = new Rectangle(0, 0, ClientSize.Width, ClientSize.Height);
            AlanlariHesapla();

            this.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape)
                {
                    Sonuc = EscMenuSonucu.DevamEt;
                    DialogResult = DialogResult.Cancel;
                    Close();
                }
                else if (e.KeyCode == Keys.Enter)
                {
                    OyunAyarlari.TikSesiCal();
                    Sonuc = EscMenuSonucu.DevamEt;
                    DialogResult = DialogResult.OK;
                    Close();
                }
            };
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (Owner != null && !Owner.IsDisposed)
            {
                // Ana pencereyi yumuşakça karartan odak perdesi
                try
                {
                    Rectangle ownerRect = Owner.RectangleToScreen(Owner.ClientRectangle);
                    karartmaFormu = new Form();
                    karartmaFormu.FormBorderStyle = FormBorderStyle.None;
                    karartmaFormu.ShowInTaskbar = false;
                    karartmaFormu.StartPosition = FormStartPosition.Manual;
                    karartmaFormu.Bounds = ownerRect;
                    karartmaFormu.BackColor = Color.FromArgb(6, 12, 18);
                    karartmaFormu.Opacity = 0.56;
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

        private void AlanlariHesapla()
        {
            hitAlanlar.Clear();
            int pad = 28;
            int w = ClientSize.Width - pad * 2;

            // Kapatma X butonu
            hitAlanlar.Add(new HitAlan { Id = "KAPAT", Alan = new Rectangle(ClientSize.Width - pad - 34, 22, 34, 34) });

            int y = 96;
            // Grafik segmented control (3 eşit parça)
            int segY = y + 24;
            int segW = w;
            int parcaW = (segW - 8) / 3;
            hitAlanlar.Add(new HitAlan { Id = "GRAFIK_0", Alan = new Rectangle(pad + 4, segY + 4, parcaW - 2, 34) });
            hitAlanlar.Add(new HitAlan { Id = "GRAFIK_1", Alan = new Rectangle(pad + 4 + parcaW + 2, segY + 4, parcaW - 2, 34) });
            hitAlanlar.Add(new HitAlan { Id = "GRAFIK_2", Alan = new Rectangle(pad + 4 + (parcaW + 2) * 2, segY + 4, segW - 8 - (parcaW + 2) * 2, 34) });

            // Ses & Müzik satırları (tüm satır tıklanabilir!)
            int sesY = segY + 58;
            hitAlanlar.Add(new HitAlan { Id = "SES", Alan = new Rectangle(pad, sesY, w, 44) });
            hitAlanlar.Add(new HitAlan { Id = "MUZIK", Alan = new Rectangle(pad, sesY + 50, w, 44) });

            // Aksiyon butonları
            int btnY = sesY + 114;
            hitAlanlar.Add(new HitAlan { Id = "DEVAM", Alan = new Rectangle(pad, btnY, w, 46) });
            hitAlanlar.Add(new HitAlan { Id = "KAYDET", Alan = new Rectangle(pad, btnY + 56, (w - 10) / 2, 42), AktifMi = oyunIciMod });
            hitAlanlar.Add(new HitAlan { Id = "YUKLE", Alan = new Rectangle(pad + (w - 10) / 2 + 10, btnY + 56, w - ((w - 10) / 2 + 10), 42), AktifMi = true });

            if (oyunIciMod)
            {
                hitAlanlar.Add(new HitAlan { Id = "ANAMENU", Alan = new Rectangle(pad, btnY + 110, w, 40) });
            }
        }

        private HitAlan AlanBul(string id)
        {
            for (int i = 0; i < hitAlanlar.Count; i++)
            {
                if (hitAlanlar[i].Id == id) return hitAlanlar[i];
            }
            return null;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            int w = ClientSize.Width;
            int h = ClientSize.Height;

            // 1) Derin koyu cam arka plan gradyanı
            using (LinearGradientBrush bg = new LinearGradientBrush(
                kartRect,
                Color.FromArgb(20, 35, 48),
                Color.FromArgb(10, 18, 26),
                90f))
            {
                g.FillRectangle(bg, kartRect);
            }

            // 2) Üstte ince parlayan vurgu şeridi (teal → zümrüt)
            using (LinearGradientBrush serit = new LinearGradientBrush(
                new Rectangle(0, 0, w, 4),
                Color.FromArgb(45, 212, 191),
                Color.FromArgb(56, 189, 248),
                0f))
            {
                g.FillRectangle(serit, 0, 0, w, 4);
            }

            // 3) İnce dış cam kenarlık
            using (GraphicsPath disYol = YuvarlakYol(new Rectangle(1, 1, w - 3, h - 3), 19))
            using (Pen kenar = new Pen(Color.FromArgb(110, 94, 234, 212), 1.4f))
            {
                g.DrawPath(kenar, disYol);
            }

            int pad = 28;
            int cw = w - pad * 2;

            // 4) Başlık bloğu
            using (SolidBrush nokta = new SolidBrush(Color.FromArgb(45, 212, 191)))
            using (Font rozetFont = new Font("Segoe UI", 7.5F, FontStyle.Bold))
            using (SolidBrush rozetYazi = new SolidBrush(Color.FromArgb(110, 231, 224)))
            {
                g.FillEllipse(nokta, pad, 26, 7, 7);
                g.DrawString(oyunIciMod ? "DURAKLATILDI" : "TERCİHLER", rozetFont, rozetYazi, pad + 13, 22);
            }

            using (Font baslikFont = new Font("Segoe UI", 17F, FontStyle.Bold))
            using (SolidBrush beyaz = new SolidBrush(Color.FromArgb(244, 248, 252)))
            {
                g.DrawString(oyunIciMod ? "Oyun Menüsü" : "Ayarlar & Kayıt", baslikFont, beyaz, pad - 1, 38);
            }

            // Kapatma dairesi (×)
            Rectangle kapatRect = AlanBul("KAPAT").Alan;
            bool kapatHover = (hoverId == "KAPAT");
            using (SolidBrush kb = new SolidBrush(kapatHover ? Color.FromArgb(62, 82, 98) : Color.FromArgb(28, 44, 58)))
            using (Pen kk = new Pen(kapatHover ? Color.FromArgb(148, 210, 228) : Color.FromArgb(62, 86, 104), 1.2f))
            using (Pen xp = new Pen(kapatHover ? Color.White : Color.FromArgb(190, 208, 222), 1.8f))
            {
                xp.StartCap = LineCap.Round;
                xp.EndCap = LineCap.Round;
                g.FillEllipse(kb, kapatRect);
                g.DrawEllipse(kk, kapatRect);
                int cx = kapatRect.X + kapatRect.Width / 2;
                int cy = kapatRect.Y + kapatRect.Height / 2;
                g.DrawLine(xp, cx - 5, cy - 5, cx + 5, cy + 5);
                g.DrawLine(xp, cx + 5, cy - 5, cx - 5, cy + 5);
            }

            // İnce ayraç
            using (Pen p = new Pen(Color.FromArgb(46, 70, 88), 1f))
            {
                g.DrawLine(p, pad, 82, w - pad, 82);
            }

            // 5) GRAFİK KALİTESİ (Segmented Control)
            using (Font bf = new Font("Segoe UI", 8F, FontStyle.Bold))
            using (SolidBrush sb = new SolidBrush(Color.FromArgb(148, 168, 184)))
            {
                g.DrawString("GRAFİK KALİTESİ", bf, sb, pad, 98);
            }

            Rectangle segKutusu = new Rectangle(pad, 120, cw, 42);
            YuvarlakDolguVeCerceve(g, segKutusu, 12, Color.FromArgb(11, 20, 28), Color.FromArgb(44, 66, 84), 1.1f);

            string[] grafikAdlar = { "Düşük", "Orta", "Yüksek" };
            int seciliG = (int)OyunAyarlari.Grafik;
            for (int i = 0; i < 3; i++)
            {
                string id = "GRAFIK_" + i;
                Rectangle r = AlanBul(id).Alan;
                bool aktif = (seciliG == i);
                bool hover = (hoverId == id);

                if (aktif)
                {
                    using (GraphicsPath gp = YuvarlakYol(r, 9))
                    using (LinearGradientBrush gb = new LinearGradientBrush(
                        r, Color.FromArgb(20, 158, 168), Color.FromArgb(14, 116, 144), 90f))
                    {
                        g.FillPath(gb, gp);
                    }
                }
                else if (hover)
                {
                    YuvarlakDolgu(g, r, 9, Color.FromArgb(28, 44, 58));
                }

                using (Font f = new Font("Segoe UI", 9.5F, FontStyle.Bold))
                using (SolidBrush yb = new SolidBrush(aktif ? Color.White : (hover ? Color.FromArgb(224, 236, 246) : Color.FromArgb(150, 170, 186))))
                using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    g.DrawString(grafikAdlar[i], f, yb, r, sf);
                }
            }

            // 6) SES & MÜZİK Toggle Satırları
            ToggleSatiriCiz(g, AlanBul("SES").Alan, "SES", "Ses Efektleri", "Tıklama ve arayüz sesleri", OyunAyarlari.SesAcik, true);
            ToggleSatiriCiz(g, AlanBul("MUZIK").Alan, "MUZIK", "Arka Plan Müziği", "Şehir atmosfer müziği", OyunAyarlari.MuzikAcik, false);

            // 7) Aksiyon Butonları
            HitAlan devam = AlanBul("DEVAM");
            AksiyonButonuCiz(g, devam.Alan, devam.Id, oyunIciMod ? "Devam Et" : "Ana Menüye Dön",
                Color.FromArgb(20, 156, 134), Color.FromArgb(13, 120, 118), Color.FromArgb(94, 234, 212), true, true);

            HitAlan kaydet = AlanBul("KAYDET");
            AksiyonButonuCiz(g, kaydet.Alan, kaydet.Id, "Kaydet",
                Color.FromArgb(28, 50, 66), Color.FromArgb(22, 38, 52), Color.FromArgb(62, 168, 164), kaydet.AktifMi, false);

            HitAlan yukle = AlanBul("YUKLE");
            AksiyonButonuCiz(g, yukle.Alan, yukle.Id, "Kayıt Yükle",
                Color.FromArgb(28, 50, 66), Color.FromArgb(22, 38, 52), Color.FromArgb(96, 165, 250), yukle.AktifMi, false);

            if (oyunIciMod)
            {
                HitAlan anaMenu = AlanBul("ANAMENU");
                AksiyonButonuCiz(g, anaMenu.Alan, anaMenu.Id, "Ana Menüye Dön",
                    Color.FromArgb(62, 26, 34), Color.FromArgb(46, 20, 26), Color.FromArgb(239, 98, 108), true, false);
            }
            else
            {
                using (Font alt = new Font("Segoe UI", 8F, FontStyle.Regular))
                using (SolidBrush ab = new SolidBrush(Color.FromArgb(120, 144, 164)))
                using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center })
                {
                    g.DrawString("Değişiklikler otomatik olarak kaydedilir", alt, ab, new RectangleF(pad, h - 30, cw, 18), sf);
                }
            }
        }

        private void ToggleSatiriCiz(Graphics g, Rectangle r, string id, string baslik, string alt, bool acik, bool sesMi)
        {
            bool hover = (hoverId == id);
            Color arka = hover ? Color.FromArgb(26, 44, 58) : Color.FromArgb(18, 30, 40);
            Color kenar = hover ? Color.FromArgb(72, 118, 140) : Color.FromArgb(38, 58, 74);
            YuvarlakDolguVeCerceve(g, r, 11, arka, kenar, 1.0f);

            // Sol vektör ikon (yuvarlak içinde)
            Rectangle ikonDaire = new Rectangle(r.X + 10, r.Y + 8, 28, 28);
            Color vurgu = acik ? Color.FromArgb(45, 212, 191) : Color.FromArgb(110, 130, 146);
            using (SolidBrush idb = new SolidBrush(Color.FromArgb(acik ? 34 : 24, vurgu)))
            {
                g.FillEllipse(idb, ikonDaire);
            }

            int ix = ikonDaire.X + ikonDaire.Width / 2;
            int iy = ikonDaire.Y + ikonDaire.Height / 2;
            using (SolidBrush ib = new SolidBrush(vurgu))
            using (Pen ip = new Pen(vurgu, 1.8f))
            {
                ip.StartCap = LineCap.Round;
                ip.EndCap = LineCap.Round;
                if (sesMi)
                {
                    // Hoparlör ikonu
                    Point[] koni = {
                        new Point(ix - 6, iy - 3),
                        new Point(ix - 2, iy - 3),
                        new Point(ix + 2, iy - 6),
                        new Point(ix + 2, iy + 6),
                        new Point(ix - 2, iy + 3),
                        new Point(ix - 6, iy + 3)
                    };
                    g.FillPolygon(ib, koni);
                    if (acik)
                    {
                        g.DrawArc(ip, ix + 1, iy - 4, 6, 8, -55, 110);
                    }
                    else
                    {
                        g.DrawLine(ip, ix + 4, iy - 3, ix + 8, iy + 3);
                        g.DrawLine(ip, ix + 8, iy - 3, ix + 4, iy + 3);
                    }
                }
                else
                {
                    // Nota ikonu
                    g.FillEllipse(ib, ix - 6, iy + 1, 5, 4);
                    g.FillEllipse(ib, ix + 2, iy, 5, 4);
                    g.DrawLine(ip, ix - 2, iy + 2, ix - 2, iy - 6);
                    g.DrawLine(ip, ix + 6, iy + 1, ix + 6, iy - 7);
                    g.DrawLine(ip, ix - 2, iy - 6, ix + 6, iy - 7);
                    if (!acik)
                    {
                        g.DrawLine(ip, ix - 6, iy - 6, ix + 7, iy + 6);
                    }
                }
            }

            // Metinler
            using (Font bf = new Font("Segoe UI", 9.5F, FontStyle.Bold))
            using (Font af = new Font("Segoe UI", 7.5F, FontStyle.Regular))
            using (SolidBrush yb = new SolidBrush(Color.FromArgb(236, 244, 250)))
            using (SolidBrush ab = new SolidBrush(Color.FromArgb(136, 156, 174)))
            {
                g.DrawString(baslik, bf, yb, r.X + 46, r.Y + 6);
                g.DrawString(alt, af, ab, r.X + 46, r.Y + 23);
            }

            // Modern Toggle Switch
            Rectangle sw = new Rectangle(r.Right - 56, r.Y + 11, 44, 22);
            Color swArka = acik ? Color.FromArgb(20, 184, 166) : Color.FromArgb(46, 62, 76);
            YuvarlakDolgu(g, sw, 11, swArka);

            int topX = acik ? sw.Right - 19 : sw.X + 3;
            using (SolidBrush top = new SolidBrush(Color.White))
            {
                g.FillEllipse(top, topX, sw.Y + 3, 16, 16);
            }
        }

        private void AksiyonButonuCiz(Graphics g, Rectangle r, string id, string metin,
            Color ustRenk, Color altRenk, Color kenarRenk, bool aktif, bool anaButon)
        {
            bool hover = aktif && (hoverId == id);
            Color c1 = aktif ? (hover ? Parlat(ustRenk, 16) : ustRenk) : Color.FromArgb(20, 30, 40);
            Color c2 = aktif ? (hover ? Parlat(altRenk, 16) : altRenk) : Color.FromArgb(16, 24, 32);
            Color kc = aktif ? (hover ? Color.FromArgb(220, kenarRenk) : Color.FromArgb(anaButon ? 200 : 120, kenarRenk)) : Color.FromArgb(38, 52, 64);

            using (GraphicsPath bp = YuvarlakYol(r, 11))
            using (LinearGradientBrush bb = new LinearGradientBrush(r, c1, c2, 90f))
            using (Pen bk = new Pen(kc, hover ? 1.8f : 1.2f))
            {
                g.FillPath(bb, bp);
                g.DrawPath(bk, bp);
            }

            // Vektörel buton ikonu + tam ortalanmış metin
            Color ikonRenk = aktif ? (anaButon ? Color.White : kenarRenk) : Color.FromArgb(84, 102, 118);
            int iy = r.Y + r.Height / 2;

            using (Font f = new Font("Segoe UI", anaButon ? 10.5F : 9.5F, FontStyle.Bold))
            using (SolidBrush yb = new SolidBrush(aktif ? Color.White : Color.FromArgb(92, 110, 126)))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center })
            {
                SizeF sz = g.MeasureString(metin, f);
                float ikonBosluk = 24f;
                float toplamW = sz.Width + ikonBosluk;
                float basX = r.X + (r.Width - toplamW) * 0.5f;
                int ix = (int)(basX + 7f);

                ButonIkonuCiz(g, id, ix, iy, ikonRenk);

                RectangleF textRect = new RectangleF(basX + ikonBosluk, r.Y, sz.Width + 4f, r.Height);
                g.DrawString(metin, f, yb, textRect, sf);
            }
        }

        private void ButonIkonuCiz(Graphics g, string id, int cx, int cy, Color renk)
        {
            using (SolidBrush b = new SolidBrush(renk))
            using (Pen p = new Pen(renk, 1.9f))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                p.LineJoin = LineJoin.Round;

                if (id == "DEVAM")
                {
                    if (oyunIciMod)
                    {
                        Point[] tri = { new Point(cx - 4, cy - 6), new Point(cx + 6, cy), new Point(cx - 4, cy + 6) };
                        g.FillPolygon(b, tri);
                    }
                    else
                    {
                        g.DrawLine(p, cx + 4, cy - 5, cx - 2, cy);
                        g.DrawLine(p, cx - 2, cy, cx + 4, cy + 5);
                    }
                }
                else if (id == "KAYDET")
                {
                    g.DrawRectangle(p, cx - 6, cy - 6, 12, 12);
                    g.FillRectangle(b, cx - 3, cy - 6, 6, 4);
                    g.DrawLine(p, cx - 3, cy + 3, cx + 3, cy + 3);
                }
                else if (id == "YUKLE")
                {
                    g.DrawRectangle(p, cx - 7, cy - 3, 14, 9);
                    g.DrawLine(p, cx - 7, cy - 3, cx - 7, cy - 6);
                    g.DrawLine(p, cx - 7, cy - 6, cx - 1, cy - 6);
                    g.DrawLine(p, cx - 1, cy - 6, cx + 1, cy - 3);
                }
                else if (id == "ANAMENU")
                {
                    Point[] cati = { new Point(cx - 7, cy), new Point(cx, cy - 6), new Point(cx + 7, cy) };
                    g.DrawLines(p, cati);
                    g.DrawRectangle(p, cx - 5, cy, 10, 6);
                }
            }
        }

        private static Color Parlat(Color c, int artis)
        {
            return Color.FromArgb(
                c.A,
                Math.Min(255, c.R + artis),
                Math.Min(255, c.G + artis),
                Math.Min(255, c.B + artis));
        }

        private static void YuvarlakDolgu(Graphics g, Rectangle r, int yaricap, Color renk)
        {
            using (GraphicsPath path = YuvarlakYol(r, yaricap))
            using (SolidBrush sb = new SolidBrush(renk))
            {
                g.FillPath(sb, path);
            }
        }

        private static void YuvarlakDolguVeCerceve(Graphics g, Rectangle r, int yaricap, Color dolgu, Color kenar, float kalinlik)
        {
            using (GraphicsPath path = YuvarlakYol(r, yaricap))
            using (SolidBrush sb = new SolidBrush(dolgu))
            using (Pen p = new Pen(kenar, kalinlik))
            {
                g.FillPath(sb, path);
                g.DrawPath(p, path);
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
            for (int i = 0; i < hitAlanlar.Count; i++)
            {
                if (hitAlanlar[i].AktifMi && hitAlanlar[i].Alan.Contains(e.Location))
                {
                    yeni = hitAlanlar[i].Id;
                    break;
                }
            }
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

            for (int i = 0; i < hitAlanlar.Count; i++)
            {
                HitAlan h = hitAlanlar[i];
                if (!h.AktifMi || !h.Alan.Contains(e.Location)) continue;

                if (h.Id == "KAPAT" || h.Id == "DEVAM")
                {
                    OyunAyarlari.TikSesiCal();
                    Sonuc = EscMenuSonucu.DevamEt;
                    DialogResult = DialogResult.OK;
                    Close();
                }
                else if (h.Id == "GRAFIK_0")
                {
                    OyunAyarlari.Grafik = GrafikKalitesi.Dusuk;
                    OyunAyarlari.TikSesiCal();
                    Invalidate();
                }
                else if (h.Id == "GRAFIK_1")
                {
                    OyunAyarlari.Grafik = GrafikKalitesi.Orta;
                    OyunAyarlari.TikSesiCal();
                    Invalidate();
                }
                else if (h.Id == "GRAFIK_2")
                {
                    OyunAyarlari.Grafik = GrafikKalitesi.Yuksek;
                    OyunAyarlari.TikSesiCal();
                    Invalidate();
                }
                else if (h.Id == "SES")
                {
                    OyunAyarlari.SesAcik = !OyunAyarlari.SesAcik;
                    if (OyunAyarlari.SesAcik) OyunAyarlari.TikSesiCal();
                    Invalidate();
                }
                else if (h.Id == "MUZIK")
                {
                    OyunAyarlari.MuzikAcik = !OyunAyarlari.MuzikAcik;
                    OyunAyarlari.TikSesiCal();
                    Invalidate();
                }
                else if (h.Id == "KAYDET")
                {
                    OyunAyarlari.TikSesiCal();
                    Sonuc = EscMenuSonucu.Kaydet;
                    DialogResult = DialogResult.OK;
                    Close();
                }
                else if (h.Id == "YUKLE")
                {
                    OyunAyarlari.TikSesiCal();
                    Sonuc = EscMenuSonucu.Yukle;
                    DialogResult = DialogResult.OK;
                    Close();
                }
                else if (h.Id == "ANAMENU")
                {
                    OyunAyarlari.TikSesiCal();
                    Sonuc = EscMenuSonucu.AnaMenuyeDon;
                    DialogResult = DialogResult.OK;
                    Close();
                }
                return;
            }
        }
    }
}
