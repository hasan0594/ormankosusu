using System.Collections.Generic;
using UnityEngine;

// Orman Koşusu ayarları.
// Bu dosyayı elle doldurmanız gerekmez: Unity'nin üst menüsündeki
// "Orman Koşusu > Kurulumu Yap" komutu her şeyi otomatik doldurur.
[CreateAssetMenu(fileName = "OrmanAyarlar", menuName = "Orman Koşusu/Ayarlar")]
public class OrmanAyarlar : ScriptableObject
{
    [Header("Orman paketinden bulunan modeller")]
    public List<GameObject> agaclar = new List<GameObject>();
    public List<GameObject> bitkiler = new List<GameObject>();
    public List<GameObject> kayalar = new List<GameObject>();
    public List<GameObject> kutukler = new List<GameObject>();

    [Header("Bekçi karakteri (Mixamo, kurulum doldurur)")]
    public GameObject karakter;
    [Tooltip("Oyunda seçilebilen bütün karakterler (kurulum doldurur)")] public List<GameObject> karakterler = new List<GameObject>();
    public List<string> karakterAdlari = new List<string>();
    public RuntimeAnimatorController karakterKontrol;
    public bool kaymaAnimasyonuVar;
    [Tooltip("Her karakterin kendi animasyon kontrolü; karakterler listesiyle aynı sırada (kurulum doldurur)")]
    public List<RuntimeAnimatorController> karakterKontroller = new List<RuntimeAnimatorController>();
    public List<bool> karakterKaymaVar = new List<bool>();

    [System.Serializable]
    public class BasAyari
    {
        [Tooltip("Seçim ekranında görünen karakter adı (büyük/küçük harf fark etmez)")] public string karakterAdi;
        [Tooltip("Başı kaç derece yukarı kaldırsın (eksi değer aşağı indirir)")] [Range(-40, 40)] public float basYukari = 12f;
    }
    [Header("Karakterlerin baş açısı")]
    [Tooltip("Başı fazla aşağı bakan karakterler için. Listeye karakter ekleyip açıyı ayarlayabilirsiniz.")]
    public List<BasAyari> basAyarlari = new List<BasAyari> { new BasAyari { karakterAdi = "NEZAKET", basYukari = 12f } };

    [Header("Orman paketinin malzemeleri ve uyumlu kopyaları (kurulum doldurur)")]
    public List<Material> donusKaynak = new List<Material>();
    public List<Material> donusHedef = new List<Material>();

    [Header("Malzemeler (kurulum oluşturur)")]
    public Material yol;
    public Material cimen;
    public Material kabuk;
    public Material kaya;
    public Material yaprak;
    public Material elma;
    public Material kiyafet;
    public Material pantolon;
    public Material ten;
    public Material sapka;
    public Material canta;
    public Material miknatis;
    public Material kalkan;

    [Header("Görünüm")]
    [Tooltip("Açık: mavi gökyüzü, canlı renkler, çizgi film ağaçları, süsler ve parıltılar. Kapalı: eski sisli gerçekçi görünüm.")]
    public bool canliGorunum = true;
    [Tooltip("Sisin başladığı mesafe")] public float sisBaslangic = 35f;
    [Tooltip("Her şeyin sise karıştığı mesafe")] public float sisBitis = 200f;
    [Tooltip("Renk canlılığı (-100 ile 100)")] public float renkCanliligi = 18f;
    [Tooltip("Güneş ışığı gücü")] public float gunesGucu = 1.6f;

    [Tooltip("Kameranın bekçiye uzaklığı (küçük = daha yakın, 1 = eski hali)")] [Range(0.3f, 1.5f)] public float kameraMesafesi = 0.6f;
    [Tooltip("Oyun sırasında kameranın yüksekliği (1 = eski hali, büyüdükçe daha yukarıdan bakar)")] [Range(0.8f, 2.5f)] public float kameraYuksekligi = 1.5f;
    [Tooltip("Karakterlerin ayakları gömülüyorsa büyüt, havada duruyorlarsa küçült (metre)")] [Range(-0.1f, 0.2f)] public float ayakYuksekligi = 0.05f;

    [Header("Ses")]
    [Range(0, 1)] public float sesSeviyesi = 0.8f;
    [Tooltip("Müzik sesi (0 = kapalı)")] [Range(0, 1)] public float muzikSeviyesi = 0.45f;

    [Header("Oyun")]
    [Tooltip("Başlangıç hızı (metre/saniye)")] public float baslangicHizi = 12f;
    [Tooltip("En yüksek hız (metre/saniye)")] public float enYuksekHiz = 30f;
    [Tooltip("Yol kenarındaki ağaç sıklığı")] [Range(4, 30)] public int agacSikligi = 14;

    [Tooltip("Oyuncuyu kovalayan ormancı")] public bool ormanciVar = true;
    [Tooltip("Karakter klasöründeki ORMANCI modeli (kurulum doldurur; boşsa kodla yapılmış ormancı kullanılır)")] public GameObject ormanciModel;
    public RuntimeAnimatorController ormanciKontrol;
    [Tooltip("Ali Baba'nın eşi Medine: yakalanınca gelip Ali Baba'ya kızar")] public bool medineVar = true;
    [Tooltip("Karakter klasöründeki MEDİNE modeli (kurulum doldurur)")] public GameObject medineModel;
    public RuntimeAnimatorController medineKontrol;
    public bool medineKizmaVar;
    [Tooltip("Medine'nin konuşma balonunda söyleyeceği sözler (her seferinde biri rastgele seçilir)")]
    public List<string> medineSozleri = new List<string>
    {
        "ALİ! ÇOCUKLARI RAHAT BIRAK!",
    };
    [Tooltip("Etap bitince Medine'nin tebrik sözleri (her seferinde biri rastgele seçilir)")]
    public List<string> medineTebrikSozleri = new List<string>
    {
        "AFERİN! ÇOK GÜZEL KOŞTUN!",
        "BRAVO! HARİKASIN!",
        "TEBRİKLER! ETABI GEÇTİN!",
    };

    [Header("Yeni engeller")]
    [Tooltip("Dere çıkma ihtimali (0 = hiç)")] [Range(0, 0.5f)] public float dereSikligi = 0.12f;
    [Tooltip("Düşen kozalak ihtimali (0 = hiç)")] [Range(0, 0.6f)] public float kozalakSikligi = 0.2f;
    [Tooltip("Ayı çıkma ihtimali (0 = hiç)")] [Range(0, 0.5f)] public float ayiSikligi = 0.1f;
}
