using System.Collections.Generic;
using UnityEngine;

// ORMAN KOŞUSU - kodlar_79: MACERA BÖLÜMLERİ (sonsuz koşuda ve normal etaplarda sırayla gelir)
//  1) KIZGIN AYI (boss): önde koşan dev ayı yuvarlanan kaya ve kütük atar; şerit değiştir / zıpla.
//     Yoldaki ALTIN KOZALAKLARI topla: her biri ayıya fırlatılır. 3 isabet = ayı yenilir.
//  2) MADEN VAGONU: raylı yolda vagona binersin; tampon olan raydan kaç, alçak kirişin altından kay.
//  3) TELEFERİK: halata asılıp nehrin üstünden geçersin; kartallardan şerit değiştirerek kaç.
// Bölge boyunca normal engel sıraları üretilmez (YeniSira -> MaceraSira).
public partial class OrmanOyunu
{
    enum MaceraTur { Yok, Boss, Vagon, Teleferik }

    MaceraTur bolgeTur = MaceraTur.Yok;
    float bolgeBas, bolgeSon, sonrakiMacera;
    int maceraSira;
    bool bolgeDuyuruldu;
    Transform bolgeKok;                                   // bölgenin raylar, halatlar, kuleler gibi sabit parçaları

    bool MaceraUygun => !NehirTema && !DagEtabi && ogreticiAdim < 0 && !AliBabaBolumu;   // kodlar_92: özel bölümde boss/vagon/teleferik yok
    bool BolgedeMi(MaceraTur t) => bolgeTur == t && pz >= bolgeBas && pz <= bolgeSon;
    bool TeleferikteMi => BolgedeMi(MaceraTur.Teleferik);
    bool VagondaMi => BolgedeMi(MaceraTur.Vagon);

    // ================================================================ yaşam döngüsü (OrmanYeni çağırır)
    void MaceraSifirla()
    {
        bolgeTur = MaceraTur.Yok;
        if (bolgeKok != null) Destroy(bolgeKok.gameObject);
        bolgeKok = null;
        BossTemizle();
        foreach (var c in cephaneler) if (c.t != null) Destroy(c.t.gameObject);
        cephaneler.Clear();
        foreach (var a in atislar) if (a.t != null) Destroy(a.t.gameObject);
        atislar.Clear();
        foreach (var k in kartallar) if (k.t != null) Destroy(k.t.gameObject);
        kartallar.Clear();
        if (vagon != null) vagon.gameObject.SetActive(false);
        if (makara != null) makara.gameObject.SetActive(false);
        AliBabaMaceraBitir(true);
        if (medineYolda) { medineYolda = false; if (medine != null) medine.gameObject.SetActive(false); medineDurum = MedineDurum.Gizli; }
    }

    void MaceraBasla()
    {
        sonrakiMacera = Random.Range(300f, 400f);   // ilk macera erken gelsin
        maceraSira = Random.Range(0, 3);
    }

    // Sıra üretilirken (YeniSira çağırır). true: bu sıra macera bölgesine ait, normal sıra üretilmez
    bool MaceraSira(float z)
    {
        if (!MaceraUygun) return false;
        if (bolgeTur == MaceraTur.Yok)
        {
            if (z < sonrakiMacera) return false;
            float uzun = 0f;
            var tur = (MaceraTur)(1 + maceraSira % 3);
            uzun = tur == MaceraTur.Boss ? 2000f : tur == MaceraTur.Vagon ? 290f : 230f;
            if (Etapta && z + (tur == MaceraTur.Boss ? 500f : uzun) + 120f > AktifEtap.uzunluk) return false;   // etabın sonuna sığmıyor
            maceraSira++;
            bolgeTur = tur; bolgeBas = z + 6f; bolgeSon = bolgeBas + uzun; bolgeDuyuruldu = false; aliBabaKatildi = false;
            MaceraMalzemeleri();
            if (bolgeKok != null) Destroy(bolgeKok.gameObject);
            bolgeKok = new GameObject("MaceraBolgesi").transform;
            if (tur == MaceraTur.Vagon) VagonBolgesiKur();
            else if (tur == MaceraTur.Teleferik) TeleferikBolgesiKur();
            else bossBekliyor = true;
            return true;
        }
        if (z < bolgeBas - 8f || z > bolgeSon + 8f) return false;
        if (bolgeTur == MaceraTur.Vagon) VagonSirasi(z);
        else if (bolgeTur == MaceraTur.Teleferik) TeleferikSirasi(z);
        else BossSirasi(z);
        return true;
    }

    // Her kare (YeniIlerlet çağırır)
    void MaceraIlerlet(float dt)
    {
        if (durum == Durum.Bitti && bolgeTur == MaceraTur.Teleferik && pz >= bolgeBas && pz <= bolgeSon) zeminY = 0f;   // halattan düşer
        bool oyunda = durum == Durum.Oyun;
        if (bolgeTur != MaceraTur.Yok && oyunda)
        {
            if (!bolgeDuyuruldu && pz > bolgeBas - 45f)
            {
                bolgeDuyuruldu = true;
                if (bolgeTur == MaceraTur.Vagon) Duyur("MADEN VAGONU! TAMPONDAN KAÇ, KİRİŞİN ALTINDAN KAY!", new Color(1f, 0.8f, 0.45f));
                else if (bolgeTur == MaceraTur.Teleferik) Duyur("TELEFERİK! HALATTA ŞERİT DEĞİŞTİR, KARTALLARDAN KAÇ!", new Color(0.6f, 0.9f, 1f));
            }
            if (pz > bolgeSon + 15f)   // bölge bitti
            {
                bolgeTur = MaceraTur.Yok;
                if (bolgeKok != null) Destroy(bolgeKok.gameObject);
                bolgeKok = null;
                sonrakiMacera = Mathf.Max(sonrakiSira + 40f, pz + Random.Range(480f, 680f));
            }
        }
        BossIlerlet(dt);
        VagonGuncelle(dt);
        TeleferikGuncelle(dt);
        AliBabaMacera(dt);
        MedineYolKenari(dt);
    }

