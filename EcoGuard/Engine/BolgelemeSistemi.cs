using System;
using System.Collections.Generic;
using System.Drawing;
using EcoGuard.Models;
using EcoGuard.Models.Yapilar;

namespace EcoGuard.Engine
{
    /// <summary>
    /// Harita üzerinde dikdörtgen olarak tanımlanmış R/C/I bölge parselini temsil eder.
    /// </summary>
    public sealed class BolgeParseli
    {
        public int Id { get; set; }
        public BolgeTipi Tip { get; set; }
        public int Satir { get; set; }
        public int Sutun { get; set; }
        public int Yukseklik { get; set; }
        public int Genislik { get; set; }
        public bool GelistiMi { get; set; }

        public BolgeParseli()
        {
        }

        public BolgeParseli(int id, BolgeTipi tip, int satir, int sutun, int yukseklik, int genislik, bool gelistiMi = false)
        {
            Id = id;
            Tip = tip;
            Satir = satir;
            Sutun = sutun;
            Yukseklik = yukseklik;
            Genislik = genislik;
            GelistiMi = gelistiMi;
        }
    }

    /// <summary>
    /// TheoTown tarzı R/C/I (Konut / Ticaret / Sanayi) bölgeleme, talep barları ve
    /// boş bölge parsellerinde yola/talebe bağlı otomatik bina oluşumu sistemi.
    /// </summary>
    public sealed class BolgelemeSistemi
    {
        private readonly BolgeTipi[,] bolgeHaritasi;
        private readonly List<BolgeParseli> parseller = new List<BolgeParseli>();
        private readonly Random rnd = new Random();
        private int sonrakiParselId = 1;

        public IReadOnlyList<BolgeParseli> Parseller => parseller;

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

        /// <summary>
        /// Merkez koordinat ve boyutlara göre dikdörtgen bir bölge parseli oluşturur.
        /// Tip == BolgeTipi.Yok ise o alandaki bölge işaretlerini ve çakışan parselleri temizler.
        /// </summary>
        public BolgeParseli ParselOlustur(SehirMotoru motor, int merkezR, int merkezC, int yukseklik, int genislik, BolgeTipi tip)
        {
            if (yukseklik < 1) yukseklik = 1;
            if (genislik < 1) genislik = 1;

            int basSatir = merkezR - yukseklik / 2;
            int basSutun = merkezC - genislik / 2;

            int r0 = Math.Max(0, basSatir);
            int c0 = Math.Max(0, basSutun);
            int r1 = Math.Min(Sabitler.HARITA_SATIR - 1, basSatir + yukseklik - 1);
            int c1 = Math.Min(Sabitler.HARITA_SUTUN - 1, basSutun + genislik - 1);

            if (r0 > r1 || c0 > c1)
                return null;

            int gercekYukseklik = r1 - r0 + 1;
            int gercekGenislik = c1 - c0 + 1;

            if (tip == BolgeTipi.Yok)
            {
                for (int r = r0; r <= r1; r++)
                {
                    for (int c = c0; c <= c1; c++)
                    {
                        bolgeHaritasi[r, c] = BolgeTipi.Yok;
                    }
                }

                parseller.RemoveAll(p => ParselCakisiyorMu(p, r0, c0, gercekYukseklik, gercekGenislik));
                return null;
            }

            int isaretlenenHucre = 0;
            for (int r = r0; r <= r1; r++)
            {
                for (int c = c0; c <= c1; c++)
                {
                    if (motor.YolVarMi(r, c) || motor.HaritaHucresiGetir(r, c) != null || motor.DagVarMi(r, c))
                        continue;

                    bolgeHaritasi[r, c] = tip;
                    isaretlenenHucre++;
                }
            }

            if (isaretlenenHucre == 0)
                return null;

            // Yeni parselin kapladığı alanla çakışan eski parsel kayıtlarını temizle
            parseller.RemoveAll(p => ParselCakisiyorMu(p, r0, c0, gercekYukseklik, gercekGenislik));

            BolgeParseli yeniParsel = new BolgeParseli(sonrakiParselId++, tip, r0, c0, gercekYukseklik, gercekGenislik, false);
            parseller.Add(yeniParsel);
            return yeniParsel;
        }

