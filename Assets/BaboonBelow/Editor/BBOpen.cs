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
        const string Menu_ = "Baboon Below/Play Always Starts The Game", Key = "BaboonBelow.PlayAnyScene", Dir = BBSetup.Root + "/Preview", Pack = Dir + "/Camp picture.asset"; public const string Group = "Camp (a picture for editing, the game builds its own)";

        static BBOpen()
        {
            if (Application.isBatchMode) return; EditorApplication.delayCall += First; EditorSceneManager.sceneOpened += (s, m) => Light();
            EditorApplication.playModeStateChanged += c => { if (c == PlayModeStateChange.EnteredEditMode) { Fresh(); Light(); } };
        }
        static bool On { get => EditorUserSettings.GetConfigValue(Key) != "no"; set => EditorUserSettings.SetConfigValue(Key, value ? "yes" : "no"); }
        static void First()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return; Fresh();
            if (!SessionState.GetBool(Key, false)) { SessionState.SetBool(Key, true); var s = SceneManager.GetActiveScene(); if (On && s.path != BBSetup.Scene && !s.isDirty && (s.path == "" || s.path.EndsWith("/SampleScene.unity") || s.path.Contains("/_Recovery/")) && File.Exists(BBSetup.Scene)) EditorSceneManager.OpenScene(BBSetup.Scene); }
            Light();
        }
        /// <summary>Play starts the game from every scene, and always with a clean start. (Skipping the clean start made the second Play go wrong.)</summary>
        static void Fresh()
        {
            EditorSceneManager.playModeStartScene = On ? AssetDatabase.LoadAssetAtPath<SceneAsset>(BBSetup.Scene) : null; if (EditorSettings.enterPlayModeOptionsEnabled) { EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.None; EditorSettings.enterPlayModeOptionsEnabled = false; }
        }
        [MenuItem(Menu_, false, 40)] static void Toggle() { On = !On; Fresh(); }
        [MenuItem(Menu_, true)] static bool ToggleShown() { Menu.SetChecked(Menu_, On); return true; }
        [MenuItem("Baboon Below/Open The Game Scene", false, 41)]
        public static void Open() { if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(BBSetup.Scene); }

        /// <summary>The game's shaders take fog and light from the running game. While editing nothing runs, so set them here.</summary>
        public static void Light() { if (Application.isPlaying) return; Rig.I = null; Look.Clear(); Look.gloom = 0; Look.Set(Biome.All[3]); Look.Tick(0); SceneView.RepaintAll(); }

        // ---------- the picture of the camp
        [MenuItem("Baboon Below/Parts/Make Camp Picture")]
        public static void Picture()
        {
            var s = SceneManager.GetActiveScene(); if (Application.isPlaying || s.path != BBSetup.Scene) { Debug.LogWarning("[Baboon Below] Open the game scene first"); return; }
            foreach (var g in s.GetRootGameObjects()) if (g.CompareTag("EditorOnly")) Object.DestroyImmediate(g);
            AssetDatabase.DeleteAsset(Pack); Transform root = null; Main.I = Object.FindAnyObjectByType<Main>(); Inp.mode = Inp.Mode.XR; Save.D = new SaveData { name = "You" };
            try { Res.Init(); World.Forget(); Btn.Forget(); Look.gloom = 0; Look.Set(Biome.All[3]); Look.Tick(0); root = Camp.Preview(); root.SetParent(null, true); Pack_(root.gameObject); }
            catch (System.Exception e) { Debug.LogException(e); if (root) Object.DestroyImmediate(root.gameObject); return; }
            finally { Main.I = null; Inp.mode = Inp.Mode.Desktop; World.Forget(); Btn.Forget(); Res.Init(); }
            root.name = Group; var cg = new GameObject("Editing camera") { tag = "EditorOnly" }; var c = cg.AddComponent<Camera>(); c.transform.SetPositionAndRotation(new Vector3(1.9f, 1.75f, -7.6f), Quaternion.Euler(6, -9, 0)); c.fieldOfView = 62; c.nearClipPlane = .05f; c.farClipPlane = 600; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Biome.All[3].fog; c.allowHDR = false;
            Light(); EditorSceneManager.MarkSceneDirty(s); EditorSceneManager.SaveScene(s); var v = SceneView.lastActiveSceneView; if (v) { v.sceneViewState.showSkybox = false; v.LookAt(new Vector3(0, 1.4f, 2.5f), Quaternion.Euler(14, -12, 0), 6.5f, false, true); v.Repaint(); } Debug.Log("[Baboon Below] camp picture made");
        }
        /// <summary>Turns the freshly built camp into normal saved objects: meshes and materials go into one file, writing becomes plain meshes.</summary>
        static void Pack_(GameObject root)
        {
            foreach (var c in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            var text = new Dictionary<Material, List<CombineInstance>>(); var inv = root.transform.worldToLocalMatrix;
            foreach (var t in root.GetComponentsInChildren<TextMeshPro>(true))
            {
                if (t.gameObject.activeInHierarchy) { t.ForceMeshUpdate(true, true); var m = t.mesh; if (m && m.vertexCount > 0) { var k = Object.Instantiate(m); if (!text.TryGetValue(t.fontSharedMaterial, out var l)) text[t.fontSharedMaterial] = l = new List<CombineInstance>(); l.Add(new CombineInstance { mesh = k, transform = inv * t.transform.localToWorldMatrix }); } } Object.DestroyImmediate(t.gameObject);
            }
            foreach (var kv in text) { var m = new Mesh { name = "writing", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.CombineMeshes(kv.Value.ToArray(), true, true); foreach (var q in kv.Value) Object.DestroyImmediate(q.mesh); var g = new GameObject("writing", typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(root.transform, false); g.GetComponent<MeshFilter>().sharedMesh = m; g.GetComponent<MeshRenderer>().sharedMaterial = kv.Key; }
            var tr = root.GetComponentsInChildren<Transform>(true); for (int i = tr.Length - 1; i > 0; i--) if (tr[i] && tr[i].childCount == 0 && tr[i].GetComponents<Component>().Length == 1 && !tr[i].GetComponentInParent<Animator>(true) && !Bone(tr[i])) Object.DestroyImmediate(tr[i].gameObject);
            Directory.CreateDirectory(Dir); var main = new Mesh { name = "Camp picture" }; AssetDatabase.CreateAsset(main, Pack); var done = new HashSet<Object>();
            void Keep(Object o, string n) { if (!o || o == Texture2D.whiteTexture || EditorUtility.IsPersistent(o) || !done.Add(o)) return; o.hideFlags = HideFlags.None; if (string.IsNullOrEmpty(o.name)) o.name = n; AssetDatabase.AddObjectToAsset(o, Pack); }
            foreach (var r in root.GetComponentsInChildren<Renderer>(true)) { Keep(r is SkinnedMeshRenderer sk ? sk.sharedMesh : r.GetComponent<MeshFilter>() ? r.GetComponent<MeshFilter>().sharedMesh : null, r.name); foreach (var m in r.sharedMaterials) { if (!m) continue; foreach (int id in m.GetTexturePropertyNameIDs()) Keep(m.GetTexture(id), "picture"); Keep(m, "material"); } }
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) { t.gameObject.hideFlags = HideFlags.None; } root.tag = "EditorOnly"; AssetDatabase.SaveAssets();
        }
        static bool Bone(Transform t) { for (var p = t; p; p = p.parent) if (p.name == "Baboon" || p.name == "model") return true; return false; }
    }
}
