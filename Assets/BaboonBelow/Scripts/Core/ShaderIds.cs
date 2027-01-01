namespace BB
{
    /// <summary>Shader property ids.</summary>
    public static class ShaderIds
    {
        static int Id(string text) => UnityEngine.Shader.PropertyToID(text);
        public static readonly int Main = Id("_MainTex");
        public static readonly int Pack = Id("_PackTex");
        public static readonly int Lay = Id("_LayTex");
        public static readonly int Noise = Id("_NoiseTex");
        public static readonly int Tint = Id("_Tint");
        public static readonly int TintOn = Id("_TintOn");
        public static readonly int Glow = Id("_Glow");
        public static readonly int Flash = Id("_Flash");
        public static readonly int Rim = Id("_Rim");
        public static readonly int Dis = Id("_Dis");
        public static readonly int DisCol = Id("_DisCol");
        public static readonly int Bump = Id("_Bump");
        public static readonly int Amb = Id("_Amb");
        public static readonly int AmbG = Id("_AmbG");
        public static readonly int D0 = Id("_D0");
        public static readonly int C0 = Id("_C0");
        public static readonly int D1 = Id("_D1");
        public static readonly int C1 = Id("_C1");
        public static readonly int Color = Id("_Color");
        public static readonly int Mul = Id("_Mul");
        public static readonly int Facet = Id("_Facet");
        public static readonly int Stone = Id("_Stone");
        public static readonly int Dst = Id("_Dst");
        public static readonly int Add = Id("_Add");
        public static readonly int ZT = Id("_ZT");
        public static readonly int Amt = Id("_Amt");
        public static readonly int Cull = Id("_Cull");
        public static readonly int Fog = Id("_BBFog");
        public static readonly int Fog2 = Id("_BBFog2");
        public static readonly int DynP = Id("_BBDynP");
        public static readonly int DynC = Id("_BBDynC");
        public static readonly int LayAmt = Id("_Lay");
        public static readonly int Det = Id("_DetTex");
        public static readonly int DetS = Id("_DetS");
        public static readonly int Spec = Id("_Spec");
        public static readonly int Env = Id("_EnvTex");
        public static readonly int EnvC = Id("_EnvC");
        public static readonly int EnvH = Id("_EnvH");
        public static readonly int Wet = Id("_WetTex");
        public static readonly int Core = Id("_Core");
        public static readonly int Round = Id("_Round");
        public static readonly int Mirror = Id("_Mirror");
    }
}
