using UnityEngine;

namespace BB
{
    /// <summary>Special events that change one floor.</summary>
    public static class FloorEvents
    {
        static readonly (string name, string what, Color c)[] descriptions =
        {
            ("", "", Color.white),
            ("GOLDEN HOUR", "Bananas are worth double on this floor", new Color(1, .82f, .3f)),
            ("BLOOD MOON", "Enemies hit harder but drop armor more often", new Color(1, .35f, .3f)),
            ("FEATHER FALL", "Everything is light. Push off and float", new Color(.6f, .9f, 1)),
            ("LIGHTS OUT", "The torches are dim, the treasure is better", new Color(.7f, .6f, 1)),
            ("BANANA FEAST", "Hearts fall out of everybody you beat", new Color(.6f, 1, .5f)),
            ("THE SWARM", "Twice as many enemies, but they are weaker", new Color(1, .65f, .3f))
        };
        public static FloorEvent current;
        public static Color Tint => descriptions[(int)current].c;
        public static string Name => descriptions[(int)current].name;

        /// <summary>Everyone with the same seed gets the same event.</summary>
        public static void Roll(int seed, int floor)
        {
            current = FloorEvent.None;
            if (floor > 0)
            {
                var random = new SeededRandom(seed * 17 + floor * 313 + 9);
                if (random.Chance(.42f))
                    current = (FloorEvent)(1 + random.IntBelow(6));
            }

            Apply();
        }

        public static void Clear()
        {
            current = FloorEvent.None;
            Apply();
        }

        static void Apply()
        {
            Atmosphere.dim = current == FloorEvent.LightsOut ? .62f : 0;
            Atmosphere.lantern = current == FloorEvent.LightsOut ? 2.4f : 1;
            Atmosphere.haze = current == FloorEvent.BloodMoon ? new Color(.16f, .02f, .02f) : current == FloorEvent.GoldenHour
                ? new Color(.10f, .07f, .01f) : Color.black;
            if (PlayerMovement.Instance != null)
                PlayerMovement.Instance.gravMul = current == FloorEvent.FeatherFall ? .52f : 1;
        }

        public static void Announce()
        {
            if (current == FloorEvent.None)
                return;
            GameMenus.Toast(descriptions[(int)current].name, descriptions[(int)current].what, 4.5f, descriptions[(int)current].c);
            SoundPlayer.Play("event", PlayerMovement.Instance.head, .8f);
            SaveSystem.Data.events++;
            Achievement.Check();
        }

        public static float Bananas => current == FloorEvent.GoldenHour ? 2 : 1;
        public static float Hurt => current == FloorEvent.BloodMoon ? 1.2f : 1;
        public static float Luck => current == FloorEvent.LightsOut ? 1.6f : 0;
        public static float GearLuck => current == FloorEvent.BloodMoon ? 2.4f : 1;
        public static float EnemyHealth => current == FloorEvent.Swarm ? .55f : 1;
        public static float Crowd => current == FloorEvent.Swarm ? 1.8f : 1;
        public static float Hearts => current == FloorEvent.Feast ? 5 : 1;
    }
}
