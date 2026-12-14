using System.Collections.Generic;
using UnityEngine;

// ORMAN KOŞUSU - kodlar_77: YILBAŞI ETKİNLİĞİ, SEZON AVI ve ORMAN DOSTLARI
//  1) YILBAŞI (13 Aralık - 6 Ocak): yol kenarında süslü çamlar ve kardan adamlar,
//     yolda hediye paketleri, Noel şapkası (Sezon Avı ödülü)
//  2) SEZON AVI: her mevsimin kendi jetonu (kışın kar tanesi, yılbaşında hediye paketi,
//     baharda çiçek, yazın güneş, sonbaharda yaprak). 20 basamaklı ödül yolu; jeton
//     topladıkça basamaklar kendiliğinden açılır, ödül hemen verilir
//  3) ORMAN DOSTLARI: yanında koşan hayvan dost
//     SİNCAP FINDIK  : yan şeritteki paraları sana getirir
//     TAVŞAN PAMUK   : her koşuya kalkanla başlarsın
//     YAVRU AYI BOZO : sezon jetonlarını 2 kat sayar (Sezon Avı'nın son ödülü)
public partial class OrmanOyunu
{
    // ================================================================ genel
    bool yilbasiHazir;

    static bool YilbasiZamani
    {
        get { var d = System.DateTime.Now; return (d.Month == 12 && d.Day >= 13) || (d.Month == 1 && d.Day <= 6); }
    }

    // YeniKur çağırır
    void YilbasiKur()
    {
        YilbasiMalzemeleri();
        if (YilbasiZamani)
        {
            int yil = System.DateTime.Now.Month == 12 ? System.DateTime.Now.Year : System.DateTime.Now.Year - 1;
            string an = "yilbasi_duyuru_" + yil;
            if (PlayerPrefs.GetInt(an, 0) == 0)
            {
                PlayerPrefs.SetInt(an, 1);
                PlayerPrefs.Save();
                Duyur("YILBAŞI ETKİNLİĞİ BAŞLADI! YOLDAKİ HEDİYE PAKETLERİNİ TOPLA", new Color(1f, 0.45f, 0.4f));
            }
        }
        yilbasiHazir = true;
    }

    // YeniSifirla çağırır (koşu başlamadan, menüye dönerken)
    void YilbasiSifirla()
    {
        foreach (var s in susler) if (s.t != null) Destroy(s.t.gameObject);
        susler.Clear();
        susSayac = 25f;
        if (dost != null) dost.gameObject.SetActive(false);
    }

    // YeniBasla çağırır (her koşunun başında)
    void YilbasiBasla()
    {
        if (!yilbasiHazir) return;
        if (SeciliDost == DOST_TAVSAN)
        {
            kalkan = true;
            Duyur("PAMUK SENİ KORUYOR: KALKANLA BAŞLADIN", new Color(0.75f, 0.95f, 1f));
        }
        dostX = px + 0.85f;
        dostY = 0f;
    }

    // YeniIlerlet çağırır (her kare)
    void YilbasiIlerlet(float dt)
    {
        if (!yilbasiHazir) return;
        YilbasiSusleri(dt);
        DostGuncelle(dt);
    }

    // ================================================================ malzemeler
    Material mNoelKirmizi, mNoelBeyaz, mNoelYesil, mNoelAltin, mSusKirmizi, mSusMavi, mSusSari, mSusPembe, mNoelYildiz, mAtki, mHavuc, mKomur;
    Material mJetonKar, mJetonCicek, mJetonCicekOrta, mJetonGunes, mJetonYaprak;

    void YilbasiMalzemeleri()
    {
        if (mNoelKirmizi != null) return;
        mNoelKirmizi = Mat(null, new Color(0.86f, 0.1f, 0.12f), 0.35f);
        mNoelBeyaz = Mat(null, new Color(0.97f, 0.97f, 0.97f), 0.15f);
        mNoelYesil = Mat(null, new Color(0.08f, 0.36f, 0.16f), 0.15f);
        mNoelAltin = Parla(Mat(null, new Color(1f, 0.8f, 0.2f), 0.85f), new Color(0.45f, 0.3f, 0.02f));
        mSusKirmizi = Parla(Mat(null, new Color(1f, 0.15f, 0.15f), 0.9f), new Color(0.6f, 0.02f, 0.02f));
        mSusMavi = Parla(Mat(null, new Color(0.25f, 0.55f, 1f), 0.9f), new Color(0.05f, 0.2f, 0.6f));
        mSusSari = Parla(Mat(null, new Color(1f, 0.85f, 0.2f), 0.9f), new Color(0.6f, 0.45f, 0.02f));
        mSusPembe = Parla(Mat(null, new Color(1f, 0.4f, 0.8f), 0.9f), new Color(0.55f, 0.08f, 0.4f));
        mNoelYildiz = Parla(Mat(null, new Color(1f, 0.9f, 0.3f), 0.9f), new Color(1f, 0.75f, 0.1f));
        mAtki = Mat(null, new Color(0.9f, 0.12f, 0.15f), 0.2f);
        mHavuc = Mat(null, new Color(1f, 0.5f, 0.1f), 0.3f);
        mKomur = Mat(null, new Color(0.05f, 0.05f, 0.06f), 0.6f);
        mJetonKar = Parla(Mat(null, new Color(0.85f, 0.95f, 1f), 0.9f), new Color(0.3f, 0.55f, 0.9f));
        mJetonCicek = Parla(Mat(null, new Color(1f, 0.45f, 0.75f), 0.6f), new Color(0.5f, 0.1f, 0.35f));
        mJetonCicekOrta = Parla(Mat(null, new Color(1f, 0.85f, 0.2f), 0.6f), new Color(0.5f, 0.38f, 0.02f));
        mJetonGunes = Parla(Mat(null, new Color(1f, 0.75f, 0.1f), 0.7f), new Color(0.9f, 0.5f, 0.02f));
        mJetonYaprak = Parla(Mat(null, new Color(0.95f, 0.45f, 0.1f), 0.4f), new Color(0.5f, 0.18f, 0.02f));
    }

