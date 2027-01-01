namespace BB
{
    /// <summary>Numbers used everywhere.</summary>
    public static class GameConstants
    {
        /// <summary>Only games that speak the same language can play together. This changes when the messages between headsets change.</summary>
        public const string Version = "1.5.0";
        /// <summary>The version players see, and the number that has to go up with every new file for the store.</summary>
        public const string Release = "1.5.0";
        public const int Build = 9;
        /// <summary>Small things are only for the hands. Your body walks over them and monsters see past them.</summary>
        public const int World = 8;
        public const int Barrier = 9;
        public const int Climb = 10;
        public const int Small = 11;
        public const int Bulk = 12;
        /// <summary>Who sees what. Film: only the film camera (your own baboon with its head). Mine: your body without a head, never seen by others or in a selfie. Eyes: menus and health, never on film. Tablet: the camera in your hands. Window: the picture for the PC window.</summary>
        public const int Film = 13;
        public const int Mine = 14;
        public const int Eyes = 15;
        public const int Tablet = 16;
        public const int Window = 17;
        public const int Solid = 1 << World | 1 << Barrier | 1 << Bulk;
        public const int HandMask = 1 << World | 1 << Barrier | 1 << Climb | 1 << Small;
        public const int Sight = 1 << World | 1 << Bulk;
        public const float Tile = 2f;
        public const float Grid = 26f;
        public const float WallH = 4.4f;
        public const int MaxPlayers = 4;
    }
}
