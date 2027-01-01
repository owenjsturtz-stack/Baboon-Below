using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>The golden idol: whoever lifts it wakes the room. Stones fall, and it has to be carried out of the door with one hand.</summary>
    public static partial class SpecialRooms
    {
        /// <summary>What GameMenus.holding says while a hand carries the idol.</summary>
        public const int IdolCarried = -5;
        const int LiftCode = 4;
        const int DropCode = 5;
        const int SafeCode = 6;
        const int TooLateCode = 7;
        const float TimeToRun = 24;
        const float FirstStoneAfter = 1.8f;
        const float TimeBetweenStones = .85f;
        const float StoneWarning = .8f;
        const float StoneFallTime = .7f;
        const float StoneDamage = 9;
        const int MostTries = 3;
        const float PedestalHeight = .69f;

        sealed class Idol
        {
            public Room room;
            public Transform model;
            public Vector3 home;
            public Quaternion homeTurn;
            public int holder = -1;
            public int hand;
            public bool awake, won;
            public float awakeSince, fallSpeed;
            public int tries, warned, thrown;
            /// <summary>Where the stones come down, and in w how long after lifting.</summary>
            public readonly List<Vector4> stones = new List<Vector4>();
            public bool Finished => won || tries >= MostTries;
        }

        static readonly List<Idol> idols = new List<Idol>();

        /// <summary>No fight starts while somebody runs with an idol, because fights close the doors.</summary>
        public static bool IdolAwake
        {
            get
            {
                foreach (var idol in idols)
                {
                    if (idol.awake)
                        return true;
                }

                return false;
            }
        }

        static void MakeIdol(Room room, Vector3 forward, float yaw)
        {
            float back = Mathf.Min(Mathf.Abs(forward.x) > .5f ? room.HalfWidth : room.HalfHeight, 7) - 1.7f;
            var place = World.Free(room, room.center - forward * back);
            Prop(room, "pedestal", place, yaw, 1, true, new Vector3(.66f, PedestalHeight, .66f));
            var gold = new Material(AssetLoader.Char("Props"));
            gold.SetColor(ShaderIds.Flash, new Color(1, .74f, .2f, .62f));
            var idol = new Idol { room = room, home = place + Vector3.up * PedestalHeight, homeTurn = Quaternion.Euler(0, yaw, 0) };
            idol.model = Helpers.NewObject("golden idol", room.root, AssetLoader.Mesh("totem"), gold).transform;
            idol.model.localScale = Vector3.one * .21f;
            idol.model.SetPositionAndRotation(idol.home, idol.homeTurn);
            World.AddLight(room, place + Vector3.up * 1.6f, new Color(1.5f, 1.05f, .4f), 4);
            GameMenus.Add(new Interactable { transform = idol.model, offset = Vector3.up * .95f, radius = .30f, room = room,
                color = new Color(1, .82f, .35f), title = () => "The Golden Idol",
                info = () => idol.awake ? "Take it and run!" : "Lift it and the room wakes up.\nCarry it out of the door!",
                isAllowed = () => idol.holder < 0 && !idol.Finished && !DungeonRun.InFight,
                onUse = hand => UseObject(room, LiftCode, MultiplayerManager.myId * 2 + Mathf.Max(0, hand)) });
            idols.Add(idol);
        }

        /// <summary>Everybody hears what happened to an idol. The host sent it, so it is the same for all.</summary>
        static bool IdolAct(Room room, int code, int arg)
        {
            var idol = idols.Find(other => other.room == room);
            if (idol == null || idol.Finished)
                return false;
            switch (code)
            {
                case LiftCode:
                    Lifted(idol, arg / 2, arg % 2);
                    return true;
                case DropCode:
                    LetGo(idol);
                    return true;
                case SafeCode:
                    BroughtOut(idol);
                    return true;
                case TooLateCode:
                    TooLate(idol);
                    return true;
            }

            return false;
        }

        static void Lifted(Idol idol, int player, int hand)
        {
            LetGo(idol);
            idol.holder = player;
            idol.hand = hand;
            if (player == MultiplayerManager.myId)
            {
                GameMenus.holding[hand] = IdolCarried;
                ControllerInput.Buzz(hand, 1, .2f);
            }

            SoundPlayer.Play("grab", idol.model.position, .8f, .7f);
            if (idol.awake)
                return;
            idol.awake = true;
            idol.awakeSince = MultiplayerManager.Clock;
            idol.warned = idol.thrown = 0;
            PlanStones(idol);
            SoundPlayer.Play("stomp", idol.home, 1, .7f);
            SoundPlayer.Play("roar_golem", idol.home, .5f, .8f);
            SoundPlayer.Fight(true);
            VisualEffects.Dust(idol.home, 14, 1.4f, new Color(.6f, .55f, .45f, .5f));
            ControllerInput.Buzz(0, .7f, .35f);
            ControllerInput.Buzz(1, .7f, .35f);
            GameMenus.Toast("RUN!", "Carry it out of the door", 1.8f, new Color(1, .8f, .3f));
        }

        /// <summary>The stones follow the way from the idol to the doors. Everybody works out the same places from the seed.</summary>
        static void PlanStones(Idol idol)
        {
            idol.stones.Clear();
            var random = new SeededRandom(idol.room.seed + 4021 + idol.tries * 17);
            int count = Mathf.FloorToInt((TimeToRun - FirstStoneAfter) / TimeBetweenStones);
            var doors = idol.room.links.FindAll(corridor => !corridor.secret);
            for (int i = 0; i < count; i++)
            {
                var door = doors.Count > 0 ? doors[random.IntBelow(doors.Count)].middle : idol.room.center;
                float along = Mathf.Clamp01(i * 1.5f / count);
                var point = Vector3.Lerp(idol.home, door, along)
                    + Helpers.OnCircle(random.FloatBetween(0, 6.283f), random.FloatBetween(0, 1.5f));
                point = World.Free(idol.room, new Vector3(point.x, 0, point.z), .3f);
                idol.stones.Add(new Vector4(point.x, World.GroundY(point + Vector3.up * .5f), point.z,
                    FirstStoneAfter + i * TimeBetweenStones));
            }
        }

        static void TickIdols(float deltaTime)
        {
            foreach (var idol in idols)
            {
                if (!idol.model)
                    continue;
                MoveIdol(idol, deltaTime);
                if (!idol.awake)
                    continue;
                float time = MultiplayerManager.Clock - idol.awakeSince;
                HUD.wait = Mathf.CeilToInt(Mathf.Max(0, TimeToRun - time)) + " s";
                DropStones(idol, time);
                if (idol.holder == MultiplayerManager.myId)
                    WatchCarrier(idol);
                if (time > TimeToRun && MultiplayerManager.IsHost)
                    MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.Act).Byte(idol.room.id).Byte(100 + TooLateCode)
                        .Byte(0));
            }
        }

        static void MoveIdol(Idol idol, float deltaTime)
        {
            var player = idol.holder >= 0 ? Player.Get(idol.holder) : null;
            if (player == null)
                idol.holder = -1;
            if (player != null)
            {
                bool mine = player.local;
                var hand = PlayerMovement.Instance.hands[idol.hand];
                var place = mine ? hand.position : player.hand[idol.hand];
                var turn = mine ? hand.rotation : player.handRot[idol.hand];
                idol.model.SetPositionAndRotation(place + turn * new Vector3(0, -.17f, .05f), turn);
                idol.fallSpeed = 0;
                return;
            }

            if (!idol.awake)
                return;
            var position = idol.model.position;
            float ground = World.GroundY(position + Vector3.up * .3f);
            if (position.y <= ground + .01f)
                return;
            idol.fallSpeed += 9.8f * deltaTime;
            position.y = Mathf.Max(ground, position.y - idol.fallSpeed * deltaTime);
            idol.model.SetPositionAndRotation(position, idol.homeTurn);
            if (World.IsPit(position))
                idol.model.position = idol.home;
        }

        static void DropStones(Idol idol, float time)
        {
            while (idol.warned < idol.stones.Count && time > idol.stones[idol.warned].w - StoneWarning)
            {
                Vector3 floor = idol.stones[idol.warned++];
                VisualEffects.Warn(floor, .6f, new Color(1, .4f, .2f), StoneWarning + StoneFallTime);
                VisualEffects.Dust(new Vector3(floor.x, idol.room.ceilingHeight - .3f, floor.z), 5, .3f, new Color(.6f, .55f, .45f, .5f));
                SoundPlayer.Play("hit_rock", floor + Vector3.up * 2, .3f, .8f);
            }

            while (idol.thrown < idol.stones.Count && time > idol.stones[idol.thrown].w)
            {
                Vector3 floor = idol.stones[idol.thrown++];
                if (MultiplayerManager.IsHost)
                    Projectile.Fire(ProjectileKind.Rock, new Vector3(floor.x, idol.room.ceilingHeight - .4f, floor.z), Vector3.down * 1.5f,
                        StoneDamage * DungeonRun.DmgMul, 0, 0, 0, -1);
            }
        }

        /// <summary>Only for the player who carries it: letting go of the grip drops it, and behind the door it is safe.</summary>
        static void WatchCarrier(Idol idol)
        {
            var hand = PlayerMovement.Instance.hands[idol.hand];
            bool opened = !hand.grip && ControllerInput.mode != ControllerInput.Mode.Desktop;
            if (opened || Player.LocalPlayer.down)
            {
                LetGo(idol);
                UseObject(idol.room, DropCode);
            }
            else if (!idol.room.Contains(PlayerMovement.Instance.head, -.6f))
            {
                idol.holder = -1;
                GameMenus.holding[idol.hand] = 0;
                UseObject(idol.room, SafeCode, MultiplayerManager.myId);
            }
        }

        static void LetGo(Idol idol)
        {
            if (idol.holder == MultiplayerManager.myId && GameMenus.holding[idol.hand] == IdolCarried)
                GameMenus.holding[idol.hand] = 0;
            idol.holder = -1;
            idol.fallSpeed = 0;
        }

        static void Sleep(Idol idol)
        {
            LetGo(idol);
            idol.awake = false;
            HUD.wait = "";
            SoundPlayer.Fight(false);
        }

        static void BroughtOut(Idol idol)
        {
            bool first = idol.tries == 0;
            var place = idol.model.position;
            Sleep(idol);
            idol.won = true;
            idol.model.gameObject.SetActive(false);
            VisualEffects.Burst(VisualEffects.T.Glow, place, 40, 3, .16f, 1, new Color(1, .82f, .35f), default, 2.5f);
            SoundPlayer.Jingle("rare");
            GameMenus.Toast("THE IDOL IS YOURS!", first ? "At the first try!" : "", 2.6f, new Color(1, .85f, .35f));
            Loot.Golden(place + Vector3.up * .2f, first ? 4 : 2);
            Loot.Bananas(place + Vector3.up * .2f, 22 + 4 * Mathf.Min(DungeonRun.floor, 12));
            PlayerLevel.AddExperience(first ? 20 : 12);
            if (GameManager.testing)
                Debug.Log("[BB] idol brought out");
        }

        static void TooLate(Idol idol)
        {
            var place = idol.model.position;
            Sleep(idol);
            idol.tries++;
            VisualEffects.Burst(VisualEffects.T.Glow, place, 20, 2, .14f, .7f, new Color(1, .7f, .3f));
            SoundPlayer.PlayUi("deny");
            GameMenus.Toast("TOO SLOW!", idol.Finished ? "The idol turned to dust" : "The idol went back to its place", 2,
                new Color(1, .5f, .4f));
            idol.model.SetPositionAndRotation(idol.home, idol.homeTurn);
            idol.model.gameObject.SetActive(!idol.Finished);
        }

        static void ForgetIdols()
        {
            idols.Clear();
            for (int i = 0; i < 2; i++)
            {
                if (GameMenus.holding[i] == IdolCarried)
                    GameMenus.holding[i] = 0;
            }
        }
    }
}
