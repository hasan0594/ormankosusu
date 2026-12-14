using UnityEngine;
using UnityEngine.Rendering;

// ORMAN KOŞUSU - 7. etap: ZİRVE (dağa tırmanış, özel ve zor etap)
//  * kayalık yamaç, iki yanda sarp kaya duvarları, ileride karlı dağlar; yukarı çıktıkça kar yağar, zemin beyazlar
//  * YUVARLANAN KAYA: önce sallanır, sonra gümbürdeyerek senin şeridinden aşağı iner -> şerit değiştir
//  * YUVARLANAN KÜTÜK: bütün yolu kaplar, sana doğru yuvarlanır -> zıpla
//  * DEVRİLEN AĞAÇ: yol kenarındaki ağaç çatırdar ve yolun üstüne devrilir -> zamanında geçemezsen altından kay
//  * zirvede bayrak; etabı bitirene ZİRVE KASKI (markette şapka) hediye
//  * etap seçiminde kilitsizdir: diğer etapları bitirmeden de oynanabilir
public partial class OrmanOyunu
{
    bool DagEtabi => Etapta && AktifEtap.dag;
    bool DagTema => aktifTema != null && aktifTema.dag;
    static bool DagTuru(Tur t) => t == Tur.YuvarlananKaya || t == Tur.YuvarlananKutuk || t == Tur.DevrilenAgac;

    const float KAYA_HIZ = 8f;      // kayanın yokuş aşağı yuvarlanma hızı (m/sn)
    const float KUTUK_HIZ = 5f;     // kütüğün yuvarlanma hızı
    const float KAYA_R = 0.78f;     // yuvarlanan kayanın yarıçapı
    const float KUTUK_R = 0.36f;
    const float AGAC_Y = 1.5f;      // devrilen ağacın yolun üstünde durduğu yükseklik

    Material mDagKaya, mDagKayaKoyu, mDagKar, mBayrak, mKask, mLamba, mBayrakDirek;
    Transform dagArka;
    AudioClip sGumbur, sCatirti;
    bool dagUyariKaya, dagUyariKutuk, dagUyariAgac;
    bool dagHazir;

    void DagHazirla()
    {
        if (dagHazir) return;
        dagHazir = true;
        mDagKaya = Mat(null, R(0.50f, 0.48f, 0.45f), 0.12f);
        mDagKaya.mainTexture = mYol != null ? mYol.mainTexture : null;
        mDagKaya.mainTextureScale = new Vector2(0.6f, 0.6f);
        mDagKayaKoyu = Mat(null, R(0.34f, 0.32f, 0.30f), 0.1f);
        mDagKayaKoyu.mainTexture = mDagKaya.mainTexture;
        mDagKar = Parla(Mat(null, R(0.95f, 0.97f, 1f), 0.4f), R(0.12f, 0.13f, 0.15f));
        mBayrak = Mat(null, R(0.92f, 0.12f, 0.1f), 0.2f);
        mBayrakDirek = Mat(null, R(0.85f, 0.85f, 0.88f), 0.7f);
        mKask = Mat(null, R(1f, 0.5f, 0.08f), 0.7f);
        mLamba = Parla(Mat(null, R(1f, 0.98f, 0.8f), 0.9f), new Color(2.5f, 2.4f, 1.8f));
        sGumbur = Klip("Gumbur", GumburSesi());
        sCatirti = Klip("Catirti", CatirtiSesi());
    }

    // ================================================================ sıralar
    // true dönerse bu sıra dağa özel engellerle kuruldu
    bool DagSirasi(float z)
    {
        if (z < 90f) return false;
        float oran = Mathf.Clamp01(z / AktifEtap.uzunluk);
        float r = Random.value;
        if (r < 0.2f) { KayaSirasi(z, oran); return true; }
        if (r < 0.34f) { KutukSirasi(z); return true; }
        if (r < 0.48f) { AgacSirasi(z); return true; }
        return false;
    }

