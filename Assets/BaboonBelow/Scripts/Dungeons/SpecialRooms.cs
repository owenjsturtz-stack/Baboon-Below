using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>What stands inside the special rooms: chests, shop, shrine, totem, orb rush and resting place.</summary>
    public static partial class SpecialRooms
    {
        sealed class Orb
        {
            public Transform transform;
            public Vector3 position;
            public bool collected;
        }

        sealed class OrbRush
        {
            public Room room;
            public List<Orb> orbs = new List<Orb>();
            public float start = -1;
            public float limit;
            public int tries;
            public bool won, running;
            public PushButton button;
            public TMPro.TextMeshPro text;
        }

        static readonly List<OrbRush> rushes = new List<OrbRush>();
        static readonly HashSet<int> mimics = new HashSet<int>();
        static GameObject Prop(Room room, string message, Vector3 point, float yaw, float s, bool col = false, Vector3 cs = default)
        {
            var created = Helpers.NewObject(message, room.root, AssetLoader.Mesh(message), AssetLoader.Char("Props"));
            created.transform.position = point;
            created.transform.rotation = Quaternion.Euler(0, yaw, 0);
            created.transform.localScale = Vector3.one * s;
            if (col)
                Helpers.NewBoxCollider(created.transform, new Vector3(0, cs.y * .5f, 0), cs, GameConstants.World);
            return created;
        }

        /// <summary>Builds the contents of every special room. The same on every headset except for personal loot.</summary>
        public static void Dress(SeededRandom random)
        {
            rushes.Clear();
            mimics.Clear();
            ClearNew();
            foreach (var otherRoom in World.rooms)
            {
                var forward = Rewards.DoorDir(otherRoom);
                float yawOf = Helpers.YawOf(forward);
                var side = Vector3.Cross(Vector3.up, forward);
                var middle = otherRoom.center;
                bool mim = random.Chance(.10f + .03f * DungeonRun.floor) && DungeonRun.floor >= 1;
                DressNew(otherRoom, random, forward, side, yawOf);
                switch (otherRoom.type)
                {
                    case RoomType.Treasure:
                        if (mim)
                            mimics.Add(otherRoom.id);
                        else
                            Chest(otherRoom, middle, yawOf, .8f);
                        Prop(otherRoom, "goldpile", middle + side * 1.6f - forward * 1.4f, random.FloatBetween(0, 360), 1);
                        Prop(otherRoom, "goldpile", middle - side * 1.7f - forward * 1.0f, random.FloatBetween(0, 360), .8f);
                        break;
                    case RoomType.Secret:
                        Chest(otherRoom, middle, yawOf, 1.8f);
                        Prop(otherRoom, "goldpile", middle + side * 1.5f, random.FloatBetween(0, 360), 1.1f);
                    {
                        bool done = false;
                        Transform target = Prop(otherRoom, "skulls", middle - side * 1.6f, yawOf, 1).transform;
                        GameMenus.Add(new Interactable { transform = target, offset = Vector3.up * .3f, radius = 3, room = otherRoom,
                            touch = true, onUse = null, tick = deltaTime =>
                        {
                            if (!done && World.currentRoom == otherRoom && otherRoom.Contains(PlayerMovement.Instance.head, .5f))
                            {
                                done = true;
                                Loot.Golden(middle + Vector3.up * .6f, 1 + (Helpers.Chance(.4f) ? 1 : 0));
                            }
                        } });
                    }

                        break;
                    case RoomType.Shop:
                        Shop(otherRoom, forward, side);
                        break;
                    case RoomType.Shrine:
                        Prop(otherRoom, "pedestal", middle - forward * 1.5f, yawOf, 1.2f, true, new Vector3(.8f, .69f, .8f));
                    {
                        var cr = Helpers.NewObject("crystal", otherRoom.root, AssetLoader.Mesh("crystalheart"),
                            AssetLoader.Char("Items")).transform;
                        cr.position = middle - forward * 1.5f + Vector3.up * 1.25f;
                        cr.localScale = Vector3.one * 1.6f;
                        GameMenus.Add(new Interactable { transform = cr, radius = .01f, room = otherRoom, tick = deltaTime =>
                        {
                            cr.Rotate(0, 50 * deltaTime, 0);
                            cr.position = middle - forward * 1.5f + Vector3.up * (1.25f + Mathf.Sin(Time.time * 1.5f) * .05f);
                            if (Helpers.Chance(deltaTime * 6))
                                VisualEffects.Emit(VisualEffects.T.Glow, cr.position + UnityEngine.Random.insideUnitSphere * .4f,
                                    Vector3.up * .4f, .08f, 1, new Color(.6f, .9f, 1));
                        } });
                        bool given = false;
                        GameMenus.Add(new Interactable { transform = otherRoom.root, radius = .01f, room = otherRoom, tick = deltaTime =>
                        {
                            if (!given && World.currentRoom == otherRoom && otherRoom.Contains(PlayerMovement.Instance.head, .4f))
                            {
                                given = true;
                                Rewards.Boons(middle + forward * .3f, 1, otherRoom, true);
                            }
                        } });
                    }

                        break;
                    case RoomType.Cursed:
                        Totem(otherRoom, forward, yawOf);
                        break;
                    case RoomType.Challenge:
                        MakeRush(otherRoom, random, forward);
                        break;
                    case RoomType.Rest:
                        Rest(otherRoom, forward, side, yawOf);
                        break;
                    case RoomType.Exit:
                        DungeonRun.MakeExit(otherRoom, middle);
                        break;
                    case RoomType.Start:
                        if (DungeonRun.floor == 0 && Loop0)
                        {
                            var board = GameMenus.Board(otherRoom.root,
                                World.Local(otherRoom, middle - forward * 2.6f + side * 2.1f) + Vector3.up * .78f, yawOf - 25, .95f, .62f,
                                "HOW TO SURVIVE", 6);
                            var label = GameMenus.Label(board,
                                "Hold <color=#FFD36B>grip</color> to draw a weapon, then swing.\nHit things to charge up, then pull the <color=#FFD36B>trigger</color>.\nBoth hands up, then smash the floor to <color=#FFD36B>slam</color>.\nHit an enemy when it <color=#FFD36B>glints</color> to parry.\nWalk up to a <color=#FFD36B>door</color> to open it.", .33f, new Vector2(0, -.05f), GameMenus.Cream, .86f);
                            label.lineSpacing = 12;
                        }

                        break;
                }
            }
        }

        static bool Loop0 => DungeonRun.Loop == 0;

        /// <summary>Host only: monsters that wait in disguise.</summary>
        public static void HostFill()
        {
            foreach (int mimic in mimics)
            {
                var room = World.rooms[mimic];
                if (room.state != RoomState.Done)
                    Enemy.Spawn(EnemyKind.Mimic, room.center, Helpers.YawOf(Rewards.DoorDir(room)), EliteKind.None, DungeonRun.HpMul,
                        DungeonRun.DmgMul, 1, EnemyState.Hide);
            }
        }

        static void Chest(Room otherRoom, Vector3 point, float yaw, float luck, bool high = false)
        {
            var prop = Prop(otherRoom, "chest_base", point, yaw, 1.15f, true, new Vector3(.75f, .5f, .5f));
            var pivot = new GameObject("lid").transform;
            pivot.SetParent(prop.transform, false);
            pivot.localPosition = new Vector3(0, .36f, -.24f);
            var lid = Helpers.NewObject("lid", pivot, AssetLoader.Mesh("chest_lid"), AssetLoader.Char("Props"));
            float open = 0;
            bool o = false;
            Interactable thing = null;
            thing = GameMenus.Add(new Interactable { transform = prop.transform, offset = Vector3.up * .42f, radius = .36f,
                room = otherRoom, label = "chest", color = new Color(1, .82f, .4f), title = () => "Treasure Chest",
                info = () => "Grab it to open it", onUse = height =>
            {
                if (o)
                    return;
                o = true;
                thing.info = null;
                SoundPlayer.Play("chest", point, 1);
                VisualEffects.Burst(VisualEffects.T.Glow, point + Vector3.up * .5f, 30, 2.4f, .16f, .9f, new Color(1, .82f, .35f), default,
                    2.5f);
                Atmosphere.AddFlash(point + Vector3.up * .7f, new Color(2, 1.5f, .6f), 5, .8f);
                Loot.Bananas(point + Vector3.up * .6f, 10 + 4 * Mathf.Min(DungeonRun.floor, 12));
                if (Helpers.Chance(.18f + luck * .1f))
                    Loot.Golden(point + Vector3.up * .6f, 1);
                var front = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                ControllerInput.Buzz(height < 0 ? 0 : height, 1, .15f);
                if (high)
                    GameMenus.Toast("TOP OF THE TOWER!", "Your prize landed down there", 2.6f, new Color(1, .85f, .4f));
                PlayerLevel.AddExperience(8);
                GameManager.Instance.StartCoroutine(LootSoon(otherRoom, World.Free(otherRoom, point + front * 1.1f), luck));
            } });
            thing.isAllowed = () => !o;
            GameMenus.Add(new Interactable { transform = prop.transform, radius = .01f, room = otherRoom, tick = deltaTime =>
            {
                if (!o || open >= 1)
                    return;
                open = Mathf.Min(1, open + deltaTime * 2.6f);
                lid.transform.localRotation = Quaternion.Euler(-105 * Helpers.OutBack(open), 0, 0);
            } });
        }

        static IEnumerator LootSoon(Room room, Vector3 point, float luck)
        {
            yield return new WaitForSeconds(.55f);
            if (room.root)
                ChestLoot(room, point, luck);
        }

        static void Shop(Room room, Vector3 forward, Vector3 side)
        {
            var middle = room.center;
            float yawOf = Helpers.YawOf(forward);
            bool wide = Mathf.Abs(side.x) > .5f == room.HalfWidth > room.HalfHeight;
            float back = Mathf.Min(Mathf.Abs(forward.x) > .5f ? room.HalfWidth : room.HalfHeight, 5) - 1.3f;
            Prop(room, "stall", middle - forward * back, yawOf, 1, true, new Vector3(2.2f, .8f, .7f));
            NpcBaboon.Add(room.root, middle - forward * (back + .72f) + Vector3.up * .46f, yawOf, 1, 1, "Uncle Bo");
            float speed = wide ? 1.75f : 1.25f;
            var rollWeapon = Rewards.RollWeapon(.5f);
            var weapon = Rewards.RollWeapon(1.2f);
            Vector3 At(float x) => middle + side * x * speed + forward * (-.2f + Mathf.Abs(x) * .25f);
            Rewards.Stand(At(-1.5f), rollWeapon, Rewards.WeaponPrice(rollWeapon), room);
            Rewards.Stand(At(-.5f), weapon, Rewards.WeaponPrice(weapon), room);
            Rewards.Fruit(At(.5f), .4f, 0, room, Rewards.Price(18 + 3 * Mathf.Min(DungeonRun.floor, 12)));
            Rewards.Anvil(At(1.5f), 32, room, 3);
            // one boon for sale on the counter
            var bp = new GameObject("shop boon").transform;
            bp.SetParent(room.root, false);
            bp.position = middle - forward * (back - .55f) + Vector3.up * .95f;
            bp.rotation = Quaternion.LookRotation(forward);
            bool sold = false;
            int cost = Rewards.Price(46 + 7 * Mathf.Min(DungeonRun.floor, 12));
            var pushButton = new PushButton(NewT(bp, new Vector3(0, -.02f, .05f)), Vector3.zero, .62f, .13f, "", GameMenus.Purple, () =>
            {
                if (RunInventory.bananas < cost)
                    return;
                sold = true;
                RunInventory.bananas -= cost;
                SoundPlayer.PlayUi("buy");
                Rewards.Boons(World.Free(room, middle + forward * 1.3f), 0, room, true);
            }, .32f);
            pushButton.isAllowed = () => !sold && RunInventory.bananas >= cost;
            pushButton.text = () => sold ? "SOLD, ENJOY!" : "PICK A BOON  " + cost + " bananas";
        }

        static Transform NewT(Transform parent, Vector3 lp)
        {
            var target = new GameObject("t").transform;
            target.SetParent(parent, false);
            target.localPosition = lp;
            target.localRotation = Quaternion.Euler(0, 180, 0);
            return target;
        }

        static void Totem(Room room, Vector3 forward, float yaw)
        {
            var middle = room.center;
            Prop(room, "totem", middle - forward * 1.2f, yaw, 1.1f, true, new Vector3(.8f, 2, .8f));
            var board = new GameObject("offer").transform;
            board.SetParent(room.root, false);
            board.position = middle - forward * .35f + Vector3.up * .66f;
            board.rotation = Quaternion.LookRotation(-forward);
            int blood = 0;
            int greed = 0;
            var red = new PushButton(board, new Vector3(-.30f, 0, 0), .54f, .20f, "", GameMenus.Red, () =>
            {
                blood++;
                var localPlayer = Player.LocalPlayer;
                float distance = localPlayer.maxHp * .25f;
                localPlayer.health -= distance;
                SoundPlayer.Play("hurt", localPlayer.head);
                HUD.Hurt(middle, .3f);
                SoundPlayer.Play("hex_cast", middle, 1, .7f);
                VisualEffects.Burst(VisualEffects.T.Glow, middle + Vector3.up, 24, 2, .16f, .8f, new Color(.9f, .2f, .3f));
                Rewards.Boons(World.Free(room, middle + forward * 1.3f), 1, room, true);
            }, .30f);
            red.isAllowed = () => blood < 2 && Player.LocalPlayer.health > Player.LocalPlayer.maxHp * .25f + 5;
            red.text = () => blood >= 2 ? "THE TOTEM IS FULL"
                : "GIVE BLOOD\n<size=80%>Lose " + Mathf.RoundToInt(Player.LocalPlayer.maxHp * .25f) + " health\nGet a strong boon";
            int cost = Rewards.Price(28 + 4 * Mathf.Min(DungeonRun.floor, 12));
            var pushButton = new PushButton(board, new Vector3(.30f, 0, 0), .54f, .20f, "", GameMenus.Purple, () =>
            {
                if (RunInventory.bananas < cost)
                    return;
                greed++;
                RunInventory.bananas -= cost;
                SoundPlayer.Play("hex_cast", middle, 1);
                float radius = Helpers.Rand;
                var place = World.Free(room, middle + forward * 1.3f + Vector3.Cross(Vector3.up, forward) * (greed - 2));
                if (radius < .32f)
                {
                    Rewards.Stand(place, Rewards.RollWeapon(3), 0, room);
                }
                else if (radius < .60f)
                {
                    Loot.Bananas(place + Vector3.up * .5f, Mathf.RoundToInt(cost * 2.4f));
                    GameMenus.Toast("JACKPOT!", "", 1.6f, new Color(1, .85f, .3f));
                    SoundPlayer.PlayUi("golden");
                }
                else if (radius < .74f)
                {
                    Loot.Golden(place + Vector3.up * .5f, 2);
                    SoundPlayer.PlayUi("golden");
                }
                else
                {
                    GameMenus.Toast("THE TOTEM LAUGHS AT YOU", "Nothing this time", 1.8f, new Color(.85f, .4f, 1));
                    SoundPlayer.Play("roar_king", middle, .5f, 1.7f);
                }
            }, .30f);
            pushButton.isAllowed = () => greed < 3 && RunInventory.bananas >= cost;
            pushButton.text = () => greed >= 3 ? "NO MORE BETS" : "GAMBLE\n<size=80%>" + cost + " bananas\nWin big or lose it";
        }

        static void Rest(Room room, Vector3 forward, Vector3 side, float yaw)
        {
            var middle = room.center;
            Prop(room, "campfire", middle - forward * .9f, yaw, 1.1f);
            Prop(room, "log", middle - forward * .9f + side * 1.3f, yaw + 80, 1);
            Prop(room, "log", middle - forward * .9f - side * 1.3f, yaw + 100, 1);
            World.Fire(room.root, middle - forward * .9f + Vector3.up * .12f, .34f);
            room.lights.Add(new LightSource(middle - forward * .9f + Vector3.up * .8f, World.biome.torch * 1.2f, 7));
            bool used = false;
            var board = new GameObject("choice").transform;
            board.SetParent(room.root, false);
            board.position = middle + forward * .55f + Vector3.up * .60f;
            board.rotation = Quaternion.LookRotation(-forward);
            void Done()
            {
                used = true;
                SoundPlayer.PlayUi("heal");
            }

            var pushButton = new PushButton(board, new Vector3(-.46f, 0, 0), .40f, .18f, "", GameMenus.Green, () =>
            {
                Done();
                Player.LocalPlayer.Heal(RunInventory.MaxHp * .5f);
            }, .29f);
            pushButton.isAllowed = () => !used;
            pushButton.text = () => "REST\n<size=80%>Heal " + Mathf.RoundToInt(RunInventory.MaxHp * .5f * CurseRules.Heal);
            for (int k = 0; k < 2; k++)
            {
                int i = k;
                var t = new PushButton(board, new Vector3(i == 0 ? 0 : .46f, 0, 0), .40f, .18f, "", GameMenus.Gold, () =>
                {
                    Done();
                    var weapon = RunInventory.weapons[i];
                    weapon.level++;
                    RunInventory.weapons[i] = weapon;
                    SoundPlayer.PlayUi("upgrade");
                    GameMenus.Toast(weapon.Name.ToUpper(), Mathf.RoundToInt(weapon.Damage) + " damage now", 2, weapon.Tint);
                }, .29f);
                t.isAllowed = () => !used;
                t.text = () => "TRAIN " + (i == 0 ? "LEFT" : "RIGHT") + "\n<size=80%>" + RunInventory.weapons[i].Name + "\n"
                    + Mathf.RoundToInt(RunInventory.weapons[i].Damage) + " > "
                    + Mathf.RoundToInt(new Weapon(RunInventory.weapons[i].kind, RunInventory.weapons[i].rarity,
                    RunInventory.weapons[i].level + 1).Damage) + " damage";
            }
        }

        /// <summary>A golden banana on a pillar, and the way home.</summary>
        public static void Trophy(Room otherRoom, Vector3 place)
        {
            var prop = Prop(otherRoom, "pedestal", place, 0, 1);
            var group = Helpers.NewObject("golden banana", otherRoom.root, AssetLoader.Mesh("i_golden"),
                AssetLoader.Char("Items")).transform;
            group.localScale = Vector3.one * 4;
            var board = new GameObject("home").transform;
            board.SetParent(otherRoom.root, false);
            board.position = place + Vector3.up * .62f;
            GameMenus.Add(new Interactable { transform = group, radius = .01f, room = otherRoom, tick = deltaTime =>
            {
                group.position = place + Vector3.up * (1.35f + Mathf.Sin(Time.time * 1.5f) * .06f);
                group.rotation = Quaternion.Euler(15, Time.time * 50, 0);
                if (Helpers.Chance(deltaTime * 14))
                    VisualEffects.Emit(VisualEffects.T.Star, group.position + UnityEngine.Random.insideUnitSphere * .5f, Vector3.up * .3f,
                        .2f, .7f, new Color(1, .85f, .3f));
                var vector = (PlayerMovement.Instance.head - place).Flat();
                if (vector.sqrMagnitude > .1f)
                {
                    board.rotation = Quaternion.LookRotation(-vector);
                    board.position = place + vector.normalized * .62f + Vector3.up * .60f;
                }
            } });
            var button = new PushButton(board, Vector3.zero, .56f, .15f, MultiplayerManager.IsHost ? "TAKE IT HOME" : "HOST DECIDES",
                GameMenus.Gold, () => MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.RunEnd).Byte(1).Byte(0)), .42f);
            button.isAllowed = () => MultiplayerManager.IsHost;
        }

    }
}
