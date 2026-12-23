using System;
using System.Collections.Generic;
using System.Drawing;
using EcoGuard.Engine;
using EcoGuard.Models;
using EcoGuard.Models.Yapilar;

namespace EcoGuard.Rendering
{
    /// <summary>
    /// 80x80 izometrik haritayı 16x16 hücrelik 5x5 = 25 chunk'a bölen kirli-bölge (dirty-region) önbellek yöneticisi.
    /// Bina/yol/yıkım/yangın gibi yerel değişikliklerde tüm haritayı baştan çizmek yerine
    /// yalnızca değişen 16x16 chunk'ların ekran dikdörtgenlerini tespit eder.
    /// </summary>
    internal sealed class ChunkSahneOnbellek
    {
        public const int CHUNK_BOYUTU = 16;

        public readonly int ChunkSatirSayisi;
        public readonly int ChunkSutunSayisi;
        private readonly int[,] chunkImzalari;
        private int globalImza;
        private bool ilkYukleme = true;

        public int ToplamChunkSayisi { get { return ChunkSatirSayisi * ChunkSutunSayisi; } }
        public int SonKirliChunkSayisi { get; private set; }

        public ChunkSahneOnbellek()
        {
            ChunkSatirSayisi = (Sabitler.HARITA_SATIR + CHUNK_BOYUTU - 1) / CHUNK_BOYUTU;
            ChunkSutunSayisi = (Sabitler.HARITA_SUTUN + CHUNK_BOYUTU - 1) / CHUNK_BOYUTU;
            chunkImzalari = new int[ChunkSatirSayisi, ChunkSutunSayisi];
        }

        public void Sifirla()
        {
            ilkYukleme = true;
            SonKirliChunkSayisi = ToplamChunkSayisi;
        }

