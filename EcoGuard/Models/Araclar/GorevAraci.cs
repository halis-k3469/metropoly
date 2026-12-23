using System;
using System.Collections.Generic;
using System.Drawing;
using EcoGuard.Models.Yapilar;

namespace EcoGuard.Models.Araclar
{
    public enum GorevAraciTipi
    {
        PolisDevriye,
        ItfaiyeKamyonu
    }

    public enum GorevAraciDurumu
    {
        MerkezdeBekliyor,
        Devriyede,
        YanginaGidiyor,
        YanginSonduruyor,
        MerkezeDonuyor
    }

    /// <summary>
    /// Polis Devriye Aracı ve İtfaiye Kamyonu için gerçek zamanlı rota takip ve görev yapay zekâsı sınıfı.
    /// - Polis aracı: 1 dakikada bir Polis Merkezinin yetki sınırları içindeki yollarda devriye atıp merkeze döner.
    /// - İtfaiye aracı: Yalnızca yangın çıkan evlere yoldan gidip yangın sönene kadar evin yanında duraklar ve merkeze döner.
    /// Üye 1 sorumluluk alanı.
    /// </summary>
    public class GorevAraci
    {
        public GorevAraciTipi Tip { get; private set; }
        public GorevAraciDurumu Durum { get; private set; }
        public Yapi MerkezBina { get; private set; }
        public Yapi HedefYananBina { get; private set; }

        private List<Point> aktifRota;
        private List<Point> gidisRotasiKaydi;
        private int rotaIndeksi;
        private float kareIlerlemesi;

        public float AnlikSatir { get; private set; }
        public float AnlikSutun { get; private set; }
        public float BaktigiSatirYonu { get; private set; }
        public float BaktigiSutunYonu { get; private set; }

        public bool SahadaAktifMi
        {
            get { return Durum != GorevAraciDurumu.MerkezdeBekliyor; }
        }

        public GorevAraci(GorevAraciTipi tip, Yapi merkezBina)
        {
            this.Tip = tip;
            this.MerkezBina = merkezBina;
            this.Durum = GorevAraciDurumu.MerkezdeBekliyor;
            this.aktifRota = new List<Point>();
            this.gidisRotasiKaydi = new List<Point>();
            this.AnlikSatir = merkezBina.Satir;
            this.AnlikSutun = merkezBina.Sutun;
            this.BaktigiSatirYonu = 0f;
            this.BaktigiSutunYonu = 1f;
        }

        /// <summary>
        /// Polis aracını yetki sınırları içindeki tam tur devriye rotasına (merkezden çıkıp merkeze dönen) başlatır.
        /// </summary>
        public void PolisDevriyesiBaslat(List<Point> tamDevriyeRotasi)
        {
            if (tamDevriyeRotasi == null || tamDevriyeRotasi.Count < 2) return;

            aktifRota = new List<Point>(tamDevriyeRotasi);
            rotaIndeksi = 0;
            kareIlerlemesi = 0f;
            AnlikSatir = aktifRota[0].X;
            AnlikSutun = aktifRota[0].Y;
            Durum = GorevAraciDurumu.Devriyede;
        }

        /// <summary>
        /// İtfaiye aracını yanan eve giden yol rotasıyla acil göreve çıkarır.
        /// </summary>
        public void YanginGoreviBaslat(Yapi yananEv, List<Point> gidisRotasi)
        {
            if (yananEv == null || gidisRotasi == null || gidisRotasi.Count == 0) return;

            HedefYananBina = yananEv;
            aktifRota = new List<Point>(gidisRotasi);
            gidisRotasiKaydi = new List<Point>(gidisRotasi);
            rotaIndeksi = 0;
            kareIlerlemesi = 0f;
            AnlikSatir = aktifRota[0].X;
            AnlikSutun = aktifRota[0].Y;
            Durum = GorevAraciDurumu.YanginaGidiyor;
        }

