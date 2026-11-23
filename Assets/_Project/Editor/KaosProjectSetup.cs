// Faz 0 tek seferlik kurulum betiği. İş bitince (Faz 0 Adım 14'ten önce) silinir.
//
// İki şekilde çalışır:
//  1) Komut satırından (Claude):  Unity.exe -batchmode -projectPath <kök> -executeMethod KaosProjectSetup.Run -quit
//  2) Proje Unity Hub'dan açılınca: Sandbox sahnesi yoksa kendiliğinden bir kez çalışır.
//
// Yaptıkları: klasörler, Sandbox test sahnesi, TR/EN yerelleştirme iskeleti, TextMeshPro temel kaynakları.
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

[InitializeOnLoad]
public static class KaosProjectSetup
{
    const string Root = "Assets/_Project";
    const string SandboxPath = Root + "/Scenes/Sandbox.unity";
    const string SessionKey = "KAOS_SETUP_TRIED";

    static KaosProjectSetup()
    {
        // Komut satırı modunda -executeMethod ile çağrılır; burada kendiliğinden çalışmaz.
        if (Application.isBatchMode) return;
        if (File.Exists(SandboxPath)) return;
        if (SessionState.GetBool(SessionKey, false)) return;
        SessionState.SetBool(SessionKey, true);
        EditorApplication.delayCall += RunInteractive;
    }

