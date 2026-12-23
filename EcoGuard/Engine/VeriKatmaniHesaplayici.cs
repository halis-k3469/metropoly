using System;
using System.Collections.Generic;
using EcoGuard.Models;
using EcoGuard.Models.Interfaces;
using EcoGuard.Models.Yapilar;

namespace EcoGuard.Engine
{
    /// <summary>
    /// TheoTown / Cities: Skylines tarzı veri katmanları (Su, Kirlilik, Arazi Değeri, Trafik, Güvenlik Kapsama)
    /// için 80x80 normalize (0..1) ısı haritası matrisi üretir.
    /// </summary>
    public static class VeriKatmaniHesaplayici
    {
        public static string KatmanAdi(VeriKatmani katman)
        {
            switch (katman)
            {
                case VeriKatmani.Su: return "Su Ağı";
                case VeriKatmani.Kirlilik: return "Kirlilik";
                case VeriKatmani.AraziDegeri: return "Arazi Değeri";
                case VeriKatmani.Trafik: return "Trafik";
                case VeriKatmani.GuvenlikKapsama: return "Güvenlik";
                default: return "Katman Yok";
            }
        }

        public static VeriKatmani SonrakiKatman(VeriKatmani mevcut)
        {
            int sonraki = ((int)mevcut + 1) % 6;
            return (VeriKatmani)sonraki;
        }

