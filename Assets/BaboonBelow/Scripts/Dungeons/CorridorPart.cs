namespace BB
{
    /// <summary>A piece of a corridor: from where to where, how far the wall is on the left and right, and whether there is a pit with a bridge.</summary>
    public struct CorridorPart
    {
        public float start, end, leftWidth, rightWidth;
        public bool pit;
    }
}