        /// <summary>
        /// Başlangıç ve bitiş hücreleri (örneğin sağ tık sürükle-bırak) arasındaki
        /// dikdörtgen alanı parsel olarak işaretler. Sürükleme yönü önemli değildir.
        /// </summary>
        public BolgeParseli ParselOlusturAralik(SehirMotoru motor, int basR, int basC, int bitR, int bitC, BolgeTipi tip)
        {
            int r0 = Math.Max(0, Math.Min(basR, bitR));
            int r1 = Math.Min(Sabitler.HARITA_SATIR - 1, Math.Max(basR, bitR));
            int c0 = Math.Max(0, Math.Min(basC, bitC));
            int c1 = Math.Min(Sabitler.HARITA_SUTUN - 1, Math.Max(basC, bitC));

            if (r0 > r1 || c0 > c1)
                return null;

            int gercekYukseklik = r1 - r0 + 1;
            int gercekGenislik = c1 - c0 + 1;

            if (tip == BolgeTipi.Yok)
            {
                for (int r = r0; r <= r1; r++)
                {
                    for (int c = c0; c <= c1; c++)
                    {
                        bolgeHaritasi[r, c] = BolgeTipi.Yok;
                    }
                }

                parseller.RemoveAll(p => ParselCakisiyorMu(p, r0, c0, gercekYukseklik, gercekGenislik));
                return null;
            }

            int isaretlenenHucre = 0;
            for (int r = r0; r <= r1; r++)
            {
                for (int c = c0; c <= c1; c++)
                {
                    if (motor.YolVarMi(r, c) || motor.HaritaHucresiGetir(r, c) != null || motor.DagVarMi(r, c))
                        continue;

                    bolgeHaritasi[r, c] = tip;
                    isaretlenenHucre++;
                }
            }

            if (isaretlenenHucre == 0)
                return null;

            parseller.RemoveAll(p => ParselCakisiyorMu(p, r0, c0, gercekYukseklik, gercekGenislik));

            BolgeParseli yeniParsel = new BolgeParseli(sonrakiParselId++, tip, r0, c0, gercekYukseklik, gercekGenislik, false);
            parseller.Add(yeniParsel);
            return yeniParsel;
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
        /// Günlük simülasyon turunda çağrılır: talep pozitifse ve yol kenarında boş bölge/parsel varsa
        /// önce kayıtlı parsellerin içine uyumlu blok binalar, gerekirse tekil bölge hücrelerine
        /// yeni bina inşa etmeye başlar.
        /// </summary>
        public int GelisimTuruCalistir(SehirMotoru motor)
        {
            TalepleriHesapla(motor);
            int insaEdilen = 0;
            int maxTurInsa = 2;

            // 1. Önce tanımlı parseller üzerinde yol kenarı gelişimi uygula
            List<int> parselIndeksleri = new List<int>();
            for (int i = 0; i < parseller.Count; i++)
            {
                if (!parseller[i].GelistiMi)
                    parselIndeksleri.Add(i);
            }

            // Rastgele sıra ile değerlendir ki hep aynı parselden başlamasın
            for (int i = parselIndeksleri.Count - 1; i > 0; i--)
            {
                int j = rnd.Next(i + 1);
                int tmp = parselIndeksleri[i];
                parselIndeksleri[i] = parselIndeksleri[j];
                parselIndeksleri[j] = tmp;
            }

            foreach (int idx in parselIndeksleri)
            {
                if (insaEdilen >= maxTurInsa) break;
                BolgeParseli parsel = parseller[idx];

                if (!ParselYolKomsusuVarMi(motor, parsel))
                    continue;

                if (!ParselBosHucreVarMi(motor, parsel))
                {
                    parsel.GelistiMi = true;
                    continue;
                }

                Yapi blokYapi = ParselIcinBlokBinaSec(motor, parsel);
                if (blokYapi != null && motor.Butce >= blokYapi.InsaMaliyeti * 1.1)
                {
                    motor.YapiInsaEt(blokYapi, false);
                    parsel.GelistiMi = !ParselBosHucreVarMi(motor, parsel);
                    insaEdilen++;
                }
            }

            if (insaEdilen >= maxTurInsa)
                return insaEdilen;

            // 2. Geriye uyumluluk: tekil bölge hücreleri için mevcut mantık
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
                        yeni = new IsMerkezi(r, c);
                    else if (motor.AlanInsaIcinUygunMu(r, c, 1, 1))
                        yeni = new Ticarethane(r, c);
                }
                else if (tip == BolgeTipi.Sanayi && SanayiTalep > 5)
                {
                    if (motor.AlanInsaIcinUygunMu(r, c, 3, 3))
                        yeni = new SanayiTesisi(r, c);
                    else if (motor.AlanInsaIcinUygunMu(r, c, 2, 2))
                        yeni = new SanayiAtolyesi(r, c);
                }

                if (yeni != null && motor.Butce >= yeni.InsaMaliyeti * 1.1)
                {
                    yeni.BoyutVeMaliyetAyarla(yeni.BoyutSatir, yeni.BoyutSutun);
                    motor.YapiInsaEt(yeni, false);
                    insaEdilen++;
                }
            }

            return insaEdilen;
        }

