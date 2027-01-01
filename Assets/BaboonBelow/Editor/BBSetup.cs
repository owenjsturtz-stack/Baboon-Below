using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.OpenXR;

namespace BB.EditorTools
{
    /// <summary>Menu: Baboon Below. Sets the project up and makes the app files.</summary>
    public static partial class BBSetup
    {
        public const string Root = "Assets/BaboonBelow";
        public const string Scene = Root + "/BaboonBelow.unity";
        static string Log = "";
        static void Say(string text)
        {
            Log += text + "\n";
            Debug.Log("[Baboon Below] " + text);
        }

        // ---------- lettering
        [MenuItem("Baboon Below/Parts/Make Font")]
        public static void MakeFont()
        {
            const string dir = Root + "/Resources/Fonts";
            Directory.CreateDirectory(dir);
            var font = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/Bangers.ttf");
            if (!font)
            {
                Say("Bangers.ttf is missing");
                return;
            }

            string path = dir + "/Bangers.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.DeleteAsset(dir + "/Bangers Outline.mat");
            AssetDatabase.DeleteAsset(dir + "/Bangers Over.mat");
            var fontAsset = TMP_FontAsset.CreateFontAsset(font, 72, 8, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024,
                AtlasPopulationMode.Dynamic, false);
            fontAsset.name = "Bangers";
            string all = "";
            for (char letter = ' '; letter <= '~'; letter++)
                all += letter;
            bool ok = fontAsset.TryAddCharacters(all + "\u2019\u2026\u00e9", out string miss);
            fontAsset.atlasPopulationMode = AtlasPopulationMode.Static;
            AssetDatabase.CreateAsset(fontAsset, path);
            var atlasTexture = fontAsset.atlasTextures[0];
            atlasTexture.name = "Bangers Atlas";
            atlasTexture.filterMode = FilterMode.Bilinear;
            AssetDatabase.AddObjectToAsset(atlasTexture, fontAsset);
            var mat = fontAsset.material;
            mat.name = "Bangers Material";
            mat.shader = Shader.Find("TextMeshPro/Mobile/Distance Field");
            AssetDatabase.AddObjectToAsset(mat, fontAsset);
            EditorUtility.SetDirty(fontAsset);
            Material Copy(string label, string shader)
            {
                var m = new Material(mat) { name = label, shader = Shader.Find(shader) };
                m.EnableKeyword("OUTLINE_ON");
                m.SetFloat(ShaderUtilities.ID_FaceDilate, .16f);
                m.SetFloat(ShaderUtilities.ID_OutlineWidth, .19f);
                m.SetColor(ShaderUtilities.ID_OutlineColor, new Color(.09f, .055f, .05f, 1));
                AssetDatabase.CreateAsset(m, dir + "/" + label + ".mat");
                return m;
            }

            Copy("Bangers Outline", "TextMeshPro/Mobile/Distance Field");
            Copy("Bangers Over", "TextMeshPro/Mobile/Distance Field Overlay");
            AssetDatabase.SaveAssets();
            Say("Font ready " + ok + " missing '" + miss + "' characters " + fontAsset.characterTable.Count);
        }

        // ---------- scene
        [MenuItem("Baboon Below/Parts/Make Scene")]
        public static void MakeScene()
        {
            var activeScene = EditorSceneManager.GetActiveScene();
            if (activeScene.isDirty && activeScene.path != Scene)
            {
                Say("The open scene has unsaved changes, so it was left alone");
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;
            RenderSettings.fog = false;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            Lightmapping.lightingSettings = null;
            new GameObject("Baboon Below").AddComponent<GameManager>();
            EditorSceneManager.SaveScene(scene, Scene);
            var editorBuildSettingsScenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(Scene, true) };
            foreach (var editorBuildSettingsScene in EditorBuildSettings.scenes)
            {
                if (editorBuildSettingsScene.path != Scene)
                    editorBuildSettingsScenes.Add(new EditorBuildSettingsScene(editorBuildSettingsScene.path, false));
            }

            EditorBuildSettings.scenes = editorBuildSettingsScenes.ToArray();
            Say("Scene ready");
        }