    // Teleferikte halatın yüksekliği (ZeminBul çağırır): bölge başında ve sonunda rampayla çıkılıp inilir
    const float KABLO_Y = 3.4f;
    float TeleferikZemin(float z)
    {
        if (bolgeTur != MaceraTur.Teleferik || z < bolgeBas || z > bolgeSon) return 0f;
        float rampa = 10f;
        float f = Mathf.Min(Mathf.Clamp01((z - bolgeBas) / rampa), Mathf.Clamp01((bolgeSon - z) / rampa));
        return KABLO_Y * Mathf.SmoothStep(0f, 1f, f);
    }

    // Kendi tehlikelerimiz (kartal) için çarpma: kalkan, kaykay, turbo ve "devam?" kuralları aynen geçerli
    bool MaceraCarp(Vector3 nerede, string yazi)
    {
        if (dokunulmaz > 0f || ucmaSure > 0f) return false;
        if (turbo > 0f) { KivilcimAt(nerede, mToz, 12, 4f, 0.2f, true, 0.6f); Cal(sCarp, 0.4f, 1.5f); return true; }
        if (kalkan || kaykay > 0f)
        {
            if (kalkan) kalkan = false; else KaykayKir();
            dokunulmaz = 1f; sarsinti = 0.25f; Cal(sCarp, 0.5f, 1.3f);
            return true;
        }
        var sahte = new Nesne { tur = Tur.Kaya, x = px, z = pz + 0.5f };
        if (DevamSorulsun(sahte)) return true;
        Bitir(Tur.Kaya, null);
        carpmaSebebi = yazi;
        return true;
    }

    // ================================================================ malzemeler
    Material mUyariSari, mUyariSiyah;
    Material mRay, mPas, mPasKoyu, mFener, mKablo, mNehirSu, mKartal, mKartalBas, mKartalGaga, mAltinKoz, mTamponKirmizi, mTamponBeyaz, mVurus;
    void MaceraMalzemeleri()
    {
        if (mRay != null) return;
        mRay = Mat(null, new Color(0.55f, 0.57f, 0.6f), 0.8f);
        mPas = Mat(null, new Color(0.55f, 0.3f, 0.16f), 0.35f);
        mPasKoyu = Mat(null, new Color(0.3f, 0.2f, 0.14f), 0.5f);
        mFener = Parla(Mat(null, new Color(1f, 0.85f, 0.4f), 0.5f), new Color(1f, 0.7f, 0.2f));
        mKablo = Mat(null, new Color(0.15f, 0.15f, 0.17f), 0.6f);
        mNehirSu = Mat(null, new Color(0.15f, 0.45f, 0.75f), 0.9f);
        mKartal = Mat(null, new Color(0.3f, 0.2f, 0.12f), 0.2f);
        mKartalBas = Mat(null, new Color(0.95f, 0.95f, 0.92f), 0.2f);
        mKartalGaga = Mat(null, new Color(1f, 0.75f, 0.15f), 0.4f);
        mAltinKoz = Parla(Mat(null, new Color(1f, 0.78f, 0.2f), 0.85f), new Color(0.7f, 0.45f, 0.02f));
        mTamponKirmizi = Mat(null, new Color(0.85f, 0.12f, 0.1f), 0.4f);
        mTamponBeyaz = Mat(null, new Color(0.95f, 0.95f, 0.95f), 0.3f);
        mUyariSari = Parla(Mat(null, new Color(1f, 0.82f, 0.05f), 0.4f), new Color(0.35f, 0.25f, 0f));
        mUyariSiyah = Mat(null, new Color(0.08f, 0.08f, 0.08f), 0.3f);
        mVurus = Parla(Mat(null, new Color(1f, 0.4f, 0.3f), 0.5f), new Color(1f, 0.25f, 0.1f));
    }

    // Kaya/Dal gibi var olan engel türünü kullan ama görünüşünü değiştir (çarpma kuralları aynı kalır)
    Nesne MaceraEngel(Tur tur, float x, float z)
    {
        var n = NesneYap(tur, x, z);
        for (int i = n.go.transform.childCount - 1; i >= 0; i--) Destroy(n.go.transform.GetChild(i).gameObject);
        n.govde = null; n.golge = null;
        return n;
    }

    // ================================================================ 1) KIZGIN AYI
    class Atis { public Transform t; public Vector3 bas; public float sure, zaman; }
    class Cephane { public Transform t; public float x, z; }
    readonly List<Cephane> cephaneler = new List<Cephane>();
    readonly List<Atis> atislar = new List<Atis>();
    Nesne boss;                 // listede değil: kendi yönetiyoruz
    bool bossBekliyor, bossYenildi, bossKaciyor;
    int bossCan;
    float bossX, bossZ, bossAtisSayac, bossHazirlik, bossVurulma, bossSure, bossCephaneSayac, bossDusme;
    int bossAtisSerit;
    const int BOSS_CAN = 3;

    bool BossCanli => boss != null && !bossYenildi && !bossKaciyor;

    void BossSirasi(float z)
    {
        // boss sürerken yolda sadece birkaç para dizisi
        if (Random.value < 0.4f)
        {
            int s = Random.Range(-1, 2);
            for (int i = 0; i < 4; i++) NesneYap(ToplanacakTur(), s * SERIT, z + i * 2.4f);
        }
    }

    void BossBasla()
    {
        bossBekliyor = false;
        boss = NesneYap(Tur.Ayi, 0f, pz + 90f);
        nesneler.Remove(boss);
        boss.go.name = "KizginAyi";
        boss.go.transform.localScale = Vector3.one * 2.1f;
        boss.govde.localRotation = Quaternion.Euler(0, 180f, 0);   // oyuncuya bakar, geri geri koşar
        bossX = 0f; bossZ = pz + 90f;
        bossCan = BOSS_CAN; bossYenildi = false; bossKaciyor = false;
        bossAtisSayac = 2.2f; bossHazirlik = 0f; bossVurulma = 0f; bossSure = 0f; bossCephaneSayac = 1.2f; bossDusme = 0f;
        Cal(sHirlama, 1f, 0.8f);
        sarsinti = Mathf.Max(sarsinti, 0.2f);
        Duyur("KIZGIN AYI! ALTIN KOZALAKLARI TOPLA, AYIYA AT!", new Color(1f, 0.6f, 0.4f));
    }

    void BossTemizle()
    {
        if (boss != null && boss.go != null) Destroy(boss.go);
        boss = null;
        bossBekliyor = false;
    }

    void BossBitir()
    {
        // kalan bölge kısalır: normal sıralar hemen geri gelir
        bolgeSon = Mathf.Max(sonrakiSira, pz + 20f);
    }

