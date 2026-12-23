using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;

namespace EcoGuard.Rendering
{
    /// <summary>
    /// Blender'da modellenen low_poly_car.glb dosyasından gömülü olarak aktarılan
    /// 3D low-poly sedan mesh (796 köşe, 1492 üçgen, 8 malzeme).
    /// Gerçek Z-buffer + 2x2 süper örnekleme ile 4 izometrik yönde ve sınırsız
    /// gövde renginde yüksek çözünürlüklü önbellekli sprite üretir (harici dosya gerekmez).
    /// </summary>
    public static class BlenderArabaModeli
    {
        // Sprite boyutu: Zoom = 1.0 için taban çizim alanı (px)
        public const float TEMEL_SPRITE_GEN = 64.0f;
        public const float TEMEL_SPRITE_YUK = 48.0f;
        public const float TEMEL_PIVOT_X = 32.0f;
        public const float TEMEL_PIVOT_Y = 30.0f;

        // Önbellek raster çözünürlüğü (2.0x = yüksek zoomlarda bile jilet gibi keskin)
        private const float RASTER_OLCEK = 2.0f;
        private const int SUPER_ORNEK = 2; // 2x2 kenar yumuşatma (anti-aliasing)
        private const int HEDEF_GEN = (int)(TEMEL_SPRITE_GEN * RASTER_OLCEK); // 128
        private const int HEDEF_YUK = (int)(TEMEL_SPRITE_YUK * RASTER_OLCEK); // 96

        // Araç ölçeği: 4.21m uzunluk ≈ 0.49 karo (tek/çift şeritli yollara tam oturur)
        private const float ARAC_UZUNLUK_KARO = 0.49f;
        private const float MODEL_UZUNLUK_M = 4.213f;
        private const float METRE_TO_KARO = ARAC_UZUNLUK_KARO / MODEL_UZUNLUK_M;

        // Izometrik projeksiyon sabitleri (IzometrikSehirRenderer: tw=42, th=21 ile birebir)
        private const float KARO_YARIM_GEN = 42.0f;
        private const float KARO_YARIM_YUK = 21.0f;
        private const float YUKSEKLIK_PX_PER_KARO = 51.439f; // 42 * sqrt(2) * cos(30°)

        private static bool yuklendi;
        private static float[] vertFwd;
        private static float[] vertRight;
        private static float[] vertUp;
        private static ushort[] triI0;
        private static ushort[] triI1;
        private static ushort[] triI2;
        private static byte[] triMat;

        private static readonly object cacheKilit = new object();
        private static readonly Dictionary<string, Bitmap> spriteCache = new Dictionary<string, Bitmap>();
        private const int ACI_BOLUM_SAYISI = 32; // 11.25° adımlarla pürüzsüz 3D dönüş

        private static void MeshYukle()
        {
            if (yuklendi) return;

            byte[] data = Convert.FromBase64String(MeshBase64);
            int pos = 0;
            int vertCount = data[pos] | (data[pos + 1] << 8); pos += 2;
            int triCount = data[pos] | (data[pos + 1] << 8); pos += 2;

            vertFwd = new float[vertCount];
            vertRight = new float[vertCount];
            vertUp = new float[vertCount];

            for (int i = 0; i < vertCount; i++)
            {
                short qf = (short)(data[pos] | (data[pos + 1] << 8)); pos += 2;
                short qr = (short)(data[pos] | (data[pos + 1] << 8)); pos += 2;
                short qu = (short)(data[pos] | (data[pos + 1] << 8)); pos += 2;
                vertFwd[i] = qf * 0.001f;
                vertRight[i] = qr * 0.001f;
                vertUp[i] = qu * 0.001f;
            }

            triI0 = new ushort[triCount];
            triI1 = new ushort[triCount];
            triI2 = new ushort[triCount];
            triMat = new byte[triCount];

            for (int i = 0; i < triCount; i++)
            {
                triI0[i] = (ushort)(data[pos] | (data[pos + 1] << 8)); pos += 2;
                triI1[i] = (ushort)(data[pos] | (data[pos + 1] << 8)); pos += 2;
                triI2[i] = (ushort)(data[pos] | (data[pos + 1] << 8)); pos += 2;
                triMat[i] = data[pos++];
            }

            yuklendi = true;
        }

        /// <summary>
        /// Belirtilen gövde rengi ve sürekli ızometrik yön açısı (radyan: Atan2(effR, effC))
        /// için 32 adımlı önbellekli 3D sprite döndürür.
        /// 0 = +C (sağ-alt), PI/2 = +R (sol-alt), PI = -C (sol-üst), -PI/2 = -R (sağ-üst).
        /// </summary>
        public static Bitmap SpriteGetirAci(Color govdeRengi, float aciRadyan)
        {
            double norm = aciRadyan / (Math.PI * 2.0);
            int kova = ((int)Math.Round(norm * ACI_BOLUM_SAYISI) % ACI_BOLUM_SAYISI + ACI_BOLUM_SAYISI) % ACI_BOLUM_SAYISI;
            string anahtar = govdeRengi.ToArgb().ToString("X8") + "_" + kova;

            lock (cacheKilit)
            {
                Bitmap bmp;
                if (!spriteCache.TryGetValue(anahtar, out bmp))
                {
                    MeshYukle();
                    float quantAci = (float)(kova * (Math.PI * 2.0) / ACI_BOLUM_SAYISI);
                    bmp = SpriteRenderEtAci(govdeRengi, quantAci);
                    spriteCache[anahtar] = bmp;
                }
                return bmp;
            }
        }

        public static Bitmap SpriteGetir(Color govdeRengi, int yonIndeks)
        {
            int yon = ((yonIndeks % 4) + 4) % 4;
            return SpriteGetirAci(govdeRengi, (float)(yon * Math.PI * 0.5));
        }

