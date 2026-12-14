using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Unity'nin üst menüsüne "Orman Koşusu" menüsünü ekler.
// "Kurulumu Yap" komutu: dokuları ve malzemeleri üretir, projedeki orman paketinden
// ağaç / bitki / kaya modellerini bulur, oyun sahnesini kurar ve telefon ayarlarını yapar.
public static class OrmanKurulum
{
    const string KOK = "Assets/OrmanKosusu";
    const string SAHNE = KOK + "/OrmanKosusu.unity";

    [MenuItem("Orman Koşusu/Kurulumu Yap (tek tık)", priority = 1)]
    public static void KurulumuYap()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        try
        {
            EditorUtility.DisplayProgressBar("Orman Koşusu", "Dokular hazırlanıyor...", 0.1f);
            Klasor(KOK + "/Resources"); Klasor(KOK + "/Dokular"); Klasor(KOK + "/Malzemeler"); Klasor(KOK + "/Karakter");

            var ayar = AssetDatabase.LoadAssetAtPath<OrmanAyarlar>(KOK + "/Resources/OrmanAyarlar.asset");
            if (ayar == null)
            {
                ayar = ScriptableObject.CreateInstance<OrmanAyarlar>();
                AssetDatabase.CreateAsset(ayar, KOK + "/Resources/OrmanAyarlar.asset");
            }

            Texture2D tYol = DokuKaydet("Cakil", Cakil());
            Texture2D tCimen = DokuKaydet("Cimen", Cimen());
            Texture2D tKabuk = DokuKaydet("Kabuk", Kabuk());

            EditorUtility.DisplayProgressBar("Orman Koşusu", "Malzemeler hazırlanıyor...", 0.35f);
            ayar.yol = Malzeme("Yol", Color.white, tYol, new Vector2(1.5f, 6f), 0.05f);
            ayar.cimen = Malzeme("Cimen", Color.white, tCimen, new Vector2(20f, 6f), 0.05f);
            ayar.kabuk = Malzeme("Kabuk", Color.white, tKabuk, new Vector2(1f, 2f), 0.05f);
            ayar.kaya = Malzeme("Kaya", new Color(0.52f, 0.52f, 0.5f), tYol, new Vector2(0.5f, 0.5f), 0.15f);
            ayar.yaprak = Malzeme("Yaprak", new Color(0.14f, 0.32f, 0.15f), null, Vector2.one, 0.1f);
            ayar.elma = Malzeme("Elma", new Color(0.85f, 0.12f, 0.1f), null, Vector2.one, 0.7f);
            ayar.kiyafet = Malzeme("Kiyafet", new Color(0.24f, 0.36f, 0.18f), null, Vector2.one, 0.1f);
            ayar.pantolon = Malzeme("Pantolon", new Color(0.3f, 0.22f, 0.15f), null, Vector2.one, 0.1f);
            ayar.ten = Malzeme("Ten", new Color(0.88f, 0.69f, 0.52f), null, Vector2.one, 0.3f);
            ayar.sapka = Malzeme("Sapka", new Color(0.78f, 0.63f, 0.37f), null, Vector2.one, 0.1f);
            ayar.canta = Malzeme("Canta", new Color(0.5f, 0.34f, 0.18f), null, Vector2.one, 0.1f);
            ayar.miknatis = Malzeme("Miknatis", new Color(0.2f, 0.5f, 1f), null, Vector2.one, 0.85f);
            ayar.kalkan = Malzeme("Kalkan", new Color(0.3f, 0.9f, 0.4f), null, Vector2.one, 0.85f);

            EditorUtility.DisplayProgressBar("Orman Koşusu", "Orman modelleri aranıyor...", 0.6f);
            ModelleriBul(ayar);
            EditorUtility.DisplayProgressBar("Orman Koşusu", "Bekçi karakteri hazırlanıyor...", 0.65f);
            string karakterDurum = KarakterKur(ayar);
            EditorUtility.DisplayProgressBar("Orman Koşusu", "Ağaç malzemeleri uyumlu hale getiriliyor...", 0.7f);
            MalzemeleriDonustur(ayar);
            EditorUtility.SetDirty(ayar);
            AssetDatabase.SaveAssets();

            EditorUtility.DisplayProgressBar("Orman Koşusu", "Sahne kuruluyor...", 0.8f);
            SahneKur(ayar);
            TelefonAyarlari();
            EditorUtility.ClearProgressBar();

            string mesaj =
                "Kurulum tamam!\n\n" +
                "Bulunan ağaç modeli: " + ayar.agaclar.Count + "\n" +
                "Bulunan bitki modeli: " + ayar.bitkiler.Count + "\n" +
                "Bulunan kaya modeli: " + ayar.kayalar.Count + "\n" +
                "Bulunan kütük modeli: " + ayar.kutukler.Count + "\n" +
                "Karakterler: " + karakterDurum + "\n" +
                "Uyumlu hale getirilen malzeme: " + ayar.donusHedef.Count + "\n" +
                "Görüntü sistemi: " + SistemAdi() + "\n\n" +
                (ayar.agaclar.Count == 0 ? "Orman paketi bulunamadı, basit ağaçlar kullanılacak. Paketi içe aktarıp bu komutu tekrar çalıştırın.\n\n" : "") +
                (SistemAdi() == "URP" ? "" : "UYARI: Proje 'Universal 3D' şablonuyla açılmamış görünüyor (görüntü sistemi: " + SistemAdi() + "). En iyi sonuç için Universal 3D şablonuyla yeni proje açın.\n\n") +
                "Oynamak için ekranın üstündeki ▶ (Play) düğmesine basın.";
            EditorUtility.DisplayDialog("Orman Koşusu", mesaj, "Tamam");
        }
        finally { EditorUtility.ClearProgressBar(); }
    }

    [MenuItem("Orman Koşusu/Oyun Sahnesini Aç", priority = 2)]
    public static void SahneyiAc()
    {
        if (!File.Exists(SAHNE)) { EditorUtility.DisplayDialog("Orman Koşusu", "Önce 'Kurulumu Yap' komutunu çalıştırın.", "Tamam"); return; }
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(SAHNE);
    }

    // ------------------------------------------------------------ klasör, doku, malzeme
    static void Klasor(string yol)
    {
        if (AssetDatabase.IsValidFolder(yol)) return;
        string ust = Path.GetDirectoryName(yol).Replace('\\', '/');
        Klasor(ust);
        AssetDatabase.CreateFolder(ust, Path.GetFileName(yol));
    }

    static Texture2D DokuKaydet(string ad, Texture2D t)
    {
        string yol = KOK + "/Dokular/" + ad + ".png";
        File.WriteAllBytes(yol, t.EncodeToPNG());
        Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(yol, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(yol);
        imp.wrapMode = TextureWrapMode.Repeat;
        imp.anisoLevel = 4;
        imp.mipmapEnabled = true;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(yol);
    }

    static Material Malzeme(string ad, Color renk, Texture2D doku, Vector2 tekrar, float parlaklik)
    {
        Shader sh = null;
        if (GraphicsSettings.currentRenderPipeline != null) sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        string yol = KOK + "/Malzemeler/" + ad + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, yol); }
        else m.shader = sh;
        m.color = renk;
        m.mainTexture = doku;
        m.mainTextureScale = tekrar;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", parlaklik);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", parlaklik);
        EditorUtility.SetDirty(m);
        return m;
    }

    // Kendini tekrar eden (dikiş izi bırakmayan) gürültü
    static float Hash(int x, int y, int tohum)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + tohum * 1442695041;
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xffff) / 65535f;
        }
    }
    static float Gurultu(float u, float v, int px, int py, int tohum)
    {
        float x = u * px, y = v * py;
        int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
        float fx = x - x0, fy = y - y0;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        int a0 = ((x0 % px) + px) % px, a1 = (a0 + 1) % px, b0 = ((y0 % py) + py) % py, b1 = (b0 + 1) % py;
        float h00 = Hash(a0, b0, tohum), h10 = Hash(a1, b0, tohum), h01 = Hash(a0, b1, tohum), h11 = Hash(a1, b1, tohum);
        return Mathf.Lerp(Mathf.Lerp(h00, h10, fx), Mathf.Lerp(h01, h11, fx), fy);
    }
    static float Fbm(float u, float v, int px, int py, int tohum)
    {
        float t = 0, w = 0.5f, toplam = 0;
        for (int o = 0; o < 5; o++) { t += Gurultu(u, v, px << o, py << o, tohum + o) * w; toplam += w; w *= 0.5f; }
        return t / toplam;
    }

    static void Leke(Color[] p, int n, int cx, int cy, int r, Color c, float alfa)
    {
        for (int dy = -r; dy <= r; dy++)
            for (int dx = -r; dx <= r; dx++)
            {
                if (dx * dx + dy * dy > r * r) continue;
                int x = ((cx + dx) % n + n) % n, y = ((cy + dy) % n + n) % n;
                p[y * n + x] = Color.Lerp(p[y * n + x], c, alfa);
            }
    }

    static Texture2D Cakil()
    {
        const int n = 512; var p = new Color[n * n]; var r = new System.Random(3);
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            float g = Fbm(x / (float)n, y / (float)n, 6, 6, 11);
            float m = 0.85f + g * 0.3f; p[y * n + x] = new Color(0.70f * m, 0.68f * m, 0.63f * m, 1f);
        }
        for (int i = 0; i < 9000; i++)
        {
            float t = (float)r.NextDouble();
            Color c = t < 0.5f ? new Color(0.86f, 0.85f, 0.81f) : t < 0.8f ? new Color(0.55f, 0.53f, 0.49f) : new Color(0.45f, 0.40f, 0.33f);
            Leke(p, n, r.Next(n), r.Next(n), 1 + r.Next(4), c, 0.75f);
        }
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, true); tex.SetPixels(p); tex.Apply(); return tex;
    }

    static Texture2D Cimen()
    {
        const int n = 512; var p = new Color[n * n]; var r = new System.Random(5);
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            float g = Fbm(x / (float)n, y / (float)n, 4, 4, 21);
            p[y * n + x] = Color.Lerp(new Color(0.22f, 0.33f, 0.12f), new Color(0.50f, 0.58f, 0.22f), g);
        }
        for (int i = 0; i < 26000; i++)
        {
            int cx = r.Next(n), cy = r.Next(n), boy = 3 + r.Next(9);
            Color c = r.NextDouble() < 0.5 ? new Color(0.16f, 0.27f, 0.09f) : new Color(0.58f, 0.66f, 0.28f);
            for (int k = 0; k < boy; k++) { int x = ((cx + k / 4) % n + n) % n, y = ((cy + k) % n + n) % n; p[y * n + x] = Color.Lerp(p[y * n + x], c, 0.6f); }
        }
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, true); tex.SetPixels(p); tex.Apply(); return tex;
    }

    static Texture2D Kabuk()
    {
        const int n = 256; var p = new Color[n * n];
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            float g = Fbm(x / (float)n, y / (float)n, 16, 2, 31);
            float cizgi = Gurultu(x / (float)n, y / (float)n, 40, 3, 41);
            p[y * n + x] = Color.Lerp(new Color(0.18f, 0.13f, 0.09f), new Color(0.52f, 0.44f, 0.36f), g * 0.8f + cizgi * 0.3f);
        }
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, true); tex.SetPixels(p); tex.Apply(); return tex;
    }

    // ------------------------------------------------------------ orman paketindeki modelleri bulma
    static readonly string[] AGAC = { "spruce", "fir", "pine", "conifer", "tree", "larch", "birch", "oak", "beech", "ladin", "agac", "cam_" };
    static readonly string[] IGNE = { "spruce", "fir", "pine", "conifer", "larch", "ladin" };
    static readonly string[] BITKI = { "bush", "fern", "grass", "plant", "sapling", "shrub", "flower", "clover", "weed", "bitki", "cali" };
    static readonly string[] KAYA = { "rock", "stone", "boulder", "kaya" };
    static readonly string[] HARIC = { "snow", "winter", "dead", "dry", "burnt", "billboard", "demo", "camera", "light", "terrain", "particle", "_fx", "wind", "stump", "branch", "trunk", "leaf_", "falling" };
    static readonly string[] KUTUK = { "log", "fallen", "kutuk" };

    static bool Icerir(string s, string[] l) => l.Any(k => s.Contains(k));

    static void ModelleriBul(OrmanAyarlar ayar)
    {
        var kutuk = new List<GameObject>(); var agac = new List<GameObject>(); var bitki = new List<GameObject>(); var kaya = new List<GameObject>();
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab"))
        {
            string yol = AssetDatabase.GUIDToAssetPath(guid);
            if (!yol.StartsWith("Assets/") || yol.StartsWith(KOK)) continue;
            string ad = Path.GetFileNameWithoutExtension(yol).ToLowerInvariant();
            string tum = yol.ToLowerInvariant();
            if (Icerir(ad, HARIC)) continue;
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(yol);
            if (go == null || go.GetComponentInChildren<Renderer>(true) == null) continue;
            if (go.GetComponentInChildren<Camera>(true) != null || go.GetComponentInChildren<Light>(true) != null) continue;
            if (Icerir(ad, KUTUK) && !ad.Contains("logo")) kutuk.Add(go);
            else if (Icerir(ad, KAYA)) kaya.Add(go);
            else if (Icerir(ad, BITKI)) bitki.Add(go);
            else if (Icerir(ad, AGAC) || (Icerir(tum, new[] { "/trees/", "/tree/", "/conifers", "/spruce" }) && !Icerir(tum, BITKI))) agac.Add(go);
        }
        // Gerçek orman görünümü için iğne yapraklıları (ladin, çam) öne al
        var igne = agac.Where(g => Icerir(g.name.ToLowerInvariant(), IGNE)).ToList();
        if (igne.Count >= 3) agac = igne;
        ayar.agaclar = Sec(agac, 16);
        ayar.bitkiler = Sec(bitki, 14);
        ayar.kayalar = Sec(kaya, 8);
        ayar.kutukler = Sec(kutuk, 6);
    }

    static List<GameObject> Sec(List<GameObject> l, int en)
    {
        var r = new System.Random(7);
        return l.OrderBy(_ => r.Next()).Take(en).ToList();
    }

    // ------------------------------------------------------------ orman paketinin malzemelerini uyumlu hale getirme
    static string SistemAdi()
    {
        var rp = GraphicsSettings.currentRenderPipeline;
        if (rp == null) return "Built-in";
        string t = rp.GetType().Name;
        if (t.Contains("Universal")) return "URP";
        if (t.Contains("HD")) return "HDRP";
        return t;
    }

    static bool UyumluMu(Material m)
    {
        if (m == null || m.shader == null) return false;
        string ad = m.shader.name;
        if (SistemAdi() == "URP") return ad.StartsWith("Universal Render Pipeline/");
        if (SistemAdi() == "Built-in") return m.shader.isSupported && !ad.StartsWith("Universal Render Pipeline/") && !ad.StartsWith("HDRP/") && !ad.StartsWith("Shader Graphs/") && ad != "Hidden/InternalErrorShader";
        return true;
    }

    static readonly string[] RENK = { "basecolor", "base", "maintex", "albedo", "diffuse", "color", "col" };
    static readonly string[] YAPRAK = { "leaf", "leaves", "needle", "branch", "foliage", "frond", "twig", "card", "atlas", "cutout", "alpha", "crown", "canopy", "grass", "fern", "bush" };

    static Texture2D DokuBul(Material m, bool normal)
    {
        Texture2D ilk = null;
        foreach (string ad in m.GetTexturePropertyNames())
        {
            if (!m.HasProperty(ad)) continue;
            var t = m.GetTexture(ad) as Texture2D;
            if (t == null) continue;
            string k = ad.ToLowerInvariant() + " " + t.name.ToLowerInvariant();
            var imp = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(t)) as TextureImporter;
            bool normalHarita = (imp != null && imp.textureType == TextureImporterType.NormalMap) || k.Contains("normal") || k.Contains("bump") || k.Contains("_nrm") || k.Contains("_n ");
            if (normal) { if (normalHarita && imp != null && imp.textureType == TextureImporterType.NormalMap) return t; continue; }
            if (normalHarita || k.Contains("mask") || k.Contains("detail") || k.Contains("emiss") || k.Contains("rough") || k.Contains("metal") || k.Contains("occlusion") || k.Contains("height") || k.Contains("translucen")) continue;
            if (RENK.Any(r => ad.ToLowerInvariant().Contains(r))) return t;
            if (ilk == null) ilk = t;
        }
        return ilk;
    }

    static Material Donustur(Material src, int sira)
    {
        Klasor(KOK + "/Donusum");
        string yol = KOK + "/Donusum/" + string.Concat(src.name.Split(Path.GetInvalidFileNameChars())) + "_" + sira + ".mat";
        bool urp = SistemAdi() == "URP";
        Shader sh = Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard");
        var m = AssetDatabase.LoadAssetAtPath<Material>(yol);
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, yol); } else m.shader = sh;

        Texture2D renk = DokuBul(src, false), nrm = DokuBul(src, true);
        Color c = Color.white;
        foreach (string p in new[] { "_BaseColor", "_Color", "_MainColor", "_TintColor" })
            if (src.HasProperty(p)) { c = src.GetColor(p); break; }
        if (c.maxColorComponent < 0.05f) c = Color.white;
        c.a = 1f;
        m.color = c;
        m.mainTexture = renk;
        m.mainTextureScale = Vector2.one;
        string bumpProp = "_BumpMap";
        if (nrm != null && m.HasProperty(bumpProp)) { m.SetTexture(bumpProp, nrm); m.EnableKeyword("_NORMALMAP"); }
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.12f);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.12f);

        string ad = (src.name + " " + (renk != null ? renk.name : "")).ToLowerInvariant();
        bool saydam = YAPRAK.Any(y => ad.Contains(y)) || src.renderQueue >= 2450 || src.IsKeywordEnabled("_ALPHATEST_ON");
        if (renk != null)
        {
            var imp = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(renk)) as TextureImporter;
            if (imp != null && imp.DoesSourceTextureHaveAlpha() && !ad.Contains("bark") && !ad.Contains("trunk")) saydam = true;
        }
        if (saydam)
        {
            m.EnableKeyword("_ALPHATEST_ON");
            m.renderQueue = 2450;
            m.SetOverrideTag("RenderType", "TransparentCutout");
            if (urp)
            {
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Cutoff", 0.45f);
                if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f); // yapraklar iki taraflı
            }
            else
            {
                m.SetFloat("_Mode", 1f);
                m.SetFloat("_Cutoff", 0.45f);
            }
        }
        else
        {
            m.DisableKeyword("_ALPHATEST_ON");
            m.renderQueue = -1;
            if (urp) m.SetFloat("_AlphaClip", 0f);
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    static void MalzemeleriDonustur(OrmanAyarlar ayar)
    {
        ayar.donusKaynak = new List<Material>();
        ayar.donusHedef = new List<Material>();
        if (SistemAdi() == "HDRP") return;
        var goruldu = new HashSet<Material>();
        var hepsi = ayar.agaclar.Concat(ayar.bitkiler).Concat(ayar.kayalar).Concat(ayar.kutukler).ToList();
        if (ayar.karakter != null) hepsi.Add(ayar.karakter);
        foreach (var go in hepsi)
        {
            if (go == null) continue;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r is BillboardRenderer) continue;
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || UyumluMu(m) || !goruldu.Add(m)) continue;
                    ayar.donusKaynak.Add(m);
                    ayar.donusHedef.Add(Donustur(m, ayar.donusHedef.Count));
                }
            }
        }
        AssetDatabase.SaveAssets();
    }

    // ------------------------------------------------------------ Mixamo / Meshy karakterleri ve animasyonları
    // Assets/OrmanKosusu/Karakter klasörüne konan FBX dosyalarını bulur.
    //  - Adında hareket adı geçmeyen, derisi (SkinnedMeshRenderer) olan dosya bir karakterdir:  HASAN.fbx, ERHAN.fbx
    //  - "Ad@Hareket.fbx" dosyaları o karakterin kendi animasyonlarıdır:  HASAN@Running.fbx, HASAN@Jump.fbx, HASAN@Slide.fbx, HASAN@Idle.fbx
    //  - Karakter dosyasının içinde adı "Running", "Jump" ... olan animasyon varsa o da kullanılır (Meshy "All animation").
    //  - Karakterin kendi animasyonu olmayan hareketler için ortak animasyonlar (ör. Aj@Running) kullanılır.
    static readonly string[] KOS = { "run", "kos", "sprint" };
    static readonly string[] ZIP = { "jump", "zipla", "atla" };
    static readonly string[] KAY = { "slide", "kay", "roll", "dive" };
    static readonly string[] BEK = { "idle", "bekle", "breath", "stand" };

    enum HareketTuru { Yok, Kos, Zip, Kay, Bek }

    static HareketTuru TurBul(string s)
    {
        s = s.ToLowerInvariant();
        if (Icerir(s, KAY)) return HareketTuru.Kay;
        if (Icerir(s, ZIP)) return HareketTuru.Zip;
        if (Icerir(s, KOS)) return HareketTuru.Kos;
        if (Icerir(s, BEK)) return HareketTuru.Bek;
        return HareketTuru.Yok;
    }

    // "HASAN@Running" -> hareket kısmı "Running"; "Aj@Jumping Up" -> "Jumping Up"; "ERHAN" -> "ERHAN"
    static HareketTuru DosyaTuru(string yol)
    {
        string ham = Path.GetFileNameWithoutExtension(yol);
        int et = ham.IndexOf('@');
        return TurBul(et >= 0 ? ham.Substring(et + 1) : ham);
    }

    static bool Derili(string yol)
    {
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(yol);
        return go != null && go.GetComponentInChildren<SkinnedMeshRenderer>(true) != null;
    }

    // Dosyanın içindeki animasyonlar ve her birinin ne hareketi olduğu (önce animasyonun adı, bulunamazsa dosyanın adı)
    static List<KeyValuePair<AnimationClip, HareketTuru>> Klipler(string yol, HareketTuru dosyaTuru)
    {
        var l = new List<KeyValuePair<AnimationClip, HareketTuru>>();
        foreach (var c in AssetDatabase.LoadAllAssetsAtPath(yol).OfType<AnimationClip>())
        {
            if (c.name.StartsWith("__preview__")) continue;
            var t = TurBul(c.name);
            if (t == HareketTuru.Yok) t = dosyaTuru;
            l.Add(new KeyValuePair<AnimationClip, HareketTuru>(c, t));
        }
        return l;
    }

    class Animasyonlar
    {
        public AnimationClip kos, zip, kay, bek;
        public void Ekle(AnimationClip c, HareketTuru t)
        {
            if (c == null) return;
            if (t == HareketTuru.Kos && kos == null) kos = c;
            else if (t == HareketTuru.Zip && zip == null) zip = c;
            else if (t == HareketTuru.Kay && kay == null) kay = c;
            else if (t == HareketTuru.Bek && bek == null) bek = c;
        }
        public bool Ayni(Animasyonlar o) => o != null && kos == o.kos && zip == o.zip && kay == o.kay && bek == o.bek;
    }

    static string KarakterKur(OrmanAyarlar ayar)
    {
        ayar.karakter = null; ayar.karakterKontrol = null; ayar.kaymaAnimasyonuVar = false;
        ayar.karakterler = new List<GameObject>(); ayar.karakterAdlari = new List<string>();
        ayar.karakterKontroller = new List<RuntimeAnimatorController>(); ayar.karakterKaymaVar = new List<bool>();
        string klasor = KOK + "/Karakter";
        var fbxler = AssetDatabase.FindAssets("t:Model", new[] { klasor }).Select(AssetDatabase.GUIDToAssetPath)
            .Where(y => y.ToLowerInvariant().EndsWith(".fbx") && !y.Substring(klasor.Length + 1).Contains("/")) // yedek klasörü dahil edilmez
            .Distinct().OrderBy(y => y, System.StringComparer.OrdinalIgnoreCase).ToList();
        if (fbxler.Count == 0) return "yok (basit bekçi kullanılacak)";

        // 1) Bütün dosyaları insan iskeleti olarak ayarla; koşu ve bekleme animasyonları sürekli tekrarlansın
        // kodlar_76: renk malzemesi kendiliğinden (HASAN.fbx + HASAN.png -> HASAN_Renk malzemesi)
        foreach (var yol in fbxler) KarakterBoya(yol);
        foreach (var yol in fbxler) Insanlastir(yol, DosyaTuru(yol));

        // 2) Karakterleri bul
        var gruplar = new Dictionary<string, List<string>>();          // "hasan" -> HASAN@Running.fbx, HASAN@Jump.fbx ...
        foreach (var yol in fbxler)
        {
            string ham = Path.GetFileNameWithoutExtension(yol);
            int et = ham.IndexOf('@');
            if (et <= 0) continue;
            string onek = ham.Substring(0, et).ToLowerInvariant();
            if (!gruplar.TryGetValue(onek, out var l)) gruplar[onek] = l = new List<string>();
            l.Add(yol);
        }
        var karakterYollari = new List<string>(); var onekler = new List<string>();
        foreach (var yol in fbxler)
        {
            string ham = Path.GetFileNameWithoutExtension(yol);
            if (ham.Contains("@") || DosyaTuru(yol) != HareketTuru.Yok || !Derili(yol)) continue;
            if (onekler.Contains(ham.ToLowerInvariant())) continue;
            karakterYollari.Add(yol); onekler.Add(ham.ToLowerInvariant());
        }
        // "Ad@Hareket" dosyalarından oluşan, ayrı karakter dosyası olmayan karakterler (derili dosyası varsa)
        foreach (var g in gruplar)
        {
            if (onekler.Contains(g.Key)) continue;
            string derili = g.Value.FirstOrDefault(Derili);
            if (derili != null) { karakterYollari.Add(derili); onekler.Add(g.Key); }
        }
        if (karakterYollari.Count == 0)
        {
            string herhangi = fbxler.FirstOrDefault(Derili);
            if (herhangi == null) return "karakter dosyası bulunamadı (\"With Skin\" seçilerek indirilmeli)";
            karakterYollari.Add(herhangi);
            string h = Path.GetFileNameWithoutExtension(herhangi);
            onekler.Add((h.Contains("@") ? h.Substring(0, h.IndexOf('@')) : h).ToLowerInvariant());
        }

        // 2b) Ali Baba (kovalayan) ve Medine seçilebilir karakter değildir: listeden ayır
        ayar.ormanciModel = null; ayar.ormanciKontrol = null;
        ayar.medineModel = null; ayar.medineKontrol = null; ayar.medineKizmaVar = false;
        for (int i = karakterYollari.Count - 1; i >= 0; i--)
            if (OrmanciAdi(onekler[i]) || MedineAdi(onekler[i])) { karakterYollari.RemoveAt(i); onekler.RemoveAt(i); }

        // 3) Ortak (yedek) animasyonlar: önce derisiz animasyon dosyaları (Mixamo "Without Skin"), sonra diğerleri
        var ortak = new Animasyonlar();
        foreach (bool derisizTur in new[] { true, false })
            foreach (var yol in fbxler)
            {
                if (karakterYollari.Contains(yol) || OzelDosya(yol)) continue;
                if (DosyaTuru(yol) == HareketTuru.Yok) continue;
                if (derisizTur == Derili(yol)) continue;
                foreach (var kv in Klipler(yol, DosyaTuru(yol))) ortak.Ekle(kv.Key, kv.Value);
            }

        // 4) Her karakter için kendi animasyonları ve kendi kontrol dosyası
        string kontrolKlasor = KOK + "/Karakter/Kontroller";
        AssetDatabase.DeleteAsset(kontrolKlasor);
        Klasor(kontrolKlasor);
        AssetDatabase.DeleteAsset(KOK + "/Karakter/BekciKontrol.controller");
        RuntimeAnimatorController ortakKontrol = null;
        if (ortak.kos != null) ortakKontrol = KontrolYap(KOK + "/Karakter/BekciKontrol.controller", ortak);

        var rapor = new List<string>();
        for (int i = 0; i < karakterYollari.Count; i++)
        {
            string yol = karakterYollari[i];
            string ad = GuzelAd(Path.GetFileNameWithoutExtension(yol));
            var kendi = new Animasyonlar();
            foreach (var kv in Klipler(yol, HareketTuru.Yok)) kendi.Ekle(kv.Key, kv.Value);   // karakter dosyasının içindekiler
            if (gruplar.TryGetValue(onekler[i], out var dosyalar))
                foreach (var f in dosyalar)
                    if (f != yol) foreach (var kv in Klipler(f, DosyaTuru(f))) kendi.Ekle(kv.Key, kv.Value);

            var a = new Animasyonlar
            {
                kos = kendi.kos ?? ortak.kos, zip = kendi.zip ?? ortak.zip,
                kay = kendi.kay ?? ortak.kay, bek = kendi.bek ?? ortak.bek
            };
            if (a.kos == null) a.kos = a.bek;   // hiç koşu yoksa en azından bekleme animasyonu oynasın
            if (a.kos == null) { rapor.Add(ad + ": koşu animasyonu yok, karakter atlandı"); continue; }

            RuntimeAnimatorController kontrol = a.Ayni(ortak) && ortakKontrol != null
                ? ortakKontrol
                : KontrolYap(kontrolKlasor + "/" + string.Concat(ad.Split(Path.GetInvalidFileNameChars())) + "_Kontrol.controller", a);

            ayar.karakterler.Add(AssetDatabase.LoadAssetAtPath<GameObject>(yol));
            ayar.karakterAdlari.Add(ad);
            ayar.karakterKontroller.Add(kontrol);
            ayar.karakterKaymaVar.Add(a.kay != null);

            var kendiOlanlar = new List<string>();
            if (kendi.kos != null) kendiOlanlar.Add("koşu");
            if (kendi.zip != null) kendiOlanlar.Add("zıplama");
            if (kendi.kay != null) kendiOlanlar.Add("kayma");
            if (kendi.bek != null) kendiOlanlar.Add("bekleme");
            rapor.Add(ad + ": " + (kendiOlanlar.Count > 0 ? "kendi " + string.Join(", ", kendiOlanlar) : "kendi animasyonu yok") +
                      (kendi.kos == null ? " (ortak koşu kullanılıyor)" : ""));
        }
        rapor.AddRange(OzelKarakterler(ayar, fbxler, kontrolKlasor));
        if (ayar.karakterler.Count == 0)
            return "koşma animasyonu bulunamadı (adında \"run\" geçen dosya gerekli, ör. HASAN@Running.fbx)\n  " + string.Join("\n  ", rapor);

        ayar.karakter = ayar.karakterler[0];
        ayar.karakterKontrol = ortakKontrol != null ? ortakKontrol : ayar.karakterKontroller[0];
        ayar.kaymaAnimasyonuVar = ayar.karakterKaymaVar.Any(v => v);
        return ayar.karakterler.Count + " karakter\n  " + string.Join("\n  ", rapor);
    }

    // ------------------------------------------------------------ Ali Baba (kovalayan ormancı) ve Medine
    // Karakter klasöründe: ALİBABA.fbx (+ ALİBABA@Running.fbx, ALİBABA@Idle.fbx) ve MEDİNE.fbx (Running, Idle, Stand_Talking_Angry)
    static string Kok(string s) => (s ?? "").ToUpperInvariant().Replace("\u0307", "").Replace('İ', 'I').Replace('Ş', 'S')
        .Replace('Ğ', 'G').Replace('Ü', 'U').Replace('Ö', 'O').Replace('Ç', 'C').Replace(" ", "").Replace("_", "").Replace("-", "");
    static bool OrmanciAdi(string onek) { string k = Kok(onek); return k == "ALIBABA" || k == "ORMANCI"; }
    static bool MedineAdi(string onek) => Kok(onek) == "MEDINE";
    static string Onek(string yol)
    {
        string h = Path.GetFileNameWithoutExtension(yol);
        int et = h.IndexOf('@');
        return et > 0 ? h.Substring(0, et) : h;
    }
    static bool OzelDosya(string yol) => OrmanciAdi(Onek(yol)) || MedineAdi(Onek(yol));
    static readonly string[] KIZ = { "angry", "talk", "yell", "shout", "argu", "kiz" };

    // "ALİ BABA.fbx", "ALİBABA@Running.fbx", "AliBaba@Idle.fbx" ... boşluk ve harf farkı olsa da aynı karakter sayılır
    static List<string> OzelDosyalar(List<string> fbxler, System.Func<string, bool> adUyar) =>
        fbxler.Where(y => adUyar(Onek(y))).ToList();

    // Model dosyası: önce adında hareket olmayan derili dosya (ALİ BABA.fbx), yoksa herhangi bir derili dosya
    static string ModelDosyasi(List<string> dosyalar) =>
        dosyalar.FirstOrDefault(y => !Path.GetFileNameWithoutExtension(y).Contains("@") && Derili(y)) ?? dosyalar.FirstOrDefault(Derili);

    static List<string> OzelKarakterler(OrmanAyarlar ayar, List<string> fbxler, string kontrolKlasor)
    {
        var rapor = new List<string>();
        var oDosyalar = OzelDosyalar(fbxler, OrmanciAdi);
        string oYol = ModelDosyasi(oDosyalar);
        if (oYol != null)
        {
            var a = new Animasyonlar();
            var dosyalar = new List<string> { oYol };
            foreach (var f in oDosyalar) if (f != oYol) dosyalar.Add(f);
            foreach (var f in dosyalar) foreach (var kv in Klipler(f, DosyaTuru(f))) a.Ekle(kv.Key, kv.Value);
            if (a.kos == null) a.kos = a.bek;
            if (a.kos == null)   // adı tanınmayan animasyon: Ali Baba dosyalarındaki ilk animasyonu koşu say
                foreach (var f in dosyalar) foreach (var kv in Klipler(f, DosyaTuru(f))) { if (a.kos == null) a.kos = kv.Key; }
            if (a.kos != null)
            {
                ayar.ormanciModel = AssetDatabase.LoadAssetAtPath<GameObject>(oYol);
                ayar.ormanciKontrol = KontrolYap(kontrolKlasor + "/AliBaba_Kontrol.controller", a);
                rapor.Add("ALİ BABA (kovalayan): koşu" + (a.bek != null ? ", bekleme" : "") + "  [" + oDosyalar.Count + " dosya]");
            }
            else rapor.Add("ALİ BABA: koşu animasyonu bulunamadı, kodla yapılmış ormancı kullanılacak");
        }
        else rapor.Add(oDosyalar.Count > 0 ? "ALİ BABA: derili (With Skin) dosya yok, kodla yapılmış ormancı kullanılacak"
                                           : "ALİ BABA: Karakter klasöründe ALİBABA.fbx yok, kodla yapılmış ormancı kullanılacak");

        var mDosyalar = OzelDosyalar(fbxler, MedineAdi);
        string mYol = ModelDosyasi(mDosyalar);
        if (mYol != null)
        {
            AnimationClip kos = null, bek = null, kiz = null;
            var dosyalar = new List<string> { mYol };
            foreach (var f in mDosyalar) if (f != mYol) dosyalar.Add(f);
            foreach (var f in dosyalar)
                foreach (var kv in Klipler(f, DosyaTuru(f)))
                {
                    string ad = (kv.Key.name + " " + Path.GetFileNameWithoutExtension(f).Substring(Onek(f).Length)).ToLowerInvariant();
                    if (Icerir(ad, KIZ)) { if (kiz == null) kiz = kv.Key; }
                    else if (kv.Value == HareketTuru.Kos) { if (kos == null) kos = kv.Key; }
                    else if (kv.Value == HareketTuru.Bek) { if (bek == null) bek = kv.Key; }
                }
            if (kos == null) kos = bek;
            if (kos != null)
            {
                ayar.medineModel = AssetDatabase.LoadAssetAtPath<GameObject>(mYol);
                ayar.medineKontrol = MedineKontrolYap(kontrolKlasor + "/Medine_Kontrol.controller", kos, bek, kiz);
                ayar.medineKizmaVar = kiz != null;
                rapor.Add("MEDİNE: koşu" + (bek != null ? ", bekleme" : "") + (kiz != null ? ", kızma" : " (kızma animasyonu yok)"));
            }
            else rapor.Add("MEDİNE: koşu animasyonu bulunamadı");
        }
        else rapor.Add("MEDİNE: Karakter klasöründe MEDİNE.fbx yok");
        return rapor;
    }

    // Medine: bekleme, koşma ve Ali Baba'ya kızma
    static AnimatorController MedineKontrolYap(string yol, AnimationClip kos, AnimationClip bek, AnimationClip kiz)
    {
        AssetDatabase.DeleteAsset(yol);
        var kontrol = AnimatorController.CreateAnimatorControllerAtPath(yol);
        kontrol.AddParameter("Kosuyor", AnimatorControllerParameterType.Bool);
        kontrol.AddParameter("Kiziyor", AnimatorControllerParameterType.Bool);
        var sm = kontrol.layers[0].stateMachine;
        var sBekle = sm.AddState("Bekle");
        sBekle.motion = bek != null ? bek : kos;
        if (bek == null) sBekle.speed = 0f;
        var sKos = sm.AddState("Kos");
        sKos.motion = kos;
        sm.defaultState = sBekle;
        AnimatorStateTransition g;
        if (kiz != null)
        {
            var sKiz = sm.AddState("Kiz");
            sKiz.motion = kiz;
            g = sKos.AddTransition(sKiz); g.hasExitTime = false; g.duration = 0.2f;
            g.AddCondition(AnimatorConditionMode.IfNot, 0, "Kosuyor"); g.AddCondition(AnimatorConditionMode.If, 0, "Kiziyor");
            g = sBekle.AddTransition(sKiz); g.hasExitTime = false; g.duration = 0.2f; g.AddCondition(AnimatorConditionMode.If, 0, "Kiziyor");
            g = sKiz.AddTransition(sKos); g.hasExitTime = false; g.duration = 0.15f; g.AddCondition(AnimatorConditionMode.If, 0, "Kosuyor");
            g = sKiz.AddTransition(sBekle); g.hasExitTime = false; g.duration = 0.2f; g.AddCondition(AnimatorConditionMode.IfNot, 0, "Kiziyor");
        }
        g = sBekle.AddTransition(sKos); g.hasExitTime = false; g.duration = 0.15f; g.AddCondition(AnimatorConditionMode.If, 0, "Kosuyor");
        g = sKos.AddTransition(sBekle); g.hasExitTime = false; g.duration = 0.2f; g.AddCondition(AnimatorConditionMode.IfNot, 0, "Kosuyor");
        EditorUtility.SetDirty(kontrol);
        return kontrol;
    }

    // Koşu / bekleme / zıplama / kayma durumları olan animasyon kontrolü
    static AnimatorController KontrolYap(string kontrolYolu, Animasyonlar a)
    {
        AssetDatabase.DeleteAsset(kontrolYolu);
        var kontrol = AnimatorController.CreateAnimatorControllerAtPath(kontrolYolu);
        kontrol.AddParameter("Kosuyor", AnimatorControllerParameterType.Bool);
        kontrol.AddParameter("Zipla", AnimatorControllerParameterType.Trigger);
        kontrol.AddParameter("Kay", AnimatorControllerParameterType.Trigger);
        var sm = kontrol.layers[0].stateMachine;

        var sBekle = sm.AddState("Bekle");
        sBekle.motion = a.bek != null ? a.bek : a.kos;
        if (a.bek == null) sBekle.speed = 0f;
        var sKos = sm.AddState("Kos");
        sKos.motion = a.kos;
        sm.defaultState = sBekle;

        var t1 = sBekle.AddTransition(sKos); t1.hasExitTime = false; t1.duration = 0.15f; t1.AddCondition(AnimatorConditionMode.If, 0, "Kosuyor");
        var t2 = sKos.AddTransition(sBekle); t2.hasExitTime = false; t2.duration = 0.2f; t2.AddCondition(AnimatorConditionMode.IfNot, 0, "Kosuyor");

        if (a.zip != null)
        {
            var sZip = sm.AddState("Zipla");
            sZip.motion = a.zip;
            sZip.speed = Mathf.Max(0.5f, a.zip.length / 0.7f);   // kodlar_70: havada kalma süresine (~0,63 sn) uysun
            var g1 = sm.AddAnyStateTransition(sZip); g1.hasExitTime = false; g1.duration = 0.06f; g1.canTransitionToSelf = true; g1.AddCondition(AnimatorConditionMode.If, 0, "Zipla");
            var c1 = sZip.AddTransition(sKos); c1.hasExitTime = true; c1.exitTime = 0.88f; c1.duration = 0.15f;
        }
        if (a.kay != null)
        {
            var sKay = sm.AddState("Kay");
            sKay.motion = a.kay;
            sKay.speed = Mathf.Max(0.5f, a.kay.length / 0.8f);
            var g2 = sm.AddAnyStateTransition(sKay); g2.hasExitTime = false; g2.duration = 0.06f; g2.canTransitionToSelf = true; g2.AddCondition(AnimatorConditionMode.If, 0, "Kay");
            var c2 = sKay.AddTransition(sKos); c2.hasExitTime = true; c2.exitTime = 0.9f; c2.duration = 0.15f;
        }
        EditorUtility.SetDirty(kontrol);
        return kontrol;
    }

    // "Meshy_AI_Field_Medic_Thumbs_Up_20261209_character_mixamo" -> "Field Medic Thumbs Up", "Aj@Running" -> "Aj"
    static string GuzelAd(string ham)
    {
        int et = ham.IndexOf('@');
        if (et > 0) return ham.Substring(0, et);
        var atla = new HashSet<string> { "meshy", "ai", "character", "mixamo", "texture", "animated", "remeshed", "fbx", "model", "rigged" };
        var parcalar = ham.Split(new[] { '_', '-', ' ' }, System.StringSplitOptions.RemoveEmptyEntries)
            .Where(p => !atla.Contains(p.ToLowerInvariant()) && !p.All(char.IsDigit) && !(p.Length > 2 && p.ToLowerInvariant().EndsWith("k") && p.Substring(0, p.Length - 1).All(char.IsDigit)));
        string ad = string.Join(" ", parcalar);
        return ad.Length > 0 ? ad : ham;
    }

    // FBX'i insan iskeleti (Humanoid) olarak ayarlar. Her animasyon adına (bulunamazsa dosya adına) göre ayarlanır:
    // koşu ve bekleme sürekli tekrarlanır, zıplama ve kayma bir kez oynar; dikey hareket koşu/bekleme/kaymada pozun içinde kalır.
    // ------------------------------------------------------------ kodlar_76: karakter renkleri kendiliğinden
    // Karakter klasöründe "HASAN.fbx" ile aynı adlı renk resmi ("HASAN.png") varsa
    // Malzemeler/HASAN_Renk malzemesini yapar ve FBX'in malzemelerini ona bağlar.
    // Elle bağlanmış malzeme (ör. HasanMalzeme) varsa ona DOKUNMAZ.
    static string Anahtar(string ad) => ad.ToLowerInvariant().Replace(" ", "").Replace("_", "").Replace("\u0307", "");

    static void KarakterBoya(string yol)
    {
        string ad = Path.GetFileNameWithoutExtension(yol);
        if (ad.Contains("@")) return;
        var imp = AssetImporter.GetAtPath(yol) as ModelImporter;
        if (imp == null) return;
        foreach (var kv in imp.GetExternalObjectMap())
            if (kv.Value is Material) return;      // zaten elle renklendirilmiş

        string klasor = Path.GetDirectoryName(yol).Replace("\\", "/");
        string anahtar = Anahtar(ad);
        var pngler = Directory.GetFiles(klasor, "*.png").Select(y => y.Replace("\\", "/"))
            .Where(y => { string k = Path.GetFileNameWithoutExtension(y).ToLowerInvariant();
                          return !(k.Contains("normal") || k.Contains("metal") || k.Contains("rough") || k.Contains("_ao") || k.Contains("occlusion")); })
            .ToList();
        string png = pngler.FirstOrDefault(y => Anahtar(Path.GetFileNameWithoutExtension(y)) == anahtar);
        if (png == null) return;

        var timp = AssetImporter.GetAtPath(png) as TextureImporter;
        if (timp != null && timp.maxTextureSize > 2048) { timp.maxTextureSize = 2048; timp.SaveAndReimport(); }
        var doku = AssetDatabase.LoadAssetAtPath<Texture2D>(png);
        if (doku == null) return;

        Shader sh = null;
        if (GraphicsSettings.currentRenderPipeline != null) sh = Shader.Find("Universal Render Pipeline/Lit");
        if (sh == null) sh = Shader.Find("Standard");
        string myol = KOK + "/Malzemeler/" + ad.Replace(" ", "") + "_Renk.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(myol);
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, myol); }
        else m.shader = sh;
        m.color = Color.white;
        m.mainTexture = doku;
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", doku);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.2f);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.2f);
        EditorUtility.SetDirty(m);
        AssetDatabase.SaveAssets();

        if (imp.materialImportMode == ModelImporterMaterialImportMode.None)
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        bool degisti = false;
        foreach (var gm in AssetDatabase.LoadAllAssetsAtPath(yol).OfType<Material>())
        {
            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), gm.name), m);
            degisti = true;
        }
        if (degisti) imp.SaveAndReimport();
    }

    static void Insanlastir(string yol, HareketTuru dosyaTuru)
    {
        var imp = AssetImporter.GetAtPath(yol) as ModelImporter;
        if (imp == null) return;
        imp.animationType = ModelImporterAnimationType.Human;
        imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        imp.importAnimation = true;
        var klipler = imp.defaultClipAnimations;
        foreach (var k in klipler)
        {
            var t = TurBul(k.name + " " + k.takeName);
            if (t == HareketTuru.Yok) t = dosyaTuru;
            bool dongu = t == HareketTuru.Kos || t == HareketTuru.Bek;
            k.loopTime = dongu;
            k.lockRootRotation = true;
            k.keepOriginalOrientation = true;
            k.lockRootHeightY = dongu || t == HareketTuru.Kay;
            k.keepOriginalPositionY = true;
            k.lockRootPositionXZ = false;   // kodlar_70: ileri-geri hareket gövdeye gömülmesin (karakter zıplarken/kayarken yerinden kayıp geri sıçrıyordu)
            k.keepOriginalPositionXZ = true;
        }
        imp.clipAnimations = klipler;
        imp.SaveAndReimport();
    }

    // ------------------------------------------------------------ sahne ve telefon ayarları
    static void SahneKur(OrmanAyarlar ayar)
    {
        Scene s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var kam = new GameObject("Main Camera") { tag = "MainCamera" };
        kam.AddComponent<Camera>();
        kam.AddComponent<AudioListener>();
        kam.transform.position = new Vector3(0, 4, -7);

        var isik = new GameObject("Güneş").AddComponent<Light>();
        isik.type = LightType.Directional;
        isik.shadows = LightShadows.Soft;
        isik.transform.rotation = Quaternion.Euler(30, 230, 0);

        var oyun = new GameObject("OrmanOyunu").AddComponent<OrmanOyunu>();
        oyun.ayar = ayar;

        EditorSceneManager.SaveScene(s, SAHNE);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(SAHNE, true) };
    }

    static void TelefonAyarlari()
    {
        PlayerSettings.productName = "Orman Koşusu";
        PlayerSettings.companyName = "OrmanKosusu";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.ormankosusu.oyun");
        PlayerSettings.Android.forceInternetPermission = true;   // güncelleme kontrolü için
        IkonAyarla();
        BilgisayarAyarlari();
    }

    // kodlar_73: bilgisayarda oyun açılışta "Windows.Gaming.Input" kumanda sisteminde takılıp penceresiz kalıyordu;
    // eski ve sorunsuz XInput kullanılsın. Ayar bu Unity sürümünde yoksa atlanır (derleme hatası vermez).
    static void BilgisayarAyarlari()
    {
        try
        {
            var oz = typeof(PlayerSettings).GetProperty("windowsGamepadBackendHint", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            if (oz != null && oz.CanWrite)
            {
                object deger = null;
                foreach (var ad in System.Enum.GetNames(oz.PropertyType))
                    if (ad.EndsWith("XInput")) deger = System.Enum.Parse(oz.PropertyType, ad);
                if (deger != null) { oz.SetValue(null, deger); Debug.Log("Orman Koşusu: bilgisayar kumanda sistemi XInput yapıldı."); }
            }
            else Debug.LogWarning("Orman Koşusu: windowsGamepadBackendHint ayarı bu Unity sürümünde bulunamadı.");
        }
        catch (System.Exception e) { Debug.LogWarning("Orman Koşusu: kumanda ayarı yapılamadı: " + e.Message); }
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.resizableWindow = true;
    }

    // Her yeni telefona dağıtımdan önce: sürüm numarasını bir artırır (1.0 -> 1.1), Android sürüm kodunu da artırır
    [MenuItem("Orman Koşusu/Yeni Sürüm Numarası Ver", priority = 3)]
    public static void YeniSurumNumarasi()
    {
        var p = (PlayerSettings.bundleVersion ?? "1.0").Split('.');
        int ana = 1, alt = 0;
        if (p.Length > 0) int.TryParse(p[0], out ana);
        if (p.Length > 1) int.TryParse(p[1], out alt);
        alt += 1;
        if (ana == 0 && alt < 9) alt = 9;   // kodlar_84: telefondaki 0.8'in altına düşmesin
        string yeni = ana + "." + alt;
        PlayerSettings.bundleVersion = yeni;
        BilgisayarAyarlari();
        PlayerSettings.Android.bundleVersionCode = Mathf.Max(Mathf.Max(1, PlayerSettings.Android.bundleVersionCode) + 1, ana * 10 + alt);
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Orman Koşusu",
            "Yeni sürüm: " + yeni + "  (sürüm kodu " + PlayerSettings.Android.bundleVersionCode + ")\n\n" +
            "1) File > Build Profiles > Android > Build ile OrmanKosusu.apk yapın.\n" +
            "2) github.com/hasan0594/ormankosusu > Releases > Draft a new release.\n" +
            "3) Etiket (tag): v" + yeni + "  yazın, APK dosyasını sürükleyip bırakın, Publish release.\n\n" +
            "Telefonlar oyunu açınca 'YENİ SÜRÜM " + yeni + " - GÜNCELLE' düğmesini görür.", "Tamam");
    }

    // kodlar_74: tek tıkla bilgisayar oyunu. Masaüstünde OrmanKosusu_Windows klasörüne OrmanKosusu.exe yapar.
    [MenuItem("Orman Koşusu/Windows Oyunu Yap (bilgisayar için .exe)", priority = 4)]
    public static void WindowsOyunuYap()
    {
        if (!File.Exists(SAHNE))
        {
            EditorUtility.DisplayDialog("Orman Koşusu", "Önce 'Orman Koşusu > Kurulumu Yap' komutunu çalıştırın.", "Tamam");
            return;
        }
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
        {
            EditorUtility.DisplayDialog("Orman Koşusu",
                "Bu Unity'de Windows yapma parçası kurulu değil.\n\n" +
                "Unity Hub > Installs > Unity 6.3'ün yanındaki dişli > Add modules > 'Windows Build Support (Mono)' işaretleyip kurun, sonra bu komutu tekrar çalıştırın.", "Tamam");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        BilgisayarAyarlari();
        PlayerSettings.productName = "Orman Koşusu";
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);   // kodlar_87: bilgisayar oyunu Mono ile (IL2CPP parçası gerekmez)
        IkonAyarla();
        AssetDatabase.SaveAssets();

        string masaustu = System.Environment.GetFolderPath(System.Environment.SpecialFolder.DesktopDirectory);
        if (string.IsNullOrEmpty(masaustu)) masaustu = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string klasor = Path.Combine(masaustu, "OrmanKosusu_Windows");
        string exe = Path.Combine(klasor, "OrmanKosusu.exe");
        Directory.CreateDirectory(klasor);

        var secenek = new BuildPlayerOptions
        {
            scenes = new[] { SAHNE },
            locationPathName = exe,
            target = BuildTarget.StandaloneWindows64,
            targetGroup = BuildTargetGroup.Standalone,
            options = BuildOptions.None
        };
        var rapor = BuildPipeline.BuildPlayer(secenek);
        var ozet = rapor.summary;
        if (ozet.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            EditorUtility.RevealInFinder(exe);
            EditorUtility.DisplayDialog("Orman Koşusu",
                "Bilgisayar oyunu hazır!\n\n" + klasor + "\n\n" +
                "Oynamak için bu klasördeki OrmanKosusu.exe dosyasına çift tıklayın.\n\n" +
                "Başka bilgisayara götürmek için yalnız .exe'yi değil, OrmanKosusu_Windows KLASÖRÜNÜN TAMAMINI kopyalayın " +
                "(içindeki OrmanKosusu_Data klasörü ve UnityPlayer.dll de gerekir).\n\n" +
                "Telefon APK'sı yapacağınız zaman: File > Build Profiles > Android > Switch Platform.", "Tamam");
        }
        else
        {
            EditorUtility.DisplayDialog("Orman Koşusu",
                "Windows oyunu yapılamadı (" + ozet.result + ", " + ozet.totalErrors + " hata).\n\n" +
                "Unity'nin alttaki Console penceresindeki kırmızı yazıların ekran görüntüsünü Claude'a gönderin.", "Tamam");
        }
    }

    // kodlar_84: tek tıkla telefon APK'sı. Masaüstüne OrmanKosusu.apk yapar (GitHub'a yüklenecek dosya).
    [MenuItem("Orman Koşusu/Telefon APK Yap (Android)", priority = 5)]
    public static void TelefonApkYap()
    {
        if (!File.Exists(SAHNE))
        {
            EditorUtility.DisplayDialog("Orman Koşusu", "Önce 'Orman Koşusu > Kurulumu Yap' komutunu çalıştırın.", "Tamam");
            return;
        }
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
        {
            EditorUtility.DisplayDialog("Orman Koşusu",
                "Bu Unity'de Android (telefon) yapma parçası kurulu değil.\n\n" +
                "Unity Hub > Installs > Unity 6.3'ün yanındaki dişli > Add modules > 'Android Build Support' " +
                "(altındaki OpenJDK ve Android SDK & NDK Tools dahil) işaretleyip kurun, sonra bu komutu tekrar çalıştırın.", "Tamam");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        // kodlar_87: simge yoksa telefonda Unity'nin küp simgesi çıkıyordu; önce sor
        if (!IkonAyarla() && !EditorUtility.DisplayDialog("Orman Koşusu",
                "Oyun simgesi bulunamadı!\n\nTelefonda oyunun simgesi yerine Unity'nin küp simgesi çıkar.\n\n" +
                "Düzeltmek için OrmanKosusu_ikon.png dosyasını şu klasöre koyun:\n" + KOK + "/Ikon\n\nYine de simgesiz APK yapılsın mı?",
                "Simgesiz devam et", "Vazgeç")) return;
        // kodlar_87: her APK'da sürüm kendiliğinden bir artar (1.3 -> 1.4 ...). En az 1.4 (GitHub'daki son sürüm 1.3).
        var p = (PlayerSettings.bundleVersion ?? "0.0").Split('.');
        int ana = 0, alt = 0;
        if (p.Length > 0) int.TryParse(p[0], out ana);
        if (p.Length > 1) int.TryParse(p[1], out alt);
        alt += 1;
        if (alt >= 10) { ana += 1; alt = 0; }
        if (ana < 1 || (ana == 1 && alt < 4)) { ana = 1; alt = 4; }
        PlayerSettings.bundleVersion = ana + "." + alt;
        PlayerSettings.Android.bundleVersionCode = Mathf.Max(PlayerSettings.Android.bundleVersionCode + 1, Mathf.Max(15, ana * 10 + alt + 1));
        TelefonAyarlari();
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;   // kodlar_87: 64 ve 32 bit telefonlar
        PlayerSettings.stripEngineCode = false;   // kodlar_90: motor parçaları (fizik vb.) APK'dan çıkarılmasın; telefonda 'SphereCollider doesn't exist' hatası veriyordu
        EditorUserBuildSettings.buildAppBundle = false;
        AssetDatabase.SaveAssets();

        string masaustu = System.Environment.GetFolderPath(System.Environment.SpecialFolder.DesktopDirectory);
        if (string.IsNullOrEmpty(masaustu)) masaustu = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string apk = Path.Combine(masaustu, "OrmanKosusu.apk");
        var secenek = new BuildPlayerOptions
        {
            scenes = new[] { SAHNE },
            locationPathName = apk,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.None
        };
        var rapor = BuildPipeline.BuildPlayer(secenek);
        var ozet = rapor.summary;
        string surum = PlayerSettings.bundleVersion;
        if (ozet.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            EditorUtility.RevealInFinder(apk);
            EditorUtility.DisplayDialog("Orman Koşusu",
                "Telefon APK'sı hazır!  Sürüm " + surum + "  (kod " + PlayerSettings.Android.bundleVersionCode + ")\n\n" + apk + "\n\n" +
                "1) github.com/hasan0594/ormankosusu > Releases > Draft a new release\n" +
                "2) Choose a tag: v" + surum + " yazın > Create new tag\n" +
                "3) OrmanKosusu.apk dosyasını alttaki kutuya sürükleyin, yüklenince Publish release.\n\n" +
                "Telefonda oyunu açınca 'YENİ SÜRÜM VAR: " + surum + "' çıkar, GÜNCELLE'ye basın.\n\n" +
                "Not: sürüm numarasını bu komut kendisi artırır; 'Yeni Sürüm Numarası Ver'i ayrıca kullanmayın.\n\n" +
                "Sonra bilgisayar oyunu yapacaksanız 'Windows Oyunu Yap' kendisi Windows'a geri geçer.", "Tamam");
        }
        else
        {
            EditorUtility.DisplayDialog("Orman Koşusu",
                "APK yapılamadı (" + ozet.result + ", " + ozet.totalErrors + " hata).\n\n" +
                "Unity'nin alttaki Console penceresindeki ilk kırmızı yazının ekran görüntüsünü Claude'a gönderin.", "Tamam");
        }
    }


    // kodlar_93: tek tıkla FLAŞ PAKETİ. Bilgisayar oyununu yapar, yanına kurulum dosyalarını koyar:
    // Masaüstü\OrmanKosusu_FLAS  ->  bu klasörün tamamı flaşa kopyalanır, başka bilgisayarda 1_BILGISAYARA_KUR.bat
    [MenuItem("Orman Koşusu/Flaş İçin Kurulum Paketi Yap (bilgisayar oyunu)", priority = 6)]
    public static void FlasPaketiYap()
    {
        if (!File.Exists(SAHNE))
        {
            EditorUtility.DisplayDialog("Orman Koşusu", "Önce 'Orman Koşusu > Kurulumu Yap' komutunu çalıştırın.", "Tamam");
            return;
        }
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
        {
            EditorUtility.DisplayDialog("Orman Koşusu",
                "Bu Unity'de Windows yapma parçası kurulu değil.\n\n" +
                "Unity Hub > Installs > Unity 6.3'ün yanındaki dişli > Add modules > 'Windows Build Support (Mono)' işaretleyip kurun.", "Tamam");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        BilgisayarAyarlari();
        PlayerSettings.productName = "Orman Koşusu";
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        IkonAyarla();
        AssetDatabase.SaveAssets();

        string masaustu = System.Environment.GetFolderPath(System.Environment.SpecialFolder.DesktopDirectory);
        if (string.IsNullOrEmpty(masaustu)) masaustu = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string klasor = Path.Combine(masaustu, "OrmanKosusu_FLAS");
        string oyun = Path.Combine(klasor, "OYUN");
        try { if (Directory.Exists(klasor)) Directory.Delete(klasor, true); }
        catch (System.Exception e)
        {
            EditorUtility.DisplayDialog("Orman Koşusu", "Masaüstündeki eski OrmanKosusu_FLAS klasörü silinemedi (oyun açık olabilir). Kapatıp tekrar deneyin.\n\n" + e.Message, "Tamam");
            return;
        }
        Directory.CreateDirectory(oyun);

        var rapor = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { SAHNE },
            locationPathName = Path.Combine(oyun, "OrmanKosusu.exe"),
            target = BuildTarget.StandaloneWindows64,
            targetGroup = BuildTargetGroup.Standalone,
            options = BuildOptions.None
        });
        var ozet = rapor.summary;
        if (ozet.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            EditorUtility.DisplayDialog("Orman Koşusu",
                "Bilgisayar oyunu yapılamadı (" + ozet.result + ", " + ozet.totalErrors + " hata).\n\n" +
                "Unity'nin alttaki Console penceresindeki ilk kırmızı yazının ekran görüntüsünü Claude'a gönderin.", "Tamam");
            return;
        }
        // oyuncuya gerekmeyen hata ayıklama klasörleri
        foreach (var d in Directory.GetDirectories(oyun))
            if (Path.GetFileName(d).Contains("DoNotShip")) { try { Directory.Delete(d, true); } catch { } }
        // kurulum dosyaları
        var utf8 = new System.Text.UTF8Encoding(false);
        foreach (var kv in FLAS_DOSYALARI)
        {
            string icerik = kv.Value.Replace("\r\n", "\n").Replace("\n", "\r\n");
            File.WriteAllText(Path.Combine(klasor, kv.Key), icerik, kv.Key.EndsWith(".txt") ? new System.Text.UTF8Encoding(true) : utf8);
        }
        EditorUtility.RevealInFinder(Path.Combine(klasor, "OKU.txt"));
        EditorUtility.DisplayDialog("Orman Koşusu",
            "Flaş paketi hazır!\n\n" + klasor + "\n\n" +
            "1) Bu klasörün TAMAMINI flaşa kopyalayın.\n" +
            "2) Başka bilgisayarda flaştaki 1_BILGISAYARA_KUR.bat dosyasına çift tıklayın.\n" +
            "   Oyun C:\\Oyunlar\\OrmanKosusu_Oyun klasörüne kurulur, masaüstüne simge konur.\n\n" +
            "Telefon APK'sı yapacağınız zaman 'Telefon APK Yap' kendisi Android'e geçer.", "Tamam");
    }

    static readonly Dictionary<string, string> FLAS_DOSYALARI = new Dictionary<string, string>
    {
        { "1_BILGISAYARA_KUR.bat", @"@echo off
chcp 65001 >nul
setlocal
set ""KAYNAK=%~dp0OYUN""
set ""HEDEF=C:\Oyunlar\OrmanKosusu_Oyun""
if not exist ""%KAYNAK%\OrmanKosusu.exe"" (
  echo HATA: OYUN klasorunde OrmanKosusu.exe bulunamadi.
  pause
  exit /b 1
)
echo.
echo  ORMAN KOSUSU kuruluyor...  ^(%HEDEF%^)
echo.
taskkill /im OrmanKosusu.exe /f >nul 2>&1
if not exist ""C:\Oyunlar"" mkdir ""C:\Oyunlar""
robocopy ""%KAYNAK%"" ""%HEDEF%"" /MIR /R:1 /W:1 /NFL /NDL /NJH /NJS /NP >nul
if errorlevel 8 (
  echo HATA: dosyalar kopyalanamadi. Bilgisayari yeniden baslatip tekrar deneyin.
  pause
  exit /b 1
)
powershell -NoProfile -ExecutionPolicy Bypass -Command ""$w = New-Object -ComObject WScript.Shell; $exe = '%HEDEF%\OrmanKosusu.exe'; foreach ($k in @([Environment]::GetFolderPath('Desktop'), [Environment]::GetFolderPath('Programs'))) { $s = $w.CreateShortcut((Join-Path $k 'Orman Kosusu.lnk')); $s.TargetPath = (Join-Path $env:WINDIR 'explorer.exe'); $s.Arguments = $exe; $s.IconLocation = $exe + ',0'; $s.WorkingDirectory = '%HEDEF%'; $s.Save() }""
echo  KURULUM TAMAM!
echo  Masaustundeki ""Orman Kosusu"" simgesine cift tiklayarak oynayin.
echo.
pause
" },
        { "2_FLASTAN_OYNA.bat", @"@echo off
start """" ""%~dp0OYUN\OrmanKosusu.exe""
" },
        { "3_ACILMIYORSA_ONAR.bat", @"@echo off
chcp 65001 >nul
echo Ekran ayarlari sifirlaniyor, oyun normal pencerede aciliyor...
powershell -NoProfile -ExecutionPolicy Bypass -Command ""Get-ChildItem 'HKCU:\Software\OrmanKosusu','HKCU:\Software\DefaultCompany' -ErrorAction SilentlyContinue | ForEach-Object { $p = $_.PSPath; (Get-Item $p).Property | Where-Object { $_ -like 'Screenmanager*' } | ForEach-Object { Remove-ItemProperty -Path $p -Name $_ -ErrorAction SilentlyContinue } }""
set ""EXE=C:\Oyunlar\OrmanKosusu_Oyun\OrmanKosusu.exe""
if not exist ""%EXE%"" set ""EXE=%~dp0OYUN\OrmanKosusu.exe""
start """" ""%EXE%"" -screen-fullscreen 0 -screen-width 1280 -screen-height 720
" },
        { "4_KALDIR.bat", @"@echo off
chcp 65001 >nul
echo Orman Kosusu bu bilgisayardan kaldiriliyor (oyun kayitlari silinmez)...
taskkill /im OrmanKosusu.exe /f >nul 2>&1
if exist ""C:\Oyunlar\OrmanKosusu_Oyun"" rmdir /s /q ""C:\Oyunlar\OrmanKosusu_Oyun""
powershell -NoProfile -ExecutionPolicy Bypass -Command ""foreach ($k in @([Environment]::GetFolderPath('Desktop'), [Environment]::GetFolderPath('Programs'))) { Remove-Item (Join-Path $k 'Orman Kosusu.lnk') -ErrorAction SilentlyContinue }""
echo Kaldirildi.
pause
" },
        { "OKU.txt", @"ORMAN KOŞUSU - FLAŞ KURULUM PAKETİ

Bu klasörün TAMAMINI flaşa kopyalayın (OYUN klasörü dahil).

Başka bir bilgisayara kurmak için:
  1_BILGISAYARA_KUR.bat   -> çift tıklayın. Oyun C:\Oyunlar\OrmanKosusu_Oyun klasörüne kurulur,
                             masaüstüne ve Başlat menüsüne ""Orman Kosusu"" simgesi konur.
Kurmadan oynamak için:
  2_FLASTAN_OYNA.bat      -> oyun doğrudan flaştan açılır (biraz yavaş olabilir).
Oyun açılmazsa / siyah ekranda kalırsa:
  3_ACILMIYORSA_ONAR.bat  -> ekran ayarlarını sıfırlar, oyunu normal pencerede açar.
Kaldırmak için:
  4_KALDIR.bat            -> oyunu ve simgeleri siler (oyun kayıtları kalır).

Windows ""Bilgisayarınız korundu"" derse: ""Ek bilgi"" > ""Yine de çalıştır"".
Her bilgisayarın oyun kaydı (para, etaplar) kendine aittir.
" },
    };

    // Uygulama simgesi: Assets/OrmanKosusu/Ikon/OrmanKosusu_ikon.png (telefonda ve bilgisayarda)
    // kodlar_87: Android'in Adaptive / Round / Legacy simgeleri de ayrıca doldurulur. Simge bulunursa true döner.
    static bool IkonAyarla()
    {
        string yol = KOK + "/Ikon/OrmanKosusu_ikon.png";
        var imp = AssetImporter.GetAtPath(yol) as TextureImporter;
        if (imp == null && Directory.Exists(KOK + "/Ikon"))
        {
            // kodlar_78: adı tam tutmasa da (ör. "OrmanKosusu_ikon.png.png") Ikon klasöründeki ilk resmi kullan
            string bulunan = Directory.GetFiles(KOK + "/Ikon")
                .Select(y => y.Replace("\\", "/"))
                .Where(y => (y.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase) || y.EndsWith(".jpg", System.StringComparison.OrdinalIgnoreCase))
                            && !Path.GetFileName(y).StartsWith("_"))   // kodlar_87: _android_ ile başlayan üretilmiş dosyalar sayılmaz
                .OrderBy(y => y.Length).FirstOrDefault();
            if (bulunan != null) { yol = bulunan; imp = AssetImporter.GetAtPath(yol) as TextureImporter; }
        }
        if (imp == null) { Debug.LogWarning("Orman Koşusu: simge resmi bulunamadı (" + KOK + "/Ikon klasörüne bir .png koyun)."); return false; }
        Debug.Log("Orman Koşusu: oyun simgesi ayarlandı: " + yol);
        SimgeAyari(imp);
        var ikon = AssetDatabase.LoadAssetAtPath<Texture2D>(yol);
        if (ikon == null) return false;
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { ikon }, IconKind.Any);
        try { AndroidSimgeleri(yol, ikon); }
        catch (System.Exception e) { Debug.LogWarning("Orman Koşusu: Android simgeleri ayarlanamadı: " + e.Message); }
        return true;
    }

    static void SimgeAyari(TextureImporter imp)
    {
        imp.textureType = TextureImporterType.Default;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.maxTextureSize = 1024;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();
    }

    // Android 8+ "uyarlanabilir" simge: arka plan (düz renk) + ön plan (simge, ortada küçültülmüş; telefon kenarları kırpar)
    static void AndroidSimgeleri(string yol, Texture2D ikon)
    {
        System.Type tur = System.AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => a.GetType("UnityEditor.Android.AndroidPlatformIconKind", false)).FirstOrDefault(t => t != null);
        if (tur == null) { Debug.Log("Orman Koşusu: Android parçası kurulu değil, Android simgeleri atlandı."); return; }

        // kaynak resmi oku
        var kaynak = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        kaynak.LoadImage(File.ReadAllBytes(yol));
        const int N = 432;
        // arka plan rengi: resmin kenarlarındaki ortalama renk
        Color top = Color.black; int say = 0;
        for (int i = 0; i < kaynak.width; i += Mathf.Max(1, kaynak.width / 32))
        {
            top += kaynak.GetPixel(i, 0) + kaynak.GetPixel(i, kaynak.height - 1);
            top += kaynak.GetPixel(0, i * kaynak.height / Mathf.Max(1, kaynak.width)) + kaynak.GetPixel(kaynak.width - 1, i * kaynak.height / Mathf.Max(1, kaynak.width));
            say += 4;
        }
        Color arkaRenk = say > 0 ? top / say : new Color(0.2f, 0.55f, 0.25f);
        arkaRenk.a = 1f;
        var arka = new Texture2D(N, N, TextureFormat.RGBA32, false);
        var ap = new Color[N * N];
        for (int i = 0; i < ap.Length; i++) ap[i] = arkaRenk;
        arka.SetPixels(ap); arka.Apply();

        // ön plan: simge ortadaki %66'lık güvenli alana sığdırılır
        int ic = Mathf.RoundToInt(N * 0.66f), bas = (N - ic) / 2;
        var rt = RenderTexture.GetTemporary(ic, ic, 0, RenderTextureFormat.ARGB32);
        Graphics.Blit(kaynak, rt);
        var eski = RenderTexture.active; RenderTexture.active = rt;
        var kucuk = new Texture2D(ic, ic, TextureFormat.RGBA32, false);
        kucuk.ReadPixels(new Rect(0, 0, ic, ic), 0, 0); kucuk.Apply();
        RenderTexture.active = eski; RenderTexture.ReleaseTemporary(rt);
        var on = new Texture2D(N, N, TextureFormat.RGBA32, false);
        var op = new Color[N * N];
        for (int i = 0; i < op.Length; i++) op[i] = new Color(0, 0, 0, 0);
        on.SetPixels(op);
        on.SetPixels(bas, bas, ic, ic, kucuk.GetPixels());
        on.Apply();

        string arkaYol = KOK + "/Ikon/_android_arka.png", onYol = KOK + "/Ikon/_android_on.png";
        File.WriteAllBytes(arkaYol, arka.EncodeToPNG());
        File.WriteAllBytes(onYol, on.EncodeToPNG());
        AssetDatabase.ImportAsset(arkaYol); AssetDatabase.ImportAsset(onYol);
        foreach (var y in new[] { arkaYol, onYol }) { var im = AssetImporter.GetAtPath(y) as TextureImporter; if (im != null) SimgeAyari(im); }
        var tArka = AssetDatabase.LoadAssetAtPath<Texture2D>(arkaYol);
        var tOn = AssetDatabase.LoadAssetAtPath<Texture2D>(onYol);

        foreach (string ad in new[] { "Legacy", "Round", "Adaptive" })
        {
            object deger = null;
            var oz = tur.GetProperty(ad, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            if (oz != null) deger = oz.GetValue(null);
            else { var al = tur.GetField(ad, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static); if (al != null) deger = al.GetValue(null); }
            var kind = deger as PlatformIconKind;
            if (kind == null) continue;
            var ikonlar = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            foreach (var pi in ikonlar)
            {
                if (ad == "Adaptive") pi.SetTextures(tArka, tOn);   // 0: arka plan, 1: ön plan
                else pi.SetTexture(ikon);
            }
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, ikonlar);
        }
        Debug.Log("Orman Koşusu: Android simgeleri (Adaptive, Round, Legacy) ayarlandı.");
    }
}
