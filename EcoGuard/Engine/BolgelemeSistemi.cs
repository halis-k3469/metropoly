using System;
using System.Collections.Generic;
using System.Drawing;
using EcoGuard.Models;
using EcoGuard.Models.Yapilar;

namespace EcoGuard.Engine
{
    /// <summary>
    /// TheoTown tarzı R/C/I (Konut / Ticaret / Sanayi) bölgeleme, talep barları ve
    /// boş bölge parsellerinde yola/talebe bağlı otomatik bina oluşumu sistemi.
    /// </summary>
    public sealed class BolgelemeSistemi
    {
        private readonly BolgeTipi[,] bolgeHaritasi;
        private readonly Random rnd = new Random();

        public int KonutTalep { get; private set; }   // -100..+100
        public int TicaretTalep { get; private set; } // -100..+100
        public int SanayiTalep { get; private set; }  // -100..+100

        public BolgelemeSistemi()
        {
            bolgeHaritasi = new BolgeTipi[Sabitler.HARITA_SATIR, Sabitler.HARITA_SUTUN];
            KonutTalep = 45;
            TicaretTalep = 20;
            SanayiTalep = 30;
        }

        public BolgeTipi BolgeGetir(int r, int c)
        {
            if (r < 0 || r >= Sabitler.HARITA_SATIR || c < 0 || c >= Sabitler.HARITA_SUTUN)
                return BolgeTipi.Yok;
            return bolgeHaritasi[r, c];
        }

        public bool BolgeAyarla(SehirMotoru motor, int r, int c, BolgeTipi tip)
        {
            if (r < 0 || r >= Sabitler.HARITA_SATIR || c < 0 || c >= Sabitler.HARITA_SUTUN)
                return false;

            if (tip == BolgeTipi.Yok)
            {
                if (bolgeHaritasi[r, c] == BolgeTipi.Yok) return false;
                bolgeHaritasi[r, c] = BolgeTipi.Yok;
                return true;
            }

            if (motor.YolVarMi(r, c) || motor.HaritaHucresiGetir(r, c) != null || motor.DagVarMi(r, c))
                return false;

            bolgeHaritasi[r, c] = tip;
            return true;
        }

        public static string BolgeAdi(BolgeTipi tip)
        {
            switch (tip)
            {
                case BolgeTipi.Konut: return "Konut (R)";
                case BolgeTipi.Ticaret: return "Ticaret (C)";
                case BolgeTipi.Sanayi: return "Sanayi (I)";
                default: return "Bölge Yok";
            }
        }

        public static Color BolgeRengi(BolgeTipi tip, int alfa)
        {
            switch (tip)
            {
                case BolgeTipi.Konut: return Color.FromArgb(alfa, 34, 197, 94);
                case BolgeTipi.Ticaret: return Color.FromArgb(alfa, 59, 130, 246);
                case BolgeTipi.Sanayi: return Color.FromArgb(alfa, 245, 158, 11);
                default: return Color.Transparent;
            }
        }

        public void TalepleriHesapla(SehirMotoru motor)
        {
            List<Yapi> yapilar = motor.TumYapilariGetir();
            int konut = 0, ticaret = 0, sanayi = 0;

            foreach (Yapi y in yapilar)
            {
                if (y.Kategori == BinaKategorisi.Konut) konut++;
                else if (y.Kategori == BinaKategorisi.Hizmet) ticaret++;
                else if (y.Kategori == BinaKategorisi.Sanayi) sanayi++;
            }

            int mutlulukBonus = (int)((motor.Mutluluk - 50.0) * 0.6);
            int altyapiCeza = (motor.EnerjiDengesi < 0 ? 18 : 0) + (motor.SuDengesi < 0 ? 18 : 0);

            KonutTalep = Sinirla(50 + (sanayi + ticaret) * 14 - konut * 7 + mutlulukBonus - altyapiCeza);
            TicaretTalep = Sinirla(25 + konut * 10 - ticaret * 12 + mutlulukBonus / 2 - altyapiCeza / 2);
            SanayiTalep = Sinirla(35 + konut * 8 - sanayi * 14 - (motor.KarbonAyakIzi > 70 ? 25 : 0));
        }

        /// <summary>
        /// Günlük simülasyon turunda çağrılır: talep pozitifse ve yol kenarında boş bölge varsa
        /// otomatik olarak yeni bina inşa etmeye başlar.
        /// </summary>
        public int GelisimTuruCalistir(SehirMotoru motor)
        {
            TalepleriHesapla(motor);
            int insaEdilen = 0;
            int maxTurInsa = 2;
            int n = Sabitler.HARITA_SATIR;

            List<Point> adaylar = new List<Point>();
            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    BolgeTipi tip = bolgeHaritasi[r, c];
                    if (tip == BolgeTipi.Yok) continue;
                    if (motor.HaritaHucresiGetir(r, c) != null || motor.YolVarMi(r, c) || motor.DagVarMi(r, c)) continue;
                    if (!YolKomsusuVarMi(motor, r, c)) continue;
                    adaylar.Add(new Point(r, c));
                }
            }

            // Rastgele sırala ki aynı köşeden başlamasın
            for (int i = adaylar.Count - 1; i > 0; i--)
            {
                int j = rnd.Next(i + 1);
                Point tmp = adaylar[i];
                adaylar[i] = adaylar[j];
                adaylar[j] = tmp;
            }

            foreach (Point pt in adaylar)
            {
                if (insaEdilen >= maxTurInsa) break;
                int r = pt.X;
                int c = pt.Y;
                BolgeTipi tip = bolgeHaritasi[r, c];

                Yapi yeni = null;
                if (tip == BolgeTipi.Konut && KonutTalep > 5)
                {
                    if (KonutTalep >= 55 && motor.AlanInsaIcinUygunMu(r, c, 2, 1))
                        yeni = new EkoApartman(r, c);
                    else if (motor.AlanInsaIcinUygunMu(r, c, 1, 1))
                        yeni = new MustakilEv(r, c);
                }
                else if (tip == BolgeTipi.Ticaret && TicaretTalep > 5)
                {
                    if (motor.AlanInsaIcinUygunMu(r, c, 2, 2))
                        yeni = new GeriDonusumMerkezi(r, c);
                }
                else if (tip == BolgeTipi.Sanayi && SanayiTalep > 5)
                {
                    if (motor.AlanInsaIcinUygunMu(r, c, 3, 3))
                        yeni = new SanayiTesisi(r, c);
                }

                if (yeni != null && motor.Butce >= yeni.InsaMaliyeti * 1.1)
                {
                    motor.YapiInsaEt(yeni, false);
                    insaEdilen++;
                }
            }

            return insaEdilen;
        }

        private static bool YolKomsusuVarMi(SehirMotoru motor, int r, int c)
        {
            int[] dr = { -1, 1, 0, 0 };
            int[] dc = { 0, 0, -1, 1 };
            for (int i = 0; i < 4; i++)
            {
                if (motor.YolVarMi(r + dr[i], c + dc[i])) return true;
            }
            return false;
        }

        private static int Sinirla(int val)
        {
            if (val < -100) return -100;
            if (val > 100) return 100;
            return val;
        }
    }
}
