using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BB.EditorTools
{
    /// <summary>Opens the game together with the project, lets Play always start the game, and shows the camp in the scene while you are editing.</summary>
    [InitializeOnLoad]
    public static class BBOpen
    {
        const string Menu_ = "Baboon Below/Play Always Starts The Game";
        const string Key = "BaboonBelow.PlayAnyScene";
        const string Dir = BBSetup.Root + "/Preview";
        const string Pack = Dir + "/Camp picture.asset";
        public const string Group = "Camp (a picture for editing, the game builds its own)";
        static BBOpen()
        {
            if (Application.isBatchMode)
                return;
            EditorApplication.delayCall += First;
            EditorSceneManager.sceneOpened += (scene, openSceneMode) => Light();
            EditorApplication.playModeStateChanged += playModeStateChange =>
            {
                if (playModeStateChange == PlayModeStateChange.EnteredEditMode)
                {
                    Fresh();
                    Light();
                }
            };
        }

        static bool On { get => EditorUserSettings.GetConfigValue(Key) != "no"; set => EditorUserSettings.SetConfigValue(Key,
            value ? "yes" : "no"); }

        static void First()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            Fresh();
            if (!SessionState.GetBool(Key, false))
            {
                SessionState.SetBool(Key, true);
                var activeScene = SceneManager.GetActiveScene();
                if (On && activeScene.path != BBSetup.Scene && !activeScene.isDirty
                    && (activeScene.path == "" || activeScene.path.EndsWith("/SampleScene.unity")
                    || activeScene.path.Contains("/_Recovery/")) && File.Exists(BBSetup.Scene))
                    EditorSceneManager.OpenScene(BBSetup.Scene);
            }

            Light();
        }

        /// <summary>Play starts the game from every scene, and always with a clean start. (Skipping the clean start made the second Play go wrong.)</summary>
        static void Fresh()
        {
            EditorSceneManager.playModeStartScene = On ? AssetDatabase.LoadAssetAtPath<SceneAsset>(BBSetup.Scene) : null;
            if (EditorSettings.enterPlayModeOptionsEnabled)
            {
                EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.None;
                EditorSettings.enterPlayModeOptionsEnabled = false;
            }
        }

        [MenuItem(Menu_, false, 40)]
        static void Toggle()
        {
            On = !On;
            Fresh();
        }

        [MenuItem(Menu_, true)]
        static bool ToggleShown()
        {
            Menu.SetChecked(Menu_, On);
            return true;
        }

        [MenuItem("Baboon Below/Open The Game Scene", false, 41)]
        public static void Open()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(BBSetup.Scene);
        }

        /// <summary>The game's shaders take fog and light from the running game. While editing nothing runs, so set them here.</summary>
        public static void Light()
        {
            if (Application.isPlaying)
                return;
            PlayerMovement.Instance = null;
            Atmosphere.Clear();
            Atmosphere.gloom = 0;
            Atmosphere.Use(Biome.All[3]);
            Atmosphere.Tick(0);
            SceneView.RepaintAll();
        }

        // ---------- the picture of the camp
        [MenuItem("Baboon Below/Parts/Make Camp Picture")]
        public static void Picture()
        {
            var activeScene = SceneManager.GetActiveScene();
            if (Application.isPlaying || activeScene.path != BBSetup.Scene)
            {
                Debug.LogWarning("[Baboon Below] Open the game scene first");
                return;
            }

            foreach (var created in activeScene.GetRootGameObjects())
            {
                if (created.CompareTag("EditorOnly"))
                    Object.DestroyImmediate(created);
            }

            AssetDatabase.DeleteAsset(Pack);
            Transform root = null;
            GameManager.Instance = Object.FindAnyObjectByType<GameManager>();
            ControllerInput.mode = ControllerInput.Mode.XR;
            SaveSystem.Data = new SaveData { name = "You" };
            try
            {
                AssetLoader.Init();
                World.Forget();
                PushButton.Forget();
                Atmosphere.gloom = 0;
                Atmosphere.Use(Biome.All[3]);
                Atmosphere.Tick(0);
                root = CastleHub.Preview();
                root.SetParent(null, true);
                Pack_(root.gameObject);
            }
            catch (System.Exception error)
            {
                Debug.LogException(error);
                if (root)
                    Object.DestroyImmediate(root.gameObject);
                return;
            }
            finally
            {
                GameManager.Instance = null;
                ControllerInput.mode = ControllerInput.Mode.Desktop;
                World.Forget();
                PushButton.Forget();
                AssetLoader.Init();
            }

            root.name = Group;
            var model = new GameObject("Editing camera") { tag = "EditorOnly" };
            var camera = model.AddComponent<Camera>();
            camera.transform.SetPositionAndRotation(new Vector3(1.9f, 1.75f, -7.6f), Quaternion.Euler(6, -9, 0));
            camera.fieldOfView = 62;
            camera.nearClipPlane = .05f;
            camera.farClipPlane = 600;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Biome.All[3].fog;
            camera.allowHDR = false;
            Light();
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);
            var sceneView = SceneView.lastActiveSceneView;
            if (sceneView)
            {
                sceneView.sceneViewState.showSkybox = false;
                sceneView.LookAt(new Vector3(0, 1.4f, 2.5f), Quaternion.Euler(14, -12, 0), 6.5f, false, true);
                sceneView.Repaint();
            }

            Debug.Log("[Baboon Below] camp picture made");
        }

        /// <summary>Turns the freshly built camp into normal saved objects: meshes and materials go into one file, writing becomes plain meshes.</summary>
        static void Pack_(GameObject root)
        {
            foreach (var collider in root.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(collider);
            var text = new Dictionary<Material, List<CombineInstance>>();
            var matrix = root.transform.worldToLocalMatrix;
            foreach (var label in root.GetComponentsInChildren<TextMeshPro>(true))
            {
                if (label.gameObject.activeInHierarchy)
                {
                    label.ForceMeshUpdate(true, true);
                    var m = label.mesh;
                    if (m && m.vertexCount > 0)
                    {
                        var instantiate = Object.Instantiate(m);
                        if (!text.TryGetValue(label.fontSharedMaterial, out var combineInstances))
                            text[label.fontSharedMaterial] = combineInstances = new List<CombineInstance>();
                        combineInstances.Add(new CombineInstance { mesh = instantiate,
                            transform = matrix * label.transform.localToWorldMatrix });
                    }
                }

                Object.DestroyImmediate(label.gameObject);
            }

            foreach (var kv in text)
            {
                var m = new Mesh { name = "writing", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                m.CombineMeshes(kv.Value.ToArray(), true, true);
                foreach (var combineInstance in kv.Value)
                    Object.DestroyImmediate(combineInstance.mesh);
                var created = new GameObject("writing", typeof(MeshFilter), typeof(MeshRenderer));
                created.transform.SetParent(root.transform, false);
                created.GetComponent<MeshFilter>().sharedMesh = m;
                created.GetComponent<MeshRenderer>().sharedMaterial = kv.Key;
            }

            var transforms = root.GetComponentsInChildren<Transform>(true);
            for (int i = transforms.Length - 1; i > 0; i--)
            {
                if (transforms[i] && transforms[i].childCount == 0 && transforms[i].GetComponents<Component>().Length == 1
                    && !transforms[i].GetComponentInParent<Animator>(true) && !Bone(transforms[i]))
                    Object.DestroyImmediate(transforms[i].gameObject);
            }

            Directory.CreateDirectory(Dir);
            var main = new Mesh { name = "Camp picture" };
            AssetDatabase.CreateAsset(main, Pack);
            var done = new HashSet<Object>();
            void Keep(Object o, string n)
            {
                if (!o || o == Texture2D.whiteTexture || EditorUtility.IsPersistent(o) || !done.Add(o))
                    return;
                o.hideFlags = HideFlags.None;
                if (string.IsNullOrEmpty(o.name))
                    o.name = n;
                AssetDatabase.AddObjectToAsset(o, Pack);
            }

            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                Keep(renderer is SkinnedMeshRenderer skinnedMeshRenderer ? skinnedMeshRenderer.sharedMesh
                    : renderer.GetComponent<MeshFilter>() ? renderer.GetComponent<MeshFilter>().sharedMesh : null, renderer.name);
                foreach (var material in renderer.sharedMaterials)
                {
                    if (!material)
                        continue;
                    foreach (int texturePropertyNameID in material.GetTexturePropertyNameIDs())
                        Keep(material.GetTexture(texturePropertyNameID), "picture");
                    Keep(material, "material");
                }
            }

            foreach (var target in root.GetComponentsInChildren<Transform>(true))
            {
                target.gameObject.hideFlags = HideFlags.None;
            }

            root.tag = "EditorOnly";
            AssetDatabase.SaveAssets();
        }

        static bool Bone(Transform target)
        {
            for (var p = target; p; p = p.parent)
            {
                if (p.name == "Baboon" || p.name == "model")
                    return true;
            }

            return false;
        }
    }
}