    GameObject KoniParca(Transform ebeveyn, Vector3 konum, Vector3 olcek, Material m, Vector3 aci = default)
    {
        var g = new GameObject("Koni");
        g.transform.SetParent(ebeveyn, false);
        g.transform.localPosition = konum;
        g.transform.localScale = olcek;
        g.transform.localRotation = Quaternion.Euler(aci);
        g.AddComponent<MeshFilter>().sharedMesh = Koni();
        g.AddComponent<MeshRenderer>().sharedMaterial = m;
        return g;
    }

    // ================================================================ 1) SEZON AVI
    const int KADEME = 20;          // basamak sayısı
    const int KADEME_JETON = 8;     // bir basamak için gereken jeton

    static int SezonYili { get { var d = System.DateTime.Now; return d.Month <= 2 ? d.Year - 1 : d.Year; } }
    static string SezonAnahtari => "sav_" + SezonYili + "_" + SezonNo;
    static int SezonJeton
    {
        get => PlayerPrefs.GetInt(SezonAnahtari + "_j", 0);
        set { PlayerPrefs.SetInt(SezonAnahtari + "_j", Mathf.Max(0, value)); PlayerPrefs.Save(); }
    }
    static int AlinanKademe
    {
        get => PlayerPrefs.GetInt(SezonAnahtari + "_k", 0);
        set { PlayerPrefs.SetInt(SezonAnahtari + "_k", Mathf.Clamp(value, 0, KADEME)); PlayerPrefs.Save(); }
    }
    static string JetonAdi =>
        YilbasiZamani ? "HEDİYE PAKETİ" : SezonNo == 0 ? "KAR TANESİ" : SezonNo == 1 ? "ÇİÇEK" : SezonNo == 2 ? "GÜNEŞ" : "YAPRAK";
    static string JetonKisa =>
        YilbasiZamani ? "HEDİYE" : SezonNo == 0 ? "KAR" : SezonNo == 1 ? "ÇİÇEK" : SezonNo == 2 ? "GÜNEŞ" : "YAPRAK";
    static string SezonAviAdi => (YilbasiZamani ? "YILBAŞI " : SEZON_ADI[SezonNo] + " ") + "SEZON AVI";

    // Yolda sıra üretilirken (YeniSira çağırır): bazen 3 jetonluk bir dizi koyar
    void SezonJetonSirasi(float z)
    {
        if (!yilbasiHazir || NehirTema || ogreticiAdim >= 0 || z < 60f) return;
        if (Random.value > 0.075f) return;
        int s = Random.Range(-1, 2);
        for (int i = 0; i < 3; i++)
        {
            float jz = z - 12f + i * 2.2f;
            var n = NesneYap(Tur.Jeton, s * SERIT, jz);
            n.y += ZeminBul(n.x, jz);
        }
    }