        // ---------- app settings
        static void Set(SerializedObject serializedObject, string part, object v)
        {
            var serializedProperty = serializedObject.FindProperty(part);
            if (serializedProperty == null)
            {
                Say("no setting " + part + " in " + serializedObject.targetObject.name);
                return;
            }

            if (v is bool b)
            {
                serializedProperty.boolValue = b;
            }
            else if (v is int i)
            {
                if (serializedProperty.propertyType == SerializedPropertyType.Enum)
                    serializedProperty.intValue = i;
                else
                    serializedProperty.intValue = i;
            }
            else if (v is float forward)
            {
                serializedProperty.floatValue = forward;
            }
        }

        [MenuItem("Baboon Below/Parts/Apply App Settings")]
        public static void AppSettings()
        {
            var android = NamedBuildTarget.Android;
            PlayerSettings.productName = "Baboon Below";
            PlayerSettings.companyName = "Baboon Below";
            PlayerSettings.bundleVersion = GameConstants.Release;
            PlayerSettings.Android.bundleVersionCode = GameConstants.Build;
            PlayerSettings.SetApplicationIdentifier(android, "com.baboonbelow.vr");
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)32;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)34;
            PlayerSettings.Android.forceInternetPermission = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetManagedStrippingLevel(android, ManagedStrippingLevel.Low);
            PlayerSettings.SetIl2CppCompilerConfiguration(android, Il2CppCompilerConfiguration.Release);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.SplashScreen.backgroundColor = new Color(.05f, .04f, .05f);
            PlayerSettings.Android.blitType = AndroidBlitType.Never;
            PlayerSettings.muteOtherAudioSources = false;
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Icon.png");
            if (icon)
            {
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
                foreach (var kind in PlayerSettings.GetSupportedIconKinds(android))
                {
                    var platformIcons = PlayerSettings.GetPlatformIcons(android, kind);
                    foreach (var platformIcon in platformIcons)
                    {
                        for (int i = 0; i < platformIcon.maxLayerCount; i++)
                            platformIcon.SetTexture(icon, i);
                    }

                    PlayerSettings.SetPlatformIcons(android, kind, platformIcons);
                }
            }

