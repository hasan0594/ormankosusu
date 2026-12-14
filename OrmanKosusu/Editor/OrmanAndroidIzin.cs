#if UNITY_ANDROID
using System.IO;
using UnityEditor.Android;

// Telefonda oyunun kendi güncellemesini kurabilmesi için Android'e "uygulama yükleme isteği" iznini ekler.
// (APK yapılırken Unity'nin hazırladığı Android projesine kendiliğinden eklenir; elle bir şey yapmak gerekmez.)
public class OrmanAndroidIzin : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 10;

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string dosya = Path.Combine(path, "src", "main", "AndroidManifest.xml");
        if (!File.Exists(dosya)) return;
        string s = File.ReadAllText(dosya);
        if (s.Contains("REQUEST_INSTALL_PACKAGES")) return;
        int i = s.IndexOf("<application");
        if (i < 0) return;
        s = s.Insert(i, "<uses-permission android:name=\"android.permission.REQUEST_INSTALL_PACKAGES\" />\n  ");
        File.WriteAllText(dosya, s);
    }
}
#endif
