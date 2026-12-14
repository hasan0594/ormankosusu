using UnityEngine;
using UnityEngine.Rendering;

// ORMAN KOŞUSU - 8. etap: COŞKUN NEHİR (rafting, özel etap)
//  * yol yerine akan nehir; karakter salın üstünde, dalgalarla sallanır
//  * nehirde kayalar (şerit değiştir), yüzen kütükler (zıpla), alçak dallar (eğil = kay)
//  * GİRDAP: suyun üstünde dönen girdap; şerit değiştir ya da üstünden zıpla
//  * ŞELALE: sal kendiliğinden havaya uçar, havadaki altınları topla, suya şapır şupur iner
//  * Ali Baba da kendi salıyla kovalar, Medine de salla gelir
//  * etap seçiminde kilitsizdir
public partial class OrmanOyunu
{
    bool NehirEtabi => Etapta && AktifEtap.nehir;
    bool NehirTema => aktifTema != null && aktifTema.nehir;

    Material mNehir, mNehirKoyu, mSalTahta, mSalIp, mGirdap, mGirdapKoyu, mSelaleSu;
    Transform salOyuncu, salAli, salMedine;
    AudioSource nehirKaynak;
    AudioClip sSapir;
    bool nehirHazir, girdapUyari, selaleUcuyor;
    float sonSelaleZ = -999f;

