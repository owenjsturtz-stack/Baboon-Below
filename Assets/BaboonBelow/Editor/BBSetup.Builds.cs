using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace BB.EditorTools
{
    /// <summary>Makes the game files: Quest, the auto-update app, Windows and the test build.</summary>
    public static partial class BBSetup
    {
        // ---------- making the app
        static string Out(string f)
        {
            var fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds"));
            Directory.CreateDirectory(fullPath);
            return Path.Combine(fullPath, f);
        }

        /// <summary>Unity writes the account name and cloud ID of the project's owner into every game file. Players have no need to see them, so they are left out while building and put back afterwards. The game also must not send statistics about the player's device to Unity.</summary>
        static Action HideOwner()
        {
            string[] n = { "organizationId", "cloudProjectId", "projectName" };
            var was = new string[n.Length];
            bool services = false;
            bool stats = false;
            void Set(bool back)
            {
                var all = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
                if (all.Length == 0)
                    return;
                var serializedObject = new SerializedObject(all[0]);
                for (int i = 0; i < n.Length; i++)
                {
                    var serializedProperty = serializedObject.FindProperty(n[i]);
                    if (serializedProperty == null)
                        continue;
                    if (back)
                    {
                        serializedProperty.stringValue = was[i];
                    }
                    else
                    {
                        was[i] = serializedProperty.stringValue;
                        serializedProperty.stringValue = "";
                    }
                }

                var q = serializedObject.FindProperty("submitAnalytics");
                if (q != null)
                {
                    if (back)
                    {
                        q.boolValue = stats;
                    }
                    else
                    {
                        stats = q.boolValue;
                        q.boolValue = false;
                    }
                }

                serializedObject.ApplyModifiedPropertiesWithoutUndo();
            }

            // Unity switches its services off for a project without an ID, so remember that setting too
            void Services(bool back)
            {
                var all = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/UnityConnectSettings.asset");
                if (all.Length == 0)
                    return;
                var serializedObject = new SerializedObject(all[0]);
                var serializedProperty = serializedObject.FindProperty("m_Enabled");
                if (serializedProperty == null)
                    return;
                if (back)
                    serializedProperty.boolValue = services;
                else
                    services = serializedProperty.boolValue;
                serializedObject.ApplyModifiedPropertiesWithoutUndo();
            }

            Services(false);
            Set(false);
            return () =>
            {
                Set(true);
                Services(true);
                AssetDatabase.SaveAssets();
            };
        }

        /// <summary>Online play needs the number that this project has at Unity's services. It goes into a small file that only exists while the game is being built.</summary>
        static Action Online()
        {
            const string f = "Assets/BaboonBelow/Resources/online.txt";
            string id = CloudProjectSettings.projectId;
            if (string.IsNullOrEmpty(id))
                id = Application.cloudProjectId;
            if (string.IsNullOrEmpty(id))
            {
                Say("NO ONLINE PLAY in this version. Link the project under Edit > Project Settings > Services first");
                return () =>
                {
                };
            }

            File.WriteAllText(f, id);
            AssetDatabase.ImportAsset(f, ImportAssetOptions.ForceSynchronousImport);
            return () => AssetDatabase.DeleteAsset(f);
        }

        /// <summary>The version comes from the code (K.Release and K.Build). The project settings stay as they are.</summary>
        static Action Numbers()
        {
            string value = PlayerSettings.bundleVersion;
            int count = PlayerSettings.Android.bundleVersionCode;
            PlayerSettings.bundleVersion = GameConstants.Release;
            PlayerSettings.Android.bundleVersionCode = GameConstants.Build;
            return () =>
            {
                PlayerSettings.bundleVersion = value;
                PlayerSettings.Android.bundleVersionCode = count;
            };
        }

        /// <summary>Every update has to be signed with the same key, or headsets refuse it. The key lies next to the project folder and never inside it, so it can not end up on the internet.</summary>
        static Action Sign()
        {
            string fullPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Baboon Below signing key"));
            string key = Path.Combine(fullPath, "baboonbelow.keystore");
            string combine = Path.Combine(fullPath, "password.txt");
            if (!File.Exists(key) || !File.Exists(combine))
            {
                Say("NO SIGNING KEY in " + fullPath + ". This app is only good for trying out: it can not update the real one");
                return () =>
                {
                };
            }

            bool was = PlayerSettings.Android.useCustomKeystore;
            string name = PlayerSettings.Android.keystoreName;
            string first = PlayerSettings.Android.keyaliasName;
            string part = File.ReadAllText(combine).Trim();
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = key;
            PlayerSettings.Android.keystorePass = part;
            PlayerSettings.Android.keyaliasName = "baboonbelow";
            PlayerSettings.Android.keyaliasPass = part;
            Say("Signing with the key in " + fullPath);
            return () =>
            {
                PlayerSettings.Android.keystorePass = PlayerSettings.Android.keyaliasPass = "";
                PlayerSettings.Android.keyaliasName = first;
                PlayerSettings.Android.keystoreName = name;
                PlayerSettings.Android.useCustomKeystore = was;
                if (name == "")
                    Clear("AndroidKeystoreName");
            };
        }

        /// <summary>Unity writes a leftover into an empty setting. This makes it empty again.</summary>
        static void Clear(string setting)
        {
            var all = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (all.Length == 0)
                return;
            var serializedObject = new SerializedObject(all[0]);
            var serializedProperty = serializedObject.FindProperty(setting);
            if (serializedProperty == null)
                return;
            serializedProperty.stringValue = "";
            serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        static string Build(BuildTarget buildTarget, string file, BuildOptions buildOptions)
        {
            AssetDatabase.SaveAssets();
            var online = Online();
            var numbers = Numbers();
            var show = HideOwner();
            try
            {
                return Make(buildTarget, file, buildOptions);
            }
            finally
            {
                numbers();
                show();
                online();
            }
        }

        static string Make(BuildTarget buildTarget, string file, BuildOptions buildOptions)
        {
            var buildPlayer = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene }, target = buildTarget,
                targetGroup = buildTarget == BuildTarget.Android ? BuildTargetGroup.Android : BuildTargetGroup.Standalone,
                locationPathName = file, options = buildOptions });
            string text = buildPlayer.summary.result + " size " + buildPlayer.summary.totalSize / 1048576 + " MB errors "
                + buildPlayer.summary.totalErrors + " time " + buildPlayer.summary.totalTime;
            foreach (var step in buildPlayer.steps)
            {
                foreach (var message in step.messages)
                {
                    if (message.type == LogType.Error || message.type == LogType.Exception)
                        text += "\n" + message.content;
                }
            }

            File.WriteAllText(Out("last_build.txt"), text + "\n" + file);
            Say(text);
            return text;
        }

        [MenuItem("Baboon Below/2  Build Quest App (APK)")]
        public static void Quest() => Apk("BaboonBelow.apk", false);
        /// <summary>The same game with an installer in it. It looks on GitHub for newer versions. This one is never for the Meta store.</summary>
        [MenuItem("Baboon Below/4  Build Auto-Update Quest App (APK)")]
        public static void QuestAuto() => Apk("BaboonBelow-AutoUpdate.apk", true);
        static void Apk(string file, bool auto)
        {
            var java = AssetImporter.GetAtPath(Updater) as PluginImporter;
            if (!java)
            {
                Say("the update part is missing: " + Updater);
                if (auto)
                    return;
            }
            else
            {
                java.SetIncludeInBuildDelegate(_ => Auto);
            }

            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            // the headset shows our own start picture, so Unity's logo would only make people wait longer
            bool logo = PlayerSettings.SplashScreen.show;
            var key = Sign();
            PlayerSettings.SplashScreen.show = false;
            Auto = auto;
            try
            {
                Build(BuildTarget.Android, Out(file), BuildOptions.CompressWithLz4HC);
            }
            finally
            {
                Auto = false;
                PlayerSettings.SplashScreen.show = logo;
                key();
                AssetDatabase.SaveAssets();
            }
        }

        [MenuItem("Baboon Below/3  Build PC Version (private test mode)")]
        public static void Pc()
        {
            Win("PC version/BaboonBelow.exe", BuildOptions.None);
            string bc = Out("PC version/BaboonBelow_Data/boot.config");
            if (File.Exists(bc))
                File.WriteAllLines(bc,
                    System.Linq.Enumerable.Where(File.ReadAllLines(bc),
                    line => !line.StartsWith("xrsdk-pre-init"))); // ask the VR software once, not twice: starts faster
            File.WriteAllText(Out("PC version/PRIVATE TEST MODE.txt"),
                "This file switches on private test mode.\r\n\r\nWith it, you can play Baboon Below on this PC with keyboard and mouse to try things out.\r\nPrivate test games are hidden from other players.\r\n\r\nWithout this file the game only starts with a VR headset.\r\nIf a headset is connected, the game always uses it.\r\n");
        }

        [MenuItem("Baboon Below/Parts/Build Windows Test")]
        public static void WindowsTest() => Win("WindowsTest/BaboonBelow.exe", BuildOptions.Development);
        static void Win(string file, BuildOptions buildOptions)
        {
            var standalone = NamedBuildTarget.Standalone;
            var was = PlayerSettings.GetScriptingBackend(standalone);
            PlayerSettings.SetScriptingBackend(standalone, ScriptingImplementation.Mono2x);
            try
            {
                Build(BuildTarget.StandaloneWindows64, Out(file), buildOptions);
            }
            finally
            {
                PlayerSettings.SetScriptingBackend(standalone, was);
            }
        }
    }
}
