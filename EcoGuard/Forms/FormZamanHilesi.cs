using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using EcoGuard.Engine;
using EcoGuard.Models;

namespace EcoGuard.Forms
{
    /// <summary>
    /// Yalnızca yerel geliştirici ortamında erişilebilen koyu cam temalı zaman atlama aracı.
    /// Kısayol: Ctrl+Shift+T (arayüzde herkese açık bir buton yoktur).
    /// </summary>
    public class FormZamanHilesi : Form
    {
        private class HitKapsul
        {
            public string Id;
            public string Etiket;
            public Rectangle Alan;
            public Color Vurgu;
        }

        private static readonly string[] AyAdlari = new string[]
        {
            "Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran",
            "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık"
        };

        private readonly SehirMotoru motor;
        private readonly List<HitKapsul> kapsuller = new List<HitKapsul>();
        private Rectangle rectKapat;
        private Rectangle rectIptal;
        private Rectangle rectUygula;
        private string hoverId;
        private Form karartmaFormu;

        private NumericUpDown nudGun;
        private ComboBox cmbAy;
        private NumericUpDown nudYil;
        private NumericUpDown nudSaat;
        private NumericUpDown nudDakika;
        private bool tarihGuncelleniyor;

        private bool ozelHavaKullan;
        private HavaDurumu seciliHava = HavaDurumu.Gunesli;

        public DateTime HedefTarih { get; private set; }
        public int HedefSaat { get; private set; }
        public int HedefDakika { get; private set; }
        public bool OzelHavaKullan { get { return ozelHavaKullan; } }
        public HavaDurumu SeciliHava { get { return seciliHava; } }

        private bool surukleniyor;
        private Point suruklemeBaslangic;