    void BossIlerlet(float dt)
    {
        if (bossBekliyor && durum == Durum.Oyun && bolgeTur == MaceraTur.Boss && pz > bolgeBas - 30f) BossBasla();
        // fırlatılan altın kozalaklar
        for (int i = atislar.Count - 1; i >= 0; i--)
        {
            var a = atislar[i];
            if (a.t == null) { atislar.RemoveAt(i); continue; }
            a.zaman += dt;
            float f = Mathf.Clamp01(a.zaman / a.sure);
            Vector3 hedef = boss != null ? new Vector3(bossX, 3.2f, bossZ) : a.bas + Vector3.forward * 30f;
            Vector3 p = Vector3.Lerp(a.bas, hedef, f) + Vector3.up * Mathf.Sin(f * Mathf.PI) * 3.5f;
            a.t.position = p;
            a.t.Rotate(720f * dt, 360f * dt, 0);
            if (f >= 1f)
            {
                Destroy(a.t.gameObject); atislar.RemoveAt(i);
                if (BossCanli) BossVur(p);
            }
        }
        // toplanacak altın kozalaklar
        for (int i = cephaneler.Count - 1; i >= 0; i--)
        {
            var c = cephaneler[i];
            if (c.t == null || c.z < pz - 10f) { if (c.t != null) Destroy(c.t.gameObject); cephaneler.RemoveAt(i); continue; }
            float zy = ZeminBul(c.x, c.z);
            c.t.position = new Vector3(c.x, zy + 1.0f + Mathf.Sin(Time.time * 5f + c.z) * 0.1f, c.z);
            c.t.Rotate(0, 200f * dt, 0);
            if (durum == Durum.Oyun && Mathf.Abs(c.z - pz) < 1.0f && Mathf.Abs(c.x - px) < 0.95f && py < zy + 2.2f)
            {
                Vector3 nerede = c.t.position;
                Destroy(c.t.gameObject); cephaneler.RemoveAt(i);
                Cal(sGuc, 0.6f, 1.2f);
                KivilcimAt(nerede, mAltinKoz, 12, 3.5f, 0.12f, true, 0.6f);
                if (BossCanli)
                {
                    var t = AltinKozalak(null).transform;
                    t.position = new Vector3(px, py + 1.6f, pz);
                    atislar.Add(new Atis { t = t, bas = t.position, sure = 0.55f });
                    Cal(sZipla, 0.4f, 1.6f);
                }
                else para += 3;
            }
        }
        if (boss == null) return;

        bool oyunda = durum == Durum.Oyun;
        if (bossYenildi)
        {
            // devrilir ve geride kalır
            bossDusme = Mathf.Min(1f, bossDusme + dt * 1.6f);
            bossX = Mathf.MoveTowards(bossX, bossX >= 0f ? 4.3f : -4.3f, dt * 7f);   // yolun kenarına devrilir, üstünden geçilmez
            boss.govde.localRotation = Quaternion.Euler(0, 180f, 90f * bossDusme * bossDusme);
            boss.go.transform.position = new Vector3(bossX, 0, bossZ);
            if (bossZ < pz - 15f) BossTemizle();
            return;
        }
        if (bossKaciyor)
        {
            bossZ += (hiz + 12f) * dt;
            boss.govde.localRotation = Quaternion.Slerp(boss.govde.localRotation, Quaternion.identity, Mathf.Min(1f, dt * 5f));
            AyiBacaklari(dt, true);
            boss.go.transform.position = new Vector3(bossX, 0, bossZ);
            if (bossZ > pz + 140f) BossTemizle();
            return;
        }
        if (!oyunda) { boss.go.transform.position = new Vector3(bossX, 0, bossZ); return; }

        bossSure += dt;
        float onde = Mathf.Clamp(hiz * 1.9f, 32f, 50f);
        bossZ = Mathf.Lerp(bossZ, pz + onde, Mathf.Min(1f, dt * 1.5f));
        // atış hazırlığı: o şeride kayar, şahlanır, sonra kaya yuvarlar
        float hedefX = bossAtisSerit * SERIT;
        bossX = Mathf.MoveTowards(bossX, hedefX, dt * 5f);
        bossAtisSayac -= dt;
        if (bossHazirlik <= 0f && bossAtisSayac <= 0.6f)
        {
            bossAtisSerit = Random.value < 0.6f ? serit : Random.Range(-1, 2);
            bossHazirlik = 0.6f;
            Cal(sHirlama, 0.7f, Random.Range(0.9f, 1.1f));
        }
        float sahlan = 0f;
        if (bossHazirlik > 0f)
        {
            bossHazirlik -= dt;
            sahlan = Mathf.Sin(Mathf.Clamp01(1f - bossHazirlik / 0.6f) * Mathf.PI) * 35f;
            if (bossHazirlik <= 0f)
            {
                bool kutuk = bossCan <= 2 && Random.value < 0.3f;
                var n = NesneYap(kutuk ? Tur.YuvarlananKutuk : Tur.YuvarlananKaya, kutuk ? 0f : bossAtisSerit * SERIT, bossZ - 3f);
                n.basladi = true;
                Cal(sGumbur, 0.8f, Random.Range(0.85f, 1.05f));
                sarsinti = Mathf.Max(sarsinti, 0.15f);
                KivilcimAt(new Vector3(bossX, 0.4f, bossZ - 2f), mToz, 14, 3f, 0.3f, false, 0.8f);
                float aralik = Mathf.Lerp(1.5f, 2.3f, bossCan / (float)BOSS_CAN);
                bossAtisSayac = aralik;
            }
        }
        // altın kozalak gelir (son atılan kayanın şeridinde değil)
        bossCephaneSayac -= dt;
        if (bossCephaneSayac <= 0f)
        {
            bossCephaneSayac = Random.Range(2.2f, 3.0f);
            int s = Random.Range(-1, 2);
            if (s == bossAtisSerit) s = s == 0 ? (Random.value < 0.5f ? -1 : 1) : 0;
            var c = new Cephane { x = s * SERIT, z = pz + 55f };
            c.t = AltinKozalak(null).transform;
            cephaneler.Add(c);
        }
        if (bossVurulma > 0f) bossVurulma -= dt;
        float titre = bossVurulma > 0f ? Mathf.Sin(Time.time * 60f) * 8f : 0f;
        boss.govde.localRotation = Quaternion.Euler(-sahlan, 180f + titre, 0);
        AyiBacaklari(dt, true);
        boss.go.transform.position = new Vector3(bossX, sahlan > 1f ? sahlan * 0.006f : 0f, bossZ);

        if (bossSure > 50f || (Etapta && pz > AktifEtap.uzunluk - 160f))   // çok uzun sürdü ya da etap bitiyor: ayı kaçar
        {
            bossKaciyor = true;
            Duyur("AYI KAÇTI! BİR DAHAKİNE...", new Color(1f, 0.8f, 0.6f));
            BossBitir();
        }
    }

