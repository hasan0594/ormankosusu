using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// ORMAN KOŞUSU - gençler için ekler:
//  * KOMBO: art arda para, engel atlama, kıl payı kaçış ve hareketlerle çarpan büyür (x2 ... x5)
//  * KIL PAYI: engelin hemen yanından son anda şerit değiştirince bonus puan ve yavaş çekim
//  * TURBO: yeni güçlendirme; çok hızlı koşarsın, önündeki engelleri parçalarsın
//  * hızlandıkça kamera açılır, turboda titrer; müziğin temposu artar
//  * marketten HAREKET (takla, ters takla, burgu, yan takla), yeni şapkalar ve yeni izler
//  * SEVİYE ve unvanlar (Çaylak ... Orman Efsanesi), ROZETLER
//  * HAFTALIK TURNUVA (bronz, gümüş, altın kupa)
//  * OYUNCULAR: aynı bilgisayarda oynayanlar için isimli rekor tablosu
//  * gece etabında neon yol kenarları ve parlayan mantarlar
//  * FOTOĞRAF modu: düğmeyle ya da F tuşuyla Resimler\OrmanKosusu klasörüne kaydeder
public partial class OrmanOyunu
{
    // ================================================================ genel
    int bonusPuan;
    float hizFov;
    float sonSeritZaman = -10f;
    float yavasBitis = -1f;

    Material mTurbo, mTurboAcik, mBereK, mBereB, mKulaklik, mKulaklikNeon;
    Material[] mParYaprak, mParAtes, mParNeon;

    void GencKur()
    {
        mTurbo = Parla(Mat(null, new Color(1f, 0.85f, 0.1f), 0.8f), new Color(1.4f, 1.0f, 0.1f));
        mTurboAcik = Parla(Mat(null, new Color(1f, 0.45f, 0.1f), 0.6f), new Color(0.6f, 0.18f, 0.02f));
        mBereK = Mat(null, new Color(0.9f, 0.2f, 0.25f), 0.1f);
        mBereB = Mat(null, new Color(0.97f, 0.97f, 0.95f), 0.1f);
        mKulaklik = Mat(null, new Color(0.12f, 0.12f, 0.15f), 0.7f);
        mKulaklikNeon = Parla(Mat(null, new Color(1f, 0.3f, 0.8f), 0.6f), new Color(1.6f, 0.3f, 1.2f));
        mParYaprak = new[]
        {
            Parla(Mat(null, new Color(0.35f, 0.85f, 0.25f), 0.3f), new Color(0.2f, 0.6f, 0.1f)),
            Parla(Mat(null, new Color(0.65f, 0.9f, 0.2f), 0.3f), new Color(0.4f, 0.6f, 0.05f)),
        };
        mParAtes = new[]
        {
            Parla(Mat(null, new Color(1f, 0.35f, 0.05f), 0.5f), new Color(2.2f, 0.6f, 0.05f)),
            Parla(Mat(null, new Color(1f, 0.75f, 0.1f), 0.5f), new Color(2f, 1.3f, 0.1f)),
            Parla(Mat(null, new Color(1f, 0.15f, 0.05f), 0.5f), new Color(1.8f, 0.2f, 0.02f)),
        };
        mParNeon = new[]
        {
            Parla(Mat(null, new Color(0.2f, 1f, 1f), 0.6f), new Color(0.3f, 2f, 2.2f)),
            Parla(Mat(null, new Color(1f, 0.25f, 0.9f), 0.6f), new Color(2f, 0.3f, 1.8f)),
        };
        RozetleriHazirla();
    }

    void GencSifirla()
    {
        turbo = 0f; kombo = 0; komboMax = 0; bonusPuan = 0;
        hareketAktif = false;
        Time.timeScale = 1f; yavasBitis = -1f;
        if (bekci != null) bekci.rotation = Quaternion.identity;
    }

    void GencBitir()
    {
        turbo = 0f; hareketAktif = false;
        Time.timeScale = 1f; yavasBitis = -1f;
        KosuSonu(false);
    }

    void GencEtapBitti()
    {
        turbo = 0f; hareketAktif = false;
        Time.timeScale = 1f; yavasBitis = -1f;
        KosuSonu(true);
    }

    // Koşu bitince: istatistikler, tecrübe puanı, haftalık turnuva, oyuncu rekoru, rozetler
    void KosuSonu(bool etap)
    {
        int m = Mathf.FloorToInt(mesafe);
        IstatistikEkle("kosu", 1);
        IstatistikEkle("mesafe", m);
        IstatistikEkle("toplanan", para);
        if (komboMax > Istatistik("en_kombo")) PlayerPrefs.SetInt("st_en_kombo", komboMax);
        if (!etap && Skor > 0)
        {
            string ad = OyuncuAdi;
            int eski = OyuncuRekoru(ad);
            if (Skor > eski)
            {
                PlayerPrefs.SetInt("oy_rekor_" + ad, Skor);
                if (eski > 0) Duyur(ad + " İÇİN YENİ REKOR!", new Color(0.6f, 1f, 1f));
            }
        }
        HaftalikGuncelle(Skor, para, m, komboMax);
        XpEkle(m / 10 + para + komboMax * 2 + (etap ? 40 + etapYildiz * 20 : 0));
        RozetKontrol();
        PlayerPrefs.Save();
    }

