using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// ORMAN KOŞUSU - kodlar_47: bu türün vazgeçilmezleri
//  1) DEVAM ET: çarpınca anahtarla koşuya devam (her seferinde 2 katı anahtar ister). Anahtarlar yolda, kutularda, markette
//  2) HARF AVI: her gün yeni bir kelime; harfleri yoldan topla, kelime bitince gizemli kutu + para
//  3) GİZEMLİ KUTU: yolda ya da HAZİNE'den; açınca para, anahtar, kaykay, takviye, şapka çıkar
//  4) KAYKAY KOLEKSİYONU: kendi kaykayın ve kaykay hakların; ÇİFT DOKUN ya da K tuşu ile istediğin an kullan
//  5) KÜTÜK KÖPRÜLER: rampadan çıkılan yüksek kütük yollar, üstünde altınlar
//  6) BAŞLANGIÇ TAKVİYESİ (uçarak başla, T tuşu) ve görevlerle büyüyen kalıcı SKOR ÇARPANI
//  7) İLK OYUNDA ÖĞRETİCİ ve AYARLAR ekranı (ses, müzik, grafik, kamera)
//  8) SEZONLAR: sonsuz koşu mevsime göre değişir, her sezon bir şapka hediye
public partial class OrmanOyunu
{
    bool yeniHazir;
    Material mAnahtar, mHarfKart, mGizemli, mGizemliSerit, mKopruYosun, mKopruTahta;
    Font harfFont;