        private static Bitmap SpriteRenderEtAci(Color govdeRengi, float aciRadyan)
        {
            // İleri birim vektörü (gr, gc) düzleminde: 0 => (0, +1), PI/2 => (+1, 0)
            float dgr = (float)Math.Sin(aciRadyan);
            float dgc = (float)Math.Cos(aciRadyan);
            // Sağ el kuralı: (rightR, rightC) = (dgc, -dgr)
            float rgr = dgc;
            float rgc = -dgr;

            int ssW = HEDEF_GEN * SUPER_ORNEK;
            int ssH = HEDEF_YUK * SUPER_ORNEK;
            int pikselSayisi = ssW * ssH;
            int[] renkBuf = new int[pikselSayisi];
            float[] zBuf = new float[pikselSayisi];
            for (int i = 0; i < pikselSayisi; i++)
            {
                zBuf[i] = float.NegativeInfinity;
            }

            float olcek = RASTER_OLCEK * SUPER_ORNEK;
            float pivotX = TEMEL_PIVOT_X * olcek;
            float pivotY = TEMEL_PIVOT_Y * olcek;

            // Zemin gölge elipsini doğrudan süper örnekli tampona yarı saydam çiz
            float golgeYariU = 0.27f;
            float golgeYariE = 0.145f;
            for (int py = 0; py < ssH; py++)
            {
                for (int px = 0; px < ssW; px++)
                {
                    // Ekran ofsetinden z=0 düzlemindeki (gr, gc) koordinatlarını çöz
                    float dx = (px + 0.5f - pivotX) / (KARO_YARIM_GEN * olcek);
                    float dy = (py + 0.5f - pivotY) / (KARO_YARIM_YUK * olcek);
                    float gr = (dy - dx) * 0.5f;
                    float gc = (dy + dx) * 0.5f;
                    // İleri / sağ eksenlere izdüşüm (gölge güneşe göre hafif sağ-alt kaydırılır)
                    float fwd = (gr - 0.018f) * dgr + (gc - 0.018f) * dgc;
                    float rgt = (gr - 0.018f) * rgr + (gc - 0.018f) * rgc;
                    float d2 = (fwd / golgeYariU) * (fwd / golgeYariU) + (rgt / golgeYariE) * (rgt / golgeYariE);
                    if (d2 < 1.0f)
                    {
                        float alfa = (1.0f - d2) * 0.42f;
                        int a = (int)(Math.Min(1.0f, Math.Max(0.0f, alfa)) * 255.0f);
                        renkBuf[py * ssW + px] = (a << 24);
                        zBuf[py * ssW + px] = -1000.0f;
                    }
                }
            }

            // Işık yönü (sol-üstten gelen sıcak güneş; sahnedeki IzometrikKutuCiz ile birebir: +gr sol yüz, +gc sağ yüz)
            float lx = 0.52f;
            float ly = -0.30f;
            float lz = 0.80f;
            // Kamera yönü (izometrik: +gr, +gc, +up yönünden bakar)
            float vx = 0.61237f;
            float vy = 0.61237f;
            float vz = 0.5f;

            int vCount = vertFwd.Length;
            float[] wx = new float[vCount];
            float[] wy = new float[vCount];
            float[] wz = new float[vCount];
            float[] sx = new float[vCount];
            float[] sy = new float[vCount];
            float[] sz = new float[vCount];

            for (int i = 0; i < vCount; i++)
            {
                float f = vertFwd[i] * METRE_TO_KARO;
                float r = vertRight[i] * METRE_TO_KARO;
                float u = vertUp[i] * METRE_TO_KARO;

                float gr = f * dgr + r * rgr;
                float gc = f * dgc + r * rgc;

                wx[i] = gr;
                wy[i] = gc;
                wz[i] = u;

                sx[i] = pivotX + (gc - gr) * KARO_YARIM_GEN * olcek;
                sy[i] = pivotY + (gc + gr) * KARO_YARIM_YUK * olcek - u * YUKSEKLIK_PX_PER_KARO * olcek;
                // Daha büyük depth = kameraya daha yakın
                sz[i] = (gr + gc) * 0.61237f + u * 0.5f;
            }

            int tCount = triI0.Length;
            for (int t = 0; t < tCount; t++)
            {
                int i0 = triI0[t];
                int i1 = triI1[t];
                int i2 = triI2[t];

                float x0 = sx[i0], y0 = sy[i0], z0 = sz[i0];
                float x1 = sx[i1], y1 = sy[i1], z1 = sz[i1];
                float x2 = sx[i2], y2 = sy[i2], z2 = sz[i2];

                float alan = (x1 - x0) * (y2 - y0) - (x2 - x0) * (y1 - y0);
                if (Math.Abs(alan) < 0.001f) continue;

                // Dünya uzayında yüzey normali (flat shading)
                float e1x = wx[i1] - wx[i0], e1y = wy[i1] - wy[i0], e1z = wz[i1] - wz[i0];
                float e2x = wx[i2] - wx[i0], e2y = wy[i2] - wy[i0], e2z = wz[i2] - wz[i0];
                float nx = e1y * e2z - e1z * e2y;
                float ny = e1z * e2x - e1x * e2z;
                float nz = e1x * e2y - e1y * e2x;
                float nLen = (float)Math.Sqrt(nx * nx + ny * ny + nz * nz);
                if (nLen < 1e-6f) continue;
                nx /= nLen; ny /= nLen; nz /= nLen;

                // Kameraya dönük olduğundan emin ol (yüzey iç-dış uyumu)
                if (nx * vx + ny * vy + nz * vz < 0f)
                {
                    nx = -nx; ny = -ny; nz = -nz;
                }

                float ndl = nx * lx + ny * ly + nz * lz;
                if (ndl < 0f) ndl = 0f;

                int argb = MalzemeRengiHesapla(triMat[t], govdeRengi, ndl, nz, nx - ny);

                // Sınırlayıcı kutu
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
                            float z = w0 * z0 + w1 * z1 + w2 * z2;
                            int idx = rowOff + px;
                            if (z > zBuf[idx])
                            {
                                zBuf[idx] = z;
                                renkBuf[idx] = argb;
                            }
                        }
                    }
                }
            }

            // 2x2 süper örnekleme -> 128x96 keskin ARGB Bitmap (premultiplied-safe ortalama)
            Bitmap bmp = new Bitmap(HEDEF_GEN, HEDEF_YUK, PixelFormat.Format32bppArgb);
            BitmapData bd = bmp.LockBits(new Rectangle(0, 0, HEDEF_GEN, HEDEF_YUK), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            int[] cikis = new int[HEDEF_GEN * HEDEF_YUK];
            float bolen = SUPER_ORNEK * SUPER_ORNEK;

            for (int y = 0; y < HEDEF_YUK; y++)
            {
                for (int x = 0; x < HEDEF_GEN; x++)
                {
                    float sa = 0f, sr = 0f, sg = 0f, sb = 0f;
                    for (int oy = 0; oy < SUPER_ORNEK; oy++)
                    {
                        int rIdx = (y * SUPER_ORNEK + oy) * ssW + x * SUPER_ORNEK;
                        for (int ox = 0; ox < SUPER_ORNEK; ox++)
                        {
                            int c = renkBuf[rIdx + ox];
                            int a = (c >> 24) & 0xFF;
                            if (a > 0)
                            {
                                float af = a;
                                sa += af;
                                sr += ((c >> 16) & 0xFF) * af;
                                sg += ((c >> 8) & 0xFF) * af;
                                sb += (c & 0xFF) * af;
                            }
                        }
                    }

                    int outA = (int)Math.Round(sa / bolen);
                    if (outA > 255) outA = 255;
                    if (outA > 0 && sa > 0f)
                    {
                        int outR = (int)Math.Round(sr / sa);
                        int outG = (int)Math.Round(sg / sa);
                        int outB = (int)Math.Round(sb / sa);
                        cikis[y * HEDEF_GEN + x] = (outA << 24) | (outR << 16) | (outG << 8) | outB;
                    }
                }
            }

            System.Runtime.InteropServices.Marshal.Copy(cikis, 0, bd.Scan0, cikis.Length);
            bmp.UnlockBits(bd);
            return bmp;
        }

        private static int MalzemeRengiHesapla(byte matIdx, Color govdeRengi, float ndl, float nz, float yanFark)
        {
            float baseR, baseG, baseB;
            float isik;

            switch (matIdx)
            {
                case 0: // Car_Paint (dinamik renk!)
                    baseR = govdeRengi.R;
                    baseG = govdeRengi.G;
                    baseB = govdeRengi.B;
                    isik = 0.56f + 0.44f * ndl + (nz > 0.65f ? 0.14f : 0f) + (yanFark > 0.45f ? 0.05f : (yanFark < -0.45f ? -0.07f : 0f));
                    break;
                case 1: // Car_Glass (koyu renkli cam + üst parlama)
                    baseR = 54f;
                    baseG = 78f;
                    baseB = 104f;
                    isik = 0.65f + 0.42f * ndl + (nz > 0.35f ? 0.16f : 0f);
                    break;
                case 2: // Car_DarkTrim (tampon, çıta, çamurluk, tavan rayı)
                    baseR = 44f;
                    baseG = 48f;
                    baseB = 56f;
                    isik = 0.62f + 0.38f * ndl;
                    break;
                case 3: // Car_Headlight (parlak sıcak far)
                    baseR = 255f;
                    baseG = 247f;
                    baseB = 206f;
                    isik = 1.0f;
                    break;
                case 4: // Car_Plate (plaka)
                    baseR = 228f;
                    baseG = 234f;
                    baseB = 240f;
                    isik = 0.78f + 0.22f * ndl;
                    break;
                case 5: // Car_Taillight (canlı kırmızı stop lambası)
                    baseR = 235f;
                    baseG = 38f;
                    baseB = 34f;
                    isik = 0.96f;
                    break;
                case 6: // Car_Tire (lastik)
                    baseR = 32f;
                    baseG = 34f;
                    baseB = 38f;
                    isik = 0.65f + 0.35f * ndl;
                    break;
                case 7: // Car_Rim (alaşım jant)
                    baseR = 194f;
                    baseG = 200f;
                    baseB = 210f;
                    isik = 0.65f + 0.42f * ndl;
                    break;
                default:
                    baseR = 180f; baseG = 180f; baseB = 180f; isik = 0.75f + 0.25f * ndl;
                    break;
            }

            int r = Math.Max(0, Math.Min(255, (int)Math.Round(baseR * isik)));
            int g = Math.Max(0, Math.Min(255, (int)Math.Round(baseG * isik)));
            int b = Math.Max(0, Math.Min(255, (int)Math.Round(baseB * isik)));
            return (255 << 24) | (r << 16) | (g << 8) | b;
        }

        // Gömülü Blender low_poly_car.glb ikili verisi (uint16 vCount, uint16 tCount, int16 xyz_mm[], uint16 i0,i1,i2, byte mat[])
        private const string MeshBase64 =
            "HAPUBWj8iv2WBWj8dgKWBTj/igKqBTj/dv2qBbgBdgKWBbgBiv2WBST/SANIA0z6PgNIA0z6wvxIAyT/uPxIAyQEzPxIAyQENANI" +
            "A9sBxv1OBdoDKf1nA9sBOgJOBdoD1wJnA0r8OwJMBZP63gJsA0r8xf1MBZP6Iv1sA4D/ev1YBXH/7PyGA5gBjf1HBW8D+vyHA4v8" +
            "jP1HBfD68fyHA+v+ev1YBdz+7PyGA5gBcwJHBW8DBgOHA4D/hgJYBXH/FAOGA+v+hgJYBdz+FAOGA4v8dAJHBfD6DwOHA4H8O/xK" +
            "AVP8O/z2AY/8O/waAsf8O/xKAdX7O/x1Avf7O/yxAij7O/yjAij7O/zpAnv6O/x1Aln6O/yxAv35O/z2AcH5O/waAs/5O/xKAYn5" +
            "O/xKAYH8x/xKAcf8x/xKAY/8x/waAlP8x/z2Aff7x/yxAtX7x/x1Aij7x/zpAij7x/yjAln6x/yxAnv6x/x1AsH5x/waAv35x/z2" +
            "AYn5x/xKAc/5x/xKAYH8xQNKAcf8xQNKAY/8xQMaAlP8xQP2Aff7xQOxAtX7xQN1Aij7xQPpAij7xQOjAln6xQOxAnv6xQN1AsH5" +
            "xQMaAv35xQP2AYn5xQNKAc/5xQNKAYH8OQNKAVP8OQP2AY/8OQMaAsf8OQNKAdX7OQN1Avf7OQOxAij7OQOjAij7OQPpAnv6OQN1" +
            "Aln6OQOxAv35OQP2AcH5OQMaAs/5OQNKAYn5OQNKATEGO/xKAQMGO/z2AT8GO/waAncGO/xKAYUFO/x1AqcFO/yxAtgEO/yjAtgE" +
            "O/zpAisEO/x1AgkEO/yxAq0DO/z2AXEDO/waAn8DO/xKATkDO/xKATEGx/xKAXcGx/xKAT8Gx/waAgMGx/z2AacFx/yxAoUFx/x1" +
            "AtgEx/zpAtgEx/yjAgkEx/yxAisEx/x1AnEDx/waAq0Dx/z2ATkDx/xKAX8Dx/xKATEGxQNKAXcGxQNKAT8GxQMaAgMGxQP2AacF" +
            "xQOxAoUFxQN1AtgExQPpAtgExQOjAgkExQOxAisExQN1AnEDxQMaAq0DxQP2ATkDxQNKAX8DxQNKATEGOQNKAQMGOQP2AT8GOQMa" +
            "AncGOQNKAYUFOQN1AqcFOQOxAtgEOQOjAtgEOQPpAisEOQN1AgkEOQOxAq0DOQP2AXEDOQMaAn8DOQNKATkDOQNKAbIHEv0EAZ4H" +
            "Ev0YAbIH/vwYAZ4HEv2kAbIHEv24AbIH/vykARYIEv0EARYI/vwYASoIEv0YARYIEv24ASoIEv2kARYI/vykAbIH7gIEAbIHAgMY" +
            "AZ4H7gIYAbIH7gK4AZ4H7gKkAbIHAgOkARYI7gIEASoI7gIYARYIAgMYARYI7gK4ARYIAgOkASoI7gKkAd8Hjv7RAdUHjv7bAd8H" +
            "hP7bAdUHjv5JAt8Hjv5TAt8HhP5JAhsIjv7RARsIhP7bASUIjv7bARsIjv5TAiUIjv5JAhsIhP5JAt8HcgHRAd8HfAHbAdUHcgHb" +
            "Ad8HcgFTAtUHcgFJAt8HfAFJAhsIcgHRASUIcgHbARsIfAHbARsIcgFTAhsIfAFJAiUIcgFJApsHZP3vAY0HaP3+AZcHVv3+AY0H" +
            "aP1iApsHZP1xApcHVv1iAvIHS/3vAe4HPf3+AQAIR/3+AfIHS/1xAgAIR/1iAu4HPf1iAuAHVf7vAeQHY/7+AdIHWf7+AeAHVf5x" +
            "AtIHWf5iAuQHY/5iAjcIPP7vAUUIOP7+ATsISv7+ATcIPP5xAjsISv5iAkUIOP5iAuAHqwHvAdIHpwH+AeQHnQH+AdIHpwFiAuAH" +
            "qwFxAuQHnQFiAjcIxAHvATsItgH+AUUIyAH+ATcIxAFxAkUIyAFiAjsItgFiApsHnALvAZcHqgL+AY0HmAL+AZsHnAJxAo0HmAJi" +
            "ApcHqgJiAvIHtQLvAQAIuQL+Ae4HwwL+AfIHtQJxAu4HwwJiAgAIuQJiAgj4MP02AQj49PwcApT4fPwwApT4zPz6AAj4HP3QApT4" +
            "rvxSAwj4af7fApT4LP5oAwj4lwHfApT41AFoAwj45ALQApT4UgNSAwj4DAMcApT4hAMwAgj40AI2AZT4NAP6ANT5aPwwAtT5uPzm" +
            "ANT5kPxwA9T5HP6JA9T55AGJA9T5cANwA9T5mAMwAtT5SAPmAHz8aPwwAnz8uPzmAHz8kPx6A3z8HP6TA3z85AGTA3z8cAN6A3z8" +
            "mAMwAnz8SAPmAIQDaPwwAoQDuPzmAIQDkPxwA4QDHP6JA4QD5AGJA4QDcANwA4QDmAMwAoQDSAPmACwGaPwwAiwGuPzmACwGmvxI" +
            "AywGIf5eAywG3wFeAywGZgNIAywGmAMwAiwGSAPmAGwHmvwcAmwH4PwEAWwHzPwCA2wHPf4WA2wHwwEWA2wHNAMCA2wHZgMcAmwH" +
            "IAMEAQwIEv30AQwIWP0sAQwIRP2AAgwIf/6PAgwIgQGPAgwIvAKAAgwI7gL0AQwIqAIsASsCFfx/Ax0CGPyOAygCBvyOAx0CGPzK" +
            "AysCFfzZAygCBvzKA40CAPx/A4oC8vuOA5wC/fuOA40CAPzZA5wC/fvKA4oC8vvKA0sCqPx/A04CtvyOAzwCq/yOA0sCqPzZAzwC" +
            "q/zKA04CtvzKA60Ck/x/A7sCkPyOA7ACovyOA60Ck/zZA7ACovzKA7sCkPzKA0sCWAN/AzwCVQOOA04CSgOOAzwCVQPKA0sCWAPZ" +
            "A04CSgPKA60CbQN/A7ACXgOOA7sCcAOOA60CbQPZA7sCcAPKA7ACXgPKAysC6wN/AygC+gOOAx0C6AOOAysC6wPZAx0C6APKAygC" +
            "+gPKA40CAAR/A5wCAwSOA4oCDgSOA40CAATZA4oCDgTKA5wCAwTKAxsIQv9AARsIQv+kATkIQv+kATkIQv9AATkIvgCkATkIvgBA" +
            "ARsIvgCkARsIvgBAAeX3Qv/+AeX3Qv9iAgP4Qv9iAgP4Qv/+AQP4vgBiAgP4vgD+AeX3vgBiAuX3vgD+AfT3CP0OAeD3CP0iAfT3" +
            "9PwiAeD3CP2uAfT3CP3CAfT39PyuAVj4CP0OAVj49PwiAWz4CP0iAVj4CP3CAWz4CP2uAVj49PyuAfT3+AIOAfT3DAMiAeD3+AIi" +
            "AfT3+ALCAeD3+AKuAfT3DAOuAVj4+AIOAWz4+AIiAVj4DAMiAVj4+ALCAVj4DAOuAWz4+AKuAd784P2gBdb84P2oBd782P2oBdb8" +
            "4P3ABd784P3IBd782P3ABUIB4P2gBUIB2P2oBUoB4P2oBUIB4P3IBUoB4P3ABUIB2P3ABd78/f2gBd78Bf6oBdb8/f2oBd78/f3I" +
            "Bdb8/f3ABd78Bf7ABUIB/f2gBUoB/f2oBUIBBf6oBUIB/f3IBUIBBf7ABUoB/f3ABd78AwKgBdb8AwKoBd78+wGoBdb8AwLABd78" +
            "AwLIBd78+wHABUIBAwKgBUIB+wGoBUoBAwKoBUIBAwLIBUoBAwLABUIB+wHABd78IAKgBd78KAKoBdb8IAKoBd78IALIBdb8IALA" +
            "Bd78KALABUIBIAKgBUoBIAKoBUIBKAKoBUIBIALIBUIBKALABUoBIALABfT8WfyGAfT8WfzCAQwDWfzCAQwDWfyGAQwDgfzCAQwD" +
            "gfyGAfT8gfzCAfT8gfyGAfT8fwOGAfT8fwPCAQwDfwPCAQwDfwOGAQwDpwPCAQwDpwOGAfT8pwPCAfT8pwOGASD4OP1JAhH4NP1Y" +
            "AiT4Kv1YAhH4NP28AiD4OP3LAiT4Kv28Anf4Tv1JAnv4P/1YAob4Uv1YAnf4Tv3LAob4Uv28Anv4P/28At/3Pv5JAtv3Tf5YAtD3" +
            "Ov5YAt/3Pv7LAtD3Ov68Atv3Tf68Ajb4VP5JAkX4WP5YAjL4Yv5YAjb4VP7LAjL4Yv68AkX4WP68At/3wgFJAtD3xgFYAtv3swFY" +
            "AtD3xgG8At/3wgHLAtv3swG8Ajb4rAFJAjL4ngFYAkX4qAFYAjb4rAHLAkX4qAG8AjL4ngG8AiD4yAJJAiT41gJYAhH4zAJYAiD4" +
            "yALLAhH4zAK8AiT41gK8Anf4sgJJAob4rgJYAnv4wQJYAnf4sgLLAnv4wQK8Aob4rgK8AvYF/vzvAX0F/vxoAm0FHP1NAtsFHP3f" +
            "AboDSvylAI4DSvxKAa0DLPxKAdUDLPy1AEMELPxHACoETPzmAHQETPycAPYFSvzvASIGSvxKAQMGLPxKAdsFLPzfAboD/vylADME" +
            "/vwsAEMEHP1HANUDHP21ANgE/vyUAtgEHP11AjMESvwsANgELPx1Am0FLPxNAjwFTPz4AdgETPwTAtgESvyUAn0FSvxoAtgE/vwA" +
            "ANgEHP0fAA8ETPxKATME/vxoAkMEHP1NAtgESvwAANgELPwfANsFLPy1AIYFTPzmAKEFTPxKATMESvxoAkMELPxNAn0F/vwsAG0F" +
            "HP1HAIYFTPyuAboD/vzvAdUDHP3fAX0FSvwsAG0FLPxHANUDLPzfAXQETPz4ASoETPyuAboDSvzvAfYF/vylANsFHP21ADwFTPyc" +
            "AI4D/vxKAa0DHP1KAfYFSvylANgETPyBACIG/vxKAQMGHP1KAToFNvwSAUkFNvxKARAFNvzoADoFNvyCAdgENvzZAKAENvzoAHYE" +
            "NvwSAWcENvxKAXYENvyCAaAENvysAdgENvy7ARAFNvysAfYFtgPvAX0FtgNoAm0F1ANNAtsF1APfAboDAgOlAI4DAgNKAa0D5AJK" +
            "AdUD5AK1ANgE1AMfAG0F1ANHADwFtAOcANgEtAOBAPYFAgPvASIGAgNKAQMG5AJKAdsF5ALfAboDtgOlADMEtgMsAEME1ANHANUD" +
            "1AO1ANsF1AO1AAMG1ANKAaEFtANKAYYFtAPmANgEtgOUAtgE1AN1AjMEAgMsAEME5AJHADwFtAP4AYYFtAOuAdgEAgOUAn0FAgNo" +
            "Am0F5AJNAtgE5AJ1AtgEtgMAADMEtgNoAkME1ANNAtgEAgMAANgE5AIfANUD1APfAa0D1ANKAQ8EtANKASoEtAOuATMEAgNoAkME" +
            "5AJNAn0FtgMsANgEtAMTAroDtgPvAX0FAgMsAG0F5AJHAHQEtAOcACoEtAPmALoDAgPvAdUD5ALfAfYFtgOlAI4DtgNKAfYFAgOl" +
            "ANsF5AK1AHQEtAP4ASIGtgNKAUkFygNKAToFygMSAToFygOCARAFygPoABAFygOsAdgEygO7AaAEygOsAXYEygOCAWcEygNKAXYE" +
            "ygMSAaAEygPoANgEygPZAEb8/vzvAc37/vxoAr37HP1NAiv8HP3fAQr6SvylAN75SvxKAf35LPxKASX6LPy1ACX6LPzfAZP6LPxN" +
            "AsT6TPz4AXr6TPyuAUb8SvzvAXL8SvxKAVP8LPxKASv8LPzfAQr6/vylAIP6/vwsAJP6HP1HACX6HP21ACv8LPy1AL37LPxHAIz7" +
            "TPycANb7TPzmACj7/vyUAij7HP11AoP6SvwsAJP6LPxHACj7SvyUAs37SvxoAr37LPxNAij7LPx1Aij7/vwAACj7HP0fACj7TPwT" +
            "AoP6/vxoApP6HP1NAij7SvwAACj7LPwfAMT6TPycACj7TPyBAIP6SvxoAs37/vwsAL37HP1HAAr6/vzvASX6HP3fAc37SvwsANb7" +
            "TPyuAYz7TPz4AQr6SvzvAUb8/vylACv8HP21AHr6TPzmAN75/vxKAf35HP1KAUb8SvylAF/6TPxKAXL8/vxKAVP8HP1KAfH7TPxK" +
            "AYr7NvwSAZn7NvxKAWD7NvzoAIr7NvyCASj7NvzZAPD6NvzoAMb6NvwSAbf6NvxKAcb6NvyCAfD6NvysASj7Nvy7AWD7NvysAUb8" +
            "tgPvAc37tgNoAr371ANNAiv81APfAQr6AgOlAN75AgNKAf355AJKASX65AK1AFP81ANKAdb7tAOuAfH7tANKAUb8AgPvAXL8AgNK" +
            "AVP85AJKASv85ALfAQr6tgOlAIP6tgMsAJP61ANHACX61AO1AL371ANHACv81AO1ANb7tAPmAIz7tAOcACj7tgOUAij71AN1AoP6" +
            "AgMsAJP65AJHACX61APfAf351ANKAV/6tANKAXr6tAOuASj7AgOUAs37AgNoAr375AJNAij75AJ1Aij7tgMAACj71AMfAIP6tgNo" +
            "ApP61ANNAij7AgMAACj75AIfAIz7tAP4AYP6AgNoApP65AJNAs37tgMsAHr6tAPmAAr6tgPvAc37AgMsAL375AJHACj7tAOBAAr6" +
            "AgPvASX65ALfAUb8tgOlAN75tgNKAUb8AgOlACv85AK1ACj7tAMTAnL8tgNKAcT6tAP4AcT6tAOcAIr7ygOCAZn7ygNKAYr7ygMS" +
            "AWD7ygPoAGD7ygOsASj7ygO7AfD6ygOsAcb6ygOCAbf6ygNKAcb6ygMSAfD6ygPoACj7ygPZAAAAAQACAAAAAAIAAwAAAwACAAQA" +
            "AAMABAAFAAAGAAcACAAACAAJAAoAAAoACwAGAAAIAAoABgAACgAFAAwAAAoADAANAAAFAAQADgAABQAOAAwAAAQACwAPAAAEAA8A" +
            "DgAACwAKAA0AAAsADQAPAAAHAAEAEAAABwAQABEAAAEAAAASAAABABIAEAAAAAAIABMAAAAAEwASAAAIAAcAEQAACAARABMAAAkA" +
            "AwAUAAAJABQAFQAAAwAFABYAAAMAFgAUAAAFAAoAFwAABQAXABYAAAoACQAVAAAKABUAFwAACAAAABgAAAgAGAAZAAAAAAMAGgAA" +
            "AAAaABgAAAMACQAbAAADABsAGgAACQAIABkAAAkAGQAbAAALAAQAHAAACwAcAB0AAAQAAgAeAAAEAB4AHAAAAgAGAB8AAAIAHwAe" +
            "AAAGAAsAHQAABgAdAB8AAAYAAgAgAAAGACAAIQAAAgABACIAAAIAIgAgAAABAAcAIwAAAQAjACIAAAcABgAhAAAHACEAIwAADQAM" +
            "AA4AAQ0ADgAPAAERABAAEgABEQASABMAARUAFAAWAAEVABYAFwABGQAYABoAARkAGgAbAAEdABwAHgABHQAeAB8AASEAIAAiAAEh" +
            "ACIAIwABJAAlACYAAiQAJgAnAAIlACgAKQACJQApACYAAigAKgArAAIoACsAKQACKgAsAC0AAioALQArAAIsAC4ALwACLAAvAC0A" +
            "Ai4AMAAxAAIuADEALwACMgAzADQAAjIANAA1AAI1ADQANgACNQA2ADcAAjcANgA4AAI3ADgAOQACOQA4ADoAAjkAOgA7AAI7ADoA" +
            "PAACOwA8AD0AAj0APAA+AAI9AD4APwACKgAoADcAAioANwA5AAIlACQAMgACJQAyADUAAikAKwA4AAIpADgANgACJAAnADMAAiQA" +
            "MwAyAAIwAC4APQACMAA9AD8AAicAJgA0AAInADQAMwACLwAxAD4AAi8APgA8AAIsACoAOQACLAA5ADsAAjEAMAA/AAIxAD8APgAC" +
            "KwAtADoAAisAOgA4AAIoACUANQACKAA1ADcAAiYAKQA2AAImADYANAACLgAsADsAAi4AOwA9AAItAC8APAACLQA8ADoAAkAAQQBC" +
            "AAJAAEIAQwACQwBCAEQAAkMARABFAAJFAEQARgACRQBGAEcAAkcARgBIAAJHAEgASQACSQBIAEoAAkkASgBLAAJLAEoATAACSwBM" +
            "AE0AAk4ATwBQAAJOAFAAUQACTwBSAFMAAk8AUwBQAAJSAFQAVQACUgBVAFMAAlQAVgBXAAJUAFcAVQACVgBYAFkAAlYAWQBXAAJY" +
            "AFoAWwACWABbAFkAAksAWABWAAJLAFYASQACSABXAFkAAkgAWQBKAAJHAFQAUgACRwBSAEUAAkMATwBOAAJDAE4AQAACRABTAFUA" +
            "AkQAVQBGAAJAAE4AUQACQABRAEEAAk0AWgBYAAJNAFgASwACQQBRAFAAAkEAUABCAAJKAFkAWwACSgBbAEwAAkkAVgBUAAJJAFQA" +
            "RwACTABbAFoAAkwAWgBNAAJGAFUAVwACRgBXAEgAAkUAUgBPAAJFAE8AQwACQgBQAFMAAkIAUwBEAAJcAF0AXgACXABeAF8AAl0A" +
            "YABhAAJdAGEAXgACYABiAGMAAmAAYwBhAAJiAGQAZQACYgBlAGMAAmQAZgBnAAJkAGcAZQACZgBoAGkAAmYAaQBnAAJqAGsAbAAC" +
            "agBsAG0AAm0AbABuAAJtAG4AbwACbwBuAHAAAm8AcABxAAJxAHAAcgACcQByAHMAAnMAcgB0AAJzAHQAdQACdQB0AHYAAnUAdgB3" +
            "AAJlAGcAdAACZQB0AHIAAmIAYABvAAJiAG8AcQACXQBcAGoAAl0AagBtAAJhAGMAcAACYQBwAG4AAlwAXwBrAAJcAGsAagACaABm" +
            "AHUAAmgAdQB3AAJfAF4AbAACXwBsAGsAAmcAaQB2AAJnAHYAdAACZABiAHEAAmQAcQBzAAJpAGgAdwACaQB3AHYAAmMAZQByAAJj" +
            "AHIAcAACYABdAG0AAmAAbQBvAAJeAGEAbgACXgBuAGwAAmYAZABzAAJmAHMAdQACeAB5AHoAAngAegB7AAJ7AHoAfAACewB8AH0A" +
            "An0AfAB+AAJ9AH4AfwACfwB+AIAAAn8AgACBAAKBAIAAggACgQCCAIMAAoMAggCEAAKDAIQAhQAChgCHAIgAAoYAiACJAAKHAIoA" +
            "iwAChwCLAIgAAooAjACNAAKKAI0AiwACjACOAI8AAowAjwCNAAKOAJAAkQACjgCRAI8AApAAkgCTAAKQAJMAkQACewCHAIYAAnsA" +
            "hgB4AAJ8AIsAjQACfACNAH4AAngAhgCJAAJ4AIkAeQAChQCSAJAAAoUAkACDAAJ5AIkAiAACeQCIAHoAAoIAkQCTAAKCAJMAhAAC" +
            "gQCOAIwAAoEAjAB/AAKEAJMAkgAChACSAIUAAn4AjQCPAAJ+AI8AgAACfQCKAIcAAn0AhwB7AAJ6AIgAiwACegCLAHwAAoMAkACO" +
            "AAKDAI4AgQACgACPAJEAAoAAkQCCAAJ/AIwAigACfwCKAH0AApQAlQCWAAKXAJgAmQACmgCbAJwAAp0AngCfAAKgAKEAogACowCk" +
            "AKUAAqYApwCoAAKpAKoAqwACmgCUAJYAApoAlgCbAAKVAJcAmQAClQCZAJYAApgAnQCfAAKYAJ8AmQACngCcAJsAAp4AmwCfAAKm" +
            "AJoAnAACpgCcAKcAAp0AqQCrAAKdAKsAngACqgCoAKcAAqoApwCrAAKgAKYAqAACoACoAKEAAqkAowClAAKpAKUAqgACpACiAKEA" +
            "AqQAoQClAAKUAKAAogAClACiAJUAAqMAmACXAAKjAJcApAACmgCmAKAAApoAoACUAAKWAJkAnwAClgCfAJsAAqIApACXAAKiAJcA" +
            "lQACqQCdAJgAAqkAmACjAAKcAJ4AqwACnACrAKcAAqgAqgClAAKoAKUAoQACrACtAK4AAq8AsACxAAKyALMAtAACtQC2ALcAArgA" +
            "uQC6AAK7ALwAvQACvgC/AMAAAsEAwgDDAAKyAKwArgACsgCuALMAAq0ArwCxAAKtALEArgACsAC1ALcAArAAtwCxAAK2ALQAswAC" +
            "tgCzALcAAr4AsgC0AAK+ALQAvwACtQDBAMMAArUAwwC2AALCAMAAvwACwgC/AMMAArgAvgDAAAK4AMAAuQACwQC7AL0AAsEAvQDC" +
            "AAK8ALoAuQACvAC5AL0AAqwAuAC6AAKsALoArQACuwCwAK8AArsArwC8AAKyAL4AuAACsgC4AKwAAq4AsQC3AAKuALcAswACugC8" +
            "AK8AAroArwCtAALBALUAsAACwQCwALsAArQAtgDDAAK0AMMAvwACwADCAL0AAsAAvQC5AALEAMUAxgADxwDIAMkAA8oAywDMAAPN" +
            "AM4AzwAD0ADRANIAA9MA1ADVAAPWANcA2AAD2QDaANsAA8oAxADGAAPKAMYAywADxQDHAMkAA8UAyQDGAAPIAM0AzwADyADPAMkA" +
            "A84AzADLAAPOAMsAzwAD1gDKAMwAA9YAzADXAAPNANkA2wADzQDbAM4AA9oA2ADXAAPaANcA2wAD0ADWANgAA9AA2ADRAAPZANMA" +
            "1QAD2QDVANoAA9QA0gDRAAPUANEA1QADxADQANIAA8QA0gDFAAPTAMgAxwAD0wDHANQAA8oA1gDQAAPKANAAxAADxgDJAM8AA8YA" +
            "zwDLAAPSANQAxwAD0gDHAMUAA9kAzQDIAAPZAMgA0wADzADOANsAA8wA2wDXAAPYANoA1QAD2ADVANEAA9wA3QDeAAPfAOAA4QAD" +
            "4gDjAOQAA+UA5gDnAAPoAOkA6gAD6wDsAO0AA+4A7wDwAAPxAPIA8wAD4gDcAN4AA+IA3gDjAAPdAN8A4QAD3QDhAN4AA+AA5QDn" +
            "AAPgAOcA4QAD5gDkAOMAA+YA4wDnAAPuAOIA5AAD7gDkAO8AA+UA8QDzAAPlAPMA5gAD8gDwAO8AA/IA7wDzAAPoAO4A8AAD6ADw" +
            "AOkAA/EA6wDtAAPxAO0A8gAD7ADqAOkAA+wA6QDtAAPcAOgA6gAD3ADqAN0AA+sA4ADfAAPrAN8A7AAD4gDuAOgAA+IA6ADcAAPe" +
            "AOEA5wAD3gDnAOMAA+oA7ADfAAPqAN8A3QAD8QDlAOAAA/EA4ADrAAPkAOYA8wAD5ADzAO8AA/AA8gDtAAPwAO0A6QAD9AD1APYA" +
            "APQA9gD3AAD1APgA+QAA9QD5APYAAPgA+gD7AAD4APsA+QAA+gD8AP0AAPoA/QD7AAD8AP4A/wAA/AD/AP0AAP4AAAEBAQD+AAEB" +
            "/wAAAAECAQMBAAABAwEBAQD3APYABAEA9wAEAQUBAPYA+QAGAQD2AAYBBAEA+QD7AAcBAPkABwEGAQD7AP0ACAEA+wAIAQcBAP0A" +
            "/wAJAQD9AAkBCAEA/wABAQoBAP8ACgEJAQABAQMBCwEAAQELAQoBAAUBBAEMAQAFAQwBDQEABAEGAQ4BAAQBDgEMAQAGAQcBDwEA" +
            "BgEPAQ4BAAcBCAEQAQAHARABDwEACAEJAREBAAgBEQEQAQAJAQoBEgEACQESAREBAAoBCwETAQAKARMBEgEADQEMARQBAA0BFAEV" +
            "AQAMAQ4BFgEADAEWARQBAA4BDwEXAQAOARcBFgEADwEQARgBAA8BGAEXAQAQAREBGQEAEAEZARgBABEBEgEaAQARARoBGQEAEgET" +
            "ARsBABIBGwEaAQAVARQBHAEAFQEcAR0BABQBFgEeAQAUAR4BHAEAFgEXAR8BABYBHwEeAQAXARgBIAEAFwEgAR8BABgBGQEhAQAY" +
            "ASEBIAEAGQEaASIBABkBIgEhAQAaARsBIwEAGgEjASIBAB0BHAEkAQAdASQBJQEAHAEeASYBABwBJgEkAQAeAR8BJwEAHgEnASYB" +
            "AB8BIAEoAQAfASgBJwEAIAEhASkBACABKQEoAQAhASIBKgEAIQEqASkBACIBIwErAQAiASsBKgEAJQEkASwBACUBLAEtAQAkASYB" +
            "LgEAJAEuASwBACYBJwEvAQAmAS8BLgEAJwEoATABACcBMAEvAQAoASkBMQEAKAExATABACkBKgEyAQApATIBMQEAKgErATMBACoB" +
            "MwEyAQD0AAIBAAEAAAH+APwAAPwA+gD4AAD4APUA9AAA9AAAAfwAAPwA+AD0AAAzAS0BLAEALAEuAS8BAC8BMAExAQAxATIBMwEA" +
            "MwEsAS8BAC8BMQEzAQACAfQA9wACAgH3AAMBAgMB9wAFAQIDAQUBCwECCwEFAQ0BAgsBDQETAQITAQ0BFQECEwEVARsBAhsBFQEd" +
            "AQIbAR0BIwECIwEdASUBAiMBJQErAQIrASUBLQECKwEtATMBAjQBNQE2AQA3ATgBOQEAOgE7ATwBAD0BPgE/AQBAAUEBQgEAQwFE" +
            "AUUBAEYBRwFIAQBJAUoBSwEAOgE0ATYBADoBNgE7AQA1ATcBOQEANQE5ATYBADgBPQE/AQA4AT8BOQEAPgE8ATsBAD4BOwE/AQBG" +
            "AToBPAEARgE8AUcBAD0BSQFLAQA9AUsBPgEASgFIAUcBAEoBRwFLAQBAAUYBSAEAQAFIAUEBAEkBQwFFAQBJAUUBSgEARAFCAUEB" +
            "AEQBQQFFAQA0AUABQgEANAFCATUBAEMBOAE3AQBDATcBRAEAOgFGAUABADoBQAE0AQA2ATkBPwEANgE/ATsBAEIBRAE3AQBCATcB" +
            "NQEASQE9ATgBAEkBOAFDAQA8AT4BSwEAPAFLAUcBAEgBSgFFAQBIAUUBQQEATAFNAU4BAE8BUAFRAQBSAVMBVAEAVQFWAVcBAFgB" +
            "WQFaAQBbAVwBXQEAXgFfAWABAGEBYgFjAQBSAUwBTgEAUgFOAVMBAE0BTwFRAQBNAVEBTgEAUAFVAVcBAFABVwFRAQBWAVQBUwEA" +
            "VgFTAVcBAF4BUgFUAQBeAVQBXwEAVQFhAWMBAFUBYwFWAQBiAWABXwEAYgFfAWMBAFgBXgFgAQBYAWABWQEAYQFbAV0BAGEBXQFi" +
            "AQBcAVoBWQEAXAFZAV0BAEwBWAFaAQBMAVoBTQEAWwFQAU8BAFsBTwFcAQBSAV4BWAEAUgFYAUwBAE4BUQFXAQBOAVcBUwEAWgFc" +
            "AU8BAFoBTwFNAQBhAVUBUAEAYQFQAVsBAFQBVgFjAQBUAWMBXwEAYAFiAV0BAGABXQFZAQBkAWUBZgEEZAFmAWcBBGcBZgFoAQRn" +
            "AWgBaQEEaQFoAWoBBGkBagFrAQRrAWoBZQEEawFlAWQBBGcBaQFrAQRnAWsBZAEEaAFmAWUBBGgBZQFqAQRsAW0BbgEEbAFuAW8B" +
            "BG8BbgFwAQRvAXABcQEEcQFwAXIBBHEBcgFzAQRzAXIBbQEEcwFtAWwBBG8BcQFzAQRvAXMBbAEEcAFuAW0BBHABbQFyAQR0AXUB" +
            "dgECdwF4AXkBAnoBewF8AQJ9AX4BfwECgAGBAYIBAoMBhAGFAQKGAYcBiAECiQGKAYsBAnoBdAF2AQJ6AXYBewECdQF3AXkBAnUB" +
            "eQF2AQJ4AX0BfwECeAF/AXkBAn4BfAF7AQJ+AXsBfwEChgF6AXwBAoYBfAGHAQJ9AYkBiwECfQGLAX4BAooBiAGHAQKKAYcBiwEC" +
            "gAGGAYgBAoABiAGBAQKJAYMBhQECiQGFAYoBAoQBggGBAQKEAYEBhQECdAGAAYIBAnQBggF1AQKDAXgBdwECgwF3AYQBAnoBhgGA" +
            "AQJ6AYABdAECdgF5AX8BAnYBfwF7AQKCAYQBdwECggF3AXUBAokBfQF4AQKJAXgBgwECfAF+AYsBAnwBiwGHAQKIAYoBhQECiAGF" +
            "AYEBAowBjQGOAQKPAZABkQECkgGTAZQBApUBlgGXAQKYAZkBmgECmwGcAZ0BAp4BnwGgAQKhAaIBowECkgGMAY4BApIBjgGTAQKN" +
            "AY8BkQECjQGRAY4BApABlQGXAQKQAZcBkQEClgGUAZMBApYBkwGXAQKeAZIBlAECngGUAZ8BApUBoQGjAQKVAaMBlgECogGgAZ8B" +
            "AqIBnwGjAQKYAZ4BoAECmAGgAZkBAqEBmwGdAQKhAZ0BogECnAGaAZkBApwBmQGdAQKMAZgBmgECjAGaAY0BApsBkAGPAQKbAY8B" +
            "nAECkgGeAZgBApIBmAGMAQKOAZEBlwECjgGXAZMBApoBnAGPAQKaAY8BjQECoQGVAZABAqEBkAGbAQKUAZYBowEClAGjAZ8BAqAB" +
            "ogGdAQKgAZ0BmQECpAGlAaYBAqcBqAGpAQKqAasBrAECrQGuAa8BArABsQGyAQKzAbQBtQECtgG3AbgBArkBugG7AQKqAaQBpgEC" +
            "qgGmAasBAqUBpwGpAQKlAakBpgECqAGtAa8BAqgBrwGpAQKuAawBqwECrgGrAa8BArYBqgGsAQK2AawBtwECrQG5AbsBAq0BuwGu" +
            "AQK6AbgBtwECugG3AbsBArABtgG4AQKwAbgBsQECuQGzAbUBArkBtQG6AQK0AbIBsQECtAGxAbUBAqQBsAGyAQKkAbIBpQECswGo" +
            "AacBArMBpwG0AQKqAbYBsAECqgGwAaQBAqYBqQGvAQKmAa8BqwECsgG0AacBArIBpwGlAQK5Aa0BqAECuQGoAbMBAqwBrgG7AQKs" +
            "AbsBtwECuAG6AbUBArgBtQGxAQK8Ab0BvgECvAG+Ab8BAr8BvgHAAQK/AcABwQECwQHAAcIBAsEBwgHDAQLDAcIBvQECwwG9AbwB" +
            "Ar8BwQHDAQK/AcMBvAECwAG+Ab0BAsABvQHCAQLEAcUBxgECxAHGAccBAscBxgHIAQLHAcgByQECyQHIAcoBAskBygHLAQLLAcoB" +
            "xQECywHFAcQBAscByQHLAQLHAcsBxAECyAHGAcUBAsgBxQHKAQLMAc0BzgEFzwHQAdEBBdIB0wHUAQXVAdYB1wEF2AHZAdoBBdsB" +
            "3AHdAQXeAd8B4AEF4QHiAeMBBdIBzAHOAQXSAc4B0wEFzQHPAdEBBc0B0QHOAQXQAdUB1wEF0AHXAdEBBdYB1AHTAQXWAdMB1wEF" +
            "3gHSAdQBBd4B1AHfAQXVAeEB4wEF1QHjAdYBBeIB4AHfAQXiAd8B4wEF2AHeAeABBdgB4AHZAQXhAdsB3QEF4QHdAeIBBdwB2gHZ" +
            "AQXcAdkB3QEFzAHYAdoBBcwB2gHNAQXbAdABzwEF2wHPAdwBBdIB3gHYAQXSAdgBzAEFzgHRAdcBBc4B1wHTAQXaAdwBzwEF2gHP" +
            "Ac0BBeEB1QHQAQXhAdAB2wEF1AHWAeMBBdQB4wHfAQXgAeIB3QEF4AHdAdkBBeQB5QHmAQXnAegB6QEF6gHrAewBBe0B7gHvAQXw" +
            "AfEB8gEF8wH0AfUBBfYB9wH4AQX5AfoB+wEF6gHkAeYBBeoB5gHrAQXlAecB6QEF5QHpAeYBBegB7QHvAQXoAe8B6QEF7gHsAesB" +
            "Be4B6wHvAQX2AeoB7AEF9gHsAfcBBe0B+QH7AQXtAfsB7gEF+gH4AfcBBfoB9wH7AQXwAfYB+AEF8AH4AfEBBfkB8wH1AQX5AfUB" +
            "+gEF9AHyAfEBBfQB8QH1AQXkAfAB8gEF5AHyAeUBBfMB6AHnAQXzAecB9AEF6gH2AfABBeoB8AHkAQXmAekB7wEF5gHvAesBBfIB" +
            "9AHnAQXyAecB5QEF+QHtAegBBfkB6AHzAQXsAe4B+wEF7AH7AfcBBfgB+gH1AQX4AfUB8QEF/AH9Af4BBvwB/gH/AQYAAgECAgIG" +
            "AAICAgMCBgQCAwIFAgYEAgUCBgIGBwIIAgkCBgcCCQIKAgYLAgwCDQIGCwINAg4CBv0BDwIQAgb9ARAC/gEGEQIAAgMCBhECAwIE" +
            "AgYSAhMCFAIGEgIUAhUCBhYCFwITAgYWAhMCEgIGDAIYAhkCBgwCGQINAgYDAgICGgIGAwIaAgUCBg8CGwIcAgYPAhwCEAIGHQIR" +
            "AgQCBh0CBAIeAgYJAh8CIAIGCQIgAiECBiICFgISAgYiAhICIwIGGAIkAiUCBhgCJQIZAgYTAgoCJgIGEwImAhQCBhsCJwIoAgYb" +
            "AigCHAIGKQIdAh4CBikCHgIqAgYrAiMCLAIGKwIsAi0CBi4CIgIjAgYuAiMCKwIGJAIvAjACBiQCMAIlAgYfAioCMQIGHwIxAiAC" +
            "BicCMgIzAgYnAjMCKAIGNAIpAioCBjQCKgIfAgYqAh4CNQIGKgI1AjECBgECLgIrAgYBAisCAgIGLwI2AjcCBi8CNwIwAgYCAisC" +
            "LQIGAgItAhoCBh4CBAIGAgYeAgYCNQIGCAI0Ah8CBggCHwIJAgYXAgcCCgIGFwIKAhMCBjICCwIOAgYyAg4CMwIGCgIJAiECBgoC" +
            "IQImAgYjAhICFQIGIwIVAiwCBjYC/AH/AQY2Av8BNwIGCAI2Ai8CBggCLwI0AgYHAvwBNgIGBwI2AggCBiUCMAI3AgY3Av8B/gEG" +
            "/gEQAhwCBhwCKAIzAgYzAg4CDQIGDQIZAiUCBiUCNwL+AQb+ARwCMwIGMwINAiUCBv4BMwIlAgY0Ai8CJAIGNAIkAikCBikCJAIY" +
            "AgYpAhgCHQIGHQIYAgwCBh0CDAIRAgYRAgwCCwIGEQILAgACBgACCwIyAgYAAjICAQIGAQIyAicCBgECJwIuAgYuAicCGwIGLgIb" +
            "AiICBiICGwIPAgYiAg8CFgIGFgIPAv0BBhYC/QEXAgYXAv0B/AEGFwL8AQcCBiECIAI4AgchAjgCOQIHIAIxAjoCByACOgI4Agc7" +
            "AjkCOAIHOAI6AjwCBzwCPQI+Agc+Aj8CQAIHQAJBAkICB0ICQwI7Agc7AjgCPAIHPAI+AkACB0ACQgI7Agc8AkACOwIHMQI1AjwC" +
            "BzECPAI6Agc1AgYCPQIHNQI9AjwCBwYCBQI+AgcGAj4CPQIHBQIaAj8CBwUCPwI+AgcaAi0CQAIHGgJAAj8CBy0CLAJBAgctAkEC" +
            "QAIHLAIVAkICBywCQgJBAgcVAhQCQwIHFQJDAkICBxQCJgI7AgcUAjsCQwIHJgIhAjkCByYCOQI7AgdEAkUCRgIGRAJGAkcCBkgC" +
            "SQJKAgZIAkoCSwIGTAJNAk4CBkwCTgJPAgZQAlECUgIGUAJSAlMCBlQCVQJWAgZUAlYCVwIGWAJZAloCBlgCWgJbAgZFAlwCXQIG" +
            "RQJdAkYCBl4CSAJLAgZeAksCXwIGRwJGAmACBkcCYAJhAgZiAmMCZAIGYgJkAmUCBlUCZgJMAgZVAkwCVgIGTQJYAlsCBk0CWwJO" +
            "AgZcAmcCaAIGXAJoAl0CBmkCXgJfAgZpAl8CagIGawJsAm0CBmsCbQJuAgZvAmICZQIGbwJlAnACBmYCcQJNAgZmAk0CTAIGRgJd" +
            "AnICBkYCcgJgAgZnAnMCawIGZwJrAmgCBnQCaQJqAgZ0AmoCdQIGVwJWAnYCBlcCdgJ3AgZ4Am8CcAIGeAJwAnkCBnECegJYAgZx" +
            "AlgCTQIGbAJXAncCBmwCdwJtAgZzAnsCbAIGcwJsAmsCBnwCdAJ1AgZ8AnUCfQIGaAJrAm4CBmgCbgJ+AgZJAngCeQIGSQJ5AkoC" +
            "BnoCfwJZAgZ6AlkCWAIGVgJMAk8CBlYCTwJ2AgZRAnwCfQIGUQJ9AlICBmMCUAJTAgZjAlMCZAIGewJUAlcCBnsCVwJsAgZdAmgC" +
            "fgIGXQJ+AnICBlkCRwJhAgZZAmECWgIGfwJEAkcCBn8CRwJZAgZTAlICfQIGfQJ1AmoCBmoCXwJLAgZLAkoCeQIGeQJwAmUCBmUC" +
            "ZAJTAgZTAn0CagIGagJLAnkCBnkCZQJTAgZqAnkCUwIGUQJ/AnoCBlECegJ8AgZQAkQCfwIGUAJ/AlECBnwCegJxAgZ8AnECdAIG" +
            "dAJxAmYCBnQCZgJpAgZpAmYCVQIGaQJVAl4CBl4CVQJUAgZeAlQCSAIGSAJUAnsCBkgCewJJAgZJAnsCcwIGSQJzAngCBngCcwJn" +
            "AgZ4AmcCbwIGbwJnAlwCBm8CXAJiAgZiAlwCRQIGYgJFAmMCBmMCRQJEAgZjAkQCUAIGWwJaAoACB1sCgAKBAgdaAmECggIHWgKC" +
            "AoACB4MCgQKAAgeAAoIChAIHhAKFAoYCB4YChwKIAgeIAokCigIHigKLAoMCB4MCgAKEAgeEAoYCiAIHiAKKAoMCB4QCiAKDAgdh" +
            "AmAChAIHYQKEAoICB2ACcgKFAgdgAoUChAIHcgJ+AoYCB3IChgKFAgd+Am4ChwIHfgKHAoYCB24CbQKIAgduAogChwIHbQJ3AokC" +
            "B20CiQKIAgd3AnYCigIHdwKKAokCB3YCTwKLAgd2AosCigIHTwJOAoMCB08CgwKLAgdOAlsCgQIHTgKBAoMCB4wCjQKOAgaMAo4C" +
            "jwIGkAKRApICBpACkgKTAgaUApUClgIGlAKWApcCBpgCmQKaAgaYApoCmwIGnAKdAp4CBpwCngKfAgagAqECogIGoAKiAqMCBo0C" +
            "pAKlAgaNAqUCjgIGpgKQApMCBqYCkwKnAgaoAqkCqgIGqAKqAqsCBp0CrAKtAgadAq0CngIGlQKrAq4CBpUCrgKWAgakAq8CsAIG" +
            "pAKwAqUCBrECpgKnAgaxAqcCsgIGsgKnArMCBrICswK0Aga1AqgCqwIGtQKrApUCBqwCtgK3AgasArcCrQIGrwK4ArkCBq8CuQKw" +
            "Aga6ArECsgIGugKyAqECBqoCmwK7AgaqArsCvAIGvQK1ApUCBr0ClQKUAga2Ar4CvwIGtgK/ArcCBqcCkwLAAganAsACswIGuALB" +
            "AsICBrgCwgK5AgbDAroCoQIGwwKhAqACBpMCkgLEAgaTAsQCwAIGkQK9ApQCBpEClAKSAga+AsUCxgIGvgLGAr8CBqsCqgK8Agar" +
            "ArwCrgIGkgKUApcCBpIClwLEAgaZAsMCoAIGmQKgApoCBqECsgK0AgahArQCogIGqQKYApsCBqkCmwKqAgbBApwCnwIGwQKfAsIC" +
            "BpoCoAKjAgaaAqMCxwIGmwKaAscCBpsCxwK7AgbFAowCjwIGxQKPAsYCBpkCxQK+AgaZAr4CwwIGmAKMAsUCBpgCxQKZAga3Ar8C" +
            "xgIGxgKPAo4CBo4CpQKwAgawArkCwgIGwgKfAp4CBp4CrQK3Aga3AsYCjgIGjgKwAsICBsICngK3AgaOAsICtwIGwwK+ArYCBsMC" +
            "tgK6Aga6ArYCrAIGugKsArECBrECrAKdAgaxAp0CpgIGpgKdApwCBqYCnAKQAgaQApwCwQIGkALBApECBpECwQK4AgaRArgCvQIG" +
            "vQK4Aq8CBr0CrwK1Aga1Aq8CpAIGtQKkAqgCBqgCpAKNAgaoAo0CqQIGqQKNAowCBqkCjAKYAgbHAqMCyAIHxwLIAskCB6MCogLK" +
            "AgejAsoCyAIHywLJAsgCB8gCygLMAgfMAs0CzgIHzgLPAtACB9AC0QLSAgfSAtMCywIHywLIAswCB8wCzgLQAgfQAtICywIHzALQ" +
            "AssCB6ICtALMAgeiAswCygIHtAKzAs0CB7QCzQLMAgezAsACzgIHswLOAs0CB8ACxALPAgfAAs8CzgIHxAKXAtACB8QC0ALPAgeX" +
            "ApYC0QIHlwLRAtACB5YCrgLSAgeWAtIC0QIHrgK8AtMCB64C0wLSAge8ArsCywIHvALLAtMCB7sCxwLJAge7AskCywIH1ALVAtYC" +
            "BtQC1gLXAgbYAtkC2gIG2ALaAtsCBtwC1wLdAgbcAt0C3gIG3wLgAuECBt8C4QLiAgbjAuQC5QIG4wLlAuYCBucC6ALpAgbnAukC" +
            "6gIG1QLrAuwCBtUC7ALWAgbtAtgC2wIG7QLbAu4CBu8C8ALxAgbvAvEC8gIG8wL0AvUCBvMC9QL2AgbkAvcC+AIG5AL4AuUCBusC" +
            "+QL6AgbrAvoC7AIG+wLtAu4CBvsC7gL8AgbXAtYC/QIG1wL9At0CBv4C8wL2Agb+AvYC/wIG9wIAA+cCBvcC5wL4AgbwAuYCAQMG" +
            "8AIBA/ECBvkCAgPvAgb5Au8C+gIGAwP7AvwCBgMD/AIEAwb4AucC6gIG+ALqAgUDBgYD/gL/AgYGA/8CBwMGAAMIA+gCBgAD6ALn" +
            "AgYCAwkD8AIGAgPwAu8CBgoDAwMEAwYKAwQDCwMG1gLsAgwDBtYCDAP9AgbZAgYDBwMG2QIHA9oCBggDDQPcAgYIA9wC6AIG7AL6" +
            "Ag4DBuwCDgMMAwboAtwC3gIG6ALeAukCBuACCgMLAwbgAgsD4QIG5QL4AgUDBuUCBQMPAwb0At8C4gIG9ALiAvUCBgkD4wLmAgYJ" +
            "A+YC8AIG5gLlAg8DBuYCDwMBAwb6Au8C8gIG+gLyAg4DBg0D1ALXAgYNA9cC3AIG4gLhAgsDBgsDBAP8Agb8Au4C2wIG2wLaAgcD" +
            "BgcD/wL2Agb2AvUC4gIG4gILA/wCBvwC2wIHAwYHA/YC4gIG/AIHA+ICBuACDQMIAwbgAggDCgMG3wLUAg0DBt8CDQPgAgYKAwgD" +
            "AAMGCgMAAwMDBgMDAAP3AgYDA/cC+wIG+wL3AuQCBvsC5ALtAgbtAuQC4wIG7QLjAtgCBtgC4wIJAwbYAgkD2QIG2QIJAwIDBtkC" +
            "AgMGAwYGAwID+QIGBgP5Av4CBv4C+QLrAgb+AusC8wIG8wLrAtUCBvMC1QL0Agb0AtUC1AIG9ALUAt8CBt4C3QIQAwfeAhADEQMH" +
            "6QLeAhEDB+kCEQMSAwcTAxIDEQMHEQMQAxQDBxQDFQMWAwcWAxcDGAMHGAMZAxoDBxoDGwMTAwcTAxEDFAMHFAMWAxgDBxgDGgMT" +
            "AwcUAxgDEwMH3QL9AhQDB90CFAMQAwf9AgwDFQMH/QIVAxQDBwwDDgMWAwcMAxYDFQMHDgPyAhcDBw4DFwMWAwfyAvECGAMH8gIY" +
            "AxcDB/ECAQMZAwfxAhkDGAMHAQMPAxoDBwEDGgMZAwcPAwUDGwMHDwMbAxoDBwUD6gITAwcFAxMDGwMH6gLpAhIDB+oCEgMTAwc=";
    }
}
