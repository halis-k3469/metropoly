using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using EcoGuard.Models;

namespace EcoGuard.Rendering
{
    /// <summary>
    /// Blender 5.3 ile modellenmiş 15 konut binasını (5 Müstakil Ev, 5 Apartman, 5 Gökdelen)
    /// tek bir gömülü kaynak (BlenderBinalar.bin.gz) üzerinden yükler ve gerçek Z-buffer +
    /// 2x2 süper örnekleme ile izometrik kameranın herhangi bir açısında önbellekli sprite olarak çizer.
    /// </summary>
    public static class BlenderBinaModeli
    {
        public const int KATEGORI_EV = 0;
        public const int KATEGORI_APARTMAN = 1;
        public const int KATEGORI_GOKDELEN = 2;
        public const int VARYASYON_SAYISI = 5;

        // IzometrikSehirRenderer ile birebir uyumlu temel projeksiyon sabitleri
        private const float KARO_YARIM_GEN = 28.0f;
        private const float KARO_YARIM_YUK = 14.0f;
        private const float YUKSEKLIK_PX_PER_KARO = 34.293f; // 28 * sqrt(2) * cos(30°)
        private const float METRE_TO_KARO = 0.5f;             // Blender 2.0m = 1.0 karo

        private const int ACI_BOLUM_SAYISI = 72; // 5° adımlarla keskin 360° dönüş
        private const int MAX_CACHE_SPRITE = 260;

        private struct MalzemeVeri
        {
            public byte R;
            public byte G;
            public byte B;
            public byte Flags; // 1=cam, 2=solar, 4=bitki/yeşillik
        }

        private class BinaMesh
        {
            public int Kategori;
            public int Varyasyon;
            public int BoyutSatir;
            public int BoyutSutun;
            public float[] VertR;
            public float[] VertC;
            public float[] VertZ;
            public ushort[] TriI0;
            public ushort[] TriI1;
            public ushort[] TriI2;
            public byte[] TriMat;
            public MalzemeVeri[] Malzemeler;
            public float MinR, MaxR, MinC, MaxC, MaxZ;
        }

        public class SpriteKaydi
        {
            public Bitmap Resim;
            public float PivotX;
            public float PivotY;
            public float TabanGen;
            public float TabanYuk;
            public float RasterOlcek;
        }

        private static bool yuklendi;
        private static readonly BinaMesh[,] modeller = new BinaMesh[3, VARYASYON_SAYISI];
        private static readonly object cacheKilit = new object();
        private static readonly Dictionary<string, SpriteKaydi> spriteCache = new Dictionary<string, SpriteKaydi>();
        private static readonly Queue<string> cacheSira = new Queue<string>();

