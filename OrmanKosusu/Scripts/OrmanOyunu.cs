using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// ORMAN KOŞUSU - 3 şeritli sonsuz koşu oyunu.
// Bu bileşen sahnedeki her şeyi (yol, orman, bekçi, engeller, ekran yazıları) kendisi kurar.
// Kontroller: Ok tuşları / WASD / Boşluk, telefonda parmakla kaydırma. P veya Esc: duraklat.
public partial class OrmanOyunu : MonoBehaviour
{
    public OrmanAyarlar ayar;

    // --- sabitler ---
    const float SERIT = 1.8f;        // şeritler arası mesafe (metre)
    const float YOL_GENISLIK = 4.8f;
    const float PARCA_BOY = 20f;     // bir yol parçasının uzunluğu
    const int PARCA_SAYISI = 12;     // aynı anda var olan yol parçası
    const float ONDE_URET = 115f;    // engeller oyuncunun ne kadar önünde üretilsin

    enum Durum { Menu, EtapSecim, Oyun, Duraklat, Bitti, EtapBitti, Market, Gorevler, Rekorlar, Rozetler, Oyuncular, DevamSor, Hazine, AyarlarEkran, SezonAvi }
    enum Tur { Kutuk, Dal, Kaya, Elma, Miknatis, Kalkan, Dere, Kozalak, Ayi, Para, Balon, Kaykay, IkiKat, Turbo, YuvarlananKaya, YuvarlananKutuk, DevrilenAgac, Girdap, Selale, Anahtar, Harf, Kutu, Jeton }

    class Nesne
    {
        public GameObject go; public Tur tur; public float x, y, z; public bool alindi;
        public float ky, hiz2; public bool basladi;          // kozalak yüksekliği / ayı hızı
        public Transform govde, golge; public Transform[] parcalar;
        public bool ucan; public Vector3 ucBas; public float ucT, ucSure;   // Ali Baba'nın fırlattığı kütük
        public bool gecildi;                                                  // kombo / kıl payı için: engel geride kaldı mı
    }

    Durum durum = Durum.Menu;
    Camera kam;
    Transform bekci, model, solBacak, sagBacak, solKol, sagKol;
    Animator anim;
    int sonAdim;
    bool gercekKarakter;
    readonly List<Transform> kalkanYapraklari = new List<Transform>();
    readonly List<Transform> parcalar = new List<Transform>();
    readonly List<Nesne> nesneler = new List<Nesne>();
    Mesh koniMesh;
    Material mYol, mCimen, mKabuk, mKaya, mYaprak, mElma, mKiyafet, mPantolon, mTen, mSapka, mCanta, mMiknatis, mKalkan;
    Material mSu, mCamur, mKopuk, mAyi, mAyiAcik, mKozalak, mKozalakAcik, mGolge;
    // canlı görünüm malzemeleri
    Material mPara, mParaAcik, mGovde, mCali, mMantar, mBeyaz, mSap, mCicekOrta, mBulut, mKivilcim, mToz, mKenar, mCizgi, mHizCizgi, mKelebekGovde;
    Material[] mAgacYesil, mCicek, mKelebek;
    Material mCizgiKaya, mCizgiKayaKoyu, mYosun, mHalka, mHalkaKoyu;
    Material mOrmanciGomlek, mOrmanciPantolon, mOrmanciSapka, mOrmanciBant, mOrmanciBot, mOrmanciTen, mOrmanciBiyik, mGozBeyaz, mGozSiyah, mRozet;
    bool Canli => ayar != null && ayar.canliGorunum;

    // karakter seçimi ve yüz gösterme
    readonly List<GameObject> karakterListesi = new List<GameObject>();
    readonly List<string> karakterAdListesi = new List<string>();
    readonly List<RuntimeAnimatorController> kontrolListesi = new List<RuntimeAnimatorController>();
    readonly List<bool> kaymaListesi = new List<bool>();
    bool kaymaVar;
    Transform boynKemigi;
    float basAcisi;
    int secili;
    Transform basKemigi;
    float bittiZaman;
    string carpmaSebebi = "ÇARPTIN!";
    Tur sonCarpan;

    float hiz, mesafe, px, py, pz, vy, kayma, miknatis, dokunulmaz, faz, sarsinti, sonrakiSira;
    int serit, para, rekor;
    bool kalkan;
    Vector2 dokunmaBaslangic;
    bool dokunuyor;

    // ---------------------------------------------------------------- kurulum
    // kodlar_89: açılışta bir hata olursa ekran siyah kalmasın; hata ekrana yazılır (ekran görüntüsü alınıp Claude'a gönderilir)
    void Start()
    {
        try { BaslatIc(); }
        catch (System.Exception e) { BaslatmaHatasi(e); }
    }

    void BaslatIc()
    {
        Application.targetFrameRate = 60;
        if (ayar == null) ayar = Resources.Load<OrmanAyarlar>("OrmanAyarlar");
        if (ayar == null) ayar = ScriptableObject.CreateInstance<OrmanAyarlar>();
        rekor = PlayerPrefs.GetInt("orman_rekor", 0);

        ayar = Instantiate(ayar); // asıl ayar dosyası değişmesin diye kopya üzerinde çalış
        ayar.agaclar.RemoveAll(g => g == null);
        ayar.bitkiler.RemoveAll(g => g == null);
        ayar.kayalar.RemoveAll(g => g == null);
        DonusumHazirla();
        MalzemeleriHazirla();
        IsikVeSis();
        KamerayiKur();
        if (GraphicsSettings.currentRenderPipeline != null) RenkDuzeltme();
        SesleriHazirla();
        BekciyiKur();
        if (Canli) BulutlariKur();
        EfektleriKur();
        EklerKur();
        if (ayar.ormanciVar) { OrmanciKur(); KovalayanMedineKur(); }   // kodlar_92: özel bölümde kovalayan Medine
        if (ayar.medineVar) MedineKur();
        EtaplariHazirla();
        toplamPara = PlayerPrefs.GetInt("toplam_para", 0);
        int son = PlayerPrefs.GetInt("son_etap", 0);
        etapNo = son >= 0 && son < etaplar.Length ? son : -1;
        TemaUygula(etapNo >= 0 ? etaplar[etapNo].tema : SezonTemasi);
        for (int i = 0; i < PARCA_SAYISI; i++) parcalar.Add(ParcaYap(i * PARCA_BOY - PARCA_BOY));
        Sifirla();
        OrmanciMenuyeKoy();
    }

    // Menüde Ali Baba (ormancı) karakterin arkasında, omzunun üstünden görünecek şekilde bekler
    void OrmanciMenuyeKoy()
    {
        if (ormanci == null) return;
        ormanciDurum = OrmanciDurum.Durdu;
        sahneYan = 1f;
        ormanciX = px + 0.9f; ormanciZ = pz + 1.3f;
        ormanci.position = new Vector3(ormanciX, 0, ormanciZ);
        ormanci.gameObject.SetActive(true);
    }

    Material Mat(Material m, Color renk, float parlaklik = 0.1f)
    {
        if (m != null) return m;
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        if (s == null) s = Shader.Find("Standard");
        var yeni = new Material(s) { color = renk };
        if (yeni.HasProperty("_Smoothness")) yeni.SetFloat("_Smoothness", parlaklik);
        if (yeni.HasProperty("_Glossiness")) yeni.SetFloat("_Glossiness", parlaklik);
        return yeni;
    }

    void MalzemeleriHazirla()
    {
        mYol = Mat(ayar.yol, new Color(0.78f, 0.76f, 0.70f));
        mCimen = Mat(ayar.cimen, new Color(0.33f, 0.45f, 0.18f));
        mKabuk = Mat(ayar.kabuk, new Color(0.36f, 0.27f, 0.2f));
        mKaya = Mat(ayar.kaya, new Color(0.5f, 0.5f, 0.48f));
        mYaprak = Mat(ayar.yaprak, new Color(0.13f, 0.3f, 0.15f));
        mElma = Mat(ayar.elma, new Color(0.85f, 0.12f, 0.1f), 0.7f);
        mKiyafet = Mat(ayar.kiyafet, new Color(0.24f, 0.36f, 0.18f));
        mPantolon = Mat(ayar.pantolon, new Color(0.3f, 0.22f, 0.15f));
        mTen = Mat(ayar.ten, new Color(0.88f, 0.69f, 0.52f));
        mSapka = Mat(ayar.sapka, new Color(0.78f, 0.63f, 0.37f));
        mCanta = Mat(ayar.canta, new Color(0.5f, 0.34f, 0.18f));
        mMiknatis = Mat(ayar.miknatis, new Color(0.2f, 0.5f, 1f), 0.8f);
        mKalkan = Mat(ayar.kalkan, new Color(0.3f, 0.9f, 0.4f), 0.8f);
        mSu = Mat(null, new Color(0.16f, 0.30f, 0.30f), 0.95f);
        mCamur = Mat(null, new Color(0.22f, 0.17f, 0.11f), 0.55f);
        mKopuk = Mat(null, new Color(0.72f, 0.80f, 0.78f), 0.7f);
        mAyi = Mat(null, new Color(0.22f, 0.13f, 0.07f), 0.12f);
        mAyiAcik = Mat(null, new Color(0.45f, 0.32f, 0.20f), 0.12f);
        mKozalak = Mat(null, new Color(0.38f, 0.23f, 0.11f), 0.2f);
        mKozalakAcik = Mat(null, new Color(0.58f, 0.40f, 0.21f), 0.2f);
        mGolge = Mat(null, new Color(0.05f, 0.06f, 0.04f), 0f);
        if (Canli) CanliMalzemeler();
    }

    Material AltinMalzeme(Color renk, Color isik)
    {
        var m = Parla(Mat(null, renk, 0.55f), isik);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        if (m.HasProperty("_EnvironmentReflections")) m.SetFloat("_EnvironmentReflections", 0f);
        m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        if (m.HasProperty("_GlossyReflections")) m.SetFloat("_GlossyReflections", 0f);
        m.EnableKeyword("_GLOSSYREFLECTIONS_OFF");
        return m;
    }

    static Material Parla(Material m, Color e)
    {
        m.EnableKeyword("_EMISSION");
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", e);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        return m;
    }

    // Subway Surfers tarzı canlı, sevimli renkler
    void CanliMalzemeler()
    {
        mCimen = Mat(null, new Color(0.42f, 0.64f, 0.27f), 0.05f);
        if (ayar.yol != null) mYol = new Material(ayar.yol) { color = new Color(1f, 0.90f, 0.70f) };
        else mYol = Mat(null, new Color(0.92f, 0.80f, 0.58f), 0.05f);
        mElma = Parla(Mat(null, new Color(1f, 0.08f, 0.06f), 0.85f), new Color(0.45f, 0.03f, 0.02f));   // kodlar_66: daha canlı kırmızı
        mKabuk = Mat(null, new Color(0.55f, 0.36f, 0.20f), 0.1f);
        // kodlar_69: altınlar boğuk görünmesin: gök yansıması kapalı (mavi-gri yansıma rengi bulandırıyordu),
        // iç ışık ölçülü (fazlası ekranın ton ayarında soluk limona dönüyordu), koyu altın kenar + parlak sarı orta
        mPara = AltinMalzeme(new Color(1f, 0.62f, 0.0f), new Color(0.55f, 0.30f, 0.0f));
        mParaAcik = AltinMalzeme(new Color(1f, 0.86f, 0.06f), new Color(0.62f, 0.46f, 0.0f));
        mGovde = Mat(null, new Color(0.52f, 0.33f, 0.18f), 0.1f);
        mAgacYesil = new[]
        {
            Mat(null, new Color(0.30f, 0.70f, 0.22f), 0.15f),
            Mat(null, new Color(0.45f, 0.80f, 0.24f), 0.15f),
            Mat(null, new Color(0.20f, 0.60f, 0.30f), 0.15f),
            Mat(null, new Color(0.35f, 0.66f, 0.26f), 0.15f),
        };
        mCali = Mat(null, new Color(0.26f, 0.62f, 0.22f), 0.15f);
        mMantar = Mat(null, new Color(0.92f, 0.13f, 0.10f), 0.45f);
        mBeyaz = Mat(null, new Color(0.98f, 0.96f, 0.92f), 0.2f);
        mSap = Mat(null, new Color(0.30f, 0.62f, 0.20f), 0.1f);
        mCicek = new[]
        {
            Mat(null, new Color(1f, 0.45f, 0.70f), 0.2f),
            Mat(null, new Color(1f, 0.85f, 0.15f), 0.2f),
            Mat(null, new Color(0.68f, 0.42f, 0.98f), 0.2f),
            Mat(null, new Color(1f, 1f, 1f), 0.2f),
            Mat(null, new Color(1f, 0.55f, 0.15f), 0.2f),
        };
        mCicekOrta = Mat(null, new Color(1f, 0.80f, 0.10f), 0.3f);
        mKelebek = new[]
        {
            Parla(Mat(null, new Color(1f, 0.6f, 0.1f), 0.2f), new Color(0.3f, 0.15f, 0f)),
            Parla(Mat(null, new Color(0.3f, 0.6f, 1f), 0.2f), new Color(0.05f, 0.15f, 0.3f)),
            Parla(Mat(null, new Color(1f, 0.35f, 0.65f), 0.2f), new Color(0.3f, 0.08f, 0.15f)),
        };
        mKelebekGovde = Mat(null, new Color(0.15f, 0.1f, 0.08f), 0.1f);
        mBulut = Parla(Mat(null, new Color(1f, 1f, 1f), 0f), new Color(0.45f, 0.47f, 0.5f));
        mKivilcim = Parla(Mat(null, new Color(1f, 0.9f, 0.3f), 0.5f), new Color(1.6f, 1.2f, 0.3f));
        mToz = Mat(null, new Color(0.88f, 0.78f, 0.62f), 0f);
        mKenar = Mat(null, new Color(0.62f, 0.42f, 0.25f), 0.1f);
        mCizgi = Mat(null, new Color(1f, 0.95f, 0.82f), 0.05f);
        mHizCizgi = Parla(Mat(null, new Color(1f, 1f, 1f), 0f), new Color(1f, 1f, 1f));
        mKaya = Mat(null, new Color(0.62f, 0.60f, 0.58f), 0.15f);
        mCizgiKaya = Mat(null, new Color(0.60f, 0.65f, 0.74f), 0.25f);
        mCizgiKayaKoyu = Mat(null, new Color(0.48f, 0.52f, 0.62f), 0.2f);
        mYosun = Mat(null, new Color(0.36f, 0.68f, 0.22f), 0.1f);
        mHalka = Mat(null, new Color(0.92f, 0.74f, 0.48f), 0.15f);
        mHalkaKoyu = Mat(null, new Color(0.72f, 0.50f, 0.28f), 0.15f);
    }

    void OrmanciMalzemeleri()
    {
        mOrmanciGomlek = Mat(null, new Color(0.50f, 0.58f, 0.30f), 0.1f);
        mOrmanciPantolon = Mat(null, new Color(0.30f, 0.36f, 0.20f), 0.1f);
        mOrmanciSapka = Mat(null, new Color(0.72f, 0.55f, 0.30f), 0.15f);
        mOrmanciBant = Mat(null, new Color(0.25f, 0.35f, 0.15f), 0.1f);
        mOrmanciBot = Mat(null, new Color(0.30f, 0.18f, 0.10f), 0.3f);
        mOrmanciTen = Mat(null, new Color(0.96f, 0.74f, 0.58f), 0.25f);
        mOrmanciBiyik = Mat(null, new Color(0.28f, 0.17f, 0.10f), 0.1f);
        mGozBeyaz = Mat(null, Color.white, 0.6f);
        mGozSiyah = Mat(null, new Color(0.05f, 0.05f, 0.05f), 0.8f);
        mRozet = Parla(Mat(null, new Color(1f, 0.8f, 0.2f), 0.9f), new Color(0.4f, 0.3f, 0.05f));
    }

    void IsikVeSis()
    {
        Light gunes = null;
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional) { gunes = l; break; }
        if (gunes == null) gunes = new GameObject("Güneş").AddComponent<Light>();
        gunesIsik = gunes;
        gunes.type = LightType.Directional;
        gunes.color = new Color(1f, 0.87f, 0.66f);       // sıcak akşam ışığı
        gunes.intensity = ayar.gunesGucu;
        gunes.shadows = LightShadows.Soft;
        gunes.shadowStrength = 0.85f;
        gunes.transform.rotation = Quaternion.Euler(24f, 235f, 0f); // sağ önden, alçaktan gelen ışık

