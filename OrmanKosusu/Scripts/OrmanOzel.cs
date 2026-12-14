using System.Collections.Generic;
using UnityEngine;

// ORMAN KOŞUSU - kodlar_92: ÖZEL BÖLÜM "Ali Baba'nın Kaçışı"
//  - İlk 5 etabı bitirince açılır (ETAPLAR ekranında 9. kart).
//  - Hangi karakter seçili olursa olsun koşan ALİ BABA'dır, onu MEDİNE kovalar.
//  - Bu bölümde para, tecrübe ve skor İKİ KAT sayılır.
//  - Bölüm bitince HASAN, NEZAKET ve ERHAN koşup gelir, zıplayarak tebrik eder.
//  - Özel bölüm etap sırasını bozmaz: sonra oyuncu kaldığı etaptan devam eder.
public partial class OrmanOyunu
{
    const int OZEL_ACILMA = 5;   // kaç etap bitince açılır

    bool AliBabaBolumu => Etapta && AktifEtap.aliBaba;
    bool OzelBolumAcik => PlayerPrefs.GetInt("etap_acik", 0) >= OZEL_ACILMA || EtapYildizi(OZEL_ACILMA - 1) > 0;
    int OzelKat => AliBabaBolumu ? 2 : 1;
    string EtapBasligi => AliBabaBolumu ? "ÖZEL BÖLÜM" : "ETAP " + (etapNo + 1);

    // özel bölüm bitince ya da ondan çıkınca dönülecek normal etap
    int KaldigiEtap
    {
        get
        {
            int s = PlayerPrefs.GetInt("son_etap", 0);
            if (etaplar == null || s < 0 || s >= etaplar.Length || etaplar[s].aliBaba) return Mathf.Clamp(AcikEtap, 0, OZEL_ACILMA);
            return s;
        }
    }

    // etap bitince "SONRAKİ" düğmesinin götüreceği etap (-1: sonsuz koşu)
    int SonrakiEtap()
    {
        if (AliBabaBolumu) return KaldigiEtap;
        int n = etapNo + 1;
        while (n < etaplar.Length && etaplar[n].aliBaba) n++;   // özel bölüm sırada atlanır, kendi kartından girilir
        return n < etaplar.Length ? n : -1;
    }

    // ---------------------------------------------------------------- koşan: Ali Baba
    bool aliBabaOyuncu;

    void OzelKarakterAyarla()
    {
        bool iste = AliBabaBolumu && ayar.ormanciModel != null && ayar.ormanciKontrol != null;
        if (iste != aliBabaOyuncu)
        {
            aliBabaOyuncu = iste;
            if (bekci != null) KarakterYukle();
        }
        KovalayanMedine(AliBabaBolumu);
    }

    // ---------------------------------------------------------------- kovalayan: Medine
    GameObject mkGo;
    Animator mkAnim, aliAnim;
    AyakTutucu mkAyak, aliAyak;
    Transform aliBas, aliBoyun;
    bool kovalayanMedineAktif;