    void NehirHazirla()
    {
        if (nehirHazir) return;
        nehirHazir = true;
        // akıntı çizgili su dokusu (kendini tekrar eden)
        const int n = 128;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
        var px2 = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = x / (float)n, v = y / (float)n;
                float dalga = Mathf.Sin((v * 6f + Mathf.Sin(u * Mathf.PI * 4f) * 0.25f) * Mathf.PI * 2f) * 0.5f + 0.5f;
                float ince = Mathf.Sin((v * 17f + u * 3f) * Mathf.PI * 2f) * 0.5f + 0.5f;
                float k = Mathf.Pow(dalga, 6f) * 0.55f + Mathf.Pow(ince, 12f) * 0.35f;
                px2[y * n + x] = Color.Lerp(new Color(0.78f, 0.88f, 0.95f), Color.white, k);
            }
        tex.SetPixels(px2); tex.Apply();
        mNehir = Mat(null, new Color(0.25f, 0.58f, 0.78f), 0.92f);
        mNehir.mainTexture = tex;
        mNehir.mainTextureScale = new Vector2(1.2f, 4f);
        mNehirKoyu = Mat(null, new Color(0.12f, 0.34f, 0.5f), 0.9f);
        mSalTahta = Mat(null, new Color(0.62f, 0.42f, 0.24f), 0.15f);
        if (mKabuk != null && mKabuk.mainTexture != null) { mSalTahta.mainTexture = mKabuk.mainTexture; mSalTahta.mainTextureScale = new Vector2(1f, 2f); }
        mSalIp = Mat(null, new Color(0.9f, 0.82f, 0.6f), 0.1f);
        mGirdap = Mat(null, new Color(0.85f, 0.95f, 1f), 0.8f);
        mGirdapKoyu = Mat(null, new Color(0.05f, 0.18f, 0.32f), 0.9f);
        mSelaleSu = Parla(Mat(null, new Color(0.8f, 0.92f, 1f), 0.9f), new Color(0.15f, 0.2f, 0.25f));
        sSapir = Klip("Sapir", Hisirti(0.6f, 0.7f, 0.04f, 0.9f));
        if (kam != null)
        {
            nehirKaynak = kam.gameObject.AddComponent<AudioSource>();
            nehirKaynak.clip = Klip("Nehir", YagmurSesi());
            nehirKaynak.loop = true; nehirKaynak.playOnAwake = false; nehirKaynak.volume = 0f;
        }
    }

    Material NehirMalzeme() { NehirHazirla(); return mNehir; }

    // ================================================================ sal
    Transform SalYap(Transform ebeveyn, float genis, bool kurek)
    {
        NehirHazirla();
        var s = new GameObject("Sal").transform;
        s.SetParent(ebeveyn, false);
        s.localPosition = new Vector3(0, -0.06f, 0);
        int adet = 5;
        float r = genis / adet;
        for (int i = 0; i < adet; i++)
            Parca(PrimitiveType.Cylinder, s, new Vector3(-genis / 2f + r * (i + 0.5f), 0, 0), new Vector3(r * 0.95f, 0.95f, r * 0.95f), mSalTahta, new Vector3(90, 0, 0));
        for (int j = -1; j <= 1; j += 2)
            Golgesiz(Parca(PrimitiveType.Cube, s, new Vector3(0, r * 0.5f, j * 0.6f), new Vector3(genis + 0.04f, 0.05f, 0.08f), mSalIp));
        if (kurek)
        {
            Parca(PrimitiveType.Cylinder, s, new Vector3(genis * 0.42f, r * 0.6f, 0.1f), new Vector3(0.05f, 0.7f, 0.05f), mSalTahta, new Vector3(90, 12, 0));
            Parca(PrimitiveType.Cube, s, new Vector3(genis * 0.46f, r * 0.6f, 0.85f), new Vector3(0.18f, 0.03f, 0.35f), mSalTahta, new Vector3(0, 12, 0));
        }
        s.gameObject.SetActive(false);
        return s;
    }

    // ================================================================ yol parçası: su, çamurlu kıyı, taşlar, sazlar (ParcaYap çağırır)
    void NehirParcasi(Transform p)
    {
        NehirHazirla();
        for (int yan = -1; yan <= 1; yan += 2)
        {
            Parca(PrimitiveType.Cube, p, new Vector3(yan * (YOL_GENISLIK / 2f + 0.35f), -0.03f, PARCA_BOY / 2f), new Vector3(0.7f, 0.1f, PARCA_BOY), mCamur);
            for (int i = 0; i < 7; i++)   // kıyı taşları
            {
                float r = Random.Range(0.2f, 0.55f);
                Parca(PrimitiveType.Sphere, p, new Vector3(yan * Random.Range(YOL_GENISLIK / 2f + 0.1f, YOL_GENISLIK / 2f + 1.2f), r * 0.2f, Random.Range(0f, PARCA_BOY)),
                    new Vector3(r * 1.4f, r * 0.7f, r * 1.2f), mKaya);
            }
            for (int i = 0; i < 6; i++)   // sazlar
            {
                var yer = new Vector3(yan * Random.Range(YOL_GENISLIK / 2f + 0.6f, YOL_GENISLIK / 2f + 2f), 0, Random.Range(0f, PARCA_BOY));
                for (int k = 0; k < 4; k++)
                {
                    float b = Random.Range(0.5f, 1.1f);
                    Golgesiz(Parca(PrimitiveType.Cylinder, p, yer + new Vector3(Random.Range(-0.2f, 0.2f), b / 2f, Random.Range(-0.2f, 0.2f)), new Vector3(0.03f, b / 2f, 0.03f),
                        mCali != null ? mCali : mYaprak, new Vector3(Random.Range(-10f, 10f), 0, Random.Range(-10f, 10f))));
                }
            }
        }
        for (int i = 0; i < 4; i++)   // suyun üstünde köpük lekeleri
            Golgesiz(Parca(PrimitiveType.Cube, p, new Vector3(Random.Range(-YOL_GENISLIK / 2f + 0.3f, YOL_GENISLIK / 2f - 0.3f), 0.004f, Random.Range(0f, PARCA_BOY)),
                new Vector3(Random.Range(0.3f, 0.9f), 0.01f, Random.Range(0.08f, 0.2f)), mKopuk));
    }

    // ================================================================ sıralar
    bool NehirSirasi(float z)
    {
        if (z < 80f) return false;
        float r = Random.value;
        if (r < 0.1f && z - sonSelaleZ > 260f && z < AktifEtap.uzunluk - 120f) { SelaleSirasi(z); return true; }
        if (r < 0.28f) { GirdapSirasi(z); return true; }
        return false;
    }

    void GirdapSirasi(float z)
    {
        var seritler = new System.Collections.Generic.List<int> { -1, 0, 1 };
        int a = seritler[Random.Range(0, 3)]; seritler.Remove(a);
        NesneYap(Tur.Girdap, a * SERIT, z);
        if (Random.value < 0.45f) { int b = seritler[Random.Range(0, 2)]; seritler.Remove(b); NesneYap(Tur.Girdap, b * SERIT, z + 3f); }
        int bos = seritler[0];
        for (int k = 0; k < 5; k++) NesneYap(ToplanacakTur(), bos * SERIT, z - 2f + k * 2.4f);
    }

    float NehirHiziZ(float z) => Mathf.Lerp(AktifEtap.hizBas, AktifEtap.hizSon, Mathf.Clamp01(z / AktifEtap.uzunluk));

    void SelaleSirasi(float z)
    {
        sonSelaleZ = z;
        NesneYap(Tur.Selale, 0f, z);
        // havada toplanacak altınlar: salın uçuş yayının üstüne
        float v = NehirHiziZ(z);
        for (int s = -1; s <= 1; s++)
            for (int i = 1; i <= 5; i++)
            {
                float t = i * 0.15f;
                var e = NesneYap(i == 3 && s == 0 ? Tur.Elma : Tur.Para, s * SERIT, z + v * t);
                e.y = 15f * t - 15f * t * t + 0.9f;
            }
        sonrakiSira += v * 1.25f;   // iniş yerine engel çıkmasın
    }

    // ================================================================ görünüş (NesneYap çağırır)
    void NehirNesnesiYap(Nesne n)
    {
        NehirHazirla();
        var t = n.go.transform;
        if (n.tur == Tur.Girdap)
        {
            n.govde = new GameObject("Girdap").transform;
            n.govde.SetParent(t, false);
            Golgesiz(Parca(PrimitiveType.Cylinder, n.govde, new Vector3(0, 0.006f, 0), new Vector3(1.7f, 0.006f, 1.7f), mNehirKoyu));
            Golgesiz(Parca(PrimitiveType.Cylinder, n.govde, new Vector3(0, 0.01f, 0), new Vector3(0.45f, 0.006f, 0.45f), mGirdapKoyu));
            // sarmal köpük kolları
            for (int kol = 0; kol < 3; kol++)
                for (int i = 0; i < 9; i++)
                {
                    float f = i / 8f;
                    float a = kol * 2.094f + f * 4.2f;
                    float r = Mathf.Lerp(0.25f, 0.85f, f);
                    Golgesiz(Parca(PrimitiveType.Cube, n.govde, new Vector3(Mathf.Cos(a) * r, 0.014f, Mathf.Sin(a) * r), new Vector3(0.22f, 0.01f, 0.06f + f * 0.05f), mGirdap,
                        new Vector3(0, -a * Mathf.Rad2Deg + 90f, 0)));
                }
            return;
        }
        // şelale: nehrin iki yanında kayalıklardan dökülen sular, ortada köpüren beyaz su ve kaya sırtı
        for (int yan = -1; yan <= 1; yan += 2)
        {
            Parca(PrimitiveType.Cube, t, new Vector3(yan * (YOL_GENISLIK / 2f + 3f), 4f, 1f), new Vector3(4f, 8f, 4f), mKaya, new Vector3(0, yan * 8f, yan * 4f));
            Golgesiz(Parca(PrimitiveType.Cube, t, new Vector3(yan * (YOL_GENISLIK / 2f + 1.05f), 3.6f, 0.2f), new Vector3(0.5f, 7.2f, 1.6f), mSelaleSu));
            for (int i = 0; i < 6; i++)
                Golgesiz(Parca(PrimitiveType.Sphere, t, new Vector3(yan * Random.Range(YOL_GENISLIK / 2f + 0.3f, YOL_GENISLIK / 2f + 1.6f), 0.1f, Random.Range(-0.8f, 1.2f)),
                    Vector3.one * Random.Range(0.4f, 0.8f), mKopuk));
        }
        Parca(PrimitiveType.Cube, t, new Vector3(0, -0.02f, 0), new Vector3(YOL_GENISLIK, 0.16f, 0.5f), mKaya);   // kaya sırtı: buradan uçulur
        Golgesiz(Parca(PrimitiveType.Cube, t, new Vector3(0, 0.02f, -0.9f), new Vector3(YOL_GENISLIK, 0.02f, 1.3f), mKopuk));
        for (int i = 0; i < 16; i++)
            Golgesiz(Parca(PrimitiveType.Sphere, t, new Vector3(Random.Range(-YOL_GENISLIK / 2f, YOL_GENISLIK / 2f), 0.05f, Random.Range(0.5f, 3f)),
                new Vector3(Random.Range(0.4f, 0.9f), Random.Range(0.15f, 0.35f), Random.Range(0.4f, 0.9f)), mKopuk));
    }

    // ================================================================ her karede (OyunuIlerlet çağırır)
    void NehirIlerlet(Nesne n, float dt)
    {
        if (n.tur == Tur.Girdap)
        {
            n.govde.Rotate(0, -200f * dt, 0, Space.Self);
            if (!girdapUyari && n.z - pz < 40f) { girdapUyari = true; Duyur("GİRDAP! ŞERİT DEĞİŞTİR YA DA ZIPLA!", new Color(0.6f, 0.9f, 1f)); }
            return;
        }
        // şelale: kaya sırtına gelince sal havalanır
        if (!n.basladi && n.z - pz < 0.6f)
        {
            n.basladi = true;
            if (ucmaSure > 0f) return;
            vy = 15f; py = Mathf.Max(py, 0.01f); kayma = 0f;
            selaleUcuyor = true;
            if (anim != null) { anim.ResetTrigger("Kay"); anim.SetTrigger("Zipla"); }
            Cal(sSapir, 0.8f, 0.8f);
            Duyur("ŞELALE! UÇUYORSUN!", new Color(0.55f, 0.9f, 1f));
            KivilcimAt(new Vector3(px, 0.3f, pz), mKopuk, 24, 5f, 0.18f, true, 0.9f);
            sarsinti = Mathf.Max(sarsinti, 0.2f);
            Time.timeScale = 0.75f; yavasBitis = Time.unscaledTime + 0.7f;
            KomboArttir(2);
            bonusPuan += 50 * KomboCarpani;
        }
        if (Random.value < dt * 8f) KivilcimAt(new Vector3(Random.Range(-2f, 2f), 0.2f, n.z + 1f), mKopuk, 3, 3f, 0.15f, true, 0.6f);
    }

    bool NehirCarpti(Nesne n, float dz, float dx)
    {
        if (n.tur == Tur.Girdap) return dz < 1.0f && dx < 0.85f && py < 0.35f;
        return false;   // şelalede çarpma yok
    }

    // ================================================================ her kare, genel (EklerIlerlet çağırır)
    void NehirGenel(float dt)
    {
        bool tema = NehirTema;
        bool kosuda = durum == Durum.Oyun || durum == Durum.Duraklat || durum == Durum.Bitti || durum == Durum.EtapBitti;
        if (tema && salOyuncu == null && bekci != null)
        {
            salOyuncu = SalYap(bekci, 1.25f, true);
            if (ormanci != null) salAli = SalYap(ormanci, 1.3f, true);
            if (medine != null) salMedine = SalYap(medine, 1.2f, false);
        }
        if (salOyuncu != null)
        {
            if (salOyuncu.gameObject.activeSelf != tema) salOyuncu.gameObject.SetActive(tema);
            if (salAli != null && salAli.gameObject.activeSelf != tema) salAli.gameObject.SetActive(tema);
            if (salMedine != null && salMedine.gameObject.activeSelf != tema) salMedine.gameObject.SetActive(tema);
        }
        if (nehirKaynak != null)
        {
            float hedef = tema && kosuda && durum != Durum.Duraklat ? 0.35f * ayar.sesSeviyesi : 0f;
            nehirKaynak.volume = Mathf.MoveTowards(nehirKaynak.volume, hedef, Time.unscaledDeltaTime * 0.6f);
            if (nehirKaynak.volume > 0.01f && !nehirKaynak.isPlaying) nehirKaynak.Play();
            else if (nehirKaynak.volume <= 0.01f && nehirKaynak.isPlaying) nehirKaynak.Stop();
        }
        if (!tema) return;
        if (mNehir != null) mNehir.mainTextureOffset = new Vector2(Mathf.Sin(Time.time * 0.3f) * 0.05f, -Time.time * 0.35f);   // akıntı

        // salın üstünde: koşmaz, dalgayla sallanır
        float bob = Mathf.Sin(Time.time * 3.1f) * 0.04f;
        if (bekci != null && !(durum == Durum.Bitti && sonCarpan == Tur.Girdap))   // girdaba kapılınca sal batar
        {
            bekci.position += Vector3.up * (0.12f + (py < 0.05f ? bob : 0f));
            if (py < 0.05f) bekci.rotation = bekci.rotation * Quaternion.Euler(Mathf.Sin(Time.time * 2.3f) * 2f, 0, Mathf.Sin(Time.time * 1.7f) * 3f);
        }
        if (anim != null && durum == Durum.Oyun) anim.SetBool("Kosuyor", false);
        if (oAnim != null) oAnim.SetBool("Kosuyor", false);
        if (mAnim != null) mAnim.SetBool("Kosuyor", false);

        // şelaleden sonra suya iniş
        if (selaleUcuyor && py <= 0.001f && durum == Durum.Oyun)
        {
            selaleUcuyor = false;
            Cal(sSapir, 0.9f, 1.1f);
            KivilcimAt(new Vector3(px, 0.2f, pz), mKopuk, 30, 6f, 0.2f, true, 0.9f);
            KivilcimAt(new Vector3(px, 0.2f, pz), mNehir, 14, 4f, 0.15f, true, 0.7f);
            sarsinti = Mathf.Max(sarsinti, 0.25f);
        }
    }

    void NehirSifirla()
    {
        girdapUyari = false; selaleUcuyor = false;
        sonSelaleZ = -999f;
    }
}