    void AyiBacaklari(float dt, bool kosuyor)
    {
        if (boss == null || boss.parcalar == null) return;
        float f = Time.time * 9f;
        for (int i = 0; i < boss.parcalar.Length; i++)
            if (boss.parcalar[i] != null)
                boss.parcalar[i].localRotation = Quaternion.Euler(Mathf.Sin(f + (i == 0 || i == 3 ? 0f : Mathf.PI)) * (kosuyor ? 30f : 5f), 0, 0);
    }

    void BossVur(Vector3 nerede)
    {
        bossCan--;
        bossVurulma = 0.45f;
        sarsinti = Mathf.Max(sarsinti, 0.2f);
        Cal(sCarp, 0.8f, 0.8f);
        Cal(sHirlama, 0.9f, 1.25f);
        KivilcimAt(nerede, mVurus, 18, 5f, 0.16f, true, 0.7f);
        KivilcimAt(nerede, mAltinKoz, 10, 4f, 0.12f, true, 0.6f);
        bonusPuan += 100;
        if (bossCan > 0) { Duyur("İSABET! " + bossCan + " KALDI", SARI); return; }
        bossYenildi = true;
        bossDusme = 0f;
        para += 25;
        bonusPuan += 400;
        PlayerPrefs.SetInt("boss_yenilen", PlayerPrefs.GetInt("boss_yenilen", 0) + 1);
        Cal(sFanfar, 0.8f, 1f);
        KivilcimAt(new Vector3(bossX, 2f, bossZ), mAltinKoz, 30, 6f, 0.15f, true, 1f);
        Duyur("KIZGIN AYI YENİLDİ! +25 PARA", SARI);
        BossBitir();
        MedineYoldaTebrik("AFERİN! AYIYI YENDİN!");
    }