        /// <summary>
        /// Yalnızca yerel geliştirici kullanıcısında veya %LOCALAPPDATA%\EcoGuard\dev.key dosyası varsa true döner.
        /// </summary>
        public static bool YetkiliMi()
        {
            try
            {
                if (string.Equals(Environment.UserName, "Harun", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                string devKeyYolu = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "EcoGuard",
                    "dev.key");
                return File.Exists(devKeyYolu);
            }
            catch
            {
                return false;
            }
        }

        public FormZamanHilesi(SehirMotoru motor)
        {
            this.motor = motor;
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterParent;
            this.ShowInTaskbar = false;
            this.KeyPreview = true;
            this.BackColor = Color.FromArgb(14, 24, 34);
            this.ClientSize = new Size(492, 474);
            this.DoubleBuffered = true;
            this.SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.UserPaint |
                ControlStyles.ResizeRedraw, true);

            using (GraphicsPath rgn = YuvarlakYol(new Rectangle(0, 0, ClientSize.Width, ClientSize.Height), 18))
            {
                this.Region = new Region(rgn);
            }

            rectKapat = new Rectangle(ClientSize.Width - 48, 16, 30, 30);
            rectUygula = new Rectangle(ClientSize.Width - 24 - 144, ClientSize.Height - 54, 144, 38);
            rectIptal = new Rectangle(rectUygula.X - 10 - 104, ClientSize.Height - 54, 104, 38);

            KapsulleriHazirla();
            GirisKontrolleriniOlustur();
            DegerleriYukle(motor.TakvimTarihi, motor.Saat, motor.Dakika);

            this.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape)
                {
                    DialogResult = DialogResult.Cancel;
                    Close();
                }
                else if (e.KeyCode == Keys.Enter)
                {
                    UygulaVeKapat();
                }
            };
        }

        private void KapsulleriHazirla()
        {
            kapsuller.Clear();
            int pad = 24;
            int toplamW = ClientSize.Width - pad * 2; // 444

            // 1) Hızlı Mevsim Geçişleri
            int mevY = 132;
            int mevGap = 8;
            int mevW = (toplamW - mevGap * 3) / 4;
            kapsuller.Add(new HitKapsul { Id = "PRESET_KIS", Etiket = "Kış · Kar", Alan = new Rectangle(pad, mevY, mevW, 34), Vurgu = Color.FromArgb(147, 197, 253) });
            kapsuller.Add(new HitKapsul { Id = "PRESET_BAHAR", Etiket = "Bahar · Yağmur", Alan = new Rectangle(pad + (mevW + mevGap), mevY, mevW, 34), Vurgu = Color.FromArgb(74, 222, 128) });
            kapsuller.Add(new HitKapsul { Id = "PRESET_YAZ", Etiket = "Yaz · Güneş", Alan = new Rectangle(pad + (mevW + mevGap) * 2, mevY, mevW, 34), Vurgu = Color.FromArgb(250, 204, 21) });
            kapsuller.Add(new HitKapsul { Id = "PRESET_SONBAHAR", Etiket = "Sonbahar · Sis", Alan = new Rectangle(pad + (mevW + mevGap) * 3, mevY, mevW, 34), Vurgu = Color.FromArgb(251, 146, 60) });

            // 2) Hızlı Kaydırma Butonları (+1 Gün, +7 Gün, +1 Ay, Gündüz, Akşam, Gece)
            int hizY = 266;
            int hizGap = 6;
            int hizW = (toplamW - hizGap * 5) / 6;
            string[] hizId = new string[] { "SHIFT_1G", "SHIFT_7G", "SHIFT_1A", "TIME_GUN", "TIME_AKS", "TIME_GEC" };
            string[] hizAd = new string[] { "+1 Gün", "+7 Gün", "+1 Ay", "Gündüz", "Akşam", "Gece" };
            for (int i = 0; i < 6; i++)
            {
                kapsuller.Add(new HitKapsul
                {
                    Id = hizId[i],
                    Etiket = hizAd[i],
                    Alan = new Rectangle(pad + i * (hizW + hizGap), hizY, hizW, 30),
                    Vurgu = (i < 3) ? Color.FromArgb(94, 234, 212) : Color.FromArgb(253, 224, 71)
                });
            }

            // 3) Hava Durumu Seçimi (2 satır)
            int havaY1 = 336;
            int havaGap = 7;
            int havaW1 = (toplamW - havaGap * 3) / 4;
            kapsuller.Add(new HitKapsul { Id = "HAVA_OTO", Etiket = "Otomatik", Alan = new Rectangle(pad, havaY1, havaW1, 30), Vurgu = Color.FromArgb(94, 234, 212) });
            kapsuller.Add(new HitKapsul { Id = "HAVA_GUNES", Etiket = "Güneşli", Alan = new Rectangle(pad + (havaW1 + havaGap), havaY1, havaW1, 30), Vurgu = Color.FromArgb(250, 204, 21) });
            kapsuller.Add(new HitKapsul { Id = "HAVA_RUZGAR", Etiket = "Rüzgarlı", Alan = new Rectangle(pad + (havaW1 + havaGap) * 2, havaY1, havaW1, 30), Vurgu = Color.FromArgb(125, 211, 252) });
            kapsuller.Add(new HitKapsul { Id = "HAVA_YAGMUR", Etiket = "Yağmurlu", Alan = new Rectangle(pad + (havaW1 + havaGap) * 3, havaY1, havaW1, 30), Vurgu = Color.FromArgb(56, 189, 248) });

            int havaY2 = 373;
            int havaW2 = (toplamW - havaGap * 2) / 3;
            kapsuller.Add(new HitKapsul { Id = "HAVA_SIS", Etiket = "Sisli", Alan = new Rectangle(pad, havaY2, havaW2, 30), Vurgu = Color.FromArgb(203, 213, 225) });
            kapsuller.Add(new HitKapsul { Id = "HAVA_FIRTINA", Etiket = "Fırtınalı", Alan = new Rectangle(pad + (havaW2 + havaGap), havaY2, havaW2, 30), Vurgu = Color.FromArgb(167, 139, 250) });
            kapsuller.Add(new HitKapsul { Id = "HAVA_KAR", Etiket = "Karlı", Alan = new Rectangle(pad + (havaW2 + havaGap) * 2, havaY2, havaW2, 30), Vurgu = Color.FromArgb(224, 242, 254) });
        }

        private void GirisKontrolleriniOlustur()
        {
            Color kutuArka = Color.FromArgb(20, 34, 46);
            Color kutuYazi = Color.FromArgb(241, 245, 249);
            Font f = new Font("Segoe UI", 10F, FontStyle.Bold);

            int y = 218;

            nudGun = new NumericUpDown();
            nudGun.Minimum = 1;
            nudGun.Maximum = 31;
            nudGun.BackColor = kutuArka;
            nudGun.ForeColor = kutuYazi;
            nudGun.BorderStyle = BorderStyle.FixedSingle;
            nudGun.Font = f;
            nudGun.TextAlign = HorizontalAlignment.Center;
            nudGun.SetBounds(24, y, 64, 28);
            nudGun.ValueChanged += (s, e) => TarihSiniriniKoru();

            cmbAy = new ComboBox();
            cmbAy.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbAy.FlatStyle = FlatStyle.Flat;
            cmbAy.BackColor = kutuArka;
            cmbAy.ForeColor = kutuYazi;
            cmbAy.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            cmbAy.Items.AddRange(AyAdlari);
            cmbAy.SetBounds(98, y, 118, 28);
            cmbAy.SelectedIndexChanged += (s, e) => TarihSiniriniKoru();

            nudYil = new NumericUpDown();
            nudYil.Minimum = 2020;
            nudYil.Maximum = 2099;
            nudYil.BackColor = kutuArka;
            nudYil.ForeColor = kutuYazi;
            nudYil.BorderStyle = BorderStyle.FixedSingle;
            nudYil.Font = f;
            nudYil.TextAlign = HorizontalAlignment.Center;
            nudYil.SetBounds(226, y, 82, 28);
            nudYil.ValueChanged += (s, e) => TarihSiniriniKoru();

            nudSaat = new NumericUpDown();
            nudSaat.Minimum = 0;
            nudSaat.Maximum = 23;
            nudSaat.BackColor = kutuArka;
            nudSaat.ForeColor = kutuYazi;
            nudSaat.BorderStyle = BorderStyle.FixedSingle;
            nudSaat.Font = f;
            nudSaat.TextAlign = HorizontalAlignment.Center;
            nudSaat.SetBounds(328, y, 64, 28);

            nudDakika = new NumericUpDown();
            nudDakika.Minimum = 0;
            nudDakika.Maximum = 59;
            nudDakika.BackColor = kutuArka;
            nudDakika.ForeColor = kutuYazi;
            nudDakika.BorderStyle = BorderStyle.FixedSingle;
            nudDakika.Font = f;
            nudDakika.TextAlign = HorizontalAlignment.Center;
            nudDakika.SetBounds(404, y, 64, 28);

            Controls.Add(nudGun);
            Controls.Add(cmbAy);
            Controls.Add(nudYil);
            Controls.Add(nudSaat);
            Controls.Add(nudDakika);
        }

        private void TarihSiniriniKoru()
        {
            if (tarihGuncelleniyor) return;
            tarihGuncelleniyor = true;
            try
            {
                int yil = (int)nudYil.Value;
                int ay = Math.Max(1, Math.Min(12, cmbAy.SelectedIndex + 1));
                int maksGun = DateTime.DaysInMonth(yil, ay);
                nudGun.Maximum = maksGun;
                if (nudGun.Value > maksGun) nudGun.Value = maksGun;
            }
            finally
            {
                tarihGuncelleniyor = false;
            }
        }

        private void DegerleriYukle(DateTime tarih, int saat, int dakika)
        {
            tarihGuncelleniyor = true;
            try
            {
                int yil = Math.Max(2020, Math.Min(2099, tarih.Year));
                int ay = Math.Max(1, Math.Min(12, tarih.Month));
                int maksGun = DateTime.DaysInMonth(yil, ay);
                int gun = Math.Max(1, Math.Min(maksGun, tarih.Day));

                nudYil.Value = yil;
                cmbAy.SelectedIndex = ay - 1;
                nudGun.Maximum = maksGun;
                nudGun.Value = gun;
                nudSaat.Value = Math.Max(0, Math.Min(23, saat));
                nudDakika.Value = Math.Max(0, Math.Min(59, dakika));
            }
            finally
            {
                tarihGuncelleniyor = false;
            }
        }

        private DateTime SeciliTarihAl()
        {
            int yil = (int)nudYil.Value;
            int ay = Math.Max(1, Math.Min(12, cmbAy.SelectedIndex + 1));
            int maksGun = DateTime.DaysInMonth(yil, ay);
            int gun = Math.Max(1, Math.Min(maksGun, (int)nudGun.Value));
            return new DateTime(yil, ay, gun);
        }

        private void UygulaVeKapat()
        {
            HedefTarih = SeciliTarihAl();
            HedefSaat = (int)nudSaat.Value;
            HedefDakika = (int)nudDakika.Value;
            DialogResult = DialogResult.OK;
            Close();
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
                    karartmaFormu.Opacity = 0.50;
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

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            Rectangle dis = new Rectangle(0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
            using (LinearGradientBrush arka = new LinearGradientBrush(
                ClientRectangle,
                Color.FromArgb(18, 30, 42),
                Color.FromArgb(10, 18, 26),
                LinearGradientMode.Vertical))
            {
                g.FillRectangle(arka, ClientRectangle);
            }

            // Üst ince vurgu şeridi
            using (LinearGradientBrush serit = new LinearGradientBrush(
                new Rectangle(0, 0, ClientSize.Width, 3),
                Color.FromArgb(45, 212, 191),
                Color.FromArgb(56, 189, 248),
                LinearGradientMode.Horizontal))
            {
                g.FillRectangle(serit, 0, 0, ClientSize.Width, 3);
            }

            // Dış çerçeve
            using (GraphicsPath border = YuvarlakYol(dis, 18))
            using (Pen bp = new Pen(Color.FromArgb(54, 78, 98), 1.4f))
            {
                g.DrawPath(bp, border);
            }

            // Saat ikonu + başlık
            SaatIkonuCiz(g, 38, 33);
            using (Font bf = new Font("Segoe UI", 13F, FontStyle.Bold))
            using (Font af = new Font("Segoe UI", 8.25F, FontStyle.Regular))
            using (SolidBrush ab = new SolidBrush(Color.FromArgb(148, 163, 184)))
            {
                g.DrawString("Zaman Atlama", bf, Brushes.White, 60, 15);
                g.DrawString("Geliştirici Aracı · Yalnızca Yerel Erişim", af, ab, 61, 39);
            }

            // Kapat butonu
            bool kapatHover = (hoverId == "KAPAT");
            YuvarlakDolguVeCerceve(g, rectKapat, 9,
                kapatHover ? Color.FromArgb(127, 29, 29) : Color.FromArgb(24, 38, 52),
                kapatHover ? Color.FromArgb(248, 113, 113) : Color.FromArgb(52, 74, 92),
                1.1f);
            using (Pen xp = new Pen(kapatHover ? Color.White : Color.FromArgb(180, 198, 214), 1.8f))
            {
                int cx = rectKapat.X + rectKapat.Width / 2;
                int cy = rectKapat.Y + rectKapat.Height / 2;
                g.DrawLine(xp, cx - 5, cy - 5, cx + 5, cy + 5);
                g.DrawLine(xp, cx + 5, cy - 5, cx - 5, cy + 5);
            }

            // Mevcut zaman özet kapsülü
            Rectangle ozetRect = new Rectangle(24, 68, ClientSize.Width - 48, 32);
            YuvarlakDolguVeCerceve(g, ozetRect, 10, Color.FromArgb(12, 22, 32), Color.FromArgb(40, 62, 80), 1f);
            string mevcutBilgi = string.Format("Şu an: {0} · {1:00}:{2:00}  |  {3} · {4} · {5}°C",
                motor.TarihMetni, motor.Saat, motor.Dakika, motor.MevcutMevsim, motor.MevcutHava, motor.SicaklikC);
            using (Font of = new Font("Segoe UI", 8.5F, FontStyle.Bold))
            using (SolidBrush ob = new SolidBrush(Color.FromArgb(94, 234, 212)))
            using (StringFormat sfC = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.DrawString(mevcutBilgi, of, ob, ozetRect, sfC);
            }

            // Bölüm başlıkları
            BolumBasligiCiz(g, "HIZLI MEVSİM GEÇİŞİ", 24, 112);
            BolumBasligiCiz(g, "TARİH VE SAAT SEÇİMİ", 24, 180);
            BolumBasligiCiz(g, "HAVA DURUMU", 24, 316);

            // Giriş etiketleri
            using (Font ef = new Font("Segoe UI", 7.75F, FontStyle.Bold))
            using (SolidBrush eb = new SolidBrush(Color.FromArgb(148, 163, 184)))
            {
                g.DrawString("GÜN", ef, eb, 24, 200);
                g.DrawString("AY", ef, eb, 98, 200);
                g.DrawString("YIL", ef, eb, 226, 200);
                g.DrawString("SAAT", ef, eb, 328, 200);
                g.DrawString("DK", ef, eb, 404, 200);
            }
            using (Font sf = new Font("Segoe UI", 12F, FontStyle.Bold))
            using (SolidBrush sb = new SolidBrush(Color.FromArgb(148, 163, 184)))
            {
                g.DrawString(":", sf, sb, 392, 218);
            }

            // Kapsüller
            for (int i = 0; i < kapsuller.Count; i++)
            {
                HitKapsul k = kapsuller[i];
                bool secili = HavaSeciliMi(k.Id);
                bool hover = (hoverId == k.Id);

                Color dolgu = secili
                    ? Color.FromArgb(24, 72, 86)
                    : (hover ? Color.FromArgb(32, 52, 68) : Color.FromArgb(18, 30, 42));
                Color kenar = secili
                    ? k.Vurgu
                    : (hover ? k.Vurgu : Color.FromArgb(46, 68, 86));
                Color yazi = (secili || hover) ? Color.White : Color.FromArgb(203, 213, 225);

                YuvarlakDolguVeCerceve(g, k.Alan, 8, dolgu, kenar, secili ? 1.8f : 1.1f);
                using (Font kf = new Font("Segoe UI", 8F, (secili || k.Id.StartsWith("PRESET_")) ? FontStyle.Bold : FontStyle.Regular))
                using (SolidBrush kb = new SolidBrush(yazi))
                using (StringFormat sfC = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    g.DrawString(k.Etiket, kf, kb, k.Alan, sfC);
                }
            }

            // Alt buton ayraç çizgisi
            using (Pen ap = new Pen(Color.FromArgb(38, 56, 72), 1f))
            {
                g.DrawLine(ap, 24, ClientSize.Height - 70, ClientSize.Width - 24, ClientSize.Height - 70);
            }

            // Vazgeç & Zamana Atla butonları
            bool iptalHover = (hoverId == "IPTAL");
            YuvarlakDolguVeCerceve(g, rectIptal, 10,
                iptalHover ? Color.FromArgb(40, 56, 72) : Color.FromArgb(22, 34, 46),
                iptalHover ? Color.FromArgb(125, 160, 185) : Color.FromArgb(52, 74, 92),
                1.2f);
            using (Font bf = new Font("Segoe UI", 9.5F, FontStyle.Bold))
            using (StringFormat sfC = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.DrawString("Vazgeç", bf, Brushes.White, rectIptal, sfC);

                bool uygulaHover = (hoverId == "UYGULA");
                YuvarlakDolguVeCerceve(g, rectUygula, 10,
                    uygulaHover ? Color.FromArgb(20, 184, 166) : Color.FromArgb(13, 148, 136),
                    uygulaHover ? Color.FromArgb(153, 246, 228) : Color.FromArgb(94, 234, 212),
                    1.4f);
                g.DrawString("Zamana Atla", bf, Brushes.White, rectUygula, sfC);
            }
        }

        private bool HavaSeciliMi(string id)
        {
            if (id == "HAVA_OTO") return !ozelHavaKullan;
            if (!ozelHavaKullan) return false;
            if (id == "HAVA_GUNES") return seciliHava == HavaDurumu.Gunesli;
            if (id == "HAVA_RUZGAR") return seciliHava == HavaDurumu.Ruzgarli;
            if (id == "HAVA_YAGMUR") return seciliHava == HavaDurumu.Yagmurlu;
            if (id == "HAVA_SIS") return seciliHava == HavaDurumu.Sisli;
            if (id == "HAVA_FIRTINA") return seciliHava == HavaDurumu.Firtinali;
            if (id == "HAVA_KAR") return seciliHava == HavaDurumu.Karli;
            return false;
        }

        private void BolumBasligiCiz(Graphics g, string metin, int x, int y)
        {
            using (Font f = new Font("Segoe UI", 7.5F, FontStyle.Bold))
            using (SolidBrush sb = new SolidBrush(Color.FromArgb(125, 160, 185)))
            {
                g.DrawString(metin, f, sb, x, y);
            }
        }

        private void SaatIkonuCiz(Graphics g, int cx, int cy)
        {
            using (SolidBrush daire = new SolidBrush(Color.FromArgb(24, 62, 76)))
            using (Pen cerceve = new Pen(Color.FromArgb(94, 234, 212), 1.8f))
            using (Pen ibre = new Pen(Color.White, 1.8f))
            {
                g.FillEllipse(daire, cx - 14, cy - 14, 28, 28);
                g.DrawEllipse(cerceve, cx - 14, cy - 14, 28, 28);
                g.DrawLine(ibre, cx, cy, cx, cy - 7);
                g.DrawLine(ibre, cx, cy, cx + 6, cy + 2);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (surukleniyor)
            {
                Point fark = new Point(e.X - suruklemeBaslangic.X, e.Y - suruklemeBaslangic.Y);
                Location = new Point(Left + fark.X, Top + fark.Y);
                return;
            }

            string yeni = null;
            if (rectKapat.Contains(e.Location)) yeni = "KAPAT";
            else if (rectIptal.Contains(e.Location)) yeni = "IPTAL";
            else if (rectUygula.Contains(e.Location)) yeni = "UYGULA";
            else
            {
                for (int i = 0; i < kapsuller.Count; i++)
                {
                    if (kapsuller[i].Alan.Contains(e.Location))
                    {
                        yeni = kapsuller[i].Id;
                        break;
                    }
                }
            }

            Cursor = (yeni != null) ? Cursors.Hand : Cursors.Default;
            if (yeni != hoverId)
            {
                hoverId = yeni;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;

            if (rectKapat.Contains(e.Location) || rectIptal.Contains(e.Location))
            {
                DialogResult = DialogResult.Cancel;
                Close();
                return;
            }
            if (rectUygula.Contains(e.Location))
            {
                UygulaVeKapat();
                return;
            }

            for (int i = 0; i < kapsuller.Count; i++)
            {
                if (kapsuller[i].Alan.Contains(e.Location))
                {
                    KapsulTikla(kapsuller[i].Id);
                    return;
                }
            }

            if (e.Y <= 62)
            {
                surukleniyor = true;
                suruklemeBaslangic = e.Location;
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            surukleniyor = false;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (hoverId != null)
            {
                hoverId = null;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        private void KapsulTikla(string id)
        {
            int yil = (int)nudYil.Value;
            switch (id)
            {
                case "PRESET_KIS":
                    DegerleriYukle(new DateTime(yil, 1, 15), 10, 0);
                    ozelHavaKullan = true; seciliHava = HavaDurumu.Karli;
                    break;
                case "PRESET_BAHAR":
                    DegerleriYukle(new DateTime(yil, 4, 15), 14, 0);
                    ozelHavaKullan = true; seciliHava = HavaDurumu.Yagmurlu;
                    break;
                case "PRESET_YAZ":
                    DegerleriYukle(new DateTime(yil, 7, 15), 13, 0);
                    ozelHavaKullan = true; seciliHava = HavaDurumu.Gunesli;
                    break;
                case "PRESET_SONBAHAR":
                    DegerleriYukle(new DateTime(yil, 10, 15), 16, 0);
                    ozelHavaKullan = true; seciliHava = HavaDurumu.Sisli;
                    break;
                case "SHIFT_1G":
                    DegerleriYukle(SeciliTarihAl().AddDays(1), (int)nudSaat.Value, (int)nudDakika.Value);
                    break;
                case "SHIFT_7G":
                    DegerleriYukle(SeciliTarihAl().AddDays(7), (int)nudSaat.Value, (int)nudDakika.Value);
                    break;
                case "SHIFT_1A":
                    DegerleriYukle(SeciliTarihAl().AddMonths(1), (int)nudSaat.Value, (int)nudDakika.Value);
                    break;
                case "TIME_GUN":
                    nudSaat.Value = 12; nudDakika.Value = 0;
                    break;
                case "TIME_AKS":
                    nudSaat.Value = 19; nudDakika.Value = 0;
                    break;
                case "TIME_GEC":
                    nudSaat.Value = 23; nudDakika.Value = 0;
                    break;
                case "HAVA_OTO": ozelHavaKullan = false; break;
                case "HAVA_GUNES": ozelHavaKullan = true; seciliHava = HavaDurumu.Gunesli; break;
                case "HAVA_RUZGAR": ozelHavaKullan = true; seciliHava = HavaDurumu.Ruzgarli; break;
                case "HAVA_YAGMUR": ozelHavaKullan = true; seciliHava = HavaDurumu.Yagmurlu; break;
                case "HAVA_SIS": ozelHavaKullan = true; seciliHava = HavaDurumu.Sisli; break;
                case "HAVA_FIRTINA": ozelHavaKullan = true; seciliHava = HavaDurumu.Firtinali; break;
                case "HAVA_KAR": ozelHavaKullan = true; seciliHava = HavaDurumu.Karli; break;
            }
            Invalidate();
        }

        private void YuvarlakDolguVeCerceve(Graphics g, Rectangle r, int yaricap, Color dolgu, Color kenar, float kalinlik)
        {
            using (GraphicsPath path = YuvarlakYol(r, yaricap))
            using (SolidBrush sb = new SolidBrush(dolgu))
            using (Pen p = new Pen(kenar, kalinlik))
            {
                g.FillPath(sb, path);
                g.DrawPath(p, path);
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
    }
}
