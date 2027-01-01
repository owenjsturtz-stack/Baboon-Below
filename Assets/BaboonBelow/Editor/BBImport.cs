using UnityEditor;
using UnityEngine;

namespace BB.EditorTools
{
    /// <summary>Picks the right import settings for everything inside the Baboon Below folder.</summary>
    sealed class BBImport : AssetPostprocessor
    {
        bool Ours => assetPath.Contains("/BaboonBelow/") || assetPath.Contains("/Blender_Assets/");

        public override uint GetVersion() => 8;
        static bool Kit(string name) => name == "Props" || name == "Items" || name == "Hall" || name == "Gear" || name == "Machine"
            || name == "Owner" || name == "Decor" || name == "Staff" || name == "Camera" || name == "Ruins"
            || name == "Camp";
        void OnPreprocessTexture()
        {
            if (!Ours || !assetPath.Contains("/Tex/"))
                return;
            var textureImporter = (TextureImporter)assetImporter;
            string name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            bool data = name.EndsWith("_n") || name == "fx_noise";
            bool fx = name.StartsWith("fx_") && name != "fx_noise" || name == "icons";
            int size = name.StartsWith("Props_") || name.StartsWith("Items_") || name.StartsWith("Hall_") || name.StartsWith("Gear_")
                || name.StartsWith("Decor_") || name.StartsWith("Ruins_") || name.StartsWith("Camp_") ? 4096 : fx || name == "fx_noise" || name == "detail_n" || name.StartsWith("Camera_") ? 1024
                : 2048;
            textureImporter.textureType = TextureImporterType.Default;
            textureImporter.sRGBTexture = !data;
            textureImporter.mipmapEnabled = true;
            textureImporter.anisoLevel = fx ? 1 : 3;
            textureImporter.filterMode = FilterMode.Trilinear;
            textureImporter.wrapMode = fx ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            textureImporter.alphaIsTransparency = false;
            textureImporter.isReadable = false;
            textureImporter.maxTextureSize = size;
            textureImporter.textureCompression = TextureImporterCompression.Compressed;
            textureImporter.streamingMipmaps = false;
            var platformTextureSettings = textureImporter.GetPlatformTextureSettings("Android");
            platformTextureSettings.overridden = true;
            platformTextureSettings.maxTextureSize = size;
            platformTextureSettings.format = name.EndsWith("_n") || fx ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6;
            platformTextureSettings.compressionQuality = 50;
            textureImporter.SetPlatformTextureSettings(platformTextureSettings);
            var textureImporterPlatformSettings = textureImporter.GetPlatformTextureSettings("Standalone");
            textureImporterPlatformSettings.overridden = true;
            textureImporterPlatformSettings.maxTextureSize = size;
            textureImporterPlatformSettings.format = TextureImporterFormat.BC7;
            textureImporterPlatformSettings.compressionQuality = 0;
            textureImporter.SetPlatformTextureSettings(textureImporterPlatformSettings);
        }

        void OnPreprocessModel()
        {
            if (!Ours)
                return;
            var modelImporter = (ModelImporter)assetImporter;
            string name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            bool kit = Kit(name);
            modelImporter.bakeAxisConversion = false;
            modelImporter.materialImportMode = ModelImporterMaterialImportMode.None;
            modelImporter.importAnimation = false;
            modelImporter.animationType = kit ? ModelImporterAnimationType.None : ModelImporterAnimationType.Generic;
            modelImporter.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            modelImporter.importBlendShapes = false;
            modelImporter.importCameras = false;
            modelImporter.importLights = false;
            modelImporter.importVisibility = false;
            modelImporter.importNormals = ModelImporterNormals.Import;
            modelImporter.importTangents = ModelImporterTangents.CalculateMikk;
            modelImporter.meshCompression = ModelImporterMeshCompression.Off;
            modelImporter.isReadable = kit;
            modelImporter.optimizeMeshPolygons = true;
            modelImporter.optimizeMeshVertices = true;
            modelImporter.addCollider = false;
            modelImporter.skinWeights = ModelImporterSkinWeights.Custom;
            modelImporter.maxBonesPerVertex = 2;
            modelImporter.minBoneWeight = .02f;
        }

        /// <summary>Loose parts get their turn and size written into the mesh, so the game can draw them directly. Bodies lose the unused animator.</summary>
        void OnPostprocessModel(GameObject root)
        {
            if (!Ours)
                return;
            foreach (var animator in root.GetComponentsInChildren<Animator>(true))
                Object.DestroyImmediate(animator);
            string name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            if (!Kit(name))
                return;
            foreach (var meshFilter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = meshFilter.sharedMesh;
                if (!mesh)
                    continue;
                var x = meshFilter.transform;
                var tRS = Matrix4x4.TRS(Vector3.zero, x.rotation, x.lossyScale);
                var v = mesh.vertices;
                var nn = mesh.normals;
                var tt = mesh.tangents;
                for (int i = 0; i < v.Length; i++)
                {
                    v[i] = tRS.MultiplyPoint3x4(v[i]);
                    nn[i] = (x.rotation * nn[i]).normalized;
                    if (tt.Length == v.Length)
                    {
                        var other = x.rotation * new Vector3(tt[i].x, tt[i].y, tt[i].z);
                        tt[i] = new Vector4(other.x, other.y, other.z, tt[i].w);
                    }
                }

                mesh.vertices = v;
                mesh.normals = nn;
                mesh.tangents = tt;
                mesh.RecalculateBounds();
            }

            foreach (var meshFilter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                meshFilter.transform.localPosition = Vector3.zero;
                meshFilter.transform.localRotation = Quaternion.identity;
                meshFilter.transform.localScale = Vector3.one;
            }
        }

        void OnPreprocessAudio()
        {
            if (!Ours)
                return;
            var audioImporter = (AudioImporter)assetImporter;
            string name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            var audioImporterSampleSettings = audioImporter.defaultSampleSettings;
            if (name.StartsWith("m_") || name.StartsWith("a_"))
            {
                audioImporter.forceToMono = false;
                audioImporterSampleSettings.loadType = AudioClipLoadType.Streaming;
                audioImporterSampleSettings.compressionFormat = AudioCompressionFormat.Vorbis;
                audioImporterSampleSettings.quality = .42f;
                audioImporterSampleSettings.preloadAudioData = false;
            }
            else if (name.StartsWith("j_"))
            {
                audioImporter.forceToMono = false;
                audioImporterSampleSettings.loadType = AudioClipLoadType.CompressedInMemory;
                audioImporterSampleSettings.compressionFormat = AudioCompressionFormat.Vorbis;
                audioImporterSampleSettings.quality = .5f;
            }
            else
            {
                audioImporter.forceToMono = true;
                audioImporterSampleSettings.loadType = AudioClipLoadType.DecompressOnLoad;
                audioImporterSampleSettings.compressionFormat = AudioCompressionFormat.ADPCM;
            }

            audioImporter.defaultSampleSettings = audioImporterSampleSettings;
        }
    }
}