        private static void ModelleriYukle()
        {
            if (yuklendi) return;
            lock (cacheKilit)
            {
                if (yuklendi) return;

                Assembly asm = Assembly.GetExecutingAssembly();
                Stream kaynak = asm.GetManifestResourceStream("EcoGuard.Assets.BlenderBinalar.egb");
                if (kaynak == null)
                {
                    yuklendi = true;
                    return;
                }

                using (kaynak)
                using (GZipStream gz = new GZipStream(kaynak, CompressionMode.Decompress))
                using (BinaryReader br = new BinaryReader(gz))
                {
                    byte[] magic = br.ReadBytes(4);
                    if (magic.Length != 4 || magic[0] != 'E' || magic[1] != 'G' || magic[2] != 'B' || magic[3] != 'N')
                    {
                        yuklendi = true;
                        return;
                    }

                    ushort versiyon = br.ReadUInt16();
                    ushort adet = br.ReadUInt16();
                    if (versiyon != 1)
                    {
                        yuklendi = true;
                        return;
                    }

                    for (int m = 0; m < adet; m++)
                    {
                        byte cat = br.ReadByte();
                        byte var = br.ReadByte();
                        byte sr = br.ReadByte();
                        byte sc = br.ReadByte();
                        ushort matCount = br.ReadUInt16();
                        ushort vertCount = br.ReadUInt16();
                        ushort triCount = br.ReadUInt16();

                        MalzemeVeri[] mats = new MalzemeVeri[matCount];
                        for (int i = 0; i < matCount; i++)
                        {
                            mats[i] = new MalzemeVeri
                            {
                                R = br.ReadByte(),
                                G = br.ReadByte(),
                                B = br.ReadByte(),
                                Flags = br.ReadByte()
                            };
                        }

                        float[] vr = new float[vertCount];
                        float[] vc = new float[vertCount];
                        float[] vz = new float[vertCount];
                        float minR = float.MaxValue, maxR = float.MinValue;
                        float minC = float.MaxValue, maxC = float.MinValue;
                        float maxZ = 0f;

                        for (int i = 0; i < vertCount; i++)
                        {
                            float r = br.ReadInt16() * 0.001f * METRE_TO_KARO;
                            float c = br.ReadInt16() * 0.001f * METRE_TO_KARO;
                            float z = br.ReadInt16() * 0.001f * METRE_TO_KARO;
                            vr[i] = r;
                            vc[i] = c;
                            vz[i] = z;
                            if (r < minR) minR = r;
                            if (r > maxR) maxR = r;
                            if (c < minC) minC = c;
                            if (c > maxC) maxC = c;
                            if (z > maxZ) maxZ = z;
                        }

                        ushort[] i0 = new ushort[triCount];
                        ushort[] i1 = new ushort[triCount];
                        ushort[] i2 = new ushort[triCount];
                        byte[] tm = new byte[triCount];
                        for (int i = 0; i < triCount; i++)
                        {
                            i0[i] = br.ReadUInt16();
                            i1[i] = br.ReadUInt16();
                            i2[i] = br.ReadUInt16();
                            tm[i] = br.ReadByte();
                        }

                        if (cat < 3 && var < VARYASYON_SAYISI)
                        {
                            modeller[cat, var] = new BinaMesh
                            {
                                Kategori = cat,
                                Varyasyon = var,
                                BoyutSatir = sr,
                                BoyutSutun = sc,
                                VertR = vr,
                                VertC = vc,
                                VertZ = vz,
                                TriI0 = i0,
                                TriI1 = i1,
                                TriI2 = i2,
                                TriMat = tm,
                                Malzemeler = mats,
                                MinR = minR,
                                MaxR = maxR,
                                MinC = minC,
                                MaxC = maxC,
                                MaxZ = maxZ
                            };
                        }
                    }
                }

                yuklendi = true;
            }
        }

        public static float TahminiYukseklikPx(int kategori, int seviye)
        {
            float baz = (kategori == KATEGORI_EV) ? 40f : (kategori == KATEGORI_APARTMAN ? 96f : 186f);
            float svCarpan = 1.0f + Math.Max(0, seviye - 1) * 0.06f;
            return baz * svCarpan;
        }

