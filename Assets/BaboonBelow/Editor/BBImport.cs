using UnityEditor;
using UnityEngine;

namespace BB.EditorTools
{
    /// <summary>Picks the right import settings for everything inside the Baboon Below folder.</summary>
    sealed class BBImport : AssetPostprocessor
    {
        bool Ours => assetPath.Contains("/BaboonBelow/");
        public override uint GetVersion() => 8;
        static bool Kit(string n) => n == "Props" || n == "Items" || n == "Hall" || n == "Gear" || n == "Machine" || n == "Owner" || n == "Decor" || n == "Staff" || n == "Camera";
        void OnPreprocessTexture()
        {
            if (!Ours || !assetPath.Contains("/Tex/")) return; var t = (TextureImporter)assetImporter; string n = System.IO.Path.GetFileNameWithoutExtension(assetPath); bool data = n.EndsWith("_n") || n == "fx_noise", fx = n.StartsWith("fx_") && n != "fx_noise" || n == "icons"; int size = n.StartsWith("Props_") || n.StartsWith("Items_") || n.StartsWith("Hall_") || n.StartsWith("Gear_") || n.StartsWith("Decor_") ? 4096 : fx || n == "fx_noise" || n == "detail_n" || n.StartsWith("Camera_") ? 1024 : 2048;
            t.textureType = TextureImporterType.Default; t.sRGBTexture = !data; t.mipmapEnabled = true; t.anisoLevel = fx ? 1 : 3; t.filterMode = FilterMode.Trilinear; t.wrapMode = fx ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; t.alphaIsTransparency = false; t.isReadable = false; t.maxTextureSize = size; t.textureCompression = TextureImporterCompression.Compressed; t.streamingMipmaps = false;
            var a = t.GetPlatformTextureSettings("Android"); a.overridden = true; a.maxTextureSize = size; a.format = n.EndsWith("_n") || fx ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6; a.compressionQuality = 50; t.SetPlatformTextureSettings(a); var d = t.GetPlatformTextureSettings("Standalone"); d.overridden = true; d.maxTextureSize = size; d.format = TextureImporterFormat.BC7; d.compressionQuality = 0; t.SetPlatformTextureSettings(d);
        }
        void OnPreprocessModel()
        {
            if (!Ours) return; var m = (ModelImporter)assetImporter; string n = System.IO.Path.GetFileNameWithoutExtension(assetPath); bool kit = Kit(n); m.bakeAxisConversion = false; m.materialImportMode = ModelImporterMaterialImportMode.None; m.importAnimation = false; m.animationType = kit ? ModelImporterAnimationType.None : ModelImporterAnimationType.Generic; m.avatarSetup = ModelImporterAvatarSetup.NoAvatar; m.importBlendShapes = false; m.importCameras = false; m.importLights = false; m.importVisibility = false; m.importNormals = ModelImporterNormals.Import; m.importTangents = ModelImporterTangents.CalculateMikk; m.meshCompression = ModelImporterMeshCompression.Off; m.isReadable = kit; m.optimizeMeshPolygons = true; m.optimizeMeshVertices = true; m.addCollider = false; m.skinWeights = ModelImporterSkinWeights.Custom; m.maxBonesPerVertex = 2; m.minBoneWeight = .02f;
        }
        /// <summary>Loose parts get their turn and size written into the mesh, so the game can draw them directly. Bodies lose the unused animator.</summary>
        void OnPostprocessModel(GameObject root)
        {
            if (!Ours) return; foreach (var a in root.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a); string n = System.IO.Path.GetFileNameWithoutExtension(assetPath); if (!Kit(n)) return;
            foreach (var f in root.GetComponentsInChildren<MeshFilter>(true)) { var m = f.sharedMesh; if (!m) continue; var x = f.transform; var mt = Matrix4x4.TRS(Vector3.zero, x.rotation, x.lossyScale); var v = m.vertices; var nn = m.normals; var tt = m.tangents; for (int i = 0; i < v.Length; i++) { v[i] = mt.MultiplyPoint3x4(v[i]); nn[i] = (x.rotation * nn[i]).normalized; if (tt.Length == v.Length) { var q = x.rotation * new Vector3(tt[i].x, tt[i].y, tt[i].z); tt[i] = new Vector4(q.x, q.y, q.z, tt[i].w); } } m.vertices = v; m.normals = nn; m.tangents = tt; m.RecalculateBounds(); }
            foreach (var f in root.GetComponentsInChildren<MeshFilter>(true)) { f.transform.localPosition = Vector3.zero; f.transform.localRotation = Quaternion.identity; f.transform.localScale = Vector3.one; }
        }
        void OnPreprocessAudio()
        {
            if (!Ours) return; var a = (AudioImporter)assetImporter; string n = System.IO.Path.GetFileNameWithoutExtension(assetPath); var s = a.defaultSampleSettings; if (n.StartsWith("m_") || n.StartsWith("a_")) { a.forceToMono = false; s.loadType = AudioClipLoadType.Streaming; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = .42f; s.preloadAudioData = false; } else if (n.StartsWith("j_")) { a.forceToMono = false; s.loadType = AudioClipLoadType.CompressedInMemory; s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = .5f; } else { a.forceToMono = true; s.loadType = AudioClipLoadType.DecompressOnLoad; s.compressionFormat = AudioCompressionFormat.ADPCM; } a.defaultSampleSettings = s;
        }
    }
}