        Color sis = new Color(0.82f, 0.85f, 0.72f);
        if (Canli)
        {
            gunes.color = new Color(1f, 0.96f, 0.86f);
            gunes.intensity = ayar.gunesGucu * 1.15f;
            gunes.shadowStrength = 0.6f;
            gunes.transform.rotation = Quaternion.Euler(42f, 210f, 0f);
            sis = new Color(0.72f, 0.86f, 1f);
        }
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = sis;
        RenderSettings.fogStartDistance = ayar.sisBaslangic;
        RenderSettings.fogEndDistance = ayar.sisBitis;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.72f, 0.78f, 0.62f);
        RenderSettings.ambientEquatorColor = new Color(0.52f, 0.60f, 0.38f);
        RenderSettings.ambientGroundColor = new Color(0.24f, 0.27f, 0.15f);
        if (Canli)
        {
            RenderSettings.fogStartDistance = Mathf.Max(ayar.sisBaslangic, 60f);
            RenderSettings.fogEndDistance = Mathf.Max(ayar.sisBitis, 260f);
            RenderSettings.ambientSkyColor = new Color(0.66f, 0.78f, 0.98f);
            RenderSettings.ambientEquatorColor = new Color(0.64f, 0.74f, 0.58f);
            RenderSettings.ambientGroundColor = new Color(0.44f, 0.40f, 0.30f);
            // güneşli mavi gökyüzü
            var gok = Shader.Find("Skybox/Procedural");
            if (gok != null)
            {
                var m = new Material(gok);
                if (m.HasProperty("_SkyTint")) m.SetColor("_SkyTint", new Color(0.42f, 0.64f, 1f));
                if (m.HasProperty("_GroundColor")) m.SetColor("_GroundColor", sis);
                if (m.HasProperty("_AtmosphereThickness")) m.SetFloat("_AtmosphereThickness", 0.75f);
                if (m.HasProperty("_Exposure")) m.SetFloat("_Exposure", 1.25f);
                if (m.HasProperty("_SunSize")) m.SetFloat("_SunSize", 0.06f);
                RenderSettings.skybox = m;
                gokMat = m;
                RenderSettings.sun = gunes;
            }
        }
    }

    // Renk düzeltme: daha canlı yeşiller, sıcak ton, hafif parlama ve kenar gölgesi
    void RenkDuzeltme()
    {
        var hacim = new GameObject("RenkDuzeltme").AddComponent<Volume>();
        hacim.isGlobal = true;
        hacim.priority = 10;
        var profil = ScriptableObject.CreateInstance<VolumeProfile>();
        hacim.sharedProfile = profil;
        bool c = Canli;
        var ton = profil.Add<Tonemapping>(true); ton.mode.Override(TonemappingMode.Neutral);
        var renk = profil.Add<ColorAdjustments>(true);
        renk.saturation.Override(c ? Mathf.Max(ayar.renkCanliligi, 32f) : ayar.renkCanliligi);   // kodlar_66: renkler daha canlı
        renk.contrast.Override(c ? 13f : 14f);
        renk.postExposure.Override(c ? 0.3f : 0.2f);
        var beyaz = profil.Add<WhiteBalance>(true); beyaz.temperature.Override(c ? 4f : 10f); beyaz.tint.Override(c ? 0f : -4f);
        var parlama = profil.Add<Bloom>(true); parlama.intensity.Override(c ? 0.7f : 0.5f); parlama.threshold.Override(c ? 0.95f : 1.0f); parlama.scatter.Override(0.6f); parlama.clamp.Override(6f);   // kodlar_50: aşırı parlak bozuk pikseller parlamayı patlatmasın
        var kenar = profil.Add<Vignette>(true); kenar.intensity.Override(c ? 0.14f : 0.22f); kenar.smoothness.Override(0.5f);
        var kamVeri = kam.GetUniversalAdditionalCameraData();
        if (kamVeri != null) { kamVeri.renderPostProcessing = true; kamVeri.antialiasing = AntialiasingMode.FastApproximateAntialiasing; kamVeri.stopNaN = true; }   // kodlar_49: bozuk (NaN) pikseller parlamayla ekranı beyaza boğmasın
    }

    void KamerayiKur()
    {
        kam = Camera.main;
        if (kam == null)
        {
            var g = new GameObject("Main Camera") { tag = "MainCamera" };
            kam = g.AddComponent<Camera>();
        }
        kam.clearFlags = CameraClearFlags.SolidColor;
        kam.backgroundColor = RenderSettings.fogColor;
        if (Canli && RenderSettings.skybox != null) kam.clearFlags = CameraClearFlags.Skybox;
        kam.nearClipPlane = 0.2f;
        kam.farClipPlane = Mathf.Max(260f, ayar.sisBitis + 20f);
    }

    // ---------------------------------------------------------------- yardımcılar
    GameObject Parca(PrimitiveType tip, Transform ebeveyn, Vector3 konum, Vector3 olcek, Material m, Vector3 aci = default)
    {
        var g = GameObject.CreatePrimitive(tip);
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(ebeveyn, false);
        g.transform.localPosition = konum;
        g.transform.localScale = olcek;
        g.transform.localRotation = Quaternion.Euler(aci);
        g.GetComponent<Renderer>().sharedMaterial = m;
        return g;
    }

    static Bounds Sinir(GameObject g)
    {
        var rs = g.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(g.transform.position, Vector3.one);
        Bounds b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b;
    }

    // Paketten gelen modeli istenen yüksekliğe getirip zemine oturtur.
    static void Boyutla(GameObject g, float hedefYukseklik, float zeminY)
    {
        Bounds b = Sinir(g);
        if (b.size.y > 0.01f) g.transform.localScale *= hedefYukseklik / b.size.y;
        b = Sinir(g);
        if (Mathf.Abs(b.min.y - zeminY) > 0.4f) g.transform.position += Vector3.up * (zeminY - b.min.y);
    }

    // Mixamo / Meshy karakterini kemiklerine bakarak boyutlandırır (deri sınırları ilk karede yanlış olabildiği için).
    static Transform KemikBul(GameObject g, Animator a, HumanBodyBones kemik, string ad)
    {
        if (a != null && a.avatar != null && a.isHuman)
        {
            var t = a.GetBoneTransform(kemik);
            if (t != null) return t;
        }
        foreach (var t in g.GetComponentsInChildren<Transform>(true))
        {
            string n = t.name;
            int iki = n.LastIndexOf(':');
            if (iki >= 0) n = n.Substring(iki + 1);
            if (n == ad) return t;
        }
        return null;
    }

    static void KarakteriBoyutla(GameObject k, float hedefBoy)
    {
        var a = k.GetComponentInChildren<Animator>();
        var bas = KemikBul(k, a, HumanBodyBones.Head, "Head");
        var sol = KemikBul(k, a, HumanBodyBones.LeftFoot, "LeftFoot");
        var sag = KemikBul(k, a, HumanBodyBones.RightFoot, "RightFoot");
        if (bas == null || (sol == null && sag == null)) { Boyutla(k, hedefBoy, 0f); return; }

        float Ayak() => Mathf.Min(sol != null ? sol.position.y : float.MaxValue, sag != null ? sag.position.y : float.MaxValue);
        float fark = bas.position.y - Ayak();
        if (fark < 0.0001f) { Boyutla(k, hedefBoy, 0f); return; }

        // baş kemiği boyun %86'sı kadar yukarıda, ayak bileği yerden boyun ~%4'ü kadar yüksekte durur
        float boy = fark / 0.82f;
        k.transform.localScale *= hedefBoy / boy;
        float bilek = hedefBoy * 0.045f;
        k.transform.position += Vector3.up * (bilek - Ayak());
    }

    Mesh Koni()
    {
        if (koniMesh != null) return koniMesh;
        const int n = 14;
        var v = new List<Vector3> { new Vector3(0, 1, 0), Vector3.zero };
        for (int i = 0; i <= n; i++) { float a = i * Mathf.PI * 2f / n; v.Add(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a))); }
        var t = new List<int>();
        for (int i = 0; i < n; i++)
        {
            t.Add(0); t.Add(i + 3); t.Add(i + 2);  // yan yüz
            t.Add(1); t.Add(i + 2); t.Add(i + 3);  // taban
        }
        koniMesh = new Mesh { name = "Koni" };
        koniMesh.SetVertices(v);
        koniMesh.SetTriangles(t, 0);
        koniMesh.RecalculateNormals();
        koniMesh.RecalculateBounds();
        return koniMesh;
    }

    // Orman paketi yoksa kullanılan basit ladin
    GameObject BasitLadin(Transform ebeveyn, Vector3 konum, float boy)
    {
        var kok = new GameObject("Ladin");
        kok.transform.SetParent(ebeveyn, false);
        kok.transform.localPosition = konum;
        Parca(PrimitiveType.Cylinder, kok.transform, new Vector3(0, boy * 0.5f, 0), new Vector3(boy * 0.035f, boy * 0.5f, boy * 0.035f), mKabuk);
        int kat = 7;
        for (int i = 0; i < kat; i++)
        {
            float f = i / (float)kat;
            float y = boy * (0.35f + f * 0.6f);
            float r = boy * 0.2f * (1f - f * 0.85f);
            var k = new GameObject("Dal");
            k.transform.SetParent(kok.transform, false);
            k.transform.localPosition = new Vector3(0, y - r * 0.3f, 0);
            k.transform.localScale = new Vector3(r, r * 1.3f, r);
            k.AddComponent<MeshFilter>().sharedMesh = Koni();
            k.AddComponent<MeshRenderer>().sharedMaterial = mYaprak;
        }
        return kok;
    }

    T Rastgele<T>(List<T> l) => l[Random.Range(0, l.Count)];

    // ---------------------------------------------------------------- pembe malzemeleri düzeltme
    // Kurulum, orman paketinin uyumsuz malzemeleri için uyumlu kopyalar üretir (ayar.donusKaynak -> ayar.donusHedef).
    // Burada her kopyalanan modelde eski malzeme yenisiyle değiştirilir.
    readonly Dictionary<Material, Material> donusum = new Dictionary<Material, Material>();

    void DonusumHazirla()
    {
        int n = Mathf.Min(ayar.donusKaynak.Count, ayar.donusHedef.Count);
        for (int i = 0; i < n; i++)
            if (ayar.donusKaynak[i] != null && ayar.donusHedef[i] != null) donusum[ayar.donusKaynak[i]] = ayar.donusHedef[i];
    }

    void PembeleriTemizle(GameObject g)
    {
        foreach (var r in g.GetComponentsInChildren<Renderer>(true))
        {
            if (r is BillboardRenderer) { r.enabled = false; continue; }
            var ms = r.sharedMaterials;
            bool degisti = false;
            for (int i = 0; i < ms.Length; i++)
                if (ms[i] != null && donusum.TryGetValue(ms[i], out Material yeni)) { ms[i] = yeni; degisti = true; }
            if (degisti) r.sharedMaterials = ms;
        }
    }

    // ---------------------------------------------------------------- çizgi film süsleri
    static GameObject Golgesiz(GameObject g)
    {
        var r = g.GetComponent<Renderer>();
        if (r != null) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
        return g;
    }

    T Sec<T>(T[] l) => l[Random.Range(0, l.Length)];

    // Yuvarlak ya da sivri, parlak yeşil, sevimli ağaç
    void CizgiAgac(Transform ebeveyn, Vector3 yer, float boy, bool camZorla = false)
    {
        var kok = new GameObject("CizgiAgac").transform;
        kok.SetParent(ebeveyn, false);
        kok.localPosition = yer;
        kok.localRotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
        var yesil = Sec(mAgacYesil);
        bool karli = aktifTema != null && aktifTema.karli;
        if (!camZorla && !karli && Random.value < 0.6f)
        {
            Parca(PrimitiveType.Cylinder, kok, new Vector3(0, boy * 0.22f, 0), new Vector3(boy * 0.11f, boy * 0.22f, boy * 0.11f), mGovde);
            Parca(PrimitiveType.Sphere, kok, new Vector3(0, boy * 0.66f, 0), Vector3.one * boy * 0.56f, yesil);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 2.1f + Random.value;
                Parca(PrimitiveType.Sphere, kok, new Vector3(Mathf.Cos(a) * boy * 0.2f, boy * Random.Range(0.52f, 0.8f), Mathf.Sin(a) * boy * 0.2f),
                    Vector3.one * boy * Random.Range(0.34f, 0.42f), yesil);
            }
        }
        else
        {
            Parca(PrimitiveType.Cylinder, kok, new Vector3(0, boy * 0.12f, 0), new Vector3(boy * 0.09f, boy * 0.12f, boy * 0.09f), mGovde);
            for (int i = 0; i < 3; i++)
            {
                float f = i / 3f, r = boy * 0.3f * (1f - f * 0.55f);
                var k = new GameObject("Kat").transform;
                k.SetParent(kok, false);
                k.localPosition = new Vector3(0, boy * (0.2f + f * 0.27f), 0);
                k.localScale = new Vector3(r, boy * 0.38f, r);
                k.gameObject.AddComponent<MeshFilter>().sharedMesh = Koni();
                k.gameObject.AddComponent<MeshRenderer>().sharedMaterial = karli ? (i % 2 == 0 ? mAgacYesil[1] : mKarMalzeme) : yesil;   // kışın katlar karlı
            }
        }
    }

    void Cali(Transform ebeveyn, Vector3 yer, float r)
    {
        var yesil = Random.value < 0.5f ? mCali : Sec(mAgacYesil);
        Parca(PrimitiveType.Sphere, ebeveyn, yer + Vector3.up * r * 0.35f, new Vector3(r * 1.3f, r * 0.9f, r * 1.3f), yesil);
        Parca(PrimitiveType.Sphere, ebeveyn, yer + new Vector3(r * 0.45f, r * 0.25f, r * 0.2f), Vector3.one * r * 0.8f, yesil);
        if ((aktifTema == null || aktifTema.cicek) && Random.value < 0.4f)   // üstünde birkaç renkli meyve / çiçek
            for (int i = 0; i < 3; i++)
                Golgesiz(Parca(PrimitiveType.Sphere, ebeveyn, yer + new Vector3(Random.Range(-0.4f, 0.4f) * r, r * Random.Range(0.6f, 0.8f), Random.Range(-0.4f, 0.4f) * r),
                    Vector3.one * 0.12f, Random.value < 0.5f ? mElma : Sec(mCicek)));
    }

    // Yuvarlak, mavimsi gri, üstü yosunlu sevimli kaya
    void CizgiKaya(Transform ebeveyn, Vector3 yer, float o, bool engel = false)
    {
        var kok = new GameObject("CizgiKaya").transform;
        kok.SetParent(ebeveyn, false);
        kok.localPosition = yer;
        kok.localRotation = Quaternion.Euler(0, engel ? 0 : Random.Range(0f, 360f), 0);
        Parca(PrimitiveType.Sphere, kok, new Vector3(0, 0.5f * o, 0), new Vector3(1.2f, 1f, 1.05f) * o, mCizgiKaya);
        Parca(PrimitiveType.Sphere, kok, new Vector3(0.45f * o, 0.3f * o, 0.15f * o), new Vector3(0.7f, 0.6f, 0.65f) * o, mCizgiKayaKoyu);
        if (engel) Parca(PrimitiveType.Sphere, kok, new Vector3(-0.42f * o, 0.28f * o, -0.1f * o), new Vector3(0.6f, 0.55f, 0.6f) * o, mCizgiKayaKoyu);
        Golgesiz(Parca(PrimitiveType.Sphere, kok, new Vector3(-0.1f * o, 0.96f * o, 0.05f * o), new Vector3(0.62f, 0.14f, 0.55f) * o, mYosun));
    }

    // Halkalı uçları, üstünde yosun ve mantar olan sevimli kütük
    void CizgiKutuk(Transform t, float y, float kalin, float uzun, bool mantarli)
    {
        Parca(PrimitiveType.Cylinder, t, new Vector3(0, y, 0), new Vector3(kalin, uzun / 2f, kalin), mKabuk, new Vector3(0, 0, 90));
        for (int yan = -1; yan <= 1; yan += 2)
        {
            float x = yan * (uzun / 2f + 0.005f);
            Golgesiz(Parca(PrimitiveType.Cylinder, t, new Vector3(x, y, 0), new Vector3(kalin * 0.9f, 0.012f, kalin * 0.9f), mHalka, new Vector3(0, 0, 90)));
            Golgesiz(Parca(PrimitiveType.Cylinder, t, new Vector3(x + yan * 0.004f, y, 0), new Vector3(kalin * 0.55f, 0.012f, kalin * 0.55f), mHalkaKoyu, new Vector3(0, 0, 90)));
            Golgesiz(Parca(PrimitiveType.Cylinder, t, new Vector3(x + yan * 0.008f, y, 0), new Vector3(kalin * 0.25f, 0.012f, kalin * 0.25f), mHalka, new Vector3(0, 0, 90)));
        }
        Golgesiz(Parca(PrimitiveType.Sphere, t, new Vector3(-0.2f, y + kalin * 0.45f, 0), new Vector3(0.7f, 0.14f, kalin * 0.8f), mYosun));
        if (mantarli) Mantar(t, new Vector3(0.35f, y + kalin * 0.42f, 0.05f), 0.8f);
    }

    // Kırmızı şapkalı, beyaz benekli mantar
    void Mantar(Transform ebeveyn, Vector3 yer, float o)
    {
        Golgesiz(Parca(PrimitiveType.Cylinder, ebeveyn, yer + new Vector3(0, 0.12f * o, 0), new Vector3(0.12f, 0.12f, 0.12f) * o, mBeyaz));
        Parca(PrimitiveType.Sphere, ebeveyn, yer + new Vector3(0, 0.27f * o, 0), new Vector3(0.44f, 0.26f, 0.44f) * o, mMantar);
        for (int i = 0; i < 4; i++)
        {
            float a = i * 1.57f + 0.4f;
            Golgesiz(Parca(PrimitiveType.Sphere, ebeveyn, yer + new Vector3(Mathf.Cos(a) * 0.12f * o, 0.355f * o, Mathf.Sin(a) * 0.12f * o), Vector3.one * 0.075f * o, mBeyaz));
        }
    }

    void Cicek(Transform ebeveyn, Vector3 yer)
    {
        float b = Random.Range(0.8f, 1.25f);
        Golgesiz(Parca(PrimitiveType.Cylinder, ebeveyn, yer + new Vector3(0, 0.16f * b, 0), new Vector3(0.025f, 0.16f * b, 0.025f), mSap));
        Golgesiz(Parca(PrimitiveType.Sphere, ebeveyn, yer + new Vector3(0, 0.33f * b, 0), new Vector3(0.24f, 0.06f, 0.24f) * b, Sec(mCicek)));
        Golgesiz(Parca(PrimitiveType.Sphere, ebeveyn, yer + new Vector3(0, 0.355f * b, 0), Vector3.one * 0.08f * b, mCicekOrta));
    }

    class Kelebek { public Transform t, sol, sag; public Vector3 merkez; public float faz; }
    readonly List<Kelebek> kelebekler = new List<Kelebek>();

    void KelebekYap(Transform ebeveyn, Vector3 yer)
    {
        var k = new Kelebek { merkez = yer + Vector3.up * 0.9f, faz = Random.Range(0f, 10f) };
        k.t = new GameObject("Kelebek").transform;
        k.t.SetParent(ebeveyn, false);
        k.t.localPosition = k.merkez;
        var renk = Sec(mKelebek);
        Golgesiz(Parca(PrimitiveType.Capsule, k.t, Vector3.zero, new Vector3(0.03f, 0.06f, 0.03f), mKelebekGovde, new Vector3(90, 0, 0)));
        k.sol = new GameObject("SolKanat").transform; k.sol.SetParent(k.t, false);
        k.sag = new GameObject("SagKanat").transform; k.sag.SetParent(k.t, false);
        Golgesiz(Parca(PrimitiveType.Cube, k.sol, new Vector3(-0.08f, 0, 0), new Vector3(0.15f, 0.01f, 0.12f), renk));
        Golgesiz(Parca(PrimitiveType.Cube, k.sag, new Vector3(0.08f, 0, 0), new Vector3(0.15f, 0.01f, 0.12f), renk));
        kelebekler.Add(k);
    }

    void KelebekleriUcur()
    {
        float t = Time.time;
        foreach (var k in kelebekler)
        {
            if (k.t == null) continue;
            float f = t + k.faz;
            k.t.localPosition = k.merkez + new Vector3(Mathf.Sin(f * 0.7f) * 1.1f, Mathf.Sin(f * 1.3f) * 0.3f, Mathf.Cos(f * 0.5f) * 1.4f);
            k.t.localRotation = Quaternion.Euler(0, Mathf.Cos(f * 0.7f) * 70f, 0);
            float kanat = Mathf.Sin(f * 22f) * 60f;
            k.sol.localRotation = Quaternion.Euler(0, 0, kanat);
            k.sag.localRotation = Quaternion.Euler(0, 0, -kanat);
        }
    }

    // Gökyüzünde yavaşça kayan beyaz bulutlar (oyuncuyla birlikte ilerler, hep uzakta kalır)
    Transform bulutlar;
    void BulutlariKur()
    {
        bulutlar = new GameObject("Bulutlar").transform;
        for (int i = 0; i < 14; i++)
        {
            var b = new GameObject("Bulut").transform;
            b.SetParent(bulutlar, false);
            float yan = i % 2 == 0 ? -1 : 1;
            b.localPosition = new Vector3(yan * Random.Range(18f, 90f), Random.Range(28f, 52f), Random.Range(70f, 210f));
            float o = Random.Range(4f, 8f);
            int adet = Random.Range(4, 7);
            for (int j = 0; j < adet; j++)
                Golgesiz(Parca(PrimitiveType.Sphere, b, new Vector3((j - adet / 2f) * o * 0.55f, Random.Range(-0.2f, 0.5f) * o, Random.Range(-0.4f, 0.4f) * o),
                    new Vector3(1.3f, 0.85f, 1f) * o * Random.Range(0.8f, 1.2f), mBulut));
        }
    }

    // ---------------------------------------------------------------- dünya
    Transform ParcaYap(float z)
    {
        var p = new GameObject("YolParcasi").transform;
        p.position = new Vector3(0, 0, z);
        // çakıllı yol ve çimen
        Parca(PrimitiveType.Cube, p, new Vector3(0, -0.05f, PARCA_BOY / 2), new Vector3(YOL_GENISLIK, 0.1f, PARCA_BOY), NehirTema ? NehirMalzeme() : mYol);   // nehir etabında yol yerine su
        Parca(PrimitiveType.Cube, p, new Vector3(-(YOL_GENISLIK / 2 + 35), -0.08f, PARCA_BOY / 2), new Vector3(70, 0.1f, PARCA_BOY), mCimen);
        Parca(PrimitiveType.Cube, p, new Vector3(YOL_GENISLIK / 2 + 35, -0.08f, PARCA_BOY / 2), new Vector3(70, 0.1f, PARCA_BOY), mCimen);
        if (Canli && !NehirTema)
        {
            // yolun iki yanında ahşap kenar, şeritler arasında açık renkli kesik çizgiler
            for (int yan = -1; yan <= 1; yan += 2)
            {
                Parca(PrimitiveType.Cube, p, new Vector3(yan * (YOL_GENISLIK / 2 + 0.1f), 0.06f, PARCA_BOY / 2), new Vector3(0.24f, 0.16f, PARCA_BOY), mKenar);
                for (int c = 0; c < 5; c++)
                    Golgesiz(Parca(PrimitiveType.Cube, p, new Vector3(yan * SERIT / 2, 0.004f, c * 4f + 1.2f), new Vector3(0.09f, 0.01f, 2.2f), mCizgi));
            }
        }

        int adet = ayar.agacSikligi;
        for (int yan = -1; yan <= 1; yan += 2)
        {
            for (int i = 0; i < adet; i++)
            {
                bool yakin = Random.value < (Canli ? 0.45f : 0.35f);
                float x = yan * (yakin ? Random.Range(4.5f, 9.5f) : Random.Range(9.5f, 40f));
                Vector3 yer = new Vector3(x, 0, Random.Range(0f, PARCA_BOY));
                float boy = Random.Range(14f, 24f);
                if (DagTema && Random.value < 0.55f) continue;   // dağda ağaçlar seyrek
                if (Canli && yakin && !DagTema) CizgiAgac(p, yer, Random.Range(4.5f, 7.5f));   // yol kenarında çizgi film ağaçları
                else if (Canli && aktifTema != null && !aktifTema.paketAgac) CizgiAgac(p, yer, Random.Range(8f, 14f), true);
                else if (ayar.agaclar.Count > 0)
                {
                    var a = Instantiate(Rastgele(ayar.agaclar), p); PembeleriTemizle(a);
                    a.transform.localPosition = yer;
                    a.transform.localRotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
                    Boyutla(a, boy, 0f);
                }
                else BasitLadin(p, yer, boy * 0.7f);
            }
            // yol kenarı bitkileri
            for (int i = 0; i < 9; i++)
            {
                Vector3 yer = new Vector3(yan * Random.Range(YOL_GENISLIK / 2 + 0.4f, 7f), 0, Random.Range(0f, PARCA_BOY));
                if (ayar.bitkiler.Count > 0)
                {
                    var b = Instantiate(Rastgele(ayar.bitkiler), p); PembeleriTemizle(b);
                    b.transform.localPosition = yer;
                    b.transform.localRotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
                    Boyutla(b, Random.Range(0.5f, 1.6f), 0f);
                }
                else if (Canli) Cali(p, yer, Random.Range(0.5f, 1f));
                else
                {
                    float r = Random.Range(0.4f, 0.9f);
                    Parca(PrimitiveType.Sphere, p, yer + Vector3.up * r * 0.3f, new Vector3(r * 1.6f, r, r * 1.6f), mYaprak);
                }
            }
            if (Canli)
            {
                for (int i = 0; i < (aktifTema == null || aktifTema.mantar ? 2 : 0); i++)
                {
                    var yer = new Vector3(yan * Random.Range(YOL_GENISLIK / 2 + 0.6f, 7f), 0, Random.Range(0f, PARCA_BOY));
                    int mantarSayisi = Random.Range(1, 4);
                    for (int m = 0; m < mantarSayisi; m++)
                        Mantar(p, yer + new Vector3(Random.Range(-0.35f, 0.35f), 0, Random.Range(-0.35f, 0.35f)), Random.Range(0.6f, 1.3f));
                }
                for (int i = 0; i < (aktifTema == null || aktifTema.cicek ? 6 : 0); i++)
                    Cicek(p, new Vector3(yan * Random.Range(YOL_GENISLIK / 2 + 0.45f, 6f), 0, Random.Range(0f, PARCA_BOY)));
                if ((aktifTema == null || aktifTema.kelebek) && Random.value < 0.4f)
                    KelebekYap(p, new Vector3(yan * Random.Range(YOL_GENISLIK / 2 + 0.5f, 4.5f), 0, Random.Range(2f, PARCA_BOY - 2f)));
            }
            if (Canli && !DagTema && Random.value < 0.6f)
                CizgiKaya(p, new Vector3(yan * Random.Range(4f, 12f), 0, Random.Range(0f, PARCA_BOY)), Random.Range(0.5f, 1.4f));
            else if (ayar.kayalar.Count > 0 && Random.value < (DagTema ? 1f : 0.6f))
            {
                var k = Instantiate(Rastgele(ayar.kayalar), p); PembeleriTemizle(k);
                k.transform.localPosition = new Vector3(yan * Random.Range(4f, 12f), 0, Random.Range(0f, PARCA_BOY));
                k.transform.localRotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
                Boyutla(k, Random.Range(0.6f, 2f), 0f);
                if (DagTema)   // dağda paket kayaları yola taşmasın
                {
                    Bounds sb = Sinir(k);
                    float icKenar = yan > 0 ? sb.min.x : -sb.max.x;
                    if (icKenar < YOL_GENISLIK / 2f + 1f) k.transform.position += Vector3.right * yan * (YOL_GENISLIK / 2f + 1f - icKenar);
                }
            }
        }
        if (DagTema) DagParcasi(p);
        if (NehirTema) NehirParcasi(p);   // kıyı, taşlar, sazlar   // kaya duvarları, döküntü taşlar
        return p;
    }

    void BekciyiKur()
    {
        bekci = new GameObject("Bekci").transform;
        if (ayar.karakterKontrol != null)
        {
            for (int i = 0; i < ayar.karakterler.Count; i++)
                if (ayar.karakterler[i] != null)
                {
                    karakterListesi.Add(ayar.karakterler[i]);
                    karakterAdListesi.Add(i < ayar.karakterAdlari.Count && !string.IsNullOrEmpty(ayar.karakterAdlari[i]) ? ayar.karakterAdlari[i] : ayar.karakterler[i].name);
                    // her karakterin kendi koşu / zıplama / kayma animasyonları (yoksa ortak olanlar)
                    kontrolListesi.Add(i < ayar.karakterKontroller.Count && ayar.karakterKontroller[i] != null ? ayar.karakterKontroller[i] : ayar.karakterKontrol);
                    kaymaListesi.Add(i < ayar.karakterKaymaVar.Count ? ayar.karakterKaymaVar[i] : ayar.kaymaAnimasyonuVar);
                }
            if (karakterListesi.Count == 0 && ayar.karakter != null)
            {
                karakterListesi.Add(ayar.karakter); karakterAdListesi.Add(ayar.karakter.name);
                kontrolListesi.Add(ayar.karakterKontrol); kaymaListesi.Add(ayar.kaymaAnimasyonuVar);
            }
        }
        secili = Mathf.Clamp(PlayerPrefs.GetInt("orman_karakter", 0), 0, Mathf.Max(0, karakterListesi.Count - 1));
        KarakterYukle();

        for (int i = 0; i < 3; i++)
        {
            var y = Parca(PrimitiveType.Sphere, bekci, Vector3.zero, new Vector3(0.22f, 0.08f, 0.32f), mKalkan);
            kalkanYapraklari.Add(y.transform);
        }
    }

    void KarakterDegistir(int yon)
    {
        if (karakterListesi.Count < 2) return;
        secili = (secili + yon + karakterListesi.Count) % karakterListesi.Count;
        PlayerPrefs.SetInt("orman_karakter", secili); PlayerPrefs.Save();
        KarakterYukle();
        Cal(sSerit, 0.4f);
    }

    // Seçili karakteri (ya da basit bekçiyi) sıfırdan kurar
    void KarakterYukle()
    {
        Quaternion eskiAci = model != null ? model.localRotation : Quaternion.identity;
        if (model != null) Destroy(model.gameObject);
        model = new GameObject("Model").transform;
        model.SetParent(bekci, false);
        model.localRotation = eskiAci;
        anim = null; basKemigi = null; boynKemigi = null; basAcisi = 0f; gercekKarakter = false;

        Transform Mafsal(string ad, Vector3 konum)
        {
            var m = new GameObject(ad).transform;
            m.SetParent(model, false);
            m.localPosition = konum;
            return m;
        }
        if (karakterListesi.Count > 0 && ayar.karakterKontrol != null)
        {
            // Mixamo / Meshy'den gelen gerçek karakter
            var k = Instantiate(aliBabaOyuncu ? ayar.ormanciModel : karakterListesi[secili], model);   // kodlar_92: özel bölümde koşan Ali Baba
            k.transform.localPosition = Vector3.zero;
            k.transform.localRotation = Quaternion.identity;
            PembeleriTemizle(k);
            KarakteriBoyutla(k, 1.8f);
            anim = k.GetComponentInChildren<Animator>();
            if (anim == null) anim = k.AddComponent<Animator>();
            SapkaYeriniOlc(k, KemikBul(k, anim, HumanBodyBones.Head, "Head"));   // şapka başın tepesine otursun (bağlama pozunda ölçülür)
            anim.runtimeAnimatorController = aliBabaOyuncu ? ayar.ormanciKontrol : secili < kontrolListesi.Count && kontrolListesi[secili] != null ? kontrolListesi[secili] : ayar.karakterKontrol;
            kaymaVar = aliBabaOyuncu ? false : secili < kaymaListesi.Count ? kaymaListesi[secili] : ayar.kaymaAnimasyonuVar;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (var r in k.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.updateWhenOffscreen = true;
            basKemigi = KemikBul(k, anim, HumanBodyBones.Head, "Head");
            boynKemigi = KemikBul(k, anim, HumanBodyBones.Neck, "Neck");
            basAcisi = aliBabaOyuncu ? 0f : BasAcisiBul(KarakterAdi);
            gercekKarakter = true;
            pAyak = new AyakTutucu(k, anim, 1.8f, ayar.ayakYuksekligi);
            solBacak = Mafsal("SolBacak", Vector3.zero); sagBacak = Mafsal("SagBacak", Vector3.zero);
            solKol = Mafsal("SolKol", Vector3.zero); sagKol = Mafsal("SagKol", Vector3.zero);
        }
        else BasitBekci(Mafsal);
        SapkaTak();
    }

    string KarakterAdi => karakterAdListesi.Count > 0 ? karakterAdListesi[secili] : "Bekçi";

    float BasAcisiBul(string ad)
    {
        if (ayar.basAyarlari == null || string.IsNullOrEmpty(ad)) return 0f;
        string a = ad.Trim().ToUpperInvariant().Replace('İ', 'I');
        foreach (var b in ayar.basAyarlari)
        {
            if (b == null || string.IsNullOrEmpty(b.karakterAdi)) continue;
            string k = b.karakterAdi.Trim().ToUpperInvariant().Replace('İ', 'I');
            if (a == k || a.Contains(k)) return b.basYukari;
        }
        return 0f;
    }

    // Animasyon pozu her karede uygulandıktan sonra başı biraz yukarı kaldırır (yarısı boyundan, yarısı baştan)
    void LateUpdate()
    {
        MedineKodlaKiz();
        // Ali Baba ve Medine'nin ayakları yere gömülmesin / havada kalmasın
        if (oAyak != null && ormanci != null && ormanci.gameObject.activeInHierarchy) oAyak.Oturt(ormanci.position.y, Time.deltaTime);
        if (mAyak != null && medine != null && medine.gameObject.activeInHierarchy) mAyak.Oturt(medine.position.y, Time.deltaTime);
        if (pAyak != null && gercekKarakter && bekci != null) pAyak.Oturt(bekci.position.y + KaykayYuksekligi, Time.deltaTime, vy == 0f && kayma <= 0f && ucmaSure <= 0f);   // oyuncu: sadece yerde koşarken/dururken
        // Ali Baba yakaladıktan sonra durunca başını sağa sola çevirmesin: baş ve boyun düz kalır
        if (oAnim != null && ormanciDurum == OrmanciDurum.Durdu)
        {
            if (oBoyunKemik != null) oBoyunKemik.localRotation = oBoyunDuz;
            if (oBasKemik != null) oBasKemik.localRotation = oBasDuz;
        }
        if (!gercekKarakter || model == null || Mathf.Abs(basAcisi) < 0.01f) { SapkaGuncelle(); return; }
        Vector3 eksen = model.right;
        if (boynKemigi != null && basKemigi != null)
        {
            boynKemigi.rotation = Quaternion.AngleAxis(-basAcisi * 0.5f, eksen) * boynKemigi.rotation;
            basKemigi.rotation = Quaternion.AngleAxis(-basAcisi * 0.5f, eksen) * basKemigi.rotation;
        }
        else if (basKemigi != null)
            basKemigi.rotation = Quaternion.AngleAxis(-basAcisi, eksen) * basKemigi.rotation;
        SapkaGuncelle();
    }

    // Karakter indirilmediyse kullanılan, basit şekillerden yapılmış bekçi
    void BasitBekci(System.Func<string, Vector3, Transform> Mafsal)
    {
        solBacak = Mafsal("SolBacak", new Vector3(-0.13f, 0.84f, 0));
        sagBacak = Mafsal("SagBacak", new Vector3(0.13f, 0.84f, 0));
        Parca(PrimitiveType.Capsule, solBacak, new Vector3(0, -0.42f, 0), new Vector3(0.18f, 0.42f, 0.18f), mPantolon);
        Parca(PrimitiveType.Capsule, sagBacak, new Vector3(0, -0.42f, 0), new Vector3(0.18f, 0.42f, 0.18f), mPantolon);
        Parca(PrimitiveType.Capsule, model, new Vector3(0, 1.17f, 0), new Vector3(0.5f, 0.4f, 0.36f), mKiyafet);
        solKol = Mafsal("SolKol", new Vector3(-0.33f, 1.45f, 0));
        sagKol = Mafsal("SagKol", new Vector3(0.33f, 1.45f, 0));
        Parca(PrimitiveType.Capsule, solKol, new Vector3(0, -0.3f, 0), new Vector3(0.13f, 0.3f, 0.13f), mKiyafet);
        Parca(PrimitiveType.Capsule, sagKol, new Vector3(0, -0.3f, 0), new Vector3(0.13f, 0.3f, 0.13f), mKiyafet);
        Parca(PrimitiveType.Cube, model, new Vector3(0, 1.2f, -0.27f), new Vector3(0.4f, 0.5f, 0.22f), mCanta);
        Parca(PrimitiveType.Sphere, model, new Vector3(0, 1.72f, 0), Vector3.one * 0.3f, mTen);
        Parca(PrimitiveType.Cylinder, model, new Vector3(0, 1.84f, 0), new Vector3(0.58f, 0.02f, 0.58f), mSapka);
        Parca(PrimitiveType.Cylinder, model, new Vector3(0, 1.93f, 0), new Vector3(0.3f, 0.08f, 0.3f), mSapka);
    }

    // ---------------------------------------------------------------- engeller ve toplananlar
    Nesne NesneYap(Tur tur, float x, float z)
    {
        var kok = new GameObject(tur.ToString());
        kok.transform.position = new Vector3(x, 0, z);
        var t = kok.transform;
        float y = 0;
        switch (tur)
        {
            case Tur.Kutuk:
                if (Canli) { CizgiKutuk(t, 0.33f, 0.68f, 1.6f, true); break; }
                if (KutukModeli(t, 0f, 0.65f)) break;
                Parca(PrimitiveType.Cylinder, t, new Vector3(0, 0.32f, 0), new Vector3(0.64f, 0.78f, 0.64f), mKabuk, new Vector3(0, 0, 90));
                Parca(PrimitiveType.Cylinder, t, new Vector3(-0.78f, 0.32f, 0), new Vector3(0.56f, 0.01f, 0.56f), mSapka, new Vector3(0, 0, 90));
                Parca(PrimitiveType.Cylinder, t, new Vector3(0.78f, 0.32f, 0), new Vector3(0.56f, 0.01f, 0.56f), mSapka, new Vector3(0, 0, 90));
                Parca(PrimitiveType.Sphere, t, new Vector3(0.2f, 0.6f, 0), new Vector3(0.6f, 0.12f, 0.4f), mYaprak);
                break;
            case Tur.Dal:
                Parca(PrimitiveType.Cylinder, t, new Vector3(-0.85f, 1.0f, 0), new Vector3(0.22f, 1.0f, 0.22f), mKabuk);
                Parca(PrimitiveType.Cylinder, t, new Vector3(0.85f, 1.0f, 0), new Vector3(0.22f, 1.0f, 0.22f), mKabuk);
                if (Canli)
                {
                    CizgiKutuk(t, 1.5f, 0.42f, 2.1f, false);
                    for (int i = 0; i < 4; i++)
                        Parca(PrimitiveType.Sphere, t, new Vector3(-0.75f + i * 0.5f, 1.72f + (i % 2) * 0.06f, 0), new Vector3(0.48f, 0.26f, 0.42f), Sec(mAgacYesil));
                    break;
                }
                if (KutukModeli(t, 1.3f, 0.42f)) break;
                Parca(PrimitiveType.Cylinder, t, new Vector3(0, 1.5f, 0), new Vector3(0.36f, 1.0f, 0.36f), mKabuk, new Vector3(0, 0, 90));
                for (int i = 0; i < 5; i++)
                    Parca(PrimitiveType.Sphere, t, new Vector3(-0.8f + i * 0.4f, 1.72f + (i % 2) * 0.08f, 0), new Vector3(0.5f, 0.3f, 0.45f), mYaprak);
                break;
            case Tur.Kaya:
                if (Canli) { CizgiKaya(t, Vector3.zero, 1.35f, true); break; }
                if (ayar.kayalar.Count > 0)
                {
                    var k = Instantiate(Rastgele(ayar.kayalar), t); PembeleriTemizle(k);
                    k.transform.localPosition = Vector3.zero;
                    Bounds b = Sinir(k);
                    float genis = Mathf.Max(b.size.x, b.size.z, 0.01f);
                    k.transform.localScale *= 1.6f / genis;
                    b = Sinir(k);
                    if (b.size.y < 1.3f) { var s = k.transform.localScale; s.y *= 1.3f / Mathf.Max(b.size.y, 0.01f); k.transform.localScale = s; }
                    b = Sinir(k);
                    k.transform.position += Vector3.up * (0f - b.min.y);
                }
                else
                {
                    Parca(PrimitiveType.Sphere, t, new Vector3(0, 0.7f, 0), new Vector3(1.6f, 1.5f, 1.4f), mKaya);
                    Parca(PrimitiveType.Sphere, t, new Vector3(0.2f, 1.35f, 0), new Vector3(0.8f, 0.2f, 0.6f), mYaprak);
                }
                break;
            case Tur.Elma:
                y = 0.8f;
                if (Etapta) etapParaMax += Canli ? 5 : 2;
                float eb = Canli ? 0.5f : 0.38f;
                Parca(PrimitiveType.Sphere, t, Vector3.zero, Vector3.one * eb, mElma);
                Parca(PrimitiveType.Sphere, t, new Vector3(0.08f, eb * 0.58f, 0), new Vector3(0.2f, 0.06f, 0.1f) * (eb / 0.38f), mKalkan);
                break;
            case Tur.Para:
                y = 0.85f;
                if (Etapta) etapParaMax += 1;
                Golgesiz(Parca(PrimitiveType.Cylinder, t, Vector3.zero, new Vector3(0.6f, 0.05f, 0.6f), mPara, new Vector3(90, 0, 0)));
                Golgesiz(Parca(PrimitiveType.Cylinder, t, Vector3.zero, new Vector3(0.38f, 0.065f, 0.38f), mParaAcik, new Vector3(90, 0, 0)));
                break;
            case Tur.Balon:
            case Tur.Kaykay:
            case Tur.IkiKat:
            case Tur.Turbo:
                y = 1.0f;
                GucGorseli(t, tur);
                break;
            case Tur.Miknatis:
            case Tur.Kalkan:
                y = 1.0f;
                Parca(PrimitiveType.Sphere, t, Vector3.zero, Vector3.one * 0.6f, tur == Tur.Miknatis ? mMiknatis : mKalkan);
                break;
        }
        var n = new Nesne { go = kok, tur = tur, x = x, y = y, z = z };
        if (tur == Tur.Dere) DereYap(n);
        else if (tur == Tur.Kozalak) KozalakYap(n);
        else if (tur == Tur.Ayi) AyiYap(n);
        else if (DagTuru(tur)) DagNesnesiYap(n);
        else if (tur == Tur.Girdap || tur == Tur.Selale) NehirNesnesiYap(n);
        else if (YeniToplanir(tur)) YeniNesneYap(n);   // anahtar, harf, gizemli kutu
        kok.transform.position = new Vector3(x, y, z);
        nesneler.Add(n);
        return n;
    }

    // Yolu enine kesen dere: üstünden zıplamak gerekir
    void DereYap(Nesne n)
    {
        var t = n.go.transform;
        float gen = YOL_GENISLIK + 16f;
        Parca(PrimitiveType.Cube, t, new Vector3(0, -0.01f, 0), new Vector3(gen, 0.06f, 2.4f), mSu);
        Parca(PrimitiveType.Cube, t, new Vector3(0, -0.015f, -1.38f), new Vector3(gen, 0.06f, 0.42f), mCamur);
        Parca(PrimitiveType.Cube, t, new Vector3(0, -0.015f, 1.38f), new Vector3(gen, 0.06f, 0.42f), mCamur);
        for (int i = 0; i < 10; i++)
        {
            float yan = i % 2 == 0 ? -1 : 1;
            float r = Random.Range(0.25f, 0.55f);
            Parca(PrimitiveType.Sphere, t, new Vector3(yan * Random.Range(YOL_GENISLIK / 2 + 0.3f, gen / 2), r * 0.25f, (Random.value < 0.5f ? -1 : 1) * Random.Range(1.1f, 1.6f)),
                new Vector3(r * 1.3f, r * 0.7f, r), mKaya);
        }
        // akıntıyı gösteren köpük çizgileri
        n.parcalar = new Transform[9];
        for (int i = 0; i < n.parcalar.Length; i++)
            n.parcalar[i] = Parca(PrimitiveType.Cube, t, new Vector3(Random.Range(-gen / 2, gen / 2), 0.025f, Random.Range(-1f, 1f)),
                new Vector3(Random.Range(0.4f, 1.1f), 0.01f, 0.05f), mKopuk).transform;
    }

    // Ağaçtan düşen dev kozalak: yerdeki gölgesi büyüyünce şerit değiştir ya da zıpla
    void KozalakYap(Nesne n)
    {
        var t = n.go.transform;
        n.golge = Parca(PrimitiveType.Cylinder, t, new Vector3(0, 0.012f, 0), new Vector3(0.3f, 0.005f, 0.3f), mGolge).transform;
        n.govde = new GameObject("Kozalak").transform;
        n.govde.SetParent(t, false);
        var ic = new GameObject("Ic").transform;          // dönme merkezi ortada olsun
        ic.SetParent(n.govde, false);
        ic.localPosition = new Vector3(0, -0.32f, 0);
        Parca(PrimitiveType.Sphere, ic, new Vector3(0, 0.33f, 0), new Vector3(0.36f, 0.62f, 0.36f), mKozalak);
        for (int i = 0; i < 5; i++)
        {
            float r = 0.34f * (1f - i * 0.15f);
            var k = new GameObject("Pul");
            k.transform.SetParent(ic, false);
            k.transform.localPosition = new Vector3(0, 0.06f + i * 0.11f, 0);
            k.transform.localScale = new Vector3(r, 0.2f, r);
            k.transform.localRotation = Quaternion.Euler(0, i * 37f, 0);
            k.AddComponent<MeshFilter>().sharedMesh = Koni();
            k.AddComponent<MeshRenderer>().sharedMaterial = i % 2 == 0 ? mKozalak : mKozalakAcik;
        }
        n.ky = 14f;
        n.govde.gameObject.SetActive(false);
        n.golge.gameObject.SetActive(false);
    }

    // Yolda bir yandan öbür yana yürüyen boz ayı
    void AyiYap(Nesne n)
    {
        var t = n.go.transform;
        n.govde = new GameObject("Ayi").transform;
        n.govde.SetParent(t, false);
        var g = n.govde;
        Parca(PrimitiveType.Capsule, g, new Vector3(0, 0.8f, 0), new Vector3(0.85f, 0.75f, 0.95f), mAyi, new Vector3(90, 0, 0));   // gövde
        Parca(PrimitiveType.Sphere, g, new Vector3(0, 1.18f, 0.25f), new Vector3(0.72f, 0.55f, 0.75f), mAyi);                     // omuz tümseği
        Parca(PrimitiveType.Sphere, g, new Vector3(0, 1.05f, 0.95f), new Vector3(0.58f, 0.55f, 0.6f), mAyi);                      // baş
        Parca(PrimitiveType.Sphere, g, new Vector3(0, 0.96f, 1.25f), new Vector3(0.3f, 0.25f, 0.36f), mAyiAcik);                  // burun
        Parca(PrimitiveType.Sphere, g, new Vector3(0, 1.0f, 1.43f), Vector3.one * 0.1f, mGolge);                                   // burun ucu
        Parca(PrimitiveType.Sphere, g, new Vector3(-0.21f, 1.33f, 0.9f), Vector3.one * 0.18f, mAyi);                               // kulaklar
        Parca(PrimitiveType.Sphere, g, new Vector3(0.21f, 1.33f, 0.9f), Vector3.one * 0.18f, mAyi);
        Parca(PrimitiveType.Sphere, g, new Vector3(-0.14f, 1.12f, 1.2f), Vector3.one * 0.07f, mGolge);                             // gözler
        Parca(PrimitiveType.Sphere, g, new Vector3(0.14f, 1.12f, 1.2f), Vector3.one * 0.07f, mGolge);
        n.parcalar = new Transform[4];
        int b = 0;
        foreach (var yer in new[] { new Vector3(-0.28f, 0.6f, 0.55f), new Vector3(0.28f, 0.6f, 0.55f), new Vector3(-0.28f, 0.6f, -0.5f), new Vector3(0.28f, 0.6f, -0.5f) })
        {
            var mafsal = new GameObject("Bacak").transform;
            mafsal.SetParent(g, false);
            mafsal.localPosition = yer;
            Parca(PrimitiveType.Capsule, mafsal, new Vector3(0, -0.3f, 0), new Vector3(0.3f, 0.32f, 0.3f), mAyi);
            n.parcalar[b++] = mafsal;
        }
    }

    // Paketteki gerçek kütük modelini yola enine yerleştirir. Model yoksa false döner.
    bool KutukModeli(Transform ebeveyn, float altY, float kalinlik)
    {
        if (ayar.kutukler.Count == 0) return false;
        var k = Instantiate(Rastgele(ayar.kutukler), ebeveyn);
        PembeleriTemizle(k);
        k.transform.localPosition = Vector3.zero;
        k.transform.localRotation = Quaternion.identity;
        Bounds b = Sinir(k);
        if (b.size.z > b.size.x) { k.transform.localRotation = Quaternion.Euler(0, 90, 0); b = Sinir(k); }
        if (b.size.y > b.size.x) { k.transform.localRotation = k.transform.localRotation * Quaternion.Euler(0, 0, 90); b = Sinir(k); }
        k.transform.localScale *= 1.75f / Mathf.Max(b.size.x, 0.01f);
        b = Sinir(k);
        var s = k.transform.localScale;
        s.y *= kalinlik / Mathf.Max(b.size.y, 0.01f);
        k.transform.localScale = s;
        b = Sinir(k);
        k.transform.position += new Vector3(ebeveyn.position.x - b.center.x, ebeveyn.position.y + altY - b.min.y, ebeveyn.position.z - b.center.z);
        return true;
    }

    void SiraUret(float z)
    {
        float dereS = Etapta ? (AktifEtap.dere ? 0.14f : 0f) : ayar.dereSikligi;
        float ayiS = Etapta ? (AktifEtap.ayi ? 0.12f : 0f) : ayar.ayiSikligi;
        float kozS = Etapta ? (AktifEtap.kozalak ? 0.22f : 0f) : ayar.kozalakSikligi;
        if (DagEtabi && DagSirasi(z)) return;
        if (NehirEtabi && NehirSirasi(z)) return;
        if (YeniSira(z)) return;   // kütük köprü; ayrıca anahtar / harf / kutu ekler   // nehir etabı: girdap, şelale   // dağ etabı: yuvarlanan kaya / kütük, devrilen ağaç
        if (z > 150f && Random.value < dereS) { DereSirasi(z); return; }
        if (z > 200f && Random.value < ayiS) { AyiSirasi(z); return; }
        var seritler = new List<int> { -1, 0, 1 };
        for (int i = 0; i < 3; i++) { int j = Random.Range(i, 3); (seritler[i], seritler[j]) = (seritler[j], seritler[i]); }
        float ikiEngel = Etapta ? 0.45f + 0.08f * etapNo : 0.45f;                 // etap ilerledikçe iki şerit kapalı sıralar artar
        float ucSerit = Etapta && z > 120f ? 0.08f + 0.04f * etapNo : 0f;         // üç şerit kapalı: zıplamak ya da kaymak şart
        if (Random.value < ucSerit)
        {
            bool alttan = Random.value < 0.5f;                                      // hepsi dal (kay) ya da hepsi kütük (zıpla) ya da karışık
            for (int i = 0; i < 3; i++)
            {
                Tur ut = alttan ? Tur.Dal : Tur.Kutuk;
                if (Random.value < 0.25f) ut = ut == Tur.Dal ? Tur.Kutuk : Tur.Dal;
                NesneYap(ut, seritler[i] * SERIT, z);
            }
            return;
        }
        int adet = Random.value < 1f - ikiEngel ? 1 : 2;
        bool kayaVar = false;
        for (int i = 0; i < adet; i++)
        {
            Tur t = (Tur)Random.Range(0, 3);
            if (t == Tur.Kaya) { if (kayaVar && adet == 2) t = Tur.Kutuk; kayaVar = true; }
            if (z > 80f && Random.value < kozS) t = Tur.Kozalak;
            NesneYap(t, seritler[i] * SERIT, z);
        }
        float bos = seritler[adet] * SERIT;
        if (Random.value < (DagEtabi ? 0.9f : 0.8f)) for (int k = 0; k < 5; k++) NesneYap(ToplanacakTur(), bos, z + 2f + k * 2.4f);
        else NesneYap(RastgeleGuc(), bos, z + 4f);
    }

    Tur ToplanacakTur() => !Canli ? Tur.Elma : (Random.value < 0.1f ? Tur.Elma : Tur.Para);

    void DereSirasi(float z)
    {
        NesneYap(Tur.Dere, 0, z);
        float x = Random.Range(-1, 2) * SERIT;
        for (int k = -2; k <= 2; k++)
        {
            var e = NesneYap(ToplanacakTur(), x, z + k * 1.6f);
            float f = k * 1.6f / 4f;
            e.y = 0.8f + 1.3f * (1f - f * f);   // dere üstünde kavis çizen elmalar
        }
    }

    void AyiSirasi(float z)
    {
        int s = Random.Range(-1, 2);
        var a = NesneYap(Tur.Ayi, s * SERIT, z);
        a.hiz2 = (s == 0 ? (Random.value < 0.5f ? -1f : 1f) : -s) * 1.4f;
    }

    void KozalakIlerlet(Nesne n, float dt)
    {
        if (!n.basladi && n.z - pz < hiz * 1.2f + 1f)
        {
            n.basladi = true;
            n.govde.gameObject.SetActive(true);
            n.golge.gameObject.SetActive(true);
        }
        if (!n.basladi) return;
        if (n.ky > 0f)
        {
            n.hiz2 -= 24f * dt;
            n.ky = Mathf.Max(0f, n.ky + n.hiz2 * dt);
            n.govde.Rotate(160f * dt, 40f * dt, 90f * dt);
            if (n.ky <= 0f) { n.govde.localRotation = Quaternion.identity; Cal(sCarp, 0.25f, 1.8f); }
        }
        n.govde.localPosition = new Vector3(0, n.ky + 0.32f, 0);
        float s = Mathf.Lerp(0.95f, 0.25f, n.ky / 14f);
        n.golge.localScale = new Vector3(s, 0.005f, s);
    }

    void AyiIlerlet(Nesne n, float dt)
    {
        if (!n.basladi && n.z - pz < 50f) { n.basladi = true; Cal(sHirlama, 0.8f); }
        if (n.basladi)
        {
            n.x += n.hiz2 * dt;
            if (n.x > SERIT) { n.x = SERIT; n.hiz2 = -Mathf.Abs(n.hiz2); }
            if (n.x < -SERIT) { n.x = -SERIT; n.hiz2 = Mathf.Abs(n.hiz2); }
        }
        n.go.transform.position = new Vector3(n.x, 0, n.z);
        n.govde.localRotation = Quaternion.Slerp(n.govde.localRotation, Quaternion.Euler(0, n.hiz2 > 0 ? 90f : -90f, 0), Mathf.Min(1f, dt * 6f));
        float f = Time.time * 7f;
        for (int i = 0; i < n.parcalar.Length; i++)
            n.parcalar[i].localRotation = Quaternion.Euler(Mathf.Sin(f + (i == 0 || i == 3 ? 0f : Mathf.PI)) * (n.basladi ? 28f : 5f), 0, 0);
    }

    void DereIlerlet(Nesne n, float dt)
    {
        float gen = YOL_GENISLIK + 16f;
        foreach (var c in n.parcalar)
        {
            var p = c.localPosition;
            p.x += 1.8f * dt;
            if (p.x > gen / 2) p.x -= gen;
            c.localPosition = p;
        }
    }

    // ---------------------------------------------------------------- oyun akışı
    void Sifirla()
    {
        foreach (var n in nesneler) Destroy(n.go);
        nesneler.Clear();
        if (ormanci != null) { ormanciDurum = OrmanciDurum.Gizli; ormanci.gameObject.SetActive(false); }
        if (medine != null) { medineDurum = MedineDurum.Gizli; medine.gameObject.SetActive(false); }
        hiz = ayar.baslangicHizi; mesafe = 0; px = 0; py = 0; pz = 0; vy = 0; kayma = 0;
        miknatis = 0; dokunulmaz = 0; serit = 0; para = 0; kalkan = false;
        sonrakiSira = 50f;
        for (int i = 0; i < parcalar.Count; i++) parcalar[i].position = new Vector3(0, 0, i * PARCA_BOY - PARCA_BOY);
        if (bitisKapisi != null) { Destroy(bitisKapisi); bitisKapisi = null; }
        etapParaMax = 0; bitisKuruldu = false;
        TebrikcileriTemizle();
        EklerSifirla();
    }

    void Basla()
    {
        Sifirla(); durum = Durum.Oyun;
        etapBaslangic = Time.time;
        if (Etapta)
        {
            hiz = AktifEtap.hizBas;
            bitisZ = float.MaxValue;   // kapı, mesafe ve para hedefi tamamlanınca kurulur
        }
        if (ormanci != null)
        {
            ormanciDurum = OrmanciDurum.Kovaliyor; kovalamaBas = Time.time;
            ormanciX = px - 0.8f; ormanciZ = pz - 1.6f;
            Cal(sDuduk, 0.55f);
        }
        EklerBasla();
    }

    void Bitir(Tur sebep, Nesne carpan = null)
    {
        ormanciYanda = false;
        sahneYan = serit > 0 ? -1f : 1f;
        // engelin içine girmiş görünmesin: oyuncuyu engelin önüne geri al
        if (carpan != null)
        {
            float geri = sebep == Tur.YuvarlananKaya ? 1.7f : sebep == Tur.YuvarlananKutuk ? 0.9f : sebep == Tur.DevrilenAgac ? 0.55f : sebep == Tur.Kaya ? (Canli ? 1.35f : 1.05f) : sebep == Tur.Ayi ? 1.35f : sebep == Tur.Kutuk ? 0.8f : sebep == Tur.Dal ? 0.55f : 0f;
            if (geri > 0f) pz = Mathf.Min(pz, carpan.z - geri);
            ormanciYanda = geri > 0f;
            engelZ = carpan.z;
            engelBosluk = sebep == Tur.Kaya || sebep == Tur.Ayi || sebep == Tur.YuvarlananKaya ? 1.05f : 0.65f;   // kütük ince, dalın direkleri ince
        }
        // sahneyi temizle: çarpılan engel dışında yakındaki engeller ve paralar kaybolur (Ali Baba ve Medine içlerinde kalmasın)
        for (int i = nesneler.Count - 1; i >= 0; i--)
        {
            var n = nesneler[i];
            if (n == carpan) continue;
            if (n.z > pz - 5f && n.z < pz + 10f) { Destroy(n.go); nesneler.RemoveAt(i); }
        }
        durum = Durum.Bitti;
        sonCarpan = sebep;
        bittiZaman = Time.time;
        carpmaSebebi = sebep == Tur.Girdap ? "GİRDABA KAPILDIN!" : NehirEtabi ? "SAL ÇARPTI!" : DagTuru(sebep) ? DagCarpmaYazisi(sebep) : sebep == Tur.Dere ? "SUYA DÜŞTÜN!" : sebep == Tur.Kozalak ? "KOZALAK ÇARPTI!" : sebep == Tur.Ayi ? "AYIYA YAKALANDIN!" : "ÇARPTIN!";
        sarsinti = 0.4f;
        Cal(sCarp, 0.9f);
        KivilcimAt(new Vector3(px, py + 1.2f, pz + 0.3f), mKivilcim, 14, 4.5f, 0.14f, true, 0.7f);
        if (ormanci != null)
        {
            // ormancı arkadan koşarak gelir; uzaktaysa kameranın arkasından başlar
            // kamera artık karakterin önüne geçip yüzüne bakıyor; ormancı karakterin arkasında (yolun ilerisinde) durur
            if (ormanciDurum == OrmanciDurum.Kovaliyor) ormanciX = px + sahneYan * 1.6f;
            else { ormanciX = px + sahneYan * 2.5f; ormanciZ = pz + 8f; }
            ormanciDurum = OrmanciDurum.Yakaliyor;
            ormanci.gameObject.SetActive(true);
            if (medine != null && !AliBabaBolumu)   // kodlar_92: özel bölümde kovalayan zaten Medine
            {
                medineTebrik = false;
                medineDurum = MedineDurum.Bekliyor; medineBasla = Time.time + 0.7f;
                medineX = px + sahneYan * 2.8f; medineZ = pz + 9f;
                var sozler = ayar.medineSozleri;
                medineSoz = sozler != null && sozler.Count > 0 ? sozler[Random.Range(0, sozler.Count)] : "ALİ! ÇOCUKLARI RAHAT BIRAK!";
            }
            Cal(sDuduk, 0.6f, 1.05f);
        }
        KivilcimAt(new Vector3(px, py + 0.2f, pz + 0.3f), mToz, 10, 3f, 0.3f, false, 0.7f);
        if (!Etapta && Skor > rekor) { rekor = Skor; PlayerPrefs.SetInt("orman_rekor", rekor); }
        EklerBitir();
        toplamPara += para * OzelKat;
        PlayerPrefs.SetInt("toplam_para", toplamPara);
        PlayerPrefs.Save();
    }

    // para: 1 puan değerinde 5 skor; elma 5 para değerindedir
    int Skor => (Mathf.FloorToInt(mesafe) + para * 5 + bonusPuan) * SkorCarpani * OzelKat;   // kodlar_92: özel bölümde iki kat   // bonusPuan: kombo, kıl payı, takla, turbo

    void Hareket(int yon)
    {
        if (durum != Durum.Oyun) return;
        int yeni = Mathf.Clamp(serit + yon, -1, 1);
        if (yeni != serit && !SeritAcik(yeni)) { YanCarpma(); return; }   // köprünün yan duvarı
        if (yeni != serit) { Cal(sSerit, 0.25f); sonSeritZaman = Time.time; OgreticiOlay(0); }
        serit = yeni;
    }
    void Zipla()
    {
        if (durum != Durum.Oyun || py > zeminY + 0.001f || ucmaSure > 0f) return;
        vy = 9.5f * ZiplamaCarpani; kayma = 0;
        OgreticiOlay(1);
        GorevSay(GorevTur.Zipla, 1);
        // kodlar_71: kaykaydayken zıplama animasyonu yok (bacaklarını sallayıp kaykaydan kalkıyordu); kaykayla birlikte yükselir
        if (anim != null && !(kaykay > 0f && !NehirTema)) { anim.ResetTrigger("Kay"); anim.SetTrigger("Zipla"); }
        Cal(sZipla, 0.5f);
        GencZipla();
    }
    void Kay()
    {
        if (durum != Durum.Oyun || ucmaSure > 0f) return;
        if (py - zeminY > 0.05f) vy = -18f;
        kayma = 0.75f;
        OgreticiOlay(2);
        GorevSay(GorevTur.Kay, 1);
        // kodlar_68: kaykaydayken kayma animasyonu yok (yan durduğu için karakteri kaykaydan yana atıyordu); onun yerine çömelir
        bool kaykaydaKay = kaykay > 0f && !NehirTema;
        if (anim != null && !kaykaydaKay) { anim.ResetTrigger("Zipla"); anim.SetTrigger("Kay"); }
        Cal(sKay, 0.55f);
    }

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        GirdiOku();
        if (sarsinti > 0) sarsinti -= dt;
        if (durum == Durum.Oyun) OyunuIlerlet(dt);
        else if (MenuBenzeri) ParcalariTasi();
        else if (durum == Durum.EtapBitti) EtapBittiIlerlet(dt);
        else if (durum == Durum.Bitti)
        {
            // havadayken çarptıysa yere insin, dereye düştüyse suya gömülsün
            float zemin = sonCarpan == Tur.Dere || sonCarpan == Tur.Girdap ? -0.5f : zeminY;   // köprü üstünde çarptıysa köprüde kalır
            vy -= 30f * dt; py += vy * dt;
            if (py < zemin) { py = zemin; vy = 0; }
        }
        Ciz(dt);
        KuslariCal(dt);
        if (Canli) { KelebekleriUcur(); if (bulutlar != null) bulutlar.position = new Vector3(Mathf.Sin(Time.time * 0.02f) * 6f, 0, pz); }
        EfektleriIlerlet(dt);
        HavaEfektleri(dt);
        OrmanciIlerlet(dt);
        MedineIlerlet(dt);
        TebrikcileriIlerlet(dt);
        EklerIlerlet(dt);
    }

    void OyunuIlerlet(float dt)
    {
        if (Etapta) hiz = Mathf.Lerp(AktifEtap.hizBas, AktifEtap.hizSon, Mathf.Clamp01(mesafe / AktifEtap.uzunluk));
        else hiz = Mathf.Min(ayar.enYuksekHiz, ayar.baslangicHizi + mesafe * 0.015f);
        float adim = hiz * TurboCarpani * dt;
        mesafe += adim; pz += adim;
        faz += dt * hiz * 0.9f;
        px = Mathf.Lerp(px, serit * SERIT, Mathf.Min(1f, dt * 14f));
        zeminY = ZeminBul(px, pz);   // köprü üstünde zemin yüksektir
        bool havada = py > zeminY + 0.001f;
        vy -= 30f * dt; py += vy * dt;
        if (py < zeminY) { py = zeminY; vy = 0; }
        BalonUcus(dt);
        if (havada && py <= zeminY) KivilcimAt(new Vector3(px, 0.05f, pz), mToz, 8, 2.2f, 0.26f, false, 0.5f);
        if (kayma > 0) kayma -= dt;
        if (miknatis > 0) miknatis -= dt;
        if (dokunulmaz > 0) dokunulmaz -= dt;
        GucSureleri(dt);

        if (Etapta && !bitisKuruldu && para >= AktifEtap.hedefPara && pz + 90f >= AktifEtap.uzunluk) BitisiKur();
        if (Etapta && bitisKuruldu && pz >= bitisZ) { EtapBitir(); return; }
        while (sonrakiSira < pz + ONDE_URET)
        {
            if (Etapta && bitisKuruldu && sonrakiSira > bitisZ - 35f) break;   // bitiş kapısının önü boş kalır
            SiraUret(sonrakiSira);
            float hizOrani = Etapta ? Mathf.Clamp01(mesafe / AktifEtap.uzunluk) : (hiz - ayar.baslangicHizi) / Mathf.Max(1f, ayar.enYuksekHiz - ayar.baslangicHizi);
            sonrakiSira += Random.Range(16f, 22f) * Mathf.Lerp(1f, 1.5f, hizOrani) * (Etapta ? AktifEtap.yogunluk : 1f);
        }

        for (int i = nesneler.Count - 1; i >= 0; i--)
        {
            var n = nesneler[i];
            if (n.z < pz - 12f || n.alindi) { Destroy(n.go); nesneler.RemoveAt(i); continue; }
            if (n.ucan) { UcanIlerlet(n, dt); continue; }
            bool toplanir = n.tur == Tur.Elma || n.tur == Tur.Para || n.tur == Tur.Miknatis || n.tur == Tur.Kalkan
                            || n.tur == Tur.Balon || n.tur == Tur.Kaykay || n.tur == Tur.IkiKat || n.tur == Tur.Turbo || YeniToplanir(n.tur);
            if (toplanir)
            {
                if (miknatis > 0 && (n.tur == Tur.Elma || n.tur == Tur.Para) && n.z < pz + 14f && n.z > pz - 1f)
                {
                    n.x = Mathf.Lerp(n.x, px, Mathf.Min(1f, dt * 8f));
                    n.y = Mathf.Lerp(n.y, py + 0.9f, Mathf.Min(1f, dt * 8f));
                }
                n.go.transform.position = new Vector3(n.x, n.y + Mathf.Sin(Time.time * 4f + n.z) * 0.08f, n.z);
                n.go.transform.Rotate(0, 120f * dt, 0);
                if (Mathf.Abs(n.z - pz) < 0.9f && Mathf.Abs(n.x - px) < 0.9f && Mathf.Abs(n.y - (py + 0.9f)) < 1.2f)
                {
                    n.alindi = true;
                    Vector3 nerede = n.go.transform.position;
                    if (n.tur == Tur.Para) { para += ParaCarpani; GorevSay(GorevTur.Para, ParaCarpani); Cal(sElma, 0.35f, Random.Range(1.25f, 1.35f)); KivilcimAt(nerede, ParilitiMalzeme, 6, 2.5f, 0.1f, true, 0.45f); }
                    else if (n.tur == Tur.Elma)
                    {
                        para += (Canli ? 5 : 2) * ParaCarpani; GorevSay(GorevTur.Para, (Canli ? 5 : 2) * ParaCarpani); GorevSay(GorevTur.Elma, 1);
                        Cal(sElma, 0.5f, Random.Range(0.95f, 1.02f));
                        KivilcimAt(nerede, ParilitiMalzeme, 10, 3.5f, 0.13f, true, 0.6f); KivilcimAt(nerede, mElma, 6, 3f, 0.12f, true, 0.5f);
                    }
                    else if (n.tur == Tur.Miknatis) { miknatis = MiknatisSuresi; GorevSay(GorevTur.Guc, 1); Cal(sGuc, 0.6f); KivilcimAt(nerede, mMiknatis, 12, 4f, 0.14f, false, 0.6f); }
                    else if (n.tur == Tur.Kalkan) { kalkan = true; GorevSay(GorevTur.Guc, 1); Cal(sGuc, 0.6f); KivilcimAt(nerede, mKalkan, 12, 4f, 0.14f, false, 0.6f); }
                    else if (YeniToplanir(n.tur)) YeniTopla(n, nerede);
                    else GucTopla(n.tur, nerede);
                    GencTopla(n.tur);
                }
                continue;
            }
            if (n.tur == Tur.Kozalak) KozalakIlerlet(n, dt);
            else if (n.tur == Tur.Ayi) AyiIlerlet(n, dt);
            else if (n.tur == Tur.Dere) DereIlerlet(n, dt);
            else if (DagTuru(n.tur)) DagIlerlet(n, dt);
            else if (n.tur == Tur.Girdap || n.tur == Tur.Selale) NehirIlerlet(n, dt);
            if (dokunulmaz > 0 || ucmaSure > 0f) continue;
            float dz = Mathf.Abs(n.z - pz), dx = Mathf.Abs(n.x - px);
            bool carpti;
            switch (n.tur)
            {
                case Tur.Dere: carpti = dz < 1.15f && py < 0.25f; break;
                case Tur.Kozalak: carpti = dz < 0.6f && dx < 0.75f && n.ky < py + 1.7f && n.ky + 0.6f > py; break;
                case Tur.Ayi: carpti = dz < 0.95f && dx < 1.0f && py < 1.4f; break;
                case Tur.YuvarlananKaya: case Tur.YuvarlananKutuk: case Tur.DevrilenAgac: carpti = DagCarpti(n, dz, dx); break;
                case Tur.Girdap: case Tur.Selale: carpti = NehirCarpti(n, dz, dx); break;
                default:
                    if (dz > 0.6f || dx > 0.75f) continue;
                    carpti = n.tur == Tur.Kaya || (n.tur == Tur.Kutuk && py < 0.7f) || (n.tur == Tur.Dal && kayma <= 0);
                    break;
            }
            if (!carpti) continue;
            if (turbo > 0f) { if (n.tur != Tur.Dere) TurboKir(n); continue; }   // turboda engeller parçalanır, dere üstünden geçilir
            if (kalkan || kaykay > 0f) { if (kalkan) kalkan = false; else KaykayKir(); dokunulmaz = 1f; n.alindi = n.tur != Tur.Dere; sarsinti = 0.25f; Cal(sCarp, 0.5f, 1.3f); }
            else { if (DevamSorulsun(n)) return; Bitir(n.tur, n); return; }   // anahtar varsa önce "devam?" sorulur
        }
        ParcalariTasi();
    }

    void ParcalariTasi()
    {
        foreach (var p in parcalar)
            if (p.position.z + PARCA_BOY < pz - 15f)
                p.position += new Vector3(0, 0, PARCA_SAYISI * PARCA_BOY);
    }

    // ---------------------------------------------------------------- etaplar ve temalar
    class Tema
    {
        public string ad;
        public Color cimen, yol, gokTint, sis, gunesRenk, ambGok, ambOrta, ambYer, cali, bulut;
        public Color[] agac;
        public float gunesGuc = 1.15f, gunesAci = 42f, gokParlak = 1.25f, sisBas = 60f, sisSon = 260f;
        public bool cicek = true, mantar = true, kelebek = true, karli, gece, yaprak, kar, paketAgac = true, dag, nehir;
    }
    class Etap { public string ad; public float uzunluk, hizBas, hizSon, yogunluk = 1f; public int hedefPara; public bool ayi, dere, kozalak, dag, nehir, ozel, final, aliBaba; public Tema tema; }   // kodlar_92: aliBaba = özel bölüm

    Etap[] etaplar;
    int etapNo = -1;                 // -1: sonsuz koşu
    bool Etapta => etapNo >= 0 && etaplar != null && etapNo < etaplar.Length;
    Etap AktifEtap => etaplar[etapNo];
    Tema aktifTema;
    Light gunesIsik, fener;
    Material gokMat, mKarMalzeme, mAtesBocegi, mYildiz, mDama;
    Transform yildizlar;
    GameObject bitisKapisi;
    float bitisZ, etapBaslangic, etapBitisZaman, konfetiSayac, yaprakSayac, karSayac, bocekSayac;
    int etapParaMax, etapYildiz, etapBonus, toplamPara;
    bool yeniEtapAcildi, bitisKuruldu, ozelYeniAcildi;

    static Color R(float r, float g, float b) => new Color(r, g, b);

    void EtaplariHazirla()
    {
        var yaz = new Tema
        {
            ad = "Yaz", cimen = R(0.42f, 0.64f, 0.27f), yol = R(1f, 0.90f, 0.70f), gokTint = R(0.42f, 0.64f, 1f), sis = R(0.72f, 0.86f, 1f),
            gunesRenk = R(1f, 0.96f, 0.86f), ambGok = R(0.66f, 0.78f, 0.98f), ambOrta = R(0.64f, 0.74f, 0.58f), ambYer = R(0.44f, 0.40f, 0.30f),
            cali = R(0.26f, 0.62f, 0.22f), bulut = Color.white,
            agac = new[] { R(0.30f, 0.70f, 0.22f), R(0.45f, 0.80f, 0.24f), R(0.20f, 0.60f, 0.30f) },
        };
        var vadi = new Tema
        {
            ad = "Vadi", cimen = R(0.36f, 0.58f, 0.25f), yol = R(0.98f, 0.86f, 0.66f), gokTint = R(0.45f, 0.62f, 0.95f), sis = R(0.74f, 0.84f, 0.92f),
            gunesRenk = R(1f, 0.92f, 0.78f), gunesGuc = 1.1f, gunesAci = 34f, ambGok = R(0.62f, 0.72f, 0.9f), ambOrta = R(0.58f, 0.66f, 0.5f), ambYer = R(0.4f, 0.36f, 0.27f),
            cali = R(0.2f, 0.5f, 0.2f), bulut = Color.white,
            agac = new[] { R(0.18f, 0.52f, 0.22f), R(0.28f, 0.60f, 0.20f), R(0.15f, 0.45f, 0.25f) },
        };
        var sonbahar = new Tema
        {
            ad = "Sonbahar", cimen = R(0.42f, 0.44f, 0.24f), yol = R(0.86f, 0.76f, 0.60f), gokTint = R(0.55f, 0.65f, 0.95f), sis = R(0.86f, 0.80f, 0.70f),
            gunesRenk = R(1f, 0.90f, 0.78f), gunesGuc = 0.85f, gunesAci = 32f, gokParlak = 1.1f,
            ambGok = R(0.66f, 0.66f, 0.68f), ambOrta = R(0.56f, 0.50f, 0.42f), ambYer = R(0.34f, 0.29f, 0.22f),
            cali = R(0.42f, 0.42f, 0.20f), bulut = R(1f, 0.97f, 0.93f),
            // yumuşak sonbahar tonları: kiremit, bal sarısı, pas turuncusu ve çam yeşiliyle uyumlu zeytin yeşili
            agac = new[] { R(0.70f, 0.36f, 0.16f), R(0.80f, 0.60f, 0.24f), R(0.58f, 0.24f, 0.14f), R(0.44f, 0.46f, 0.20f) },
            kelebek = false, yaprak = true,
        };
        var kis = new Tema
        {
            ad = "Kış", cimen = R(0.93f, 0.96f, 1f), yol = R(0.86f, 0.88f, 0.95f), gokTint = R(0.6f, 0.7f, 0.9f), sis = R(0.88f, 0.92f, 1f),
            gunesRenk = R(1f, 1f, 1f), gunesGuc = 0.95f, gunesAci = 30f, ambGok = R(0.8f, 0.85f, 0.95f), ambOrta = R(0.75f, 0.8f, 0.9f), ambYer = R(0.6f, 0.62f, 0.7f),
            cali = R(0.9f, 0.94f, 1f), bulut = Color.white, sisSon = 200f,
            agac = new[] { R(0.92f, 0.96f, 1f), R(0.18f, 0.40f, 0.30f), R(0.85f, 0.92f, 1f) },
            cicek = false, mantar = false, kelebek = false, karli = true, kar = true, paketAgac = false,
        };
        var gece = new Tema
        {
            ad = "Gece", cimen = R(0.20f, 0.35f, 0.22f), yol = R(0.62f, 0.62f, 0.72f), gokTint = R(0.05f, 0.07f, 0.2f), sis = R(0.05f, 0.07f, 0.17f),
            gunesRenk = R(0.6f, 0.7f, 1f), gunesGuc = 0.35f, gunesAci = 50f, gokParlak = 0.15f, ambGok = R(0.25f, 0.3f, 0.5f), ambOrta = R(0.18f, 0.22f, 0.36f), ambYer = R(0.1f, 0.1f, 0.16f),
            cali = R(0.12f, 0.3f, 0.18f), bulut = R(0.3f, 0.32f, 0.4f), sisBas = 30f, sisSon = 190f,
            agac = new[] { R(0.12f, 0.32f, 0.20f), R(0.18f, 0.38f, 0.22f), R(0.10f, 0.28f, 0.24f) },
            kelebek = false, gece = true,
        };
        var gunBatimi = new Tema
        {
            ad = "Gün batımı", cimen = R(0.45f, 0.58f, 0.30f), yol = R(1f, 0.82f, 0.66f), gokTint = R(1f, 0.55f, 0.4f), sis = R(1f, 0.72f, 0.55f),
            gunesRenk = R(1f, 0.62f, 0.35f), gunesGuc = 0.95f, gunesAci = 12f, ambGok = R(0.9f, 0.6f, 0.55f), ambOrta = R(0.75f, 0.55f, 0.45f), ambYer = R(0.4f, 0.3f, 0.25f),
            cali = R(0.3f, 0.5f, 0.22f), bulut = R(1f, 0.75f, 0.7f),
            agac = new[] { R(0.35f, 0.62f, 0.22f), R(0.50f, 0.68f, 0.20f), R(0.30f, 0.55f, 0.25f) },
        };
        var dag = new Tema
        {
            ad = "Dağ", cimen = R(0.50f, 0.47f, 0.40f), yol = R(0.84f, 0.80f, 0.74f), gokTint = R(0.40f, 0.58f, 0.98f), sis = R(0.80f, 0.86f, 0.94f),
            gunesRenk = R(1f, 0.97f, 0.9f), gunesGuc = 1.2f, gunesAci = 38f, ambGok = R(0.70f, 0.78f, 0.94f), ambOrta = R(0.60f, 0.60f, 0.58f), ambYer = R(0.38f, 0.34f, 0.30f),
            cali = R(0.30f, 0.40f, 0.22f), bulut = Color.white, sisBas = 50f, sisSon = 330f,
            agac = new[] { R(0.16f, 0.36f, 0.22f), R(0.22f, 0.42f, 0.24f), R(0.14f, 0.30f, 0.20f) },
            cicek = false, mantar = false, kelebek = false, dag = true,
        };
        var nehir = new Tema
        {
            ad = "Nehir", cimen = R(0.40f, 0.64f, 0.26f), yol = R(1f, 0.92f, 0.75f), gokTint = R(0.40f, 0.64f, 1f), sis = R(0.74f, 0.88f, 0.98f),
            gunesRenk = R(1f, 0.95f, 0.84f), gunesGuc = 1.15f, gunesAci = 40f, ambGok = R(0.64f, 0.78f, 0.98f), ambOrta = R(0.60f, 0.72f, 0.62f), ambYer = R(0.40f, 0.40f, 0.32f),
            cali = R(0.30f, 0.60f, 0.24f), bulut = Color.white,
            agac = new[] { R(0.26f, 0.64f, 0.24f), R(0.38f, 0.74f, 0.26f), R(0.18f, 0.56f, 0.30f) },
            nehir = true,
        };
        etaplar = new[]
        {
            new Etap { ad = "Yaz Ormanı",      uzunluk = 800, hedefPara = 105,  hizBas = 13, hizSon = 17, yogunluk = 1.0f, tema = yaz },
            new Etap { ad = "Ayı Vadisi",      uzunluk = 1000, hedefPara = 125,  hizBas = 14, hizSon = 19, yogunluk = 0.92f, ayi = true, tema = vadi },
            new Etap { ad = "Sonbahar Ormanı", uzunluk = 1200, hedefPara = 170,  hizBas = 15, hizSon = 21, yogunluk = 0.86f,  ayi = true, dere = true, tema = sonbahar },
            new Etap { ad = "Karlı Orman",     uzunluk = 1500, hedefPara = 220,  hizBas = 16, hizSon = 23, yogunluk = 0.8f, ayi = true, dere = true, kozalak = true, tema = kis },
            new Etap { ad = "Gece Ormanı",     uzunluk = 1800, hedefPara = 275,  hizBas = 17, hizSon = 25, yogunluk = 0.75f,  ayi = true, dere = true, kozalak = true, tema = gece },
            new Etap { ad = "Büyük Kaçış",     uzunluk = 2200, hedefPara = 345, hizBas = 18, hizSon = 28, yogunluk = 0.7f, ayi = true, dere = true, kozalak = true, tema = gunBatimi, final = true },
            new Etap { ad = "Zirve",           uzunluk = 2000, hedefPara = 300, hizBas = 17, hizSon = 26, yogunluk = 0.72f, dag = true, ozel = true, tema = dag },
            new Etap { ad = "Coşkun Nehir",    uzunluk = 1600, hedefPara = 240, hizBas = 15, hizSon = 23, yogunluk = 0.82f, nehir = true, ozel = true, tema = nehir },
            new Etap { ad = "Ali Baba'nın Kaçışı", uzunluk = 1600, hedefPara = 220, hizBas = 16, hizSon = 24, yogunluk = 0.82f, ayi = true, dere = true, kozalak = true, ozel = true, aliBaba = true, tema = gunBatimi },   // kodlar_92: ÖZEL BÖLÜM (OrmanOzel.cs)
        };
        if (Canli)
        {
            mKarMalzeme = Parla(Mat(null, R(0.95f, 0.97f, 1f), 0.3f), R(0.25f, 0.27f, 0.3f));
            mAtesBocegi = Parla(Mat(null, R(0.9f, 1f, 0.4f), 0.5f), new Color(2.5f, 2.8f, 0.8f));
            mYildiz = Parla(Mat(null, Color.white, 0.5f), new Color(2.2f, 2.2f, 2.4f));
            YildizlariKur();
            fener = new GameObject("Fener").AddComponent<Light>();
            fener.type = LightType.Point; fener.color = R(1f, 0.85f, 0.6f); fener.range = 11f; fener.intensity = 2.2f; fener.shadows = LightShadows.None;
            fener.transform.SetParent(bekci, false);
            fener.transform.localPosition = new Vector3(0, 2.3f, 0.6f);
            fener.gameObject.SetActive(false);
        }
    }

    int AcikEtap => Mathf.Clamp(PlayerPrefs.GetInt("etap_acik", 0), 0, etaplar.Length - 1);
    int EtapYildizi(int i) => PlayerPrefs.GetInt("etap_yildiz_" + i, 0);

    // Renkleri, ışığı, sisi ve gökyüzünü temaya göre ayarlar (dünyayı yeniden kurmaz)
    void TemaUygula(Tema t)
    {
        aktifTema = t;
        if (!Canli || t == null) return;
        mCimen.color = t.cimen;
        mYol.color = t.yol;
        for (int i = 0; i < mAgacYesil.Length; i++) mAgacYesil[i].color = t.agac[i % t.agac.Length];
        mCali.color = t.cali;
        mBulut.color = t.bulut;
        if (mBulut.HasProperty("_EmissionColor")) mBulut.SetColor("_EmissionColor", t.bulut * (t.gece ? 0.05f : 0.45f));
        if (gunesIsik != null)
        {
            gunesIsik.color = t.gunesRenk;
            gunesIsik.intensity = ayar.gunesGucu * t.gunesGuc;
            gunesIsik.transform.rotation = Quaternion.Euler(t.gunesAci, 210f, 0f);
        }
        RenderSettings.fogColor = t.sis;
        RenderSettings.fogStartDistance = t.sisBas;
        RenderSettings.fogEndDistance = t.sisSon;
        RenderSettings.ambientSkyColor = t.ambGok;
        RenderSettings.ambientEquatorColor = t.ambOrta;
        RenderSettings.ambientGroundColor = t.ambYer;
        if (gokMat != null)
        {
            if (gokMat.HasProperty("_SkyTint")) gokMat.SetColor("_SkyTint", t.gokTint);
            if (gokMat.HasProperty("_GroundColor")) gokMat.SetColor("_GroundColor", t.sis);
            if (gokMat.HasProperty("_Exposure")) gokMat.SetFloat("_Exposure", t.gokParlak);
        }
        if (kam != null)
        {
            kam.clearFlags = (t.gece || gokMat == null) ? CameraClearFlags.SolidColor : CameraClearFlags.Skybox;
            kam.backgroundColor = t.sis;
        }
        if (bulutlar != null) foreach (Transform b in bulutlar) if (b != yildizlar) b.gameObject.SetActive(!t.gece);
        if (yildizlar != null) yildizlar.gameObject.SetActive(t.gece);
        if (fener != null) fener.gameObject.SetActive(t.gece);
        GencTema(t);   // gece neon ışıkları
    }

    // Yol parçalarını (ağaçlar, süsler) aktif temayla baştan kurar
    void DunyayiYenidenKur()
    {
        foreach (var p in parcalar) if (p != null) Destroy(p.gameObject);
        parcalar.Clear();
        kelebekler.Clear();
        for (int i = 0; i < PARCA_SAYISI; i++) parcalar.Add(ParcaYap(i * PARCA_BOY - PARCA_BOY));
    }

    void YildizlariKur()
    {
        if (bulutlar == null) return;
        yildizlar = new GameObject("Yildizlar").transform;
        yildizlar.SetParent(bulutlar, false);
        for (int i = 0; i < 80; i++)
        {
            float yan = Random.value < 0.5f ? -1 : 1;
            Golgesiz(Parca(PrimitiveType.Sphere, yildizlar, new Vector3(yan * Random.Range(5f, 120f), Random.Range(22f, 70f), Random.Range(50f, 150f)),
                Vector3.one * Random.Range(0.25f, 0.6f), mYildiz));
        }
        yildizlar.gameObject.SetActive(false);
    }

    // Damalı bitiş kapısı: iki direk, üstte damalı pankart ve renkli balonlar, yerde damalı çizgi
    GameObject BitisKapisiYap(float z)
    {
        if (mDama == null)
        {
            var d = new Texture2D(16, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            for (int y = 0; y < 4; y++) for (int x = 0; x < 16; x++) d.SetPixel(x, y, (x + y) % 2 == 0 ? Color.white : new Color(0.1f, 0.1f, 0.1f));
            d.Apply();
            mDama = Mat(null, Color.white, 0.2f);
            mDama.mainTexture = d;
        }
        var kok = new GameObject("BitisKapisi").transform;
        kok.position = new Vector3(0, 0, z);
        float x0 = YOL_GENISLIK / 2 + 0.45f;
        for (int yan = -1; yan <= 1; yan += 2)
        {
            Parca(PrimitiveType.Cylinder, kok, new Vector3(yan * x0, 2.2f, 0), new Vector3(0.28f, 2.2f, 0.28f), mKenar);
            for (int b = 0; b < 4; b++)
                Golgesiz(Parca(PrimitiveType.Sphere, kok, new Vector3(yan * (x0 + Random.Range(-0.4f, 0.4f)), 4.8f + Random.Range(0f, 0.9f), Random.Range(-0.3f, 0.3f)),
                    new Vector3(0.45f, 0.55f, 0.45f), Sec(mCicek)));
        }
        Parca(PrimitiveType.Cube, kok, new Vector3(0, 4.0f, 0), new Vector3(x0 * 2 + 0.3f, 0.9f, 0.12f), mDama);
        Golgesiz(Parca(PrimitiveType.Cube, kok, new Vector3(0, 0.006f, 0), new Vector3(YOL_GENISLIK, 0.01f, 0.7f), mDama));
        if (DagTema) ZirveBayragi(kok);
        return kok.gameObject;
    }

    // Para hedefi ve mesafe tamamlanınca bitiş kapısı en az 70 m ileride kurulur; kapının önü temizlenir
    void BitisiKur()
    {
        bitisKuruldu = true;
        bitisZ = Mathf.Max(AktifEtap.uzunluk, pz + 70f);
        for (int i = nesneler.Count - 1; i >= 0; i--)
            if (nesneler[i].z > bitisZ - 35f) { Destroy(nesneler[i].go); nesneler.RemoveAt(i); }
        sonrakiSira = Mathf.Min(sonrakiSira, bitisZ - 35f);
        if (Canli) bitisKapisi = BitisKapisiYap(bitisZ);
        Cal(sGuc, 0.6f);
        hedefMesajZaman = Time.time;
    }
    float hedefMesajZaman = -10f;

    void EtapBaslat(int i)
    {
        etapNo = i;
        if (!AliBabaBolumu) { PlayerPrefs.SetInt("son_etap", i); PlayerPrefs.Save(); }   // kodlar_92: özel bölüm kaldığın etabı değiştirmez
        OzelKarakterAyarla();
        TemaUygula(Etapta ? AktifEtap.tema : SezonTemasi);   // sonsuz koşu mevsime göre
        Sifirla();
        DunyayiYenidenKur();
        Basla();
        if (AliBabaBolumu) Duyur("ÖZEL BÖLÜM! ALİ BABA KAÇIYOR, HER ŞEY 2 KAT!", SARI);
    }

    void EtapSecimeGit()
    {
        if (AliBabaBolumu) etapNo = KaldigiEtap;   // kodlar_92: özel bölümden çıkınca kaldığın etaba dön
        OzelKarakterAyarla();
        Sifirla();
        durum = Durum.EtapSecim;
        OrmanciMenuyeKoy();
    }

    void EtapBitir()
    {
        durum = Durum.EtapBitti;
        etapBitisZaman = Time.time;
        float oran = para / (float)Mathf.Max(1, AktifEtap.hedefPara);
        etapYildiz = 1 + (oran >= 1.15f ? 1 : 0) + (oran >= 1.35f ? 1 : 0);   // hedefin 1,15 katı: 2 yıldız, 1,35 katı: 3 yıldız
        etapBonus = 20 + 10 * (etapNo + 1) + etapYildiz * 10;
        toplamPara += (para + etapBonus) * OzelKat;   // kodlar_92: özel bölümde iki kat
        PlayerPrefs.SetInt("toplam_para", toplamPara);
        if (etapYildiz > EtapYildizi(etapNo)) PlayerPrefs.SetInt("etap_yildiz_" + etapNo, etapYildiz);
        bool ozelOnce = OzelBolumAcik;
        yeniEtapAcildi = !AliBabaBolumu && etapNo + 1 < etaplar.Length && !etaplar[etapNo + 1].aliBaba && AcikEtap < etapNo + 1;
        if (yeniEtapAcildi) PlayerPrefs.SetInt("etap_acik", etapNo + 1);
        PlayerPrefs.Save();
        ozelYeniAcildi = !ozelOnce && OzelBolumAcik;
        if (ormanci != null) ormanciDurum = OrmanciDurum.Gizli;   // Ali Baba yetişemedi
        if (AliBabaBolumu) TebrikcileriGetir();   // kodlar_92: Hasan, Nezaket, Erhan tebrik eder
        else if (medine != null)
        {
            medineTebrik = true;
            sahneYan = serit > 0 ? -1f : 1f;
            medineDurum = MedineDurum.Bekliyor; medineBasla = Time.time + 1.0f;
            medineX = px + sahneYan * 2.8f; medineZ = pz + 14f;   // ileriden, oyuncuya doğru koşarak gelir
            var ts = ayar.medineTebrikSozleri;
            medineSoz = ts != null && ts.Count > 0 ? ts[Random.Range(0, ts.Count)] : "AFERİN! ÇOK GÜZEL KOŞTUN!";
        }
        kalkan = false; miknatis = 0;
        Cal(sFanfar, 0.7f);
        EklerEtapBitti();
    }

    // Bitiş kapısından sonra karakter yavaşlayıp durur, konfetiler yağar
    void EtapBittiIlerlet(float dt)
    {
        hiz = Mathf.Max(0f, hiz - 11f * dt);
        pz += hiz * dt;
        faz += dt * hiz * 0.9f;
        px = Mathf.Lerp(px, serit * SERIT, Mathf.Min(1f, dt * 8f));
        vy -= 30f * dt; py += vy * dt;
        if (py < 0) { py = 0; vy = 0; }
        ParcalariTasi();
        float gecen = Time.time - etapBitisZaman;
        konfetiSayac -= dt;
        if (Canli && gecen < 3f && konfetiSayac <= 0f)
        {
            konfetiSayac = 0.06f;
            for (int i = 0; i < 4; i++)
            {
                var k = BosKivilcim(PrimitiveType.Cube);
                k.r.sharedMaterial = Random.value < 0.3f ? mKivilcim : Sec(mCicek);
                k.t.position = new Vector3(px + Random.Range(-2.5f, 2.5f), Random.Range(3.5f, 5f), pz + Random.Range(-1f, 3f));
                k.hiz = new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(0f, 2f), Random.Range(-1f, 1f));
                k.olcek = new Vector3(0.12f, 0.02f, 0.08f);
                k.omur = k.sure = 2.2f; k.yercekimi = true; k.kucul = false;
                k.donusHizi = Random.insideUnitSphere * 500f; k.salla = true; k.faz = Random.value * 6f;
                k.t.localScale = k.olcek; k.t.gameObject.SetActive(true);
            }
        }
    }

    void EnterTusu()
    {
        if (durum == Durum.Menu) durum = Durum.EtapSecim;
        else if (durum == Durum.EtapSecim) EtapBaslat(KaldigiEtap);
        else if (durum == Durum.Bitti) { if (Etapta) EtapBaslat(etapNo); else Basla(); }
        else if (durum == Durum.DevamSor) DevamEt();
        else if (durum == Durum.EtapBitti && Time.time - etapBitisZaman > 1.3f)
        {
            int sn = SonrakiEtap(); if (sn >= 0) EtapBaslat(sn); else EtapSecimeGit();
        }
    }

    // Sonbaharda düşen yapraklar, kışın kar, gece ateş böcekleri
    void HavaEfektleri(float dt)
    {
        if (!Canli || aktifTema == null || efektKok == null) return;
        if (aktifTema.yaprak)
        {
            yaprakSayac -= dt;
            while (yaprakSayac <= 0f)
            {
                yaprakSayac += 0.12f;
                var k = BosKivilcim(PrimitiveType.Cube);
                k.r.sharedMaterial = Sec(mAgacYesil);
                k.t.position = new Vector3(px + Random.Range(-8f, 8f), Random.Range(3f, 7f), pz + Random.Range(0f, 22f));
                k.hiz = new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(-1.1f, -0.7f), Random.Range(-0.3f, 0.3f));
                k.olcek = new Vector3(0.16f, 0.02f, 0.11f);
                k.omur = k.sure = 4.5f; k.yercekimi = false; k.kucul = false;
                k.donusHizi = Random.insideUnitSphere * 200f; k.salla = true; k.faz = Random.value * 6f;
                k.t.localScale = k.olcek; k.t.gameObject.SetActive(true);
            }
        }
        if (aktifTema.kar)
        {
            karSayac -= dt;
            while (karSayac <= 0f)
            {
                karSayac += 0.025f;
                var k = BosKivilcim(PrimitiveType.Sphere);
                k.r.sharedMaterial = mKarMalzeme;
                k.t.position = new Vector3(px + Random.Range(-9f, 9f), Random.Range(2f, 8f), pz + Random.Range(-2f, 24f));
                k.hiz = new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(-1.6f, -1f), 0f);
                k.olcek = Vector3.one * Random.Range(0.05f, 0.09f);
                k.omur = k.sure = 5f; k.yercekimi = false; k.kucul = false; k.salla = true; k.faz = Random.value * 6f;
                k.t.localScale = k.olcek; k.t.gameObject.SetActive(true);
            }
        }
        if (aktifTema.gece)
        {
            bocekSayac -= dt;
            while (bocekSayac <= 0f)
            {
                bocekSayac += 0.1f;
                var k = BosKivilcim(PrimitiveType.Sphere);
                k.r.sharedMaterial = mAtesBocegi;
                float yan = Random.value < 0.5f ? -1f : 1f;
                k.t.position = new Vector3(px + yan * Random.Range(2.8f, 9f), Random.Range(0.4f, 2.6f), pz + Random.Range(3f, 30f));
                k.hiz = Random.insideUnitSphere * 0.5f;
                k.olcek = Vector3.one * 0.08f;
                k.omur = k.sure = 2.8f; k.yercekimi = false; k.kucul = true; k.salla = true; k.faz = Random.value * 6f;
                k.t.localScale = k.olcek; k.t.gameObject.SetActive(true);
            }
        }
    }

    // ---------------------------------------------------------------- kovalayan ormancı
    enum OrmanciDurum { Gizli, Kovaliyor, Yakaliyor, Durdu }
    OrmanciDurum ormanciDurum = OrmanciDurum.Gizli;
    Transform ormanci, oModel, oSolBacak, oSagBacak, oSolKol, oSagKol, oBas;
    float ormanciX, ormanciZ, ormanciFaz, kovalamaBas;
    bool ormanciYanda;
    float sahneYan = 1f;   // +1: oyuncunun sağı, -1: solu (hep yolun ortasına doğru)
    float engelZ, engelBosluk;   // engele (kaya, ayı, kütük, dal) çarpınca ormancı engelin içine girmesin diye oyuncunun yanında durur
    Animator oAnim;
    AyakTutucu oAyak, mAyak, pAyak;

    // Animasyon sırasında en alttaki ayağın tabanını zemine oturtur (model kendi pivotunda gömük/havada olsa da)
    class AyakTutucu
    {
        readonly Transform kok, solAyak, sagAyak;
        readonly float tabanPayi;     // ayak bileği kemiğinin yerden yüksekliği (KarakteriBoyutla ile aynı ölçü)
        float duzeltme;
        public AyakTutucu(GameObject k, Animator a, float boy, float ekPay)
        {
            kok = k.transform;
            solAyak = KemikBul(k, a, HumanBodyBones.LeftFoot, "LeftFoot");
            sagAyak = KemikBul(k, a, HumanBodyBones.RightFoot, "RightFoot");
            tabanPayi = boy * 0.045f + ekPay;
        }
        public void Oturt(float zeminY, float dt, bool guncelle = true)
        {
            if (kok == null || !guncelle) return;            // havadayken / kayarken son düzeltme korunur
            float y = float.MaxValue;
            if (solAyak != null) y = Mathf.Min(y, solAyak.position.y);
            if (sagAyak != null) y = Mathf.Min(y, sagAyak.position.y);
            if (y == float.MaxValue) return;
            float fark = zeminY + tabanPayi - y;                     // + ise gömük, - ise havada
            float yeni = Mathf.Clamp(duzeltme + fark * Mathf.Clamp01(dt * 12f), -0.35f, 0.35f);
            kok.position += Vector3.up * (yeni - duzeltme);
            duzeltme = yeni;
        }
    }
    Transform oBasKemik, oBoyunKemik;
    Quaternion oBasDuz, oBoyunDuz;

    // Kodla yapılmış çizgi film ormancı: kocaman kafa, palabıyık, geniş kenarlı şapka, yeşil üniforma
    void OrmanciKur()
    {
        OrmanciMalzemeleri();
        ormanci = new GameObject("Ormanci").transform;
        oModel = new GameObject("Model").transform;
        oModel.SetParent(ormanci, false);
        if (ayar.ormanciModel != null && ayar.ormanciKontrol != null)
        {
            // Meshy / Mixamo'dan gelen ormancı karakteri (ör. Ali Baba)
            var k = Instantiate(ayar.ormanciModel, oModel);
            k.transform.localPosition = Vector3.zero;
            k.transform.localRotation = Quaternion.identity;
            PembeleriTemizle(k);
            KarakteriBoyutla(k, 1.8f);
            oAnim = k.GetComponentInChildren<Animator>();
            if (oAnim == null) oAnim = k.AddComponent<Animator>();
            // başın ve boynun düz (öne bakan) duruşunu animasyon başlamadan kaydet
            oBasKemik = KemikBul(k, oAnim, HumanBodyBones.Head, "Head");
            oBoyunKemik = KemikBul(k, oAnim, HumanBodyBones.Neck, "Neck");
            if (oBasKemik != null) oBasDuz = oBasKemik.localRotation;
            if (oBoyunKemik != null) oBoyunDuz = oBoyunKemik.localRotation;
            oAnim.runtimeAnimatorController = ayar.ormanciKontrol;
            oAyak = new AyakTutucu(k, oAnim, 1.8f, ayar.ayakYuksekligi);
            oAnim.applyRootMotion = false;
            oAnim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (var r in k.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.updateWhenOffscreen = true;
            ormanci.gameObject.SetActive(false);
            return;
        }
        oModel.localScale = Vector3.one * 0.85f;
        Transform Mafsal(string ad, Vector3 konum) { var m = new GameObject(ad).transform; m.SetParent(oModel, false); m.localPosition = konum; return m; }

        oSolBacak = Mafsal("SolBacak", new Vector3(-0.14f, 0.78f, 0));
        oSagBacak = Mafsal("SagBacak", new Vector3(0.14f, 0.78f, 0));
        foreach (var b in new[] { oSolBacak, oSagBacak })
        {
            Parca(PrimitiveType.Capsule, b, new Vector3(0, -0.36f, 0), new Vector3(0.22f, 0.38f, 0.22f), mOrmanciPantolon);
            Parca(PrimitiveType.Cube, b, new Vector3(0, -0.72f, 0.05f), new Vector3(0.2f, 0.13f, 0.32f), mOrmanciBot);
        }
        Parca(PrimitiveType.Capsule, oModel, new Vector3(0, 1.12f, 0), new Vector3(0.62f, 0.42f, 0.5f), mOrmanciGomlek);       // gövde
        Parca(PrimitiveType.Sphere, oModel, new Vector3(0, 1.0f, 0.1f), new Vector3(0.58f, 0.5f, 0.42f), mOrmanciGomlek);      // göbek
        Parca(PrimitiveType.Cylinder, oModel, new Vector3(0, 0.9f, 0.02f), new Vector3(0.6f, 0.04f, 0.5f), mOrmanciBot);       // kemer
        Golgesiz(Parca(PrimitiveType.Cube, oModel, new Vector3(0, 0.9f, 0.27f), new Vector3(0.12f, 0.09f, 0.03f), mRozet));     // toka
        Golgesiz(Parca(PrimitiveType.Sphere, oModel, new Vector3(-0.15f, 1.32f, 0.24f), new Vector3(0.11f, 0.11f, 0.04f), mRozet)); // rozet
        oSolKol = Mafsal("SolKol", new Vector3(-0.36f, 1.42f, 0));
        oSagKol = Mafsal("SagKol", new Vector3(0.36f, 1.42f, 0));
        foreach (var k in new[] { oSolKol, oSagKol })
        {
            Parca(PrimitiveType.Capsule, k, new Vector3(0, -0.27f, 0), new Vector3(0.16f, 0.3f, 0.16f), mOrmanciGomlek);
            Parca(PrimitiveType.Sphere, k, new Vector3(0, -0.58f, 0), Vector3.one * 0.15f, mOrmanciTen);
        }
        oBas = Mafsal("Bas", new Vector3(0, 1.88f, 0));
        Parca(PrimitiveType.Sphere, oBas, Vector3.zero, Vector3.one * 0.56f, mOrmanciTen);
        Parca(PrimitiveType.Sphere, oBas, new Vector3(0, -0.03f, 0.27f), new Vector3(0.15f, 0.13f, 0.14f), mOrmanciTen);         // burun
        Golgesiz(Parca(PrimitiveType.Capsule, oBas, new Vector3(0, -0.12f, 0.25f), new Vector3(0.09f, 0.17f, 0.08f), mOrmanciBiyik, new Vector3(0, 0, 90)));
        for (int i = -1; i <= 1; i += 2)
        {
            Golgesiz(Parca(PrimitiveType.Sphere, oBas, new Vector3(i * 0.1f, 0.07f, 0.23f), Vector3.one * 0.11f, mGozBeyaz));
            Golgesiz(Parca(PrimitiveType.Sphere, oBas, new Vector3(i * 0.1f, 0.07f, 0.28f), Vector3.one * 0.055f, mGozSiyah));
            Golgesiz(Parca(PrimitiveType.Cube, oBas, new Vector3(i * 0.1f, 0.16f, 0.25f), new Vector3(0.12f, 0.025f, 0.03f), mOrmanciBiyik, new Vector3(0, 0, i * 18f))); // kızgın kaşlar
            Parca(PrimitiveType.Sphere, oBas, new Vector3(i * 0.28f, 0f, 0), new Vector3(0.07f, 0.12f, 0.1f), mOrmanciTen);      // kulaklar
        }
        Parca(PrimitiveType.Cylinder, oBas, new Vector3(0, 0.2f, 0), new Vector3(0.82f, 0.02f, 0.82f), mOrmanciSapka);   // şapka kenarı
        Parca(PrimitiveType.Cylinder, oBas, new Vector3(0, 0.32f, 0), new Vector3(0.42f, 0.13f, 0.42f), mOrmanciSapka);  // şapka tepesi
        Golgesiz(Parca(PrimitiveType.Cylinder, oBas, new Vector3(0, 0.24f, 0), new Vector3(0.43f, 0.035f, 0.43f), mOrmanciBant));
        ormanci.gameObject.SetActive(false);
    }

    void OrmanciIlerlet(float dt)
    {
        if (ormanci == null) return;
        if (ormanciMacera) return;   // kodlar_80: vagonda / teleferikte Ali Baba'yı OrmanMacera.cs yönetir
        if (ormanciDurum == OrmanciDurum.Gizli) { if (ormanci.gameObject.activeSelf) ormanci.gameObject.SetActive(false); return; }
        if (durum == Durum.Duraklat) return;
        ormanci.gameObject.SetActive(true);
        bool kosuyor = true;
        Quaternion yon = Quaternion.identity;
        float t = Time.time;
        if (ormanciDurum == OrmanciDurum.Kovaliyor)
        {
            // önce hemen arkadan kovalar, sonra yavaş yavaş geride kalır
            float gecen = t - kovalamaBas;
            float mesafeArka = gecen < 2.8f ? 1.6f + Mathf.Sin(gecen * 3f) * 0.25f : 1.6f + (gecen - 2.8f) * 4f;
            ormanciX = Mathf.Lerp(ormanciX, px - 0.8f, Mathf.Min(1f, dt * 3f));   // oyuncuyu kapatmasın diye biraz yanda
            ormanciZ = pz - mesafeArka;
            if (mesafeArka > 16f) { ormanciDurum = OrmanciDurum.Gizli; return; }
        }
        else if (ormanciDurum == OrmanciDurum.Yakaliyor)
        {
            // engele çarptıysa: oyuncunun hemen sağ arkasında, engelden 1 metre önde (kameranın görüş alanı içinde)
            Vector3 hedef = ormanciYanda ? new Vector3(px + sahneYan * 0.85f, 0, Mathf.Min(pz + 0.3f, engelZ - engelBosluk)) : new Vector3(px + sahneYan * 0.9f, 0, pz + 1.3f);
            Vector3 simdi = new Vector3(ormanciX, 0, ormanciZ);
            Vector3 fark = hedef - simdi;
            float adim = 11f * dt;
            if (fark.magnitude <= adim) { simdi = hedef; ormanciDurum = OrmanciDurum.Durdu; ormanciDurduZaman = Time.time; }
            else simdi += fark.normalized * adim;
            ormanciX = simdi.x; ormanciZ = simdi.z;
            if (fark.sqrMagnitude > 0.001f) yon = Quaternion.LookRotation(new Vector3(fark.x, 0, fark.z));
        }
        if (ormanciDurum == OrmanciDurum.Durdu)
        {
            kosuyor = false;
            Vector3 bak = new Vector3(px - ormanciX, 0, pz - ormanciZ);
            if (medine != null && medineDurum == MedineDurum.Kiziyor) bak = new Vector3(medineX - ormanciX, 0, medineZ - ormanciZ);   // Medine kızınca ona döner
            if (durum == Durum.Bitti) bak = KameraYaDon(bak, ormanciX, ormanciZ, Time.time - ormanciDurduZaman < 1.6f ? 0.8f : 0.5f);   // kodlar_80: yüzü görünsün
            yon = bak.sqrMagnitude > 0.001f ? Quaternion.LookRotation(bak) : Quaternion.identity;
        }
        ormanci.position = new Vector3(ormanciX, durum == Durum.Bitti ? PlatformZemin(ormanciX, ormanciZ) : 0f, ormanciZ);   // köprü üstündeyse köprünün içinde kalmasın
        oModel.localRotation = Quaternion.Slerp(oModel.localRotation, yon, Mathf.Min(1f, dt * 8f));

        if (oAnim != null)
        {
            // gerçek karakter: kendi koşu / bekleme animasyonu
            oAnim.SetBool("Kosuyor", kosuyor);
            if (kovalayanMedineAktif) oAnim.SetBool("Kiziyor", !kosuyor && durum == Durum.Bitti);   // kodlar_92: yakalayınca kızar
            oAnim.speed = kosuyor ? 1.15f : 1f;
            oModel.localPosition = Vector3.zero;
        }
        else if (kosuyor)
        {
            ormanciFaz += dt * 15f;
            float s = Mathf.Sin(ormanciFaz);
            oSolBacak.localRotation = Quaternion.Euler(s * 45f, 0, 0);
            oSagBacak.localRotation = Quaternion.Euler(-s * 45f, 0, 0);
            oSolKol.localRotation = Quaternion.Euler(-s * 40f, 0, 0);
            // kovalarken sağ kolunu kaldırıp yumruğunu sallar
            oSagKol.localRotation = Quaternion.Euler(-150f + Mathf.Sin(t * 12f) * 20f, 0, 0);
            oModel.localPosition = new Vector3(0, Mathf.Abs(Mathf.Cos(ormanciFaz)) * 0.08f, 0);
            oBas.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(ormanciFaz) * 4f);
        }
        else
        {
            // durup parmağını sallar: "Seni yakaladım!"
            oSolBacak.localRotation = oSagBacak.localRotation = Quaternion.identity;
            oSolKol.localRotation = Quaternion.Euler(0, 0, -12f);
            oSagKol.localRotation = Quaternion.Euler(-160f, 0, Mathf.Sin(t * 9f) * 25f);
            oModel.localPosition = Vector3.zero;
            oBas.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 4.5f) * 8f);
        }
    }

    // ---------------------------------------------------------------- Ali Baba'nın eşi Medine
    enum MedineDurum { Gizli, Bekliyor, Geliyor, Kiziyor }
    MedineDurum medineDurum = MedineDurum.Gizli;
    Transform medine, mModel, mBasKemik, mSagKol, mSolKol, mSagDirsek, mSagEl;
    Animator mAnim;
    float medineX, medineZ, medineBasla, medineGeldi;
    string medineSoz = "";
    bool medineTebrik;   // true: etap bitince tebrik etmeye gelir; false: yakalanınca Ali Baba'ya kızar

    void MedineKur()
    {
        if (ayar.medineModel == null || ayar.medineKontrol == null)   // model yoksa Medine görünmez
        {
            Debug.LogWarning("Orman Koşusu: Medine bulunamadı. Karakter klasöründe MEDİNE adlı FBX olduğundan emin olup 'Orman Koşusu > Kurulumu Yap' çalıştırın.");
            return;
        }
        medine = new GameObject("Medine").transform;
        mModel = new GameObject("Model").transform;
        mModel.SetParent(medine, false);
        var k = Instantiate(ayar.medineModel, mModel);
        k.transform.localPosition = Vector3.zero;
        k.transform.localRotation = Quaternion.identity;
        PembeleriTemizle(k);
        KarakteriBoyutla(k, 1.7f);
        mAnim = k.GetComponentInChildren<Animator>();
        if (mAnim == null) mAnim = k.AddComponent<Animator>();
        mAnim.runtimeAnimatorController = ayar.medineKontrol;
        mAyak = new AyakTutucu(k, mAnim, 1.7f, ayar.ayakYuksekligi);
        mAnim.applyRootMotion = false;
        mAnim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        foreach (var r in k.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.updateWhenOffscreen = true;
        mBasKemik = KemikBul(k, mAnim, HumanBodyBones.Head, "Head");
        mSagKol = KemikBul(k, mAnim, HumanBodyBones.RightUpperArm, "RightArm");
        mSolKol = KemikBul(k, mAnim, HumanBodyBones.LeftUpperArm, "LeftArm");
        mSagDirsek = KemikBul(k, mAnim, HumanBodyBones.RightLowerArm, "RightForeArm");   // kodlar_88
        mSagEl = KemikBul(k, mAnim, HumanBodyBones.RightHand, "RightHand");
        medine.gameObject.SetActive(false);
    }

    // Medine, Ali Baba'nın sağında, ona dönük durur
    float medineHedefX() => medineTebrik ? px + sahneYan * 1.1f : ormanciX + sahneYan * 1.0f;
    float MedineHedefZ() => medineTebrik ? pz + 0.7f : Mathf.Min(ormanciZ + 0.6f, ormanciYanda ? engelZ - engelBosluk - 0.2f : 9999f);   // kodlar_80: çarpılan engelin içinde durmasın

    void MedineIlerlet(float dt)
    {
        if (medine == null) return;
        if (diziAcik || simgeModu || medineYolda) return;   // menü dizisinde / simge fotoğrafında OrmanYeni.cs, yol kenarı tebrikinde OrmanMacera.cs yönetir
        bool sahne = medineTebrik ? durum == Durum.EtapBitti : durum == Durum.Bitti;
        if (medineDurum == MedineDurum.Gizli || !sahne)
        {
            if (medine.gameObject.activeSelf) medine.gameObject.SetActive(false);
            if (!sahne) medineDurum = MedineDurum.Gizli;
            return;
        }
        if (medineDurum == MedineDurum.Bekliyor)
        {
            if (Time.time < medineBasla) return;
            medineDurum = MedineDurum.Geliyor;
            medine.gameObject.SetActive(true);
        }
        Quaternion yon = mModel.localRotation;
        if (medineDurum == MedineDurum.Geliyor)
        {
            Vector3 hedef = new Vector3(medineHedefX(), 0, MedineHedefZ());
            Vector3 simdi = new Vector3(medineX, 0, medineZ);
            Vector3 fark = hedef - simdi;
            float adim = 8f * dt;
            if (fark.magnitude <= adim)
            {
                simdi = hedef; medineDurum = MedineDurum.Kiziyor; medineGeldi = Time.time;
                if (medineTebrik) Cal(sGuc, 0.6f, 1.1f); else Cal(sKizma != null ? sKizma : sCarp, 0.7f);
            }
            else simdi += fark.normalized * adim;
            medineX = simdi.x; medineZ = simdi.z;
            if (fark.sqrMagnitude > 0.001f) yon = Quaternion.LookRotation(new Vector3(fark.x, 0, fark.z));
            mAnim.SetBool("Kosuyor", true);
            mAnim.SetBool("Kiziyor", false);
        }
        else if (medineDurum == MedineDurum.Kiziyor)
        {
            Vector3 bak = medineTebrik ? new Vector3(px - medineX, 0, pz - 2.5f - medineZ)        // tebrikte oyuncuya ve kameraya döner
                                       : new Vector3(ormanciX - medineX, 0, ormanciZ - medineZ);   // kızarken Ali Baba'ya döner
            if (!medineTebrik) bak = KameraYaDon(bak, medineX, medineZ, 0.3f);
            if (bak.sqrMagnitude > 0.001f) yon = Quaternion.LookRotation(bak);
            mAnim.SetBool("Kosuyor", false);
            mAnim.SetBool("Kiziyor", !medineTebrik && ayar.medineKizmaVar);
        }
        medine.position = new Vector3(medineX, PlatformZemin(medineX, medineZ), medineZ);
        mModel.localRotation = Quaternion.Slerp(mModel.localRotation, yon, Mathf.Min(1f, dt * 8f));
    }

    // Kızma animasyonu yoksa: sağ kolunu kaldırıp parmak sallar, başını iki yana sallar
    // kodlar_88: kol artık "şu kadar döndür" ile değil "şu yöne bak" ile yönlendirilir.
    // Eskiden modelin kemik yönüne göre kol bazen geriye kıvrılıyordu.
    void MedineKodlaKiz()
    {
        if (medine == null || medineDurum != MedineDurum.Kiziyor) return;
        float t = Time.time;
        Vector3 sag = mModel.right, ileri = mModel.forward, yukari = Vector3.up;
        if (medineTebrik)
        {
            // sevinçle kolunu havaya kaldırıp sallar
            // kodlar_91: kol koddan oynatılmaz (Meshy iskeletinde kolu bozuyordu); kendi animasyonuyla durur
            if (mBasKemik != null) mBasKemik.rotation = Quaternion.AngleAxis(Mathf.Sin(t * 4f) * 6f, ileri) * mBasKemik.rotation;
            return;
        }
        if (ayar.medineKizmaVar) return;
        // üst kol öne ve biraz yukarı (Ali Baba'ya doğru), ön kol yukarı; işaret parmağı sallar gibi el sağa sola gider
        // kodlar_91: kol koddan oynatılmaz; kızgınlık baş sallamayla gösterilir.
        // Kollu kızma için Karakter klasörüne MEDINE@Kizma.fbx (Meshy'den kızma animasyonu) konursa o oynatılır.
        if (mBasKemik != null) mBasKemik.rotation = Quaternion.AngleAxis(Mathf.Sin(t * 7f) * 12f, Vector3.up) * mBasKemik.rotation;
    }

    // kemiği (ust) döndürerek, ondan sonraki kemiğe (alt) giden yönü istenen yöne çevirir
    static void KemikYonlendir(Transform ust, Transform alt, Vector3 hedefYon)
    {
        if (ust == null || alt == null || hedefYon.sqrMagnitude < 0.0001f) return;
        Vector3 simdi = alt.position - ust.position;
        if (simdi.sqrMagnitude < 0.000001f) return;
        ust.rotation = Quaternion.FromToRotation(simdi.normalized, hedefYon.normalized) * ust.rotation;
    }

    void MedineBalonu()
    {
        if (medine == null || medineDurum != MedineDurum.Kiziyor || string.IsNullOrEmpty(medineSoz)) return;
        if (!medineYolda && durum != (medineTebrik ? Durum.EtapBitti : Durum.Bitti)) return;
        float gecen = Time.time - medineGeldi;
        if (gecen < 0.15f) return;
        Vector3 bas = (mBasKemik != null ? mBasKemik.position : medine.position + Vector3.up * 1.6f) + Vector3.up * 0.45f;
        Vector3 ekran = kam.WorldToScreenPoint(bas);
        if (ekran.z <= 0) return;
        float k = stilK;
        var st = new GUIStyle(yazi) { fontSize = Mathf.RoundToInt(22 * k), wordWrap = true };
        st.normal.textColor = medineTebrik ? new Color(0.08f, 0.45f, 0.1f) : new Color(0.55f, 0.08f, 0.05f);
        float gen = 300 * k;
        float yuk = st.CalcHeight(new GUIContent(medineSoz), gen - 28 * k) + 26 * k;
        float buyu = Mathf.Min(1f, gecen * 6f);                     // balon "pat" diye açılır
        float x = Mathf.Clamp(ekran.x - guiAlan.x - gen / 2, 8, guiAlan.width - gen - 8);                      // güvenli alana göre
        float y = Mathf.Clamp(Screen.height - ekran.y - guiAlan.y - yuk - 18 * k, 8, guiAlan.height - yuk - 8);
        var eski = GUI.matrix;
        GUIUtility.ScaleAroundPivot(Vector2.one * (0.6f + 0.4f * buyu), new Vector2(x + gen / 2, y + yuk));
        GUI.Box(new Rect(x, y, gen, yuk), GUIContent.none, balon);
        GUI.DrawTexture(new Rect(x + gen / 2 - 12 * k, y + yuk - 3 * k, 24 * k, 20 * k), tBalonKuyruk);
        GUI.Label(new Rect(x + 14 * k, y + 10 * k, gen - 28 * k, yuk - 20 * k), medineSoz, st);
        GUI.matrix = eski;
    }

    // ---------------------------------------------------------------- parıltı, toz ve hız çizgileri (küçük şekillerle, havuzdan)
    class Kivilcim { public Transform t; public Renderer r; public Vector3 hiz, olcek, donusHizi; public float omur, sure, faz; public bool yercekimi, kucul, salla; }
    readonly List<Kivilcim> kivilcimlar = new List<Kivilcim>();
    Transform efektKok;
    float tozSayac, cizgiSayac;

    void EfektleriKur() { efektKok = new GameObject("Efektler").transform; }

    Kivilcim BosKivilcim(PrimitiveType tip)
    {
        foreach (var k in kivilcimlar)
            if (!k.t.gameObject.activeSelf && k.t.name == tip.ToString())
            {
                k.donusHizi = Vector3.zero; k.salla = false; k.t.rotation = Quaternion.identity;
                return k;
            }
        var g = Golgesiz(Parca(tip, efektKok, Vector3.zero, Vector3.one, mGolge));
        g.name = tip.ToString();
        var yeni = new Kivilcim { t = g.transform, r = g.GetComponent<Renderer>() };
        kivilcimlar.Add(yeni);
        return yeni;
    }

    void KivilcimAt(Vector3 yer, Material m, int adet, float guc, float boy, bool yercekimi, float sure)
    {
        if (!Canli || m == null || efektKok == null) return;
        for (int i = 0; i < adet; i++)
        {
            var k = BosKivilcim(PrimitiveType.Sphere);
            k.r.sharedMaterial = m;
            k.t.position = yer;
            k.t.localRotation = Quaternion.identity;
            var yon = Random.insideUnitSphere; yon.y = Mathf.Abs(yon.y) + 0.3f;
            k.hiz = yon.normalized * guc * Random.Range(0.6f, 1.1f);
            k.olcek = Vector3.one * boy * Random.Range(0.7f, 1.3f);
            k.omur = k.sure = sure * Random.Range(0.8f, 1.2f);
            k.yercekimi = yercekimi; k.kucul = true;
            k.t.localScale = k.olcek;
            k.t.gameObject.SetActive(true);
        }
    }

    void EfektleriIlerlet(float dt)
    {
        if (!Canli || efektKok == null) return;
        if (durum == Durum.Oyun)
        {
            // koşarken ayak tozu
            bool yerde = py < 0.05f;
            tozSayac -= dt;
            if (yerde && tozSayac <= 0f)
            {
                tozSayac = kayma > 0 ? 0.03f : 0.09f;
                var k = BosKivilcim(PrimitiveType.Sphere);
                k.r.sharedMaterial = mToz;
                k.t.position = new Vector3(px + Random.Range(-0.18f, 0.18f), 0.06f, pz - 0.15f);
                k.hiz = new Vector3(Random.Range(-0.4f, 0.4f), Random.Range(0.4f, 1f), Random.Range(-0.5f, 0.3f));
                k.olcek = Vector3.one * Random.Range(0.14f, 0.24f) * (kayma > 0 ? 1.4f : 1f);
                k.omur = k.sure = 0.5f; k.yercekimi = false; k.kucul = true;
                k.t.localScale = k.olcek; k.t.gameObject.SetActive(true);
            }
            // hızlanınca kenarlardan geçen hız çizgileri
            float hizOrani = (hiz - ayar.baslangicHizi) / Mathf.Max(1f, ayar.enYuksekHiz - ayar.baslangicHizi);
            cizgiSayac -= dt;
            if (hizOrani > 0.25f && cizgiSayac <= 0f)
            {
                cizgiSayac = Mathf.Lerp(0.12f, 0.03f, hizOrani);
                var k = BosKivilcim(PrimitiveType.Cube);
                k.r.sharedMaterial = mHizCizgi;
                float yan = Random.value < 0.5f ? -1f : 1f;
                k.t.position = new Vector3(px + yan * Random.Range(1.6f, 4f), Random.Range(0.6f, 3.6f), pz + Random.Range(6f, 16f));
                k.t.rotation = Quaternion.identity;
                k.hiz = new Vector3(0, 0, -hiz * 0.8f);
                k.olcek = new Vector3(0.025f, 0.025f, Random.Range(1.2f, 2.4f));
                k.omur = k.sure = 0.35f; k.yercekimi = false; k.kucul = false;
                k.t.localScale = k.olcek; k.t.gameObject.SetActive(true);
            }
        }
        foreach (var k in kivilcimlar)
        {
            if (!k.t.gameObject.activeSelf) continue;
            k.omur -= dt;
            if (k.omur <= 0f) { k.t.gameObject.SetActive(false); continue; }
            if (k.yercekimi) k.hiz.y -= (k.salla ? 3f : 9f) * dt;   // konfeti yavaş düşer
            k.t.position += k.hiz * dt;
            if (k.salla) k.t.position += new Vector3(Mathf.Sin(Time.time * 2.2f + k.faz) * 0.7f * dt, 0, Mathf.Cos(Time.time * 1.7f + k.faz) * 0.3f * dt);
            if (k.donusHizi != Vector3.zero) k.t.Rotate(k.donusHizi * dt);
            if (k.kucul) k.t.localScale = k.olcek * (k.omur / k.sure);
            if (k.r.sharedMaterial == mKivilcim) k.t.Rotate(0, 400f * dt, 0);
        }
    }

    // Menüde ve çarpınca: oyuncu, Ali Baba ve Medine pencereye sığacak şekilde kamerayı yerleştirir.
    // Pencere geniş, kare ya da dikey olabilir; geniş ekranda sol taraf panele ayrılır.
    readonly List<Vector2> cerceveNoktalari = new List<Vector2>();
    void KarakterleriCercevele(bool genis, bool dikey, float basY, out Vector3 yer, out Vector3 bak)
    {
        cerceveNoktalari.Clear();
        cerceveNoktalari.Add(new Vector2(px, pz));
        if (ormanci != null && ormanci.gameObject.activeSelf && ormanciDurum != OrmanciDurum.Kovaliyor)
            cerceveNoktalari.Add(new Vector2(ormanciX, ormanciZ));
        if (medine != null && medine.gameObject.activeSelf)
            cerceveNoktalari.Add(new Vector2(medineHedefX(), MedineHedefZ()));

        float t = Mathf.Tan(kam.fieldOfView * 0.5f * Mathf.Deg2Rad) * kam.aspect;   // yatay görüş genişliği / uzaklık
        float uMin = genis ? 0.0f : -0.78f, uMax = genis ? 0.86f : 0.78f;            // ekranın kullanılabilir kısmı (-1 sol, +1 sağ)
        float cz = pz - (dikey ? 3.2f : 2.5f), cx = px;
        for (int dene = 0; dene < 30; dene++)
        {
            float alt = float.MinValue, ust = float.MaxValue;
            foreach (var n in cerceveNoktalari)
                for (int yan = -1; yan <= 1; yan += 2)
                {
                    float x = n.x + yan * 0.45f;                   // karakterin omuz genişliği
                    float d = Mathf.Max(0.5f, n.y - cz);
                    alt = Mathf.Max(alt, x - uMax * d * t);
                    ust = Mathf.Min(ust, x - uMin * d * t);
                }
            if (alt <= ust) { cx = (alt + ust) / 2f; break; }
            cz -= 0.3f;                                            // sığmıyorsa kamera biraz geri çekilir
        }
        yer = new Vector3(cx, basY - 0.05f, cz);
        bak = new Vector3(cx, basY - (genis ? 0.35f : 0.75f), pz);  // düz ileri bakar (sağa sola dönmez)
    }

    void Ciz(float dt)
    {
        bekci.position = new Vector3(px, py, pz);
        if (VagondaMi && (durum == Durum.Oyun || durum == Durum.Duraklat || durum == Durum.DevamSor || durum == Durum.Bitti))
            bekci.position += Vector3.up * VAGON_TABAN;   // kodlar_88: vagonun içinde, tabanın üstünde durur
        GencGovde(dt);   // takla, burgu, kutlama zıplaması
        bool kayiyor = kayma > 0 && py < 0.1f;
        // kodlar_44: kaykaydayken karakter koşmaz; kaykayın üstünde yan durur, virajlarda yatar
        bool kaykayda = kaykay > 0f && durum == Durum.Oyun && !NehirTema;
        bool kaykayComel = (kayiyor || (vy > 6f && py - zeminY < 0.5f)) && kaykayda;   // kodlar_71: kalkışta da hafif çömelir   // kodlar_68: kaykayda kayınca kaykayın üstünde çömelir
        bool ezil = (kayiyor && !(gercekKarakter && kaymaVar)) || kaykayComel;
        float ezY = kaykayComel ? 0.6f : 0.5f;
        model.localScale = Vector3.Lerp(model.localScale, new Vector3(1, ezil ? ezY : 1f, 1), Mathf.Min(1f, dt * 20f));
        bool binekte = VagondaMi || TeleferikteMi;   // kodlar_83: vagonda / halatta koşmaz
        float salinim = (durum == Durum.Oyun && py - zeminY < 0.05f && !kayiyor && !kaykayda && !binekte) ? Mathf.Sin(faz) : 0f;
        if (anim != null && kaykayda)
        {
            // kodlar_71: kaykaydayken zıplama/kayma animasyonunda kalmasın, hemen kaykay duruşuna dönsün (hangi karakter olursa olsun)
            anim.ResetTrigger("Kay"); anim.ResetTrigger("Zipla");
            var dd = anim.GetCurrentAnimatorStateInfo(0);
            if ((dd.IsName("Kay") || dd.IsName("Zipla")) && !anim.IsInTransition(0)) anim.CrossFade("Bekle", 0.08f, 0);
        }
        if (anim != null)
        {
            anim.SetBool("Kosuyor", (durum == Durum.Oyun && !kaykayda && !binekte) || (durum == Durum.EtapBitti && hiz > 1f));
            anim.speed = durum == Durum.Oyun ? Mathf.Lerp(1f, 1.45f, (hiz - ayar.baslangicHizi) / Mathf.Max(1f, ayar.enYuksekHiz - ayar.baslangicHizi)) : (durum == Durum.Duraklat ? 0f : 1f);
        }
        // adım sesi: her yarım adımda bir
        if (durum == Durum.Oyun && py - zeminY < 0.05f && !kayiyor && !NehirTema && !kaykayda && !binekte)   // salda, kaykayda, vagonda ve halatta adım sesi yok
        {
            int adimNo = Mathf.FloorToInt(faz / Mathf.PI);
            if (adimNo != sonAdim) { sonAdim = adimNo; Cal(sAdim, 0.32f, Random.Range(0.85f, 1.15f)); }
        }
        if (durum == Durum.Menu) { faz += dt * 4f; salinim = Mathf.Sin(faz) * 0.4f; }
        solBacak.localRotation = Quaternion.Euler(salinim * 38f, 0, 0);
        sagBacak.localRotation = Quaternion.Euler(-salinim * 38f, 0, 0);
        solKol.localRotation = Quaternion.Euler(-salinim * 30f, 0, 0);
        sagKol.localRotation = Quaternion.Euler(salinim * 30f, 0, 0);
        model.gameObject.SetActive(!(dokunulmaz > 0 && Mathf.FloorToInt(Time.time * 14f) % 2 == 0));
        // menüde ve çarpınca karakter dönüp yüzünü gösterir
        bool yuzGoster = YuzGoster;
        Quaternion modelAci = Quaternion.Euler(0, yuzGoster ? 180f : 0f, 0);
        if (kaykayda && !yuzGoster)
        {
            // kaykaycı duruşu: gövde yana döner, şerit değiştirirken o yana yatar, hafifçe sallanır
            float yatma = Mathf.Clamp((px - serit * SERIT) * -14f, -22f, 22f);
            float salla = py - zeminY < 0.05f ? Mathf.Sin(Time.time * 2.2f) * 3f : 0f;
            modelAci = Quaternion.Euler(0, 0, yatma + salla) * Quaternion.Euler(0, KAYKAY_DONUS, 0);
        }
        model.localRotation = Quaternion.Slerp(model.localRotation, modelAci, Mathf.Min(1f, dt * (kaykayda ? 8f : 5f)));
        for (int i = 0; i < kalkanYapraklari.Count; i++)
        {
            kalkanYapraklari[i].gameObject.SetActive(kalkan);
            float a = Time.time * 3f + i * 2.094f;
            kalkanYapraklari[i].localPosition = new Vector3(Mathf.Cos(a) * 0.7f, 1.0f + Mathf.Sin(a * 2f) * 0.2f, Mathf.Sin(a) * 0.7f);
            kalkanYapraklari[i].localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 30f);
        }

        bool dikey = kam.aspect < 1f;
        if (yuzGoster)
        {
            // kamera karakterin önüne yaklaşır; geniş ekranda karakter sağda, yazılar solda kalır
            bool genis = kam.aspect > 1.15f;
            float basY = basKemigi != null ? basKemigi.position.y : py + 1.72f;
            kam.fieldOfView = dikey ? 60f : 50f;
            Vector3 yer, bak;
            KarakterleriCercevele(genis, dikey, basY, out yer, out bak);
            kam.transform.position = Vector3.Lerp(kam.transform.position, yer, Mathf.Min(1f, dt * 3.5f));
            if (sarsinti > 0) kam.transform.position += Random.insideUnitSphere * sarsinti * 0.25f;
            kam.transform.rotation = Quaternion.Slerp(kam.transform.rotation, Quaternion.LookRotation(bak - kam.transform.position), Mathf.Min(1f, dt * 5f));
            return;
        }
        // kamera: oyuncunun arkasında ve biraz yukarıda
        kam.fieldOfView = (dikey ? 72f : 60f) + hizFov;   // hızlandıkça ve turboda görüş genişler
        float m = Mathf.Clamp(ayar.kameraMesafesi, 0.3f, 1.5f);
        float yuksek = Mathf.Clamp(ayar.kameraYuksekligi, 0.8f, 2.5f);   // 1 = eski hali, büyüdükçe kamera yukarıdan bakar
        Vector3 hedef = new Vector3(px * 0.55f, (dikey ? 4.2f : 3.4f) * m * yuksek + py * 0.35f, pz - (dikey ? 7.5f : 6.5f) * m * (0.85f + 0.15f * yuksek));
        float yokus = DagTema && durum == Durum.Oyun ? 1f : 0f;   // dağda kamera biraz alçalır ve yokuşa doğru yukarı bakar
        hedef.y -= 0.5f * yokus;
        // kodlar_45: balonla uçarken (ve şelalede) kamera karakterle birlikte yükselir, biraz geri çekilir ve havadaki altınlara bakar
        float ucusHedef = (ucmaSure > 0f || selaleUcuyor) && durum == Durum.Oyun ? Mathf.Clamp01(py / BALON_Y) : 0f;
        ucusKam = Mathf.MoveTowards(ucusKam, ucusHedef, dt * 1.5f);
        hedef.y += py * 0.55f * ucusKam;
        hedef.z -= 1.2f * ucusKam;
        kam.transform.position = Vector3.Lerp(kam.transform.position, hedef, Mathf.Min(1f, dt * 10f));
        if (sarsinti > 0) kam.transform.position += Random.insideUnitSphere * sarsinti * 0.4f;
        Quaternion hedefAci = Quaternion.LookRotation(new Vector3(px * 0.45f, Mathf.Lerp(1.1f + 0.2f * m, 0.6f, Mathf.Clamp01(yuksek - 1f)) + 1.3f * yokus + py * 0.9f * ucusKam, pz + 6f + 3f * m) - kam.transform.position);
        kam.transform.rotation = Quaternion.Slerp(kam.transform.rotation, hedefAci, Mathf.Min(1f, dt * 12f));
    }

    const float KAYKAY_DONUS = 60f;
    float ucusKam;                    // balonla uçarken kameranın ne kadar yükseleceği (0..1)   // kaykayda gövdenin yana dönme açısı (derece)

    bool YuzGoster => MenuBenzeri || (durum == Durum.Bitti && Time.time - bittiZaman > 0.35f)
                      || (durum == Durum.EtapBitti && Time.time - etapBitisZaman > 1.3f);

    // ---------------------------------------------------------------- sesler (kod içinde üretilir, ses dosyası gerekmez)
    const int SR = 44100;
    AudioSource efektKaynak, ortamKaynak, kusKaynak, adimKaynak;
    AudioClip sAdim, sElma, sZipla, sKay, sCarp, sGuc, sSerit, sOrtam, sHirlama, sDuduk, sFanfar;
    AudioClip[] sKuslar;
    float sonrakiKus = 2f;
    System.Random sr = new System.Random(12);

    float Gurul() => (float)(sr.NextDouble() * 2.0 - 1.0);

    AudioClip Klip(string ad, float[] veri)
    {
        var c = AudioClip.Create(ad, veri.Length, 1, SR, false);
        c.SetData(veri, 0);
        return c;
    }

    // çakıl üzerinde adım: kısa, hışırtılı gürültü
    float[] AdimSesi()
    {
        int n = (int)(SR * 0.14f); var v = new float[n]; float lp = 0, lp2 = 0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float g = Gurul() * (sr.NextDouble() < 0.08 ? 2.2f : 1f);
            lp += 0.35f * (g - lp); lp2 += 0.05f * (lp - lp2);
            float zarf = Mathf.Exp(-t * 38f) * Mathf.Min(1f, t * 400f);
            v[i] = (lp - lp2) * zarf * 1.4f;
        }
        return v;
    }

    // ormancı düdüğü: iki kısa, titrek, tiz ötüş
    float[] DudukSesi()
    {
        int n = (int)(SR * 0.75f); var v = new float[n]; float faz = 0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            bool ikinci = t > 0.3f;
            float yerel = ikinci ? t - 0.34f : t;
            float uz = ikinci ? 0.4f : 0.24f;
            float zarf = (yerel > 0 && yerel < uz) ? Mathf.Min(1f, yerel * 60f) * Mathf.Min(1f, (uz - yerel) * 25f) : 0f;
            float frek = 2900f + 220f * Mathf.Sin(2 * Mathf.PI * 32f * t);
            faz += 2 * Mathf.PI * frek / SR;
            v[i] = (Mathf.Sin(faz) * 0.8f + Gurul() * 0.08f) * zarf * 0.45f;
        }
        return v;
    }

    // ayı hırlaması: alçak, titreyen gürültü
    float[] HirlamaSesi()
    {
        int n = (int)(SR * 1.1f); var v = new float[n]; float lp = 0, lp2 = 0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR, f = i / (float)n;
            lp += 0.08f * (Gurul() - lp); lp2 += 0.03f * (lp - lp2);
            float titreme = 0.5f + 0.5f * Mathf.Sin(2 * Mathf.PI * 26f * t);
            float ton = Mathf.Sin(2 * Mathf.PI * (75f + 18f * Mathf.Sin(2 * Mathf.PI * 2.5f * t)) * t);
            float zarf = Mathf.Sin(Mathf.PI * f) * Mathf.Min(1f, t * 15f);
            v[i] = Mathf.Clamp((lp2 * 7f + ton * 0.35f) * titreme * zarf, -1f, 1f);
        }
        return v;
    }

    float[] Notalar(float[] frekans, float nota)
    {
        int nn = (int)(SR * nota); var v = new float[nn * frekans.Length + SR / 4];
        for (int k = 0; k < frekans.Length; k++)
            for (int i = 0; i < nn + SR / 4 && k * nn + i < v.Length; i++)
            {
                float t = i / (float)SR;
                float zarf = Mathf.Exp(-t * 9f) * Mathf.Min(1f, t * 300f);
                v[k * nn + i] += (Mathf.Sin(2 * Mathf.PI * frekans[k] * t) + 0.3f * Mathf.Sin(4 * Mathf.PI * frekans[k] * t)) * zarf * 0.35f;
            }
        return v;
    }

    float[] Hisirti(float sure, float baslaKesim, float bitKesim, float guc)
    {
        int n = (int)(SR * sure); var v = new float[n]; float lp = 0;
        for (int i = 0; i < n; i++)
        {
            float f = i / (float)n;
            float a = Mathf.Lerp(baslaKesim, bitKesim, f);
            lp += a * (Gurul() - lp);
            v[i] = lp * Mathf.Sin(Mathf.PI * f) * guc;
        }
        return v;
    }

    float[] CarpmaSesi()
    {
        int n = (int)(SR * 0.6f); var v = new float[n]; float lp = 0, faz = 0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            faz += 2 * Mathf.PI * Mathf.Lerp(95f, 40f, t / 0.6f) / SR;
            lp += 0.1f * (Gurul() - lp);
            v[i] = (Mathf.Sin(faz) * 0.8f * Mathf.Exp(-t * 7f) + lp * 1.5f * Mathf.Exp(-t * 18f)) * Mathf.Min(1f, t * 500f);
        }
        return v;
    }

    // kuş cıvıltısı: hızlı yükselip alçalan kısa ıslıklar
    float[] KusSesi(int tur)
    {
        int adet = 2 + tur + sr.Next(3); float bosluk = 0.05f + 0.03f * tur;
        float tek = 0.07f + 0.04f * (tur % 2);
        int n = (int)(SR * adet * (tek + bosluk)) + SR / 10; var v = new float[n]; float faz = 0;
        float taban = 2600f + tur * 700f;
        for (int k = 0; k < adet; k++)
        {
            int bas = (int)(SR * k * (tek + bosluk)), uz = (int)(SR * tek);
            float yukari = 900f + 300f * (k % 2);
            for (int i = 0; i < uz && bas + i < n; i++)
            {
                float f = i / (float)uz;
                float frek = taban + yukari * Mathf.Sin(Mathf.PI * f) * (tur == 1 ? -1f : 1f) + 120f * Mathf.Sin(2 * Mathf.PI * 32f * i / SR);
                faz += 2 * Mathf.PI * frek / SR;
                v[bas + i] = Mathf.Sin(faz) * Mathf.Sin(Mathf.PI * f) * 0.3f;
            }
        }
        return v;
    }

    // ormandaki rüzgâr ve yaprak hışırtısı (kesintisiz döngü)
    float[] OrtamSesi()
    {
        float sure = 8f; int n = (int)(SR * sure), ek = SR / 2; var v = new float[n + ek]; float lp = 0, lp2 = 0;
        for (int i = 0; i < n + ek; i++)
        {
            float t = i / (float)SR;
            lp += 0.02f * (Gurul() - lp); lp2 += 0.25f * (Gurul() - lp2);
            float dalga = 0.55f + 0.45f * Mathf.Sin(2 * Mathf.PI * t / sure * 2f) * Mathf.Sin(2 * Mathf.PI * t / sure * 3f + 1f);
            v[i] = lp * 2.2f * dalga + lp2 * 0.05f * dalga;
        }
        var son = new float[n];
        for (int i = 0; i < n; i++) son[i] = v[i];
        for (int i = 0; i < ek; i++) { float f = i / (float)ek; son[i] = v[n + i] * (1 - f) + v[i] * f; }
        return son;
    }

    void SesleriHazirla()
    {
        efektKaynak = kam.gameObject.AddComponent<AudioSource>();
        efektKaynak.playOnAwake = false;
        adimKaynak = kam.gameObject.AddComponent<AudioSource>();
        adimKaynak.playOnAwake = false;
        ortamKaynak = kam.gameObject.AddComponent<AudioSource>();
        kusKaynak = kam.gameObject.AddComponent<AudioSource>();
        kusKaynak.playOnAwake = false;
        if (kam.GetComponent<AudioListener>() == null && FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length == 0) kam.gameObject.AddComponent<AudioListener>();

        sAdim = Klip("Adim", AdimSesi());
        sElma = Klip("Elma", Notalar(new[] { 988f, 1319f }, 0.07f));
        sGuc = Klip("Guc", Notalar(new[] { 659f, 831f, 988f, 1319f }, 0.08f));
        sZipla = Klip("Zipla", Hisirti(0.28f, 0.05f, 0.45f, 0.9f));
        sKay = Klip("Kay", Hisirti(0.45f, 0.4f, 0.08f, 0.8f));
        sSerit = Klip("Serit", Hisirti(0.16f, 0.1f, 0.3f, 0.5f));
        sCarp = Klip("Carp", CarpmaSesi());
        sHirlama = Klip("Hirlama", HirlamaSesi());
        sDuduk = Klip("Duduk", DudukSesi());
        sFanfar = Klip("Fanfar", Notalar(new[] { 523f, 659f, 784f, 1047f, 784f, 1047f, 1319f }, 0.13f));
        sOrtam = Klip("Ortam", OrtamSesi());
        sKuslar = new[] { Klip("Kus1", KusSesi(0)), Klip("Kus2", KusSesi(1)), Klip("Kus3", KusSesi(2)) };

        ortamKaynak.clip = sOrtam;
        ortamKaynak.loop = true;
        ortamKaynak.volume = 0.35f * ayar.sesSeviyesi;
        ortamKaynak.Play();
    }

    void Cal(AudioClip c, float ses, float perde = 1f)
    {
        if (efektKaynak == null || c == null) return;
        var kaynak = c == sAdim ? adimKaynak : efektKaynak;
        kaynak.pitch = perde;
        kaynak.PlayOneShot(c, ses * ayar.sesSeviyesi);
    }

    void KuslariCal(float dt)
    {
        if (kusKaynak == null) return;
        sonrakiKus -= dt;
        if (sonrakiKus > 0) return;
        sonrakiKus = Random.Range(1.5f, 5f);
        kusKaynak.panStereo = Random.Range(-0.8f, 0.8f);
        kusKaynak.pitch = Random.Range(0.9f, 1.15f);
        kusKaynak.PlayOneShot(sKuslar[Random.Range(0, sKuslar.Length)], Random.Range(0.15f, 0.4f) * ayar.sesSeviyesi);
    }

    // ---------------------------------------------------------------- girdi (klavye, dokunmatik, fare)
    void GirdiOku()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) Hareket(-1);
            if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) Hareket(1);
            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) Zipla();
            if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) Kay();
            if (kb.pKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame) DuraklatDegistir();
            if (kb.enterKey.wasPressedThisFrame) EnterTusu();
        }
        var ts = Touchscreen.current;
        if (ts != null)
        {
            var t = ts.primaryTouch;
            if (t.press.wasPressedThisFrame) { dokunmaBaslangic = t.position.ReadValue(); dokunuyor = true; }
            if (t.press.wasReleasedThisFrame && dokunuyor) { dokunuyor = false; Kaydir(t.position.ReadValue() - dokunmaBaslangic); }
        }
        else if (Mouse.current != null)
        {
            var m = Mouse.current;
            if (m.leftButton.wasPressedThisFrame) { dokunmaBaslangic = m.position.ReadValue(); dokunuyor = true; }
            if (m.leftButton.wasReleasedThisFrame && dokunuyor) { dokunuyor = false; Kaydir(m.position.ReadValue() - dokunmaBaslangic); }
        }
