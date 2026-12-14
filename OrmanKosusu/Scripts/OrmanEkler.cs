using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// ORMAN KOŞUSU - ekler:
//  * yeni güçlendirmeler: uçan balon, kaykay, 2x para (marketten süreleri uzatılabilir)
//  * görevler, günlük hediye, rekor tablosu
//  * market: şapkalar, parıltı renkleri, güç yükseltmeleri
//  * müzik ve yeni sesler, yol kenarında hayvanlar, yağmur ve gökkuşağı
//  * son etapta Ali Baba arkadan kütük fırlatır
public partial class OrmanOyunu
{
    bool ekHazir;
    bool MenuBenzeri => durum == Durum.Menu || durum == Durum.EtapSecim || EkEkranMi;
    bool EkEkranMi => durum == Durum.Market || durum == Durum.Gorevler || durum == Durum.Rekorlar || durum == Durum.Rozetler || durum == Durum.Oyuncular || YeniEkranMi;

    void EklerKur()
    {
        EkMalzemeler();
        GencKur();
        EkSesler();
        GorevleriYukle();
        GokkusagiKur();
        BalonVeKaykayGorseli();
        ekHazir = true;
        SapkaTak();
        YeniKur();
    }

    void EklerSifirla()
    {
        ucmaSure = kaykay = ikiKat = 0f;
        aliAtisSayac = 6f; aliAtisZaman = -1f;
        foreach (var h in hayvanlar) if (h.t != null) Destroy(h.t.gameObject);
        hayvanlar.Clear();
        hayvanSayac = 30f;
        yagmurDurum = 0; yagmurMiktar = 0f; YagmurIsiginiUygula();
        if (gokkusagi != null) gokkusagi.gameObject.SetActive(false);
        GencSifirla();
        DagSifirla();
        NehirSifirla();
        YeniSifirla();
    }

    void EklerBasla()
    {
        for (int i = 0; i < gorevler.Length; i++) if (gorevler[i] != null) { gorevler[i].taban = 0; if (!KaliciGorev(gorevler[i].tur)) gorevler[i].ilerleme = 0; }
        // her koşuda yağmur olmaz; olacaksa yolun bir yerinde başlar
        yagmurDurum = Random.value < 0.6f ? 0 : 3;
        yagmurBasla = Etapta ? AktifEtap.uzunluk * Random.Range(0.25f, 0.5f) : Random.Range(350f, 700f);
        YeniBasla();
    }

    void EklerBitir()
    {
        ucmaSure = 0f;
        if (!Etapta && Skor > 0) RekorEkle(Skor);
        GencBitir();
    }

    void EklerEtapBitti()
    {
        ucmaSure = kaykay = ikiKat = 0f;
        GorevSay(GorevTur.Etap, 1);
        if (etapYildiz >= 3) GorevSay(GorevTur.Yildiz3, 1);
        GencEtapBitti();
        DagEtapBitti();
    }

    void EklerIlerlet(float dt)
    {
        if (!ekHazir) return;
        if (durum == Durum.Oyun)
        {
            for (int i = 0; i < gorevler.Length; i++)
                if (gorevler[i] != null && gorevler[i].tur == GorevTur.Mesafe) GorevDeger(i, Mathf.FloorToInt(mesafe) - gorevler[i].taban);
            AliAtislari(dt);
            ParilitiIzi(dt);
        }
        if (durum == Durum.Oyun || durum == Durum.Bitti || durum == Durum.EtapBitti) Hayvanlar(dt);
        Yagmur(dt);
        GucGorselleri();
        Muzik();
        GencIlerlet(dt);
        DagGenel(dt);
        NehirGenel(dt);
        YeniIlerlet(dt);
    }

    // ================================================================ güçlendirmeler
    float ucmaSure, kaykay, ikiKat;
    const float BALON_Y = 3.4f;
    int ParaCarpani => (ikiKat > 0f ? 2 : 1) * (AltinKaykay ? 2 : 1);
    float KaykayYuksekligi => kaykay > 0f && durum == Durum.Oyun ? 0.16f : 0f;
    float MiknatisSuresi => 8f + 2f * Seviye("miknatis");
    float BalonSuresi => 6f + 1.5f * Seviye("balon");
    float KaykaySuresi => 15f + 4f * Seviye("kaykay") + KaykayEkSure;
    float IkiKatSuresi => 10f + 3f * Seviye("ikikat");

    Material mBalonK, mBalonM, mBalonS, mIp, mTahta, mTeker, mIkiKat, mIkiKatAcik;
    Material mTavsan, mTavsanKis, mSincap, mGeyik, mGeyikAcik, mBoynuz, mKusMavi, mKusKirmizi, mGaga, mSiyah, mBeyazEk;
    Material mYagmur, mParMavi, mParPembe, mAltin, mTacTasi, mParti, mPartiTop;
    Material[] mGokkusagi, mParGok, mCicekEk;
    Transform balonGorsel, kaykayGorsel;
    readonly List<Transform> balonTopTop = new List<Transform>();

    void EkMalzemeler()
    {
        mBalonK = Parla(Mat(null, new Color(1f, 0.25f, 0.3f), 0.8f), new Color(0.25f, 0.03f, 0.05f));
        mBalonM = Parla(Mat(null, new Color(0.25f, 0.6f, 1f), 0.8f), new Color(0.03f, 0.1f, 0.25f));
        mBalonS = Parla(Mat(null, new Color(1f, 0.85f, 0.2f), 0.8f), new Color(0.25f, 0.2f, 0.02f));
        mIp = Mat(null, new Color(0.95f, 0.95f, 0.95f), 0.1f);
        mTahta = Mat(null, new Color(0.85f, 0.35f, 0.2f), 0.4f);
        mTeker = Mat(null, new Color(0.15f, 0.15f, 0.18f), 0.5f);
        mIkiKat = Parla(Mat(null, new Color(0.7f, 0.35f, 1f), 0.85f), new Color(0.3f, 0.1f, 0.45f));
        mIkiKatAcik = Parla(Mat(null, new Color(0.9f, 0.7f, 1f), 0.9f), new Color(0.35f, 0.25f, 0.45f));
        mTavsan = Mat(null, new Color(0.62f, 0.5f, 0.4f), 0.1f);
        mTavsanKis = Mat(null, new Color(0.96f, 0.96f, 0.98f), 0.1f);
        mSincap = Mat(null, new Color(0.8f, 0.42f, 0.15f), 0.1f);
        mGeyik = Mat(null, new Color(0.62f, 0.4f, 0.22f), 0.1f);
        mGeyikAcik = Mat(null, new Color(0.92f, 0.84f, 0.7f), 0.1f);
        mBoynuz = Mat(null, new Color(0.85f, 0.75f, 0.55f), 0.2f);
        mKusMavi = Mat(null, new Color(0.25f, 0.55f, 0.95f), 0.3f);
        mKusKirmizi = Mat(null, new Color(0.9f, 0.25f, 0.2f), 0.3f);
        mGaga = Mat(null, new Color(1f, 0.7f, 0.1f), 0.3f);
        mSiyah = Mat(null, new Color(0.04f, 0.04f, 0.05f), 0.8f);
        mBeyazEk = Mat(null, new Color(0.98f, 0.98f, 0.98f), 0.2f);
        mYagmur = Parla(Mat(null, new Color(0.75f, 0.85f, 1f), 0.9f), new Color(0.3f, 0.35f, 0.45f));
        mParMavi = Parla(Mat(null, new Color(0.4f, 0.75f, 1f), 0.6f), new Color(0.4f, 0.9f, 1.6f));
        mParPembe = Parla(Mat(null, new Color(1f, 0.45f, 0.75f), 0.6f), new Color(1.5f, 0.4f, 0.9f));
        mAltin = Parla(Mat(null, new Color(1f, 0.78f, 0.15f), 0.9f), new Color(0.45f, 0.32f, 0.03f));
        if (mAltin.HasProperty("_Metallic")) mAltin.SetFloat("_Metallic", 0.6f);
        mTacTasi = Parla(Mat(null, new Color(0.9f, 0.1f, 0.2f), 0.95f), new Color(0.4f, 0.02f, 0.05f));
        mParti = Mat(null, new Color(0.95f, 0.3f, 0.6f), 0.3f);
        mPartiTop = Mat(null, new Color(1f, 0.9f, 0.2f), 0.3f);
        var renkler = new[] { new Color(1f, 0.2f, 0.2f), new Color(1f, 0.55f, 0.1f), new Color(1f, 0.92f, 0.2f), new Color(0.3f, 0.85f, 0.3f),
                              new Color(0.25f, 0.55f, 1f), new Color(0.35f, 0.25f, 0.85f), new Color(0.7f, 0.3f, 0.9f) };
        mGokkusagi = new Material[renkler.Length];
        mParGok = new Material[renkler.Length];
        for (int i = 0; i < renkler.Length; i++)
        {
            mGokkusagi[i] = Parla(Mat(null, renkler[i], 0f), renkler[i] * 0.9f);
            mParGok[i] = Parla(Mat(null, renkler[i], 0.6f), renkler[i] * 1.6f);
        }
        mCicekEk = new[]
        {
            Mat(null, new Color(1f, 0.45f, 0.7f), 0.2f), Mat(null, new Color(1f, 1f, 1f), 0.2f),
            Mat(null, new Color(0.68f, 0.42f, 0.98f), 0.2f), Mat(null, new Color(1f, 0.85f, 0.15f), 0.2f),
        };
    }

    Tur RastgeleGuc()
    {
        float r = Random.value;
        if (r < 0.21f) return Tur.Miknatis;
        if (r < 0.36f) return Tur.Kalkan;
        if (r < 0.50f) return Tur.Balon;
        if (r < 0.67f) return Tur.Kaykay;
        if (r < 0.82f) return Tur.IkiKat;
        return Tur.Turbo;
    }

    // Yolda dönen güçlendirme şekilleri
    void GucGorseli(Transform t, Tur tur)
    {
        if (tur == Tur.Balon)
        {
            var renk = new[] { mBalonK, mBalonM, mBalonS };
            for (int i = 0; i < 3; i++)
            {
                float a = i * 2.094f;
                var yer = new Vector3(Mathf.Cos(a) * 0.17f, 0.25f + (i == 0 ? 0.12f : 0f), Mathf.Sin(a) * 0.17f);
                Parca(PrimitiveType.Sphere, t, yer, new Vector3(0.34f, 0.4f, 0.34f), renk[i]);
                Golgesiz(Parca(PrimitiveType.Cylinder, t, (yer + new Vector3(0, -0.35f, 0)) * 0.5f + new Vector3(0, -0.1f, 0), new Vector3(0.015f, 0.25f, 0.015f), mIp));
            }
        }
        else if (tur == Tur.Kaykay)
        {
            Parca(PrimitiveType.Cube, t, Vector3.zero, new Vector3(0.8f, 0.06f, 0.26f), mTahta, new Vector3(0, 0, 18f));
            for (int i = -1; i <= 1; i += 2)
                for (int j = -1; j <= 1; j += 2)
                    Parca(PrimitiveType.Cylinder, t, Quaternion.Euler(0, 0, 18f) * new Vector3(i * 0.26f, -0.07f, j * 0.1f), new Vector3(0.09f, 0.025f, 0.09f), mTeker, new Vector3(90, 0, 0));
        }
        else if (tur == Tur.Turbo) TurboGorseli(t);
        else
        {
            // 2x para: yan yana iki mor para
            for (int i = -1; i <= 1; i += 2)
            {
                Golgesiz(Parca(PrimitiveType.Cylinder, t, new Vector3(i * 0.2f, i * 0.06f, 0), new Vector3(0.48f, 0.05f, 0.48f), mIkiKat, new Vector3(90, 0, 0)));
                Golgesiz(Parca(PrimitiveType.Cylinder, t, new Vector3(i * 0.2f, i * 0.06f, 0), new Vector3(0.3f, 0.065f, 0.3f), mIkiKatAcik, new Vector3(90, 0, 0)));
            }
        }
    }