        public static bool Ciz(
            Graphics g,
            int kategori,
            int varyasyon,
            int seviye,
            float merkezX,
            float merkezY,
            float zoom,
            float kameraAcisi,
            Mevsim mevsim,
            HavaDurumu hava,
            GunZamani gunZamani)
        {
            ModelleriYukle();
            if (kategori < 0 || kategori >= 3) return false;
            int vIdx = ((varyasyon % VARYASYON_SAYISI) + VARYASYON_SAYISI) % VARYASYON_SAYISI;
            BinaMesh mesh = modeller[kategori, vIdx];
            if (mesh == null) return false;

            // Gökyüzüne uzanan kulelerde dengeli dikey oran (hem görkemli hem kadraja ferah sığar)
            float katDikeyOlcek = (kategori == KATEGORI_GOKDELEN) ? 0.85f : 1.0f;
            float yukseklikCarpan = katDikeyOlcek * (1.0f + Math.Max(0, seviye - 1) * 0.06f);

            // Çok uzak zoomda 1.25x, normal/yakın zoomda 2.0x keskin raster ölçeği
            float rasterOlcek = (zoom >= 1.15f) ? 2.0f : 1.5f;

            // Kameranın açısını 5° kovalara oturt (akıcı 360° ve hızlı önbellek)
            double ikiPi = Math.PI * 2.0;
            double normAci = kameraAcisi % ikiPi;
            if (normAci < 0) normAci += ikiPi;
            int aciKova = (int)Math.Round(normAci / ikiPi * ACI_BOLUM_SAYISI) % ACI_BOLUM_SAYISI;
            float quantAci = (float)(aciKova * ikiPi / ACI_BOLUM_SAYISI);

            int havaKova = (hava == HavaDurumu.Karli) ? 2
                : ((hava == HavaDurumu.Yagmurlu || hava == HavaDurumu.Firtinali) ? 1 : 0);
            int mevsimKova = (int)mevsim;
            int zamanKova = (int)gunZamani;
            int rasterKova = (rasterOlcek > 1.75f) ? 2 : 1;

            string anahtar = string.Concat(
                kategori, "_", vIdx, "_", seviye, "_", aciKova, "_",
                zamanKova, "_", havaKova, "_", mevsimKova, "_", rasterKova);

            SpriteKaydi sprite;
            lock (cacheKilit)
            {
                if (!spriteCache.TryGetValue(anahtar, out sprite))
                {
                    sprite = SpriteRenderEt(mesh, quantAci, yukseklikCarpan, rasterOlcek, mevsim, hava, gunZamani);
                    spriteCache[anahtar] = sprite;
                    cacheSira.Enqueue(anahtar);

                    while (cacheSira.Count > MAX_CACHE_SPRITE)
                    {
                        string eskiAnahtar = cacheSira.Dequeue();
                        SpriteKaydi eski;
                        if (spriteCache.TryGetValue(eskiAnahtar, out eski))
                        {
                            spriteCache.Remove(eskiAnahtar);
                            if (eski.Resim != null) eski.Resim.Dispose();
                        }
                    }
                }
            }

            float cizW = sprite.TabanGen * zoom;
            float cizH = sprite.TabanYuk * zoom;
            float drawX = merkezX - sprite.PivotX * zoom;
            float drawY = merkezY - sprite.PivotY * zoom;

            InterpolationMode eskiInterp = g.InterpolationMode;
            g.InterpolationMode = InterpolationMode.Bilinear;
            g.DrawImage(sprite.Resim, drawX, drawY, cizW, cizH);
            g.InterpolationMode = eskiInterp;
            return true;
        }