    // Yuvarlanan engel önceki sıraların içinden geçmesin: yolundaki sabit engelleri kaldırır (bunlar hâlâ çok uzakta)
    void DagYolTemizle(float z0, float z1, float seritX, bool tumYol)
    {
        for (int i = nesneler.Count - 1; i >= 0; i--)
        {
            var n = nesneler[i];
            if (n.z < z0 || n.z > z1 || n.z < pz + 40f) continue;
            bool engel = n.tur == Tur.Kutuk || n.tur == Tur.Dal || n.tur == Tur.Kaya || n.tur == Tur.Kozalak || DagTuru(n.tur);
            if (!engel) continue;
            if (!tumYol && Mathf.Abs(n.x - seritX) > 0.9f) continue;
            Destroy(n.go); nesneler.RemoveAt(i);
        }
    }

    void KayaSirasi(float z, float oran)
    {
        int s = Random.Range(-1, 2);
        DagYolTemizle(z - 22f, z - 0.1f, s * SERIT, false);
        NesneYap(Tur.YuvarlananKaya, s * SERIT, z);
        int ikinci = 99;
        if (oran > 0.35f && Random.value < 0.45f)   // yukarılarda bazen iki kaya birden
        {
            ikinci = s == 0 ? (Random.value < 0.5f ? -1 : 1) : (Random.value < 0.6f ? 0 : -s);
            DagYolTemizle(z - 22f, z + 6f, ikinci * SERIT, false);
            NesneYap(Tur.YuvarlananKaya, ikinci * SERIT, z + 6f);
        }
        for (int b = -1; b <= 1; b++)
        {
            if (b == s || b == ikinci) continue;
            for (int k = 0; k < 5; k++) NesneYap(ToplanacakTur(), b * SERIT, z - 14f + k * 2.4f);
            break;
        }
    }

    void KutukSirasi(float z)
    {
        DagYolTemizle(z - 14f, z + 4f, 0f, true);
        NesneYap(Tur.YuvarlananKutuk, 0f, z);
        int s = Random.Range(-1, 2);
        for (int k = 0; k < 4; k++) NesneYap(ToplanacakTur(), s * SERIT, z - 20f + k * 2.4f);
    }

    void AgacSirasi(float z)
    {
        DagYolTemizle(z - 3f, z + 3f, 0f, true);
        NesneYap(Tur.DevrilenAgac, 0f, z);
        int s = Random.Range(-1, 2);
        for (int k = 0; k < 4; k++) NesneYap(ToplanacakTur(), s * SERIT, z + 3f + k * 2.4f);
    }

