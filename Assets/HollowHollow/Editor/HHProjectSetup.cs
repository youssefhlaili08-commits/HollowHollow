using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

// HollowHollow editor tools: project setup, PNG export of the art, Android and Web builds.
[InitializeOnLoad]
public static class HHProjectSetup
{
    const string Key = "HH_Setup_v2_";
    public const string ArtFolder = "Assets/HollowHollow/Resources/Art";

    static HHProjectSetup()
    {
        EditorApplication.delayCall += () =>
        {
            string k = Key + Application.dataPath;
            if (EditorPrefs.GetBool(k, false)) return;
            Configure();
            if (!Directory.Exists(ArtFolder) || Directory.GetFiles(ArtFolder, "*.png").Length == 0) ExportArt();
            EditorPrefs.SetBool(k, true);
        };
    }

    [MenuItem("HollowHollow/Configure Project")]
    public static void Configure()
    {
        PlayerSettings.productName = "HollowHollow";
        PlayerSettings.companyName = "Youssef Hlaili";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.youssefhlaili.hollowhollow");
        PlayerSettings.bundleVersion = "1.1";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;

        if (EditorBuildSettings.scenes.Length == 0)
        {
            var s = EditorSceneManager.GetActiveScene();
            if (!string.IsNullOrEmpty(s.path))
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(s.path, true) };
        }
        Debug.Log("[HollowHollow] Project configured (Android id com.youssefhlaili.hollowhollow, landscape).");
    }

    // Writes every sprite of the game as a real PNG file you can redraw.
    [MenuItem("HollowHollow/Export Art PNGs (overwrites)")]
    public static void ExportArt()
    {
        Directory.CreateDirectory(ArtFolder);
        HHArt.exportMode = true;
        try { HHArt.GenerateAll(); }
        finally { HHArt.exportMode = false; }

        var written = new System.Collections.Generic.List<string>();
        foreach (var e in HHArt.exported)
        {
            var t = new Texture2D(e.pix.w, e.pix.h, TextureFormat.RGBA32, false);
            t.SetPixels32(e.pix.p);
            t.Apply();
            string path = ArtFolder + "/" + e.key + ".png";
            File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            written.Add(path);
        }
        AssetDatabase.Refresh();
        foreach (var e in HHArt.exported)
        {
            string path = ArtFolder + "/" + e.key + ".png";
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) continue;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = e.ppu;
            imp.filterMode = e.smooth ? FilterMode.Bilinear : FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            var st = new TextureImporterSettings();
            imp.ReadTextureSettings(st);
            st.spriteAlignment = (int)SpriteAlignment.Custom;
            st.spritePivot = e.pivot;
            st.spriteBorder = e.border;
            st.spriteMeshType = SpriteMeshType.FullRect;
            imp.SetTextureSettings(st);
            imp.SaveAndReimport();
        }
        HHArt.exported.Clear();
        Debug.Log("[HollowHollow] " + written.Count + " sprites exported to " + ArtFolder + " — edit them in any paint program.");
    }

    static string[] Scenes()
    {
        return EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
    }

    [MenuItem("HollowHollow/Build Android APK")]
    public static void BuildApk()
    {
        Configure();
        EditorUserBuildSettings.buildAppBundle = false;
        Directory.CreateDirectory("Builds");
        var report = BuildPipeline.BuildPlayer(Scenes(), "Builds/HollowHollow.apk", BuildTarget.Android, BuildOptions.None);
        Debug.Log("[HollowHollow] Android build: " + report.summary.result + " (" + (report.summary.totalSize / 1048576f).ToString("0.0") + " MB) -> Builds/HollowHollow.apk");
    }

    [MenuItem("HollowHollow/Build Web (portfolio)")]
    public static void BuildWeb()
    {
        Configure();
        PlayerSettings.WebGL.template = "PROJECT:HollowHollow";
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = true;
        var report = BuildPipeline.BuildPlayer(Scenes(), "Builds/Web", BuildTarget.WebGL, BuildOptions.None);
        Debug.Log("[HollowHollow] Web build: " + report.summary.result + " -> Builds/Web");
    }
}
