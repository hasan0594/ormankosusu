using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

// ORMAN KOŞUSU - kodlar_60: telefonda kendi kendini güncelleme
//  * Açılışta GitHub'daki en son sürümü (Releases) kontrol eder: github.com/hasan0594/ormankosusu
//  * Daha yeni sürüm varsa menüde "YENİ SÜRÜM VAR - GÜNCELLE" düğmesi çıkar
//  * Basınca APK'yı telefonun İndirilenler klasörüne indirir (bildirimde ilerleme görünür), bitince kurulum ekranını açar
//  * İlk seferde Android "bu kaynaktan uygulama yüklemeye izin ver" ister: izin verip tekrar GÜNCELLE'ye basılır
// Yeni sürüm çıkarmak: Unity'de "Orman Koşusu > Yeni Sürüm Numarası Ver", Build (OrmanKosusu.apk),
// sonra GitHub'da Releases > yeni release: etiket v1.2 gibi (sürüm numarasıyla aynı), APK dosyasını ekle, Publish.
public partial class OrmanOyunu
{
    const string GITHUB_SAHIP = "hasan0594";
    const string GITHUB_DEPO = "ormankosusu";

    [System.Serializable] class GhDosya { public string name; public string browser_download_url; }
    [System.Serializable] class GhSurum { public string tag_name; public GhDosya[] assets; }

    string yeniSurum = "", yeniApkAdresi = "";
    long indirmeNo = -1;
    float indirmeOran = -1f, sonIndirmeBakis;
    string guncelleMesaj = "";
    float guncelleMesajZaman = -10f;

    static bool AndroidMi => Application.platform == RuntimePlatform.Android;
    bool GuncellemeVar => yeniSurum.Length > 0 && yeniApkAdresi.Length > 0;

    void GuncelleKur()
    {
        if (AndroidMi) StartCoroutine(SurumKontrol(false));
    }

    bool kontrolEdiliyor;

    // elle = AYARLAR'daki düğmeden: sonucu ekrana yazar
    IEnumerator SurumKontrol(bool elle)
    {
        if (kontrolEdiliyor) yield break;
        kontrolEdiliyor = true;
        if (!elle) yield return new WaitForSeconds(2f);
        string adres = "https://api.github.com/repos/" + GITHUB_SAHIP + "/" + GITHUB_DEPO + "/releases/latest";
        using (var istek = UnityWebRequest.Get(adres))
        {
            istek.SetRequestHeader("User-Agent", "OrmanKosusu");
            istek.SetRequestHeader("Accept", "application/vnd.github+json");
            istek.timeout = 15;
            yield return istek.SendWebRequest();
            kontrolEdiliyor = false;
            if (istek.result != UnityWebRequest.Result.Success)
            {
                if (elle) GuncelleMesaji(istek.responseCode == 404 ? "GITHUB'DA YAYINLANMIŞ SÜRÜM BULUNAMADI (" + GITHUB_DEPO + ")" : "İNTERNETE / GITHUB'A ULAŞILAMADI");
                yield break;
            }
            GhSurum s = null;
            try { s = JsonUtility.FromJson<GhSurum>(istek.downloadHandler.text); } catch { s = null; }
            if (s == null || string.IsNullOrEmpty(s.tag_name) || s.assets == null) { if (elle) GuncelleMesaji("SÜRÜM BİLGİSİ OKUNAMADI"); yield break; }
            string apk = "";
            foreach (var d in s.assets)
                if (d != null && !string.IsNullOrEmpty(d.name) && d.name.ToLowerInvariant().EndsWith(".apk")) { apk = d.browser_download_url; break; }
            string etiket = s.tag_name.Trim().TrimStart('v', 'V');
            if (apk.Length > 0 && SurumBuyuk(etiket, Application.version))
            {
                yeniSurum = etiket; yeniApkAdresi = apk;
                Duyur("YENİ SÜRÜM VAR: " + etiket, new Color(0.6f, 1f, 0.6f));
            }
            else if (elle) GuncelleMesaji(apk.Length == 0 ? "GITHUB'DAKİ " + s.tag_name + " SÜRÜMÜNDE APK YOK" : "EN SON SÜRÜMDESİN (" + Application.version + ", GitHub: " + s.tag_name + ")");
        }
    }

    // "1.10" > "1.9" gibi sayı sayı karşılaştırır
    static bool SurumBuyuk(string a, string b)
    {
        var x = a.Split('.'); var y = (b ?? "0").Split('.');
        for (int i = 0; i < Mathf.Max(x.Length, y.Length); i++)
        {
            int p = 0, q = 0;
            if (i < x.Length) int.TryParse(x[i], out p);
            if (i < y.Length) int.TryParse(y[i], out q);
            if (p != q) return p > q;
        }
        return false;
    }

    void GuncelleMesaji(string m) { guncelleMesaj = m; guncelleMesajZaman = Time.unscaledTime; }

