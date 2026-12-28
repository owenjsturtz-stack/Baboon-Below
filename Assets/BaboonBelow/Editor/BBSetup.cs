using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;

namespace BB.EditorTools
{
    /// <summary>Menu: Baboon Below. Sets the project up and makes the app files.</summary>
    public static class BBSetup
    {
        public const string Root = "Assets/BaboonBelow", Scene = Root + "/BaboonBelow.unity"; static string Log = "";
        static void Say(string s) { Log += s + "\n"; Debug.Log("[Baboon Below] " + s); }

        // ---------- lettering
        [MenuItem("Baboon Below/Parts/Make Font")]
        public static void MakeFont()
        {
            const string dir = Root + "/Resources/Fonts"; Directory.CreateDirectory(dir); var ttf = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/Bangers.ttf"); if (!ttf) { Say("Bangers.ttf is missing"); return; } string path = dir + "/Bangers.asset"; AssetDatabase.DeleteAsset(path); AssetDatabase.DeleteAsset(dir + "/Bangers Outline.mat"); AssetDatabase.DeleteAsset(dir + "/Bangers Over.mat");
            var f = TMP_FontAsset.CreateFontAsset(ttf, 72, 8, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false); f.name = "Bangers"; string all = ""; for (char c = ' '; c <= '~'; c++) all += c; bool ok = f.TryAddCharacters(all + "\u2019\u2026\u00e9", out string miss); f.atlasPopulationMode = AtlasPopulationMode.Static; AssetDatabase.CreateAsset(f, path); var tex = f.atlasTextures[0]; tex.name = "Bangers Atlas"; tex.filterMode = FilterMode.Bilinear; AssetDatabase.AddObjectToAsset(tex, f); var mat = f.material; mat.name = "Bangers Material"; mat.shader = Shader.Find("TextMeshPro/Mobile/Distance Field"); AssetDatabase.AddObjectToAsset(mat, f); EditorUtility.SetDirty(f);
            Material Copy(string n, string shader) { var m = new Material(mat) { name = n, shader = Shader.Find(shader) }; m.EnableKeyword("OUTLINE_ON"); m.SetFloat(ShaderUtilities.ID_FaceDilate, .16f); m.SetFloat(ShaderUtilities.ID_OutlineWidth, .19f); m.SetColor(ShaderUtilities.ID_OutlineColor, new Color(.09f, .055f, .05f, 1)); AssetDatabase.CreateAsset(m, dir + "/" + n + ".mat"); return m; } Copy("Bangers Outline", "TextMeshPro/Mobile/Distance Field"); Copy("Bangers Over", "TextMeshPro/Mobile/Distance Field Overlay"); AssetDatabase.SaveAssets(); Say("Font ready " + ok + " missing '" + miss + "' characters " + f.characterTable.Count);
        }