    // ================================================================ engellerin görünüşü (NesneYap çağırır)
    void DagNesnesiYap(Nesne n)
    {
        DagHazirla();
        var t = n.go.transform;
        n.govde = new GameObject("Govde").transform;
        n.govde.SetParent(t, false);
        switch (n.tur)
        {
            case Tur.YuvarlananKaya:
            {
                // dönme merkezi kayanın ortasında olsun
                n.govde.localPosition = new Vector3(0, KAYA_R, 0);
                bool model = false;
                if (ayar.kayalar.Count > 0)
                {
                    var k = Instantiate(Rastgele(ayar.kayalar), n.govde);
                    PembeleriTemizle(k);
                    k.transform.localPosition = Vector3.zero;
                    k.transform.localRotation = Random.rotation;
                    Bounds b = Sinir(k);
                    float buyuk = Mathf.Max(b.size.x, b.size.y, b.size.z, 0.01f);
                    k.transform.localScale *= KAYA_R * 2.1f / buyuk;
                    b = Sinir(k);
                    k.transform.position += n.govde.position - b.center;   // ortası dönme merkezine gelsin
                    model = true;
                }
                if (!model)
                {
                    Parca(PrimitiveType.Sphere, n.govde, Vector3.zero, new Vector3(1.6f, 1.5f, 1.55f), mDagKaya, Random.insideUnitSphere * 40f);
                    Parca(PrimitiveType.Sphere, n.govde, new Vector3(0.35f, 0.3f, 0.2f), new Vector3(0.9f, 0.8f, 0.9f), mDagKayaKoyu);
                    Parca(PrimitiveType.Sphere, n.govde, new Vector3(-0.3f, -0.2f, -0.3f), new Vector3(0.8f, 0.9f, 0.7f), mDagKaya);
                }
                n.golge = Golgesiz(Parca(PrimitiveType.Cylinder, t, new Vector3(0, 0.012f, 0), new Vector3(1.5f, 0.005f, 1.5f), mGolge)).transform;
                break;
            }
            case Tur.YuvarlananKutuk:
            {
                n.govde.localPosition = new Vector3(0, KUTUK_R, 0);
                float uzun = YOL_GENISLIK + 1.2f;
                Parca(PrimitiveType.Cylinder, n.govde, Vector3.zero, new Vector3(KUTUK_R * 2f, uzun / 2f, KUTUK_R * 2f), mKabuk, new Vector3(0, 0, 90));
                var uc = mHalka != null ? mHalka : mSapka;
                for (int yan = -1; yan <= 1; yan += 2)
                    Golgesiz(Parca(PrimitiveType.Cylinder, n.govde, new Vector3(yan * (uzun / 2f + 0.005f), 0, 0), new Vector3(KUTUK_R * 1.85f, 0.01f, KUTUK_R * 1.85f), uc, new Vector3(0, 0, 90)));
                // kırık dal parçaları: dönerken yuvarlandığı belli olsun
                for (int i = 0; i < 4; i++)
                {
                    float a = i * 90f + Random.Range(-20f, 20f);
                    var yon = Quaternion.Euler(a, 0, 0) * Vector3.up;
                    Parca(PrimitiveType.Cylinder, n.govde, new Vector3(Random.Range(-2f, 2f), 0, 0) + yon * (KUTUK_R + 0.08f), new Vector3(0.09f, 0.12f, 0.09f), mKabuk, new Vector3(a, 0, 0));
                }
                break;
            }
            default:   // devrilen ağaç
            {
                int yan = Random.value < 0.5f ? -1 : 1;
                n.hiz2 = Random.Range(0.75f, 1.45f);           // ne kadar önceden devrilmeye başlasın (saniye)
                n.y = 0f; n.ky = 0f; n.ucT = 0f;
                float x0 = yan * (YOL_GENISLIK / 2f + 1.1f);
                // kütük ve dönme noktası
                Parca(PrimitiveType.Cylinder, t, new Vector3(x0, AGAC_Y / 2f, 0), new Vector3(0.62f, AGAC_Y / 2f, 0.62f), mKabuk);
                n.govde.localPosition = new Vector3(x0, AGAC_Y, 0);
                n.govde.localRotation = Quaternion.identity;
                Parca(PrimitiveType.Cylinder, n.govde, new Vector3(0, 4.5f, 0), new Vector3(0.52f, 4.5f, 0.52f), mKabuk);
                // tepe: koyu yeşil koniler (yolun dışına düşer)
                for (int i = 0; i < 5; i++)
                {
                    var k = new GameObject("Dal");
                    k.transform.SetParent(n.govde, false);
                    float r = 1.5f - i * 0.25f;
                    k.transform.localPosition = new Vector3(0, 5.6f + i * 0.9f, 0);
                    k.transform.localScale = new Vector3(r, 1.5f, r);
                    k.AddComponent<MeshFilter>().sharedMesh = Koni();
                    k.AddComponent<MeshRenderer>().sharedMaterial = mYaprak;
                }
                // karşı tarafta ağacın üstüne düşeceği kaya: devrilince yolun 1,5 m üstünde durur
                Parca(PrimitiveType.Sphere, t, new Vector3(-yan * (YOL_GENISLIK / 2f + 1.6f), 0.2f, 0), new Vector3(1.9f, AGAC_Y * 2f - 0.1f, 1.7f), mDagKaya);
                n.parcalar = new Transform[] { null };
                n.x = 0f;
                n.basladi = false;
                n.go.name = yan > 0 ? "DevrilenAgac_Sag" : "DevrilenAgac_Sol";
                n.ucBas = new Vector3(yan, 0, 0);   // hangi yana devrileceği
                break;
            }
        }
    }