    GameObject AltinKozalak(Transform ebeveyn)
    {
        MaceraMalzemeleri();
        var g = new GameObject("AltinKozalak");
        if (ebeveyn != null) g.transform.SetParent(ebeveyn, false);
        var t = g.transform;
        Golgesiz(Parca(PrimitiveType.Sphere, t, Vector3.zero, new Vector3(0.36f, 0.5f, 0.36f), mAltinKoz));
        for (int k = 0; k < 3; k++)
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f + k * 30f;
                var yon = Quaternion.Euler(0, a, 0) * Vector3.forward;
                Golgesiz(Parca(PrimitiveType.Cube, t, yon * 0.16f + Vector3.up * (-0.14f + k * 0.14f), new Vector3(0.12f, 0.05f, 0.14f), mAltinKoz, new Vector3(25, a, 0)));
            }
        Golgesiz(Parca(PrimitiveType.Cylinder, t, new Vector3(0, 0.28f, 0), new Vector3(0.05f, 0.06f, 0.05f), mKabuk));
        return g;
    }

    // ================================================================ 2) MADEN VAGONU
    Transform vagon;
    Transform[] vagonTeker;

    void VagonBolgesiKur()
    {
        var k = bolgeKok;
        float uzun = bolgeSon - bolgeBas;
        float orta = (bolgeBas + bolgeSon) / 2f;
        // raylar: her şeritte iki ray
        for (int s = -1; s <= 1; s++)
            for (int y = -1; y <= 1; y += 2)
                Golgesiz(Parca(PrimitiveType.Cube, k, new Vector3(s * SERIT + y * 0.38f, 0.07f, orta), new Vector3(0.08f, 0.1f, uzun), mRay));
        // traversler
        for (float z = bolgeBas; z < bolgeSon; z += 1.6f)
            Golgesiz(Parca(PrimitiveType.Cube, k, new Vector3(0, 0.025f, z), new Vector3(YOL_GENISLIK + 0.4f, 0.05f, 0.32f), mKabuk));
        // tünel destekleri ve fenerler
        for (float z = bolgeBas; z <= bolgeSon; z += 15f)
        {
            bool giris = z == bolgeBas;
            float h = 4.6f;
            for (int y = -1; y <= 1; y += 2)
            {
                Parca(PrimitiveType.Cube, k, new Vector3(y * 3.1f, h / 2f, z), new Vector3(0.38f, h, 0.38f), mKabuk);
                Golgesiz(Parca(PrimitiveType.Cube, k, new Vector3(y * 2.85f, 3.2f, z - 0.25f), new Vector3(0.16f, 0.22f, 0.16f), mFener));
            }
            Parca(PrimitiveType.Cube, k, new Vector3(0, h + 0.2f, z), new Vector3(6.8f, giris ? 0.7f : 0.4f, giris ? 0.7f : 0.4f), mKabuk);
            if (giris)
            {
                // girişte iki büyük kaya ve "maden" kazmaları
                Parca(PrimitiveType.Sphere, k, new Vector3(-4.3f, 1.4f, z + 1f), new Vector3(2.6f, 3.2f, 2.6f), mKaya);
                Parca(PrimitiveType.Sphere, k, new Vector3(4.3f, 1.4f, z + 1f), new Vector3(2.6f, 3.2f, 2.6f), mKaya);
                Parca(PrimitiveType.Cube, k, new Vector3(0, h + 0.75f, z), new Vector3(2.6f, 0.55f, 0.12f), mPasKoyu);
            }
        }
    }

    void VagonSirasi(float z)
    {
        if (z < bolgeBas + 25f || z > bolgeSon - 18f)   // giriş ve çıkış rahat: sadece para
        {
            int ps = Random.Range(-1, 2);
            for (int i = 0; i < 4; i++) NesneYap(ToplanacakTur(), ps * SERIT, z + i * 2.4f);
            return;
        }
        float r = Random.value;
        if (r < 0.45f)
        {
            // iki rayda tampon, bir ray açık
            int bos = Random.Range(-1, 2);
            for (int s = -1; s <= 1; s++) if (s != bos) Tampon(s * SERIT, z);
            for (int i = 0; i < 4; i++) NesneYap(ToplanacakTur(), bos * SERIT, z - 9f + i * 2.4f);
        }
        else if (r < 0.75f)
        {
            // alçak kiriş: kayarak geçilir (her şeritte bir Dal engeli, tek bir kiriş görünüşü)
            for (int s = -1; s <= 1; s++)
            {
                var n = MaceraEngel(Tur.Dal, s * SERIT, z);
                if (s == 0)
                {
                    var t = n.go.transform;
                    // kalın, sarı-siyah çizgili kiriş (alt kenarı 1,05 m: kayarak geçilir)
                    float gen = YOL_GENISLIK + 0.6f, kalin = 0.62f, merkez = 1.05f + kalin / 2f;
                    Parca(PrimitiveType.Cube, t, new Vector3(0, merkez, 0), new Vector3(gen, kalin, 0.7f), mKabuk);
                    int dilim = 10;
                    for (int i = 0; i < dilim; i++)
                    {
                        float x0 = -gen / 2f + (i + 0.5f) * gen / dilim;
                        var m = i % 2 == 0 ? mUyariSari : mUyariSiyah;
                        Golgesiz(Parca(PrimitiveType.Cube, t, new Vector3(x0, merkez, -0.36f), new Vector3(gen / dilim, kalin - 0.08f, 0.03f), m, new Vector3(0, 0, 0)));
                        Golgesiz(Parca(PrimitiveType.Cube, t, new Vector3(x0, merkez, 0.36f), new Vector3(gen / dilim, kalin - 0.08f, 0.03f), m));
                    }
                    for (int y = -1; y <= 1; y += 2)
                    {
                        Parca(PrimitiveType.Cube, t, new Vector3(y * 3.0f, (merkez + kalin / 2f) / 2f, 0), new Vector3(0.42f, merkez + kalin / 2f, 0.42f), mUyariSari);
                        Golgesiz(Parca(PrimitiveType.Sphere, t, new Vector3(y * 2.7f, merkez - kalin / 2f - 0.14f, -0.2f), Vector3.one * 0.22f, mTamponKirmizi));   // asılı kırmızı fenerler
                    }
                }
            }
            int ps = Random.Range(-1, 2);
            for (int i = 0; i < 3; i++) NesneYap(ToplanacakTur(), ps * SERIT, z + 3f + i * 2.4f);
        }
        else
        {
            int s = Random.Range(-1, 2);
            Tampon(s * SERIT, z);
            int ps = s == 0 ? (Random.value < 0.5f ? -1 : 1) : 0;
            for (int i = 0; i < 5; i++) NesneYap(ToplanacakTur(), ps * SERIT, z - 6f + i * 2.4f);
        }
    }

    // Ray sonu tamponu: Kaya gibi çarpar (zıplayınca da geçilmez)
    void Tampon(float x, float z)
    {
        var n = MaceraEngel(Tur.Kaya, x, z);
        var t = n.go.transform;
        Parca(PrimitiveType.Cube, t, new Vector3(0, 0.55f, 0.1f), new Vector3(1.35f, 0.5f, 0.35f), mTamponKirmizi);
        Golgesiz(Parca(PrimitiveType.Cube, t, new Vector3(-0.35f, 0.55f, -0.08f), new Vector3(0.3f, 0.52f, 0.02f), mTamponBeyaz));
        Golgesiz(Parca(PrimitiveType.Cube, t, new Vector3(0.35f, 0.55f, -0.08f), new Vector3(0.3f, 0.52f, 0.02f), mTamponBeyaz));
        for (int y = -1; y <= 1; y += 2)
            Parca(PrimitiveType.Cube, t, new Vector3(y * 0.5f, 0.4f, 0.45f), new Vector3(0.14f, 0.8f, 0.9f), mKabuk, new Vector3(-35, 0, 0));
        Golgesiz(Parca(PrimitiveType.Sphere, t, new Vector3(0, 1.0f, 0.1f), Vector3.one * 0.18f, mFener));
    }

    const float VAGON_TABAN = 0.36f;   // kodlar_88: vagonun taban üstü; binen kişi bu yüksekliğe çıkar (ayakları vagonun altından görünmesin)

    void VagonYap()
    {
        vagon = VagonGovdesi("MadenVagonu", out vagonTeker);
    }

    Transform VagonGovdesi(string ad, out Transform[] tekerler)
    {
        MaceraMalzemeleri();
        var t = new GameObject(ad).transform;
        Parca(PrimitiveType.Cube, t, new Vector3(0, 0.32f, 0), new Vector3(1.05f, 0.12f, 1.35f), mPasKoyu);                    // taban
        Parca(PrimitiveType.Cube, t, new Vector3(-0.52f, 0.62f, 0), new Vector3(0.08f, 0.6f, 1.35f), mPas);                      // yanlar
        Parca(PrimitiveType.Cube, t, new Vector3(0.52f, 0.62f, 0), new Vector3(0.08f, 0.6f, 1.35f), mPas);
        Parca(PrimitiveType.Cube, t, new Vector3(0, 0.62f, 0.66f), new Vector3(1.1f, 0.6f, 0.08f), mPas);                       // ön, arka
        Parca(PrimitiveType.Cube, t, new Vector3(0, 0.62f, -0.66f), new Vector3(1.1f, 0.6f, 0.08f), mPas);
        foreach (var x in new[] { -0.56f, 0.56f })
            Golgesiz(Parca(PrimitiveType.Cube, t, new Vector3(x, 0.88f, 0), new Vector3(0.1f, 0.07f, 1.4f), mRay));            // kenar bantları
        tekerler = new Transform[4];
        int b = 0;
        foreach (var yer in new[] { new Vector3(-0.38f, 0.18f, 0.42f), new Vector3(0.38f, 0.18f, 0.42f), new Vector3(-0.38f, 0.18f, -0.42f), new Vector3(0.38f, 0.18f, -0.42f) })
        {
            var m = new GameObject("Teker").transform;
            m.SetParent(t, false);
            m.localPosition = yer;
            Parca(PrimitiveType.Cylinder, m, Vector3.zero, new Vector3(0.34f, 0.05f, 0.34f), mRay, new Vector3(0, 0, 90));
            Golgesiz(Parca(PrimitiveType.Cube, m, Vector3.zero, new Vector3(0.12f, 0.3f, 0.06f), mPasKoyu));
            tekerler[b++] = m;
        }
        return t;
    }

    void VagonGuncelle(float dt)
    {
        bool goster = VagondaMi && (durum == Durum.Oyun || durum == Durum.Duraklat || durum == Durum.DevamSor || durum == Durum.Bitti);
        if (!goster) { if (vagon != null && vagon.gameObject.activeSelf) vagon.gameObject.SetActive(false); return; }
        if (vagon == null) VagonYap();
        if (!vagon.gameObject.activeSelf) { vagon.gameObject.SetActive(true); Cal(sGumbur, 0.5f, 1.4f); }
        vagon.position = new Vector3(px, py, pz);
        vagon.rotation = Quaternion.Euler(0, 0, (serit * SERIT - px) * 6f);
        if (durum == Durum.Oyun)
            foreach (var w in vagonTeker) w.Rotate(hiz * dt / 0.17f * Mathf.Rad2Deg, 0, 0, Space.Self);
        if (durum == Durum.Oyun && Random.value < dt * 8f)
            KivilcimAt(new Vector3(px + Random.Range(-0.4f, 0.4f), 0.12f, pz - 0.6f), mFener, 1, 1.5f, 0.05f, true, 0.3f);   // ray kıvılcımı
    }

    // ================================================================ 3) TELEFERİK
    class Kartal { public Transform t, solKanat, sagKanat; public float x, y, z, faz; }
    readonly List<Kartal> kartallar = new List<Kartal>();
    Transform makara;

    void TeleferikBolgesiKur()
    {
        var k = bolgeKok;
        float uzun = bolgeSon - bolgeBas;
        float orta = (bolgeBas + bolgeSon) / 2f;
        // altta nehir (rampaların arası)
        float s0 = bolgeBas + 12f, s1 = bolgeSon - 12f;
        Golgesiz(Parca(PrimitiveType.Cube, k, new Vector3(0, 0.04f, (s0 + s1) / 2f), new Vector3(40f, 0.02f, s1 - s0), mNehirSu));
        // rampalar (kalas)
        float rampa = 10f, aci = Mathf.Atan2(KABLO_Y, rampa) * Mathf.Rad2Deg, boy = Mathf.Sqrt(rampa * rampa + KABLO_Y * KABLO_Y);
        Parca(PrimitiveType.Cube, k, new Vector3(0, KABLO_Y / 2f - 0.08f, bolgeBas + rampa / 2f), new Vector3(YOL_GENISLIK + 0.4f, 0.15f, boy), mKabuk, new Vector3(-aci, 0, 0));
        Parca(PrimitiveType.Cube, k, new Vector3(0, KABLO_Y / 2f - 0.08f, bolgeSon - rampa / 2f), new Vector3(YOL_GENISLIK + 0.4f, 0.15f, boy), mKabuk, new Vector3(aci, 0, 0));
        // kuleler ve halatlar
        float halatY = KABLO_Y + 2.15f;
        foreach (var z in new[] { bolgeBas + rampa, bolgeSon - rampa })
        {
            for (int y = -1; y <= 1; y += 2)
                Parca(PrimitiveType.Cube, k, new Vector3(y * 3.2f, (halatY + 0.6f) / 2f, z), new Vector3(0.45f, halatY + 0.6f, 0.45f), mKabuk);
            Parca(PrimitiveType.Cube, k, new Vector3(0, halatY + 0.5f, z), new Vector3(7f, 0.4f, 0.5f), mKabuk);
        }
        // kodlar_88: halat çok inceydi (5 cm), uzakta ekranda kesik kesik görünüyordu; 12 cm yapıldı
        for (int s = -1; s <= 1; s++)
            Golgesiz(Parca(PrimitiveType.Cylinder, k, new Vector3(s * SERIT, halatY, orta), new Vector3(0.12f, uzun / 2f - rampa + 0.3f, 0.12f), mKablo, new Vector3(90, 0, 0)));
    }

    void TeleferikSirasi(float z)
    {
        if (z < bolgeBas + 22f || z > bolgeSon - 22f) return;   // rampalarda engel yok
        float r = Random.value;
        int kSerit = Random.Range(-1, 2);
        if (r < 0.7f)
        {
            KartalYap(kSerit * SERIT, z);
            if (r < 0.25f) KartalYap((kSerit == 0 ? (Random.value < 0.5f ? -1 : 1) : 0) * SERIT, z + 1.5f);
        }
        int ps = kSerit == 0 ? (Random.value < 0.5f ? -1 : 1) : -kSerit;
        for (int i = 0; i < 4; i++)
        {
            var n = NesneYap(ToplanacakTur(), ps * SERIT, z - 8f + i * 2.4f);
            n.y += TeleferikZemin(n.z);
        }
    }

    void KartalYap(float x, float z)
    {
        var k = new Kartal { x = x, z = z, y = KABLO_Y + 1.1f, faz = Random.value * 6f };
        k.t = new GameObject("Kartal").transform;
        var t = k.t;
        Parca(PrimitiveType.Sphere, t, Vector3.zero, new Vector3(0.42f, 0.36f, 0.75f), mKartal);
        Parca(PrimitiveType.Sphere, t, new Vector3(0, 0.12f, -0.38f), Vector3.one * 0.3f, mKartalBas);       // baş (oyuncuya bakar: -z)
        Golgesiz(Parca(PrimitiveType.Cube, t, new Vector3(0, 0.08f, -0.56f), new Vector3(0.09f, 0.09f, 0.16f), mKartalGaga));
        Golgesiz(Parca(PrimitiveType.Sphere, t, new Vector3(-0.08f, 0.17f, -0.5f), Vector3.one * 0.05f, mGolge));
        Golgesiz(Parca(PrimitiveType.Sphere, t, new Vector3(0.08f, 0.17f, -0.5f), Vector3.one * 0.05f, mGolge));
        Parca(PrimitiveType.Cube, t, new Vector3(0, 0.02f, 0.42f), new Vector3(0.3f, 0.04f, 0.3f), mKartal);   // kuyruk
        k.solKanat = new GameObject("SolKanat").transform; k.solKanat.SetParent(t, false); k.solKanat.localPosition = new Vector3(-0.18f, 0.08f, 0);
        k.sagKanat = new GameObject("SagKanat").transform; k.sagKanat.SetParent(t, false); k.sagKanat.localPosition = new Vector3(0.18f, 0.08f, 0);
        Parca(PrimitiveType.Cube, k.solKanat, new Vector3(-0.6f, 0, 0), new Vector3(1.2f, 0.05f, 0.45f), mKartal);
        Parca(PrimitiveType.Cube, k.sagKanat, new Vector3(0.6f, 0, 0), new Vector3(1.2f, 0.05f, 0.45f), mKartal);
        kartallar.Add(k);
    }

    void TeleferikGuncelle(float dt)
    {
        // kartallar
        for (int i = kartallar.Count - 1; i >= 0; i--)
        {
            var k = kartallar[i];
            if (k.t == null || k.z < pz - 10f) { if (k.t != null) Destroy(k.t.gameObject); kartallar.RemoveAt(i); continue; }
            k.faz += dt;
            bool yakin = k.z - pz < 60f;
            if (durum == Durum.Oyun && yakin) k.z -= 4f * dt;     // oyuncuya doğru süzülür
            float kanat = Mathf.Sin(k.faz * 9f) * 35f;
            k.solKanat.localRotation = Quaternion.Euler(0, 0, kanat);
            k.sagKanat.localRotation = Quaternion.Euler(0, 0, -kanat);
            k.t.position = new Vector3(k.x, k.y + Mathf.Sin(k.faz * 2f) * 0.15f, k.z);
            if (durum == Durum.Oyun && Mathf.Abs(k.z - pz) < 0.7f && Mathf.Abs(k.x - px) < 0.8f && Mathf.Abs(k.y - (py + 1.1f)) < 0.95f)
            {
                Vector3 nerede = k.t.position;
                if (MaceraCarp(nerede, "KARTALA ÇARPTIN!"))
                {
                    KivilcimAt(nerede, mKartal, 10, 3.5f, 0.12f, true, 0.6f);
                    Destroy(k.t.gameObject); kartallar.RemoveAt(i);
                    if (durum != Durum.Oyun) return;
                }
            }
        }
        // halattayken: başın üstünde makara, karakter koşmaz, asılı durur
        bool halatta = TeleferikteMi && py > 1.5f && (durum == Durum.Oyun || durum == Durum.Duraklat || durum == Durum.DevamSor);
        if (!halatta) { if (makara != null && makara.gameObject.activeSelf) makara.gameObject.SetActive(false); return; }
        if (makara == null)
        {
            MaceraMalzemeleri();
            makara = new GameObject("Makara").transform;
            Parca(PrimitiveType.Cylinder, makara, new Vector3(0, 0.12f, 0), new Vector3(0.26f, 0.05f, 0.26f), mRay, new Vector3(0, 0, 90));
            Parca(PrimitiveType.Cube, makara, new Vector3(0, -0.15f, 0), new Vector3(0.06f, 0.45f, 0.06f), mPasKoyu);
            Parca(PrimitiveType.Cube, makara, new Vector3(0, -0.38f, 0), new Vector3(0.7f, 0.06f, 0.06f), mPasKoyu);
        }
        if (!makara.gameObject.activeSelf) makara.gameObject.SetActive(true);
        makara.position = new Vector3(px, py + 2.15f - 0.12f, pz);
        if (anim != null && durum == Durum.Oyun) anim.SetBool("Kosuyor", false);
        if (Random.value < dt * 10f && durum == Durum.Oyun)
            KivilcimAt(makara.position + Vector3.up * 0.12f, mFener, 1, 1.2f, 0.04f, true, 0.25f);   // makara kıvılcımı
    }

    // ================================================================ ekran: boss can çubuğu (YeniHud çağırır)
    void MaceraHud(float k, float W)
    {
        if (medineYolda) MedineBalonu();
        if (!BossCanli || durum != Durum.Oyun) return;
        float gen = 330 * k, yuk = 54 * k;
        Rect r = new Rect((W - gen) / 2f, 96 * k, gen, yuk);
        DuzKutu(r, new Color(0.25f, 0.08f, 0.04f, 0.75f));
        var st = new GUIStyle(yazi) { fontSize = Mathf.RoundToInt(18 * k), alignment = TextAnchor.UpperCenter };
        Kenarli(new Rect(r.x, r.y + 3 * k, r.width, 24 * k), "KIZGIN AYI", st, new Color(1f, 0.75f, 0.6f), KOYU, 1.5f * k);
        float kg = (gen - 40 * k) / BOSS_CAN;
        for (int i = 0; i < BOSS_CAN; i++)
        {
            Rect c = new Rect(r.x + 20 * k + i * kg + 3 * k, r.y + 30 * k, kg - 6 * k, 16 * k);
            DuzKutu(c, i < bossCan ? new Color(0.9f, 0.18f, 0.12f) : new Color(0.3f, 0.3f, 0.3f, 0.8f));
        }
    }

    // ================================================================ kodlar_80: macerada Ali Baba ve Medine
    bool ormanciMacera, medineYolda, aliBabaKatildi;
    float ormanciMaceraBas, ormanciDurduZaman;
    Transform ormanciVagon, ormanciMakara;
    Transform[] ormanciTeker;

    // Köprü/rampa yüksekliği (teleferik halatı hariç): Ali Baba ve Medine engelin/köprünün içinde kalmasın
    float PlatformZemin(float x, float z)
    {
        float y = 0f;
        foreach (var p in platformlar)
        {
            if (Mathf.Abs(x - p.x) > 0.8f || z < p.z0 || z > p.z1) continue;
            float h = z < p.zr ? p.h * (z - p.z0) / (p.zr - p.z0) : p.h;
            if (h > y) y = h;
        }
        return y;
    }

    // Bakış yönünü kameraya doğru biraz çevirir (yakalama sahnesinde yüzler görünsün)
    Vector3 KameraYaDon(Vector3 bak, float x, float z, float agirlik)
    {
        if (kam == null || bak.sqrMagnitude < 0.0001f) return bak;
        var kp = kam.transform.position;
        var kamYon = new Vector3(kp.x - x, 0, kp.z - z);
        if (kamYon.sqrMagnitude < 0.01f) return bak;
        return Vector3.Slerp(bak.normalized, kamYon.normalized, agirlik);
    }

    // Vagonda kendi vagonuyla, teleferikte yandaki halatta Ali Baba bir süre kovalar, sonra geride kalır
    void AliBabaMacera(float dt)
    {
        if (ormanci == null) return;
        bool vagonda = VagondaMi, halatta = TeleferikteMi && py > 1.5f;
        if (durum != Durum.Oyun || !(vagonda || halatta))
        {
            if (ormanciMacera) AliBabaMaceraBitir(durum == Durum.Oyun);
            return;
        }
        if (!ormanciMacera)
        {
            if (aliBabaKatildi) return;
            aliBabaKatildi = true;
            ormanciMacera = true;
            ormanciMaceraBas = Time.time;
            ormanciX = px; ormanciZ = pz - 12f;
            ormanci.gameObject.SetActive(true);
            Cal(sDuduk, 0.5f, 1.1f);
            Duyur(vagonda ? "ALİ BABA VAGONLA PEŞİNDE!" : "ALİ BABA YANDAKİ HALATTA!", new Color(1f, 0.85f, 0.6f));
        }
        float gecen = Time.time - ormanciMaceraBas;
        float arka = gecen < 7f ? 3.2f + Mathf.Sin(gecen * 2.5f) * 0.6f : 3.2f + (gecen - 7f) * 6f;
        int yanSerit = serit <= 0 ? serit + 1 : serit - 1;
        ormanciX = Mathf.Lerp(ormanciX, yanSerit * SERIT, Mathf.Min(1f, dt * 3f));
        ormanciZ = Mathf.Lerp(ormanciZ, pz - arka, Mathf.Min(1f, dt * 4f));
        if (arka > 28f) { AliBabaMaceraBitir(true); return; }
        float y = halatta ? TeleferikZemin(ormanciZ) : VAGON_TABAN;   // kodlar_88: vagonun tabanında durur
        ormanci.position = new Vector3(ormanciX, y, ormanciZ);
        oModel.localRotation = Quaternion.Slerp(oModel.localRotation, Quaternion.identity, Mathf.Min(1f, dt * 8f));
        oModel.localPosition = Vector3.zero;
        if (oAnim != null) { oAnim.SetBool("Kosuyor", false); oAnim.speed = 1f; }
        else if (oSagKol != null) oSagKol.localRotation = Quaternion.Euler(-150f + Mathf.Sin(Time.time * 12f) * 20f, 0, 0);   // yumruk sallar

        if (vagonda)
        {
            if (ormanciVagon == null) ormanciVagon = VagonGovdesi("AliBabaVagonu", out ormanciTeker);
            ormanciVagon.gameObject.SetActive(true);
            ormanciVagon.position = new Vector3(ormanciX, 0, ormanciZ);
            foreach (var w in ormanciTeker) w.Rotate(hiz * dt / 0.17f * Mathf.Rad2Deg, 0, 0, Space.Self);
        }
        else if (ormanciVagon != null) ormanciVagon.gameObject.SetActive(false);
        if (halatta)
        {
            if (ormanciMakara == null)
            {
                ormanciMakara = new GameObject("AliBabaMakara").transform;
                Parca(PrimitiveType.Cylinder, ormanciMakara, new Vector3(0, 0.12f, 0), new Vector3(0.26f, 0.05f, 0.26f), mRay, new Vector3(0, 0, 90));
                Parca(PrimitiveType.Cube, ormanciMakara, new Vector3(0, -0.15f, 0), new Vector3(0.06f, 0.45f, 0.06f), mPasKoyu);
                Parca(PrimitiveType.Cube, ormanciMakara, new Vector3(0, -0.38f, 0), new Vector3(0.7f, 0.06f, 0.06f), mPasKoyu);
            }
            ormanciMakara.gameObject.SetActive(true);
            ormanciMakara.position = new Vector3(ormanciX, y + 2.15f - 0.12f, ormanciZ);
        }
        else if (ormanciMakara != null) ormanciMakara.gameObject.SetActive(false);
    }

    void AliBabaMaceraBitir(bool gizle)
    {
        if (ormanciVagon != null) ormanciVagon.gameObject.SetActive(false);
        if (ormanciMakara != null) ormanciMakara.gameObject.SetActive(false);
        if (!ormanciMacera) return;
        ormanciMacera = false;
        if (gizle && ormanci != null)
        {
            ormanciDurum = OrmanciDurum.Gizli;
            ormanci.gameObject.SetActive(false);
        }
    }

    // Ayı yenilince Medine yolun kenarında el sallayıp tebrik eder (oyuncu yanından geçer)
    void MedineYoldaTebrik(string soz)
    {
        if (medine == null || durum != Durum.Oyun) return;
        medineYolda = true;
        medineTebrik = true;
        medineX = (bossX >= 0f ? -1f : 1f) * 3.3f;   // ayının devrildiği tarafın karşısında
        medineZ = pz + Mathf.Clamp(hiz * 2.2f, 26f, 45f);
        medineSoz = soz;
        medineDurum = MedineDurum.Kiziyor;
        medineGeldi = Time.time;
        medine.gameObject.SetActive(true);
        medine.position = new Vector3(medineX, 0, medineZ);
        if (mAnim != null) { mAnim.SetBool("Kosuyor", false); mAnim.SetBool("Kiziyor", false); }
    }

    void MedineYolKenari(float dt)
    {
        if (!medineYolda || medine == null) return;
        if (durum != Durum.Oyun)
        {
            // çarptıysa yakalama sahnesine geçilir: o sahneyi Bitir() hazırladı, ona dokunma
            medineYolda = false;
            if (durum != Durum.Bitti) { medineDurum = MedineDurum.Gizli; medine.gameObject.SetActive(false); }
            else if (medineDurum == MedineDurum.Kiziyor && medineTebrik) { medineDurum = MedineDurum.Gizli; medine.gameObject.SetActive(false); }
            return;
        }
        if (medineZ < pz - 4f)
        {
            medineYolda = false;
            medineDurum = MedineDurum.Gizli;
            medine.gameObject.SetActive(false);
            return;
        }
        medine.position = new Vector3(medineX, 0, medineZ);
        var bak = new Vector3(px - medineX, 0, pz - medineZ);
        if (bak.sqrMagnitude > 0.01f) mModel.localRotation = Quaternion.Slerp(mModel.localRotation, Quaternion.LookRotation(bak), Mathf.Min(1f, dt * 8f));
    }
}