    void GucTopla(Tur tur, Vector3 nerede)
    {
        GorevSay(GorevTur.Guc, 1);
        if (tur == Tur.Balon)
        {
            ucmaSure = BalonSuresi; vy = 0f; kayma = 0f;
            Cal(sBalon, 0.7f);
            KivilcimAt(nerede, mBalonK, 8, 3.5f, 0.12f, false, 0.6f);
            KivilcimAt(nerede, mBalonM, 8, 3.5f, 0.12f, false, 0.6f);
            Duyur("UÇAN BALON!", new Color(0.6f, 0.85f, 1f));
            BalonParalari();
        }
        else if (tur == Tur.Kaykay)
        {
            kaykay = KaykaySuresi;
            Cal(sGuc, 0.6f, 0.85f);
            KivilcimAt(nerede, mTahta, 10, 3.5f, 0.12f, true, 0.6f);
            Duyur("KAYKAY! BİR ÇARPMAYA DAYANIR", new Color(1f, 0.65f, 0.45f));
        }
        else if (tur == Tur.IkiKat)
        {
            ikiKat = IkiKatSuresi;
            Cal(sGuc, 0.6f, 1.2f);
            KivilcimAt(nerede, mIkiKat, 14, 4f, 0.14f, false, 0.6f);
            Duyur("2 KAT PARA!", new Color(0.85f, 0.65f, 1f));
        }
        else if (tur == Tur.Turbo) TurboBasla(nerede);
    }

    // Balonla uçarken havada toplanacak para yolu
    void BalonParalari()
    {
        float uz = hiz * ucmaSure;
        int s = serit;
        int say = 0;
        for (float z = pz + 10f; z < pz + uz - 8f; z += 2.6f)
        {
            if (Etapta && bitisKuruldu && z > bitisZ - 10f) break;
            if (say > 0 && say % 7 == 0) s = Mathf.Clamp(s + (Random.value < 0.5f ? -1 : 1), -1, 1);
            var e = NesneYap(Random.value < 0.08f ? Tur.Elma : Tur.Para, s * SERIT, z);
            e.y = BALON_Y + 0.9f;
            say++;
        }
    }

    void BalonUcus(float dt)
    {
        if (ucmaSure <= 0f) return;
        float hedef = ucmaSure < 0.9f ? 0f : BALON_Y;      // süre bitmeden yavaşça alçalır
        py = Mathf.Lerp(py, hedef, Mathf.Min(1f, dt * 2.5f));
        vy = 0f;
    }

    void GucSureleri(float dt)
    {
        if (ucmaSure > 0f)
        {
            ucmaSure -= dt;
            if (ucmaSure <= 0f) { ucmaSure = 0f; dokunulmaz = Mathf.Max(dokunulmaz, 1.2f); Cal(sKir, 0.35f, 1.8f); }
        }
        if (kaykay > 0f) kaykay = Mathf.Max(0f, kaykay - dt);
        if (ikiKat > 0f) ikiKat = Mathf.Max(0f, ikiKat - dt);
    }

    void KaykayKir()
    {
        kaykay = 0f;
        Cal(sKir, 0.8f);
        KivilcimAt(new Vector3(px, 0.3f, pz), mTahta, 14, 4f, 0.14f, true, 0.8f);
        Duyur("KAYKAY KIRILDI!", new Color(1f, 0.6f, 0.4f));
    }

    string GucYazisi()
    {
        var l = new List<string>();
        if (miknatis > 0) l.Add("MIKNATIS " + Mathf.CeilToInt(miknatis));
        if (kalkan) l.Add("KALKAN");
        if (ucmaSure > 0) l.Add("BALON " + Mathf.CeilToInt(ucmaSure));
        if (kaykay > 0) l.Add("KAYKAY " + Mathf.CeilToInt(kaykay));
        if (ikiKat > 0) l.Add("2X PARA " + Mathf.CeilToInt(ikiKat));
        if (turbo > 0) l.Add("TURBO " + Mathf.CeilToInt(turbo));
        return string.Join("   ", l);
    }

    // Oyuncunun üstündeki balon demeti ve ayağının altındaki kaykay
    void BalonVeKaykayGorseli()
    {
        balonGorsel = new GameObject("BalonDemeti").transform;
        balonGorsel.SetParent(bekci, false);
        balonGorsel.localPosition = new Vector3(0, 2.6f, -0.15f);
        var renk = new[] { mBalonK, mBalonM, mBalonS, mBalonM, mBalonK };
        for (int i = 0; i < 5; i++)
        {
            float a = i * 1.2566f;
            var top = new GameObject("Balon").transform;
            top.SetParent(balonGorsel, false);
            top.localPosition = new Vector3(Mathf.Cos(a) * 0.35f, 0.5f + (i % 2) * 0.25f, Mathf.Sin(a) * 0.3f);
            Parca(PrimitiveType.Sphere, top, Vector3.zero, new Vector3(0.5f, 0.6f, 0.5f), renk[i]);
            Golgesiz(Parca(PrimitiveType.Cylinder, top, new Vector3(0, -0.6f, 0), new Vector3(0.012f, 0.32f, 0.012f), mIp));
            balonTopTop.Add(top);
        }
        balonGorsel.gameObject.SetActive(false);

        kaykayGorsel = new GameObject("Kaykay").transform;
        kaykayGorsel.SetParent(bekci, false);
        kaykayGorsel.localPosition = new Vector3(0, 0.1f, 0);
        Parca(PrimitiveType.Cube, kaykayGorsel, Vector3.zero, new Vector3(0.36f, 0.05f, 0.95f), mTahta);
        Parca(PrimitiveType.Cube, kaykayGorsel, new Vector3(0, 0.035f, 0), new Vector3(0.3f, 0.02f, 0.8f), mTeker);
        for (int i = -1; i <= 1; i += 2)
            for (int j = -1; j <= 1; j += 2)
                Parca(PrimitiveType.Cylinder, kaykayGorsel, new Vector3(i * 0.13f, -0.06f, j * 0.32f), new Vector3(0.08f, 0.025f, 0.08f), mTeker, new Vector3(0, 0, 90));
        kaykayGorsel.gameObject.SetActive(false);
    }