    // ================================================================ indirme ve kurulum (Android)
    void GuncellemeyiBaslat()
    {
        if (!AndroidMi || !GuncellemeVar || indirmeNo >= 0) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var oyuncu = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var etkinlik = oyuncu.GetStatic<AndroidJavaObject>("currentActivity"))
            {
                // önce "bilinmeyen kaynaklardan yükleme" izni
                using (var pm = etkinlik.Call<AndroidJavaObject>("getPackageManager"))
                {
                    if (!pm.Call<bool>("canRequestPackageInstalls"))
                    {
                        using (var uri = new AndroidJavaClass("android.net.Uri"))
                        using (var paket = uri.CallStatic<AndroidJavaObject>("parse", "package:" + Application.identifier))
                        using (var niyet = new AndroidJavaObject("android.content.Intent", "android.settings.MANAGE_UNKNOWN_APP_SOURCES", paket))
                            etkinlik.Call("startActivity", niyet);
                        GuncelleMesaji("İZİN VERİP GERİ DÖNÜN, SONRA TEKRAR GÜNCELLE'YE BASIN");
                        return;
                    }
                }
                using (var dm = etkinlik.Call<AndroidJavaObject>("getSystemService", "download"))
                using (var uri = new AndroidJavaClass("android.net.Uri"))
                using (var adres = uri.CallStatic<AndroidJavaObject>("parse", yeniApkAdresi))
                using (var istek = new AndroidJavaObject("android.app.DownloadManager$Request", adres))
                {
                    istek.Call<AndroidJavaObject>("setMimeType", "application/vnd.android.package-archive");
                    istek.Call<AndroidJavaObject>("setNotificationVisibility", 1);   // indirirken ve bitince bildirim
                    istek.Call<AndroidJavaObject>("setDestinationInExternalPublicDir", "Download", "OrmanKosusu_" + yeniSurum + ".apk");
                    indirmeNo = dm.Call<long>("enqueue", istek);
                }
            }
            indirmeOran = 0f;
            GuncelleMesaji("İNDİRİLİYOR...");
        }
        catch (System.Exception e)
        {
            indirmeNo = -1;
            Debug.LogWarning("Orman Koşusu: güncelleme başlatılamadı: " + e.Message);
            GuncelleMesaji("GÜNCELLEME BAŞLATILAMADI");
        }
#endif
    }

    void GuncelleIlerlet()
    {
        if (indirmeNo < 0 || Time.unscaledTime - sonIndirmeBakis < 0.5f) return;
        sonIndirmeBakis = Time.unscaledTime;
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var oyuncu = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var etkinlik = oyuncu.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var dm = etkinlik.Call<AndroidJavaObject>("getSystemService", "download"))
            using (var sorgu = new AndroidJavaObject("android.app.DownloadManager$Query"))
            {
                sorgu.Call<AndroidJavaObject>("setFilterById", new long[] { indirmeNo });
                int durumKod = 0; long inen = 0, toplam = 0;
                using (var imlec = dm.Call<AndroidJavaObject>("query", sorgu))
                {
                    if (imlec != null && imlec.Call<bool>("moveToFirst"))
                    {
                        durumKod = imlec.Call<int>("getInt", imlec.Call<int>("getColumnIndex", "status"));
                        inen = imlec.Call<long>("getLong", imlec.Call<int>("getColumnIndex", "bytes_so_far"));
                        toplam = imlec.Call<long>("getLong", imlec.Call<int>("getColumnIndex", "total_size"));
                    }
                    if (imlec != null) imlec.Call("close");
                }
                if (toplam > 0) indirmeOran = Mathf.Clamp01(inen / (float)toplam);
                if (durumKod == 16) { indirmeNo = -1; indirmeOran = -1f; GuncelleMesaji("İNDİRME BAŞARISIZ, TEKRAR DENEYİN"); return; }
                if (durumKod != 8) return;   // 8: tamamlandı
                using (var apk = dm.Call<AndroidJavaObject>("getUriForDownloadedFile", indirmeNo))
                using (var niyet = new AndroidJavaObject("android.content.Intent", "android.intent.action.VIEW"))
                {
                    niyet.Call<AndroidJavaObject>("setDataAndType", apk, "application/vnd.android.package-archive");
                    niyet.Call<AndroidJavaObject>("addFlags", 0x10000000 | 0x00000001);   // yeni görev + okuma izni
                    etkinlik.Call("startActivity", niyet);
                }
                indirmeNo = -1; indirmeOran = -1f;
                GuncelleMesaji("KURULUM EKRANINDA 'GÜNCELLE' DEYİN");
            }
        }
        catch (System.Exception e)
        {
            indirmeNo = -1; indirmeOran = -1f;
            Debug.LogWarning("Orman Koşusu: güncelleme kurulamadı: " + e.Message);
            GuncelleMesaji("KURULUM AÇILAMADI");
        }
#endif
    }

    // Menüde, FOTOĞRAF düğmesinin altında
    void GuncelleHud(float k, float W, float H)
    {
        if (durum != Durum.Menu || fotoGizle) return;
        float gen = Mathf.Min(W - 28 * k, 380 * k);
        Rect r = new Rect(W - 14 * k - gen, 80 * k, gen, 64 * k);
        if (GuncellemeVar)
        {
            string yz = indirmeNo >= 0 ? "İNDİRİLİYOR  %" + Mathf.RoundToInt(Mathf.Max(0f, indirmeOran) * 100) : "YENİ SÜRÜM " + yeniSurum + " - GÜNCELLE";
            var st = new GUIStyle(dugme) { fontSize = Mathf.RoundToInt(22 * k * (indirmeNo >= 0 ? 1f : 1f + 0.04f * Mathf.Sin(Time.unscaledTime * 6f))) };
            if (GUI.Button(r, yz, Sigdir(st, yz, r.width - 30 * k))) GuncellemeyiBaslat();
            r.y += r.height + 6 * k;
        }
        if (Time.unscaledTime - guncelleMesajZaman < 7f && guncelleMesaj.Length > 0)
        {
            var ms = new GUIStyle(yazi) { fontSize = Mathf.RoundToInt(18 * k), wordWrap = true };
            Rect mr = new Rect(r.x, r.y, r.width, 56 * k);
            DuzKutu(mr, new Color(0.02f, 0.12f, 0.18f, 0.75f));
            Kenarli(mr, guncelleMesaj, ms, Color.white, KOYU, 1.5f * k);
        }
    }
}