    // ================================================================ her karede (OyunuIlerlet çağırır)
    void DagIlerlet(Nesne n, float dt)
    {
        float yaklasma = hiz * TurboCarpani;
        switch (n.tur)
        {
            case Tur.YuvarlananKaya:
            {
                if (!n.basladi)
                {
                    float kalan = n.z - pz;
                    float esik = (yaklasma + KAYA_HIZ) * 2.1f;
                    // son anlarda sallanır ve tozlanır: "geliyor!"
                    if (kalan < esik + yaklasma * 1.2f)
                        n.govde.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 22f) * 4f, 0, Mathf.Sin(Time.time * 17f) * 3f);
                    if (kalan < esik)
                    {
                        n.basladi = true;
                        Cal(sGumbur, 0.75f, Random.Range(0.9f, 1.1f));
                        sarsinti = Mathf.Max(sarsinti, 0.12f);
                        KivilcimAt(n.go.transform.position + Vector3.up * 0.3f, mToz, 14, 3f, 0.3f, false, 0.8f);
                        if (!dagUyariKaya) { dagUyariKaya = true; Duyur("KAYA YUVARLANIYOR! ŞERİT DEĞİŞTİR!", new Color(1f, 0.7f, 0.4f)); }
                    }
                }
                else
                {
                    n.z -= KAYA_HIZ * dt;
                    n.govde.Rotate(-KAYA_HIZ / KAYA_R * Mathf.Rad2Deg * dt, 0, 0, Space.World);
                    float zip = Mathf.Abs(Mathf.Sin(n.z * 0.9f)) * 0.12f;    // tümseklerde hafif sekme
                    n.govde.localPosition = new Vector3(0, KAYA_R + zip, 0);
                    if (Random.value < dt * 10f) KivilcimAt(new Vector3(n.x, 0.1f, n.z + KAYA_R * 0.6f), mToz, 2, 1.5f, 0.25f, false, 0.6f);
                    if (n.z - pz < 25f) sarsinti = Mathf.Max(sarsinti, 0.04f);
                }
                n.go.transform.position = new Vector3(n.x, 0, n.z);
                break;
            }
            case Tur.YuvarlananKutuk:
            {
                if (!n.basladi && n.z - pz < (yaklasma + KUTUK_HIZ) * 1.7f)
                {
                    n.basladi = true;
                    Cal(sGumbur, 0.5f, 1.5f);
                    if (!dagUyariKutuk) { dagUyariKutuk = true; Duyur("KÜTÜK GELİYOR! ZIPLA!", new Color(1f, 0.75f, 0.45f)); }
                }
                if (n.basladi)
                {
                    n.z -= KUTUK_HIZ * dt;
                    n.govde.Rotate(-KUTUK_HIZ / KUTUK_R * Mathf.Rad2Deg * dt, 0, 0, Space.World);
                    if (Random.value < dt * 6f) KivilcimAt(new Vector3(Random.Range(-2f, 2f), 0.1f, n.z), mToz, 2, 1.2f, 0.22f, false, 0.5f);
                }
                n.go.transform.position = new Vector3(0, 0, n.z);
                break;
            }
            default:   // devrilen ağaç
            {
                float yan = n.ucBas.x;
                float kalan = n.z - pz;
                float esik = yaklasma * n.hiz2;
                if (!n.basladi)
                {
                    if (kalan < esik + yaklasma * 0.7f)
                    {
                        // çatırdar, titrer
                        if (n.parcalar[0] == null) { n.parcalar[0] = n.govde; Cal(sCatirti, 0.7f, Random.Range(0.9f, 1.1f)); }
                        n.govde.localRotation = Quaternion.Euler(0, 0, yan * (3f + Mathf.Sin(Time.time * 30f) * 2f));
                    }
                    if (kalan < esik)
                    {
                        n.basladi = true;
                        if (!dagUyariAgac) { dagUyariAgac = true; Duyur("AĞAÇ DEVRİLİYOR! ALTINDAN KAY!", new Color(0.7f, 1f, 0.5f)); }
                    }
                }
                else if (n.ky < 1f)
                {
                    n.ucT += dt;
                    float f = Mathf.Clamp01(n.ucT / 0.9f);
                    n.ky = f * f;                                     // gittikçe hızlanarak devrilir
                    n.govde.localRotation = Quaternion.Euler(0, 0, yan * (3f + 87f * n.ky));
                    if (n.ky >= 1f)
                    {
                        Cal(sCarp, 0.7f, 0.7f);
                        sarsinti = Mathf.Max(sarsinti, 0.2f);
                        KivilcimAt(new Vector3(0, AGAC_Y, n.z), mToz, 18, 3.5f, 0.3f, true, 0.8f);
                        KivilcimAt(new Vector3(-yan * 3f, AGAC_Y + 0.5f, n.z), mYaprak, 12, 3f, 0.15f, true, 0.8f);
                    }
                }
                break;
            }
        }
    }

    // Çarpma kontrolü (OyunuIlerlet çağırır)
    bool DagCarpti(Nesne n, float dz, float dx)
    {
        switch (n.tur)
        {
            case Tur.YuvarlananKaya: return dz < 1.0f && dx < 0.95f && py < KAYA_R * 2f + 0.1f;
            case Tur.YuvarlananKutuk: return dz < 0.65f && py < KUTUK_R * 2f + 0.05f;
            default: return n.ky >= 0.72f && dz < 0.6f && kayma <= 0f;      // ağaç yola inmişse kaymadan geçilmez
        }
    }

    static string DagCarpmaYazisi(Tur t) =>
        t == Tur.YuvarlananKaya ? "KAYA ÇARPTI!" : t == Tur.YuvarlananKutuk ? "KÜTÜĞE TAKILDIN!" : "AĞACA ÇARPTIN!";

    // ================================================================ manzara
    // Yol parçasına kaya duvarları ve döküntü taşları ekler (ParcaYap çağırır)
    void DagParcasi(Transform p)
    {
        DagHazirla();
        for (int yan = -1; yan <= 1; yan += 2)
        {
            // sarp kaya duvarları
            for (int i = 0; i < 3; i++)
            {
                var yer = new Vector3(yan * Random.Range(10f, 17f), 0, i * 7f + Random.Range(0f, 5f));
                float boy = Random.Range(6f, 15f);
                if (ayar.kayalar.Count > 0)
                {
                    var k = Instantiate(Rastgele(ayar.kayalar), p); PembeleriTemizle(k);
                    k.transform.localPosition = yer;
                    k.transform.localRotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
                    Boyutla(k, boy, 0f);
                    // paket kayaları çok geniş olabilir: yola ve kameraya taşmasın, iç kenarı yoldan en az 4 m uzakta dursun
                    Bounds sb = Sinir(k);
                    if (sb.size.x > 12f) { k.transform.localScale *= 12f / sb.size.x; Boyutla(k, Mathf.Min(boy, Sinir(k).size.y), 0f); sb = Sinir(k); }
                    float icKenar = yan > 0 ? sb.min.x : -sb.max.x;
                    float enAz = YOL_GENISLIK / 2f + 4f;
                    if (icKenar < enAz) k.transform.position += Vector3.right * yan * (enAz - icKenar);
                }
                else
                    Parca(PrimitiveType.Cube, p, yer + Vector3.up * boy * 0.45f, new Vector3(Random.Range(5f, 9f), boy, Random.Range(6f, 9f)),
                        Random.value < 0.5f ? mDagKaya : mDagKayaKoyu, new Vector3(Random.Range(-8f, 8f), Random.Range(0f, 90f), yan * Random.Range(4f, 14f)));
                if (Random.value < 0.35f)   // duvarın tepesinde kar
                    Golgesiz(Parca(PrimitiveType.Sphere, p, yer + Vector3.up * boy * 0.95f, new Vector3(4f, 0.8f, 4f), mDagKar));
            }
            // yol kenarında döküntü taşlar
            for (int i = 0; i < 6; i++)
            {
                float r = Random.Range(0.18f, 0.5f);
                Parca(PrimitiveType.Sphere, p, new Vector3(yan * Random.Range(YOL_GENISLIK / 2f + 0.4f, 6.5f), r * 0.25f, Random.Range(0f, PARCA_BOY)),
                    new Vector3(r * 1.4f, r * 0.8f, r * 1.2f), Random.value < 0.5f ? mDagKaya : mDagKayaKoyu, new Vector3(0, Random.Range(0f, 180f), 0));
            }
        }
    }

    // İleride karlı dağ sırası (sisin içinde silüet gibi görünür)
    void DagArkaKur()
    {
        DagHazirla();
        dagArka = new GameObject("DagArkaPlan").transform;
        var tepeler = new[]
        {
            new Vector4(0f, 225f, 85f, 105f),     // x, z, yarıçap, yükseklik: ortadaki zirve, yol ona çıkar
            new Vector4(-95f, 205f, 70f, 80f),
            new Vector4(90f, 210f, 75f, 88f),
            new Vector4(-45f, 240f, 60f, 70f),
            new Vector4(55f, 245f, 55f, 64f),
        };
        foreach (var d in tepeler)
        {
            var g = new GameObject("Tepe");
            g.transform.SetParent(dagArka, false);
            g.transform.localPosition = new Vector3(d.x, -2f, d.y);
            g.transform.localScale = new Vector3(d.z, d.w, d.z * 0.8f);
            g.transform.localRotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
            g.AddComponent<MeshFilter>().sharedMesh = Koni();
            var mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = mDagKayaKoyu; mr.shadowCastingMode = ShadowCastingMode.Off;
            // karlı tepe
            var c = new GameObject("Kar");
            c.transform.SetParent(dagArka, false);
            float o = 0.34f;
            c.transform.localPosition = new Vector3(d.x, -2f + d.w * (1f - o) + 0.5f, d.y);
            c.transform.localScale = new Vector3(d.z * o * 1.04f, d.w * o, d.z * 0.8f * o * 1.04f);
            c.transform.localRotation = g.transform.localRotation;
            c.AddComponent<MeshFilter>().sharedMesh = Koni();
            var cr = c.AddComponent<MeshRenderer>(); cr.sharedMaterial = mDagKar; cr.shadowCastingMode = ShadowCastingMode.Off;
        }
        dagArka.gameObject.SetActive(false);
    }

    // Zirve bayrağı (BitisKapisiYap çağırır)
    void ZirveBayragi(Transform kok)
    {
        DagHazirla();
        float x = YOL_GENISLIK / 2f + 2.2f;
        Golgesiz(Parca(PrimitiveType.Sphere, kok, new Vector3(x, 0f, 2f), new Vector3(3.2f, 1.2f, 3.2f), mDagKar));
        Parca(PrimitiveType.Cylinder, kok, new Vector3(x, 3.2f, 2f), new Vector3(0.12f, 3.2f, 0.12f), mBayrakDirek);
        Parca(PrimitiveType.Sphere, kok, new Vector3(x, 6.45f, 2f), Vector3.one * 0.25f, mAltin != null ? mAltin : mBayrakDirek);
        var b = new GameObject("Bayrak").transform;
        b.SetParent(kok, false);
        b.localPosition = new Vector3(x - 0.06f, 5.6f, 2f);
        Parca(PrimitiveType.Cube, b, new Vector3(-1.1f, 0, 0), new Vector3(2.2f, 1.3f, 0.04f), mBayrak);
        zirveBayrak = b;
    }
    Transform zirveBayrak;

    // ================================================================ her kare, genel (EklerIlerlet çağırır)
    void DagGenel(float dt)
    {
        bool tema = DagTema;
        if (tema && dagArka == null) DagArkaKur();
        if (dagArka != null)
        {
            if (dagArka.gameObject.activeSelf != tema) dagArka.gameObject.SetActive(tema);
            if (tema) dagArka.position = new Vector3(0, 0, pz);
        }
        if (zirveBayrak != null) zirveBayrak.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * 5f) * 12f, Mathf.Sin(Time.time * 3.3f) * 3f);
        if (!tema) return;
        // yukarı çıktıkça kar yağar, zemin beyazlar
        bool kosuda = durum == Durum.Oyun || durum == Durum.Duraklat || durum == Durum.Bitti || durum == Durum.EtapBitti;
        float oran = DagEtabi && kosuda ? Mathf.Clamp01(mesafe / AktifEtap.uzunluk) : 0f;
        aktifTema.kar = oran > 0.55f;
        if (Canli && mCimen != null)
        {
            float beyaz = Mathf.Clamp01((oran - 0.45f) / 0.5f) * 0.75f;
            mCimen.color = Color.Lerp(aktifTema.cimen, R(0.93f, 0.95f, 1f), beyaz);
            mYol.color = Color.Lerp(aktifTema.yol, R(0.9f, 0.92f, 0.97f), beyaz * 0.5f);
        }
    }

    void DagSifirla()
    {
        dagUyariKaya = dagUyariKutuk = dagUyariAgac = false;
        zirveBayrak = null;
    }

    // Etap bitince: zirve kaskı hediye
    void DagEtapBitti()
    {
        if (!DagEtabi) return;
        if (PlayerPrefs.GetInt("al_sapka_kask", 0) == 1) { Duyur("ZİRVEYE ULAŞTIN!", SARI); return; }
        PlayerPrefs.SetInt("al_sapka_kask", 1);
        PlayerPrefs.Save();
        Duyur("ZİRVE KASKI KAZANDIN! MARKETTEN SEÇEBİLİRSİN", SARI);
    }

    // Tırmanış kaskı: turuncu kask, kayış ve kafa lambası
    void KaskYap()
    {
        DagHazirla();
        Parca(PrimitiveType.Sphere, sapka, new Vector3(0, 0.0f, 0), new Vector3(0.33f, 0.24f, 0.36f), mKask);
        Golgesiz(Parca(PrimitiveType.Cylinder, sapka, new Vector3(0, -0.06f, 0), new Vector3(0.345f, 0.02f, 0.375f), mTeker != null ? mTeker : mKask));
        Parca(PrimitiveType.Cylinder, sapka, new Vector3(0, -0.02f, 0.18f), new Vector3(0.08f, 0.03f, 0.08f), mTeker != null ? mTeker : mKask, new Vector3(90, 0, 0));
        Golgesiz(Parca(PrimitiveType.Cylinder, sapka, new Vector3(0, -0.02f, 0.21f), new Vector3(0.06f, 0.01f, 0.06f), mLamba, new Vector3(90, 0, 0)));
    }

    // ================================================================ sesler
    // Kaya gümbürtüsü: alçak, titreşen uğultu ve araya karışan çakıl tıkırtıları
    float[] GumburSesi()
    {
        int n = (int)(SR * 1.8f); var v = new float[n]; float lp = 0, lp2 = 0, faz = 0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR, f = i / (float)n;
            lp += 0.03f * (Gurul() - lp);
            lp2 += 0.2f * (Gurul() - lp2);
            faz += 2 * Mathf.PI * (42f + 12f * Mathf.Sin(t * 5f)) / SR;
            float zarf = Mathf.Min(1f, t * 5f) * (1f - f) * (1f - f);
            float cakil = sr.NextDouble() < 0.003 ? Gurul() * 2f : 0f;
            v[i] = (lp * 7f + Mathf.Sin(faz) * 0.6f) * zarf + (cakil + lp2 * 0.15f) * zarf * 0.5f;
        }
        return Normalle(v, 0.85f);
    }

    // Ağaç çatırtısı: sıklaşan çıtırtılar, sonunda kırılma
    float[] CatirtiSesi()
    {
        int n = (int)(SR * 1.0f); var v = new float[n];
        float zaman = 0f;
        while (zaman < 0.8f)
        {
            float frek = Random.Range(220f, 620f);
            int bas = (int)(zaman * SR), uz = (int)(0.03f * SR);
            for (int i = 0; i < uz && bas + i < n; i++)
            {
                float t = i / (float)SR;
                v[bas + i] += (Mathf.Sin(2 * Mathf.PI * frek * t) * 0.7f + Gurul() * 0.3f) * Mathf.Exp(-t * 120f) * (0.4f + zaman);
            }
            zaman += Mathf.Lerp(0.12f, 0.025f, zaman / 0.8f) * Random.Range(0.6f, 1.4f);
        }
        int kb = (int)(0.8f * SR); float lp = 0;
        for (int i = kb; i < n; i++)   // kırılma
        {
            float t = (i - kb) / (float)SR;
            lp += 0.5f * (Gurul() - lp);
            v[i] += (lp * 1.5f + Mathf.Sin(2 * Mathf.PI * 90f * t) * 0.8f) * Mathf.Exp(-t * 18f);
        }
        return Normalle(v, 0.8f);
    }

    static float[] Normalle(float[] v, float tepe)
    {
        float m = 0.0001f;
        for (int i = 0; i < v.Length; i++) m = Mathf.Max(m, Mathf.Abs(v[i]));
        for (int i = 0; i < v.Length; i++) v[i] = v[i] / m * tepe;
        return v;
    }
}