    // YeniNesneYap çağırır: jetonun görünüşü mevsime göre
    void JetonYap(Nesne n)
    {
        YilbasiMalzemeleri();
        var t = n.go.transform;
        n.y = 0.95f;
        if (YilbasiZamani)   // hediye paketi
        {
            Parca(PrimitiveType.Cube, t, Vector3.zero, Vector3.one * 0.5f, Random.value < 0.5f ? mNoelKirmizi : mNoelYesil);
            Golgesiz(Parca(PrimitiveType.Cube, t, Vector3.zero, new Vector3(0.54f, 0.54f, 0.12f), mNoelAltin));
            Golgesiz(Parca(PrimitiveType.Cube, t, Vector3.zero, new Vector3(0.12f, 0.54f, 0.54f), mNoelAltin));
            Golgesiz(Parca(PrimitiveType.Sphere, t, new Vector3(-0.09f, 0.3f, 0), new Vector3(0.18f, 0.11f, 0.11f), mNoelAltin));
            Golgesiz(Parca(PrimitiveType.Sphere, t, new Vector3(0.09f, 0.3f, 0), new Vector3(0.18f, 0.11f, 0.11f), mNoelAltin));
            return;
        }
        switch (SezonNo)
        {
            case 0:   // kar tanesi: üç çapraz kol
                for (int i = 0; i < 3; i++)
                {
                    Golgesiz(Parca(PrimitiveType.Cube, t, Vector3.zero, new Vector3(0.62f, 0.07f, 0.07f), mJetonKar, new Vector3(0, 0, i * 60f)));
                    for (int u = -1; u <= 1; u += 2)
                    {
                        float a = i * 60f * Mathf.Deg2Rad;
                        var uc = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * 0.22f * u;
                        Golgesiz(Parca(PrimitiveType.Cube, t, uc, new Vector3(0.16f, 0.05f, 0.05f), mJetonKar, new Vector3(0, 0, i * 60f + 90f)));
                    }
                }
                Golgesiz(Parca(PrimitiveType.Sphere, t, Vector3.zero, Vector3.one * 0.14f, mJetonKar));
                break;
            case 1:   // çiçek
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3f;
                    Golgesiz(Parca(PrimitiveType.Sphere, t, new Vector3(Mathf.Cos(a) * 0.17f, Mathf.Sin(a) * 0.17f, 0), new Vector3(0.2f, 0.2f, 0.08f), mJetonCicek));
                }
                Golgesiz(Parca(PrimitiveType.Sphere, t, new Vector3(0, 0, -0.02f), new Vector3(0.18f, 0.18f, 0.12f), mJetonCicekOrta));
                break;
            case 2:   // güneş
                Golgesiz(Parca(PrimitiveType.Sphere, t, Vector3.zero, new Vector3(0.36f, 0.36f, 0.14f), mJetonGunes));
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4f;
                    Golgesiz(Parca(PrimitiveType.Cube, t, new Vector3(Mathf.Cos(a) * 0.29f, Mathf.Sin(a) * 0.29f, 0), new Vector3(0.12f, 0.06f, 0.05f), mJetonGunes, new Vector3(0, 0, i * 45f)));
                }
                break;
            default:  // sonbahar yaprağı
                Golgesiz(Parca(PrimitiveType.Sphere, t, Vector3.zero, new Vector3(0.34f, 0.5f, 0.06f), mJetonYaprak, new Vector3(0, 0, 25f)));
                Golgesiz(Parca(PrimitiveType.Cube, t, new Vector3(0.08f, -0.28f, 0), new Vector3(0.04f, 0.18f, 0.04f), mKabuk, new Vector3(0, 0, 25f)));
                break;
        }
    }

    // YeniTopla çağırır
    void JetonAl(Vector3 nerede)
    {
        YilbasiMalzemeleri();
        int ek = SeciliDost == DOST_AYI ? 2 : 1;
        int j = SezonJeton + ek;
        SezonJeton = j;
        Material km = YilbasiZamani ? mNoelKirmizi : SezonNo == 0 ? mJetonKar : SezonNo == 1 ? mJetonCicek : SezonNo == 2 ? mJetonGunes : mJetonYaprak;
        KivilcimAt(nerede, km, 8, 3f, 0.1f, true, 0.5f);
        KivilcimAt(nerede, mNoelAltin, 6, 3f, 0.08f, true, 0.5f);
        Cal(sGorev, 0.35f, 1.35f + 0.02f * (j % KADEME_JETON));
        int alinan = AlinanKademe;
        if (alinan >= KADEME) { para += 2; return; }   // ödül yolu bitti: her jeton biraz para
        int hedef = Mathf.Min(KADEME, j / KADEME_JETON);
        while (alinan < hedef)
        {
            alinan++;
            AlinanKademe = alinan;
            string od = KademeOdulu(alinan, true);
            Cal(sFanfar, 0.55f, 1.1f);
            KivilcimAt(new Vector3(px, py + 1.4f, pz + 0.5f), mNoelAltin, 22, 5f, 0.13f, true, 0.9f);
            Duyur("SEZON AVI " + alinan + ". BASAMAK: " + od, SARI);
        }
    }

    // i. basamağın ödülü; ver = true ise ödülü de verir
    string KademeOdulu(int i, bool ver)
    {
        switch (i)
        {
            case 1: return ParaOdul(300, ver);
            case 2: if (ver) Anahtar += 1; return "1 ANAHTAR";
            case 3: if (ver) KutuSayisi += 1; return "GİZEMLİ KUTU";
            case 4: if (ver) KaykayHak += 3; return "3 KAYKAY HAKKI";
            case 5: return SezonNo == 0 ? SapkaOdul("sapka_noel", "NOEL ŞAPKASI", ver) : ParaOdul(600, ver);
            case 6: return ParaOdul(500, ver);
            case 7: if (ver) Takviye += 1; return "BAŞLANGIÇ TAKVİYESİ";
            case 8: if (ver) Anahtar += 2; return "2 ANAHTAR";
            case 9: if (ver) KutuSayisi += 2; return "2 GİZEMLİ KUTU";
            case 10: return DostOdul(DOST_SINCAP, ver);
            case 11: return ParaOdul(700, ver);
            case 12: if (ver) KaykayHak += 5; return "5 KAYKAY HAKKI";
            case 13: if (ver) Anahtar += 3; return "3 ANAHTAR";
            case 14: if (ver) KutuSayisi += 2; return "2 GİZEMLİ KUTU";
            case 15: return ParaOdul(1000, ver);
            case 16: if (ver) Takviye += 2; return "2 BAŞLANGIÇ TAKVİYESİ";
            case 17: if (ver) Anahtar += 3; return "3 ANAHTAR";
            case 18: if (ver) KutuSayisi += 3; return "3 GİZEMLİ KUTU";
            case 19: return ParaOdul(1500, ver);
            default: return DostOdul(DOST_AYI, ver);
        }
    }

    string ParaOdul(int p, bool ver)
    {
        if (ver) { toplamPara += p; PlayerPrefs.SetInt("toplam_para", toplamPara); PlayerPrefs.Save(); }
        return p + " PARA";
    }

    string SapkaOdul(string id, string ad, bool ver)
    {
        if (!ver) return ad;
        if (PlayerPrefs.GetInt("al_" + id, 0) == 1) return ParaOdul(600, true) + " (ŞAPKA ZATEN VAR)";
        PlayerPrefs.SetInt("al_" + id, 1);
        PlayerPrefs.SetString("secili_sapka", id);   // hemen giysin
        PlayerPrefs.Save();
        SapkaTak();
        return ad;
    }

    string DostOdul(string id, bool ver)
    {
        string ad = DostAdi(id);
        if (!ver) return ad;
        if (DostSahip(id)) return ParaOdul(1000, true) + " (" + ad + " ZATEN VAR)";
        PlayerPrefs.SetInt("al_" + id, 1);
        PlayerPrefs.SetString("secili_dost", id);
        PlayerPrefs.Save();
        return ad + " SENİNLE!";
    }

    // Oyun sırasında sağ üstte: toplanan jeton ve basamak
    void SezonAviHud(float k, float W, float y)
    {
        int j = SezonJeton, al = AlinanKademe;
        if (j <= 0 && !YilbasiZamani) return;
        var st = new GUIStyle(yazi) { fontSize = Mathf.RoundToInt(18 * k), alignment = TextAnchor.MiddleRight };
        string s = al >= KADEME ? JetonKisa + "  " + j + "  (TAMAM)" : JetonKisa + "  " + (j % KADEME_JETON) + "/" + KADEME_JETON + "  BASAMAK " + al;
        float gen = 300 * k;
        Rect r = new Rect(W - 14 * k - gen, y, gen, 32 * k);
        DuzKutu(r, new Color(0.25f, 0.03f, 0.05f, 0.6f));
        Kenarli(new Rect(r.x, r.y, r.width - 10 * k, r.height), s, Sigdir(st, s, r.width - 20 * k), new Color(1f, 0.85f, 0.85f), KOYU, 1.5f * k);
    }

    // Ana menüdeki düğme (MenuYeniDugmeler çağırır)
    void SezonAviDugmesi(float k, GUIStyle st)
    {
        GUILayout.Space(6 * k);
        string yz = SezonAviAdi + "   " + AlinanKademe + "/" + KADEME;
        var ds = YilbasiZamani ? new GUIStyle(dugme) { fontSize = Mathf.RoundToInt(st.fontSize * (1f + 0.04f * Mathf.Sin(Time.unscaledTime * 5f))) } : st;
        if (HizliDugmeL(yz, Sigdir(ds, yz, satirGenislik - 40 * k), GUILayout.Height(58 * k))) { durum = Durum.SezonAvi; sezonKaydir = Vector2.zero; }
    }

    Vector2 sezonKaydir;

    // SEZON AVI ekranı (EkEkran çağırır)
    void SezonAviIcerik(float k, float w)
    {
        sezonKaydir = GUILayout.BeginScrollView(sezonKaydir, false, false, GUIStyle.none, GUI.skin.verticalScrollbar);
        sezonKaydir = SurukleKaydir(sezonKaydir);
        kaydirmaAlani++;   // kodlar_87: parmakla kaydırılan listede düğme parmak kalkınca çalışır (kaydırırken yanlışlıkla basılmasın)
        float ic = w - 30 * k;
        var ad = new GUIStyle(yazi) { alignment = TextAnchor.MiddleLeft, fontSize = Mathf.RoundToInt(23 * k) };
        var kucuk = new GUIStyle(ad) { fontSize = Mathf.RoundToInt(17 * k), fontStyle = FontStyle.Normal, wordWrap = true };
        kucuk.normal.textColor = new Color(0.85f, 0.95f, 1f);
        var ds = new GUIStyle(dugme) { fontSize = Mathf.RoundToInt(21 * k) };
        var ys = new GUIStyle(okDugme) { fontSize = Mathf.RoundToInt(21 * k) };
        float dg = Mathf.Min(200 * k, ic * 0.4f);

        int j = SezonJeton, al = AlinanKademe;
        Rect br = GUILayoutUtility.GetRect(ic, 36 * k);
        string bas = SezonAviAdi + ":  " + j + " " + JetonAdi;
        Kenarli(br, bas, Sigdir(ad, bas, ic), YilbasiZamani ? new Color(1f, 0.6f, 0.55f) : SARI, KOYU, 1.5f * k);

        // sonraki basamağa ilerleme çubuğu
        Rect c = GUILayoutUtility.GetRect(ic, 30 * k);
        GUI.Box(c, GUIContent.none, cubuk);
        float oran = al >= KADEME ? 1f : (j % KADEME_JETON) / (float)KADEME_JETON;
        if (oran > 0.02f) GUI.Box(new Rect(c.x + 3 * k, c.y + 3 * k, Mathf.Max(24 * k, (c.width - 6 * k) * oran), c.height - 6 * k), GUIContent.none, cubukDolu);
        var cy = new GUIStyle(yazi) { fontSize = Mathf.RoundToInt(16 * k) };
        string cyz = al >= KADEME ? "ÖDÜL YOLU TAMAM!" : "SONRAKİ BASAMAK: " + (j % KADEME_JETON) + " / " + KADEME_JETON;
        Kenarli(c, cyz, cy, Color.white, KOYU, 1.5f * k);
        GUILayout.Label(JetonAdi + " jetonlarını koşarken yoldan topla. Her " + KADEME_JETON + " jetonda bir basamak açılır, ödülü hemen verilir. Ödüller mevsim bitene kadar senin.", kucuk);
        GUILayout.Space(8 * k);

        // ödül yolu
        for (int i = 1; i <= KADEME; i++)
        {
            bool alindi = i <= al, sonraki = i == al + 1;
            Rect r = GUILayoutUtility.GetRect(ic, 40 * k);
            if (sonraki) GUI.Box(r, GUIContent.none, hap);
            Color renk = alindi ? new Color(0.6f, 1f, 0.5f) : sonraki ? SARI : new Color(0.75f, 0.8f, 0.85f);
            string od = KademeOdulu(i, false);
            if (i == 10 || i == KADEME || (i == 5 && SezonNo == 0)) od = "» " + od;
            Kenarli(new Rect(r.x + 8 * k, r.y, 70 * k, r.height), i + ".", ad, renk, KOYU, 1.5f * k);
            Kenarli(new Rect(r.x + 70 * k, r.y, ic - 70 * k - dg * 0.6f, r.height), od, Sigdir(ad, od, ic - 70 * k - dg * 0.6f), renk, KOYU, 1.5f * k);
            var sag = new GUIStyle(ad) { alignment = TextAnchor.MiddleRight, fontSize = Mathf.RoundToInt(18 * k) };
            string durumYazi = alindi ? "ALINDI" : (i * KADEME_JETON) + " JETON";
            Kenarli(new Rect(r.x, r.y, ic - 8 * k, r.height), durumYazi, sag, renk, KOYU, 1.2f * k);
            GUILayout.Space(2 * k);
        }
        GUILayout.Space(12 * k);

        // orman dostları
        Rect dr = GUILayoutUtility.GetRect(ic, 36 * k);
        Kenarli(dr, "ORMAN DOSTLARI", ad, SARI, KAHVE, 1.5f * k);
        GUILayout.Label("Seçtiğin dost koşarken yanında zıplar ve sana yardım eder.", kucuk);
        string secili = SeciliDost;
        foreach (var id in DOSTLAR)
        {
            GUILayout.BeginHorizontal(GUILayout.Height(66 * k));
            GUILayout.BeginVertical();
            string dad = DostAdi(id);
            GUILayout.Label(dad, Sigdir(ad, dad, ic - dg - 20 * k), GUILayout.Height(32 * k));
            GUILayout.Label(DostGucu(id), kucuk, GUILayout.Height(28 * k));
            GUILayout.EndVertical();
            bool sahip = DostSahip(id);
            int fiyat = DostFiyati(id);
            string yz; GUIStyle bst;
            if (sahip && secili == id) { yz = "ÇIKAR"; bst = ys; }
            else if (sahip) { yz = "SEÇ"; bst = ds; }
            else if (fiyat < 0) { yz = KADEME + ". BASAMAK"; bst = ys; GUI.enabled = false; }
            else { yz = fiyat + " PARA"; bst = ds; GUI.enabled = toplamPara >= fiyat; }
            if (HizliDugmeL(yz, Sigdir(bst, yz, dg - 24 * k), GUILayout.Width(dg), GUILayout.Height(54 * k)))
            {
                if (sahip && secili == id) { PlayerPrefs.SetString("secili_dost", ""); PlayerPrefs.Save(); Cal(sSerit, 0.4f, 0.9f); }
                else
                {
                    if (!sahip && fiyat >= 0 && Satinal(fiyat)) { PlayerPrefs.SetInt("al_" + id, 1); sahip = true; }
                    if (sahip) { PlayerPrefs.SetString("secili_dost", id); PlayerPrefs.Save(); Cal(sGuc, 0.4f, 1.3f); }
                }
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            GUILayout.Space(4 * k);
        }
        kaydirmaAlani = Mathf.Max(0, kaydirmaAlani - 1);
        GUILayout.EndScrollView();
    }

    // ================================================================ 2) ORMAN DOSTLARI
    const string DOST_SINCAP = "dost_sincap", DOST_TAVSAN = "dost_tavsan", DOST_AYI = "dost_ayi";
    static readonly string[] DOSTLAR = { DOST_SINCAP, DOST_TAVSAN, DOST_AYI };
    static string SeciliDost => PlayerPrefs.GetString("secili_dost", "");
    static bool DostSahip(string id) => PlayerPrefs.GetInt("al_" + id, 0) == 1;
    static string DostAdi(string id) => id == DOST_SINCAP ? "SİNCAP FINDIK" : id == DOST_TAVSAN ? "TAVŞAN PAMUK" : "YAVRU AYI BOZO";
    static string DostGucu(string id) =>
        id == DOST_SINCAP ? "Yan şeritteki paraları sana getirir" :
        id == DOST_TAVSAN ? "Her koşuya kalkanla başlarsın" : "Sezon jetonlarını 2 kat sayar";
    static int DostFiyati(string id) => id == DOST_SINCAP ? 1500 : id == DOST_TAVSAN ? 2500 : -1;   // -1: sadece Sezon Avı ödülü

    Transform dost, dostKuyruk, dostBas;
    string dostTur = "";
    float dostFaz, dostX, dostY;

    void DostYap(string id)
    {
        if (dost != null) Destroy(dost.gameObject);
        dostKuyruk = dostBas = null;
        dostTur = id;
        dost = new GameObject("OrmanDostu").transform;
        var g = new GameObject("Govde").transform;   // dost +z yönüne (koşu yönü) bakar
        g.SetParent(dost, false);
        if (id == DOST_SINCAP)
        {
            Parca(PrimitiveType.Capsule, g, new Vector3(0, 0.2f, 0), new Vector3(0.17f, 0.17f, 0.16f), mSincap);
            dostBas = new GameObject("Bas").transform; dostBas.SetParent(g, false); dostBas.localPosition = new Vector3(0, 0.43f, 0.04f);
            Parca(PrimitiveType.Sphere, dostBas, Vector3.zero, Vector3.one * 0.16f, mSincap);
            Parca(PrimitiveType.Sphere, dostBas, new Vector3(-0.05f, 0.08f, 0), new Vector3(0.045f, 0.065f, 0.03f), mSincap);
            Parca(PrimitiveType.Sphere, dostBas, new Vector3(0.05f, 0.08f, 0), new Vector3(0.045f, 0.065f, 0.03f), mSincap);
            Golgesiz(Parca(PrimitiveType.Sphere, dostBas, new Vector3(-0.04f, 0.02f, 0.065f), Vector3.one * 0.03f, mSiyah));
            Golgesiz(Parca(PrimitiveType.Sphere, dostBas, new Vector3(0.04f, 0.02f, 0.065f), Vector3.one * 0.03f, mSiyah));
            dostKuyruk = new GameObject("Kuyruk").transform; dostKuyruk.SetParent(g, false); dostKuyruk.localPosition = new Vector3(0, 0.12f, -0.1f);
            Parca(PrimitiveType.Sphere, dostKuyruk, new Vector3(0, 0.13f, -0.08f), new Vector3(0.17f, 0.3f, 0.15f), mSincap, new Vector3(-20, 0, 0));
            Parca(PrimitiveType.Sphere, dostKuyruk, new Vector3(0, 0.32f, -0.02f), new Vector3(0.15f, 0.17f, 0.15f), mSincap);
        }
        else if (id == DOST_TAVSAN)
        {
            var m = mTavsanKis != null ? mTavsanKis : mBeyaz;
            Parca(PrimitiveType.Sphere, g, new Vector3(0, 0.2f, 0), new Vector3(0.32f, 0.28f, 0.42f), m);
            dostBas = new GameObject("Bas").transform; dostBas.SetParent(g, false); dostBas.localPosition = new Vector3(0, 0.37f, 0.2f);
            Parca(PrimitiveType.Sphere, dostBas, Vector3.zero, Vector3.one * 0.22f, m);
            Parca(PrimitiveType.Capsule, dostBas, new Vector3(-0.05f, 0.18f, -0.02f), new Vector3(0.06f, 0.13f, 0.045f), m, new Vector3(-10, 0, -8));
            Parca(PrimitiveType.Capsule, dostBas, new Vector3(0.05f, 0.18f, -0.02f), new Vector3(0.06f, 0.13f, 0.045f), m, new Vector3(-10, 0, 8));
            Golgesiz(Parca(PrimitiveType.Sphere, dostBas, new Vector3(-0.06f, 0.03f, 0.09f), Vector3.one * 0.035f, mSiyah));
            Golgesiz(Parca(PrimitiveType.Sphere, dostBas, new Vector3(0.06f, 0.03f, 0.09f), Vector3.one * 0.035f, mSiyah));
            Golgesiz(Parca(PrimitiveType.Sphere, dostBas, new Vector3(0, -0.01f, 0.11f), Vector3.one * 0.03f, mSusPembe != null ? mSusPembe : mSiyah));
            Golgesiz(Parca(PrimitiveType.Sphere, g, new Vector3(0, 0.25f, -0.22f), Vector3.one * 0.12f, mBeyazEk != null ? mBeyazEk : mBeyaz));
        }
        else   // yavru ayı, kırmızı atkılı
        {
            YilbasiMalzemeleri();
            var m = mAyi != null ? mAyi : mSincap;
            Parca(PrimitiveType.Sphere, g, new Vector3(0, 0.3f, 0), new Vector3(0.44f, 0.42f, 0.5f), m);
            foreach (var b in new[] { new Vector3(-0.13f, 0.1f, 0.13f), new Vector3(0.13f, 0.1f, 0.13f), new Vector3(-0.13f, 0.1f, -0.13f), new Vector3(0.13f, 0.1f, -0.13f) })
                Parca(PrimitiveType.Sphere, g, b, new Vector3(0.15f, 0.2f, 0.15f), m);
            dostBas = new GameObject("Bas").transform; dostBas.SetParent(g, false); dostBas.localPosition = new Vector3(0, 0.55f, 0.2f);
            Parca(PrimitiveType.Sphere, dostBas, Vector3.zero, Vector3.one * 0.3f, m);
            Parca(PrimitiveType.Sphere, dostBas, new Vector3(-0.11f, 0.13f, -0.02f), Vector3.one * 0.1f, m);
            Parca(PrimitiveType.Sphere, dostBas, new Vector3(0.11f, 0.13f, -0.02f), Vector3.one * 0.1f, m);
            Parca(PrimitiveType.Sphere, dostBas, new Vector3(0, -0.04f, 0.13f), new Vector3(0.14f, 0.1f, 0.1f), mAyiAcik != null ? mAyiAcik : m);
            Golgesiz(Parca(PrimitiveType.Sphere, dostBas, new Vector3(0, -0.02f, 0.19f), Vector3.one * 0.045f, mSiyah));
            Golgesiz(Parca(PrimitiveType.Sphere, dostBas, new Vector3(-0.065f, 0.04f, 0.13f), Vector3.one * 0.04f, mSiyah));
            Golgesiz(Parca(PrimitiveType.Sphere, dostBas, new Vector3(0.065f, 0.04f, 0.13f), Vector3.one * 0.04f, mSiyah));
            // atkı
            Parca(PrimitiveType.Cylinder, g, new Vector3(0, 0.46f, 0.14f), new Vector3(0.3f, 0.04f, 0.3f), mAtki, new Vector3(20, 0, 0));
            Parca(PrimitiveType.Cube, g, new Vector3(0.1f, 0.36f, 0.24f), new Vector3(0.07f, 0.18f, 0.03f), mAtki, new Vector3(10, 0, 8));
        }
    }

    void DostGuncelle(float dt)
    {
        string id = SeciliDost;
        bool goster = Canli && id.Length > 0 && bekci != null && !NehirTema && !TeleferikteMi
                      && (durum == Durum.Oyun || durum == Durum.Duraklat || durum == Durum.DevamSor);
        if (!goster) { if (dost != null && dost.gameObject.activeSelf) dost.gameObject.SetActive(false); return; }
        if (dost == null || dostTur != id) DostYap(id);
        if (!dost.gameObject.activeSelf) { dost.gameObject.SetActive(true); dostX = px + 0.85f; }
        bool kosuyor = durum == Durum.Oyun;
        if (kosuyor) dostFaz += dt;

        // oyuncunun yanında, şerit dışına taşmayacak tarafta koşar
        float hedefX = px + (px > 0.5f ? -0.85f : 0.85f);
        dostX = Mathf.Lerp(dostX, hedefX, Mathf.Min(1f, dt * 6f));
        float zemin = ZeminBul(dostX, pz);
        float hedefY = ucmaSure > 0f ? zemin : Mathf.Max(zemin, py * 0.8f);
        dostY = Mathf.Lerp(dostY, hedefY, Mathf.Min(1f, dt * 10f));
        float hop, sallan = 0f;
        if (id == DOST_TAVSAN) hop = Mathf.Abs(Mathf.Sin(dostFaz * 9f)) * 0.3f;
        else if (id == DOST_SINCAP) hop = Mathf.Abs(Mathf.Sin(dostFaz * 14f)) * 0.12f;
        else { hop = Mathf.Abs(Mathf.Sin(dostFaz * 10f)) * 0.07f; sallan = Mathf.Sin(dostFaz * 10f) * 7f; }
        if (!kosuyor) hop *= 0.2f;
        dost.position = new Vector3(dostX, dostY + hop, pz - 0.55f);
        dost.rotation = Quaternion.Euler(0, (hedefX - dostX) * 25f, sallan);
        if (dostKuyruk != null) dostKuyruk.localRotation = Quaternion.Euler(Mathf.Sin(dostFaz * 7f) * 14f, 0, Mathf.Sin(dostFaz * 5f) * 10f);
        if (dostBas != null) dostBas.localRotation = Quaternion.Euler(Mathf.Sin(dostFaz * 3f) * 5f, Mathf.Sin(dostFaz * 1.3f) * 12f, 0);

        // sincap: yan şeritteki paraları oyuncuya doğru getirir
        if (kosuyor && id == DOST_SINCAP)
        {
            foreach (var n in nesneler)
            {
                if (n.alindi || (n.tur != Tur.Para && n.tur != Tur.Elma)) continue;
                if (n.z < pz || n.z > pz + 9f) continue;
                float dx = Mathf.Abs(n.x - px);
                if (dx < 0.3f || dx > SERIT * 1.25f || Mathf.Abs(n.y - (py + 0.9f)) > 1.5f) continue;
                n.x = Mathf.MoveTowards(n.x, px, dt * 10f);
            }
        }
    }

    // ================================================================ 3) YILBAŞI SÜSLERİ (yol kenarında)
    class Sus { public Transform t; public float z; }
    readonly List<Sus> susler = new List<Sus>();
    float susSayac = 25f;

    void YilbasiSusleri(float dt)
    {
        bool uygun = YilbasiZamani && Canli && !NehirTema && !DagEtabi;
        if (uygun && durum == Durum.Oyun)
        {
            susSayac -= hiz * dt;
            if (susSayac <= 0f)
            {
                susSayac = Random.Range(16f, 28f);
                float yan = Random.value < 0.5f ? -1f : 1f;
                float x = yan * Random.Range(3.3f, 4.6f), z = pz + Random.Range(95f, 110f);
                var s = new Sus { z = z };
                bool karli = aktifTema != null && (aktifTema.karli || aktifTema.kar);
                s.t = karli && Random.value < 0.3f ? KardanAdam(x, z, yan) : SusluCam(x, z);   // kardan adam sadece karlı ormanda
                susler.Add(s);
            }
        }
        for (int i = susler.Count - 1; i >= 0; i--)
        {
            var s = susler[i];
            if (s.t == null || s.z < pz - 15f) { if (s.t != null) Destroy(s.t.gameObject); susler.RemoveAt(i); continue; }
            // ışıklar yanıp söner, yıldız döner
            var y = s.t.Find("Yildiz");
            if (y != null) y.Rotate(0, 60f * dt, 0, Space.World);
        }
    }

    Transform SusluCam(float x, float z)
    {
        var t = new GameObject("SusluCam").transform;
        t.position = new Vector3(x, 0, z);
        float boy = Random.Range(0.9f, 1.25f);
        t.localScale = Vector3.one * boy;
        Parca(PrimitiveType.Cylinder, t, new Vector3(0, 0.3f, 0), new Vector3(0.22f, 0.3f, 0.22f), mKabuk);
        KoniParca(t, new Vector3(0, 0.5f, 0), new Vector3(1.0f, 1.2f, 1.0f), mNoelYesil);
        KoniParca(t, new Vector3(0, 1.2f, 0), new Vector3(0.8f, 1.0f, 0.8f), mNoelYesil);
        KoniParca(t, new Vector3(0, 1.85f, 0), new Vector3(0.58f, 0.85f, 0.58f), mNoelYesil);
        // toplar
        Material[] toplar = { mSusKirmizi, mSusMavi, mSusSari, mSusPembe };
        float[] kat = { 0.75f, 1.4f, 2.0f };
        float[] yaricap = { 0.82f, 0.64f, 0.45f };
        for (int k = 0; k < 3; k++)
        {
            int adet = 6 - k;
            for (int i = 0; i < adet; i++)
            {
                float a = (i + k * 0.5f) * Mathf.PI * 2f / adet;
                var yer = new Vector3(Mathf.Cos(a) * yaricap[k], kat[k], Mathf.Sin(a) * yaricap[k]);
                Golgesiz(Parca(PrimitiveType.Sphere, t, yer, Vector3.one * 0.15f, toplar[(i + k) % toplar.Length]));
            }
        }
        // tepede yıldız
        var y = new GameObject("Yildiz").transform;
        y.SetParent(t, false);
        y.localPosition = new Vector3(0, 2.8f, 0);
        Golgesiz(Parca(PrimitiveType.Cube, y, Vector3.zero, new Vector3(0.26f, 0.26f, 0.08f), mNoelYildiz, new Vector3(0, 0, 45)));
        Golgesiz(Parca(PrimitiveType.Cube, y, Vector3.zero, new Vector3(0.26f, 0.26f, 0.08f), mNoelYildiz));
        // altında hediyeler
        Parca(PrimitiveType.Cube, t, new Vector3(0.55f, 0.16f, -0.35f), new Vector3(0.32f, 0.32f, 0.32f), mNoelKirmizi);
        Golgesiz(Parca(PrimitiveType.Cube, t, new Vector3(0.55f, 0.16f, -0.35f), new Vector3(0.34f, 0.34f, 0.07f), mNoelAltin));
        Parca(PrimitiveType.Cube, t, new Vector3(-0.5f, 0.12f, -0.45f), new Vector3(0.26f, 0.24f, 0.26f), mSusMavi);
        Golgesiz(Parca(PrimitiveType.Cube, t, new Vector3(-0.5f, 0.12f, -0.45f), new Vector3(0.06f, 0.26f, 0.28f), mNoelBeyaz));
        return t;
    }

    Transform KardanAdam(float x, float z, float yan)
    {
        var t = new GameObject("KardanAdam").transform;
        t.position = new Vector3(x, 0, z);
        t.rotation = Quaternion.Euler(0, yan > 0 ? -120f : 120f, 0);   // yola ve oyuncuya bakar
        Parca(PrimitiveType.Sphere, t, new Vector3(0, 0.42f, 0), Vector3.one * 0.85f, mNoelBeyaz);
        Parca(PrimitiveType.Sphere, t, new Vector3(0, 1.05f, 0), Vector3.one * 0.62f, mNoelBeyaz);
        Parca(PrimitiveType.Sphere, t, new Vector3(0, 1.52f, 0), Vector3.one * 0.44f, mNoelBeyaz);
        Golgesiz(Parca(PrimitiveType.Sphere, t, new Vector3(-0.08f, 1.6f, 0.19f), Vector3.one * 0.06f, mKomur));
        Golgesiz(Parca(PrimitiveType.Sphere, t, new Vector3(0.08f, 1.6f, 0.19f), Vector3.one * 0.06f, mKomur));
        KoniParca(t, new Vector3(0, 1.52f, 0.2f), new Vector3(0.05f, 0.24f, 0.05f), mHavuc, new Vector3(90, 0, 0));
        for (int i = 0; i < 3; i++) Golgesiz(Parca(PrimitiveType.Sphere, t, new Vector3(0, 0.9f + i * 0.16f, 0.3f), Vector3.one * 0.06f, mKomur));
        // atkı ve Noel şapkası
        Parca(PrimitiveType.Cylinder, t, new Vector3(0, 1.3f, 0), new Vector3(0.48f, 0.05f, 0.48f), mAtki);
        Parca(PrimitiveType.Cube, t, new Vector3(0.14f, 1.15f, 0.2f), new Vector3(0.1f, 0.26f, 0.04f), mAtki, new Vector3(0, 0, 10));
        Parca(PrimitiveType.Cylinder, t, new Vector3(0, 1.72f, 0), new Vector3(0.38f, 0.05f, 0.38f), mNoelBeyaz);
        var sk = KoniParca(t, new Vector3(0, 1.74f, 0), new Vector3(0.17f, 0.42f, 0.17f), mNoelKirmizi, new Vector3(0, 0, -12));
        Ponpon(sk.transform, 0.1f);
        // dal kollar
        Parca(PrimitiveType.Cylinder, t, new Vector3(-0.45f, 1.15f, 0), new Vector3(0.04f, 0.28f, 0.04f), mKabuk, new Vector3(0, 0, 60));
        Parca(PrimitiveType.Cylinder, t, new Vector3(0.45f, 1.15f, 0), new Vector3(0.04f, 0.28f, 0.04f), mKabuk, new Vector3(0, 0, -60));
        return t;
    }

    // ================================================================ 4) NOEL ŞAPKASI (SapkaTak çağırır)
    void NoelSapkaYap()
    {
        YilbasiMalzemeleri();
        Golgesiz(Parca(PrimitiveType.Cylinder, sapka, new Vector3(0, 0.03f, 0), new Vector3(0.3f, 0.035f, 0.3f), mNoelBeyaz));
        var kon = KoniParca(sapka, new Vector3(0, 0.04f, 0), new Vector3(0.14f, 0.34f, 0.14f), mNoelKirmizi, new Vector3(0, 0, -14f));
        Golgesiz(kon);
        Ponpon(kon.transform, 0.08f);
    }

    // Koninin tepesine (yerel 0,1,0) yuvarlak beyaz ponpon; koninin ölçeği telafi edilir
    void Ponpon(Transform koni, float cap)
    {
        Vector3 s = koni.localScale;
        Parca(PrimitiveType.Sphere, koni, new Vector3(0, 1f, 0), new Vector3(cap / s.x, cap / s.y, cap / s.z), mNoelBeyaz);
    }
}