        public int GlobalImzaHesapla(SehirMotoru motor, float kameraAcisi)
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + (int)Math.Round(kameraAcisi * 1000.0);
                hash = hash * 31 + (int)motor.MevcutMevsim;
                hash = hash * 31 + (int)motor.MevcutHava;
                hash = hash * 31 + (int)motor.MevcutGunZamani;
                hash = hash * 31 + (int)OyunAyarlari.Grafik;
                hash = hash * 31 + motor.HaritaTohmu;
                hash = hash * 31 + motor.YukseklikImzasi;
                hash = hash * 31 + (motor.KuzeyDenizMi ? 1 : 0);
                hash = hash * 31 + (motor.GuneyDenizMi ? 2 : 0);
                hash = hash * 31 + (motor.BatiDenizMi ? 4 : 0);
                hash = hash * 31 + (motor.DoguDenizMi ? 8 : 0);
                return hash;
            }
        }

        private int ChunkImzaHesapla(SehirMotoru motor, int chunkR, int chunkC)
        {
            int rBas = chunkR * CHUNK_BOYUTU;
            int cBas = chunkC * CHUNK_BOYUTU;
            int rSon = Math.Min(Sabitler.HARITA_SATIR, rBas + CHUNK_BOYUTU);
            int cSon = Math.Min(Sabitler.HARITA_SUTUN, cBas + CHUNK_BOYUTU);

            unchecked
            {
                int hash = 23;
                for (int r = rBas; r < rSon; r++)
                {
                    for (int c = cBas; c < cSon; c++)
                    {
                        hash = hash * 31 + (int)motor.AraziTipiGetir(r, c);
                        hash = hash * 31 + (int)motor.YolYonuGetir(r, c);
                        hash = hash * 31 + motor.YukseklikGetir(r, c);

                        Yapi b = motor.HaritaHucresiGetir(r, c);
                        if (b != null && b.AnaHucreMi(r, c))
                        {
                            hash = hash * 31 + b.Kod.GetHashCode();
                            hash = hash * 31 + b.Seviye;
                            hash = hash * 31 + b.Dayaniklilik;
                            hash = hash * 31 + (b.InsaatHalindeMi ? 1 : 0);
                            hash = hash * 31 + (b.YanginVarMi ? 2 : 0);
                            if (b is PolisMerkezi || b is ItfaiyeMerkezi)
                            {
                                hash = hash * 31 + (motor.MerkezAraciGarajdaMi(b) ? 4 : 8);
                            }
                        }
                    }
                }
                return hash;
            }
        }

        /// <summary>
        /// Değişen chunk'ları tespit eder. Global ayarlar değiştiyse <paramref name="tamYenileme"/> true döner.
        /// Hiçbir şey değişmediyse boş liste döner.
        /// </summary>
        public List<Point> KirliChunklariBulVeGuncelle(SehirMotoru motor, float kameraAcisi, out bool tamYenileme)
        {
            List<Point> kirli = new List<Point>();
            int yeniGlobal = GlobalImzaHesapla(motor, kameraAcisi);

            if (ilkYukleme || yeniGlobal != globalImza)
            {
                globalImza = yeniGlobal;
                ilkYukleme = false;
                tamYenileme = true;
                for (int cr = 0; cr < ChunkSatirSayisi; cr++)
                {
                    for (int cc = 0; cc < ChunkSutunSayisi; cc++)
                    {
                        chunkImzalari[cr, cc] = ChunkImzaHesapla(motor, cr, cc);
                    }
                }
                SonKirliChunkSayisi = ToplamChunkSayisi;
                return kirli;
            }

            tamYenileme = false;
            for (int cr = 0; cr < ChunkSatirSayisi; cr++)
            {
                for (int cc = 0; cc < ChunkSutunSayisi; cc++)
                {
                    int yeniImza = ChunkImzaHesapla(motor, cr, cc);
                    if (yeniImza != chunkImzalari[cr, cc])
                    {
                        chunkImzalari[cr, cc] = yeniImza;
                        kirli.Add(new Point(cr, cc));
                    }
                }
            }

            SonKirliChunkSayisi = kirli.Count;
            return kirli;
        }

        /// <summary>
        /// Verilen bir chunk'ın 16x16 taban hücresinin ekran üzerindeki sınırlayıcı dikdörtgenini hesaplar.
        /// </summary>
        public Rectangle ChunkEkranAlaniHesapla(int chunkR, int chunkC, float kokX, float kokY, float zoom,
            Func<float, float, float, float, float, PointF> izometrikNokta, int maxYukseklikPx)
        {
            int r0 = chunkR * CHUNK_BOYUTU;
            int c0 = chunkC * CHUNK_BOYUTU;
            int r1 = Math.Min(Sabitler.HARITA_SATIR, r0 + CHUNK_BOYUTU);
            int c1 = Math.Min(Sabitler.HARITA_SUTUN, c0 + CHUNK_BOYUTU);

            PointF p00 = izometrikNokta(r0, c0, 0f, kokX, kokY);
            PointF p01 = izometrikNokta(r0, c1, 0f, kokX, kokY);
            PointF p10 = izometrikNokta(r1, c0, 0f, kokX, kokY);
            PointF p11 = izometrikNokta(r1, c1, 0f, kokX, kokY);

            float minX = Math.Min(Math.Min(p00.X, p01.X), Math.Min(p10.X, p11.X));
            float maxX = Math.Max(Math.Max(p00.X, p01.X), Math.Max(p10.X, p11.X));
            float minY = Math.Min(Math.Min(p00.Y, p01.Y), Math.Min(p10.Y, p11.Y));
            float maxY = Math.Max(Math.Max(p00.Y, p01.Y), Math.Max(p10.Y, p11.Y));

            float padX = Math.Max(28f, 44f * zoom);
            float padUst = Math.Max(48f, (maxYukseklikPx + 36f) * zoom);
            float padAlt = Math.Max(24f, 32f * zoom);

            int x = (int)Math.Floor(minX - padX);
            int y = (int)Math.Floor(minY - padUst);
            int w = (int)Math.Ceiling((maxX - minX) + padX * 2f);
            int h = (int)Math.Ceiling((maxY - minY) + padUst + padAlt);
            return new Rectangle(x, y, Math.Max(1, w), Math.Max(1, h));
        }
    }
}