        private Yapi ParselIcinBlokBinaSec(SehirMotoru motor, BolgeParseli parsel)
        {
            int pR = parsel.Satir;
            int pC = parsel.Sutun;
            int pH = Math.Max(1, Math.Min(8, parsel.Yukseklik));
            int pW = Math.Max(1, Math.Min(8, parsel.Genislik));
            int alan = pH * pW;

            // TheoTown tarzı: Sabit 1x1 / 2x1 / 3x3 zorlaması yerine önce tüm parsel boşsa
            // doğrudan parselin kendi boyutlarına tam oturan dinamik bina oluştur!
            if (ParselIciAlanUygunMu(motor, parsel, pR, pC, pH, pW))
            {
                Yapi dinamik = null;
                if (parsel.Tip == BolgeTipi.Konut && KonutTalep > 5)
                {
                    if (alan >= 7) dinamik = new Gokdelen(pR, pC);
                    else if (alan >= 3) dinamik = new EkoApartman(pR, pC);
                    else dinamik = new MustakilEv(pR, pC);
                }
                else if (parsel.Tip == BolgeTipi.Ticaret && TicaretTalep > 5)
                {
                    if (alan >= 4) dinamik = new IsMerkezi(pR, pC);
                    else dinamik = new Ticarethane(pR, pC);
                }
                else if (parsel.Tip == BolgeTipi.Sanayi && SanayiTalep > 5)
                {
                    if (alan >= 6) dinamik = new SanayiTesisi(pR, pC);
                    else dinamik = new SanayiAtolyesi(pR, pC);
                }

                if (dinamik != null)
                {
                    dinamik.BoyutVeMaliyetAyarla(pH, pW);
                    return dinamik;
                }
            }

            // Parselin bir kısmı doluysa kalan uygun hücrelere uyumlu yapı yerleştir
            int rSon = Math.Min(Sabitler.HARITA_SATIR - 1, pR + pH - 1);
            int cSon = Math.Min(Sabitler.HARITA_SUTUN - 1, pC + pW - 1);

            for (int r = pR; r <= rSon; r++)
            {
                for (int c = pC; c <= cSon; c++)
                {
                    if (bolgeHaritasi[r, c] != parsel.Tip) continue;
                    if (!ParselIciAlanUygunMu(motor, parsel, r, c, 1, 1)) continue;

                    Yapi alt = null;
                    if (parsel.Tip == BolgeTipi.Konut && KonutTalep > 5) alt = new MustakilEv(r, c);
                    else if (parsel.Tip == BolgeTipi.Ticaret && TicaretTalep > 5) alt = new Ticarethane(r, c);
                    else if (parsel.Tip == BolgeTipi.Sanayi && SanayiTalep > 5) alt = new SanayiAtolyesi(r, c);

                    if (alt != null)
                    {
                        alt.BoyutVeMaliyetAyarla(1, 1);
                        return alt;
                    }
                }
            }

            return null;
        }

        private bool ParselIciAlanUygunMu(SehirMotoru motor, BolgeParseli parsel, int r, int c, int yukseklik, int genislik)
        {
            if (r + yukseklik > parsel.Satir + parsel.Yukseklik ||
                c + genislik > parsel.Sutun + parsel.Genislik)
            {
                return false;
            }

            if (!motor.AlanInsaIcinUygunMu(r, c, yukseklik, genislik))
                return false;

            for (int rr = r; rr < r + yukseklik; rr++)
            {
                for (int cc = c; cc < c + genislik; cc++)
                {
                    if (bolgeHaritasi[rr, cc] != parsel.Tip)
                        return false;
                }
            }

            return true;
        }

        private bool ParselBosHucreVarMi(SehirMotoru motor, BolgeParseli parsel)
        {
            int rSon = Math.Min(Sabitler.HARITA_SATIR - 1, parsel.Satir + parsel.Yukseklik - 1);
            int cSon = Math.Min(Sabitler.HARITA_SUTUN - 1, parsel.Sutun + parsel.Genislik - 1);

            for (int r = parsel.Satir; r <= rSon; r++)
            {
                for (int c = parsel.Sutun; c <= cSon; c++)
                {
                    if (bolgeHaritasi[r, c] == parsel.Tip &&
                        motor.HaritaHucresiGetir(r, c) == null &&
                        !motor.YolVarMi(r, c) &&
                        !motor.DagVarMi(r, c))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool ParselYolKomsusuVarMi(SehirMotoru motor, BolgeParseli parsel)
        {
            int rSon = Math.Min(Sabitler.HARITA_SATIR - 1, parsel.Satir + parsel.Yukseklik - 1);
            int cSon = Math.Min(Sabitler.HARITA_SUTUN - 1, parsel.Sutun + parsel.Genislik - 1);

            for (int r = parsel.Satir; r <= rSon; r++)
            {
                for (int c = parsel.Sutun; c <= cSon; c++)
                {
                    if (YolKomsusuVarMi(motor, r, c))
                        return true;
                }
            }

            return false;
        }

        private static bool ParselCakisiyorMu(BolgeParseli p, int r0, int c0, int yukseklik, int genislik)
        {
            int pR1 = p.Satir + p.Yukseklik - 1;
            int pC1 = p.Sutun + p.Genislik - 1;
            int r1 = r0 + yukseklik - 1;
            int c1 = c0 + genislik - 1;

            return !(pR1 < r0 || p.Satir > r1 || pC1 < c0 || p.Sutun > c1);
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