    void GucGorselleri()
    {
        if (balonGorsel == null) return;
        bool b = ucmaSure > 0f && durum == Durum.Oyun;
        if (balonGorsel.gameObject.activeSelf != b) balonGorsel.gameObject.SetActive(b);
        if (b)
            for (int i = 0; i < balonTopTop.Count; i++)
                balonTopTop[i].localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 2f + i) * 8f, 0, Mathf.Cos(Time.time * 1.7f + i) * 8f);
        bool k = kaykay > 0f && durum == Durum.Oyun;
        if (kaykayGorsel.gameObject.activeSelf != k) kaykayGorsel.gameObject.SetActive(k);
        if (k)
        {
            // kodlar_71: zıplarken kaykayın burnu kalkar (ollie), inerken düzelir
            float burun = kayma > 0 ? -10f : (py - zeminY > 0.02f ? Mathf.Clamp(-vy * 2.2f, -18f, 12f) : 0f);
            kaykayGorsel.localRotation = Quaternion.Slerp(kaykayGorsel.localRotation, Quaternion.Euler(burun, 0, (px - serit * SERIT) * -12f), Mathf.Min(1f, Time.deltaTime * 14f));
        }
    }

    // ================================================================ son etapta Ali Baba kütük fırlatır
    float aliAtisSayac = 6f, aliAtisZaman = -1f;
    bool aliDuyurdu;
    bool AliAtar => ormanci != null && ((Etapta && AktifEtap.final) || (!Etapta && mesafe > 1200f));

    void AliAtislari(float dt)
    {
        if (!AliAtar || ucmaSure > 0f) return;
        if (Etapta && bitisKuruldu) return;
        if (aliAtisZaman > 0f)
        {
            if (Time.time >= aliAtisZaman) { aliAtisZaman = -1f; AliKutukAt(); }
            return;
        }
        aliAtisSayac -= dt;
        if (aliAtisSayac > 0f) return;
        aliAtisSayac = Random.Range(7f, 11f);
        if (ormanciDurum == OrmanciDurum.Gizli)
        {
            ormanciDurum = OrmanciDurum.Kovaliyor; kovalamaBas = Time.time;
            ormanciX = px - 0.8f; ormanciZ = pz - 1.6f;
            ormanci.gameObject.SetActive(true);
        }
        Cal(sDuduk, 0.45f, 1.1f);
        aliAtisZaman = Time.time + 0.9f;
        if (!aliDuyurdu) { aliDuyurdu = true; Duyur("ALİ BABA KÜTÜK ATIYOR! ZIPLA!", new Color(1f, 0.6f, 0.35f)); }
    }

    void AliKutukAt()
    {
        if (durum != Durum.Oyun) return;
        float inis = pz + hiz * 2.6f;
        if (ZeminBul(serit * SERIT, inis) > 0.01f || ZeminBul(serit * SERIT, pz) > 0.01f) return;   // köprünün içine kütük düşmesin
        // inilecek yerde başka engel varsa biraz ileri at
        foreach (var o in nesneler)
            if (!o.ucan && (o.tur == Tur.Kutuk || o.tur == Tur.Dal || o.tur == Tur.Kaya || o.tur == Tur.Dere) && Mathf.Abs(o.z - inis) < 4f) inis = o.z + 6f;
        var n = NesneYap(Tur.Kutuk, serit * SERIT, inis);
        n.ucan = true; n.ucT = 0f; n.ucSure = 1.3f;
        n.ucBas = new Vector3(ormanciX, 1.8f, ormanciZ);
        n.go.transform.position = n.ucBas;
        n.golge = Golgesiz(Parca(PrimitiveType.Cylinder, n.go.transform, Vector3.zero, new Vector3(1.6f, 0.005f, 0.8f), mGolge)).transform;
        n.golge.position = new Vector3(n.x, 0.015f, n.z);
        Cal(sFirlat, 0.7f);
    }

    void UcanIlerlet(Nesne n, float dt)
    {
        n.ucT += dt;
        float f = Mathf.Clamp01(n.ucT / n.ucSure);
        Vector3 hedef = new Vector3(n.x, 0f, n.z);
        var t = n.go.transform;
        t.position = Vector3.Lerp(n.ucBas, hedef, f) + Vector3.up * Mathf.Sin(f * Mathf.PI) * 6f;
        t.rotation = Quaternion.Euler(f * 540f, 0, 0);
        if (n.golge != null)
        {
            n.golge.position = new Vector3(n.x, 0.015f, n.z);
            n.golge.rotation = Quaternion.identity;
            float s = Mathf.Lerp(0.3f, 1f, f);
            n.golge.localScale = new Vector3(1.6f * s, 0.005f, 0.8f * s);
        }
        if (f < 1f) return;
        n.ucan = false;
        t.position = hedef; t.rotation = Quaternion.identity;
        if (n.golge != null) { Destroy(n.golge.gameObject); n.golge = null; }
        sarsinti = Mathf.Max(sarsinti, 0.12f);
        Cal(sCarp, 0.35f, 1.4f);
        KivilcimAt(hedef + Vector3.up * 0.2f, mToz, 10, 3f, 0.28f, false, 0.6f);
    }

    // ================================================================ görevler
    enum GorevTur { Para, Elma, Zipla, Kay, Mesafe, Guc, Etap, Yildiz3 }
    class Gorev { public GorevTur tur; public int hedef, odul, ilerleme, taban; }
    readonly Gorev[] gorevler = new Gorev[3];
    int gorevSeviye;

    static bool KaliciGorev(GorevTur t) => t == GorevTur.Etap || t == GorevTur.Yildiz3;

    void GorevleriYukle()
    {
        gorevSeviye = PlayerPrefs.GetInt("gorev_seviye", 0);
        for (int i = 0; i < gorevler.Length; i++)
        {
            string s = PlayerPrefs.GetString("gorev_" + i, "");
            var p = s.Split('|');
            if (p.Length == 4 && int.TryParse(p[0], out int tur) && int.TryParse(p[1], out int hedef) && int.TryParse(p[2], out int odul) && int.TryParse(p[3], out int ilerleme)
                && tur >= 0 && tur <= (int)GorevTur.Yildiz3)
                gorevler[i] = new Gorev { tur = (GorevTur)tur, hedef = hedef, odul = odul, ilerleme = ilerleme };
            else gorevler[i] = GorevUret(i);
        }
        GorevleriKaydet();
    }

    void GorevleriKaydet()
    {
        for (int i = 0; i < gorevler.Length; i++)
        {
            var g = gorevler[i];
            if (g == null) continue;
            PlayerPrefs.SetString("gorev_" + i, (int)g.tur + "|" + g.hedef + "|" + g.odul + "|" + (KaliciGorev(g.tur) ? g.ilerleme : 0));
        }
        PlayerPrefs.SetInt("gorev_seviye", gorevSeviye);
        PlayerPrefs.Save();
    }

    Gorev GorevUret(int yuva)
    {
        int lv = Mathf.Min(gorevSeviye, 12);
        GorevTur tur = GorevTur.Para;
        for (int deneme = 0; deneme < 20; deneme++)
        {
            tur = (GorevTur)Random.Range(0, (int)GorevTur.Yildiz3 + 1);
            bool ayni = false;
            for (int i = 0; i < gorevler.Length; i++) if (i != yuva && gorevler[i] != null && gorevler[i].tur == tur) ayni = true;
            if (!ayni) break;
        }
        var g = new Gorev { tur = tur, taban = durum == Durum.Oyun ? Mathf.FloorToInt(mesafe) : 0 };
        switch (tur)
        {
            case GorevTur.Para: g.hedef = 80 + 30 * lv; break;
            case GorevTur.Elma: g.hedef = 4 + 2 * lv; break;
            case GorevTur.Zipla: g.hedef = 15 + 5 * lv; break;
            case GorevTur.Kay: g.hedef = 10 + 4 * lv; break;
            case GorevTur.Mesafe: g.hedef = 500 + 200 * lv; break;
            case GorevTur.Guc: g.hedef = 2 + lv / 2; break;
            case GorevTur.Etap: g.hedef = 1 + lv / 4; break;
            default: g.hedef = 1; break;
        }
        g.odul = 50 + 20 * lv + (tur == GorevTur.Yildiz3 ? 60 : tur == GorevTur.Etap ? 30 : 0);
        return g;
    }

    string GorevMetni(Gorev g)
    {
        switch (g.tur)
        {
            case GorevTur.Para: return "Bir koşuda " + g.hedef + " para topla";
            case GorevTur.Elma: return "Bir koşuda " + g.hedef + " elma topla";
            case GorevTur.Zipla: return "Bir koşuda " + g.hedef + " kez zıpla";
            case GorevTur.Kay: return "Bir koşuda " + g.hedef + " kez kay";
            case GorevTur.Mesafe: return "Bir koşuda " + g.hedef + " metre koş";
            case GorevTur.Guc: return "Bir koşuda " + g.hedef + " güçlendirme topla";
            case GorevTur.Etap: return g.hedef + " etap bitir";
            default: return "Bir etabı 3 yıldızla bitir";
        }
    }

    void GorevSay(GorevTur tur, int miktar)
    {
        for (int i = 0; i < gorevler.Length; i++)
        {
            var g = gorevler[i];
            if (g == null || g.tur != tur) continue;
            GorevDeger(i, g.ilerleme + miktar);
        }
    }

    void GorevDeger(int i, int deger)
    {
        var g = gorevler[i];
        if (g == null) return;
        g.ilerleme = deger;
        if (g.ilerleme < g.hedef) { if (KaliciGorev(g.tur)) GorevleriKaydet(); return; }
        toplamPara += g.odul;
        PlayerPrefs.SetInt("toplam_para", toplamPara);
        gorevSeviye++;
        Duyur("GÖREV TAMAM! +" + g.odul + " PARA", new Color(0.6f, 1f, 0.5f));
        Cal(sGorev, 0.7f);
        gorevler[i] = GorevUret(i);
        GorevleriKaydet();
    }

    // ================================================================ günlük hediye
    static string GunAnahtari(int gunFarki) => System.DateTime.Now.AddDays(gunFarki).ToString("yyyyMMdd");
    bool HediyeVar => PlayerPrefs.GetString("hediye_gun", "") != GunAnahtari(0);

    void HediyeAl()
    {
        if (!HediyeVar) return;
        bool dun = PlayerPrefs.GetString("hediye_gun", "") == GunAnahtari(-1);
        int seri = dun ? PlayerPrefs.GetInt("hediye_seri", 0) + 1 : 1;
        int odul = 40 + 20 * Mathf.Min(seri, 7) + Random.Range(0, 4) * 10;
        toplamPara += odul;
        PlayerPrefs.SetInt("toplam_para", toplamPara);
        PlayerPrefs.SetString("hediye_gun", GunAnahtari(0));
        PlayerPrefs.SetInt("hediye_seri", seri);
        PlayerPrefs.Save();
        Duyur("GÜNLÜK HEDİYE: +" + odul + " PARA" + (seri > 1 ? "  (" + seri + ". gün üst üste!)" : ""), SARI);
        Cal(sKasa, 0.8f);
        Vector3 yer = new Vector3(px, 1.8f, pz);
        KivilcimAt(yer, mKivilcim, 20, 5f, 0.14f, true, 1f);
        KivilcimAt(yer, mBalonK, 10, 4f, 0.12f, true, 1f);
        KivilcimAt(yer, mBalonM, 10, 4f, 0.12f, true, 1f);
    }

    // ================================================================ rekor tablosu
    class RekorSatir { public int skor; public string ad, tarih; }
    readonly List<RekorSatir> rekorlar = new List<RekorSatir>();
    bool rekorYuklendi;
    int sonRekorSirasi = -1;

    void RekorlariYukle()
    {
        if (rekorYuklendi) return;
        rekorYuklendi = true;
        rekorlar.Clear();
        foreach (var s in PlayerPrefs.GetString("rekor_liste", "").Split(';'))
        {
            var p = s.Split('|');
            if (p.Length == 3 && int.TryParse(p[0], out int sk)) rekorlar.Add(new RekorSatir { skor = sk, ad = p[1], tarih = p[2] });
        }
    }

    void RekorEkle(int skor)
    {
        RekorlariYukle();
        var r = new RekorSatir { skor = skor, ad = (OyuncuAdi + " - " + KarakterAdi).Replace("|", "").Replace(";", ""), tarih = System.DateTime.Now.ToString("dd.MM.yyyy") };
        rekorlar.Add(r);
        rekorlar.Sort((a, b) => b.skor.CompareTo(a.skor));
        if (rekorlar.Count > 5) rekorlar.RemoveRange(5, rekorlar.Count - 5);
        sonRekorSirasi = rekorlar.IndexOf(r);
        var parca = new List<string>();
        foreach (var x in rekorlar) parca.Add(x.skor + "|" + x.ad + "|" + x.tarih);
        PlayerPrefs.SetString("rekor_liste", string.Join(";", parca));
        PlayerPrefs.Save();
        if (sonRekorSirasi >= 0) Duyur("REKOR TABLOSUNDA " + (sonRekorSirasi + 1) + ". SIRADASIN!", SARI);
    }

    // ================================================================ market
    class Urun { public string id, ad; public int fiyat; }
    static readonly Urun[] sapkalar =
    {
        new Urun { id = "sapka_yok", ad = "Şapkasız", fiyat = 0 },
        new Urun { id = "sapka_parti", ad = "Parti Külahı", fiyat = 150 },
        new Urun { id = "sapka_cicek", ad = "Çiçek Tacı", fiyat = 250 },
        new Urun { id = "sapka_pervane", ad = "Pervaneli Şapka", fiyat = 400 },
        new Urun { id = "sapka_bere", ad = "Ponponlu Bere", fiyat = 200 },
        new Urun { id = "sapka_kulaklik", ad = "Neon Kulaklık", fiyat = 350 },
        new Urun { id = "sapka_tac", ad = "Altın Taç", fiyat = 600 },
        new Urun { id = "sapka_kask", ad = "Zirve Kaskı", fiyat = -1 },   // satılmaz: Zirve etabını bitirene hediye
        new Urun { id = "sapka_noel", ad = "Noel Şapkası", fiyat = -2 },  // satılmaz: kış Sezon Avı 5. basamak
    };
    static readonly Urun[] paritilar =
    {
        new Urun { id = "par_altin", ad = "Altın Parıltı", fiyat = 0 },
        new Urun { id = "par_mavi", ad = "Mavi Yıldızlar", fiyat = 200 },
        new Urun { id = "par_pembe", ad = "Pembe Işıltı", fiyat = 200 },
        new Urun { id = "par_gokkusagi", ad = "Gökkuşağı İzi", fiyat = 350 },
        new Urun { id = "par_yaprak", ad = "Yaprak İzi", fiyat = 250 },
        new Urun { id = "par_ates", ad = "Ateş İzi", fiyat = 400 },
        new Urun { id = "par_neon", ad = "Neon İz", fiyat = 450 },
    };
    static readonly Urun[] gucler =
    {
        new Urun { id = "miknatis", ad = "Mıknatıs süresi" },
        new Urun { id = "balon", ad = "Balon süresi" },
        new Urun { id = "kaykay", ad = "Kaykay süresi" },
        new Urun { id = "ikikat", ad = "2x para süresi" },
        new Urun { id = "turbo", ad = "Turbo süresi" },
    };
    const int MAX_SEVIYE = 5;
    int marketSekme;
    Vector2 marketKaydir;

    static int Seviye(string id) => Mathf.Clamp(PlayerPrefs.GetInt("sv_" + id, 0), 0, MAX_SEVIYE);
    static int SeviyeFiyati(int sv) => 100 * (sv + 1) + 50 * sv;
    static bool Sahip(Urun u) => u.fiyat == 0 || PlayerPrefs.GetInt("al_" + u.id, 0) == 1;
    string SeciliSapka => PlayerPrefs.GetString("secili_sapka", "sapka_yok");
    string SeciliParilti => PlayerPrefs.GetString("secili_parilti", "par_altin");

    bool Satinal(int fiyat)
    {
        if (toplamPara < fiyat) { Cal(sSerit, 0.4f, 0.6f); return false; }
        toplamPara -= fiyat;
        PlayerPrefs.SetInt("toplam_para", toplamPara);
        PlayerPrefs.Save();
        Cal(sKasa, 0.8f);
        IstatistikEkle("alisveris", 1);
        return true;
    }

    Material ParilitiMalzeme
    {
        get
        {
            switch (SeciliParilti)
            {
                case "par_mavi": return mParMavi;
                case "par_pembe": return mParPembe;
                case "par_gokkusagi": return mParGok != null ? Sec(mParGok) : mKivilcim;
                case "par_yaprak": return mParYaprak != null ? Sec(mParYaprak) : mKivilcim;
                case "par_ates": return mParAtes != null ? Sec(mParAtes) : mKivilcim;
                case "par_neon": return mParNeon != null ? Sec(mParNeon) : mKivilcim;
                default: return mKivilcim;
            }
        }
    }

    // Altın dışında bir parıltı seçildiyse koşarken arkada renkli iz bırakır
    float izSayac;
    void ParilitiIzi(float dt)
    {
        if (!Canli || SeciliParilti == "par_altin" || efektKok == null) return;
        izSayac -= dt;
        if (izSayac > 0f) return;
        izSayac = 0.045f;
        var k = BosKivilcim(PrimitiveType.Sphere);
        k.r.sharedMaterial = ParilitiMalzeme;
        k.t.position = new Vector3(px + Random.Range(-0.25f, 0.25f), py + Random.Range(0.2f, 1.2f), pz - 0.3f);
        k.hiz = new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0.1f, 0.6f), -1f);
        k.olcek = Vector3.one * Random.Range(0.06f, 0.11f);
        k.omur = k.sure = 0.6f; k.yercekimi = false; k.kucul = true;
        k.t.localScale = k.olcek; k.t.gameObject.SetActive(true);
    }

    // ---------------------------------------------------------------- şapkalar
    Transform sapka, pervane;
    float basUstPayi = 0.3f;
    Vector3 basUstYerel;
    Quaternion basSapkaAci = Quaternion.identity;
    Transform sapkaBas;

    // Karakter yüklenince (bağlama pozunda) başın tepesinin baş kemiğine göre yerini ölçer
    void SapkaYeriniOlc(GameObject k, Transform bas)
    {
        sapkaBas = bas;
        if (bas == null) return;
        basUstPayi = Mathf.Clamp(Sinir(k).max.y - bas.position.y, 0.12f, 0.75f);
        basUstYerel = bas.InverseTransformVector(Vector3.up * (basUstPayi - 0.03f));
        basSapkaAci = Quaternion.Inverse(bas.rotation) * k.transform.rotation;
    }

    void SapkaTak()
    {
        if (sapka != null) { Destroy(sapka.gameObject); sapka = null; pervane = null; }
        if (!ekHazir || model == null || aliBabaOyuncu) return;   // kodlar_92: Ali Baba kendi şapkasıyla koşar
        if (!gercekKarakter) sapkaBas = null;
        string id = SeciliSapka;
        if (id == "sapka_yok") return;
        sapka = new GameObject("Sapka").transform;
        sapka.SetParent(model, false);
        switch (id)
        {
            case "sapka_parti":
            {
                var kon = new GameObject("Kulah");
                kon.transform.SetParent(sapka, false);
                kon.transform.localScale = new Vector3(0.15f, 0.36f, 0.15f);
                kon.transform.localRotation = Quaternion.Euler(0, 0, -8f);
                kon.AddComponent<MeshFilter>().sharedMesh = Koni();
                kon.AddComponent<MeshRenderer>().sharedMaterial = mParti;
                Parca(PrimitiveType.Sphere, sapka, new Vector3(-0.05f, 0.37f, 0), Vector3.one * 0.09f, mPartiTop);
                Golgesiz(Parca(PrimitiveType.Cylinder, sapka, new Vector3(0, 0.05f, 0), new Vector3(0.27f, 0.015f, 0.27f), mPartiTop));
                break;
            }
            case "sapka_cicek":
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4f;
                    var yer = new Vector3(Mathf.Cos(a) * 0.16f, 0.02f, Mathf.Sin(a) * 0.16f);
                    Parca(PrimitiveType.Sphere, sapka, yer, new Vector3(0.1f, 0.06f, 0.1f), mCicekEk[i % mCicekEk.Length]);
                    Golgesiz(Parca(PrimitiveType.Sphere, sapka, yer + new Vector3(0, 0.025f, 0), Vector3.one * 0.04f, mPartiTop));
                }
                break;
            case "sapka_pervane":
            {
                Parca(PrimitiveType.Sphere, sapka, new Vector3(0, 0.02f, 0), new Vector3(0.3f, 0.16f, 0.3f), mBalonM);
                Golgesiz(Parca(PrimitiveType.Cylinder, sapka, new Vector3(0, 0.02f, 0.13f), new Vector3(0.22f, 0.01f, 0.14f), mBalonK));   // siperlik
                Parca(PrimitiveType.Cylinder, sapka, new Vector3(0, 0.12f, 0), new Vector3(0.025f, 0.05f, 0.025f), mBalonS);
                pervane = new GameObject("Pervane").transform;
                pervane.SetParent(sapka, false);
                pervane.localPosition = new Vector3(0, 0.17f, 0);
                Parca(PrimitiveType.Cube, pervane, new Vector3(0.11f, 0, 0), new Vector3(0.2f, 0.012f, 0.05f), mBalonK, new Vector3(12f, 0, 0));
                Parca(PrimitiveType.Cube, pervane, new Vector3(-0.11f, 0, 0), new Vector3(0.2f, 0.012f, 0.05f), mBalonS, new Vector3(-12f, 0, 0));
                break;
            }
            case "sapka_bere": BereYap(); break;
            case "sapka_kulaklik": KulaklikYap(); break;
            case "sapka_kask": KaskYap(); break;
            case "sapka_noel": NoelSapkaYap(); break;
            default:   // altın taç
                Parca(PrimitiveType.Cylinder, sapka, new Vector3(0, 0.04f, 0), new Vector3(0.26f, 0.04f, 0.26f), mAltin);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3f;
                    var uc = new GameObject("Uc");
                    uc.transform.SetParent(sapka, false);
                    uc.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.115f, 0.07f, Mathf.Sin(a) * 0.115f);
                    uc.transform.localScale = new Vector3(0.04f, 0.11f, 0.04f);
                    uc.AddComponent<MeshFilter>().sharedMesh = Koni();
                    uc.AddComponent<MeshRenderer>().sharedMaterial = mAltin;
                    Golgesiz(Parca(PrimitiveType.Sphere, sapka, new Vector3(Mathf.Cos(a + 0.52f) * 0.13f, 0.045f, Mathf.Sin(a + 0.52f) * 0.13f), Vector3.one * 0.035f, mTacTasi));
                }
                break;
        }
        SapkaGuncelle();
    }

    void SapkaGuncelle()
    {
        if (sapka == null || model == null) return;
        if (pervane != null) pervane.Rotate(0, (durum == Durum.Oyun ? 900f : 300f) * Time.deltaTime, 0, Space.Self);
        if (gercekKarakter && sapkaBas != null)
        {
            sapka.position = sapkaBas.position + sapkaBas.TransformVector(basUstYerel);
            sapka.rotation = sapkaBas.rotation * basSapkaAci;
        }
        else
        {
            sapka.localPosition = new Vector3(0, 1.98f, 0);
            sapka.localRotation = Quaternion.identity;
        }
    }

    // ================================================================ hayvanlar
    class Hayvan { public Transform t, bas, kuyruk; public Transform[] kanat; public int tur; public float faz, x, z, y, yon; public bool kacti; public float kacisZaman; }
    readonly List<Hayvan> hayvanlar = new List<Hayvan>();
    float hayvanSayac = 30f, sonHayvanZ;

    void Hayvanlar(float dt)
    {
        if (!Canli) return;
        if (durum == Durum.Oyun)
        {
            hayvanSayac -= hiz * dt;
            if (hayvanSayac <= 0f)
            {
                hayvanSayac = Random.Range(22f, 38f);
                bool gece = aktifTema != null && aktifTema.gece;
                if (!gece || Random.value < 0.35f) HayvanYap(pz + Random.Range(85f, 105f));
            }
        }
        for (int i = hayvanlar.Count - 1; i >= 0; i--)
        {
            var h = hayvanlar[i];
            if (h.t == null || h.z < pz - 15f || (h.kacti && Time.time - h.kacisZaman > 4f && h.tur == 3))
            {
                if (h.t != null) Destroy(h.t.gameObject);
                hayvanlar.RemoveAt(i); continue;
            }
            HayvanIlerlet(h, dt);
        }
    }

    void HayvanYap(float z)
    {
        bool kis = aktifTema != null && aktifTema.karli;
        int tur = Random.Range(0, 4);
        float yan = Random.value < 0.5f ? -1f : 1f;
        var h = new Hayvan { tur = tur, z = z, faz = Random.value * 6f };
        h.t = new GameObject("Hayvan").transform;
        var t = h.t;
        switch (tur)
        {
            case 0:   // tavşan
            {
                var m = kis ? mTavsanKis : mTavsan;
                h.x = yan * Random.Range(3.2f, 6f);
                Parca(PrimitiveType.Sphere, t, new Vector3(0, 0.2f, 0), new Vector3(0.32f, 0.28f, 0.42f), m);
                h.bas = new GameObject("Bas").transform; h.bas.SetParent(t, false); h.bas.localPosition = new Vector3(0, 0.36f, 0.2f);
                Parca(PrimitiveType.Sphere, h.bas, Vector3.zero, Vector3.one * 0.22f, m);
                Parca(PrimitiveType.Capsule, h.bas, new Vector3(-0.05f, 0.18f, -0.02f), new Vector3(0.06f, 0.13f, 0.045f), m, new Vector3(-10, 0, -8));
                Parca(PrimitiveType.Capsule, h.bas, new Vector3(0.05f, 0.18f, -0.02f), new Vector3(0.06f, 0.13f, 0.045f), m, new Vector3(-10, 0, 8));
                Golgesiz(Parca(PrimitiveType.Sphere, h.bas, new Vector3(-0.06f, 0.03f, 0.09f), Vector3.one * 0.035f, mSiyah));
                Golgesiz(Parca(PrimitiveType.Sphere, h.bas, new Vector3(0.06f, 0.03f, 0.09f), Vector3.one * 0.035f, mSiyah));
                Golgesiz(Parca(PrimitiveType.Sphere, t, new Vector3(0, 0.25f, -0.22f), Vector3.one * 0.12f, mBeyazEk));
                h.yon = Random.Range(0f, 360f);
                break;
            }
            case 1:   // sincap
            {
                h.x = yan * Random.Range(3.0f, 5.5f);
                Parca(PrimitiveType.Capsule, t, new Vector3(0, 0.2f, 0), new Vector3(0.16f, 0.16f, 0.15f), mSincap);
                h.bas = new GameObject("Bas").transform; h.bas.SetParent(t, false); h.bas.localPosition = new Vector3(0, 0.42f, 0.03f);
                Parca(PrimitiveType.Sphere, h.bas, Vector3.zero, Vector3.one * 0.15f, mSincap);
                Parca(PrimitiveType.Sphere, h.bas, new Vector3(-0.05f, 0.08f, 0), new Vector3(0.04f, 0.06f, 0.03f), mSincap);
                Parca(PrimitiveType.Sphere, h.bas, new Vector3(0.05f, 0.08f, 0), new Vector3(0.04f, 0.06f, 0.03f), mSincap);
                Golgesiz(Parca(PrimitiveType.Sphere, h.bas, new Vector3(-0.04f, 0.02f, 0.06f), Vector3.one * 0.03f, mSiyah));
                Golgesiz(Parca(PrimitiveType.Sphere, h.bas, new Vector3(0.04f, 0.02f, 0.06f), Vector3.one * 0.03f, mSiyah));
                h.kuyruk = new GameObject("Kuyruk").transform; h.kuyruk.SetParent(t, false); h.kuyruk.localPosition = new Vector3(0, 0.12f, -0.1f);
                Parca(PrimitiveType.Sphere, h.kuyruk, new Vector3(0, 0.12f, -0.08f), new Vector3(0.16f, 0.28f, 0.14f), mSincap, new Vector3(-20, 0, 0));
                Parca(PrimitiveType.Sphere, h.kuyruk, new Vector3(0, 0.3f, -0.02f), new Vector3(0.14f, 0.16f, 0.14f), mSincap);
                h.yon = yan > 0 ? -90f : 90f;   // yola bakar
                break;
            }
            case 2:   // geyik (uzakta otlar)
            {
                h.x = yan * Random.Range(8f, 14f);
                Parca(PrimitiveType.Capsule, t, new Vector3(0, 1.0f, 0), new Vector3(0.48f, 0.55f, 0.48f), mGeyik, new Vector3(90, 0, 0));
                Golgesiz(Parca(PrimitiveType.Sphere, t, new Vector3(0, 1.05f, -0.52f), Vector3.one * 0.16f, mGeyikAcik));
                foreach (var b in new[] { new Vector3(-0.15f, 0.42f, 0.32f), new Vector3(0.15f, 0.42f, 0.32f), new Vector3(-0.15f, 0.42f, -0.32f), new Vector3(0.15f, 0.42f, -0.32f) })
                    Parca(PrimitiveType.Cylinder, t, b, new Vector3(0.08f, 0.42f, 0.08f), mGeyik);
                h.bas = new GameObject("Boyun").transform; h.bas.SetParent(t, false); h.bas.localPosition = new Vector3(0, 1.15f, 0.4f);
                Parca(PrimitiveType.Capsule, h.bas, new Vector3(0, 0.22f, 0.08f), new Vector3(0.16f, 0.26f, 0.16f), mGeyik, new Vector3(25, 0, 0));
                Parca(PrimitiveType.Sphere, h.bas, new Vector3(0, 0.48f, 0.22f), new Vector3(0.2f, 0.2f, 0.32f), mGeyik);
                Golgesiz(Parca(PrimitiveType.Sphere, h.bas, new Vector3(0, 0.45f, 0.38f), Vector3.one * 0.07f, mSiyah));
                for (int i = -1; i <= 1; i += 2)
                {
                    Parca(PrimitiveType.Cylinder, h.bas, new Vector3(i * 0.07f, 0.66f, 0.17f), new Vector3(0.025f, 0.12f, 0.025f), mBoynuz, new Vector3(0, 0, i * -25f));
                    Parca(PrimitiveType.Cylinder, h.bas, new Vector3(i * 0.15f, 0.78f, 0.17f), new Vector3(0.02f, 0.07f, 0.02f), mBoynuz, new Vector3(30, 0, i * -10f));
                    Golgesiz(Parca(PrimitiveType.Sphere, h.bas, new Vector3(i * 0.08f, 0.53f, 0.3f), Vector3.one * 0.04f, mSiyah));
                }
                h.yon = Random.Range(0f, 360f);
                break;
            }
            default:  // yerde dolaşan kuşlar: yaklaşınca havalanır
            {
                h.x = yan * Random.Range(2.9f, 4.5f);
                int adet = Random.Range(3, 6);
                h.kanat = new Transform[adet * 2];
                for (int i = 0; i < adet; i++)
                {
                    var kus = new GameObject("Kus").transform;
                    kus.SetParent(t, false);
                    kus.localPosition = new Vector3(Random.Range(-0.6f, 0.6f), 0, Random.Range(-0.8f, 0.8f));
                    kus.localRotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
                    var m = Random.value < 0.5f ? mKusMavi : mKusKirmizi;
                    Parca(PrimitiveType.Sphere, kus, new Vector3(0, 0.1f, 0), new Vector3(0.12f, 0.1f, 0.17f), m);
                    Parca(PrimitiveType.Sphere, kus, new Vector3(0, 0.17f, 0.07f), Vector3.one * 0.08f, m);
                    Golgesiz(Parca(PrimitiveType.Sphere, kus, new Vector3(0, 0.165f, 0.12f), new Vector3(0.03f, 0.025f, 0.05f), mGaga));
                    for (int j = 0; j < 2; j++)
                    {
                        var k = new GameObject("Kanat").transform;
                        k.SetParent(kus, false);
                        k.localPosition = new Vector3(j == 0 ? -0.05f : 0.05f, 0.12f, 0);
                        Golgesiz(Parca(PrimitiveType.Cube, k, new Vector3(j == 0 ? -0.07f : 0.07f, 0, 0), new Vector3(0.14f, 0.015f, 0.09f), m));
                        h.kanat[i * 2 + j] = k;
                    }
                }
                break;
            }
        }
        t.position = new Vector3(h.x, 0, h.z);
        t.rotation = Quaternion.Euler(0, h.yon, 0);
        hayvanlar.Add(h);
    }

    void HayvanIlerlet(Hayvan h, float dt)
    {
        h.faz += dt;
        bool yakin = h.z - pz < (h.tur == 2 ? 30f : h.tur == 3 ? 11f : 9f);
        if (yakin && !h.kacti) { h.kacti = true; h.kacisZaman = Time.time; if (h.tur == 3) Cal(sKuslar[Random.Range(0, sKuslar.Length)], 0.25f, 1.1f); }
        float disari = h.x > 0 ? 1f : -1f;
        switch (h.tur)
        {
            case 0:   // tavşan: yerinde zıplar, yaklaşınca dışarı doğru kaçar
            {
                float hop = h.kacti ? 7f : 2.5f;
                h.y = Mathf.Abs(Mathf.Sin(h.faz * hop)) * (h.kacti ? 0.35f : 0.12f);
                if (h.kacti)
                {
                    h.x += disari * 3.5f * dt; h.z += 1.5f * dt;
                    h.yon = Mathf.LerpAngle(h.yon, disari > 0 ? 70f : -70f, dt * 8f);
                }
                if (h.bas != null) h.bas.localRotation = Quaternion.Euler(Mathf.Sin(h.faz * 3f) * 6f, 0, 0);
                break;
            }
            case 1:   // sincap: kuyruğunu sallar, yaklaşınca hızla kaçar
                if (h.kuyruk != null) h.kuyruk.localRotation = Quaternion.Euler(Mathf.Sin(h.faz * 6f) * 12f, 0, Mathf.Sin(h.faz * 4f) * 10f);
                if (h.kacti)
                {
                    h.x += disari * 5f * dt;
                    h.y = Mathf.Abs(Mathf.Sin(h.faz * 14f)) * 0.08f;
                    h.yon = Mathf.LerpAngle(h.yon, disari > 0 ? 90f : -90f, dt * 10f);
                }
                if (h.bas != null && !h.kacti) h.bas.localRotation = Quaternion.Euler(0, Mathf.Sin(h.faz * 1.5f) * 25f, 0);
                break;
            case 2:   // geyik: otlar, yaklaşınca başını kaldırıp bakar
            {
                float hedefAci = h.kacti ? -5f : 55f + Mathf.Sin(h.faz * 2f) * 5f;
                if (h.bas != null) h.bas.localRotation = Quaternion.Slerp(h.bas.localRotation, Quaternion.Euler(hedefAci, 0, 0), dt * 3f);
                if (h.kacti)
                {
                    Vector3 bak = new Vector3(px - h.x, 0, pz - h.z);
                    if (bak.sqrMagnitude > 0.01f) h.yon = Mathf.LerpAngle(h.yon, Quaternion.LookRotation(bak).eulerAngles.y, dt * 2f);
                }
                break;
            }
            default:  // kuşlar: yerde gagalar, yaklaşınca havalanıp uçar
                if (h.kacti)
                {
                    float g = Time.time - h.kacisZaman;
                    h.y = g * g * 1.2f + g * 2.5f;
                    h.x += disari * 2.5f * dt; h.z += 4f * dt;
                    for (int i = 0; i < h.kanat.Length; i++)
                        h.kanat[i].localRotation = Quaternion.Euler(0, 0, (i % 2 == 0 ? 1f : -1f) * Mathf.Sin(Time.time * 30f + i) * 55f);
                }
                else
                    for (int i = 0; i < h.kanat.Length; i += 2)
                    {
                        var kus = h.kanat[i].parent;
                        kus.localRotation = Quaternion.Euler(Mathf.Max(0f, Mathf.Sin(h.faz * 5f + i)) * 35f, kus.localEulerAngles.y, 0);
                    }
                break;
        }
        h.t.position = new Vector3(h.x, h.y, h.z);
        h.t.rotation = Quaternion.Euler(0, h.yon, 0);
    }

    // ================================================================ yağmur ve gökkuşağı
    int yagmurDurum;            // 0 bekliyor, 1 yağıyor, 2 gökkuşağı, 3 bitti
    float yagmurBasla, yagmurZaman, yagmurMiktar, yagmurSayac, sonYagmurUygulanan = -1f;
    Transform gokkusagi;

    void GokkusagiKur()
    {
        gokkusagi = new GameObject("Gokkusagi").transform;
        float r = 46f, w = 1.6f;
        for (int i = 0; i < mGokkusagi.Length; i++)
        {
            var g = new GameObject("Bant");
            g.transform.SetParent(gokkusagi, false);
            g.AddComponent<MeshFilter>().sharedMesh = YarimHalka(r - i * w, r - (i + 1) * w, 48);
            var mr = g.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mGokkusagi[i];
            mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
        }
        gokkusagi.gameObject.SetActive(false);
    }

    // kodlar_46: ön ve arka yüz ayrı köşe noktaları kullanır. Eskiden aynı noktaları paylaştıkları için
    // yüzey yönleri (normal) sıfır çıkıyor, ışıklandırma bozulup ekranı beyaz bir parlama kaplıyordu.
    static Mesh YarimHalka(float dis, float ic, int n)
    {
        int k = (n + 1) * 2;
        var v = new Vector3[k * 2];
        var nr = new Vector3[k * 2];
        var tr = new int[n * 12];
        for (int i = 0; i <= n; i++)
        {
            float a = Mathf.PI * i / n;
            var d = new Vector3(Mathf.Cos(a) * dis, Mathf.Sin(a) * dis, 0);
            var c = new Vector3(Mathf.Cos(a) * ic, Mathf.Sin(a) * ic, 0);
            v[i * 2] = d; v[i * 2 + 1] = c;            // ön yüz
            v[k + i * 2] = d; v[k + i * 2 + 1] = c;    // arka yüz
            nr[i * 2] = nr[i * 2 + 1] = Vector3.back;
            nr[k + i * 2] = nr[k + i * 2 + 1] = Vector3.forward;
        }
        for (int i = 0; i < n; i++)
        {
            int a = i * 2, b = a + 1, c = a + 2, d = a + 3, o = i * 12;
            tr[o] = a; tr[o + 1] = c; tr[o + 2] = b; tr[o + 3] = b; tr[o + 4] = c; tr[o + 5] = d;                         // ön yüz
            tr[o + 6] = k + a; tr[o + 7] = k + b; tr[o + 8] = k + c; tr[o + 9] = k + b; tr[o + 10] = k + d; tr[o + 11] = k + c; // arka yüz
        }
        var m = new Mesh { vertices = v, normals = nr, triangles = tr };
        m.RecalculateBounds();
        return m;
    }

    void Yagmur(float dt)
    {
        bool uygun = Canli && aktifTema != null && !aktifTema.gece && !aktifTema.kar;
        if (durum == Durum.Oyun && uygun)
        {
            if (yagmurDurum == 0 && mesafe > yagmurBasla)
            {
                yagmurDurum = 1; yagmurZaman = Time.time;
                Duyur("YAĞMUR BAŞLADI!", new Color(0.7f, 0.85f, 1f));
            }
            else if (yagmurDurum == 1 && Time.time - yagmurZaman > 13f)
            {
                yagmurDurum = 2; yagmurZaman = Time.time;
                Duyur("GÖKKUŞAĞI! +10 PARA", new Color(1f, 0.75f, 0.9f));
                para += 10;
                Cal(sGorev, 0.5f, 1.2f);
            }
            else if (yagmurDurum == 2 && Time.time - yagmurZaman > 12f) yagmurDurum = 3;
        }
        float hedef = (yagmurDurum == 1 && durum == Durum.Oyun) ? 1f : 0f;
        if (durum == Durum.Duraklat) hedef = yagmurMiktar;
        yagmurMiktar = Mathf.MoveTowards(yagmurMiktar, hedef, dt * 0.5f);
        YagmurIsiginiUygula();
        if (yagmurKaynak != null)
        {
            yagmurKaynak.volume = yagmurMiktar * 0.5f * ayar.sesSeviyesi;
            if (yagmurMiktar > 0.01f && !yagmurKaynak.isPlaying) yagmurKaynak.Play();
            else if (yagmurMiktar <= 0.01f && yagmurKaynak.isPlaying) yagmurKaynak.Stop();
        }
        // yağmur damlaları
        if (yagmurMiktar > 0.02f && efektKok != null && durum != Durum.Duraklat)
        {
            yagmurSayac += dt * 260f * yagmurMiktar;
            while (yagmurSayac >= 1f)
            {
                yagmurSayac -= 1f;
                var k = BosKivilcim(PrimitiveType.Cube);
                k.r.sharedMaterial = mYagmur;
                k.t.position = new Vector3(px + Random.Range(-9f, 9f), Random.Range(5f, 9f), pz + Random.Range(-3f, 26f));
                k.t.rotation = Quaternion.identity;
                k.hiz = new Vector3(0f, -17f, 0f);
                k.olcek = new Vector3(0.02f, 0.45f, 0.02f);
                k.omur = k.sure = 0.5f; k.yercekimi = false; k.kucul = false;
                k.t.localScale = k.olcek; k.t.gameObject.SetActive(true);
            }
        }
        // gökkuşağı yolun ilerisinde, gökyüzünde
        if (gokkusagi != null)
        {
            bool gor = yagmurDurum == 2 && (durum == Durum.Oyun || durum == Durum.Duraklat);
            if (gokkusagi.gameObject.activeSelf != gor) gokkusagi.gameObject.SetActive(gor);
            if (gor)
            {
                float g = Time.time - yagmurZaman;
                float s = Mathf.Clamp01(g * 0.6f) * Mathf.Clamp01((12f - g) * 0.6f);
                gokkusagi.position = new Vector3(px * 0.3f + 15f, -8f, pz + 130f);
                gokkusagi.rotation = Quaternion.Euler(0, 12f, 0);
                gokkusagi.localScale = new Vector3(s, s, 1f);
            }
        }
    }

    // Yağmurda güneş kısılır, sis ve ortam ışığı griye döner (tema renkleri bozulmaz)
    void YagmurIsiginiUygula()
    {
        if (aktifTema == null || !Canli) return;
        if (Mathf.Abs(yagmurMiktar - sonYagmurUygulanan) < 0.002f) return;
        sonYagmurUygulanan = yagmurMiktar;
        var t = aktifTema;
        var gri = new Color(0.62f, 0.66f, 0.72f);
        // kodlar_45: yağmurda ekran sis basmış gibi olmasın: grileşme ve kararma hafifletildi
        if (gunesIsik != null) gunesIsik.intensity = ayar.gunesGucu * t.gunesGuc * (1f - 0.2f * yagmurMiktar);
        RenderSettings.fogColor = Color.Lerp(t.sis, gri, 0.2f * yagmurMiktar);
        RenderSettings.ambientSkyColor = Color.Lerp(t.ambGok, gri * 0.9f, 0.2f * yagmurMiktar);
        if (kam != null) kam.backgroundColor = RenderSettings.fogColor;
        if (gokMat != null && gokMat.HasProperty("_Exposure")) gokMat.SetFloat("_Exposure", t.gokParlak * (1f - 0.15f * yagmurMiktar));
    }

    // ================================================================ sesler ve müzik
    AudioSource muzikKaynak, yagmurKaynak;
    AudioClip sBalon, sKir, sGorev, sKasa, sKizma, sFirlat;
    AudioClip[] muzikler;
    const int MSR = 22050;

    void EkSesler()
    {
        sBalon = Klip("Balon", Kayan(0.5f, 380f, 1200f, 0.4f));
        sFirlat = Klip("Firlat", Hisirti(0.5f, 0.08f, 0.5f, 0.9f));
        sKir = Klip("Kir", KirilmaSesi());
        sGorev = Klip("Gorev", Notalar(new[] { 784f, 988f, 1175f, 1568f }, 0.09f));
        sKasa = Klip("Kasa", KasaSesi());
        sKizma = Klip("Kizma", KizmaSesi());
        if (kam == null) return;
        yagmurKaynak = kam.gameObject.AddComponent<AudioSource>();
        yagmurKaynak.clip = Klip("Yagmur", YagmurSesi());
        yagmurKaynak.loop = true; yagmurKaynak.playOnAwake = false; yagmurKaynak.volume = 0f;
        muzikKaynak = kam.gameObject.AddComponent<AudioSource>();
        muzikKaynak.loop = true; muzikKaynak.playOnAwake = false;
        muzikler = new[] { MuzikUret("Muzik_Nese", 0), MuzikUret("Muzik_Gece", 1), MuzikUret("Muzik_Kacis", 2) };
    }

    void Muzik()
    {
        if (muzikKaynak == null || muzikler == null) return;
        bool oyunda = durum == Durum.Oyun || durum == Durum.Duraklat || durum == Durum.Bitti || durum == Durum.EtapBitti || durum == Durum.DevamSor;
        int no = 0;
        if (oyunda)
        {
            if (Etapta && AktifEtap.tema != null && AktifEtap.tema.gece) no = 1;
            else if ((Etapta && (AktifEtap.final || AktifEtap.dag)) || (!Etapta && mesafe > 1200f)) no = 2;
        }
        if (muzikKaynak.clip != muzikler[no]) { muzikKaynak.clip = muzikler[no]; muzikKaynak.Play(); }
        else if (!muzikKaynak.isPlaying && ayar.muzikSeviyesi > 0f) muzikKaynak.Play();
        // hız arttıkça müziğin temposu da artar (turboda biraz daha)
        float tempo = 1f;
        if (durum == Durum.Oyun)
        {
            float oran = Etapta ? Mathf.Clamp01(mesafe / AktifEtap.uzunluk) : Mathf.Clamp01((hiz - ayar.baslangicHizi) / Mathf.Max(1f, ayar.enYuksekHiz - ayar.baslangicHizi));
            tempo = Mathf.Lerp(1f, 1.12f, oran) + (turbo > 0f ? 0.06f : 0f);
        }
        muzikKaynak.pitch = Mathf.MoveTowards(muzikKaynak.pitch, tempo, Time.unscaledDeltaTime * 0.3f);
        float hedef = ayar.muzikSeviyesi * (durum == Durum.Oyun ? 0.55f : durum == Durum.Duraklat ? 0.15f : 0.35f);
        muzikKaynak.volume = Mathf.MoveTowards(muzikKaynak.volume, hedef, Time.unscaledDeltaTime * 0.8f);
    }

    float[] Kayan(float sure, float f0, float f1, float guc)
    {
        int n = (int)(SR * sure); var v = new float[n]; float faz = 0;
        for (int i = 0; i < n; i++)
        {
            float f = i / (float)n;
            faz += 2 * Mathf.PI * Mathf.Lerp(f0, f1, f * f) / SR;
            v[i] = Mathf.Sin(faz) * Mathf.Sin(Mathf.PI * f) * guc * (1f + 0.15f * Mathf.Sin(2 * Mathf.PI * 18f * i / SR));
        }
        return v;
    }

    float[] KirilmaSesi()
    {
        int n = (int)(SR * 0.45f); var v = new float[n]; float lp = 0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            lp += 0.4f * (Gurul() - lp);
            float citirti = (sr.NextDouble() < 0.02 ? 1f : 0f) * Mathf.Exp(-t * 6f);
            v[i] = (lp * Mathf.Exp(-t * 14f) + citirti * Gurul() * 1.5f + Mathf.Sin(2 * Mathf.PI * 140f * t) * Mathf.Exp(-t * 20f) * 0.6f) * 0.8f;
        }
        return v;
    }

    float[] KasaSesi()
    {
        var a = Notalar(new[] { 1568f, 2093f }, 0.06f);
        int n = a.Length; var v = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            v[i] = a[i] + Gurul() * 0.25f * Mathf.Exp(-t * 30f);
        }
        return v;
    }

    // Medine kızınca: "hıh-hıh!" diye alçalan iki kısa ses
    float[] KizmaSesi()
    {
        int n = (int)(SR * 0.6f); var v = new float[n]; float faz = 0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            bool ikinci = t > 0.28f;
            float yerel = ikinci ? t - 0.3f : t;
            float uz = 0.24f;
            float zarf = yerel > 0 && yerel < uz ? Mathf.Sin(Mathf.PI * yerel / uz) : 0f;
            float frek = (ikinci ? 330f : 420f) * (1f - 0.35f * yerel / uz);
            faz += 2 * Mathf.PI * frek / SR;
            float ses = Mathf.Sin(faz) + 0.5f * Mathf.Sin(2 * faz) + 0.3f * Mathf.Sin(3 * faz);   // vız vız, burundan
            v[i] = ses * zarf * 0.3f;
        }
        return v;
    }

    float[] YagmurSesi()
    {
        int n = SR * 4, ek = SR / 2; var v = new float[n + ek]; float lp = 0;
        for (int i = 0; i < n + ek; i++)
        {
            lp += 0.35f * (Gurul() - lp);
            float damla = sr.NextDouble() < 0.0015 ? Gurul() * 1.2f : 0f;
            v[i] = lp * 0.5f + damla;
        }
        var son = new float[n];
        for (int i = 0; i < n; i++) son[i] = v[i];
        for (int i = 0; i < ek; i++) { float f = i / (float)ek; son[i] = v[n + i] * (1 - f) + v[i] * f; }
        return son;
    }

    // Kod içinde üretilen döngü müzik: bas, arpej, ezgi ve davul
    // tur 0: neşeli (gündüz), 1: sakin (gece), 2: hızlı (büyük kaçış)
    AudioClip MuzikUret(string ad, int tur)
    {
        var rnd = new System.Random(7 + tur * 31);
        float bpm = tur == 0 ? 126f : tur == 1 ? 92f : 150f;
        int kok = tur == 1 ? 57 : tur == 2 ? 62 : 60;
        int[] olcek = tur == 1 ? new[] { 0, 2, 3, 5, 7, 8, 10 } : new[] { 0, 2, 4, 5, 7, 9, 11 };
        int[] akorlar = tur == 0 ? new[] { 0, 4, 5, 3 } : tur == 1 ? new[] { 0, 5, 2, 6 } : new[] { 0, 5, 3, 4 };
        int[] penta = tur == 1 ? new[] { 0, 3, 5, 7, 10 } : new[] { 0, 2, 4, 7, 9 };
        float vurus = 60f / bpm;
        int vurusSayi = 32;
        int n = (int)(MSR * vurus * vurusSayi);
        var v = new float[n];

        float Frek(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);
        int Derece(int d) => olcek[((d % 7) + 7) % 7] + 12 * Mathf.FloorToInt(d / 7f);

        void Nota(float bas, float sure, float frek, float guc, int dalga, float sonum)
        {
            int b = (int)(bas * MSR), uz = (int)((sure + 0.15f) * MSR);
            float faz = 0;
            for (int i = 0; i < uz; i++)
            {
                float t = i / (float)MSR;
                faz += 2 * Mathf.PI * frek / MSR;
                float s;
                if (dalga == 0) s = Mathf.Sin(faz);                                                        // yumuşak
                else if (dalga == 1) s = Mathf.Asin(Mathf.Sin(faz)) * 0.637f;                              // üçgen
                else s = Mathf.Sin(faz) + 0.35f * Mathf.Sin(2 * faz) + 0.15f * Mathf.Sin(3 * faz);       // çan gibi
                float zarf = Mathf.Min(1f, t * 200f) * Mathf.Exp(-t * sonum) * (t > sure ? Mathf.Max(0f, 1f - (t - sure) / 0.15f) : 1f);
                v[(b + i) % n] += s * zarf * guc;
            }
        }
        void Davul(float bas, int cesit, float guc)
        {
            int b = (int)(bas * MSR), uz = (int)(0.25f * MSR);
            float faz = 0, lp = 0;
            for (int i = 0; i < uz; i++)
            {
                float t = i / (float)MSR, s;
                float g = (float)(rnd.NextDouble() * 2 - 1);
                if (cesit == 0) { faz += 2 * Mathf.PI * Mathf.Lerp(120f, 45f, Mathf.Min(1f, t * 12f)) / MSR; s = Mathf.Sin(faz) * Mathf.Exp(-t * 18f); }   // tok vuruş
                else if (cesit == 1) { lp += 0.5f * (g - lp); s = (g - lp) * Mathf.Exp(-t * 22f) * 0.8f + Mathf.Sin(2 * Mathf.PI * 190f * t) * Mathf.Exp(-t * 30f) * 0.3f; }  // trampet
                else { lp += 0.6f * (g - lp); s = (g - lp) * Mathf.Exp(-t * 70f) * 0.5f; }                                                                 // zil
                v[(b + i) % n] += s * guc;
            }
        }

        for (int vb = 0; vb < vurusSayi; vb++)
        {
            float t0 = vb * vurus;
            int akor = akorlar[(vb / 8) % akorlar.Length];
            int akorKok = Derece(akor);
            // bas: vuruşta kök, ara vuruşta oktav
            Nota(t0, vurus * 0.45f, Frek(kok - 24 + akorKok), tur == 1 ? 0.28f : 0.34f, 1, 5f);
            if (tur != 1) Nota(t0 + vurus * 0.5f, vurus * 0.4f, Frek(kok - 12 + akorKok), 0.18f, 1, 6f);
            // arpej: sekizlik notalar
            for (int a = 0; a < 2; a++)
            {
                int d = akor + new[] { 0, 2, 4, 2 }[(vb * 2 + a) % 4];
                Nota(t0 + a * vurus * 0.5f, vurus * 0.45f, Frek(kok + Derece(d)), tur == 1 ? 0.07f : 0.09f, 0, 7f);
            }
            // davul
            if (tur == 1) { if (vb % 2 == 1) Davul(t0 + vurus * 0.5f, 2, 0.12f); }
            else
            {
                if (vb % 2 == 0) Davul(t0, 0, 0.55f);
                else Davul(t0, 1, 0.3f);
                Davul(t0 + vurus * 0.5f, 2, 0.16f);
                if (tur == 2) Davul(t0 + vurus * 0.75f, 0, 0.3f);
            }
        }
        // ezgi: beşli dizide, akora uyan, ara ara susan ezgi (ilk 16 vuruş tekrar eder, sonu değişir)
        var ezgi = new int[16];
        int nota = 2;
        for (int i = 0; i < 16; i++)
        {
            nota = Mathf.Clamp(nota + rnd.Next(-2, 3), 0, 8);
            ezgi[i] = rnd.NextDouble() < 0.22 && i % 4 != 0 ? -1 : nota;
        }
        for (int vb = 0; vb < vurusSayi; vb++)
        {
            int e = ezgi[vb % 16];
            if (vb >= 28) e = vb == 31 ? -1 : (vb == 28 ? 0 : 2 - (vb - 29));   // bitişte köke iner
            if (e < 0) continue;
            int midi = kok + 12 + penta[e % 5] + 12 * (e / 5);
            float uz = rnd.NextDouble() < 0.3 ? vurus * 0.45f : vurus * 0.9f;
            Nota(vb * vurus, uz, Frek(midi), tur == 1 ? 0.12f : 0.14f, 2, tur == 1 ? 2.5f : 3.5f);
            if (uz < vurus * 0.5f && rnd.NextDouble() < 0.6) Nota(vb * vurus + vurus * 0.5f, vurus * 0.4f, Frek(midi + (rnd.NextDouble() < 0.5 ? 2 : -3)), 0.11f, 2, 4f);
        }
        float tepe = 0.001f;
        for (int i = 0; i < n; i++) tepe = Mathf.Max(tepe, Mathf.Abs(v[i]));
        for (int i = 0; i < n; i++) v[i] = v[i] / tepe * 0.8f;
        var c = AudioClip.Create(ad, n, 1, MSR, false);
        c.SetData(v, 0);
        return c;
    }

    // ================================================================ ekranda kısa duyurular
    class Duyuru { public string metin; public float zaman; public Color renk; }
    readonly List<Duyuru> duyurular = new List<Duyuru>();

    void Duyur(string metin, Color renk)
    {
        if (duyurular.Exists(d => d.metin == metin)) return;   // aynı yazı üst üste çıkmasın
        duyurular.Add(new Duyuru { metin = metin, zaman = Time.unscaledTime, renk = renk });
        if (duyurular.Count > 2) duyurular.RemoveAt(0);         // ekranda en çok 2 yazı
    }

    void EkHud(float k, float W, float H)
    {
        GencHud(k, W, H);
        float simdi = Time.unscaledTime;
        float omur = durum == Durum.Oyun ? 1.8f : 2.8f;          // oyun sırasında kısa sürer
        duyurular.RemoveAll(d => simdi - d.zaman > omur);
        if (duyurular.Count == 0) return;
        bool oyunda = durum == Durum.Oyun;
        // oyun sırasında küçük ve ekranın üstünde (yolu kapatmasın)
        var st = new GUIStyle(yazi) { fontSize = Mathf.RoundToInt((oyunda ? 20 : 32) * k) };
        float y = oyunda ? H * 0.17f : H * 0.06f;
        for (int i = duyurular.Count - 1; i >= 0; i--)
        {
            var d = duyurular[i];
            float g = simdi - d.zaman;
            float olcek = Mathf.Clamp01(g * 6f);
            float alfa = Mathf.Clamp01((omur - g) * 2f);   // kodlar_88: soluk durmasın
            var eski = GUI.color;
            GUI.color = new Color(1, 1, 1, alfa);
            var s = Sigdir(st, d.metin, W * (oyunda ? 0.6f : 0.9f));
            s.fontSize = Mathf.Max(12, Mathf.RoundToInt(s.fontSize * (0.6f + 0.4f * olcek)));
            Vector2 boy = s.CalcSize(new GUIContent(d.metin));
            float yuk = (oyunda ? 38 : 56) * k;
            var r = new Rect((W - boy.x) / 2 - 18 * k, y, boy.x + 36 * k, yuk);
            if (oyunda) DuzKutu(r, new Color(0.02f, 0.10f, 0.15f, 0.82f)); else GUI.Box(r, GUIContent.none, hap);
            // kodlar_88: yazı her zaman BEYAZ (renkli yazılar zeminde boğuluyordu); duyurunun rengi alttaki ince şeritte görünür
            DuzKutu(new Rect(r.x + 10 * k, r.yMax - 5 * k, r.width - 20 * k, 3 * k), d.renk);
            Kenarli(r, d.metin, s, Color.white, new Color(0.01f, 0.06f, 0.09f), (oyunda ? 2.2f : 2.8f) * k);
            GUI.color = eski;
            y += yuk + 6 * k;
        }
    }

    // ================================================================ menüye eklenen düğmeler ve ekranlar
    void MenuEkDugmeleri(float k)
    {
        SeviyeCubugu(k);
        if (HediyeVar)
        {
            float nabiz = 1f + 0.05f * Mathf.Sin(Time.unscaledTime * 6f);
            var hs = new GUIStyle(dugme) { fontSize = Mathf.RoundToInt(30 * k * nabiz) };
            if (HizliDugmeL("GÜNLÜK HEDİYE!", Sigdir(hs, "GÜNLÜK HEDİYE!", satirGenislik - 40 * k), GUILayout.Height(64 * k))) HediyeAl();
            GUILayout.Space(6 * k);
        }
        GUILayout.BeginHorizontal();
        float g = (satirGenislik - 16 * k) / 3f;
        var st = new GUIStyle(okDugme) { fontSize = Mathf.RoundToInt(24 * k) };
        if (HizliDugmeL("MARKET", Sigdir(st, "MARKET", g - 24 * k), GUILayout.Height(60 * k), GUILayout.Width(g))) { durum = Durum.Market; marketKaydir = Vector2.zero; }
        if (HizliDugmeL("GÖREVLER", Sigdir(st, "GÖREVLER", g - 24 * k), GUILayout.Height(60 * k), GUILayout.Width(g))) durum = Durum.Gorevler;
        if (HizliDugmeL("REKORLAR", Sigdir(st, "REKORLAR", g - 24 * k), GUILayout.Height(60 * k), GUILayout.Width(g))) { RekorlariYukle(); durum = Durum.Rekorlar; }
        GUILayout.EndHorizontal();
        GUILayout.Space(6 * k);
        GUILayout.BeginHorizontal();
        float g2 = (satirGenislik - 8 * k) / 2f;
        string oy = "OYUNCU: " + OyuncuAdi;
        if (HizliDugmeL("ROZETLER", Sigdir(st, "ROZETLER", g2 - 24 * k), GUILayout.Height(56 * k), GUILayout.Width(g2))) durum = Durum.Rozetler;
        if (HizliDugmeL(oy, Sigdir(st, oy, g2 - 24 * k), GUILayout.Height(56 * k), GUILayout.Width(g2))) { yeniAd = ""; durum = Durum.Oyuncular; }
        GUILayout.EndHorizontal();
        MenuYeniDugmeler(k, st);   // HAZİNE ve AYARLAR
        GUILayout.Space(8 * k);
    }

    void EkEkran(float k, float W, float H, bool genis, float pw)
    {
        float gen = genis ? Mathf.Min(W * 0.5f, 700 * k) : pw;
        float yuk = Mathf.Min(H - 40 * k, 640 * k);
        Rect p = genis ? new Rect(30 * k, (H - yuk) / 2, gen, yuk) : new Rect((W - gen) / 2, H - yuk - 20 * k, gen, yuk);
        GUI.Box(p, GUIContent.none, kutu);
        float ic = 22 * k;
        string bas = durum == Durum.SezonAvi ? "SEZON AVI" : durum == Durum.Hazine ? "HAZİNE" : durum == Durum.AyarlarEkran ? "AYARLAR" : durum == Durum.Market ? "MARKET" : durum == Durum.Gorevler ? "GÖREVLER" : durum == Durum.Rozetler ? "ROZETLER" : durum == Durum.Oyuncular ? "OYUNCULAR" : "REKORLAR";
        var bst = new GUIStyle(baslik) { fontSize = Mathf.RoundToInt(48 * k) };
        Kenarli(new Rect(p.x, p.y + 8 * k, p.width, 62 * k), bas, Sigdir(bst, bas, p.width - 40 * k), SARI, KAHVE, 3.5f * k);
        var pst = new GUIStyle(yazi) { alignment = TextAnchor.MiddleLeft, fontSize = Mathf.RoundToInt(24 * k) };
        GUI.DrawTexture(new Rect(p.x + ic, p.y + 76 * k, 34 * k, 34 * k), tParaIkon);
        Kenarli(new Rect(p.x + ic + 42 * k, p.y + 74 * k, 300 * k, 38 * k), toplamPara.ToString(), pst, SARI, KAHVE, 2f * k);

        Rect alan = new Rect(p.x + ic, p.y + 120 * k, p.width - ic * 2, p.height - 120 * k - 100 * k);
        satirGenislik = alan.width;
        GUILayout.BeginArea(alan);
        if (durum == Durum.Market) MarketIcerik(k, alan.width);
        else if (durum == Durum.Gorevler) GorevIcerik(k, alan.width);
        else if (durum == Durum.Rozetler) RozetIcerik(k, alan.width);
        else if (durum == Durum.Oyuncular) OyuncuIcerik(k, alan.width);
        else if (durum == Durum.Hazine) HazineIcerik(k, alan.width);
        else if (durum == Durum.SezonAvi) SezonAviIcerik(k, alan.width);
        else if (durum == Durum.AyarlarEkran) AyarIcerik(k, alan.width);
        else RekorIcerik(k, alan.width);
        GUILayout.EndArea();

        float by = p.y + p.height - 92 * k;
        if (HizliDugme(new Rect(p.x + ic, by, p.width - ic * 2, 74 * k), "GERİ", Sigdir(okDugme, "GERİ", p.width - ic * 2 - 30 * k))) durum = Durum.Menu;
    }

    void MarketIcerik(float k, float w)
    {
        string[] sekmeler = { "ŞAPKA", "İZ", "GÜÇLER", "HAREKET" };
        GUILayout.BeginHorizontal();
        float sg = (w - 18 * k) / 4f;
        for (int i = 0; i < 4; i++)
        {
            var st = new GUIStyle(i == marketSekme ? dugme : okDugme) { fontSize = Mathf.RoundToInt(22 * k) };
            if (HizliDugmeL(sekmeler[i], Sigdir(st, sekmeler[i], sg - 20 * k), GUILayout.Height(52 * k), GUILayout.Width(sg))) { marketSekme = i; marketKaydir = Vector2.zero; }
        }
        GUILayout.EndHorizontal();
        GUILayout.Space(8 * k);
        marketKaydir = GUILayout.BeginScrollView(marketKaydir, false, false, GUIStyle.none, GUI.skin.verticalScrollbar);
        var ad = new GUIStyle(yazi) { alignment = TextAnchor.MiddleLeft, fontSize = Mathf.RoundToInt(24 * k) };
        var kucuk = new GUIStyle(ad) { fontSize = Mathf.RoundToInt(18 * k), fontStyle = FontStyle.Normal };
        kucuk.normal.textColor = new Color(0.85f, 0.95f, 1f);
        var ds = new GUIStyle(dugme) { fontSize = Mathf.RoundToInt(22 * k) };
        var ys = new GUIStyle(okDugme) { fontSize = Mathf.RoundToInt(22 * k) };
        float dg = Mathf.Min(200 * k, w * 0.38f);

        if (marketSekme != 2)
        {
            var liste = marketSekme == 0 ? sapkalar : marketSekme == 1 ? paritilar : hareketler;
            string secili = marketSekme == 0 ? SeciliSapka : marketSekme == 1 ? SeciliParilti : SeciliHareket;
            foreach (var u in liste)
            {
                GUILayout.BeginHorizontal(GUILayout.Height(62 * k));
                GUILayout.Label(u.ad, Sigdir(ad, u.ad, w - dg - 30 * k), GUILayout.Height(58 * k));
                string yazi2; GUIStyle st;
                bool sahip = Sahip(u);
                if (sahip && u.id == secili) { yazi2 = "SEÇİLİ"; st = ys; GUI.enabled = false; }
                else if (sahip) { yazi2 = "SEÇ"; st = ys; }
                else if (u.fiyat < 0) { yazi2 = u.fiyat == -2 ? "SEZON ÖDÜLÜ" : "ZİRVE ÖDÜLÜ"; st = ys; GUI.enabled = false; }
                else { yazi2 = u.fiyat + " PARA"; st = ds; GUI.enabled = toplamPara >= u.fiyat; }
                if (HizliDugmeL(yazi2, Sigdir(st, yazi2, dg - 24 * k), GUILayout.Width(dg), GUILayout.Height(54 * k)))
                {
                    if (!sahip && Satinal(u.fiyat)) { PlayerPrefs.SetInt("al_" + u.id, 1); sahip = true; }
                    if (sahip)
                    {
                        PlayerPrefs.SetString(marketSekme == 0 ? "secili_sapka" : marketSekme == 1 ? "secili_parilti" : "secili_hareket", u.id);
                        PlayerPrefs.Save();
                        if (marketSekme == 0) SapkaTak();
                        else if (marketSekme == 3) { }
                        else KivilcimAt(new Vector3(px, 1.2f, pz), ParilitiMalzeme, 16, 3.5f, 0.12f, true, 0.9f);
                        Cal(sGuc, 0.4f, 1.3f);
                    }
                }
                GUI.enabled = true;
                GUILayout.EndHorizontal();
                GUILayout.Space(4 * k);
            }
            if (marketSekme == 1) GUILayout.Label("İz, topladığın paraların parıltısı ve koşarken arkanda bıraktığın izin rengidir.", kucuk);
            if (marketSekme == 3) GUILayout.Label("Seçtiğin hareketi her zıplayışta havada yaparsın. Tamamlanan her hareket kombo ve puan kazandırır.", kucuk);
        }
        else
        {
            foreach (var u in gucler)
            {
                int sv = Seviye(u.id);
                GUILayout.BeginHorizontal(GUILayout.Height(62 * k));
                GUILayout.BeginVertical();
                GUILayout.Label(u.ad, Sigdir(ad, u.ad, w - dg - 30 * k), GUILayout.Height(32 * k));
                GUILayout.Label("Seviye " + sv + "/" + MAX_SEVIYE + "   (" + GucSuresiYazi(u.id, sv) + ")", kucuk, GUILayout.Height(24 * k));
                GUILayout.EndVertical();
                if (sv >= MAX_SEVIYE)
                {
                    GUI.enabled = false;
                    HizliDugmeL("TAM", ys, GUILayout.Width(dg), GUILayout.Height(54 * k));
                }
                else
                {
                    int f = SeviyeFiyati(sv);
                    string y2 = f + " PARA";
                    GUI.enabled = toplamPara >= f;
                    if (HizliDugmeL(y2, Sigdir(ds, y2, dg - 24 * k), GUILayout.Width(dg), GUILayout.Height(54 * k)) && Satinal(f))
                    {
                        PlayerPrefs.SetInt("sv_" + u.id, sv + 1); PlayerPrefs.Save();
                    }
                }
                GUI.enabled = true;
                GUILayout.EndHorizontal();
                GUILayout.Space(6 * k);
            }
        }
        GUILayout.EndScrollView();
    }

    string GucSuresiYazi(string id, int sv)
    {
        float s = id == "miknatis" ? 8f + 2f * sv : id == "balon" ? 6f + 1.5f * sv : id == "kaykay" ? 15f + 4f * sv : id == "turbo" ? 3.5f + 0.7f * sv : 10f + 3f * sv;
        return s.ToString("0.#") + " saniye";
    }

    void GorevIcerik(float k, float w)
    {
        var ad = new GUIStyle(yazi) { fontSize = Mathf.RoundToInt(23 * k), alignment = TextAnchor.MiddleLeft };
        var kucuk = new GUIStyle(ad) { fontSize = Mathf.RoundToInt(18 * k), fontStyle = FontStyle.Normal };
        kucuk.normal.textColor = new Color(0.85f, 0.95f, 1f);
        for (int i = 0; i < gorevler.Length; i++)
        {
            var g = gorevler[i];
            if (g == null) continue;
            string m = GorevMetni(g);
            GUILayout.Label(m, Sigdir(ad, m, w), GUILayout.Height(34 * k));
            Rect c = GUILayoutUtility.GetRect(w, 30 * k);
            c.width = w * 0.62f;
            float oran = Mathf.Clamp01(g.ilerleme / (float)Mathf.Max(1, g.hedef));
            GUI.Box(c, GUIContent.none, cubuk);
            if (oran > 0.02f) GUI.Box(new Rect(c.x + 3 * k, c.y + 3 * k, Mathf.Max(24 * k, (c.width - 6 * k) * oran), c.height - 6 * k), GUIContent.none, cubukDolu);
            var cy = new GUIStyle(yazi) { fontSize = Mathf.RoundToInt(16 * k) };
            Kenarli(c, Mathf.Min(g.ilerleme, g.hedef) + " / " + g.hedef, cy, Color.white, KOYU, 1.5f * k);
            var ody = new GUIStyle(ad) { alignment = TextAnchor.MiddleRight };
            Kenarli(new Rect(c.xMax + 8 * k, c.y - 4 * k, w - c.width - 8 * k, 38 * k), "+" + g.odul + " PARA", Sigdir(ody, "+" + g.odul + " PARA", w - c.width - 12 * k), SARI, KAHVE, 2f * k);
            GUILayout.Space(14 * k);
        }
        HaftalikTurnuvaKutusu(k, w);
        GUILayout.FlexibleSpace();
        GUILayout.Label("Görev bitince parası hemen verilir, yerine yenisi gelir.", kucuk);
        if (!HediyeVar) GUILayout.Label("Bugünkü hediyeni aldın, yarın yine gel! (" + PlayerPrefs.GetInt("hediye_seri", 1) + ". gün üst üste)", kucuk);
    }

    void RekorIcerik(float k, float w)
    {
        RekorlariYukle();
        var st = new GUIStyle(yazi) { fontSize = Mathf.RoundToInt(26 * k), alignment = TextAnchor.MiddleLeft };
        var kucuk = new GUIStyle(st) { fontSize = Mathf.RoundToInt(18 * k), fontStyle = FontStyle.Normal };
        kucuk.normal.textColor = new Color(0.85f, 0.95f, 1f);
        GUILayout.Label("SONSUZ KOŞU EN İYİ 5", kucuk);
        if (rekorlar.Count == 0) GUILayout.Label("Henüz rekor yok. Sonsuz koşuda koş, adın buraya yazılsın!", kucuk);
        Color[] madalya = { new Color(1f, 0.85f, 0.2f), new Color(0.85f, 0.88f, 0.92f), new Color(0.95f, 0.6f, 0.3f), Color.white, Color.white };
        for (int i = 0; i < rekorlar.Count; i++)
        {
            var r = rekorlar[i];
            Rect s = GUILayoutUtility.GetRect(w, 46 * k);
            if (i == sonRekorSirasi) GUI.Box(s, GUIContent.none, hap);
            Kenarli(new Rect(s.x + 10 * k, s.y, 60 * k, s.height), (i + 1) + ".", st, madalya[i], KAHVE, 2f * k);
            Kenarli(new Rect(s.x + 66 * k, s.y, w * 0.45f, s.height), r.ad, Sigdir(st, r.ad, w * 0.45f), Color.white, KOYU, 2f * k);
            var sag = new GUIStyle(st) { alignment = TextAnchor.MiddleRight };
            Kenarli(new Rect(s.x, s.y, w - 10 * k, s.height), r.skor.ToString(), sag, SARI, KAHVE, 2f * k);
            GUILayout.Label(r.tarih, kucuk, GUILayout.Height(20 * k));
        }
        GUILayout.Space(10 * k);
        int toplamYildiz = 0;
        for (int i = 0; i < etaplar.Length; i++) toplamYildiz += EtapYildizi(i);
        string yz = "Etap yıldızları: " + toplamYildiz + " / " + etaplar.Length * 3;
        Rect yr = GUILayoutUtility.GetRect(w, 40 * k);
        Kenarli(yr, yz, Sigdir(st, yz, w), SARI, KAHVE, 2f * k);
    }
}