#else
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) Hareket(-1);
        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) Hareket(1);
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Space)) Zipla();
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) Kay();
        if (Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.Escape)) DuraklatDegistir();
        if (Input.GetKeyDown(KeyCode.Return)) EnterTusu();
        if (Input.touchCount > 0)
        {
            var t = Input.GetTouch(0);
            if (t.phase == TouchPhase.Began) { dokunmaBaslangic = t.position; dokunuyor = true; }
            if ((t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) && dokunuyor) { dokunuyor = false; Kaydir(t.position - dokunmaBaslangic); }
        }
        else
        {
            if (Input.GetMouseButtonDown(0)) { dokunmaBaslangic = Input.mousePosition; dokunuyor = true; }
            if (Input.GetMouseButtonUp(0) && dokunuyor) { dokunuyor = false; Kaydir((Vector2)Input.mousePosition - dokunmaBaslangic); }
        }
#endif
    }

    void Kaydir(Vector2 fark)
    {
        if (durum != Durum.Oyun) return;
        // üst kısımdaki duraklat düğmesine dokunmayı zıplama sayma
        if (dokunmaBaslangic.y > Screen.height * 0.88f) return;
        if (YasakBolge(dokunmaBaslangic)) return;   // kaykay / uçarak başla düğmeleri
        float esik = Screen.height * 0.035f;
        if (fark.magnitude < esik) { if (CiftDokunma()) return; Zipla(); return; }   // çift dokunma: kaykay
        if (Mathf.Abs(fark.x) > Mathf.Abs(fark.y)) Hareket(fark.x > 0 ? 1 : -1);
        else if (fark.y > 0) Zipla();
        else Kay();
    }

    void DuraklatDegistir()
    {
        if (durum == Durum.Oyun) durum = Durum.Duraklat;
        else if (durum == Durum.Duraklat) durum = Durum.Oyun;
    }

    void OnApplicationPause(bool duraklatildi) { if (duraklatildi && durum == Durum.Oyun) durum = Durum.Duraklat; }

    // ---------------------------------------------------------------- ekran yazıları (renkli, sevimli arayüz)
    GUIStyle yazi, baslik, dugme, kutu, okDugme, hap, durDugme, balon;
    Texture2D tBalon, tBalonKuyruk, tYildizDolu, tYildizBos, tKilit, tKart, tKartUst, tCubuk, tCubukDolu;
    GUIStyle kart, kartKilit, cubuk, cubukDolu;
    Texture2D tPanel, tDugme, tDugmeUst, tDugmeBas, tOk, tOkUst, tOkBas, tHap, tParaIkon;
    float stilK = -1f;

    // Yuvarlak köşeli, yukarıdan aşağı renk geçişli, kenarlı doku (9 parça olarak gerilir)
    static Texture2D Yuvarlak(int n, int r, Color ust, Color alt, Color kenar, int kalin)
    {
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var p = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = Mathf.Max(r - x, 0, x - (n - 1 - r)), dy = Mathf.Max(r - y, 0, y - (n - 1 - r));
                bool kose = dx > 0 && dy > 0;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float kenarUzak = kose ? r - d : Mathf.Min(Mathf.Min(x, y), Mathf.Min(n - 1 - x, n - 1 - y));
                float alfa = kose ? Mathf.Clamp01(r - d + 0.5f) : 1f;
                Color c = kenarUzak < kalin ? kenar : Color.Lerp(alt, ust, y / (float)(n - 1));
                // üst kısımda hafif parlama
                if (kenarUzak >= kalin && y > n * 0.55f) c = Color.Lerp(c, Color.white, 0.12f * (y - n * 0.55f) / (n * 0.45f));
                c.a *= alfa;
                p[y * n + x] = c;
            }
        t.SetPixels(p); t.Apply();
        return t;
    }

    static Texture2D ParaIkonu(int n)
    {
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        float m = (n - 1) / 2f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Mathf.Sqrt((x - m) * (x - m) + (y - m) * (y - m)) / m;
                Color c = d > 0.86f ? new Color(0.75f, 0.45f, 0.05f) : d > 0.62f ? new Color(1f, 0.78f, 0.15f) : new Color(1f, 0.9f, 0.4f);
                if (d < 0.62f && x < m && y > m) c = Color.Lerp(c, Color.white, 0.35f);
                c.a = Mathf.Clamp01((1f - d) * m + 0.5f);
                t.SetPixel(x, y, c);
            }
        t.Apply();
        return t;
    }

    void Stiller()
    {
        float k = Mathf.Max(0.6f, Mathf.Min(Screen.width, Screen.height) / 720f);
        if (tPanel == null)
        {
            tPanel = Yuvarlak(64, 22, new Color(0.10f, 0.52f, 0.62f, 0.92f), new Color(0.05f, 0.30f, 0.42f, 0.94f), new Color(1f, 1f, 1f, 0.55f), 3);
            tDugme = Yuvarlak(64, 22, new Color(1f, 0.80f, 0.20f), new Color(1f, 0.50f, 0.08f), new Color(0.55f, 0.25f, 0.02f), 3);
            tDugmeUst = Yuvarlak(64, 22, new Color(1f, 0.88f, 0.35f), new Color(1f, 0.60f, 0.15f), new Color(0.55f, 0.25f, 0.02f), 3);
            tDugmeBas = Yuvarlak(64, 22, new Color(0.95f, 0.55f, 0.08f), new Color(0.85f, 0.38f, 0.05f), new Color(0.5f, 0.2f, 0.02f), 3);
            tOk = Yuvarlak(64, 22, new Color(0.45f, 0.88f, 0.30f), new Color(0.20f, 0.62f, 0.18f), new Color(0.08f, 0.32f, 0.08f), 3);
            tOkUst = Yuvarlak(64, 22, new Color(0.55f, 0.95f, 0.40f), new Color(0.28f, 0.72f, 0.24f), new Color(0.08f, 0.32f, 0.08f), 3);
            tOkBas = Yuvarlak(64, 22, new Color(0.25f, 0.65f, 0.18f), new Color(0.15f, 0.5f, 0.12f), new Color(0.06f, 0.28f, 0.06f), 3);
            tHap = Yuvarlak(64, 26, new Color(0f, 0.12f, 0.2f, 0.55f), new Color(0f, 0.08f, 0.15f, 0.6f), new Color(1f, 1f, 1f, 0.35f), 2);
            tParaIkon = ParaIkonu(64);
            tBalon = Yuvarlak(64, 26, Color.white, new Color(0.95f, 0.95f, 0.92f), new Color(0.25f, 0.15f, 0.1f), 3);
            tBalonKuyruk = BalonKuyrugu(32);
            tYildizDolu = YildizDokusu(64, new Color(1f, 0.82f, 0.15f), new Color(0.55f, 0.3f, 0.02f));
            tYildizBos = YildizDokusu(64, new Color(0.25f, 0.32f, 0.38f, 0.8f), new Color(0.1f, 0.15f, 0.2f, 0.8f));
            tKart = Yuvarlak(64, 20, new Color(0.35f, 0.8f, 0.35f), new Color(0.15f, 0.55f, 0.2f), new Color(0.05f, 0.3f, 0.08f), 3);
            tKartUst = Yuvarlak(64, 20, new Color(0.45f, 0.9f, 0.45f), new Color(0.22f, 0.65f, 0.26f), new Color(0.05f, 0.3f, 0.08f), 3);
            tKilit = Yuvarlak(64, 20, new Color(0.45f, 0.5f, 0.55f), new Color(0.3f, 0.34f, 0.4f), new Color(0.15f, 0.18f, 0.22f), 3);
            tCubuk = Yuvarlak(64, 30, new Color(0f, 0.1f, 0.15f, 0.6f), new Color(0f, 0.08f, 0.12f, 0.65f), new Color(1f, 1f, 1f, 0.5f), 2);
            tCubukDolu = Yuvarlak(64, 30, new Color(0.55f, 0.95f, 0.35f), new Color(0.25f, 0.7f, 0.2f), new Color(0.1f, 0.35f, 0.08f), 2);
        }
        if (Mathf.Abs(stilK - k) < 0.001f && yazi != null) return;
        stilK = k;
        var b = new RectOffset(22, 22, 22, 22);
        yazi = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(26 * k), alignment = TextAnchor.MiddleCenter, wordWrap = true, fontStyle = FontStyle.Bold };
        yazi.normal.textColor = Color.white;
        baslik = new GUIStyle(yazi) { fontSize = Mathf.RoundToInt(58 * k), wordWrap = false };
        baslik.normal.textColor = new Color(1f, 0.85f, 0.2f);
        dugme = new GUIStyle(GUI.skin.button) { fontSize = Mathf.RoundToInt(38 * k), fontStyle = FontStyle.Bold, border = b, alignment = TextAnchor.MiddleCenter };
        dugme.normal.background = tDugme; dugme.hover.background = tDugmeUst; dugme.active.background = tDugmeBas; dugme.focused.background = tDugme;
        dugme.normal.textColor = dugme.hover.textColor = dugme.active.textColor = dugme.focused.textColor = Color.white;
        okDugme = new GUIStyle(dugme) { fontSize = Mathf.RoundToInt(36 * k) };
        okDugme.normal.background = tOk; okDugme.hover.background = tOkUst; okDugme.active.background = tOkBas; okDugme.focused.background = tOk;
        durDugme = new GUIStyle(dugme) { fontSize = Mathf.RoundToInt(28 * k) };
        kutu = new GUIStyle(GUI.skin.box) { border = b };
        kutu.normal.background = tPanel;
        hap = new GUIStyle(GUI.skin.box) { border = new RectOffset(26, 26, 26, 26) };
        hap.normal.background = tHap;
        balon = new GUIStyle(GUI.skin.box) { border = new RectOffset(26, 26, 26, 26) };
        balon.normal.background = tBalon;
        kart = new GUIStyle(GUI.skin.button) { border = new RectOffset(20, 20, 20, 20) };
        kart.normal.background = tKart; kart.hover.background = tKartUst; kart.active.background = tKart; kart.focused.background = tKart;
        kartKilit = new GUIStyle(kart);
        kartKilit.normal.background = kartKilit.hover.background = kartKilit.active.background = kartKilit.focused.background = tKilit;
        cubuk = new GUIStyle(GUI.skin.box) { border = new RectOffset(30, 30, 30, 30) };
        cubuk.normal.background = tCubuk;
        cubukDolu = new GUIStyle(GUI.skin.box) { border = new RectOffset(30, 30, 30, 30) };
        cubukDolu.normal.background = tCubukDolu;
    }

    // Beş köşeli yıldız dokusu (yıldız puanları için)
    static Texture2D YildizDokusu(int n, Color ic, Color kenar)
    {
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var kose = new Vector2[10];
        float m = (n - 1) / 2f;
        for (int i = 0; i < 10; i++)
        {
            float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
            float r = (i % 2 == 0 ? 0.96f : 0.42f) * m;
            kose[i] = new Vector2(m + Mathf.Cos(a) * r, m + Mathf.Sin(a) * r - m * 0.04f);
        }
        bool Icinde(float x, float y)
        {
            bool ic2 = false;
            for (int i = 0, j = 9; i < 10; j = i++)
                if ((kose[i].y > y) != (kose[j].y > y) && x < (kose[j].x - kose[i].x) * (y - kose[i].y) / (kose[j].y - kose[i].y) + kose[i].x) ic2 = !ic2;
            return ic2;
        }
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                int say = 0, kenarSay = 0;
                for (int sy = 0; sy < 2; sy++) for (int sx = 0; sx < 2; sx++)
                {
                    float fx = x + 0.25f + sx * 0.5f, fy = y + 0.25f + sy * 0.5f;
                    if (Icinde(fx, fy)) say++;
                    else if (Icinde(fx + 2.5f, fy) || Icinde(fx - 2.5f, fy) || Icinde(fx, fy + 2.5f) || Icinde(fx, fy - 2.5f)) kenarSay++;
                }
                Color c = say > 0 ? ic : kenar;
                c.a *= Mathf.Clamp01((say + kenarSay) / 4f);
                if (say > 0 && y > n * 0.55f) c = Color.Lerp(c, Color.white, 0.25f);
                t.SetPixel(x, y, c);
            }
        t.Apply();
        return t;
    }

    void YildizlariCiz(Rect r, int dolu, float boy, float gecikme = -1f)
    {
        float bosluk = boy * 0.15f;
        float x0 = r.x + (r.width - (boy * 3 + bosluk * 2)) / 2f;
        for (int i = 0; i < 3; i++)
        {
            float olcek = 1f;
            if (gecikme >= 0f)
            {
                float t = Time.time - gecikme - i * 0.35f;                  // yıldızlar sırayla "pat" diye çıkar
                olcek = i < dolu ? Mathf.Clamp01(t * 5f) * (1f + 0.25f * Mathf.Sin(Mathf.Clamp01(t * 2.5f) * Mathf.PI)) : 1f;
            }
            float b = boy * olcek;
            var yer = new Rect(x0 + i * (boy + bosluk) + (boy - b) / 2f, r.y + (r.height - b) / 2f, b, b);
            GUI.DrawTexture(new Rect(x0 + i * (boy + bosluk), r.y + (r.height - boy) / 2f, boy, boy), tYildizBos);
            if (i < dolu && b > 1f) GUI.DrawTexture(yer, tYildizDolu);
        }
    }

    // Konuşma balonunun aşağı bakan sivri kuyruğu
    static Texture2D BalonKuyrugu(int n)
    {
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float yari = (y / (float)(n - 1)) * (n / 2f);            // üstte geniş, altta sivri
                float d = Mathf.Abs(x - (n - 1) / 2f);
                Color c = d < yari - 2.5f ? new Color(0.95f, 0.95f, 0.92f) : d < yari ? new Color(0.25f, 0.15f, 0.1f) : new Color(0, 0, 0, 0);
                t.SetPixel(x, y, c);
            }
        t.Apply();
        return t;
    }

    // Kenarlı (dış çizgili) yazı: çizgi film başlıkları gibi
    void Kenarli(Rect r, string s, GUIStyle st, Color renk, Color kenar, float kalin)
    {
        var eski = st.normal.textColor;
        st.normal.textColor = kenar;
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI / 4f;
            GUI.Label(new Rect(r.x + Mathf.Cos(a) * kalin, r.y + Mathf.Sin(a) * kalin, r.width, r.height), s, st);
        }
        st.normal.textColor = renk;
        GUI.Label(r, s, st);
        st.normal.textColor = eski;
    }

    // Yazı alana sığmıyorsa yazı boyutunu küçültür (dar pencerede başlık kesilmesin)
    static GUIStyle Sigdir(GUIStyle st, string s, float genislik)
    {
        if (genislik <= 0) return st;
        var y = new GUIStyle(st);
        var icerik = new GUIContent(s);
        while (y.fontSize > 14 && y.CalcSize(icerik).x > genislik * 0.96f) y.fontSize -= 2;
        return y;
    }

    float satirGenislik;   // içinde bulunulan panelin iç genişliği

    void KenarliSatir(string s, GUIStyle st, Color renk, Color kenar, float kalin)
    {
        st = Sigdir(st, s, satirGenislik);
        Rect r = GUILayoutUtility.GetRect(new GUIContent(s), st);
        Kenarli(r, s, st, renk, kenar, kalin);
    }

    static readonly Color SARI = new Color(1f, 0.85f, 0.2f), KAHVE = new Color(0.35f, 0.15f, 0.04f), KOYU = new Color(0.02f, 0.15f, 0.22f);

    void OnGUIIc()   // kodlar_48: OnGUI (OrmanYeni.cs) bunu telefonun güvenli alanı içinde çağırır
    {
        Stiller();
        if (fotoGizle) { if (durum == Durum.Bitti || durum == Durum.EtapBitti) MedineBalonu(); return; }   // fotoğraf çekilirken yazılar gizlenir
        float k = stilK;
        float W = guiAlan.width, H = guiAlan.height;
        float t = Time.unscaledTime;

        if (durum == Durum.Oyun || durum == Durum.Duraklat)
        {
            // sol üst: skor, sağ üst: para
            var sol = new GUIStyle(yazi) { alignment = TextAnchor.MiddleLeft, fontSize = Mathf.RoundToInt(28 * k) };
            var sag = new GUIStyle(sol) { alignment = TextAnchor.MiddleRight };
            Rect skorKutu = new Rect(14 * k, 12 * k, 250 * k, 62 * k);
            GUI.Box(skorKutu, GUIContent.none, hap);
            Kenarli(new Rect(skorKutu.x + 22 * k, skorKutu.y, skorKutu.width - 30 * k, skorKutu.height), "SKOR  " + Skor, sol, Color.white, KOYU, 2f * k);
            Rect paraKutu = new Rect(W - 14 * k - 220 * k, 12 * k, 220 * k, 62 * k);
            GUI.Box(paraKutu, GUIContent.none, hap);
            GUI.DrawTexture(new Rect(paraKutu.x + 12 * k, paraKutu.y + 9 * k, 44 * k, 44 * k), tParaIkon);
            bool hedefTamam = Etapta && para >= AktifEtap.hedefPara;
            string paraYazi = (Etapta ? para + "/" + AktifEtap.hedefPara : para.ToString()) + (AliBabaBolumu ? " x2" : "");
            Kenarli(new Rect(paraKutu.x + 60 * k, paraKutu.y, paraKutu.width - 80 * k, paraKutu.height), paraYazi,
                Sigdir(sag, paraYazi, paraKutu.width - 80 * k), hedefTamam ? new Color(0.55f, 1f, 0.45f) : SARI, KAHVE, 2f * k);

            string guc = GucYazisi();
            if (guc.Length > 0)
            {
                Rect g = new Rect(W / 2 - 260 * k, (Etapta ? 122 : 84) * k, 520 * k, 48 * k);
                GUI.Box(g, GUIContent.none, hap);
                Kenarli(g, guc, Sigdir(yazi, guc, g.width - 30 * k), miknatis > 0 ? new Color(0.5f, 0.8f, 1f) : new Color(0.55f, 1f, 0.55f), KOYU, 2f * k);
            }
            if (durum == Durum.Oyun && HizliDugme(new Rect(W / 2 - 38 * k, 12 * k, 76 * k, 62 * k), "II", durDugme)) durum = Durum.Duraklat;
            if (Etapta)
            {
                // bitişe ne kadar kaldığını gösteren çubuk
                float oran = Mathf.Clamp01(mesafe / AktifEtap.uzunluk);
                Rect c = new Rect(W / 2 - 170 * k, 84 * k, 340 * k, 30 * k);
                GUI.Box(c, GUIContent.none, cubuk);
                if (oran > 0.005f) DuzKutu(new Rect(c.x + 4 * k, c.y + 4 * k, (c.width - 8 * k) * oran, c.height - 8 * k), new Color(0.42f, 0.85f, 0.3f, 0.9f));
                var cy = new GUIStyle(yazi) { fontSize = Mathf.RoundToInt(17 * k) };
                Kenarli(c, EtapBasligi + "   " + Mathf.FloorToInt(oran * 100) + "%", cy, Color.white, KOYU, 1.5f * k);
                // mesafe bitti ama para eksik: uyarı; hedef tamamlanınca: kapı mesajı
                var uy = new GUIStyle(yazi) { fontSize = Mathf.RoundToInt(34 * k) };
                int eksik = AktifEtap.hedefPara - para;
                if (!bitisKuruldu && mesafe >= AktifEtap.uzunluk && eksik > 0 && Mathf.Repeat(Time.time, 1f) < 0.75f)
                {
                    string m = "DAHA " + eksik + " PARA TOPLA!";
                    Kenarli(new Rect(0, H * 0.22f, W, 50 * k), m, Sigdir(uy, m, W), new Color(1f, 0.55f, 0.35f), KAHVE, 3f * k);
                }
                else if (bitisKuruldu && Time.time - hedefMesajZaman < 2.5f)
                {
                    string m = "HEDEF TAMAM! BİTİŞ KAPISINA KOŞ!";
                    Kenarli(new Rect(0, H * 0.22f, W, 50 * k), m, Sigdir(uy, m, W), Color.white, KOYU, 3.5f * k);   // kodlar_88: beyaz
                }
                // etap başında büyük başlık
                float gec = Time.time - etapBaslangic;
                if (gec < 2.6f)
                {
                    var eski = GUI.color;
                    GUI.color = new Color(1, 1, 1, Mathf.Clamp01((2.6f - gec) * 2f));
                    var bb = new GUIStyle(baslik) { fontSize = Mathf.RoundToInt(64 * k) };
                    Kenarli(new Rect(0, H * 0.28f, W, 80 * k), EtapBasligi, Sigdir(bb, EtapBasligi, W), Color.white, KOYU, 4.5f * k);   // kodlar_88: beyaz
                    var ab = new GUIStyle(yazi) { fontSize = Mathf.RoundToInt(36 * k) };
                    Kenarli(new Rect(0, H * 0.28f + 78 * k, W, 50 * k), AktifEtap.ad.ToUpper(), Sigdir(ab, AktifEtap.ad.ToUpper(), W), Color.white, KOYU, 3.5f * k);
                    string hd = "HEDEF: " + AktifEtap.hedefPara + " PARA";
                    Kenarli(new Rect(0, H * 0.28f + 132 * k, W, 46 * k), hd, Sigdir(ab, hd, W), Color.white, KOYU, 3.5f * k);
                    GUI.color = eski;
                }
            }
        }

        float pw = Mathf.Min(W * 0.9f, 640 * k);
        // Menü ve bitiş panelleri karakterin yüzünü kapatmasın: geniş ekranda solda, dar ekranda altta
        bool genis = W > H * 1.15f;
        Rect YanPanel(float yuk) => genis
            ? new Rect(40 * k, (H - yuk) / 2, Mathf.Min(W * 0.44f, 620 * k), yuk)
            : new Rect((W - pw) / 2, H - yuk - 20 * k, pw, yuk);
        var kucukYazi = new GUIStyle(yazi) { fontSize = Mathf.RoundToInt(20 * k), fontStyle = FontStyle.Normal };
        kucukYazi.normal.textColor = new Color(0.85f, 0.95f, 1f);
        var ziplayanBaslik = new GUIStyle(baslik) { fontSize = Mathf.RoundToInt(58 * k * (1f + 0.035f * Mathf.Sin(t * 3f))) };

        if (durum == Durum.Menu)
        {
            // kodlar_67: menünün tamamı (OYNA dahil) her ekrana sığsın; yer yetmezse panel bütünüyle küçültülür
            float istenen = (genis ? 866f : 826f) * k;   // kodlar_77: SEZON AVI düğmesi için biraz daha uzun
            float olc = Mathf.Min(1f, (H - 30 * k) / istenen);
            Rect p0 = YanPanel(istenen * olc);
            Rect p = new Rect(p0.x, p0.y, p0.width, istenen);
            Matrix4x4 eskiMatris = GUI.matrix;
            // kodlar_72: küçültme güvenli alan grubunun DIŞINDA yapılır; grubun içinde Unity kesme sınırını da küçültüp OYNA'yı kırpıyordu
            bool olcekli = olc < 1f;
            if (olcekli)
            {
                GUI.EndGroup();
                p.position += guiAlan.position;
                GUIUtility.ScaleAroundPivot(new Vector2(olc, olc), new Vector2(p.x, p.y));
            }
            GUI.Box(p, GUIContent.none, kutu);
            satirGenislik = p.width - 48 * k;
            GUILayout.BeginArea(new Rect(p.x + 24 * k, p.y + 18 * k, p.width - 48 * k, p.height - 36 * k));
            KenarliSatir("ORMAN KOŞUSU", ziplayanBaslik, SARI, KAHVE, 3.5f * k);
            GUILayout.Space(4 * k);
            GUILayout.Label("Bilgisayarda ok tuşları ve boşluk, telefonda parmakla kaydır.   Sürüm " + Application.version, kucukYazi);   // kodlar_63: sürüm menüde görünür
            GUILayout.FlexibleSpace();
            MenuEkDugmeleri(k);
            KarakterSecici(k);
            KenarliSatir("Toplam para: " + toplamPara + (rekor > 0 ? "     Rekor: " + rekor : ""), yazi, SARI, KAHVE, 2f * k);
            GUILayout.Space(6 * k);
            if (HizliDugmeL("OYNA", Sigdir(dugme, "OYNA", satirGenislik - 40 * k), GUILayout.Height(88 * k))) durum = Durum.EtapSecim;
            GUILayout.EndArea();
            GUI.matrix = eskiMatris;
            if (olcekli) GUI.BeginGroup(guiAlan);
        }
        else if (durum == Durum.Bitti)
        {
            MedineBalonu();
            OzelBalonlar();   // kodlar_92
            bool yeniRekor = Skor >= rekor && Skor > 0;
            string ust = yeniRekor ? "YENİ REKOR!" : carpmaSebebi;
            if (Time.time - bittiZaman < 1.4f)
            {
                // önce sadece karakterin yüzü ve ne olduğu görünür
                Kenarli(new Rect(0, 30 * k, W, 90 * k), ust, Sigdir(ziplayanBaslik, ust, W), yeniRekor ? SARI : new Color(1f, 0.45f, 0.35f), KAHVE, 3.5f * k);
            }
            else
            {
                Rect p = YanPanel(Mathf.Min(H - 40 * k, 500 * k));
                GUI.Box(p, GUIContent.none, kutu);
                satirGenislik = p.width - 48 * k;
            GUILayout.BeginArea(new Rect(p.x + 24 * k, p.y + 18 * k, p.width - 48 * k, p.height - 36 * k));
                KenarliSatir(ust, yeniRekor ? ziplayanBaslik : baslik, yeniRekor ? SARI : new Color(1f, 0.55f, 0.45f), KAHVE, 3.5f * k);
                KenarliSatir("Skor: " + Skor, baslik, Color.white, KOYU, 3f * k);
                if (Etapta)
                {
                    GUILayout.Label(EtapBasligi + ": " + AktifEtap.ad + "\n%" + Mathf.FloorToInt(Mathf.Clamp01(mesafe / AktifEtap.uzunluk) * 100) + " tamamlandı, para: " + para + "/" + AktifEtap.hedefPara, yazi);
                }
                else
                {
                    GUILayout.Label(Mathf.FloorToInt(mesafe) + " metre koştun, " + para + " para topladın.", yazi);
                    KenarliSatir("Rekor: " + rekor, yazi, SARI, KAHVE, 2f * k);
                }
                GUILayout.FlexibleSpace();
                if (!AliBabaBolumu) KarakterSecici(k);   // kodlar_92: özel bölümde koşan hep Ali Baba
                GUILayout.BeginHorizontal();
                float solG = (p.width - 60 * k) * 0.38f, sagG = (p.width - 48 * k) - solG - 8 * k;
                if (HizliDugmeL("ETAPLAR", Sigdir(okDugme, "ETAPLAR", solG - 30 * k), GUILayout.Height(80 * k), GUILayout.Width(solG))) EtapSecimeGit();
                string td = Etapta ? "TEKRAR DENE" : "TEKRAR OYNA";
                if (HizliDugmeL(td, Sigdir(dugme, td, sagG - 36 * k), GUILayout.Height(80 * k)))
                { if (Etapta) EtapBaslat(etapNo); else Basla(); }
                GUILayout.EndHorizontal();
                GUILayout.EndArea();
            }
        }
        else if (durum == Durum.EtapSecim) EtapSecimEkrani(k, W, H, genis, pw);
        else if (EkEkranMi) EkEkran(k, W, H, genis, pw);
        else if (durum == Durum.EtapBitti)
        {
            MedineBalonu();
            OzelBalonlar();   // kodlar_92
            float gec = Time.time - etapBitisZaman;
            if (gec < 1.3f)
            {
                string bas = "BİTİŞ!";
                Kenarli(new Rect(0, 30 * k, W, 90 * k), bas, Sigdir(ziplayanBaslik, bas, W), SARI, KAHVE, 3.5f * k);
            }
            else
            {
                Rect p = YanPanel(Mathf.Min(H - 40 * k, 520 * k));
                GUI.Box(p, GUIContent.none, kutu);
                satirGenislik = p.width - 48 * k;
                GUILayout.BeginArea(new Rect(p.x + 24 * k, p.y + 18 * k, p.width - 48 * k, p.height - 36 * k));
                KenarliSatir(EtapBasligi + " TAMAMLANDI!", ziplayanBaslik, SARI, KAHVE, 3.5f * k);
                KenarliSatir(AktifEtap.ad, yazi, Color.white, KOYU, 2f * k);
                Rect yr = GUILayoutUtility.GetRect(p.width - 48 * k, 92 * k);
                YildizlariCiz(yr, etapYildiz, 84 * k, etapBitisZaman + 1.5f);
                GUILayout.Label(para + " para topladın   +" + etapBonus + " bonus para" + (AliBabaBolumu ? "\nÖZEL BÖLÜM: hepsi 2 KAT! (+" + (para + etapBonus) * 2 + ")" : ""), yazi);
                KenarliSatir("Toplam para: " + toplamPara, yazi, SARI, KAHVE, 2f * k);
                if (yeniEtapAcildi) KenarliSatir("Yeni etap açıldı: " + etaplar[etapNo + 1].ad + "!", yazi, new Color(0.6f, 1f, 0.6f), KOYU, 2f * k);
                if (ozelYeniAcildi) KenarliSatir("ÖZEL BÖLÜM AÇILDI: ALİ BABA'NIN KAÇIŞI!", yazi, SARI, KAHVE, 2f * k);
                GUILayout.FlexibleSpace();
                GUILayout.BeginHorizontal();
                float solG = (p.width - 60 * k) * 0.38f, sagG = (p.width - 48 * k) - solG - 8 * k;
                if (HizliDugmeL("ETAPLAR", Sigdir(okDugme, "ETAPLAR", solG - 30 * k), GUILayout.Height(80 * k), GUILayout.Width(solG))) EtapSecimeGit();
                int sonraki = SonrakiEtap();
                string sd = AliBabaBolumu ? "KALDIĞIN ETAP" : sonraki >= 0 ? "SONRAKİ ETAP" : "SONSUZ KOŞU";
                if (HizliDugmeL(sd, Sigdir(dugme, sd, sagG - 36 * k), GUILayout.Height(80 * k))) EtapBaslat(sonraki);
                GUILayout.EndHorizontal();
                GUILayout.EndArea();
            }
        }
        else if (durum == Durum.Duraklat)
        {
            Rect kucuk = new Rect((W - pw) / 2, (H - 290 * k) / 2, pw, 290 * k);
            GUI.Box(kucuk, GUIContent.none, kutu);
            satirGenislik = kucuk.width - 48 * k;
            GUILayout.BeginArea(new Rect(kucuk.x + 24 * k, kucuk.y + 20 * k, kucuk.width - 48 * k, kucuk.height - 40 * k));
            KenarliSatir("DURAKLATILDI", baslik, SARI, KAHVE, 3.5f * k);
            GUILayout.FlexibleSpace();
            if (HizliDugmeL("DEVAM ET", dugme, GUILayout.Height(90 * k))) durum = Durum.Oyun;
            GUILayout.EndArea();
        }
        YeniHud(k, W, H);
        EkHud(k, W, H);
    }

    // Etap kartları: açık etaplar yeşil, kilitliler gri; altta sonsuz koşu ve geri düğmesi
    void EtapSecimEkrani(float k, float W, float H, bool genis, float pw)
    {
        float gen = genis ? Mathf.Min(W * 0.5f, 700 * k) : pw;
        float yuk = Mathf.Min(H - 40 * k, 600 * k);
        Rect p = genis ? new Rect(30 * k, (H - yuk) / 2, gen, yuk) : new Rect((W - gen) / 2, H - yuk - 20 * k, gen, yuk);
        GUI.Box(p, GUIContent.none, kutu);
        float ic = 22 * k;
        var bas = new GUIStyle(baslik) { fontSize = Mathf.RoundToInt(50 * k) };
        Kenarli(new Rect(p.x, p.y + 10 * k, p.width, 64 * k), "ETAPLAR", Sigdir(bas, "ETAPLAR", p.width - 40 * k), SARI, KAHVE, 3.5f * k);
        // toplam para
        var pst = new GUIStyle(yazi) { alignment = TextAnchor.MiddleLeft, fontSize = Mathf.RoundToInt(24 * k) };
        GUI.DrawTexture(new Rect(p.x + ic, p.y + 82 * k, 34 * k, 34 * k), tParaIkon);
        Kenarli(new Rect(p.x + ic + 42 * k, p.y + 80 * k, 300 * k, 38 * k), toplamPara.ToString(), pst, SARI, KAHVE, 2f * k);

        int sutun = 3, satir = Mathf.CeilToInt(etaplar.Length / (float)sutun);
        float alanY = p.y + 126 * k, altBosluk = 110 * k;
        float kg = (p.width - ic * 2 - (sutun - 1) * 12 * k) / sutun;
        float kh = Mathf.Min(150 * k, (p.height - (alanY - p.y) - altBosluk - (satir - 1) * 12 * k) / satir);
        int acik = AcikEtap;
        var noSt = new GUIStyle(yazi) { fontSize = Mathf.RoundToInt(30 * k) };
        var adSt = new GUIStyle(yazi) { fontSize = Mathf.RoundToInt(17 * k), fontStyle = FontStyle.Bold };
        for (int i = 0; i < etaplar.Length; i++)
        {
            int sx = i % sutun, sy = i / sutun;
            var r = new Rect(p.x + ic + sx * (kg + 12 * k), alanY + sy * (kh + 12 * k), kg, kh);
            bool kilitli = etaplar[i].aliBaba ? !OzelBolumAcik : i > acik && !etaplar[i].ozel;   // özel etap (Zirve) hep açık; Ali Baba bölümü 5 etaptan sonra
            if (HizliDugme(r, GUIContent.none, kilitli ? kartKilit : kart) && !kilitli) EtapBaslat(i);
            Kenarli(new Rect(r.x, r.y + kh * 0.02f, r.width, kh * 0.26f), (i + 1).ToString(), noSt, kilitli ? new Color(0.8f, 0.82f, 0.85f) : Color.white, KOYU, 2.5f * k);
            Kenarli(new Rect(r.x + 4 * k, r.y + kh * 0.28f, r.width - 8 * k, kh * 0.2f), etaplar[i].ad.ToUpper(), Sigdir(adSt, etaplar[i].ad.ToUpper(), r.width - 8 * k), Color.white, KOYU, 1.5f * k);
            Rect yr = new Rect(r.x, r.y + kh * 0.66f, r.width, kh * 0.3f);   // kodlar_75: yazılar üst üste binmesin
            var hs = new GUIStyle(adSt) { fontSize = Mathf.RoundToInt(14 * k), fontStyle = FontStyle.Normal };
            Kenarli(new Rect(r.x, r.y + kh * 0.49f, r.width, kh * 0.16f), etaplar[i].aliBaba ? "ÖZEL BÖLÜM  2 KAT" : "hedef " + etaplar[i].hedefPara + " para", hs, SARI, KAHVE, 1f * k);
            if (kilitli) Kenarli(yr, etaplar[i].aliBaba ? OZEL_ACILMA + " ETABI BİTİR" : "KİLİTLİ", Sigdir(adSt, OZEL_ACILMA + " ETABI BİTİR", r.width - 8 * k), new Color(0.85f, 0.87f, 0.9f), KOYU, 1.5f * k);
            else YildizlariCiz(yr, EtapYildizi(i), Mathf.Min(kh * 0.26f, kg * 0.26f));
        }
        float by = p.y + p.height - altBosluk + 14 * k;
        float g1 = (p.width - ic * 2) * 0.32f, g2 = (p.width - ic * 2) * 0.65f;
        if (HizliDugme(new Rect(p.x + ic, by, g1, 78 * k), "GERİ", Sigdir(okDugme, "GERİ", g1 - 30 * k))) durum = Durum.Menu;
        if (HizliDugme(new Rect(p.x + ic + (p.width - ic * 2) * 0.35f, by, g2, 78 * k), "SONSUZ KOŞU", Sigdir(dugme, "SONSUZ KOŞU", g2 - 36 * k))) EtapBaslat(-1);
    }

    void KarakterSecici(float k)
    {
        if (karakterListesi.Count < 2) return;
        GUILayout.BeginHorizontal();
        if (HizliDugmeL("<", okDugme, GUILayout.Width(80 * k), GUILayout.Height(66 * k))) KarakterDegistir(-1);
        Rect r = GUILayoutUtility.GetRect(new GUIContent(KarakterAdi), yazi, GUILayout.Height(66 * k), GUILayout.ExpandWidth(true));
        var adStil = new GUIStyle(yazi) { fontSize = Mathf.RoundToInt(32 * k) };
        Kenarli(r, KarakterAdi, adStil, Color.white, KOYU, 2.5f * k);
        if (HizliDugmeL(">", okDugme, GUILayout.Width(80 * k), GUILayout.Height(66 * k))) KarakterDegistir(1);
        GUILayout.EndHorizontal();
        GUILayout.Space(8 * k);
    }
}
