using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Kaos.Core
{
    /// <summary>
    /// Yerel hata günlüğü (F19.4, hizmetsiz ilk adım): oyunda bir hata ya da istisna olursa sürüm, zaman ve yığın izi
    /// bilgisayardaki bir dosyaya yazılır (persistentDataPath/logs/errors.txt). İnternete hiçbir şey gönderilmez; test eden
    /// oyuncu sorun yaşarsa bu dosyayı elle gönderir. Aynı hata art arda yüzlerce kez yazılmaz; dosya büyürse eskisi yedeğe alınır.
    /// </summary>
    public static class ErrorLog
    {
        public const string FolderName = "logs";
        public const string FileName = "errors.txt";
        public const long MaxBytes = 512 * 1024;
        public const int MaxRepeats = 3;

        private static readonly Dictionary<string, int> Seen = new Dictionary<string, int>();
        private static string _path;

        /// <summary>Günlük dosyasının yolu (testler değiştirebilir).</summary>
        public static string FilePath
        {
            get => _path ??= Path.Combine(Application.persistentDataPath, FolderName, FileName);
            set => _path = value;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Bootstrap()
        {
            Seen.Clear();
            Application.logMessageReceivedThreaded -= OnLog;
            Application.logMessageReceivedThreaded += OnLog;
        }

        private static void OnLog(string message, string stackTrace, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert)
            {
                return;
            }

            Write(type, message, stackTrace, DateTime.Now);
        }

        /// <summary>Bir kayıt yazar (tekrar sınırı ve dosya boyutu sınırıyla). Yazdıysa true.</summary>
        public static bool Write(LogType type, string message, string stackTrace, DateTime time)
        {
            string key = type + ":" + (message ?? string.Empty);
            lock (Seen)
            {
                Seen.TryGetValue(key, out int count);
                if (count >= MaxRepeats)
                {
                    return false;
                }

                Seen[key] = count + 1;
            }

            try
            {
                string path = FilePath;
                string directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                if (File.Exists(path) && new FileInfo(path).Length > MaxBytes)
                {
                    File.Copy(path, path + ".old", overwrite: true);
                    File.Delete(path);
                }

                var sb = new StringBuilder();
                sb.Append('[').Append(time.ToString("yyyy-MM-dd HH:mm:ss")).Append("] ")
                  .Append(type).Append(" v").Append(Application.version).Append(" (").Append(Application.platform).Append(")\n")
                  .Append(message).Append('\n');
                if (!string.IsNullOrEmpty(stackTrace))
                {
                    sb.Append(stackTrace.TrimEnd()).Append('\n');
                }

                sb.Append('\n');
                File.AppendAllText(path, sb.ToString());
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                return false; // Günlük yazılamazsa oyun etkilenmez (burada Debug.LogError çağrılmaz: sonsuz döngü olur).
            }
        }

        /// <summary>Testler için tekrar sayacını sıfırlar.</summary>
        public static void ResetForTests() => Seen.Clear();
    }
}