        /// <summary>
        /// Her animasyon adımında aracın hareketini, yangın söndürme duraklamasını ve merkeze dönüşünü
        /// gerçek geçen süreye (deltaTime, saniye) göre günceller.
        /// Yangın söndürüldüğü anda bildirim mesajı üretmek için yanginSondu = true döner.
        /// </summary>
        public void AdimGuncelle(float deltaTime, out bool yanginSondu, out Yapi sonenBina)
        {
            yanginSondu = false;
            sonenBina = null;

            if (Durum == GorevAraciDurumu.MerkezdeBekliyor) return;
            if (deltaTime <= 0f) return;

            // İtfaiye aracı yanan evin yanına ulaştıysa yangın sönene kadar orada duraklar!
            if (Durum == GorevAraciDurumu.YanginSonduruyor)
            {
                if (HedefYananBina == null || !HedefYananBina.YanginVarMi)
                {
                    MerkezeDonuseGec();
                    return;
                }

                // Evin yönüne dönük durarak basınçlı su sıkar (~3.75 saniyede söndürür; 90ms'de 2.4 -> ~26.7/sn)
                BaktigiSatirYonu = HedefYananBina.Satir - AnlikSatir;
                BaktigiSutunYonu = HedefYananBina.Sutun - AnlikSutun;

                if (HedefYananBina.YanginSondurAdimi(26.67 * deltaTime))
                {
                    yanginSondu = true;
                    sonenBina = HedefYananBina;
                    MerkezeDonuseGec();
                }
                return;
            }

            // Rota üzerinde pürüzsüz ilerleme
            if (aktifRota == null || aktifRota.Count <= 1 || rotaIndeksi >= aktifRota.Count - 1)
            {
                if (Durum == GorevAraciDurumu.YanginaGidiyor)
                {
                    Durum = GorevAraciDurumu.YanginSonduruyor;
                }
                else
                {
                    // Devriye veya merkeze dönüş tamamlandı -> garaja gir
                    Durum = GorevAraciDurumu.MerkezdeBekliyor;
                    HedefYananBina = null;
                    AnlikSatir = MerkezBina.Satir;
                    AnlikSutun = MerkezBina.Sutun;
                }
                return;
            }

            // İtfaiye acil araç olduğu için hızlı (3.11 birim/sn); polis devriyesi normal şehir aracı hızında (0.68 birim/sn)
            float hizSaniyede = (Tip == GorevAraciTipi.ItfaiyeKamyonu) ? (0.28f / 0.090f) : 0.68f;
            kareIlerlemesi += hizSaniyede * deltaTime;

            while (kareIlerlemesi >= 1.0f && rotaIndeksi < aktifRota.Count - 1)
            {
                kareIlerlemesi -= 1.0f;
                rotaIndeksi++;
            }

            if (rotaIndeksi >= aktifRota.Count - 1)
            {
                Point son = aktifRota[aktifRota.Count - 1];
                AnlikSatir = son.X;
                AnlikSutun = son.Y;

                if (Durum == GorevAraciDurumu.YanginaGidiyor)
                {
                    Durum = GorevAraciDurumu.YanginSonduruyor;
                }
                else
                {
                    Durum = GorevAraciDurumu.MerkezdeBekliyor;
                    HedefYananBina = null;
                }
                return;
            }

            Point pA = aktifRota[rotaIndeksi];
            Point pB = aktifRota[rotaIndeksi + 1];
            BaktigiSatirYonu = pB.X - pA.X;
            BaktigiSutunYonu = pB.Y - pA.Y;
            AnlikSatir = pA.X + (pB.X - pA.X) * kareIlerlemesi;
            AnlikSutun = pA.Y + (pB.Y - pA.Y) * kareIlerlemesi;
        }

        private void MerkezeDonuseGec()
        {
            List<Point> tersRota = new List<Point>(gidisRotasiKaydi);
            tersRota.Reverse();
            aktifRota = tersRota;
            rotaIndeksi = 0;
            kareIlerlemesi = 0f;
            HedefYananBina = null;

            if (aktifRota.Count <= 1)
            {
                Durum = GorevAraciDurumu.MerkezdeBekliyor;
                AnlikSatir = MerkezBina.Satir;
                AnlikSutun = MerkezBina.Sutun;
            }
            else
            {
                Durum = GorevAraciDurumu.MerkezeDonuyor;
            }
        }
    }
}