    static void RunInteractive()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Run();
    }

    public static void Run()
    {
        try
        {
            CreateFolders();
            CreateSandboxScene();
            SetupLocalization();
            ImportTmpEssentials();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[KAOS] Kurulum tamamlandı.");
            if (!Application.isBatchMode)
                EditorUtility.DisplayDialog("KAOS kurulumu",
                    "Kurulum tamamlandı.\n\nSandbox sahnesi, klasörler ve TR/EN çeviri tablosu oluşturuldu.\n" +
                    "Claude Code'a 'proje açıldı' yazman yeterli.", "Tamam");
        }
        catch (Exception e)
        {
            Debug.LogError("[KAOS] Kurulum HATASI: " + e);
            if (Application.isBatchMode)
                EditorApplication.Exit(1);
            else
                EditorUtility.DisplayDialog("KAOS kurulumu",
                    "Kurulum sırasında bir hata oluştu. Console penceresindeki kırmızı [KAOS] satırını\n" +
                    "Claude Code'a göster. Editörü kapatmana gerek yok.", "Tamam");
        }
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    static void CreateFolders()
    {
        string[] folders =
        {
            "Scripts", "Prefabs", "Scenes", "ScriptableObjects",
            "Art/Materials", "Art/Models", "Art/Textures",
            "Audio", "UI", "Localization/Locales", "Localization/Tables",
        };
        foreach (var f in folders) EnsureFolder(Root + "/" + f);
        Debug.Log("[KAOS] Klasörler hazır.");
    }

    static void CreateSandboxScene()
    {
        if (File.Exists(SandboxPath))
        {
            Debug.Log("[KAOS] Sandbox sahnesi zaten var.");
            return;
        }

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var lightGo = new GameObject("Directional Light");
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.shadows = LightShadows.Soft;
        lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        camGo.AddComponent<Camera>();
        camGo.AddComponent<AudioListener>();
        camGo.transform.SetPositionAndRotation(new Vector3(0f, 12f, -10f), Quaternion.Euler(55f, 0f, 0f));

        // Plane 10x10 m'dir; ölçek 2 → 20x20 m zemin.
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.localScale = new Vector3(2f, 1f, 2f);

        if (!EditorSceneManager.SaveScene(scene, SandboxPath))
            throw new Exception("Sandbox sahnesi kaydedilemedi.");

        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(SandboxPath, true) };

        // Şablonun örnek sahnesi artık gerekmiyor.
        AssetDatabase.DeleteAsset("Assets/Scenes/SampleScene.unity");
        AssetDatabase.DeleteAsset("Assets/Settings/SampleSceneProfile.asset");
        if (AssetDatabase.IsValidFolder("Assets/Scenes") &&
            AssetDatabase.FindAssets("", new[] { "Assets/Scenes" }).Length == 0)
            AssetDatabase.DeleteAsset("Assets/Scenes");

        Debug.Log("[KAOS] Sandbox sahnesi oluşturuldu: " + SandboxPath);
    }

    static Locale GetOrCreateLocale(string code, string fileName)
    {
        var existing = LocalizationEditorSettings.GetLocale(new LocaleIdentifier(code));
        if (existing != null) return existing;

        var locale = Locale.CreateLocale(new LocaleIdentifier(code));
        AssetDatabase.CreateAsset(locale, Root + "/Localization/Locales/" + fileName + ".asset");
        LocalizationEditorSettings.AddLocale(locale);
        return locale;
    }

    static void SetupLocalization()
    {
        var settings = LocalizationEditorSettings.ActiveLocalizationSettings;
        if (settings == null)
        {
            settings = ScriptableObject.CreateInstance<LocalizationSettings>();
            settings.name = "LocalizationSettings";
            AssetDatabase.CreateAsset(settings, Root + "/Localization/LocalizationSettings.asset");
            AssetDatabase.SaveAssets();
            LocalizationEditorSettings.ActiveLocalizationSettings = settings;
        }

        var tr = GetOrCreateLocale("tr", "Turkish (tr)");
        var en = GetOrCreateLocale("en", "English (en)");

        // Geliştirme dili Türkçe. Doğrudan seri alanı yazıyoruz; statik özellik Addressables yüklemeye çalışabiliyor.
        var so = new SerializedObject(settings);
        var code = so.FindProperty("m_ProjectLocaleIdentifier.m_Code");
        if (code != null)
        {
            code.stringValue = "tr";
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        else
        {
            Debug.LogWarning("[KAOS] Proje dili alanı bulunamadı; Project Settings > Localization'dan elle 'tr' seçilecek.");
        }

        var collection = LocalizationEditorSettings.GetStringTableCollection("UI")
                         ?? LocalizationEditorSettings.CreateStringTableCollection("UI", Root + "/Localization/Tables");

        if (!collection.SharedData.Contains("menu.play"))
            collection.SharedData.AddKey("menu.play");

        SetEntry(collection, tr, "menu.play", "Oyna");
        SetEntry(collection, en, "menu.play", "Play");
        EditorUtility.SetDirty(collection.SharedData);
        EditorUtility.SetDirty(settings);

        Debug.Log("[KAOS] Localization hazır: tr, en; tablo UI; anahtar menu.play.");
    }

    static void SetEntry(StringTableCollection collection, Locale locale, string key, string value)
    {
        var table = collection.GetTable(locale.Identifier) as StringTable;
        if (table == null) throw new Exception("Tablo bulunamadı: " + locale.Identifier.Code);
        table.AddEntry(key, value);
        EditorUtility.SetDirty(table);
    }

    static void ImportTmpEssentials()
    {
        if (AssetDatabase.IsValidFolder("Assets/TextMesh Pro"))
        {
            Debug.Log("[KAOS] TMP Essential Resources zaten var.");
            return;
        }
        const string relative = "Package Resources/TMP Essential Resources.unitypackage";
        string full = Path.GetFullPath("Packages/com.unity.ugui/" + relative);
        if (!File.Exists(full))
        {
            // Sanal "Packages/" yolu çözülemezse paketin diskteki gerçek yerine bak.
            var info = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.ugui");
            if (info != null) full = Path.Combine(info.resolvedPath, relative);
        }
        if (!File.Exists(full))
        {
            Debug.LogWarning("[KAOS] TMP Essential Resources bulunamadı; Window > TextMeshPro > Import TMP Essential Resources ile elle aktarılacak.");
            return;
        }
        AssetDatabase.ImportPackage(full, false);
        Debug.Log("[KAOS] TMP Essential Resources içe aktarıldı.");
    }
}