    void YeniKur()
    {
        mAnahtar = Parla(Mat(null, new Color(1f, 0.8f, 0.18f), 0.9f), new Color(0.55f, 0.38f, 0.02f));
        if (mAnahtar.HasProperty("_Metallic")) mAnahtar.SetFloat("_Metallic", 0.6f);
        mHarfKart = Parla(Mat(null, new Color(0.55f, 0.28f, 0.95f), 0.6f), new Color(0.3f, 0.1f, 0.6f));
        mGizemli = Parla(Mat(null, new Color(0.22f, 0.45f, 1f), 0.6f), new Color(0.05f, 0.14f, 0.45f));
        mGizemliSerit = Parla(Mat(null, new Color(1f, 0.85f, 0.2f), 0.8f), new Color(0.45f, 0.32f, 0.02f));
        mKopruYosun = Mat(null, new Color(0.36f, 0.66f, 0.26f), 0.1f);
        mKopruTahta = Mat(null, new Color(0.62f, 0.42f, 0.24f), 0.15f);
        if (mKabuk != null && mKabuk.mainTexture != null) { mKopruTahta.mainTexture = mKabuk.mainTexture; mKopruTahta.mainTextureScale = new Vector2(1f, 3f); }
        try { harfFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { harfFont = null; }
        if (harfFont == null) { try { harfFont = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { harfFont = null; } }
        // ilk açılışta küçük bir başlangıç hediyesi
        if (!PlayerPrefs.HasKey("anahtar")) PlayerPrefs.SetInt("anahtar", 1);
        if (!PlayerPrefs.HasKey("kaykay_hak")) PlayerPrefs.SetInt("kaykay_hak", 2);
        if (!PlayerPrefs.HasKey("takviye")) PlayerPrefs.SetInt("takviye", 1);
        Screen.sleepTimeout = SleepTimeout.NeverSleep;   // telefonda oyun sırasında ekran kararmasın
        if (Application.isMobilePlatform && !PlayerPrefs.HasKey("ay_kalite")) PlayerPrefs.SetInt("ay_kalite", 1);   // telefonda ilk açılış: ORTA kalite (kodlar_89: telefonda bilgisayar kalite seviyeleri kullanılmaz)
        AyarlariYukle();
        KaykayMalzemeleri();
        KaykayRengiUygula();
        SezonKontrol();
        GuncelleKur();   // telefonda yeni sürüm kontrolü (OrmanGuncelle.cs)
        YilbasiKur();    // kodlar_77: yılbaşı, sezon avı, orman dostları (OrmanYilbasi.cs)
        yeniHazir = true;
    }

    void YeniSifirla()
    {
        foreach (var p in platformlar) if (p.t != null) Destroy(p.t.gameObject);
        platformlar.Clear();
        sonPlatformZ = -999f;
        kopruDuyurdu = false;
        harfTutucular.Clear();
        zeminY = 0f;
        devamSayisi = 0;
        if (durum == Durum.DevamSor) durum = Durum.Oyun;
        YilbasiSifirla();
        MaceraSifirla();
    }

    void YeniBasla()
    {
        devamSayisi = 0;
        OgreticiBasla();
        KaykayRengiUygula();
        YilbasiBasla();
        MaceraBasla();
    }

    void YeniIlerlet(float dt)
    {
        if (!yeniHazir) return;
        // harf kartları ve kutu işaretleri hep kameraya bakar
        for (int i = harfTutucular.Count - 1; i >= 0; i--)
        {
            var h = harfTutucular[i];
            if (h == null) { harfTutucular.RemoveAt(i); continue; }
            if (kam != null) h.rotation = Quaternion.LookRotation(h.position - kam.transform.position);
        }
        // geride kalan köprüler silinir
        for (int i = platformlar.Count - 1; i >= 0; i--)
            if (platformlar[i].z1 < pz - 25f) { if (platformlar[i].t != null) Destroy(platformlar[i].t.gameObject); platformlar.RemoveAt(i); }
        // devam sorusunun süresi
        if (durum == Durum.DevamSor && Time.unscaledTime - devamBas > DEVAM_SURE) DevamReddet();
        if (GeriTusu())   // telefonun geri tuşu (bilgisayarda Esc): menü ekranlarından ana menüye döner
        {
            if (EkEkranMi || durum == Durum.EtapSecim) durum = Durum.Menu;
            else if (durum == Durum.DevamSor) DevamReddet();
        }
        SimgeIlerlet();
        MenuDizisi(dt);
        GuncelleIlerlet();
        YilbasiIlerlet(dt);
        MaceraIlerlet(dt);
        if (durum == Durum.Oyun)
        {
            OgreticiIlerlet();
            KaykayEtkileri(dt);
            YeniTuslar();
        }
    }

    // ================================================================ yeni toplananlar: anahtar, harf, gizemli kutu
    bool YeniToplanir(Tur t) => t == Tur.Anahtar || t == Tur.Harf || t == Tur.Kutu || t == Tur.Jeton;

    readonly List<Transform> harfTutucular = new List<Transform>();

    void YeniNesneYap(Nesne n)
    {
        if (n.tur == Tur.Jeton) { JetonYap(n); return; }   // sezon avı jetonu (OrmanYilbasi.cs)
        var t = n.go.transform;
        n.y = 1.0f;
        if (n.tur == Tur.Anahtar)
        {
            // halka, sap ve dişler
            Parca(PrimitiveType.Cylinder, t, new Vector3(0, 0.22f, 0), new Vector3(0.36f, 0.04f, 0.36f), mAnahtar, new Vector3(90, 0, 0));
            Golgesiz(Parca(PrimitiveType.Cylinder, t, new Vector3(0, 0.22f, 0), new Vector3(0.18f, 0.05f, 0.18f), mHarfKart, new Vector3(90, 0, 0)));
            Parca(PrimitiveType.Cube, t, new Vector3(0, -0.1f, 0), new Vector3(0.08f, 0.5f, 0.06f), mAnahtar);
            Parca(PrimitiveType.Cube, t, new Vector3(0.08f, -0.28f, 0), new Vector3(0.14f, 0.06f, 0.06f), mAnahtar);
            Parca(PrimitiveType.Cube, t, new Vector3(0.07f, -0.16f, 0), new Vector3(0.1f, 0.05f, 0.06f), mAnahtar);
        }
        else if (n.tur == Tur.Harf)
        {
            string harf = HarfLazim ? BugununKelimesi.Substring(HarfIlerleme, 1) : "?";
            n.go.name = "Harf_" + harf;
            var tut = new GameObject("HarfKarti").transform;
            tut.SetParent(t, false);
            Golgesiz(Parca(PrimitiveType.Cube, tut, Vector3.zero, new Vector3(0.78f, 0.78f, 0.06f), mHarfKart));
            Golgesiz(Parca(PrimitiveType.Cube, tut, new Vector3(0, 0, 0.01f), new Vector3(0.9f, 0.9f, 0.04f), mGizemliSerit));
            Yazi3B(tut, harf, 0.62f, Color.white, new Vector3(0, 0.02f, -0.05f));
            harfTutucular.Add(tut);
        }
        else   // gizemli kutu
        {
            Parca(PrimitiveType.Cube, t, Vector3.zero, Vector3.one * 0.62f, mGizemli);
            Golgesiz(Parca(PrimitiveType.Cube, t, Vector3.zero, new Vector3(0.66f, 0.66f, 0.14f), mGizemliSerit));
            Golgesiz(Parca(PrimitiveType.Cube, t, Vector3.zero, new Vector3(0.14f, 0.66f, 0.66f), mGizemliSerit));
            Parca(PrimitiveType.Sphere, t, new Vector3(-0.1f, 0.36f, 0), new Vector3(0.2f, 0.12f, 0.12f), mGizemliSerit);
            Parca(PrimitiveType.Sphere, t, new Vector3(0.1f, 0.36f, 0), new Vector3(0.2f, 0.12f, 0.12f), mGizemliSerit);
            var tut = new GameObject("Soru").transform;
            tut.SetParent(t, false);
            tut.localPosition = new Vector3(0, 0.78f, 0);
            Yazi3B(tut, "?", 0.55f, new Color(1f, 0.9f, 0.3f), Vector3.zero);
            harfTutucular.Add(tut);
        }
    }

    // Dünyada duran yazı (harf avı için). Font bulunamazsa yazı çıkmaz, kart yine görünür.
    void Yazi3B(Transform ebeveyn, string s, float boy, Color renk, Vector3 yer)
    {
        if (harfFont == null) return;
        var g = new GameObject("Yazi");
        g.transform.SetParent(ebeveyn, false);
        g.transform.localPosition = yer;
        var tm = g.AddComponent<TextMesh>();
        tm.font = harfFont;
        tm.text = s;
        tm.fontSize = 96;
        tm.characterSize = boy * 10f / 96f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.fontStyle = FontStyle.Bold;
        tm.color = renk;
        var mr = g.GetComponent<MeshRenderer>();
        mr.sharedMaterial = harfFont.material;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void YeniTopla(Nesne n, Vector3 nerede)
    {
        if (n.tur == Tur.Jeton) { JetonAl(nerede); return; }
        if (n.tur == Tur.Anahtar)
        {
            Anahtar += 1;
            Cal(sKasa, 0.7f, 1.2f);
            KivilcimAt(nerede, mAnahtar, 14, 3.5f, 0.12f, true, 0.6f);
            Duyur("ANAHTAR! (" + Anahtar + ")", SARI);
        }
        else if (n.tur == Tur.Harf) HarfAl(nerede);
        else
        {
            KutuSayisi += 1;
            Cal(sGorev, 0.6f, 1.1f);
            KivilcimAt(nerede, mGizemli, 12, 3.5f, 0.12f, true, 0.6f);
            KivilcimAt(nerede, mGizemliSerit, 10, 3.5f, 0.1f, true, 0.6f);
            Duyur("GİZEMLİ KUTU! HAZİNE'DE AÇ", new Color(0.6f, 0.8f, 1f));
        }
    }

    // Sıra üretilirken (SiraUret çağırır): bazen köprü kurar, bazen sıranın arkasına anahtar / harf / kutu koyar
    bool YeniSira(float z)
    {
        if (!yeniHazir) return false;
        if (ogreticiAdim >= 0)   // öğretici sürerken engel yok, sadece para
        {
            int ps = Random.Range(-1, 2);
            for (int i = 0; i < 5; i++) NesneYap(ToplanacakTur(), ps * SERIT, z + i * 2.4f);
            return true;
        }
        if (z < 60f) return false;
        if (MaceraSira(z)) return true;   // kodlar_79: boss, maden vagonu, teleferik (OrmanMacera.cs)
        if (!NehirTema && !DagEtabi && ogreticiAdim < 0 && z > 120f && z - sonPlatformZ > 80f && Random.value < 0.14f && !(Etapta && bitisKuruldu))
        {
            PlatformSirasi(z);
            return true;
        }
        float r = Random.value, ez = z - 5f;
        int s = Random.Range(-1, 2);
        if (HarfLazim && !YoldaHarfVar() && r < 0.09f) NesneYap(Tur.Harf, s * SERIT, ez);
        else if (r >= 0.09f && r < 0.105f) NesneYap(Tur.Anahtar, s * SERIT, ez);
        else if (r >= 0.105f && r < 0.12f) NesneYap(Tur.Kutu, s * SERIT, ez);
        SezonJetonSirasi(z);
        return false;
    }

    bool YoldaHarfVar()
    {
        foreach (var n in nesneler) if (n.tur == Tur.Harf && !n.alindi) return true;
        return false;
    }

    // ================================================================ 1) DEVAM ET (anahtarla)
    const float DEVAM_SURE = 5f;
    Tur devamTur;
    Nesne devamNesne;
    float devamBas;
    int devamSayisi;

    int Anahtar
    {
        get => PlayerPrefs.GetInt("anahtar", 0);
        set { PlayerPrefs.SetInt("anahtar", Mathf.Max(0, value)); PlayerPrefs.Save(); }
    }
    int DevamBedeli => 1 << Mathf.Min(devamSayisi, 4);   // 1, 2, 4, 8, 16

    // Çarpınca çağrılır: anahtar yetiyorsa koşu bitmez, "devam?" sorulur
    bool DevamSorulsun(Nesne n)
    {
        if (!yeniHazir || Anahtar < DevamBedeli) return false;
        devamTur = n.tur; devamNesne = n; devamBas = Time.unscaledTime;
        durum = Durum.DevamSor;
        Time.timeScale = 1f; yavasBitis = -1f;
        sarsinti = 0.3f;
        Cal(sCarp, 0.8f);
        KivilcimAt(new Vector3(px, py + 1.2f, pz + 0.3f), mKivilcim, 12, 4f, 0.13f, true, 0.6f);
        return true;
    }

    static bool EngelMi(Tur t) =>
        t == Tur.Kutuk || t == Tur.Dal || t == Tur.Kaya || t == Tur.Dere || t == Tur.Kozalak || t == Tur.Ayi ||
        t == Tur.YuvarlananKaya || t == Tur.YuvarlananKutuk || t == Tur.DevrilenAgac || t == Tur.Girdap;

    void DevamEt()
    {
        if (durum != Durum.DevamSor) return;
        int bedel = DevamBedeli;
        if (Anahtar < bedel) { DevamReddet(); return; }
        Anahtar -= bedel;
        devamSayisi++;
        for (int i = nesneler.Count - 1; i >= 0; i--)
        {
            var n = nesneler[i];
            if (n == devamNesne || (EngelMi(n.tur) && n.z > pz - 3f && n.z < pz + 28f)) { Destroy(n.go); nesneler.RemoveAt(i); }
        }
        devamNesne = null;
        vy = 0f; kayma = 0f;
        dokunulmaz = 3f;
        durum = Durum.Oyun;
        Cal(sGuc, 0.7f, 1.1f);
        KivilcimAt(new Vector3(px, py + 1f, pz), mAnahtar, 18, 4f, 0.13f, true, 0.8f);
        Duyur("DEVAM! " + bedel + " ANAHTAR KULLANDIN", SARI);
    }

    void DevamReddet()
    {
        if (durum != Durum.DevamSor) return;
        var n = devamNesne;
        devamNesne = null;
        durum = Durum.Oyun;
        Bitir(devamTur, n != null && nesneler.Contains(n) ? n : null);
    }

    // ================================================================ 2) HARF AVI
    static readonly string[] KELIMELER = { "ORMAN", "KOZALAK", "SİNCAP", "GEYİK", "MANTAR", "KAYKAY", "ALİBABA", "MEDİNE", "BEKÇİ", "ÇINAR", "ELMA", "TAVŞAN", "KELEBEK", "ZİRVE" };
    static string BugununKelimesi
    {
        get { var d = System.DateTime.Now; return KELIMELER[(d.DayOfYear + d.Year * 7) % KELIMELER.Length]; }
    }
    static int HarfIlerleme
    {
        get => PlayerPrefs.GetString("harf_gun", "") == GunAnahtari(0) ? PlayerPrefs.GetInt("harf_ilerleme", 0) : 0;
        set { PlayerPrefs.SetString("harf_gun", GunAnahtari(0)); PlayerPrefs.SetInt("harf_ilerleme", value); PlayerPrefs.Save(); }
    }
    static bool HarfLazim => HarfIlerleme < BugununKelimesi.Length;

    void HarfAl(Vector3 nerede)
    {
        KivilcimAt(nerede, mHarfKart, 14, 3.5f, 0.12f, true, 0.6f);
        if (!HarfLazim) { para += 5; Cal(sElma, 0.5f); return; }
        string kelime = BugununKelimesi;
        int i = HarfIlerleme + 1;
        HarfIlerleme = i;
        Cal(sGorev, 0.55f, 1f + 0.05f * i);
        if (i < kelime.Length) { Duyur("HARF: " + kelime.Substring(0, i) + "  (" + i + "/" + kelime.Length + ")", new Color(0.8f, 0.6f, 1f)); return; }
        // kelime tamam: ödül
        KutuSayisi += 1;
        toplamPara += 250;
        PlayerPrefs.SetInt("toplam_para", toplamPara);
        PlayerPrefs.Save();
        Cal(sFanfar, 0.6f, 1.1f);
        KivilcimAt(nerede, mHarfKart, 24, 5f, 0.14f, true, 0.9f);
        KivilcimAt(nerede, mKivilcim, 20, 5f, 0.12f, true, 0.9f);
        Duyur("KELİME TAMAM: " + kelime + "!  +1 GİZEMLİ KUTU  +250 PARA", SARI);
    }

    // Ekranın sağında bugünün kelimesi: toplanan harfler sarı, kalanlar gri
    void HarfAviHud(float k, float W, float y)
    {
        string kelime = BugununKelimesi;
        int ilerleme = HarfIlerleme;
        float kutu = 30 * k, bosluk = 4 * k;
        float gen = kelime.Length * (kutu + bosluk) + 16 * k;
        Rect r = new Rect(W - 14 * k - gen, y, gen, kutu + 12 * k);
        DuzKutu(r, new Color(0.02f, 0.12f, 0.18f, 0.6f));
        var st = new GUIStyle(yazi) { fontSize = Mathf.RoundToInt(20 * k) };
        for (int i = 0; i < kelime.Length; i++)
        {
            var hr = new Rect(r.x + 8 * k + i * (kutu + bosluk), r.y + 6 * k, kutu, kutu);
            bool alindi = i < ilerleme;
            DuzKutu(hr, alindi ? new Color(0.62f, 0.32f, 0.98f, 0.95f) : new Color(0.3f, 0.35f, 0.4f, 0.6f));
            Kenarli(hr, kelime.Substring(i, 1), st, alindi ? SARI : new Color(0.75f, 0.8f, 0.85f), KOYU, 1.5f * k);
        }
    }

    // ================================================================ 3) GİZEMLİ KUTU
    static int KutuSayisi
    {
        get => PlayerPrefs.GetInt("gizemli_kutu", 0);
        set { PlayerPrefs.SetInt("gizemli_kutu", Mathf.Max(0, value)); PlayerPrefs.Save(); }
    }
    float kutuAcZaman = -10f;
    string kutuSonuc = "";

    void KutuAc()
    {
        if (KutuSayisi <= 0 || Time.unscaledTime - kutuAcZaman < 1.3f) return;
        KutuSayisi -= 1;
        kutuAcZaman = Time.unscaledTime;
        float r = Random.value;
        if (r < 0.38f)
        {
            int p = Random.Range(10, 51) * 10;
            toplamPara += p; PlayerPrefs.SetInt("toplam_para", toplamPara);
            kutuSonuc = "+" + p + " PARA";
        }
        else if (r < 0.58f)
        {
            int a = Random.value < 0.2f ? 3 : 1;
            Anahtar += a;
            kutuSonuc = "+" + a + " ANAHTAR";
        }
        else if (r < 0.73f)
        {
            KaykayHak += 2;
            kutuSonuc = "+2 KAYKAY HAKKI";
        }
        else if (r < 0.83f)
        {
            Takviye += 1;
            kutuSonuc = "+1 BAŞLANGIÇ TAKVİYESİ";
        }
        else if (r < 0.94f)
        {
            var yok = new List<KaykayModel>();
            foreach (var m in kaykaylar) if (!KaykaySahip(m)) yok.Add(m);
            if (yok.Count > 0)
            {
                var m = yok[Random.Range(0, yok.Count)];
                PlayerPrefs.SetInt("al_" + m.id, 1);
                kutuSonuc = "YENİ KAYKAY: " + m.ad.ToUpper() + "!";
            }
            else { toplamPara += 800; PlayerPrefs.SetInt("toplam_para", toplamPara); kutuSonuc = "+800 PARA"; }
        }
        else
        {
            var yok = new List<Urun>();
            foreach (var u in sapkalar) if (u.fiyat > 0 && !Sahip(u)) yok.Add(u);
            if (yok.Count > 0)
            {
                var u = yok[Random.Range(0, yok.Count)];
                PlayerPrefs.SetInt("al_" + u.id, 1);
                kutuSonuc = "YENİ ŞAPKA: " + u.ad.ToUpper() + "!";
            }
            else { toplamPara += 600; PlayerPrefs.SetInt("toplam_para", toplamPara); kutuSonuc = "+600 PARA"; }
        }
        PlayerPrefs.Save();
        Cal(sGorev, 0.6f, 0.9f);
    }

    // ================================================================ 4) KAYKAY KOLEKSİYONU ve kaykay hakkı
    class KaykayModel { public string id, ad, guc; public int fiyat; public Color renk, isik; }
    static readonly KaykayModel[] kaykaylar =
    {
        new KaykayModel { id = "kk_klasik", ad = "Klasik Kaykay", guc = "Bir çarpmaya dayanır", fiyat = 0, renk = new Color(0.85f, 0.35f, 0.2f), isik = Color.black },
        new KaykayModel { id = "kk_alev", ad = "Alevli Kaykay", guc = "Arkasında alev izi, süresi 5 sn uzun", fiyat = 600, renk = new Color(1f, 0.3f, 0.05f), isik = new Color(1.2f, 0.35f, 0.02f) },
        new KaykayModel { id = "kk_yaprak", ad = "Yaprak Kaykay", guc = "Yakındaki paraları kendine çeker", fiyat = 800, renk = new Color(0.3f, 0.8f, 0.25f), isik = new Color(0.1f, 0.4f, 0.05f) },
        new KaykayModel { id = "kk_ucan", ad = "Uçan Kaykay", guc = "Çok daha yükseğe zıplatır", fiyat = 1000, renk = new Color(0.3f, 0.9f, 1f), isik = new Color(0.2f, 1.2f, 1.5f) },
        new KaykayModel { id = "kk_altin", ad = "Altın Kaykay", guc = "Üstündeyken paralar 2 kat", fiyat = 1500, renk = new Color(1f, 0.8f, 0.15f), isik = new Color(0.5f, 0.35f, 0.02f) },
    };
    Material[] mKaykaylar;
    float kaykayIzSayac;

    static string SeciliKaykay => PlayerPrefs.GetString("secili_kaykay", "kk_klasik");
    static bool KaykaySahip(KaykayModel m) => m.fiyat == 0 || PlayerPrefs.GetInt("al_" + m.id, 0) == 1;
    static int KaykayHak
    {
        get => PlayerPrefs.GetInt("kaykay_hak", 0);
        set { PlayerPrefs.SetInt("kaykay_hak", Mathf.Max(0, value)); PlayerPrefs.Save(); }
    }
    float KaykayEkSure => SeciliKaykay == "kk_alev" ? 5f : 0f;
    bool AltinKaykay => kaykay > 0f && SeciliKaykay == "kk_altin";
    float ZiplamaCarpani => kaykay > 0f && SeciliKaykay == "kk_ucan" ? 1.3f : 1f;

    void KaykayMalzemeleri()
    {
        mKaykaylar = new Material[kaykaylar.Length];
        for (int i = 0; i < kaykaylar.Length; i++)
        {
            var m = kaykaylar[i];
            mKaykaylar[i] = m.isik.maxColorComponent > 0.01f ? Parla(Mat(null, m.renk, 0.7f), m.isik) : Mat(null, m.renk, 0.4f);
            if (m.id == "kk_altin" && mKaykaylar[i].HasProperty("_Metallic")) mKaykaylar[i].SetFloat("_Metallic", 0.7f);
        }
    }

    void KaykayRengiUygula()
    {
        if (kaykayGorsel == null || kaykayGorsel.childCount == 0 || mKaykaylar == null) return;
        int sec = 0;
        for (int i = 0; i < kaykaylar.Length; i++) if (kaykaylar[i].id == SeciliKaykay) sec = i;
        var r = kaykayGorsel.GetChild(0).GetComponent<Renderer>();
        if (r != null) r.sharedMaterial = mKaykaylar[sec];
    }

    void KaykayKullan()
    {
        if (durum != Durum.Oyun || kaykay > 0f || ucmaSure > 0f || NehirTema) return;
        if (KaykayHak <= 0) { Duyur("KAYKAY HAKKIN YOK (HAZİNE'DEN AL)", new Color(1f, 0.6f, 0.4f)); return; }
        KaykayHak -= 1;
        kaykay = KaykaySuresi;
        Cal(sGuc, 0.6f, 0.85f);
        KivilcimAt(new Vector3(px, 0.3f, pz), mTahta, 10, 3.5f, 0.12f, true, 0.6f);
        Duyur("KAYKAY! BİR ÇARPMAYA DAYANIR", new Color(1f, 0.65f, 0.45f));
        OgreticiOlay(3);
    }

    // Seçili kaykayın gücü (kaykaydayken her kare)
    void KaykayEtkileri(float dt)
    {
        if (kaykay <= 0f) return;
        string id = SeciliKaykay;
        if (id == "kk_yaprak")
        {
            foreach (var n in nesneler)
            {
                if (n.alindi || (n.tur != Tur.Para && n.tur != Tur.Elma)) continue;
                if (n.z > pz + 9f || n.z < pz - 1f || Mathf.Abs(n.x - px) > SERIT * 1.3f) continue;
                n.x = Mathf.Lerp(n.x, px, Mathf.Min(1f, dt * 6f));
                n.y = Mathf.Lerp(n.y, py + 0.9f, Mathf.Min(1f, dt * 6f));
            }
        }
        if (!Canli || efektKok == null || (id != "kk_alev" && id != "kk_ucan" && id != "kk_altin")) return;
        kaykayIzSayac -= dt;
        if (kaykayIzSayac > 0f) return;
        kaykayIzSayac = id == "kk_alev" ? 0.03f : 0.07f;
        Material m = id == "kk_alev" ? (mParAtes != null ? Sec(mParAtes) : mKivilcim) : id == "kk_ucan" ? (mParNeon != null ? mParNeon[0] : mKivilcim) : mAltin;
        var k = BosKivilcim(PrimitiveType.Sphere);
        k.r.sharedMaterial = m;
        k.t.position = new Vector3(px + Random.Range(-0.15f, 0.15f), py + 0.08f, pz - 0.5f);
        k.hiz = new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.2f, 0.9f), -hiz * 0.35f);
        k.olcek = Vector3.one * Random.Range(0.06f, 0.12f);
        k.omur = k.sure = 0.35f; k.yercekimi = false; k.kucul = true;
        k.t.localScale = k.olcek; k.t.gameObject.SetActive(true);
    }

    // Çift dokunma / çift tıklama: kaykayı kullan (Kaydir çağırır)
    float sonDokunma = -10f;
    bool CiftDokunma()
    {
        float t = Time.unscaledTime;
        bool cift = t - sonDokunma < 0.3f;
        sonDokunma = cift ? -10f : t;
        if (cift && KaykayHak > 0 && kaykay <= 0f) { KaykayKullan(); return true; }
        return false;
    }

    static bool GeriTusu()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        return kb != null && kb.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    // ================================================================ telefon: ekran yazıları çentik / yuvarlak köşe altında kalmasın
    Rect guiAlan;
    void OnGUI()
    {
        Rect sa = Screen.safeArea;
        if (sa.width < 10f || sa.height < 10f) sa = new Rect(0, 0, Screen.width, Screen.height);
        guiAlan = new Rect(sa.x, Screen.height - sa.yMax, sa.width, sa.height);
        kaydirmaAlani = 0;
        if (stilK < 0f && !string.IsNullOrEmpty(hataYazisi)) { HataCiz(); return; }   // kodlar_89: açılamadıysa sadece hata
        GUI.BeginGroup(guiAlan);
        try { OnGUIIc(); }
        finally { GUI.EndGroup(); }
        HataCiz();
    }

    // ================================================================ etapları sıfırlama (AYARLAR)
    float sifirlaSoru = -10f;
    void EtaplariSifirla()
    {
        if (etaplar != null) for (int i = 0; i < etaplar.Length; i++) PlayerPrefs.DeleteKey("etap_yildiz_" + i);
        PlayerPrefs.SetInt("etap_acik", 0);
        PlayerPrefs.SetInt("son_etap", 0);
        PlayerPrefs.Save();
        etapNo = 0;
        Cal(sKir, 0.5f, 1.2f);
        Duyur("ETAPLAR SIFIRLANDI: 1. ETAPTAN BAŞLA", SARI);
    }

    void YeniTuslar()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb == null) return;
        if (kb.kKey.wasPressedThisFrame) KaykayKullan();
        if (kb.tKey.wasPressedThisFrame) TakviyeKullan();
#else
        if (Input.GetKeyDown(KeyCode.K)) KaykayKullan();
        if (Input.GetKeyDown(KeyCode.T)) TakviyeKullan();
#endif
    }

    // Ekran düğmelerine dokunmak zıplama / kaydırma sayılmasın (Kaydir çağırır; ekran koordinatı, alttan yukarı)
    readonly List<Rect> dokunmaYasak = new List<Rect>();
    bool YasakBolge(Vector2 ekran)
    {
        Vector2 gui = new Vector2(ekran.x, Screen.height - ekran.y) - guiAlan.position;
        foreach (var r in dokunmaYasak) if (r.Contains(gui)) return true;
        return false;
    }

    // ================================================================ 5) KÜTÜK KÖPRÜLER (yüksek yollar)
    class Platform { public Transform t; public float x, z0, zr, z1, h; }
    readonly List<Platform> platformlar = new List<Platform>();
    float sonPlatformZ = -999f, zeminY;
    bool kopruDuyurdu;
    const float KOPRU_Y = 1.5f, RAMPA = 5f;

    void PlatformSirasi(float z)
    {
        int s = Random.Range(-1, 2);
        float L = Random.Range(26f, 36f);
        var p = new Platform { x = s * SERIT, z0 = z, zr = z + RAMPA, z1 = z + L, h = KOPRU_Y };
        p.t = new GameObject("KutukKopru").transform;
        p.t.position = new Vector3(p.x, 0, z);
        // rampa: eğik tahtalar ve altında destek
        float egim = Mathf.Atan2(p.h, RAMPA) * Mathf.Rad2Deg;
        float rboy = Mathf.Sqrt(RAMPA * RAMPA + p.h * p.h);
        Parca(PrimitiveType.Cube, p.t, new Vector3(0, p.h / 2f - 0.03f, RAMPA / 2f), new Vector3(1.5f, 0.12f, rboy), mKopruTahta, new Vector3(-egim, 0, 0));
        for (int i = 0; i < 5; i++)
            Golgesiz(Parca(PrimitiveType.Cube, p.t, new Vector3(0, p.h * (i + 0.5f) / 5f + 0.04f, RAMPA * (i + 0.5f) / 5f), new Vector3(1.52f, 0.03f, 0.12f), mKabuk, new Vector3(-egim, 0, 0)));
        Parca(PrimitiveType.Cube, p.t, new Vector3(0, p.h * 0.25f, RAMPA * 0.75f), new Vector3(1.2f, p.h * 0.5f, RAMPA * 0.5f), mKabuk);
        // dev kütük
        float uz = L - RAMPA, orta = RAMPA + uz / 2f;
        Parca(PrimitiveType.Cylinder, p.t, new Vector3(0, p.h / 2f, orta), new Vector3(1.75f, uz / 2f, p.h), mKopruTahta, new Vector3(90, 0, 0));
        Golgesiz(Parca(PrimitiveType.Cube, p.t, new Vector3(0, p.h - 0.01f, orta), new Vector3(1.0f, 0.05f, uz - 0.4f), mKopruYosun));
        var halka = mHalka != null ? mHalka : mSapka;
        Golgesiz(Parca(PrimitiveType.Cylinder, p.t, new Vector3(0, p.h / 2f, L + 0.005f), new Vector3(1.6f, 0.01f, p.h * 0.92f), halka, new Vector3(90, 0, 0)));
        if (Canli)
            for (int i = 0; i < 3; i++)
                Mantar(p.t, new Vector3(Random.value < 0.5f ? -0.82f : 0.82f, p.h * 0.45f, RAMPA + Random.Range(2f, uz - 2f)), Random.Range(0.6f, 1f));
        platformlar.Add(p);
        sonPlatformZ = p.z1;
        // üstünde altın yolu
        for (float kz = p.zr + 1.5f; kz < p.z1 - 1f; kz += 2.4f)
        {
            var e = NesneYap(Random.value < 0.06f ? Tur.Elma : Tur.Para, p.x, kz);
            e.y = p.h + 0.85f;
        }
        // diğer iki şeritte: birinde engel, birinde birkaç para
        var digerleri = new List<int> { -1, 0, 1 };
        digerleri.Remove(s);
        int a = digerleri[Random.Range(0, 2)];
        digerleri.Remove(a);
        NesneYap((Tur)Random.Range(0, 3), a * SERIT, z + L * 0.55f);
        for (int k2 = 0; k2 < 4; k2++) NesneYap(ToplanacakTur(), digerleri[0] * SERIT, z + L * 0.25f + k2 * 2.4f);
        sonrakiSira += L - 10f;   // köprünün sonuna kadar başka sıra çıkmasın
        if (!kopruDuyurdu && z - pz < 140f) { kopruDuyurdu = true; Duyur("KÜTÜK KÖPRÜ! RAMPADAN ÜSTÜNE ÇIK", new Color(0.7f, 1f, 0.5f)); }
    }

    // Oyuncunun ayağının altındaki yükseklik (köprü üstü, rampa ya da yer)
    float ZeminBul(float x, float z)
    {
        float y = TeleferikZemin(z);   // kodlar_79: teleferik halatı
        foreach (var p in platformlar)
        {
            if (Mathf.Abs(x - p.x) > 0.8f || z < p.z0 || z > p.z1) continue;
            float h = z < p.zr ? p.h * (z - p.z0) / (p.zr - p.z0) : p.h;
            if (h > y) y = h;
        }
        return y;
    }

    // Köprünün yan duvarına doğru şerit değiştirilemez (Hareket çağırır)
    bool SeritAcik(int yeni)
    {
        float x = yeni * SERIT;
        float h = Mathf.Max(ZeminBul(x, pz), ZeminBul(x, pz + 0.6f));
        return h <= py + 0.35f;
    }

    void YanCarpma()
    {
        Cal(sCarp, 0.3f, 1.6f);
        sarsinti = Mathf.Max(sarsinti, 0.12f);
        KivilcimAt(new Vector3(px, py + 0.8f, pz + 0.2f), mToz, 6, 2f, 0.2f, false, 0.4f);
    }

    // ================================================================ 6) BAŞLANGIÇ TAKVİYESİ ve SKOR ÇARPANI
    static int Takviye
    {
        get => PlayerPrefs.GetInt("takviye", 0);
        set { PlayerPrefs.SetInt("takviye", Mathf.Max(0, value)); PlayerPrefs.Save(); }
    }
    bool TakviyeOlur => durum == Durum.Oyun && !Etapta && mesafe < 120f && Takviye > 0 && ucmaSure <= 0f && ogreticiAdim < 0;

    void TakviyeKullan()
    {
        if (!TakviyeOlur) return;
        Takviye -= 1;
        ucmaSure = 6f; turbo = 6f; vy = 0f; kayma = 0f;
        Cal(sBalon, 0.7f); Cal(sGuc, 0.6f, 0.7f);
        KivilcimAt(new Vector3(px, 1f, pz), mTurbo, 18, 5f, 0.14f, false, 0.6f);
        BalonParalari();
        Duyur("UÇARAK BAŞLA! TURBO BALON", new Color(0.6f, 0.9f, 1f));
    }

    // Her 3 görevde skor çarpanı 1 artar (en çok x10)
    int SkorCarpani => 1 + Mathf.Min(9, gorevSeviye / 3);

    // ================================================================ 7) ÖĞRETİCİ ve AYARLAR
    int ogreticiAdim = -1;     // -1: kapalı; 0 şerit, 1 zıpla, 2 kay, 3 kaykay
    float ogreticiZaman;
    static readonly string[] OGRETICI_BAS = { "SAĞA - SOLA GEÇ", "ZIPLA", "KAY", "KAYKAYA BİN" };
    static readonly string[] OGRETICI_ALT = { "Ok tuşları  ←  →   ya da parmağını sağa sola kaydır", "Yukarı ok / boşluk   ya da yukarı kaydır", "Aşağı ok   ya da aşağı kaydır", "K tuşu   ya da ekrana iki kez hızlı dokun" };

    void OgreticiBasla()
    {
        ogreticiAdim = PlayerPrefs.GetInt("ogretici_tamam", 0) == 1 ? -1 : 0;
        ogreticiZaman = Time.time;
    }

    void OgreticiOlay(int tip)
    {
        if (ogreticiAdim < 0 || ogreticiAdim != tip) return;
        ogreticiAdim++;
        ogreticiZaman = Time.time;
        Cal(sGorev, 0.4f, 1.3f + 0.1f * tip);
        if (ogreticiAdim >= OGRETICI_BAS.Length)
        {
            ogreticiAdim = -1;
            PlayerPrefs.SetInt("ogretici_tamam", 1); PlayerPrefs.Save();
            Duyur("HAZIRSIN! İYİ KOŞULAR!", SARI);
        }
    }

    void OgreticiIlerlet()
    {
        if (ogreticiAdim < 0) return;
        if (ogreticiAdim == 3 && KaykayHak <= 0) KaykayHak = 1;
        if (Time.time - ogreticiZaman > 9f) OgreticiOlay(ogreticiAdim);   // yapamazsa da devam etsin
    }

    void OgreticiHud(float k, float W, float H)
    {
        if (ogreticiAdim < 0 || durum != Durum.Oyun) return;
        float nabiz = 1f + 0.05f * Mathf.Sin(Time.unscaledTime * 6f);
        var b = new GUIStyle(baslik) { fontSize = Mathf.RoundToInt(56 * k * nabiz) };
        var a = new GUIStyle(yazi) { fontSize = Mathf.RoundToInt(26 * k) };
        string s1 = OGRETICI_BAS[ogreticiAdim], s2 = OGRETICI_ALT[ogreticiAdim];
        Rect r = new Rect(W * 0.1f, H * 0.3f, W * 0.8f, 150 * k);
        DuzKutu(r, new Color(0.02f, 0.12f, 0.18f, 0.55f));
        Kenarli(new Rect(r.x, r.y + 10 * k, r.width, 74 * k), s1, Sigdir(b, s1, r.width - 30 * k), SARI, KAHVE, 3.5f * k);
        Kenarli(new Rect(r.x, r.y + 88 * k, r.width, 46 * k), s2, Sigdir(a, s2, r.width - 30 * k), Color.white, KOYU, 2f * k);
        var kucuk = new GUIStyle(yazi) { fontSize = Mathf.RoundToInt(18 * k) };
        Kenarli(new Rect(r.x, r.yMax + 4 * k, r.width, 30 * k), "ÖĞRETİCİ  " + (ogreticiAdim + 1) + " / " + OGRETICI_BAS.Length, kucuk, new Color(0.8f, 0.9f, 1f), KOYU, 1.5f * k);
    }

    void AyarlariYukle()
    {
        if (PlayerPrefs.HasKey("ay_ses")) ayar.sesSeviyesi = PlayerPrefs.GetFloat("ay_ses");
        if (PlayerPrefs.HasKey("ay_muzik")) ayar.muzikSeviyesi = PlayerPrefs.GetFloat("ay_muzik");
        if (PlayerPrefs.HasKey("ay_kamera")) ayar.kameraYuksekligi = PlayerPrefs.GetFloat("ay_kamera");
        if (PlayerPrefs.HasKey("ay_kalite")) KaliteUygula(PlayerPrefs.GetInt("ay_kalite"));
    }

    static void KaliteUygula(int seviye)
    {
        var adlar = QualitySettings.names;
        int n = adlar.Length;
        if (n <= 0) return;
        // kodlar_89: telefonda "PC / High Fidelity / Ultra" gibi bilgisayar seviyeleri seçilmez
        // (ev projesinde ORTA kalite telefonda bilgisayar ayarına denk gelip ekranı siyah bırakıyordu)
        var uygun = new List<int>();
        for (int i = 0; i < n; i++)
        {
            string a = adlar[i].ToLowerInvariant();
            bool bilgisayar = a.Contains("pc") || a.Contains("high fidelity") || a.Contains("ultra") || a.Contains("desktop");
            if (!Application.isMobilePlatform || !bilgisayar) uygun.Add(i);
        }
        if (uygun.Count == 0) return;   // hepsi bilgisayar seviyesiyse telefonun kendi varsayılanına dokunma
        int q = uygun[Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp(seviye, 0, 2) / 2f * (uygun.Count - 1)), 0, uygun.Count - 1)];
        if (q != QualitySettings.GetQualityLevel()) QualitySettings.SetQualityLevel(q, true);
    }

    // ================================================================ kodlar_89: hata ekranı
    // Açılışta ya da oyunda bir hata olursa sol üstte kırmızı kutuda yazılır.
    string hataYazisi = "";
    int hataSayisi;
    float hataZaman = -100f;
    bool acilisHatasi;   // açılış hatası kalıcı; oyun sırasındaki hatalar 10 sn sonra / dokununca kapanır
    void OnEnable() { Application.logMessageReceived += HataYakala; }
    void OnDisable() { Application.logMessageReceived -= HataYakala; }
    void HataYakala(string mesaj, string iz, LogType tur)
    {
        if (tur != LogType.Exception && tur != LogType.Error) return;
        if (Application.isEditor) return;   // Unity içinde hatalar zaten Console'da görünür
        if (hataSayisi >= 3) return;
        hataSayisi++;
        string ilkSatirlar = string.Join("\n", (iz ?? "").Split('\n').Take(4));
        hataYazisi += "HATA " + hataSayisi + ": " + mesaj + "\n" + ilkSatirlar + "\n";
        hataZaman = Time.unscaledTime;
    }
    void BaslatmaHatasi(System.Exception e)
    {
        Debug.LogException(e);
        if (Camera.main == null)
        {
            var kg = new GameObject("HataKamera");
            var c = kg.AddComponent<Camera>();
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = new Color(0.1f, 0.15f, 0.2f);
            kg.tag = "MainCamera";
        }
        hataYazisi = "OYUN AÇILAMADI (sürüm " + Application.version + ")\n" + e.GetType().Name + ": " + e.Message + "\n" +
                     string.Join("\n", (e.StackTrace ?? "").Split('\n').Take(6)) + "\n\n" + hataYazisi;
        acilisHatasi = true;
        enabled = true;
    }
    void HataCiz()
    {
        if (string.IsNullOrEmpty(hataYazisi)) return;
        if (!acilisHatasi)
        {
            // oyun sırasındaki hata: 10 saniye görünür, dokununca hemen kapanır (oyunu kapatmasın)
            var e = Event.current;
            if (Time.unscaledTime - hataZaman > 10f || (e != null && e.type == EventType.MouseDown && e.mousePosition.y < Screen.height * 0.6f))
            { hataYazisi = ""; return; }
        }
        var st = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(14, Screen.height / 55), wordWrap = true };
        st.normal.textColor = Color.white;
        var r = new Rect(10, 10, Screen.width - 20, Screen.height * 0.6f);
        var eski = GUI.color;
        GUI.color = new Color(0.55f, 0.05f, 0.05f, 0.9f);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = eski;
        GUI.Label(new Rect(r.x + 10, r.y + 8, r.width - 20, r.height - 16), hataYazisi + "\nBu ekranın görüntüsünü Claude'a gönderin." + (acilisHatasi ? "" : "  (Kapatmak için dokunun)"), st);
    }

    Vector2 ayarKaydir;

    // Telefonda parmakla sürükleyince liste kayar (sürükleme düğmeye basma sayılmaz)
    // kodlar_87: telefonda parmak biraz kıpırdayınca dokunuş "kaydırma" sayılıp düğme iptal oluyordu (düğmeler geç/zor algılanıyordu).
    // Artık kaydırma ancak parmak belirli bir mesafe yukarı-aşağı gidince başlar.
    static float surukleBirikim;
    static bool surukleKaydiriyor;
    static Vector2 SurukleKaydir(Vector2 konum)
    {
        var e = Event.current;
        if (e == null) return konum;
        if (e.type == EventType.MouseDown) { surukleBirikim = 0f; surukleKaydiriyor = false; }
        else if (e.type == EventType.MouseDrag)
        {
            surukleBirikim += Mathf.Abs(e.delta.y);
            float esik = Screen.dpi > 0f ? Mathf.Clamp(Screen.dpi * 0.09f, 10f, 40f) : 14f;   // yaklaşık 2 mm
            if (!surukleKaydiriyor && surukleBirikim > esik && Mathf.Abs(e.delta.y) >= Mathf.Abs(e.delta.x)) surukleKaydiriyor = true;
            if (surukleKaydiriyor)
            {
                konum.y = Mathf.Max(0f, konum.y - e.delta.y);
                GUIUtility.hotControl = 0;
                e.Use();
            }
        }
        else if (e.type == EventType.MouseUp) surukleKaydiriyor = false;
        return konum;
    }

    // kodlar_87: HIZLI DÜĞME. Unity'nin düğmesi parmak ekrandan KALKINCA çalışır; bu düğme dokunulduğu ANDA çalışır.
    // (Parmakla kaydırılan listelerin içinde eski davranış kalır ki kaydırırken yanlışlıkla bir şey satın alınmasın.)
    int kaydirmaAlani;
    bool HizliDugme(Rect r, string metin, GUIStyle stil) { return HizliDugme(r, new GUIContent(metin), stil); }
    bool HizliDugme(Rect r, GUIContent icerik, GUIStyle stil)
    {
        if (kaydirmaAlani > 0) return GUI.Button(r, icerik, stil);
        int id = GUIUtility.GetControlID(FocusType.Passive, r);
        var e = Event.current;
        switch (e.GetTypeForControl(id))
        {
            case EventType.MouseDown:
                if (GUI.enabled && e.button == 0 && r.Contains(e.mousePosition))
                {
                    e.Use();
                    GUI.changed = true;
                    dokunuyor = false;   // aynı dokunuş oyunda zıplama/kaydırma sayılmasın
                    return true;
                }
                break;
            case EventType.Repaint:
                bool ustunde = !Application.isMobilePlatform && GUI.enabled && r.Contains(e.mousePosition);
                stil.Draw(r, icerik, ustunde, false, false, false);
                break;
        }
        return false;
    }
    bool HizliDugmeL(string metin, GUIStyle stil, params GUILayoutOption[] secenek) { return HizliDugmeL(new GUIContent(metin), stil, secenek); }
    bool HizliDugmeL(GUIContent icerik, GUIStyle stil, params GUILayoutOption[] secenek)
    {
        Rect r = GUILayoutUtility.GetRect(icerik, stil, secenek);
        return HizliDugme(r, icerik, stil);
    }

    void AyarIcerik(float k, float w)
    {
        var ad = new GUIStyle(yazi) { alignment = TextAnchor.MiddleLeft, fontSize = Mathf.RoundToInt(24 * k) };
        var kucuk = new GUIStyle(ad) { fontSize = Mathf.RoundToInt(18 * k), fontStyle = FontStyle.Normal };
        kucuk.normal.textColor = new Color(0.85f, 0.95f, 1f);
        float eskiSes = ayar.sesSeviyesi, eskiMuzik = ayar.muzikSeviyesi, eskiKam = ayar.kameraYuksekligi;
        // kodlar_65: sürüm en üstte; içerik ekrana sığmazsa parmakla yukarı-aşağı kaydırılır
        var sv = new GUIStyle(ad) { fontSize = Mathf.RoundToInt(20 * k) };
        GUILayout.Label("OYUN SÜRÜMÜ: " + Application.version + (GuncellemeVar ? "   (YENİ: " + yeniSurum + ")" : ""), sv, GUILayout.Height(30 * k));
        // güncelleme: varsa GÜNCELLE, yoksa elle kontrol
        {
            var gs = new GUIStyle(GuncellemeVar ? dugme : okDugme) { fontSize = Mathf.RoundToInt(22 * k) };
            string gy = GuncellemeVar ? (indirmeNo >= 0 ? "İNDİRİLİYOR  %" + Mathf.RoundToInt(Mathf.Max(0f, indirmeOran) * 100) : "YENİ SÜRÜM " + yeniSurum + " - GÜNCELLE")
                                      : (kontrolEdiliyor ? "KONTROL EDİLİYOR..." : "GÜNCELLEMEYİ KONTROL ET");
            if (HizliDugmeL(gy, Sigdir(gs, gy, w - 40 * k), GUILayout.Height(54 * k)))
            {
                if (GuncellemeVar) GuncellemeyiBaslat();
                else if (!kontrolEdiliyor) StartCoroutine(SurumKontrol(true));
            }
            if (Time.unscaledTime - guncelleMesajZaman < 8f && guncelleMesaj.Length > 0) GUILayout.Label(guncelleMesaj, kucuk);
        }
        ayarKaydir = GUILayout.BeginScrollView(ayarKaydir, false, false, GUIStyle.none, GUI.skin.verticalScrollbar);
        ayarKaydir = SurukleKaydir(ayarKaydir);
        kaydirmaAlani++;   // kodlar_87: parmakla kaydırılan listede düğme parmak kalkınca çalışır (kaydırırken yanlışlıkla basılmasın)

        GUILayout.Label("SES: %" + Mathf.RoundToInt(ayar.sesSeviyesi * 100), ad, GUILayout.Height(32 * k));
        ayar.sesSeviyesi = GUILayout.HorizontalSlider(ayar.sesSeviyesi, 0f, 1f, GUILayout.Height(28 * k));
        GUILayout.Space(8 * k);
        GUILayout.Label("MÜZİK: %" + Mathf.RoundToInt(ayar.muzikSeviyesi * 100), ad, GUILayout.Height(32 * k));
        ayar.muzikSeviyesi = GUILayout.HorizontalSlider(ayar.muzikSeviyesi, 0f, 1f, GUILayout.Height(28 * k));
        GUILayout.Space(8 * k);
        GUILayout.Label("KAMERA YÜKSEKLİĞİ: " + ayar.kameraYuksekligi.ToString("0.0"), ad, GUILayout.Height(32 * k));
        ayar.kameraYuksekligi = GUILayout.HorizontalSlider(ayar.kameraYuksekligi, 0.8f, 2.5f, GUILayout.Height(28 * k));
        if (!Mathf.Approximately(eskiSes, ayar.sesSeviyesi)) PlayerPrefs.SetFloat("ay_ses", ayar.sesSeviyesi);
        if (!Mathf.Approximately(eskiMuzik, ayar.muzikSeviyesi)) PlayerPrefs.SetFloat("ay_muzik", ayar.muzikSeviyesi);
        if (!Mathf.Approximately(eskiKam, ayar.kameraYuksekligi)) PlayerPrefs.SetFloat("ay_kamera", ayar.kameraYuksekligi);
        GUILayout.Space(10 * k);

        GUILayout.Label("GRAFİK KALİTESİ", ad, GUILayout.Height(32 * k));
        int secKalite = PlayerPrefs.GetInt("ay_kalite", 2);
        string[] kalite = { "DÜŞÜK", "ORTA", "YÜKSEK" };
        GUILayout.BeginHorizontal();
        float g = (w - 16 * k) / 3f;
        for (int i = 0; i < 3; i++)
        {
            var st = new GUIStyle(i == secKalite ? dugme : okDugme) { fontSize = Mathf.RoundToInt(22 * k) };
            if (HizliDugmeL(kalite[i], Sigdir(st, kalite[i], g - 24 * k), GUILayout.Height(54 * k), GUILayout.Width(g)))
            {
                PlayerPrefs.SetInt("ay_kalite", i);
                KaliteUygula(i);
                Cal(sSerit, 0.4f);
            }
        }
        GUILayout.EndHorizontal();
        GUILayout.Label("Telefon ısınıyor ya da oyun takılıyorsa DÜŞÜK seçin.", kucuk);
        GUILayout.Space(10 * k);
        var ys = new GUIStyle(okDugme) { fontSize = Mathf.RoundToInt(22 * k) };
        if (HizliDugmeL("ÖĞRETİCİYİ TEKRAR GÖSTER", Sigdir(ys, "ÖĞRETİCİYİ TEKRAR GÖSTER", w - 40 * k), GUILayout.Height(54 * k)))
        {
            PlayerPrefs.SetInt("ogretici_tamam", 0);
            Duyur("ÖĞRETİCİ BİR SONRAKİ KOŞUDA GÖSTERİLECEK", Color.white);
        }
        bool soruyor = Time.unscaledTime - sifirlaSoru < 4f;
        var ss = new GUIStyle(soruyor ? dugme : okDugme) { fontSize = Mathf.RoundToInt(22 * k) };
        string sy = soruyor ? "EMİN MİSİN? SIFIRLAMAK İÇİN TEKRAR BAS" : "ETAPLARI SIFIRLA";
        if (HizliDugmeL(sy, Sigdir(ss, sy, w - 40 * k), GUILayout.Height(54 * k)))
        {
            if (soruyor) { sifirlaSoru = -10f; EtaplariSifirla(); }
            else sifirlaSoru = Time.unscaledTime;
        }
        GUILayout.Label("Etap kilitleri ve yıldızlar silinir; para, şapka ve kaykaylar kalır.", kucuk);
        if (HizliDugmeL("SİMGE FOTOĞRAFI ÇEK", Sigdir(ys, "SİMGE FOTOĞRAFI ÇEK", w - 40 * k), GUILayout.Height(54 * k))) SimgeCekimiBasla();
        GUILayout.Label("Karakterler kameraya dönük durur, yazılar 6 saniye gizlenir; resim Resimler\\OrmanKosusu klasörüne kaydedilir.", kucuk);
        GUILayout.Label("Tuşlar: ← → şerit, ↑ / boşluk zıpla, ↓ kay, K kaykay, T uçarak başla, P duraklat, F fotoğraf", kucuk);
        kaydirmaAlani = Mathf.Max(0, kaydirmaAlani - 1);
        GUILayout.EndScrollView();
        PlayerPrefs.Save();
    }

    // ================================================================ simge fotoğrafı: seçili karakter ve Ali Baba yan yana, yüzleri tam kameraya
    bool simgeModu, simgeKaydedildi;
    float simgeBas;
    const float SIMGE_SURE = 6f;

    readonly List<Transform> simgeGrup = new List<Transform>();

    void SimgeCekimiBasla()
    {
        durum = Durum.Menu;
        simgeModu = true; simgeKaydedildi = false;
        simgeBas = Time.unscaledTime;
        fotoGizle = true;   // yazılar gizlenir
        AcilariSakla();
        SimgeGrubuKur();
    }

    // Seçilebilen bütün karakterlerin birer kopyası (seçili olan zaten sahnede)
    void SimgeGrubuKur()
    {
        SimgeGrubuSil();
        for (int i = 0; i < karakterListesi.Count; i++)
        {
            if (i == secili || karakterListesi[i] == null) continue;
            var kok = new GameObject("SimgeKarakter_" + i).transform;
            var k = Instantiate(karakterListesi[i], kok);
            k.transform.localPosition = Vector3.zero;
            k.transform.localRotation = Quaternion.identity;
            PembeleriTemizle(k);
            KarakteriBoyutla(k, 1.8f);
            var a = k.GetComponentInChildren<Animator>();
            if (a == null) a = k.AddComponent<Animator>();
            a.runtimeAnimatorController = i < kontrolListesi.Count && kontrolListesi[i] != null ? kontrolListesi[i] : ayar.karakterKontrol;
            a.applyRootMotion = false;
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (var r in k.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.updateWhenOffscreen = true;
            simgeGrup.Add(kok);
        }
    }

    void SimgeGrubuSil()
    {
        foreach (var t in simgeGrup) if (t != null) Destroy(t.gameObject);
        simgeGrup.Clear();
    }

    void SimgeIlerlet()
    {
        if (!simgeModu || kam == null || bekci == null) return;
        float g = Time.unscaledTime - simgeBas;
        if (durum != Durum.Menu || g > SIMGE_SURE)
        {
            simgeModu = false; fotoGizle = false;
            SimgeGrubuSil();
            if (medine != null) medine.gameObject.SetActive(false);
            AcilariGeriVer();
            OrmanciMenuyeKoy();
            Duyur(simgeKaydedildi ? (Application.platform == RuntimePlatform.Android ? "SİMGE FOTOĞRAFI GALERİYE KAYDEDİLDİ" : "SİMGE FOTOĞRAFI KAYDEDİLDİ") : "SİMGE FOTOĞRAFI KAYDEDİLEMEDİ", Color.white);
            return;
        }
        // sıra: seçili karakter ortada, diğerleri sırayla sağına ve soluna; Ali Baba ve Medine de dizide
        var dizi = new List<Transform>(simgeGrup);
        if (ormanci != null) { ormanci.gameObject.SetActive(true); dizi.Add(ormanci); }
        if (medine != null) { medine.gameObject.SetActive(true); dizi.Add(medine); }
        const float ARA = 0.82f;
        Vector3 merkez = new Vector3(bekci.position.x, 0f, bekci.position.z);
        int enUzak = 0;
        for (int i = 0; i < dizi.Count; i++)
        {
            int sira = i / 2 + 1, yon = i % 2 == 0 ? 1 : -1;
            enUzak = Mathf.Max(enUzak, sira);
            dizi[i].position = merkez + Vector3.right * (yon * sira * ARA) + Vector3.forward * 0.15f * sira;   // kenardakiler azıcık geride
            dizi[i].rotation = Quaternion.Euler(0, dizi[i] == ormanci ? 0f : 180f, 0);   // Ali Baba'nın modeli ters yöne bakar
        }
        if (oAnim != null) oAnim.SetBool("Kosuyor", false);
        if (mAnim != null) { mAnim.SetBool("Kosuyor", false); mAnim.SetBool("Kiziyor", false); }
        // kamera: herkes kare içine sığsın, yüzler tam karşıdan
        Vector3 bas = (basKemigi != null ? basKemigi.position : bekci.position + Vector3.up * 1.7f);
        Vector3 hedef = new Vector3(merkez.x, bas.y - 0.35f, merkez.z);
        float genislik = (enUzak * 2 + 1) * ARA + 0.5f;
        kam.fieldOfView = 34f;
        float dikeyYari = Mathf.Tan(kam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float yatayYari = dikeyYari * Mathf.Min(1f, kam.aspect);   // kare kırpılacak: dar kenara sığdır
        float uzak = Mathf.Max(2.3f, (genislik * 0.5f) / yatayYari);
        kam.transform.position = hedef + new Vector3(0f, 0.15f, -uzak);
        kam.transform.rotation = Quaternion.LookRotation(hedef - kam.transform.position);
        if (!simgeKaydedildi && g > 1.8f) { simgeKaydedildi = true; StartCoroutine(SimgeKaydet()); }
    }

    // ================================================================ ana menüde bütün karakterler: seçili olan önde, diğerleri arkasında dizili
    bool diziAcik;
    int diziSecili = -1;
    // dizide Ali Baba ve Medine döndürülür; çıkınca eski açılarına dönsünler (yoksa bölüm sonunda Medine sırtını döner)
    Quaternion ormanciAsilAci = Quaternion.identity, medineAsilAci = Quaternion.identity;
    bool asilAcilarSakli;

    void AcilariSakla()
    {
        if (asilAcilarSakli) return;
        if (ormanci != null) ormanciAsilAci = ormanci.rotation;
        if (medine != null) medineAsilAci = medine.rotation;
        asilAcilarSakli = true;
    }

    void AcilariGeriVer()
    {
        if (!asilAcilarSakli) return;
        if (ormanci != null) ormanci.rotation = ormanciAsilAci;
        if (medine != null) medine.rotation = medineAsilAci;
        asilAcilarSakli = false;
    }
    Vector3 diziKamYer;
    Quaternion diziKamAci;

    void MenuDizisi(float dt)
    {
        bool ac = durum == Durum.Menu && !simgeModu && karakterListesi.Count > 1 && kam != null && bekci != null;
        if (!ac)
        {
            if (diziAcik) { diziAcik = false; diziSecili = -1; if (!simgeModu) { SimgeGrubuSil(); if (medine != null) medine.gameObject.SetActive(false); AcilariGeriVer(); } OrmanciMenuyeKoy(); }
            return;
        }
        if (!diziAcik || diziSecili != secili)
        {
            bool degisti = diziAcik && diziSecili != secili;
            if (!diziAcik) { diziKamYer = kam.transform.position; diziKamAci = kam.transform.rotation; AcilariSakla(); }
            SimgeGrubuKur();
            diziAcik = true; diziSecili = secili;
            if (degisti)   // yeni seçilen öne geldi
            {
                Cal(sGuc, 0.4f, 1.4f);
                KivilcimAt(bekci.position + Vector3.up * 1.2f, mKivilcim, 14, 3f, 0.1f, true, 0.6f);
            }
        }
        const float ARA = 0.85f, GERI = 0.9f;
        Vector3 merkez = new Vector3(bekci.position.x, 0f, bekci.position.z);
        var dizi = new List<Transform>(simgeGrup);
        if (ormanci != null) { ormanci.gameObject.SetActive(true); dizi.Add(ormanci); }
        if (medine != null) { medine.gameObject.SetActive(true); dizi.Add(medine); }   // anne Medine de dizide
        if (mAnim != null) { mAnim.SetBool("Kosuyor", false); mAnim.SetBool("Kiziyor", false); }
        int enUzak = 0;
        for (int i = 0; i < dizi.Count; i++)
        {
            int sira = i / 2 + 1, yon = i % 2 == 0 ? 1 : -1;
            enUzak = Mathf.Max(enUzak, sira);
            dizi[i].position = merkez + Vector3.right * (yon * sira * ARA) + Vector3.forward * GERI;
            dizi[i].rotation = Quaternion.Euler(0, dizi[i] == ormanci ? 0f : 180f, 0);   // Ali Baba'nın modeli ters yöne bakar
        }
        if (oAnim != null) oAnim.SetBool("Kosuyor", false);

        // menü paneli kapatmasın: geniş ekranda panel solda, karakterler sağda; telefonda panel altta, karakterler üstte
        float k = stilK > 0f ? stilK : 1f;
        float W = guiAlan.width > 1f ? guiAlan.width : Screen.width, H = guiAlan.height > 1f ? guiAlan.height : Screen.height;
        bool genis = W > H * 1.15f;
        float vx = 0.5f, vy = 0.5f, fx = 1f, fy = 1f;
        if (genis)
        {
            float sol = 40f * k + Mathf.Min(W * 0.44f, 620f * k);
            fx = Mathf.Max(0.25f, (W - sol) / W); vx = (sol + (W - sol) * 0.5f) / W;
        }
        else
        {
            float yuk = Mathf.Min(H - 40f * k, 730f * k), ust = H - yuk - 20f * k;
            fy = Mathf.Max(0.2f, ust / H); vy = 1f - (ust * 0.5f) / H;
        }
        kam.fieldOfView = 40f;
        float tv = Mathf.Tan(kam.fieldOfView * 0.5f * Mathf.Deg2Rad), th = tv * kam.aspect;
        float gen = (enUzak * 2 + 1) * ARA + 1.3f, boy = 2.4f;   // kenarlarda pay kalsın
        float d = Mathf.Max(2.6f, Mathf.Max((gen * 0.5f) / (th * fx), (boy * 0.5f) / (tv * fy)));
        Vector3 P = merkez + new Vector3(0f, 1.0f, GERI * 0.4f);
        Vector3 hedefYer = P + new Vector3(0f, 0.3f, -d);
        float yatayAci = 2f * Mathf.Atan(th) * Mathf.Rad2Deg;
        Quaternion hedefAci = Quaternion.LookRotation(P - hedefYer) * Quaternion.Euler((vy - 0.5f) * kam.fieldOfView, -(vx - 0.5f) * yatayAci, 0f);
        // kendi yumuşak kamera durumumuz (oyunun menü kamerasıyla çekişmesin)
        float l = Mathf.Min(1f, dt * 4f);
        diziKamYer = Vector3.Lerp(diziKamYer, hedefYer, l);
        diziKamAci = Quaternion.Slerp(diziKamAci, hedefAci, l);
        kam.transform.position = diziKamYer;
        kam.transform.rotation = diziKamAci;
    }

    // Resmi kaydeder: Android'de telefonun galerisine (Resimler/OrmanKosusu), diğerlerinde Resimler\OrmanKosusu klasörüne. Kaydedilen yeri döndürür.
    static string ResimKaydet(byte[] png, string ad)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        using (var oyuncu = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        using (var etkinlik = oyuncu.GetStatic<AndroidJavaObject>("currentActivity"))
        using (var cozucu = etkinlik.Call<AndroidJavaObject>("getContentResolver"))
        using (var degerler = new AndroidJavaObject("android.content.ContentValues"))
        using (var medya = new AndroidJavaClass("android.provider.MediaStore$Images$Media"))
        {
            degerler.Call("put", "_display_name", ad);
            degerler.Call("put", "mime_type", "image/png");
            degerler.Call("put", "relative_path", "Pictures/OrmanKosusu");
            using (var adres = medya.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI"))
            using (var yeni = cozucu.Call<AndroidJavaObject>("insert", adres, degerler))
            {
                if (yeni == null) throw new System.Exception("galeriye eklenemedi");
                using (var akis = cozucu.Call<AndroidJavaObject>("openOutputStream", yeni))
                {
                    akis.Call("write", (sbyte[])(System.Array)png);
                    akis.Call("flush");
                    akis.Call("close");
                }
            }
        }
        return "Galeri/Pictures/OrmanKosusu/" + ad;
#else
        string resimler = System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyPictures);
        string klasor = string.IsNullOrEmpty(resimler) ? Path.Combine(Application.persistentDataPath, "Fotograflar") : Path.Combine(resimler, "OrmanKosusu");
        Directory.CreateDirectory(klasor);
        string yol = Path.Combine(klasor, ad);
        File.WriteAllBytes(yol, png);
        return yol;
#endif
    }

    IEnumerator SimgeKaydet()
    {
        yield return new WaitForEndOfFrame();
        Texture2D tex = null, kare = null;
        try
        {
            tex = ScreenCapture.CaptureScreenshotAsTexture();
            int s = Mathf.Min(tex.width, tex.height);
            kare = new Texture2D(s, s, TextureFormat.RGBA32, false);
            kare.SetPixels(tex.GetPixels((tex.width - s) / 2, (tex.height - s) / 2, s, s));
            kare.Apply();
            ResimKaydet(kare.EncodeToPNG(), "OrmanKosusu_simge_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
        }
        catch (System.Exception e)
        {
            simgeKaydedildi = false;
            Debug.LogWarning("Orman Koşusu: simge fotoğrafı kaydedilemedi: " + e.Message);
        }
        finally
        {
            if (tex != null) Destroy(tex);
            if (kare != null) Destroy(kare);
        }
    }

    // ================================================================ 8) SEZONLAR
    static int SezonNo
    {
        get { int m = System.DateTime.Now.Month; return m == 12 || m <= 2 ? 0 : m <= 5 ? 1 : m <= 8 ? 2 : 3; }
    }
    static readonly string[] SEZON_ADI = { "KIŞ", "BAHAR", "YAZ", "SONBAHAR" };
    static readonly string[] SEZON_SAPKA = { "sapka_bere", "sapka_cicek", "sapka_pervane", "sapka_kulaklik" };

    // Sonsuz koşunun teması mevsime göre: kışın karlı orman, sonbaharda sonbahar ormanı, bahar ve yazda yaz ormanı
    Tema SezonTemasi
    {
        get
        {
            if (etaplar == null || etaplar.Length < 4) return etaplar != null && etaplar.Length > 0 ? etaplar[0].tema : null;
            int s = SezonNo;
            return s == 0 ? etaplar[3].tema : s == 3 ? etaplar[2].tema : etaplar[0].tema;
        }
    }

    void SezonKontrol()
    {
        string anahtar = "sezon_hediye_" + System.DateTime.Now.Year + "_" + SezonNo + (SezonNo == 0 && System.DateTime.Now.Month <= 2 ? "b" : "");
        if (PlayerPrefs.GetInt(anahtar, 0) == 1) return;
        PlayerPrefs.SetInt(anahtar, 1);
        string id = SEZON_SAPKA[SezonNo];
        string adi = id;
        foreach (var u in sapkalar) if (u.id == id) adi = u.ad;
        if (PlayerPrefs.GetInt("al_" + id, 0) == 1)
        {
            toplamPara += 200; PlayerPrefs.SetInt("toplam_para", toplamPara);
            Duyur(SEZON_ADI[SezonNo] + " SEZONU BAŞLADI!  HEDİYE: +200 PARA", SARI);
        }
        else
        {
            PlayerPrefs.SetInt("al_" + id, 1);
            Duyur(SEZON_ADI[SezonNo] + " SEZONU BAŞLADI!  HEDİYE: " + adi.ToUpper(), SARI);
        }
        PlayerPrefs.Save();
    }

    // ================================================================ ekranlar: HAZİNE ve AYARLAR
    bool YeniEkranMi => durum == Durum.Hazine || durum == Durum.AyarlarEkran || durum == Durum.SezonAvi;
    Vector2 hazineKaydir;

    // Ana menüye eklenen satır (MenuEkDugmeleri çağırır)
    void MenuYeniDugmeler(float k, GUIStyle st)
    {
        SezonAviDugmesi(k, st);   // kodlar_77
        GUILayout.Space(6 * k);
        GUILayout.BeginHorizontal();
        float g2 = (satirGenislik - 8 * k) / 2f;
        string hz = KutuSayisi > 0 ? "HAZİNE (" + KutuSayisi + " KUTU)" : "HAZİNE";
        var hs = KutuSayisi > 0 ? new GUIStyle(dugme) { fontSize = st.fontSize } : st;
        if (HizliDugmeL(hz, Sigdir(hs, hz, g2 - 24 * k), GUILayout.Height(56 * k), GUILayout.Width(g2))) { durum = Durum.Hazine; hazineKaydir = Vector2.zero; }
        if (HizliDugmeL("AYARLAR", Sigdir(st, "AYARLAR", g2 - 24 * k), GUILayout.Height(56 * k), GUILayout.Width(g2))) { durum = Durum.AyarlarEkran; ayarKaydir = Vector2.zero; }
        GUILayout.EndHorizontal();
    }


    void HazineIcerik(float k, float w)
    {
        hazineKaydir = GUILayout.BeginScrollView(hazineKaydir, false, false, GUIStyle.none, GUI.skin.verticalScrollbar);
        hazineKaydir = SurukleKaydir(hazineKaydir);
        kaydirmaAlani++;   // kodlar_87: parmakla kaydırılan listede düğme parmak kalkınca çalışır (kaydırırken yanlışlıkla basılmasın)
        float ic = w - 30 * k;
        var ad = new GUIStyle(yazi) { alignment = TextAnchor.MiddleLeft, fontSize = Mathf.RoundToInt(23 * k) };
        var kucuk = new GUIStyle(ad) { fontSize = Mathf.RoundToInt(17 * k), fontStyle = FontStyle.Normal };
        kucuk.normal.textColor = new Color(0.85f, 0.95f, 1f);
        var ds = new GUIStyle(dugme) { fontSize = Mathf.RoundToInt(21 * k) };
        var ys = new GUIStyle(okDugme) { fontSize = Mathf.RoundToInt(21 * k) };
        float dg = Mathf.Min(220 * k, ic * 0.42f);

        // durum satırı
        string d1 = "ANAHTAR: " + Anahtar + "     KAYKAY HAKKI: " + KaykayHak + "     TAKVİYE: " + Takviye;
        Rect r1 = GUILayoutUtility.GetRect(ic, 34 * k);
        Kenarli(r1, d1, Sigdir(ad, d1, ic), SARI, KAHVE, 1.5f * k);
        string d2 = "SKOR ÇARPANI: x" + SkorCarpani + "   (her 3 görevde +1, en çok x10)";
        GUILayout.Label(d2, kucuk);
        GUILayout.Label(SEZON_ADI[SezonNo] + " SEZONU: sonsuz koşu " + (SezonNo == 0 ? "karlı ormanda" : SezonNo == 3 ? "sonbahar ormanında" : "yaz ormanında") + ".", kucuk);
        GUILayout.Space(8 * k);

        // harf avı
        string kel = BugununKelimesi;
        int il = HarfIlerleme;
        Rect hr = GUILayoutUtility.GetRect(ic, 34 * k);
        string hy = "BUGÜNÜN KELİMESİ: " + kel + "   (" + Mathf.Min(il, kel.Length) + "/" + kel.Length + ")";
        Kenarli(hr, hy, Sigdir(ad, hy, ic), il >= kel.Length ? new Color(0.6f, 1f, 0.5f) : new Color(0.8f, 0.65f, 1f), KOYU, 1.5f * k);
        GUILayout.Label(il >= kel.Length ? "Bugünün kelimesini tamamladın! Yarın yeni kelime gelir." : "Harfleri yoldaki mor kartlardan sırayla topla. Bitince: gizemli kutu + 250 para.", kucuk);
        GUILayout.Space(10 * k);

        // gizemli kutu
        Rect kr = GUILayoutUtility.GetRect(ic, 34 * k);
        Kenarli(kr, "GİZEMLİ KUTU: " + KutuSayisi, ad, new Color(0.6f, 0.8f, 1f), KOYU, 1.5f * k);
        float acGec = Time.unscaledTime - kutuAcZaman;
        if (acGec < 1.2f)
        {
            // açılıyor: sallanan kutu yazısı
            Rect ar = GUILayoutUtility.GetRect(ic, 60 * k);
            ar.x += Mathf.Sin(Time.unscaledTime * 40f) * 6f * k;
            var bs = new GUIStyle(baslik) { fontSize = Mathf.RoundToInt(40 * k) };
            Kenarli(ar, "AÇILIYOR...", bs, new Color(0.6f, 0.8f, 1f), KOYU, 3f * k);
        }
        else if (acGec < 6f && kutuSonuc.Length > 0)
        {
            Rect ar = GUILayoutUtility.GetRect(ic, 60 * k);
            var bs = new GUIStyle(baslik) { fontSize = Mathf.RoundToInt(38 * k * (1f + 0.25f * Mathf.Clamp01(1.6f - acGec))) };
            Kenarli(ar, kutuSonuc, Sigdir(bs, kutuSonuc, ic), SARI, KAHVE, 3f * k);
        }
        GUILayout.BeginHorizontal();
        float yg = (ic - 8 * k) / 2f;
        GUI.enabled = KutuSayisi > 0 && acGec > 1.3f;
        if (HizliDugmeL("KUTU AÇ", Sigdir(ds, "KUTU AÇ", yg - 24 * k), GUILayout.Height(56 * k), GUILayout.Width(yg))) KutuAc();
        GUI.enabled = toplamPara >= 400;
        if (HizliDugmeL("KUTU AL  400", Sigdir(ys, "KUTU AL  400", yg - 24 * k), GUILayout.Height(56 * k), GUILayout.Width(yg)) && Satinal(400)) KutuSayisi += 1;
        GUI.enabled = true;
        GUILayout.EndHorizontal();
        GUILayout.Space(10 * k);

        // satın alınanlar
        SatinSatiri(k, ic, dg, ad, kucuk, ds, "ANAHTAR", "Çarpınca koşuya devam etmek için", 300, () => Anahtar += 1);
        SatinSatiri(k, ic, dg, ad, kucuk, ds, "3 KAYKAY HAKKI", "Çift dokun ya da K: istediğin an kaykaya bin", 250, () => KaykayHak += 3);
        SatinSatiri(k, ic, dg, ad, kucuk, ds, "BAŞLANGIÇ TAKVİYESİ", "Sonsuz koşu başında T ya da düğme: turbo balonla uç", 350, () => Takviye += 1);
        GUILayout.Space(10 * k);

        // kaykay koleksiyonu
        Rect kkr = GUILayoutUtility.GetRect(ic, 34 * k);
        Kenarli(kkr, "KAYKAYLARIN", ad, SARI, KAHVE, 1.5f * k);
        foreach (var m in kaykaylar)
        {
            GUILayout.BeginHorizontal(GUILayout.Height(62 * k));
            GUILayout.BeginVertical();
            GUILayout.Label(m.ad, Sigdir(ad, m.ad, ic - dg - 20 * k), GUILayout.Height(32 * k));
            GUILayout.Label(m.guc, kucuk, GUILayout.Height(24 * k));
            GUILayout.EndVertical();
            bool sahip = KaykaySahip(m), secili = SeciliKaykay == m.id;
            string yz; GUIStyle st;
            if (sahip && secili) { yz = "SEÇİLİ"; st = ys; GUI.enabled = false; }
            else if (sahip) { yz = "SEÇ"; st = ys; }
            else { yz = m.fiyat + " PARA"; st = ds; GUI.enabled = toplamPara >= m.fiyat; }
            if (HizliDugmeL(yz, Sigdir(st, yz, dg - 24 * k), GUILayout.Width(dg), GUILayout.Height(54 * k)))
            {
                if (!sahip && Satinal(m.fiyat)) { PlayerPrefs.SetInt("al_" + m.id, 1); sahip = true; }
                if (sahip) { PlayerPrefs.SetString("secili_kaykay", m.id); PlayerPrefs.Save(); KaykayRengiUygula(); Cal(sGuc, 0.4f, 1.3f); }
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            GUILayout.Space(4 * k);
        }
        kaydirmaAlani = Mathf.Max(0, kaydirmaAlani - 1);
        GUILayout.EndScrollView();
    }

    void SatinSatiri(float k, float ic, float dg, GUIStyle ad, GUIStyle kucuk, GUIStyle ds, string baslikYazi, string aciklama, int fiyat, System.Action al)
    {
        GUILayout.BeginHorizontal(GUILayout.Height(62 * k));
        GUILayout.BeginVertical();
        GUILayout.Label(baslikYazi, Sigdir(ad, baslikYazi, ic - dg - 20 * k), GUILayout.Height(32 * k));
        GUILayout.Label(aciklama, kucuk, GUILayout.Height(24 * k));
        GUILayout.EndVertical();
        string yz = fiyat + " PARA";
        GUI.enabled = toplamPara >= fiyat;
        if (HizliDugmeL(yz, Sigdir(ds, yz, dg - 24 * k), GUILayout.Width(dg), GUILayout.Height(54 * k)) && Satinal(fiyat)) al();
        GUI.enabled = true;
        GUILayout.EndHorizontal();
        GUILayout.Space(4 * k);
    }

    // ================================================================ oyun sırasındaki yeni ekran yazıları (OnGUI çağırır)
    void YeniHud(float k, float W, float H)
    {
        if (!yeniHazir) return;
        dokunmaYasak.Clear();
        if (durum == Durum.Oyun || durum == Durum.Duraklat)
        {
            float y = (Etapta ? 82f : 82f) * k;
            HarfAviHud(k, W, y);
            int an = Anahtar;
            if (an > 0)
            {
                var st = new GUIStyle(yazi) { fontSize = Mathf.RoundToInt(19 * k), alignment = TextAnchor.MiddleRight };
                Rect r = new Rect(W - 14 * k - 170 * k, y + 48 * k, 170 * k, 32 * k);
                DuzKutu(r, new Color(0.02f, 0.12f, 0.18f, 0.6f));
                Kenarli(new Rect(r.x, r.y, r.width - 10 * k, r.height), "ANAHTAR  " + an, st, SARI, KAHVE, 1.5f * k);
            }
            SezonAviHud(k, W, y + 84 * k);
            MaceraHud(k, W);
            if (SkorCarpani > 1)
            {
                var cs = new GUIStyle(yazi) { fontSize = Mathf.RoundToInt(20 * k), alignment = TextAnchor.MiddleLeft };
                Kenarli(new Rect(270 * k, 12 * k, 90 * k, 62 * k), "x" + SkorCarpani, cs, new Color(1f, 0.6f, 0.9f), KOYU, 2f * k);
            }
        }
        if (durum == Durum.Oyun)
        {
            // kaykay düğmesi (sağ alt)
            if (KaykayHak > 0 && kaykay <= 0f && ucmaSure <= 0f && !NehirTema)
            {
                Rect kr = new Rect(W - 14 * k - 190 * k, H - 14 * k - 70 * k, 190 * k, 70 * k);
                dokunmaYasak.Add(kr);
                var ks = new GUIStyle(dugme) { fontSize = Mathf.RoundToInt(22 * k) };
                string kt = "KAYKAY  x" + KaykayHak;
                if (HizliDugme(kr, kt, Sigdir(ks, kt, kr.width - 24 * k))) KaykayKullan();
            }
            // uçarak başla düğmesi (alt orta, koşunun başında)
            if (TakviyeOlur)
            {
                Rect tr = new Rect(W / 2 - 170 * k, H - 14 * k - 76 * k, 340 * k, 76 * k);
                dokunmaYasak.Add(tr);
                var ts = new GUIStyle(dugme) { fontSize = Mathf.RoundToInt(24 * k * (1f + 0.04f * Mathf.Sin(Time.unscaledTime * 7f))) };
                string tt = "UÇARAK BAŞLA (x" + Takviye + ")";
                if (HizliDugme(tr, tt, Sigdir(ts, tt, tr.width - 30 * k))) TakviyeKullan();
            }
            OgreticiHud(k, W, H);
        }
        if (durum == Durum.DevamSor) DevamPaneli(k, W, H);
        GuncelleHud(k, W, H);
    }

    void DevamPaneli(float k, float W, float H)
    {
        float pw = Mathf.Min(W * 0.9f, 620 * k), ph = 330 * k;
        Rect p = new Rect((W - pw) / 2, (H - ph) / 2, pw, ph);
        GUI.Box(p, GUIContent.none, kutu);
        var bs = new GUIStyle(baslik) { fontSize = Mathf.RoundToInt(44 * k) };
        Kenarli(new Rect(p.x, p.y + 14 * k, p.width, 60 * k), "DEVAM ETMEK İSTER MİSİN?", Sigdir(bs, "DEVAM ETMEK İSTER MİSİN?", p.width - 40 * k), SARI, KAHVE, 3f * k);
        float kalan = Mathf.Clamp01(1f - (Time.unscaledTime - devamBas) / DEVAM_SURE);
        Rect c = new Rect(p.x + 30 * k, p.y + 84 * k, p.width - 60 * k, 26 * k);
        GUI.Box(c, GUIContent.none, cubuk);
        if (kalan > 0.02f) DuzKutu(new Rect(c.x + 4 * k, c.y + 4 * k, (c.width - 8 * k) * kalan, c.height - 8 * k), new Color(1f, 0.7f, 0.2f, 0.95f));
        var ys = new GUIStyle(yazi) { fontSize = Mathf.RoundToInt(22 * k) };
        Kenarli(new Rect(p.x, p.y + 116 * k, p.width, 36 * k), "Anahtarın: " + Anahtar + "     Gereken: " + DevamBedeli, ys, Color.white, KOYU, 1.5f * k);
        string dt = "DEVAM ET  (" + DevamBedeli + " ANAHTAR)";
        if (HizliDugme(new Rect(p.x + 30 * k, p.y + 160 * k, p.width - 60 * k, 82 * k), dt, Sigdir(dugme, dt, p.width - 100 * k))) DevamEt();
        if (HizliDugme(new Rect(p.x + 30 * k, p.y + 250 * k, p.width - 60 * k, 60 * k), "HAYIR", Sigdir(okDugme, "HAYIR", p.width - 100 * k))) DevamReddet();
    }
}
