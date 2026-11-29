using System;
using System.IO;
using UnityEngine;

namespace Kaos.Settings
{
    /// <summary>
    /// Ayarları JSON dosyasına yazar / okur (F10.3). Dosya yoksa ya da bozuksa varsayılan ayarlar döner (oyun açılmaya devam eder).
    /// Yazma önce geçici dosyaya yapılır, sonra yerine konur: yarım yazılmış dosya kalmaz.
    /// </summary>
    public static class SettingsStore
    {
        public const string FileName = "settings.json";

        /// <summary>Varsayılan yol: kullanıcının kalıcı veri klasörü (Windows'ta AppData\LocalLow\...).</summary>
        public static string DefaultPath => Path.Combine(Application.persistentDataPath, FileName);

        /// <summary>Dosyadan okur; yoksa ya da okunamazsa varsayılan ayarlar.</summary>
        public static SettingsData Load(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    var data = JsonUtility.FromJson<SettingsData>(File.ReadAllText(path));
                    if (data != null)
                    {
                        data.Sanitize();
                        return data;
                    }
                }
            }
            catch (Exception e) when (e is IOException || e is ArgumentException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("Ayar dosyası okunamadı, varsayılanlar kullanılıyor: " + e.Message);
            }

            return new SettingsData();
        }

        /// <summary>Dosyaya yazar. Başarısızsa false (oyun çalışmaya devam eder; ayar bu oturumda geçerli kalır).</summary>
        public static bool Save(string path, SettingsData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            try
            {
                data.Sanitize();
                string directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                string temp = path + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(data, prettyPrint: true));
                if (File.Exists(path))
                {
                    File.Delete(path);
                }

                File.Move(temp, path);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("Ayar dosyası yazılamadı: " + e.Message);
                return false;
            }
        }
    }
}
