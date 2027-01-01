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
    public sealed class BBShaders : IPreprocessShaders, IPreprocessComputeShaders, IPreprocessBuildWithReport
    {
        static readonly string[] all = { "World", "Char", "Fx", "Lava", "Flame", "Barrier", "Sky" };
        static string Log => Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/shader_log.txt"));
        public int callbackOrder => 9000;

        /// <summary>One material per shader with "many copies at once" switched on, so that version is not thrown away.</summary>
        [MenuItem("Baboon Below/Parts/Keep Shader Versions")]
        public static void Keep()
        {
            string dir = BBSetup.Root + "/Resources/Keep";
            Directory.CreateDirectory(dir);
            foreach (var name in all)
            {
                var find = Shader.Find("BB/" + name);
                if (!find)
                {
                    Debug.LogWarning("[Baboon Below] shader missing: " + name);
                    continue;
                }

                string part = dir + "/keep_" + name + ".mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(part);
                if (!material)
                {
                    material = new Material(find);
                    AssetDatabase.CreateAsset(material, part);
                }

                material.enableInstancing = true;
                EditorUtility.SetDirty(material);
            }

            AssetDatabase.SaveAssets();
        }

        public void OnPreprocessBuild(BuildReport buildReport)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Log));
                File.WriteAllText(Log, "shader versions for " + buildReport.summary.platform + "\n");
            }
            catch (IOException)
            {
            }
        }

        /// <summary>The AI assistant of Unity only helps while making the game. Its shaders stay out of the app.</summary>
        static bool OnlyForTheEditor(Object shader) => AssetDatabase.GetAssetPath(shader).StartsWith("Packages/com.unity.ai.");

        public void OnProcessComputeShader(ComputeShader shader, string kernelName, IList<ShaderCompilerData> data)
        {
            if (OnlyForTheEditor(shader))
                data.Clear();
        }

        public void OnProcessShader(Shader shader, ShaderSnippetData shaderSnippetData, IList<ShaderCompilerData> data)
        {
            if (OnlyForTheEditor(shader))
            {
                data.Clear();
                return;
            }

            if (!shader.name.StartsWith("BB/") && !shader.name.StartsWith("TextMeshPro/Mobile"))
                return;
            string text = "";
            foreach (var shaderCompilerData in data)
            {
                string key = "";
                foreach (var shaderKeyword in shaderCompilerData.shaderKeywordSet.GetShaderKeywords())
                    key += shaderKeyword.name + " ";
                text += shader.name + " " + shaderSnippetData.shaderType + " " + shaderSnippetData.passName + " "
                    + shaderCompilerData.shaderCompilerPlatform + ": " + key + "\n";
            }

            try
            {
                File.AppendAllText(Log, text);
            }
            catch (IOException)
            {
            }
        }
    }
}
