using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Rendering;
using UnityEngine;

namespace BB.EditorTools
{
    /// <summary>Makes sure every version of the game's shaders that is needed ends up in the app, and writes down which ones did.</summary>
    public sealed class BBShaders : IPreprocessShaders, IPreprocessBuildWithReport
    {
        static readonly string[] all = { "World", "Char", "Fx", "Lava", "Flame", "Barrier", "Sky" }; static string Log => Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/shader_log.txt")); public int callbackOrder => 9000;
        /// <summary>One material per shader with "many copies at once" switched on, so that version is not thrown away.</summary>
        [MenuItem("Baboon Below/Parts/Keep Shader Versions")]
        public static void Keep()
        {
            string dir = BBSetup.Root + "/Resources/Keep"; Directory.CreateDirectory(dir); foreach (var n in all) { var s = Shader.Find("BB/" + n); if (!s) { Debug.LogWarning("[Baboon Below] shader missing: " + n); continue; } string p = dir + "/keep_" + n + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (!m) { m = new Material(s); AssetDatabase.CreateAsset(m, p); } m.enableInstancing = true; EditorUtility.SetDirty(m); } AssetDatabase.SaveAssets();
        }
        public void OnPreprocessBuild(BuildReport r) { try { Directory.CreateDirectory(Path.GetDirectoryName(Log)); File.WriteAllText(Log, "shader versions for " + r.summary.platform + "\n"); } catch (IOException) { } }
        public void OnProcessShader(Shader s, ShaderSnippetData d, IList<ShaderCompilerData> data)
        {
            if (!s.name.StartsWith("BB/") && !s.name.StartsWith("TextMeshPro/Mobile")) return; string t = ""; foreach (var q in data) { string k = ""; foreach (var w in q.shaderKeywordSet.GetShaderKeywords()) k += w.name + " "; t += s.name + " " + d.shaderType + " " + d.passName + " " + q.shaderCompilerPlatform + ": " + k + "\n"; } try { File.AppendAllText(Log, t); } catch (IOException) { }
        }
    }
}
