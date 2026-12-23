using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using EcoGuard.Models.Yapilar;

namespace EcoGuard.Engine
{
    /// <summary>
    /// Assets/Plugins/*.json dosyalarından özel binaları yükleyen veri güdümlü eklenti kataloğu.
    /// </summary>
    public static class PluginKatalogu
    {
        private static readonly List<PluginBinaTanimi> tanimlar = new List<PluginBinaTanimi>();
        private static bool yuklendi;

        public static IReadOnlyList<PluginBinaTanimi> Tanimlar
        {
            get
            {
                if (!yuklendi) YenidenYukle();
                return tanimlar;
            }
        }

        public static string PluginKlasorYolu
        {
            get { return Path.Combine(AppContext.BaseDirectory, "Assets", "Plugins"); }
        }

        public static void YenidenYukle()
        {
            tanimlar.Clear();
            yuklendi = true;

            string klasor = PluginKlasorYolu;
            if (!Directory.Exists(klasor)) return;

            JsonSerializerOptions opt = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            string[] dosyalar = Directory.GetFiles(klasor, "*.json");
            foreach (string dosya in dosyalar)
            {
                try
                {
                    string json = File.ReadAllText(dosya);
                    List<PluginBinaTanimi> liste = JsonSerializer.Deserialize<List<PluginBinaTanimi>>(json, opt);
                    if (liste != null)
                    {
                        foreach (PluginBinaTanimi t in liste)
                        {
                            if (t == null || string.IsNullOrEmpty(t.Id)) continue;
                            if (t.BoyutSatir <= 0) t.BoyutSatir = 1;
                            if (t.BoyutSutun <= 0) t.BoyutSutun = 1;
                            tanimlar.Add(t);
                        }
                    }
                }
                catch
                {
                    // Hatalı JSON dosyaları oyunu durdurmasın, atlanır.
                }
            }
        }

        public static PluginBinaTanimi Bul(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (!yuklendi) YenidenYukle();
            for (int i = 0; i < tanimlar.Count; i++)
            {
                if (string.Equals(tanimlar[i].Id, id, StringComparison.OrdinalIgnoreCase))
                    return tanimlar[i];
            }
            return null;
        }
    }
}