    void GencIlerlet(float dt)
    {
        // yavaş çekim bitti mi (gerçek zamana göre)
        if (yavasBitis > 0f && Time.unscaledTime >= yavasBitis) { Time.timeScale = 1f; yavasBitis = -1f; }
        if (durum != Durum.Oyun && yavasBitis < 0f && Time.timeScale != 1f) Time.timeScale = 1f;

        // F tuşu: fotoğraf (isim yazarken değil)
        if (durum != Durum.Oyuncular && !fotoGizle)
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            bool f = kb != null && kb.fKey.wasPressedThisFrame;
#else
            bool f = Input.GetKeyDown(KeyCode.F);
#endif
            if (f) StartCoroutine(FotoCek());
        }

        float hedefFov = 0f;
        if (durum == Durum.Oyun)
        {
            float oran = Etapta ? Mathf.Clamp01(mesafe / AktifEtap.uzunluk)
                                : Mathf.Clamp01((hiz - ayar.baslangicHizi) / Mathf.Max(1f, ayar.enYuksekHiz - ayar.baslangicHizi));
            hedefFov = oran * 7f + (turbo > 0f ? 13f : 0f);
            TurboIlerlet(dt);
            if (kombo > 0 && Time.time - komboZaman > 3f) kombo = 0;   // 3 saniye bir şey yapmazsan kombo söner
            EngelGecisleri();
        }
        hizFov = Mathf.MoveTowards(hizFov, hedefFov, Time.unscaledDeltaTime * 22f);
    }

    // ================================================================ kombo
    int kombo, komboMax;
    float komboZaman;
    int KomboCarpani => 1 + Mathf.Min(4, kombo / 12);

    void KomboArttir(int a)
    {
        int eski = KomboCarpani;
        kombo += a;
        komboZaman = Time.time;
        if (kombo > komboMax) komboMax = kombo;
        int yeni = KomboCarpani;
        if (yeni > eski)
        {
            Cal(sGorev, 0.45f, 0.9f + 0.1f * yeni);
            if (efektKok != null) KivilcimAt(new Vector3(px, py + 1.4f, pz), mKivilcim, 10 + yeni * 3, 4f, 0.12f, true, 0.6f);
        }
    }

    static Color KomboRengi(int c) =>
        c >= 5 ? new Color(1f, 0.35f, 0.85f) : c == 4 ? new Color(1f, 0.45f, 0.3f) : c == 3 ? new Color(1f, 0.75f, 0.2f) : c == 2 ? new Color(0.55f, 1f, 0.45f) : Color.white;

    // Toplanan her şey komboyu büyütür; çarpan varsa para daha çok puan getirir
    void GencTopla(Tur t)
    {
        if (t == Tur.Para || t == Tur.Elma)
        {
            int c = KomboCarpani;
            bonusPuan += (t == Tur.Elma ? 25 : 5) * (c - 1);
            KomboArttir(1);
        }
        else KomboArttir(2);
    }

    // Geride kalan engeller: üstünden atlandıysa / altından kayıldıysa kombo, son anda yanından kaçıldıysa KIL PAYI
    void EngelGecisleri()
    {
        foreach (var n in nesneler)
        {
            if (n.gecildi || n.alindi || n.ucan) continue;
            if (n.tur != Tur.Kutuk && n.tur != Tur.Dal && n.tur != Tur.Kaya && n.tur != Tur.Ayi && n.tur != Tur.Dere && n.tur != Tur.Girdap && !DagTuru(n.tur)) continue;
            if (n.z > pz - 0.7f) continue;
            n.gecildi = true;
            if (dokunulmaz > 0f || ucmaSure > 0f || turbo > 0f) continue;
            float dx = Mathf.Abs(n.x - px);
            if (n.tur == Tur.Dere || n.tur == Tur.YuvarlananKutuk || n.tur == Tur.DevrilenAgac || dx < 0.75f)
            {
                KomboArttir(1);
                bonusPuan += 10 * KomboCarpani;
            }
            else if (dx < 2.3f && Time.time - sonSeritZaman < 0.45f) KilPayi(n);
        }
    }

    void KilPayi(Nesne n)
    {
        KomboArttir(2);
        int b = 40 * KomboCarpani;
        bonusPuan += b;
        Duyur("KIL PAYI! +" + b, new Color(0.45f, 0.95f, 1f));
        Cal(sGuc, 0.45f, 1.5f);
        KivilcimAt(new Vector3((n.x + px) * 0.5f, 1f, pz + 0.3f), mKivilcim, 10, 3f, 0.1f, false, 0.4f);
        IstatistikEkle("kilpayi", 1);
        // kısa yavaş çekim
        Time.timeScale = 0.45f;
        yavasBitis = Time.unscaledTime + 0.3f;
    }

    // ================================================================ turbo
    float turbo, turboIzSayac;
    float TurboCarpani => turbo > 0f && durum == Durum.Oyun ? 1.6f : 1f;
    float TurboSuresi => 3.5f + 0.7f * Seviye("turbo");

    // Yolda dönen şimşek
    void TurboGorseli(Transform t)
    {
        Golgesiz(Parca(PrimitiveType.Cylinder, t, new Vector3(0, 0, 0.06f), new Vector3(0.72f, 0.02f, 0.72f), mTurboAcik, new Vector3(90, 0, 0)));
        Parca(PrimitiveType.Cube, t, new Vector3(0.06f, 0.14f, 0), new Vector3(0.12f, 0.32f, 0.08f), mTurbo, new Vector3(0, 0, -28f));
        Parca(PrimitiveType.Cube, t, new Vector3(0f, 0f, 0), new Vector3(0.3f, 0.08f, 0.08f), mTurbo, new Vector3(0, 0, -12f));
        Parca(PrimitiveType.Cube, t, new Vector3(-0.06f, -0.14f, 0), new Vector3(0.12f, 0.32f, 0.08f), mTurbo, new Vector3(0, 0, -28f));
    }

    void TurboBasla(Vector3 nerede)
    {
        turbo = TurboSuresi;
        kayma = 0f;
        Cal(sGuc, 0.7f, 0.7f);
        KivilcimAt(nerede, mTurbo, 18, 5f, 0.14f, false, 0.6f);
        Duyur("TURBO! ENGELLERİ PARÇALA!", new Color(1f, 0.7f, 0.25f));
        sarsinti = Mathf.Max(sarsinti, 0.15f);
    }

    void TurboIlerlet(float dt)
    {
        if (turbo <= 0f) return;
        turbo -= dt;
        sarsinti = Mathf.Max(sarsinti, 0.05f);   // hafif titreme
        if (turbo <= 0f)
        {
            turbo = 0f;
            dokunulmaz = Mathf.Max(dokunulmaz, 1.2f);   // turbo bitince bir an korunursun
            Cal(sKir, 0.3f, 1.6f);
            return;
        }
        // arkada ateşli iz
        if (!Canli || efektKok == null) return;
        turboIzSayac -= dt;
        while (turboIzSayac <= 0f)
        {
            turboIzSayac += 0.025f;
            var k = BosKivilcim(PrimitiveType.Sphere);
            k.r.sharedMaterial = Random.value < 0.5f ? mTurbo : mTurboAcik;
            k.t.position = new Vector3(px + Random.Range(-0.3f, 0.3f), py + Random.Range(0.1f, 1.3f), pz - 0.4f);
            k.hiz = new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(0f, 0.8f), -hiz * 0.5f);
            k.olcek = Vector3.one * Random.Range(0.08f, 0.16f);
            k.omur = k.sure = 0.4f; k.yercekimi = false; k.kucul = true;
            k.t.localScale = k.olcek; k.t.gameObject.SetActive(true);
        }
    }

    void TurboKir(Nesne n)
    {
        n.alindi = true; n.gecildi = true;
        var yer = new Vector3(n.x, 0.7f, n.z);
        Material m = n.tur == Tur.YuvarlananKaya ? (mDagKaya != null ? mDagKaya : mKaya) : n.tur == Tur.Kaya ? (mCizgiKaya != null ? mCizgiKaya : mKaya) : n.tur == Tur.Ayi ? mAyi : mKabuk;
        KivilcimAt(yer, m, 14, 6f, 0.2f, true, 0.8f);
        KivilcimAt(yer, mTurbo, 8, 5f, 0.12f, false, 0.4f);
        Cal(sCarp, 0.5f, 1.6f);
        sarsinti = Mathf.Max(sarsinti, 0.18f);
        KomboArttir(1);
        bonusPuan += 20 * KomboCarpani;
        IstatistikEkle("turbokir", 1);
    }

    // ================================================================ havada hareketler ve kutlama
    static readonly Urun[] hareketler =
    {
        new Urun { id = "har_yok", ad = "Normal Zıplama", fiyat = 0 },
        new Urun { id = "har_takla", ad = "Ön Takla", fiyat = 250 },
        new Urun { id = "har_ters", ad = "Ters Takla", fiyat = 300 },
        new Urun { id = "har_burgu", ad = "Burgu", fiyat = 300 },
        new Urun { id = "har_yan", ad = "Yan Takla", fiyat = 400 },
    };
    string SeciliHareket => PlayerPrefs.GetString("secili_hareket", "har_yok");
    bool hareketAktif;
    float hareketBas;
    string hareketTur = "har_yok";

    void GencZipla()
    {
        string h = SeciliHareket;
        if (h == "har_yok") return;
        hareketAktif = true; hareketBas = Time.time; hareketTur = h;
    }

    void GencGovde(float dt)
    {
        if (bekci == null) return;
        Quaternion r = Quaternion.identity;
        Vector3 ek = Vector3.zero;
        if (hareketAktif)
        {
            float f = (Time.time - hareketBas) / 0.6f;
            bool indi = py - zeminY <= 0.001f && Time.time - hareketBas > 0.1f;   // kodlar_70: köprü üstünde de doğru
            if (durum != Durum.Oyun || kayma > 0f || indi) hareketAktif = false;           // yarıda kaldı
            else if (f >= 1f)
            {
                hareketAktif = false;                                                         // tamamlandı
                KomboArttir(1);
                bonusPuan += 15 * KomboCarpani;
                IstatistikEkle("hareket", 1);
                KivilcimAt(new Vector3(px, py + 1f, pz), ParilitiMalzeme, 8, 3f, 0.1f, false, 0.4f);
            }
            else
            {
                float a = Mathf.SmoothStep(0f, 1f, f) * 360f;
                switch (hareketTur)
                {
                    case "har_takla": r = Quaternion.Euler(a, 0, 0); break;
                    case "har_ters": r = Quaternion.Euler(-a, 0, 0); break;
                    case "har_burgu": r = Quaternion.Euler(0, a, 0); break;
                    default: r = Quaternion.Euler(0, 0, a); break;
                }
            }
        }
        // etap bitince kutlama: zıplayıp sallanır
        if (durum == Durum.EtapBitti && hiz <= 1f)
        {
            float tt = Time.time;
            ek = Vector3.up * Mathf.Abs(Mathf.Sin(tt * 6f)) * 0.28f;
            r = Quaternion.Euler(0, 0, Mathf.Sin(tt * 6f) * 8f);
        }
        // gövdenin ortası (yerden 0,9 m) etrafında döndür
        Vector3 merkez = bekci.position + Vector3.up * 0.9f;
        bekci.rotation = r;
        bekci.position = merkez - r * (Vector3.up * 0.9f) + ek;
    }

    // ================================================================ yeni şapkalar
    void BereYap()
    {
        Parca(PrimitiveType.Sphere, sapka, new Vector3(0, 0f, 0), new Vector3(0.34f, 0.24f, 0.34f), mBereK);
        Parca(PrimitiveType.Cylinder, sapka, new Vector3(0, -0.05f, 0), new Vector3(0.355f, 0.04f, 0.355f), mBereB);
        Parca(PrimitiveType.Sphere, sapka, new Vector3(0, 0.15f, 0), Vector3.one * 0.12f, mBereB);
    }

    void KulaklikYap()
    {
        for (int i = 0; i <= 8; i++)
        {
            float a = Mathf.PI * i / 8f;
            Golgesiz(Parca(PrimitiveType.Sphere, sapka, new Vector3(Mathf.Cos(a) * 0.2f, -0.13f + Mathf.Sin(a) * 0.15f, 0), Vector3.one * 0.05f, mKulaklik));
        }
        for (int yan = -1; yan <= 1; yan += 2)
        {
            Parca(PrimitiveType.Cylinder, sapka, new Vector3(yan * 0.21f, -0.15f, 0), new Vector3(0.13f, 0.04f, 0.13f), mKulaklik, new Vector3(0, 0, 90));
            Golgesiz(Parca(PrimitiveType.Cylinder, sapka, new Vector3(yan * 0.252f, -0.15f, 0), new Vector3(0.09f, 0.01f, 0.09f), mKulaklikNeon, new Vector3(0, 0, 90)));
        }
    }

    // ================================================================ gece neon
    void GencTema(Tema t)
    {
        if (!Canli || t == null || mKenar == null) return;
        if (t.gece)
        {
            mKenar.color = new Color(0.1f, 0.55f, 0.65f);
            Parla(mKenar, new Color(0.2f, 1.4f, 1.6f));
            mCizgi.color = new Color(1f, 0.4f, 0.9f);
            Parla(mCizgi, new Color(1.6f, 0.3f, 1.4f));
            Parla(mMantar, new Color(0.9f, 0.1f, 0.15f));
        }
        else
        {
            mKenar.color = new Color(0.62f, 0.42f, 0.25f); Sondur(mKenar);
            mCizgi.color = new Color(1f, 0.95f, 0.82f); Sondur(mCizgi);
            Sondur(mMantar);
        }
    }

    static void Sondur(Material m)
    {
        if (m == null) return;
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
        m.DisableKeyword("_EMISSION");
    }

    // ================================================================ istatistik, seviye, rozet
    static int Istatistik(string a) => PlayerPrefs.GetInt("st_" + a, 0);

    void IstatistikEkle(string a, int n)
    {
        if (n == 0) return;
        PlayerPrefs.SetInt("st_" + a, Istatistik(a) + n);
        RozetKontrol();
    }

    static int Xp => PlayerPrefs.GetInt("xp", 0);
    static int SeviyeEsigi(int lv) => 100 * lv * (lv + 1) / 2;    // 2. seviye 100, 3. seviye 300, 4. seviye 600 ...
    static int OyuncuSeviyesi(int xp) { int lv = 1; while (lv < 99 && xp >= SeviyeEsigi(lv)) lv++; return lv; }
    static string Unvan(int lv) =>
        lv < 3 ? "ÇAYLAK" : lv < 6 ? "KOŞUCU" : lv < 10 ? "İZCİ" : lv < 15 ? "KAŞİF" : lv < 20 ? "ORMAN USTASI" : "ORMAN EFSANESİ";

    void XpEkle(int x)
    {
        if (x <= 0) return;
        x *= OzelKat;   // kodlar_92: özel bölümde iki kat tecrübe
        int eski = OyuncuSeviyesi(Xp);
        PlayerPrefs.SetInt("xp", Xp + x);
        int yeni = OyuncuSeviyesi(Xp);
        Duyur("+" + x + " TECRÜBE", new Color(0.7f, 0.9f, 1f));
        if (yeni > eski)
        {
            int odul = 50 * yeni;
            toplamPara += odul;
            PlayerPrefs.SetInt("toplam_para", toplamPara);
            Duyur("SEVİYE " + yeni + "! " + Unvan(yeni) + "  +" + odul + " PARA", SARI);
            Cal(sFanfar, 0.6f, 1.1f);
        }
    }

    // Menüde seviye ve tecrübe çubuğu
    void SeviyeCubugu(float k)
    {
        int xp = Xp, lv = OyuncuSeviyesi(xp);
        int alt = lv > 1 ? SeviyeEsigi(lv - 1) : 0, ust = SeviyeEsigi(lv);
        float oran = Mathf.Clamp01((xp - alt) / (float)Mathf.Max(1, ust - alt));
        Rect c = GUILayoutUtility.GetRect(satirGenislik, 38 * k);
        GUI.Box(c, GUIContent.none, cubuk);
        if (oran > 0.02f) GUI.Box(new Rect(c.x + 3 * k, c.y + 3 * k, Mathf.Max(24 * k, (c.width - 6 * k) * oran), c.height - 6 * k), GUIContent.none, cubukDolu);
        string s = "SEVİYE " + lv + "  " + Unvan(lv) + "   " + (xp - alt) + "/" + (ust - alt);
        var st = new GUIStyle(yazi) { fontSize = Mathf.RoundToInt(19 * k) };
        Kenarli(c, s, Sigdir(st, s, c.width - 20 * k), Color.white, KOYU, 1.5f * k);
        GUILayout.Space(6 * k);
    }

    class Rozet { public string id, ad, aciklama; public System.Func<int> deger; public int hedef; }
    readonly List<Rozet> rozetler = new List<Rozet>();
    Vector2 rozetKaydir;
    bool rozetKontrolde;

    void RozetleriHazirla()
    {
        rozetler.Clear();
        rozetler.Add(new Rozet { id = "ilk", ad = "İLK ADIM", aciklama = "İlk koşunu bitir", deger = () => Istatistik("kosu"), hedef = 1 });
        rozetler.Add(new Rozet { id = "maraton", ad = "MARATONCU", aciklama = "Toplam 10.000 metre koş", deger = () => Istatistik("mesafe"), hedef = 10000 });
        rozetler.Add(new Rozet { id = "kombo", ad = "KOMBO KRALI", aciklama = "x5 komboya ulaş (48 kombo)", deger = () => Mathf.Max(Istatistik("en_kombo"), komboMax), hedef = 48 });
        rozetler.Add(new Rozet { id = "kilpayi", ad = "KIL PAYI USTASI", aciklama = "25 kez kıl payı kaç", deger = () => Istatistik("kilpayi"), hedef = 25 });
        rozetler.Add(new Rozet { id = "turbo", ad = "TURBO CANAVARI", aciklama = "Turboyla 30 engel parçala", deger = () => Istatistik("turbokir"), hedef = 30 });
        rozetler.Add(new Rozet { id = "akrobat", ad = "AKROBAT", aciklama = "Havada 50 hareket yap", deger = () => Istatistik("hareket"), hedef = 50 });
        rozetler.Add(new Rozet { id = "zengin", ad = "ZENGİN", aciklama = "Koşularda toplam 5.000 para topla", deger = () => Istatistik("toplanan"), hedef = 5000 });
        rozetler.Add(new Rozet { id = "moda", ad = "MODA İKONU", aciklama = "Marketten 5 şey satın al", deger = () => Istatistik("alisveris"), hedef = 5 });
        rozetler.Add(new Rozet { id = "etap", ad = "ETAP USTASI", aciklama = "Bütün etapları bitir", deger = BitenEtap, hedef = 8 });
        rozetler.Add(new Rozet { id = "yildiz", ad = "YILDIZ AVCISI", aciklama = "Bütün etaplarda 3 yıldız al", deger = ToplamYildiz, hedef = 24 });
        rozetler.Add(new Rozet { id = "kasif", ad = "KAŞİF", aciklama = "10. seviyeye ulaş", deger = () => OyuncuSeviyesi(Xp), hedef = 10 });
        rozetler.Add(new Rozet { id = "foto", ad = "FOTOĞRAFÇI", aciklama = "Bir fotoğraf çek", deger = () => Istatistik("foto"), hedef = 1 });
        rozetler.Add(new Rozet { id = "sampiyon", ad = "HAFTANIN ŞAMPİYONU", aciklama = "Haftalık turnuvada altın kupa al", deger = () => Istatistik("hafta_altin"), hedef = 1 });
    }

    int BitenEtap()
    {
        if (etaplar == null) return 0;
        int n = 0;
        for (int i = 0; i < etaplar.Length; i++) if (EtapYildizi(i) > 0) n++;
        return n;
    }

    int ToplamYildiz()
    {
        if (etaplar == null) return 0;
        int n = 0;
        for (int i = 0; i < etaplar.Length; i++) n += EtapYildizi(i);
        return n;
    }

    static bool RozetVar(string id) => PlayerPrefs.GetInt("rozet_" + id, 0) == 1;

    void RozetKontrol()
    {
        if (rozetKontrolde) return;
        rozetKontrolde = true;
        foreach (var r in rozetler)
        {
            if (RozetVar(r.id) || r.deger() < r.hedef) continue;
            PlayerPrefs.SetInt("rozet_" + r.id, 1);
            toplamPara += 100;
            PlayerPrefs.SetInt("toplam_para", toplamPara);
            Duyur("YENİ ROZET: " + r.ad + "  +100 PARA", new Color(1f, 0.6f, 0.9f));
            Cal(sGorev, 0.7f, 1.2f);
        }
        rozetKontrolde = false;
    }

    void RozetIcerik(float k, float w)
    {
        int kazanilan = 0;
        foreach (var r in rozetler) if (RozetVar(r.id)) kazanilan++;
        var ust = new GUIStyle(yazi) { fontSize = Mathf.RoundToInt(22 * k) };
        Rect ur = GUILayoutUtility.GetRect(w, 34 * k);
        Kenarli(ur, "KAZANILAN: " + kazanilan + " / " + rozetler.Count, ust, SARI, KAHVE, 2f * k);
        rozetKaydir = GUILayout.BeginScrollView(rozetKaydir, false, false, GUIStyle.none, GUI.skin.verticalScrollbar);
        var ad = new GUIStyle(yazi) { alignment = TextAnchor.MiddleLeft, fontSize = Mathf.RoundToInt(22 * k) };
        var kucuk = new GUIStyle(ad) { fontSize = Mathf.RoundToInt(17 * k), fontStyle = FontStyle.Normal };
        kucuk.normal.textColor = new Color(0.85f, 0.95f, 1f);
        float ic = w - 30 * k;
        foreach (var r in rozetler)
        {
            bool kazandi = RozetVar(r.id);
            Rect s = GUILayoutUtility.GetRect(ic, 62 * k);
            if (kazandi) GUI.Box(s, GUIContent.none, hap);
            GUI.DrawTexture(new Rect(s.x + 6 * k, s.y + 8 * k, 46 * k, 46 * k), kazandi ? tYildizDolu : tYildizBos);
            float x = s.x + 60 * k;
            Kenarli(new Rect(x, s.y + 2 * k, ic - 70 * k, 32 * k), r.ad, Sigdir(ad, r.ad, ic - 70 * k), kazandi ? SARI : new Color(0.8f, 0.85f, 0.9f), KAHVE, 1.5f * k);
            string alt = r.aciklama + (kazandi ? "   KAZANILDI" : "   (" + Mathf.Min(r.deger(), r.hedef) + "/" + r.hedef + ")");
            GUI.Label(new Rect(x, s.y + 32 * k, ic - 70 * k, 28 * k), alt, kucuk);
            GUILayout.Space(4 * k);
        }
        GUILayout.EndScrollView();
    }

    // ================================================================ haftalık turnuva
    static readonly string[] haftaMetin = { "Tek koşuda en yüksek skor", "Tek koşuda en çok para", "Tek koşuda en uzun mesafe (metre)", "Tek koşuda en yüksek kombo" };
    static readonly int[,] haftaHedef = { { 1500, 4000, 8000 }, { 100, 250, 450 }, { 1000, 2500, 5000 }, { 30, 70, 130 } };
    static readonly int[] haftaOdul = { 150, 350, 700 };
    static readonly string[] kupaAdi = { "BRONZ", "GÜMÜŞ", "ALTIN" };
    static readonly Color[] kupaRengi = { new Color(0.95f, 0.6f, 0.3f), new Color(0.85f, 0.88f, 0.92f), new Color(1f, 0.85f, 0.2f) };

    static int HaftaNo(System.DateTime d) => CultureInfo.InvariantCulture.Calendar.GetWeekOfYear(d, CalendarWeekRule.FirstFourDayWeek, System.DayOfWeek.Monday);
    static string HaftaAnahtari { get { var d = System.DateTime.Now; return d.Year + "_" + HaftaNo(d); } }
    static int HaftaTuru { get { var d = System.DateTime.Now; return (d.Year * 53 + HaftaNo(d)) % 4; } }

    void HaftaKontrol()
    {
        if (PlayerPrefs.GetString("hafta", "") == HaftaAnahtari) return;
        PlayerPrefs.SetString("hafta", HaftaAnahtari);
        PlayerPrefs.SetInt("hafta_en", 0);
        PlayerPrefs.SetInt("hafta_odul", 0);
        PlayerPrefs.Save();
    }

    void HaftalikGuncelle(int skor, int para2, int metre, int enKombo)
    {
        HaftaKontrol();
        int tur = HaftaTuru;
        int deger = tur == 0 ? skor : tur == 1 ? para2 : tur == 2 ? metre : enKombo;
        int en = PlayerPrefs.GetInt("hafta_en", 0);
        if (deger > en) { en = deger; PlayerPrefs.SetInt("hafta_en", en); }
        int alinan = PlayerPrefs.GetInt("hafta_odul", 0);
        for (int i = 0; i < 3; i++)
        {
            if (en < haftaHedef[tur, i] || (alinan & (1 << i)) != 0) continue;
            alinan |= 1 << i;
            toplamPara += haftaOdul[i];
            PlayerPrefs.SetInt("toplam_para", toplamPara);
            Duyur("HAFTALIK TURNUVA: " + kupaAdi[i] + " KUPA! +" + haftaOdul[i] + " PARA", kupaRengi[i]);
            Cal(sFanfar, 0.5f, 1.05f);
            if (i == 2) PlayerPrefs.SetInt("st_hafta_altin", 1);
        }
        PlayerPrefs.SetInt("hafta_odul", alinan);
    }

    void HaftalikTurnuvaKutusu(float k, float w)
    {
        HaftaKontrol();
        int tur = HaftaTuru;
        var now = System.DateTime.Now;
        int kalan = ((int)System.DayOfWeek.Monday - (int)now.DayOfWeek + 7) % 7;
        if (kalan == 0) kalan = 7;
        var bst = new GUIStyle(yazi) { fontSize = Mathf.RoundToInt(22 * k) };
        string bas = "HAFTALIK TURNUVA  (" + kalan + " gün kaldı)";
        Rect br = GUILayoutUtility.GetRect(w, 32 * k);
        Kenarli(br, bas, Sigdir(bst, bas, w), SARI, KAHVE, 2f * k);
        var kucuk = new GUIStyle(yazi) { fontSize = Mathf.RoundToInt(18 * k), fontStyle = FontStyle.Normal };
        kucuk.normal.textColor = new Color(0.85f, 0.95f, 1f);
        GUILayout.Label(haftaMetin[tur] + "  -  bu haftaki en iyin: " + PlayerPrefs.GetInt("hafta_en", 0), kucuk);
        int alinan = PlayerPrefs.GetInt("hafta_odul", 0);
        Rect satir = GUILayoutUtility.GetRect(w, 46 * k);
        float g = (w - 16 * k) / 3f;
        var ks = new GUIStyle(yazi) { fontSize = Mathf.RoundToInt(17 * k) };
        for (int i = 0; i < 3; i++)
        {
            var r = new Rect(satir.x + i * (g + 8 * k), satir.y, g, satir.height);
            bool tamam = (alinan & (1 << i)) != 0;
            GUI.Box(r, GUIContent.none, tamam ? cubukDolu : cubuk);
            string s = kupaAdi[i] + " " + haftaHedef[tur, i] + (tamam ? "  ALDIN" : "  +" + haftaOdul[i]);
            Kenarli(r, s, Sigdir(ks, s, g - 12 * k), tamam ? Color.white : kupaRengi[i], KOYU, 1.5f * k);
        }
        GUILayout.Space(6 * k);
    }

    // ================================================================ oyuncular (aynı bilgisayarda isimli rekor tablosu)
    string yeniAd = "";
    Vector2 oyuncuKaydir;
    static string OyuncuAdi => PlayerPrefs.GetString("oyuncu_adi", "OYUNCU 1");
    static int OyuncuRekoru(string ad) => PlayerPrefs.GetInt("oy_rekor_" + ad, 0);

    static List<string> OyuncuListesi()
    {
        var l = new List<string>();
        foreach (var s in PlayerPrefs.GetString("oyuncular", "").Split(';'))
            if (!string.IsNullOrEmpty(s) && !l.Contains(s)) l.Add(s);
        if (!l.Contains(OyuncuAdi)) l.Insert(0, OyuncuAdi);
        return l;
    }

    static void OyuncuSec(string ad, List<string> liste)
    {
        if (!liste.Contains(ad)) liste.Add(ad);
        PlayerPrefs.SetString("oyuncular", string.Join(";", liste));
        PlayerPrefs.SetString("oyuncu_adi", ad);
        PlayerPrefs.Save();
    }

    static string BuyukHarf(string s)
    {
        try { return s.ToUpper(new CultureInfo("tr-TR")); }
        catch { return s.ToUpperInvariant(); }
    }

    void OyuncuIcerik(float k, float w)
    {
        var liste = OyuncuListesi();
        liste.Sort((a, b) => OyuncuRekoru(b).CompareTo(OyuncuRekoru(a)));
        var kucuk = new GUIStyle(yazi) { fontSize = Mathf.RoundToInt(17 * k), fontStyle = FontStyle.Normal };
        kucuk.normal.textColor = new Color(0.85f, 0.95f, 1f);
        GUILayout.Label("Adına dokunup seç. Sonsuz koşu rekorların adınla kaydedilir.", kucuk);
        var ds = new GUIStyle(dugme) { fontSize = Mathf.RoundToInt(22 * k) };
        var ys = new GUIStyle(okDugme) { fontSize = Mathf.RoundToInt(22 * k) };
        var sag = new GUIStyle(yazi) { fontSize = Mathf.RoundToInt(24 * k), alignment = TextAnchor.MiddleRight };
        oyuncuKaydir = GUILayout.BeginScrollView(oyuncuKaydir, false, false, GUIStyle.none, GUI.skin.verticalScrollbar, GUILayout.Height(Mathf.Min(260 * k, 62 * k * liste.Count + 8 * k)));
        float bg = w * 0.62f;
        for (int i = 0; i < liste.Count; i++)
        {
            string ad = liste[i];
            bool secili = ad == OyuncuAdi;
            GUILayout.BeginHorizontal(GUILayout.Height(58 * k));
            string yz = (i + 1) + ". " + ad;
            if (HizliDugmeL(yz, Sigdir(secili ? ds : ys, yz, bg - 24 * k), GUILayout.Width(bg), GUILayout.Height(54 * k))) OyuncuSec(ad, OyuncuListesi());
            Rect r = GUILayoutUtility.GetRect(w - bg - 30 * k, 54 * k);
            Kenarli(r, OyuncuRekoru(ad).ToString(), sag, i == 0 ? SARI : Color.white, KAHVE, 2f * k);
            GUILayout.EndHorizontal();
            GUILayout.Space(4 * k);
        }
        GUILayout.EndScrollView();
        GUILayout.Space(8 * k);
        GUILayout.Label("YENİ OYUNCU EKLE:", kucuk);
        GUILayout.BeginHorizontal();
        var tf = new GUIStyle(GUI.skin.textField) { fontSize = Mathf.RoundToInt(26 * k), alignment = TextAnchor.MiddleLeft };
        yeniAd = GUILayout.TextField(yeniAd ?? "", 12, tf, GUILayout.Height(54 * k), GUILayout.Width(w * 0.6f));
        if (HizliDugmeL("EKLE", ds, GUILayout.Height(54 * k)))
        {
            string ad = BuyukHarf((yeniAd ?? "").Replace(";", "").Replace("|", "").Trim());
            if (ad.Length > 0) { OyuncuSec(ad, OyuncuListesi()); yeniAd = ""; Cal(sGuc, 0.4f, 1.3f); }
        }
        GUILayout.EndHorizontal();
    }

    // ================================================================ ekran: kombo göstergesi, fotoğraf düğmesi, flaş
    bool fotoGizle;
    string sonFotoYolu;
    float sonFotoZaman = -10f, flasZaman = -10f;

    void GencHud(float k, float W, float H)
    {
        // kombo göstergesi (skorun altında)
        if (durum == Durum.Oyun && kombo > 0)
        {
            // SKOR kutusunun altında, küçük ve okunur; yanında yer yoksa güç yazısının altına iner
            int c = KomboCarpani;
            float bos = W / 2 - 180 * k - 14 * k;                       // ortadaki etap çubuğunun solunda kalan yer
            bool yanda = bos >= 150 * k;
            float gen = yanda ? Mathf.Min(200 * k, bos - 6 * k) : 200 * k;
            Rect r = new Rect(14 * k, yanda ? 82 * k : (Etapta ? 176 : 138) * k, gen, 38 * k);
            DuzKutu(r, new Color(0.02f, 0.12f, 0.18f, 0.72f));
            var st = new GUIStyle(yazi) { fontSize = Mathf.RoundToInt(20 * k), alignment = TextAnchor.MiddleLeft };
            string s = "KOMBO " + kombo + (c > 1 ? "  x" + c : "");
            Kenarli(new Rect(r.x + 10 * k, r.y - 3 * k, r.width - 16 * k, r.height), s, Sigdir(st, s, r.width - 16 * k), KomboRengi(c), KOYU, 1.5f * k);
            float kalan = Mathf.Clamp01(1f - (Time.time - komboZaman) / 3f);
            if (kalan > 0.03f) DuzKutu(new Rect(r.x + 8 * k, r.yMax - 7 * k, (r.width - 16 * k) * kalan, 4 * k), KomboRengi(Mathf.Max(2, c)));
        }

        // fotoğraf düğmesi
        bool fotoOlur = durum == Durum.Menu || durum == Durum.Duraklat
                        || (durum == Durum.Bitti && Time.time - bittiZaman > 1.4f)
                        || (durum == Durum.EtapBitti && Time.time - etapBitisZaman > 1.3f);
        if (fotoOlur)
        {
            float y = durum == Durum.Duraklat ? 84 * k : 12 * k;
            var fs = new GUIStyle(okDugme) { fontSize = Mathf.RoundToInt(22 * k) };
            Rect fr = new Rect(W - 14 * k - 200 * k, y, 200 * k, 56 * k);
            if (HizliDugme(fr, "FOTOĞRAF", Sigdir(fs, "FOTOĞRAF", fr.width - 24 * k))) StartCoroutine(FotoCek());
            if (!string.IsNullOrEmpty(sonFotoYolu) && Time.unscaledTime - sonFotoZaman < 8f)
            {
                Rect ar = new Rect(fr.x, fr.yMax + 6 * k, fr.width, 50 * k);
                var ys = new GUIStyle(dugme) { fontSize = Mathf.RoundToInt(20 * k) };
                if (HizliDugme(ar, "FOTOĞRAFI AÇ", Sigdir(ys, "FOTOĞRAFI AÇ", ar.width - 24 * k)))
                    Application.OpenURL("file:///" + sonFotoYolu.Replace("\\", "/"));
            }
        }

        // flaş
        float fg = Time.unscaledTime - flasZaman;
        if (fg < 0.4f)
        {
            var eski = GUI.color;
            GUI.color = new Color(1, 1, 1, 1f - fg / 0.4f);
            GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture);
            GUI.color = eski;
        }
    }

    // Kenarlıksız düz renkli kutu (küçük boylarda bozulmaz)
    static void DuzKutu(Rect r, Color renk)
    {
        if (r.width <= 0f || r.height <= 0f) return;
        var eski = GUI.color;
        GUI.color = new Color(renk.r, renk.g, renk.b, renk.a * eski.a);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = eski;
    }

    IEnumerator FotoCek()
    {
        if (fotoGizle) yield break;
        fotoGizle = true;
        yield return null;                       // yazılar gizlenmiş bir kare çizilsin
        yield return new WaitForEndOfFrame();
        Texture2D tex = null;
        try
        {
            tex = ScreenCapture.CaptureScreenshotAsTexture();
            // kodlar_58: telefonda galeriye (Resimler/OrmanKosusu), bilgisayarda Resimler\OrmanKosusu klasörüne
            string yol = ResimKaydet(tex.EncodeToPNG(), "OrmanKosusu_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
            sonFotoYolu = Application.platform == RuntimePlatform.Android ? null : yol;
            sonFotoZaman = Time.unscaledTime; flasZaman = Time.unscaledTime;
            Duyur(Application.platform == RuntimePlatform.Android ? "FOTOĞRAF GALERİYE KAYDEDİLDİ" : "FOTOĞRAF KAYDEDİLDİ: Resimler\\OrmanKosusu", Color.white);
            Cal(sKasa, 0.5f, 1.4f);
            IstatistikEkle("foto", 1);
            PlayerPrefs.Save();
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Orman Koşusu: fotoğraf kaydedilemedi: " + e.Message);
            Duyur("FOTOĞRAF KAYDEDİLEMEDİ", new Color(1f, 0.5f, 0.4f));
        }
        finally
        {
            fotoGizle = false;
            if (tex != null) Destroy(tex);
        }
    }
}