        public static float[,] Hesapla(SehirMotoru motor, VeriKatmani katman)
        {
            int n = Sabitler.HARITA_SATIR;
            float[,] veri = new float[n, n];
            if (motor == null || katman == VeriKatmani.Yok) return veri;

            List<Yapi> yapilar = motor.TumYapilariGetir();

            if (katman == VeriKatmani.Su)
            {
                for (int r = 0; r < n; r++)
                {
                    for (int c = 0; c < n; c++)
                    {
                        if (motor.BoruVarMi(r, c))
                        {
                            veri[r, c] = Math.Max(veri[r, c], 0.72f);
                        }
                    }
                }
                foreach (Yapi y in yapilar)
                {
                    if (y is SuPompasi)
                    {
                        DaireEkle(veri, n, y.Satir, y.Sutun, 7, 1.0f);
                    }
                    else
                    {
                        float deger = y.SuyaBagliMi ? 0.92f : 0.18f;
                        for (int dr = 0; dr < y.BoyutSatir; dr++)
                        {
                            for (int dc = 0; dc < y.BoyutSutun; dc++)
                            {
                                int rr = y.Satir + dr;
                                int cc = y.Sutun + dc;
                                if (rr >= 0 && rr < n && cc >= 0 && cc < n)
                                    veri[rr, cc] = Math.Max(veri[rr, cc], deger);
                            }
                        }
                    }
                }
            }
            else if (katman == VeriKatmani.Kirlilik)
            {
                for (int r = 0; r < n; r++)
                {
                    for (int c = 0; c < n; c++)
                    {
                        if (motor.YolVarMi(r, c))
                        {
                            veri[r, c] += 0.14f;
                        }
                    }
                }
                foreach (Yapi y in yapilar)
                {
                    int mr = y.Satir + y.BoyutSatir / 2;
                    int mc = y.Sutun + y.BoyutSutun / 2;
                    if (y is SanayiTesisi)
                        DaireEkle(veri, n, mr, mc, 8, 0.92f);
                    else if (y is SehirParki)
                        DaireEkle(veri, n, mr, mc, 6, -0.55f);
                    else if (y is GeriDonusumMerkezi)
                        DaireEkle(veri, n, mr, mc, 5, -0.45f);
                    else if (y is RuzgarTurbini)
                        DaireEkle(veri, n, mr, mc, 4, -0.20f);
                }
                Normalize(veri, n);
            }
            else if (katman == VeriKatmani.AraziDegeri)
            {
                for (int r = 0; r < n; r++)
                {
                    for (int c = 0; c < n; c++)
                    {
                        float baz = 0.25f;
                        int yuk = motor.YukseklikGetir(r, c);
                        if (yuk == 1) baz += 0.12f;
                        if ((motor.KuzeyDenizMi && r < 6) ||
                            (motor.GuneyDenizMi && r > n - 7) ||
                            (motor.BatiDenizMi && c < 6) ||
                            (motor.DoguDenizMi && c > n - 7))
                        {
                            baz += 0.26f;
                        }
                        if (motor.YolVarMi(r, c)) baz += 0.08f;
                        veri[r, c] = baz;
                    }
                }
                foreach (Yapi y in yapilar)
                {
                    int mr = y.Satir + y.BoyutSatir / 2;
                    int mc = y.Sutun + y.BoyutSutun / 2;
                    if (y is SehirParki) DaireEkle(veri, n, mr, mc, 7, 0.45f);
                    else if (y is SaglikVeEgitimMerkezi) DaireEkle(veri, n, mr, mc, 7, 0.38f);
                    else if (y is PolisMerkezi || y is ItfaiyeMerkezi) DaireEkle(veri, n, mr, mc, 6, 0.28f);
                    else if (y is Gokdelen) DaireEkle(veri, n, mr, mc, 4, 0.25f);
                    else if (y is SanayiTesisi) DaireEkle(veri, n, mr, mc, 7, -0.42f);
                }
                Normalize(veri, n);
            }
            else if (katman == VeriKatmani.Trafik)
            {
                for (int r = 0; r < n; r++)
                {
                    for (int c = 0; c < n; c++)
                    {
                        if (!motor.YolVarMi(r, c)) continue;
                        float yogunluk = (motor.AraziTipiGetir(r, c) == AraziTipi.CiftSeritliYol) ? 0.36f : 0.24f;
                        int komsuBina = 0;
                        int komsuYol = 0;
                        for (int dr = -2; dr <= 2; dr++)
                        {
                            for (int dc = -2; dc <= 2; dc++)
                            {
                                int rr = r + dr;
                                int cc = c + dc;
                                if (rr < 0 || rr >= n || cc < 0 || cc >= n) continue;
                                Yapi yb = motor.HaritaHucresiGetir(rr, cc);
                                if (yb != null)
                                {
                                    komsuBina += (yb is Gokdelen || yb is SanayiTesisi) ? 2 : 1;
                                }
                                if (Math.Abs(dr) + Math.Abs(dc) == 1 && motor.YolVarMi(rr, cc))
                                    komsuYol++;
                            }
                        }
                        yogunluk += komsuBina * 0.08f + (komsuYol >= 3 ? 0.16f : 0f);
                        veri[r, c] = Math.Min(1.0f, yogunluk);
                    }
                }
            }
            else if (katman == VeriKatmani.GuvenlikKapsama)
            {
                foreach (Yapi y in yapilar)
                {
                    IGuvenlikSaglayici gs = y as IGuvenlikSaglayici;
                    if (gs == null || y.DevreDisiMi) continue;
                    int mr = y.Satir + y.BoyutSatir / 2;
                    int mc = y.Sutun + y.BoyutSutun / 2;
                    int yaricap = Math.Max(4, gs.KorumaYaricapi);
                    DaireEkle(veri, n, mr, mc, yaricap, 0.90f);
                }
                Normalize(veri, n);
            }

            return veri;
        }

        private static void DaireEkle(float[,] veri, int n, int mr, int mc, int yaricap, float siddet)
        {
            int r0 = Math.Max(0, mr - yaricap);
            int r1 = Math.Min(n - 1, mr + yaricap);
            int c0 = Math.Max(0, mc - yaricap);
            int c1 = Math.Min(n - 1, mc + yaricap);
            float rMax = Math.Max(1f, yaricap);

            for (int r = r0; r <= r1; r++)
            {
                for (int c = c0; c <= c1; c++)
                {
                    float dist = (float)Math.Sqrt((r - mr) * (r - mr) + (c - mc) * (c - mc));
                    if (dist > rMax) continue;
                    float katki = (1.0f - (dist / rMax)) * siddet;
                    veri[r, c] += katki;
                }
            }
        }

        private static void Normalize(float[,] veri, int n)
        {
            for (int r = 0; r < n; r++)
            {
                for (int c = 0; c < n; c++)
                {
                    if (veri[r, c] < 0f) veri[r, c] = 0f;
                    if (veri[r, c] > 1f) veri[r, c] = 1f;
                }
            }
        }
    }
}
