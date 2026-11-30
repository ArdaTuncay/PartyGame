using System;
using System.IO;
using UnityEngine;

namespace Kaos.Progress
{
    /// <summary>
    /// Profili JSON dosyasına yazar / okur (F16.1). Yazma önce geçici dosyaya yapılır, sonra yerine konur (yarım dosya kalmaz);
    /// yerine koymadan önce eski dosya ".bak" olarak saklanır. Ana dosya bozuksa yedekten okunur; ikisi de bozuksa yeni profil başlar
    /// (bozuk dosya ".bozuk" adıyla saklanır, oyuncunun elindeki veri sessizce silinmez).
    /// </summary>
    public static class ProfileStore
    {
        public const string FileName = "profile.json";

        public static string DefaultPath => Path.Combine(Application.persistentDataPath, FileName);

        public static ProfileData Load(string path)
        {
            ProfileData data = TryRead(path);
            if (data != null)
            {
                return data;
            }

            if (File.Exists(path))
            {
                TryCopy(path, path + ".bozuk"); // Bozuk dosya silinmez, kenara alınır.
            }

            data = TryRead(path + ".bak");
            if (data != null)
            {
                Debug.LogWarning("Profil dosyası bozuk, yedekten okundu.");
                return data;
            }

            return new ProfileData();
        }

        private static ProfileData TryRead(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    var data = JsonUtility.FromJson<ProfileData>(File.ReadAllText(path));
                    if (data != null)
                    {
                        data.Sanitize();
                        return data;
                    }
                }
            }
            catch (Exception e) when (e is IOException || e is ArgumentException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("Profil dosyası okunamadı: " + e.Message);
            }

            return null;
        }

        /// <summary>Dosyaya yazar. Başarısızsa false (oyun çalışmaya devam eder; ilerleme bu oturumda geçerli kalır).</summary>
        public static bool Save(string path, ProfileData data)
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
                    File.Copy(path, path + ".bak", overwrite: true);
                    File.Delete(path);
                }

                File.Move(temp, path);
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("Profil dosyası yazılamadı: " + e.Message);
                return false;
            }
        }

        private static void TryCopy(string from, string to)
        {
            try
            {
                File.Copy(from, to, overwrite: true);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("Bozuk profil kenara alınamadı: " + e.Message);
            }
        }
    }
}