            Say("App settings ready");
        }

        [MenuItem("Baboon Below/Parts/Apply Graphics Settings")]
        public static void Graphics()
        {
            string path = Root + "/Baboon URP.asset";
            string rpath = Root + "/Baboon Renderer.asset";
            var universalRendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rpath);
            if (!universalRendererData)
            {
                universalRendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(universalRendererData, rpath);
                ResourceReloader.TryReloadAllNullIn(universalRendererData, "Packages/com.unity.render-pipelines.universal");
            }

            var universalRenderPipelineAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (!universalRenderPipelineAsset)
            {
                universalRenderPipelineAsset = UniversalRenderPipelineAsset.Create(universalRendererData);
                AssetDatabase.CreateAsset(universalRenderPipelineAsset, path);
            }

            universalRenderPipelineAsset.supportsCameraDepthTexture = false;
            universalRenderPipelineAsset.supportsCameraOpaqueTexture = false;
            universalRenderPipelineAsset.supportsHDR = false;
            universalRenderPipelineAsset.msaaSampleCount = 4;
            universalRenderPipelineAsset.renderScale = 1;
            universalRenderPipelineAsset.shadowDistance = 0;
            universalRenderPipelineAsset.maxAdditionalLightsCount = 0;
            universalRenderPipelineAsset.useSRPBatcher = true;
            var serializedObject = new SerializedObject(universalRenderPipelineAsset);
            Set(serializedObject, "m_MainLightRenderingMode", 0);
            Set(serializedObject, "m_MainLightShadowsSupported", false);
            Set(serializedObject, "m_AdditionalLightsRenderingMode", 0);
            Set(serializedObject, "m_AdditionalLightShadowsSupported", false);
            Set(serializedObject, "m_SupportsLightCookies", false);
            Set(serializedObject, "m_ReflectionProbeBlending", false);
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
            var r = new SerializedObject(universalRendererData);
            Set(r, "m_RenderingMode", 0);
            Set(r, "m_IntermediateTextureMode", 0);
            var serializedProperty = r.FindProperty("postProcessData") ?? r.FindProperty("m_PostProcessData");
            if (serializedProperty != null)
                serializedProperty.objectReferenceValue = null;
            r.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(universalRenderPipelineAsset);
            EditorUtility.SetDirty(universalRendererData);
            AssetDatabase.SaveAssets();
            // every quality level uses it, so the game looks the same everywhere
            var qs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            var ql = qs.FindProperty("m_QualitySettings");
            int keep = QualitySettings.GetQualityLevel();
            var used = new HashSet<int> { keep };
            var per = qs.FindProperty("m_PerPlatformDefaultQuality");
            for (int i = 0; i < per.arraySize; i++)
            {
                var arrayElementAtIndex = per.GetArrayElementAtIndex(i);
                string name = arrayElementAtIndex.FindPropertyRelative("first").stringValue;
                if (name == "Android" || name == "Standalone")
                    used.Add(arrayElementAtIndex.FindPropertyRelative("second").intValue);
            }

            foreach (int i in used)
            {
                if (i < ql.arraySize)
                {
                    var q = ql.GetArrayElementAtIndex(i);
                    q.FindPropertyRelative("customRenderPipeline").objectReferenceValue = universalRenderPipelineAsset;
                    q.FindPropertyRelative("skinWeights").intValue = 2;
                    q.FindPropertyRelative("anisotropicTextures").intValue = 1;
                    q.FindPropertyRelative("vSyncCount").intValue = 0;
                    q.FindPropertyRelative("globalTextureMipmapLimit").intValue = 0;
                }
            }

            qs.ApplyModifiedPropertiesWithoutUndo();
            Say("Graphics ready, quality levels " + string.Join(",", used));
        }

        [MenuItem("Baboon Below/Parts/Apply Headset Settings")]
        public static void Headset()
        {
            FeatureHelpers.RefreshFeatures(BuildTargetGroup.Android);
            var settingsForBuildTargetGroup = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
            if (!settingsForBuildTargetGroup)
            {
                Say("No OpenXR settings for Android");
                return;
            }

            settingsForBuildTargetGroup.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;
            settingsForBuildTargetGroup.depthSubmissionMode = OpenXRSettings.DepthSubmissionMode.None;
            string on = "";
            string off = "";
            foreach (var feature in settingsForBuildTargetGroup.GetFeatures())
            {
                if (!feature)
                    continue;
                string name = feature.GetType().Name;
                bool want = name == "MetaQuestFeature" || name == "OculusTouchControllerProfile"
                    || name == "MetaQuestTouchPlusControllerProfile" || name == "MetaQuestTouchProControllerProfile"
                    || name == "FoveatedRenderingFeature";
                if (feature.enabled != want)
                {
                    feature.enabled = want;
                    EditorUtility.SetDirty(feature);
                }

                if (want)
                    on += name + " ";
                else
                    off += name + " ";
            }

            foreach (var feature in settingsForBuildTargetGroup.GetFeatures())
            {
                if (!feature || feature.GetType().Name != "MetaQuestFeature")
                    continue;
                var serializedObject = new SerializedObject(feature);
                var serializedProperty = serializedObject.FindProperty("targetDevices");
                for (int i = 0; serializedProperty != null && i < serializedProperty.arraySize; i++)
                {
                    var arrayElementAtIndex = serializedProperty.GetArrayElementAtIndex(i);
                    arrayElementAtIndex.FindPropertyRelative("enabled").boolValue = arrayElementAtIndex
                        .FindPropertyRelative("manifestName").stringValue != "quest";
                }

                serializedObject.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(feature);
            }

            foreach (var feature in settingsForBuildTargetGroup.GetFeatures())
            {
                if (!feature || feature.GetType().Name != "FoveatedRenderingFeature")
                    continue;
                var serializedObject = new SerializedObject(feature);
                var eye = serializedObject.FindProperty("useEyeTracking");
                if (eye != null)
                    eye.boolValue = false;
                serializedObject.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(feature);
            }

            EditorUtility.SetDirty(settingsForBuildTargetGroup);
            AssetDatabase.SaveAssets();
            Say("Headset features on: " + on + " | off: " + off);
        }

        [MenuItem("Baboon Below/1  Set Up Everything")]
        public static string All()
        {
            Log = "";
            try
            {
                MakeFont();
                AppSettings();
                Graphics();
                BBShaders.Keep();
                Headset();
                MakeScene();
                AssetDatabase.SaveAssets();
            }
            catch (Exception error)
            {
                Say("FAILED " + error);
            }

            return Log;
        }

        internal static bool Auto;
        const string Updater = Root + "/Plugins/Android/Updater.java";
    }
}