        // ---------- scene
        [MenuItem("Baboon Below/Parts/Make Scene")]
        public static void MakeScene()
        {
            var act = EditorSceneManager.GetActiveScene(); if (act.isDirty && act.path != Scene) { Say("The open scene has unsaved changes, so it was left alone"); return; } var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); RenderSettings.skybox = null; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.black; RenderSettings.fog = false; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; Lightmapping.lightingSettings = null; new GameObject("Baboon Below").AddComponent<Main>(); EditorSceneManager.SaveScene(s, Scene); var l = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(Scene, true) }; foreach (var e in EditorBuildSettings.scenes) if (e.path != Scene) l.Add(new EditorBuildSettingsScene(e.path, false)); EditorBuildSettings.scenes = l.ToArray(); Say("Scene ready");
        }

        // ---------- app settings
        static void Set(SerializedObject o, string p, object v) { var q = o.FindProperty(p); if (q == null) { Say("no setting " + p + " in " + o.targetObject.name); return; } if (v is bool b) q.boolValue = b; else if (v is int i) { if (q.propertyType == SerializedPropertyType.Enum) q.intValue = i; else q.intValue = i; } else if (v is float f) q.floatValue = f; }
        [MenuItem("Baboon Below/Parts/Apply App Settings")]
        public static void AppSettings()
        {
            var A = NamedBuildTarget.Android; PlayerSettings.productName = "Baboon Below"; PlayerSettings.companyName = "Baboon Below"; PlayerSettings.bundleVersion = K.Release; PlayerSettings.Android.bundleVersionCode = K.Build; PlayerSettings.SetApplicationIdentifier(A, "com.baboonbelow.vr"); PlayerSettings.SetScriptingBackend(A, ScriptingImplementation.IL2CPP); PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)32; PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)34; PlayerSettings.Android.forceInternetPermission = true; PlayerSettings.runInBackground = true; PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan }); PlayerSettings.stripEngineCode = true; PlayerSettings.SetManagedStrippingLevel(A, ManagedStrippingLevel.Low); PlayerSettings.SetIl2CppCompilerConfiguration(A, Il2CppCompilerConfiguration.Release); PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft; PlayerSettings.SplashScreen.backgroundColor = new Color(.05f, .04f, .05f); PlayerSettings.Android.blitType = AndroidBlitType.Never; PlayerSettings.muteOtherAudioSources = false;
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Icon.png"); if (icon) { PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any); foreach (var kind in PlayerSettings.GetSupportedIconKinds(A)) { var ic = PlayerSettings.GetPlatformIcons(A, kind); foreach (var q in ic) for (int i = 0; i < q.maxLayerCount; i++) q.SetTexture(icon, i); PlayerSettings.SetPlatformIcons(A, kind, ic); } } Say("App settings ready");
        }
        [MenuItem("Baboon Below/Parts/Apply Graphics Settings")]
        public static void Graphics()
        {
            string path = Root + "/Baboon URP.asset", rpath = Root + "/Baboon Renderer.asset"; var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rpath); if (!rd) { rd = ScriptableObject.CreateInstance<UniversalRendererData>(); AssetDatabase.CreateAsset(rd, rpath); ResourceReloader.TryReloadAllNullIn(rd, "Packages/com.unity.render-pipelines.universal"); } var a = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path); if (!a) { a = UniversalRenderPipelineAsset.Create(rd); AssetDatabase.CreateAsset(a, path); }
            a.supportsCameraDepthTexture = false; a.supportsCameraOpaqueTexture = false; a.supportsHDR = false; a.msaaSampleCount = 4; a.renderScale = 1; a.shadowDistance = 0; a.maxAdditionalLightsCount = 0; a.useSRPBatcher = true; var o = new SerializedObject(a); Set(o, "m_MainLightRenderingMode", 0); Set(o, "m_MainLightShadowsSupported", false); Set(o, "m_AdditionalLightsRenderingMode", 0); Set(o, "m_AdditionalLightShadowsSupported", false); Set(o, "m_SupportsLightCookies", false); Set(o, "m_ReflectionProbeBlending", false); o.ApplyModifiedPropertiesWithoutUndo(); var r = new SerializedObject(rd); Set(r, "m_RenderingMode", 0); Set(r, "m_IntermediateTextureMode", 0); var pp = r.FindProperty("postProcessData") ?? r.FindProperty("m_PostProcessData"); if (pp != null) pp.objectReferenceValue = null; r.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(a); EditorUtility.SetDirty(rd); AssetDatabase.SaveAssets();
            // every quality level uses it, so the game looks the same everywhere
            var qs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]); var ql = qs.FindProperty("m_QualitySettings"); int keep = QualitySettings.GetQualityLevel(); var used = new HashSet<int> { keep }; var per = qs.FindProperty("m_PerPlatformDefaultQuality"); for (int i = 0; i < per.arraySize; i++) { var e = per.GetArrayElementAtIndex(i); string n = e.FindPropertyRelative("first").stringValue; if (n == "Android" || n == "Standalone") used.Add(e.FindPropertyRelative("second").intValue); } foreach (int i in used) if (i < ql.arraySize) { var q = ql.GetArrayElementAtIndex(i); q.FindPropertyRelative("customRenderPipeline").objectReferenceValue = a; q.FindPropertyRelative("skinWeights").intValue = 2; q.FindPropertyRelative("anisotropicTextures").intValue = 1; q.FindPropertyRelative("vSyncCount").intValue = 0; q.FindPropertyRelative("globalTextureMipmapLimit").intValue = 0; } qs.ApplyModifiedPropertiesWithoutUndo(); Say("Graphics ready, quality levels " + string.Join(",", used));
        }
        [MenuItem("Baboon Below/Parts/Apply Headset Settings")]
        public static void Headset()
        {
            FeatureHelpers.RefreshFeatures(BuildTargetGroup.Android); var s = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android); if (!s) { Say("No OpenXR settings for Android"); return; } s.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced; s.depthSubmissionMode = OpenXRSettings.DepthSubmissionMode.None; string on = "", off = ""; foreach (var f in s.GetFeatures()) { if (!f) continue; string n = f.GetType().Name; bool want = n == "MetaQuestFeature" || n == "OculusTouchControllerProfile" || n == "MetaQuestTouchPlusControllerProfile" || n == "MetaQuestTouchProControllerProfile" || n == "FoveatedRenderingFeature"; if (f.enabled != want) { f.enabled = want; EditorUtility.SetDirty(f); } if (want) on += n + " "; else off += n + " "; } foreach (var f in s.GetFeatures()) { if (!f || f.GetType().Name != "MetaQuestFeature") continue; var q = new SerializedObject(f); var td = q.FindProperty("targetDevices"); for (int i = 0; td != null && i < td.arraySize; i++) { var e = td.GetArrayElementAtIndex(i); e.FindPropertyRelative("enabled").boolValue = e.FindPropertyRelative("manifestName").stringValue != "quest"; } q.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(f); } foreach (var f in s.GetFeatures()) { if (!f || f.GetType().Name != "FoveatedRenderingFeature") continue; var q = new SerializedObject(f); var eye = q.FindProperty("useEyeTracking"); if (eye != null) eye.boolValue = false; q.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(f); } EditorUtility.SetDirty(s); AssetDatabase.SaveAssets(); Say("Headset features on: " + on + " | off: " + off);
        }
        [MenuItem("Baboon Below/1  Set Up Everything")]
        public static string All() { Log = ""; try { MakeFont(); AppSettings(); Graphics(); BBShaders.Keep(); Headset(); MakeScene(); AssetDatabase.SaveAssets(); } catch (Exception e) { Say("FAILED " + e); } return Log; }

        // ---------- making the app
        static string Out(string f) { var d = Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds")); Directory.CreateDirectory(d); return Path.Combine(d, f); }
        /// <summary>Unity writes the account name and cloud ID of the project's owner into every game file. Players have no need to see them, so they are left out while building and put back afterwards. The game also must not send statistics about the player's device to Unity.</summary>
        static Action HideOwner()
        {
            string[] n = { "organizationId", "cloudProjectId", "projectName" }; var was = new string[n.Length]; bool services = false, stats = false;
            void Set(bool back) { var all = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset"); if (all.Length == 0) return; var so = new SerializedObject(all[0]); for (int i = 0; i < n.Length; i++) { var p = so.FindProperty(n[i]); if (p == null) continue; if (back) p.stringValue = was[i]; else { was[i] = p.stringValue; p.stringValue = ""; } } var q = so.FindProperty("submitAnalytics"); if (q != null) { if (back) q.boolValue = stats; else { stats = q.boolValue; q.boolValue = false; } } so.ApplyModifiedPropertiesWithoutUndo(); }
            // Unity switches its services off for a project without an ID, so remember that setting too
            void Services(bool back) { var all = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/UnityConnectSettings.asset"); if (all.Length == 0) return; var so = new SerializedObject(all[0]); var p = so.FindProperty("m_Enabled"); if (p == null) return; if (back) p.boolValue = services; else services = p.boolValue; so.ApplyModifiedPropertiesWithoutUndo(); }
            Services(false); Set(false); return () => { Set(true); Services(true); AssetDatabase.SaveAssets(); };
        }
        /// <summary>Online play needs the number that this project has at Unity's services. It goes into a small file that only exists while the game is being built.</summary>
        static Action Online()
        {
            const string f = "Assets/BaboonBelow/Resources/online.txt"; string id = CloudProjectSettings.projectId; if (string.IsNullOrEmpty(id)) id = Application.cloudProjectId; if (string.IsNullOrEmpty(id)) { Say("NO ONLINE PLAY in this version. Link the project under Edit > Project Settings > Services first"); return () => { }; } File.WriteAllText(f, id); AssetDatabase.ImportAsset(f, ImportAssetOptions.ForceSynchronousImport); return () => AssetDatabase.DeleteAsset(f);
        }
        /// <summary>The version comes from the code (K.Release and K.Build). The project settings stay as they are.</summary>
        static Action Numbers() { string v = PlayerSettings.bundleVersion; int n = PlayerSettings.Android.bundleVersionCode; PlayerSettings.bundleVersion = K.Release; PlayerSettings.Android.bundleVersionCode = K.Build; return () => { PlayerSettings.bundleVersion = v; PlayerSettings.Android.bundleVersionCode = n; }; }
        /// <summary>Every update has to be signed with the same key, or headsets refuse it. The key lies next to the project folder and never inside it, so it can not end up on the internet.</summary>
        static Action Sign()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Baboon Below signing key")), key = Path.Combine(dir, "baboonbelow.keystore"), pw = Path.Combine(dir, "password.txt"); if (!File.Exists(key) || !File.Exists(pw)) { Say("NO SIGNING KEY in " + dir + ". This app is only good for trying out: it can not update the real one"); return () => { }; }
            bool was = PlayerSettings.Android.useCustomKeystore; string n = PlayerSettings.Android.keystoreName, a = PlayerSettings.Android.keyaliasName, p = File.ReadAllText(pw).Trim(); PlayerSettings.Android.useCustomKeystore = true; PlayerSettings.Android.keystoreName = key; PlayerSettings.Android.keystorePass = p; PlayerSettings.Android.keyaliasName = "baboonbelow"; PlayerSettings.Android.keyaliasPass = p; Say("Signing with the key in " + dir);
            return () => { PlayerSettings.Android.keystorePass = PlayerSettings.Android.keyaliasPass = ""; PlayerSettings.Android.keyaliasName = a; PlayerSettings.Android.keystoreName = n; PlayerSettings.Android.useCustomKeystore = was; if (n == "") Clear("AndroidKeystoreName"); };
        }
        /// <summary>Unity writes a leftover into an empty setting. This makes it empty again.</summary>
        static void Clear(string setting) { var all = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset"); if (all.Length == 0) return; var so = new SerializedObject(all[0]); var p = so.FindProperty(setting); if (p == null) return; p.stringValue = ""; so.ApplyModifiedPropertiesWithoutUndo(); }
        static string Build(BuildTarget t, string file, BuildOptions o) { AssetDatabase.SaveAssets(); var net = Online(); var num = Numbers(); var show = HideOwner(); try { return Make(t, file, o); } finally { num(); show(); net(); } }
        static string Make(BuildTarget t, string file, BuildOptions o) { var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene }, target = t, targetGroup = t == BuildTarget.Android ? BuildTargetGroup.Android : BuildTargetGroup.Standalone, locationPathName = file, options = o }); string s = r.summary.result + " size " + r.summary.totalSize / 1048576 + " MB errors " + r.summary.totalErrors + " time " + r.summary.totalTime; foreach (var st in r.steps) foreach (var m in st.messages) if (m.type == LogType.Error || m.type == LogType.Exception) s += "\n" + m.content; File.WriteAllText(Out("last_build.txt"), s + "\n" + file); Say(s); return s; }
        [MenuItem("Baboon Below/2  Build Quest App (APK)")]
        public static void Quest() => Apk("BaboonBelow.apk", false);
        /// <summary>The same game with an installer in it. It looks on GitHub for newer versions. This one is never for the Meta store.</summary>
        [MenuItem("Baboon Below/4  Build Auto-Update Quest App (APK)")]
        public static void QuestAuto() => Apk("BaboonBelow-AutoUpdate.apk", true);
        internal static bool Auto; const string Updater = Root + "/Plugins/Android/Updater.java";
        static void Apk(string file, bool auto)
        {
            var java = AssetImporter.GetAtPath(Updater) as PluginImporter; if (!java) { Say("the update part is missing: " + Updater); if (auto) return; } else java.SetIncludeInBuildDelegate(_ => Auto);
            EditorUserBuildSettings.buildAppBundle = false; EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            // the headset shows our own start picture, so Unity's logo would only make people wait longer
            bool logo = PlayerSettings.SplashScreen.show; var key = Sign(); PlayerSettings.SplashScreen.show = false; Auto = auto; try { Build(BuildTarget.Android, Out(file), BuildOptions.CompressWithLz4HC); } finally { Auto = false; PlayerSettings.SplashScreen.show = logo; key(); AssetDatabase.SaveAssets(); }
        }
        [MenuItem("Baboon Below/3  Build PC Version (private test mode)")]
        public static void Pc()
        {
            Win("PC version/BaboonBelow.exe", BuildOptions.None); string bc = Out("PC version/BaboonBelow_Data/boot.config"); if (File.Exists(bc)) File.WriteAllLines(bc, System.Linq.Enumerable.Where(File.ReadAllLines(bc), l => !l.StartsWith("xrsdk-pre-init"))); // ask the VR software once, not twice: starts faster
            File.WriteAllText(Out("PC version/PRIVATE TEST MODE.txt"), "This file switches on private test mode.\r\n\r\nWith it, you can play Baboon Below on this PC with keyboard and mouse to try things out.\r\nPrivate test games are hidden from other players.\r\n\r\nWithout this file the game only starts with a VR headset.\r\nIf a headset is connected, the game always uses it.\r\n");
        }
        [MenuItem("Baboon Below/Parts/Build Windows Test")]
        public static void WindowsTest() => Win("WindowsTest/BaboonBelow.exe", BuildOptions.Development);
        static void Win(string file, BuildOptions o) { var n = NamedBuildTarget.Standalone; var was = PlayerSettings.GetScriptingBackend(n); PlayerSettings.SetScriptingBackend(n, ScriptingImplementation.Mono2x); try { Build(BuildTarget.StandaloneWindows64, Out(file), o); } finally { PlayerSettings.SetScriptingBackend(n, was); } }
    }
}