        private static SpriteKaydi SpriteRenderEt(
            BinaMesh mesh,
            float kameraAcisi,
            float yukseklikCarpan,
            float rasterOlcek,
            Mevsim mevsim,
            HavaDurumu hava,
            GunZamani gunZamani)
        {
            float camCos = (float)Math.Cos(kameraAcisi);
            float camSin = (float)Math.Sin(kameraAcisi);

            // 8 köşe üzerinden ekran sınırlarını hesapla ki hiçbir açı veya yükseklikte kesilme olmasın
            float[] rs = new float[] { mesh.MinR, mesh.MaxR };
            float[] cs = new float[] { mesh.MinC, mesh.MaxC };
            float[] zs = new float[] { 0f, mesh.MaxZ * yukseklikCarpan * YUKSEKLIK_PX_PER_KARO };

            float minSx = float.MaxValue, maxSx = float.MinValue;
            float minSy = float.MaxValue, maxSy = float.MinValue;
            for (int ir = 0; ir < 2; ir++)
            {
                for (int ic = 0; ic < 2; ic++)
                {
                    for (int iz = 0; iz < 2; iz++)
                    {
                        float bX = cs[ic] - rs[ir];
                        float bY = cs[ic] + rs[ir];
                        float rotX = bX * camCos - bY * camSin;
                        float rotY = bX * camSin + bY * camCos;
                        float px = rotX * KARO_YARIM_GEN;
                        float py = rotY * KARO_YARIM_YUK - zs[iz];
                        if (px < minSx) minSx = px;
                        if (px > maxSx) maxSx = px;
                        if (py < minSy) minSy = py;
                        if (py > maxSy) maxSy = py;
                    }
                }
            }

            // Kenar yumuşatma ve hafif zemin gölgesi payı
            float pad = 4.0f;
            minSx -= pad;
            maxSx += pad;
            minSy -= pad;
            maxSy += pad;

            float tabanGen = (float)Math.Ceiling(maxSx - minSx);
            float tabanYuk = (float)Math.Ceiling(maxSy - minSy);
            float pivotX = -minSx;
            float pivotY = -minSy;

            int hedefW = Math.Max(4, (int)Math.Ceiling(tabanGen * rasterOlcek));
            int hedefH = Math.Max(4, (int)Math.Ceiling(tabanYuk * rasterOlcek));

            // Yüksek poligonlu/büyük gökdelenlerde 2x süper örnekleme çok net; devasa bitmap'leri frenle
            int superOrnek = (hedefW * hedefH <= 260000) ? 2 : 1;
            int ssW = hedefW * superOrnek;
            int ssH = hedefH * superOrnek;
            float olcek = rasterOlcek * superOrnek;
            float ssPivotX = pivotX * olcek;
            float ssPivotY = pivotY * olcek;

            int pikselSayisi = ssW * ssH;
            int[] renkBuf = new int[pikselSayisi];
            float[] zBuf = new float[pikselSayisi];
            for (int i = 0; i < pikselSayisi; i++)
            {
                zBuf[i] = float.NegativeInfinity;
            }

            // Güneş ve kamera vektörleri döndürülmüş ekran uzayında sabit kalır
            // (sağ-üstten gelen sıcak güneş; ön yüzler aydınlık ve temiz okunaklı)
            float lx = 0.36f;
            float ly = 0.50f;
            float lz = 0.79f;
            float vx = 0.0f;
            float vy = 0.768f;
            float vz = 0.640f;

            int vCount = mesh.VertR.Length;
            float[] wx = new float[vCount];
            float[] wy = new float[vCount];
            float[] wz = new float[vCount];
            float[] sx = new float[vCount];
            float[] sy = new float[vCount];
            float[] sz = new float[vCount];

            for (int i = 0; i < vCount; i++)
            {
                float r = mesh.VertR[i];
                float c = mesh.VertC[i];
                float zKaro = mesh.VertZ[i] * yukseklikCarpan;

                float bX = c - r;
                float bY = c + r;
                float rotX = bX * camCos - bY * camSin;
                float rotY = bX * camSin + bY * camCos;

                wx[i] = rotX;
                wy[i] = rotY;
                wz[i] = zKaro;

                sx[i] = ssPivotX + rotX * KARO_YARIM_GEN * olcek;
                sy[i] = ssPivotY + rotY * KARO_YARIM_YUK * olcek - zKaro * YUKSEKLIK_PX_PER_KARO * olcek;
                sz[i] = rotY * 0.768f + zKaro * 0.640f;
            }

            int tCount = mesh.TriI0.Length;
            for (int t = 0; t < tCount; t++)
            {
                int i0 = mesh.TriI0[t];
                int i1 = mesh.TriI1[t];
                int i2 = mesh.TriI2[t];

                float x0 = sx[i0], y0 = sy[i0], z0 = sz[i0];
                float x1 = sx[i1], y1 = sy[i1], z1 = sz[i1];
                float x2 = sx[i2], y2 = sy[i2], z2 = sz[i2];

                float alan = (x1 - x0) * (y2 - y0) - (x2 - x0) * (y1 - y0);
                if (Math.Abs(alan) < 0.001f) continue;

                // Yüzey normali (flat shaded low-poly estetik)
                float e1x = wx[i1] - wx[i0], e1y = wy[i1] - wy[i0], e1z = wz[i1] - wz[i0];
                float e2x = wx[i2] - wx[i0], e2y = wy[i2] - wy[i0], e2z = wz[i2] - wz[i0];
                float nx = e1y * e2z - e1z * e2y;
                float ny = e1z * e2x - e1x * e2z;
                float nz = e1x * e2y - e1y * e2x;
                float nLen = (float)Math.Sqrt(nx * nx + ny * ny + nz * nz);
                if (nLen < 1e-6f) continue;
                nx /= nLen; ny /= nLen; nz /= nLen;

                // Çift yönlü güvenli normal hizalama
                if (nx * vx + ny * vy + nz * vz < 0f)
                {
                    nx = -nx; ny = -ny; nz = -nz;
                }

                float ndl = nx * lx + ny * ly + nz * lz;
                if (ndl < 0f) ndl = 0f;

                int matIdx = mesh.TriMat[t];
                MalzemeVeri mat = (matIdx < mesh.Malzemeler.Length)
                    ? mesh.Malzemeler[matIdx]
                    : new MalzemeVeri { R = 215, G = 215, B = 215, Flags = 0 };

                int argb = YuzeyRengiHesapla(mat, ndl, nz, nx, mevsim, hava, gunZamani, zKaroOrtalama(wz[i0], wz[i1], wz[i2]));

                int minX = Math.Max(0, (int)Math.Floor(Math.Min(x0, Math.Min(x1, x2))));
                int maxX = Math.Min(ssW - 1, (int)Math.Ceiling(Math.Max(x0, Math.Max(x1, x2))));
                int minY = Math.Max(0, (int)Math.Floor(Math.Min(y0, Math.Min(y1, y2))));
                int maxY = Math.Min(ssH - 1, (int)Math.Ceiling(Math.Max(y0, Math.Max(y1, y2))));
                float invAlan = 1.0f / alan;

                for (int py = minY; py <= maxY; py++)
                {
                    float cy = py + 0.5f;
                    int rowOff = py * ssW;
                    for (int px = minX; px <= maxX; px++)
                    {
                        float cx = px + 0.5f;
                        float w0 = ((x1 - cx) * (y2 - cy) - (x2 - cx) * (y1 - cy)) * invAlan;
                        float w1 = ((x2 - cx) * (y0 - cy) - (x0 - cx) * (y2 - cy)) * invAlan;
                        float w2 = 1.0f - w0 - w1;
                        if (w0 >= -0.002f && w1 >= -0.002f && w2 >= -0.002f)
                        {
                            float depth = w0 * z0 + w1 * z1 + w2 * z2;
                            int idx = rowOff + px;
                            if (depth > zBuf[idx])
                            {
                                zBuf[idx] = depth;
                                renkBuf[idx] = argb;
                            }
                        }
                    }
                }
            }

            // Süper örnekleme kutu filtresi ile hedef bitmap'e aktar
            Bitmap bmp = new Bitmap(hedefW, hedefH, PixelFormat.Format32bppArgb);
            int[] outBuf = new int[hedefW * hedefH];

            if (superOrnek == 2)
            {
                for (int y = 0; y < hedefH; y++)
                {
                    int sy0 = y * 2 * ssW;
                    int sy1 = sy0 + ssW;
                    int dstRow = y * hedefW;
                    for (int x = 0; x < hedefW; x++)
                    {
                        int sx0 = x * 2;
                        int p0 = renkBuf[sy0 + sx0];
                        int p1 = renkBuf[sy0 + sx0 + 1];
                        int p2 = renkBuf[sy1 + sx0];
                        int p3 = renkBuf[sy1 + sx0 + 1];

                        int a0 = (p0 >> 24) & 0xFF;
                        int a1 = (p1 >> 24) & 0xFF;
                        int a2 = (p2 >> 24) & 0xFF;
                        int a3 = (p3 >> 24) & 0xFF;
                        int sumA = a0 + a1 + a2 + a3;
                        if (sumA == 0)
                        {
                            outBuf[dstRow + x] = 0;
                            continue;
                        }

                        int r = (((p0 >> 16) & 0xFF) * a0 + ((p1 >> 16) & 0xFF) * a1 + ((p2 >> 16) & 0xFF) * a2 + ((p3 >> 16) & 0xFF) * a3) / sumA;
                        int g = (((p0 >> 8) & 0xFF) * a0 + ((p1 >> 8) & 0xFF) * a1 + ((p2 >> 8) & 0xFF) * a2 + ((p3 >> 8) & 0xFF) * a3) / sumA;
                        int b = ((p0 & 0xFF) * a0 + (p1 & 0xFF) * a1 + (p2 & 0xFF) * a2 + (p3 & 0xFF) * a3) / sumA;
                        int a = sumA >> 2;
                        outBuf[dstRow + x] = (a << 24) | (r << 16) | (g << 8) | b;
                    }
                }
            }
            else
            {
                Buffer.BlockCopy(renkBuf, 0, outBuf, 0, outBuf.Length * 4);
            }

            BitmapData bd = bmp.LockBits(new Rectangle(0, 0, hedefW, hedefH), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            Marshal.Copy(outBuf, 0, bd.Scan0, outBuf.Length);
            bmp.UnlockBits(bd);

            return new SpriteKaydi
            {
                Resim = bmp,
                PivotX = pivotX,
                PivotY = pivotY,
                TabanGen = tabanGen,
                TabanYuk = tabanYuk,
                RasterOlcek = rasterOlcek
            };
        }

        private static float zKaroOrtalama(float z0, float z1, float z2)
        {
            return (z0 + z1 + z2) * 0.33333f;
        }

        private static int YuzeyRengiHesapla(
            MalzemeVeri mat,
            float ndl,
            float nz,
            float nx,
            Mevsim mevsim,
            HavaDurumu hava,
            GunZamani gunZamani,
            float yuzeyZKaro)
        {
            float r = mat.R;
            float g = mat.G;
            float b = mat.B;
            bool camMi = (mat.Flags & 1) != 0;
            bool solarMi = (mat.Flags & 2) != 0;
            bool bitkiMi = (mat.Flags & 4) != 0;

            // Mevsimsel yeşillik uyumu (çalılar, çatı bahçeleri, küçük ağaçlar)
            if (bitkiMi)
            {
                if (mevsim == Mevsim.Sonbahar)
                {
                    r = Math.Min(255f, r * 1.38f + 22f);
                    g = g * 0.88f;
                    b = b * 0.65f;
                }
                else if (mevsim == Mevsim.Kis)
                {
                    r = r * 0.86f + 16f;
                    g = g * 0.90f + 18f;
                    b = b * 0.96f + 24f;
                }
            }

            // Karlı havada yukarı bakan çatılara/teraslara yumuşak kar örtüsü
            if (hava == HavaDurumu.Karli && nz > 0.68f && !camMi && !solarMi)
            {
                float karOran = Math.Min(0.86f, (nz - 0.68f) * 2.7f);
                r = r + (236f - r) * karOran;
                g = g + (243f - g) * karOran;
                b = b + (250f - b) * karOran;
            }

            // Yönlü stilize gün ışığı (Blender önizlemelerindeki aydınlık, canlı kontrast)
            float aydinlik = 0.66f + ndl * 0.36f + (nz > 0.6f ? 0.08f : 0f) + (nx > 0.25f ? 0.04f : -0.02f);

            if (gunZamani == GunZamani.Gece)
            {
                if (camMi)
                {
                    // Çatı camlarına düz sarı yerine koyu gece camı; dikey pencerelere yumuşak sıcak ışık tonu
                    if (nz > 0.65f)
                    {
                        r *= 0.28f;
                        g *= 0.36f;
                        b *= 0.52f;
                    }
                    else
                    {
                        // Katlara göre hafif varyasyonlu sıcak-sakin iç aydınlatma (blok gibi sarı olmasın)
                        int katNo = (int)Math.Floor(yuzeyZKaro * 2.2f);
                        bool parlakKat = ((Math.Abs(katNo * 7 + (int)(nx * 10f)) % 3) != 0);
                        if (parlakKat)
                        {
                            r = r * 0.35f + 244f * 0.65f;
                            g = g * 0.35f + 208f * 0.65f;
                            b = b * 0.35f + 124f * 0.65f;
                        }
                        else
                        {
                            r = r * 0.38f + 42f * 0.62f;
                            g = g * 0.38f + 64f * 0.62f;
                            b = b * 0.38f + 98f * 0.62f;
                        }
                        aydinlik = 0.88f;
                    }
                }
                else
                {
                    r *= 0.42f;
                    g *= 0.48f;
                    b *= 0.62f;
                }
            }
            else if (gunZamani == GunZamani.Aksam)
            {
                if (camMi)
                {
                    r = r * 0.7f + 250f * 0.3f;
                    g = g * 0.7f + 206f * 0.3f;
                    b = b * 0.7f + 148f * 0.3f;
                }
                else
                {
                    r *= 0.96f;
                    g *= 0.86f;
                    b *= 0.80f;
                }
            }
            else if (hava == HavaDurumu.Firtinali)
            {
                r *= 0.78f; g *= 0.82f; b *= 0.88f;
            }
            else if (hava == HavaDurumu.Yagmurlu)
            {
                r *= 0.88f; g *= 0.91f; b *= 0.94f;
            }

            int ir = Math.Max(0, Math.Min(255, (int)Math.Round(r * aydinlik)));
            int ig = Math.Max(0, Math.Min(255, (int)Math.Round(g * aydinlik)));
            int ib = Math.Max(0, Math.Min(255, (int)Math.Round(b * aydinlik)));
            return (255 << 24) | (ir << 16) | (ig << 8) | ib;
        }
    }
}