    void KovalayanMedineKur()
    {
        if (ormanci == null || oModel == null || ayar.medineModel == null || ayar.medineKontrol == null) return;
        var tut = new GameObject("MedineKovalar").transform;
        tut.SetParent(oModel, false);
        float s = Mathf.Max(0.01f, oModel.localScale.x);
        tut.localScale = Vector3.one / s;   // kodla yapılmış Ali Baba küçültülmüşse Medine küçülmesin
        var k = Instantiate(ayar.medineModel, tut);
        k.transform.localPosition = Vector3.zero;
        k.transform.localRotation = Quaternion.identity;
        PembeleriTemizle(k);
        KarakteriBoyutla(k, 1.7f);
        mkAnim = k.GetComponentInChildren<Animator>();
        if (mkAnim == null) mkAnim = k.AddComponent<Animator>();
        mkAnim.runtimeAnimatorController = ayar.medineKontrol;
        mkAnim.applyRootMotion = false;
        mkAnim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        foreach (var r in k.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.updateWhenOffscreen = true;
        mkAyak = new AyakTutucu(k, mkAnim, 1.7f, ayar.ayakYuksekligi);
        mkGo = tut.gameObject;
        mkGo.SetActive(false);
        aliAnim = oAnim; aliAyak = oAyak; aliBas = oBasKemik; aliBoyun = oBoyunKemik;
    }

    void KovalayanMedine(bool aktif)
    {
        if (ormanci == null || mkGo == null || aktif == kovalayanMedineAktif) return;
        kovalayanMedineAktif = aktif;
        foreach (Transform c in oModel) c.gameObject.SetActive(aktif ? c.gameObject == mkGo : c.gameObject != mkGo);
        oAnim = aktif ? mkAnim : aliAnim;
        oAyak = aktif ? mkAyak : aliAyak;
        oBasKemik = aktif ? null : aliBas;      // Medine'nin başı kızarken serbest kalsın
        oBoyunKemik = aktif ? null : aliBoyun;
    }

    // ---------------------------------------------------------------- bitişte tebrik edenler: Hasan, Nezaket, Erhan
    class Tebrikci { public Transform t, model; public Animator a; public float x, z, ox, oz, sonraki; public bool geldi; public string ad; }
    readonly List<Tebrikci> tebrikciler = new List<Tebrikci>();
    float tebrikBas;
    static readonly string[] TEBRIK_ADLARI = { "HASAN", "NEZAKET", "ERHAN" };
    static readonly Vector2[] TEBRIK_YERI = { new Vector2(-1.35f, 0.8f), new Vector2(1.35f, 0.8f), new Vector2(2.6f, 1.9f) };

    static string AdKok(string s) => (s ?? "").Trim().ToUpperInvariant().Replace('İ', 'I');

    void TebrikcileriGetir()
    {
        TebrikcileriTemizle();
        tebrikBas = Time.time;
        for (int n = 0; n < TEBRIK_ADLARI.Length; n++)
        {
            int i = karakterAdListesi.FindIndex(a => AdKok(a).Contains(AdKok(TEBRIK_ADLARI[n])));
            if (i < 0 || i >= karakterListesi.Count || karakterListesi[i] == null) continue;
            var tb = new Tebrikci { ad = TEBRIK_ADLARI[n] };
            tb.t = new GameObject("Tebrik_" + tb.ad).transform;
            tb.model = new GameObject("Model").transform;
            tb.model.SetParent(tb.t, false);
            var k = Instantiate(karakterListesi[i], tb.model);
            k.transform.localPosition = Vector3.zero;
            k.transform.localRotation = Quaternion.identity;
            PembeleriTemizle(k);
            KarakteriBoyutla(k, 1.8f);
            tb.a = k.GetComponentInChildren<Animator>();
            if (tb.a == null) tb.a = k.AddComponent<Animator>();
            tb.a.runtimeAnimatorController = i < kontrolListesi.Count && kontrolListesi[i] != null ? kontrolListesi[i] : ayar.karakterKontrol;
            tb.a.applyRootMotion = false;
            tb.a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (var r in k.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.updateWhenOffscreen = true;
            tb.ox = TEBRIK_YERI[n].x * (serit > 0 ? -1f : 1f);
            tb.oz = TEBRIK_YERI[n].y;
            tb.x = px + tb.ox * 1.6f; tb.z = pz + 15f + n * 1.5f;   // ileriden koşarak gelirler
            tb.sonraki = Time.time + 0.4f + n * 0.25f;
            tb.t.position = new Vector3(tb.x, 0, tb.z);
            tebrikciler.Add(tb);
        }
        if (tebrikciler.Count > 0) Duyur("TEBRİKLER ALİ BABA!", SARI);
    }

    void TebrikcileriTemizle()
    {
        foreach (var tb in tebrikciler) if (tb.t != null) Destroy(tb.t.gameObject);
        tebrikciler.Clear();
    }

    void TebrikcileriIlerlet(float dt)
    {
        if (tebrikciler.Count == 0) return;
        if (durum != Durum.EtapBitti) { TebrikcileriTemizle(); return; }
        foreach (var tb in tebrikciler)
        {
            if (tb.t == null) continue;
            Vector3 hedef = new Vector3(px + tb.ox, 0, pz + tb.oz);
            Vector3 simdi = new Vector3(tb.x, 0, tb.z);
            Vector3 fark = hedef - simdi;
            Quaternion yon = tb.model.localRotation;
            if (!tb.geldi)
            {
                float adim = 8.5f * dt;
                if (fark.magnitude <= adim) { simdi = hedef; tb.geldi = true; tb.sonraki = Time.time + 0.2f; }
                else simdi += fark.normalized * adim;
                if (fark.sqrMagnitude > 0.001f) yon = Quaternion.LookRotation(new Vector3(fark.x, 0, fark.z));
                tb.a.SetBool("Kosuyor", true);
            }
            else
            {
                simdi = Vector3.Lerp(simdi, hedef, Mathf.Min(1f, dt * 6f));
                Vector3 bak = new Vector3(px - simdi.x, 0, pz - 2.5f - simdi.z);   // oyuncuya ve kameraya döner
                if (bak.sqrMagnitude > 0.001f) yon = Quaternion.LookRotation(bak);
                tb.a.SetBool("Kosuyor", false);
                if (Time.time >= tb.sonraki)   // sevinçten zıplar
                {
                    tb.a.SetTrigger("Zipla");
                    tb.sonraki = Time.time + Random.Range(1.1f, 1.7f);
                    if (Canli) KivilcimAt(new Vector3(simdi.x, 2.1f, simdi.z), mKivilcim, 5, 2f, 0.08f, true, 0.5f);
                }
            }
            tb.x = simdi.x; tb.z = simdi.z;
            tb.t.position = new Vector3(tb.x, PlatformZemin(tb.x, tb.z), tb.z);
            tb.model.localRotation = Quaternion.Slerp(tb.model.localRotation, yon, Mathf.Min(1f, dt * 8f));
        }
    }

    // ---------------------------------------------------------------- konuşma balonları
    void OzelBalonlar()
    {
        if (!AliBabaBolumu) return;
        if (durum == Durum.EtapBitti && tebrikciler.Count > 0)
        {
            var orta = tebrikciler[0];
            if (orta.geldi && orta.t != null) KonusmaBalonu(orta.t.position + Vector3.up * 2.35f, "TEBRİKLER ALİ BABA! HARİKA KAÇTIN!", new Color(0.08f, 0.45f, 0.1f));
        }
        else if (durum == Durum.Bitti && kovalayanMedineAktif && ormanciDurum == OrmanciDurum.Durdu && ormanci != null)
            KonusmaBalonu(ormanci.position + Vector3.up * 2.25f, "ALİ! KAÇMAK YOK, EVE GİDİYORUZ!", new Color(0.55f, 0.08f, 0.05f));
    }

    void KonusmaBalonu(Vector3 dunya, string soz, Color renk)
    {
        if (kam == null) return;
        Vector3 ekran = kam.WorldToScreenPoint(dunya);
        if (ekran.z <= 0) return;
        float k = stilK;
        var st = new GUIStyle(yazi) { fontSize = Mathf.RoundToInt(22 * k), wordWrap = true };
        st.normal.textColor = renk;
        float gen = 300 * k;
        float yuk = st.CalcHeight(new GUIContent(soz), gen - 28 * k) + 26 * k;
        float x = Mathf.Clamp(ekran.x - guiAlan.x - gen / 2, 8, guiAlan.width - gen - 8);
        float y = Mathf.Clamp(Screen.height - ekran.y - guiAlan.y - yuk - 18 * k, 8, guiAlan.height - yuk - 8);
        GUI.Box(new Rect(x, y, gen, yuk), GUIContent.none, balon);
        GUI.DrawTexture(new Rect(x + gen / 2 - 12 * k, y + yuk - 3 * k, 24 * k, 20 * k), tBalonKuyruk);
        GUI.Label(new Rect(x + 14 * k, y + 10 * k, gen - 28 * k, yuk - 20 * k), soz, st);
    }
}
