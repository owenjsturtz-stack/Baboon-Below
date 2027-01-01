namespace BB
{
    /// <summary>How the stones of a world are cut and laid. All sizes in meters.</summary>
    public sealed class StoneCut
    {
        /// <summary>Natural rock instead of masonry: the walls of a mine.</summary>
        public bool isRock;
        public float rowLow = .42f, rowHigh = .62f;
        public float lengthLow = .60f, lengthHigh = 1.40f;
        public float slabLow = .80f, slabHigh = 1.60f;
        /// <summary>The gap between two stones.</summary>
        public float joint = .016f;
        /// <summary>How round the edges are worn.</summary>
        public float edge = .045f;
        /// <summary>How far single stones stand out or sit back.</summary>
        public float uneven = .028f;
        /// <summary>How many meters one picture of the surface covers.</summary>
        public float picture = 2.2f;
        /// <summary>How different the stones are from each other, in brightness and in color.</summary>
        public float tones = .16f, hues = .05f;
        /// <summary>Wooden boards under the roof instead of stone.</summary>
        public bool woodenRoof;
    }
}
