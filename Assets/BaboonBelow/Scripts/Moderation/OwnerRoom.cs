using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>
    /// The owner's own room in the castle. The golden door opens by itself for the owner, and for everybody else only
    /// while the owner is there or has opened it for guests.
    /// </summary>
    public static class OwnerRoom
    {
        public static bool guests;
        static Transform root, door, keypad;
        static float lift;
        static bool open, was;
        static float outT;
        static TextMeshPro sign;
        static CheekyBaboon rude;
        static Transform show;
        static readonly Color gold = new Color(1, .82f, .3f);
        static Vector3 Door => new Vector3(World.DoorX, 0, World.HallFrontZ + .2f);

        /// <summary>Inside the room or in its doorway.</summary>
        public static bool Contains(Vector3 point) => point.y > -1.5f && point.y < World.OwnerRoomHeight + .3f
            && (point.x > World.OwnerRoomMinX - .1f && point.x < World.OwnerRoomMaxX + .1f && point.z > World.OwnerRoomMinZ - .1f
            && point.z < World.OwnerRoomMaxZ + .1f || Mathf.Abs(point.x - World.DoorX) < 1.05f && point.z > World.HallFrontZ - .5f
            && point.z < World.OwnerRoomMinZ + .2f);
        static bool Deep(Vector3 point) => Contains(point) && point.z > World.OwnerRoomMinZ + .15f;
        public static void Guests(bool on)
        {
            if (guests == on)
                return;
            guests = on;
            if (DungeonRun.phase == RunPhase.Camp)
                GameMenus.Toast(on ? "THE OWNER ROOM IS OPEN" : "THE OWNER ROOM IS CLOSED", on ? "Look for the golden door in the castle"
                    : "", 3.5f, gold);
            GameOwner.changes++;
        }

        public static void Reset()
        {
            guests = false;
        }

        static InvisibleBarrier veil;
        public static void Gone()
        {
            veil = null;
            root = door = keypad = show = null;
            sign = null;
            rude = null;
            lift = 0;
            open = was = false;
        }

        // ---------- furniture that does something
        public static void Furnish(Transform target)
        {
            Gone();
            root = target;
            var back = Quaternion.Euler(0, 180, 0);
            var tile = World.Tile("Owner", new Color(1.5f, 1.3f, 1.1f));
            World.Show(target, "owner frame", tile,
                new List<(string, Vector3, Quaternion,
                Vector3)> { ("owner_frame", new Vector3(World.DoorX, 0, World.HallFrontZ - .02f), back, Vector3.one),
                ("owner_pad", new Vector3(World.DoorX + 1.62f, 1.12f, World.HallFrontZ - .035f), back, Vector3.one) });
            door = new GameObject("golden door").transform;
            door.SetParent(target, false);
            door.localPosition = Door;
            door.localRotation = back;
            for (int i = 0; i < 2; i++)
            {
                var side = Helpers.NewObject("side", door, AssetLoader.Mesh("owner_door"), AssetLoader.Char("Owner")).transform;
                side.localPosition = new Vector3(0, 0, i == 0 ? .025f : -.025f);
                if (i == 1)
                    side.localRotation = back;
            }

            Helpers.NewBoxCollider(door, new Vector3(0, 1.3f, 0), new Vector3(1.94f, 2.6f, .16f), GameConstants.World, "door");
            sign = GameMenus.Text(target, "OWNER ONLY", 2.1f, gold);
            sign.transform.localPosition = new Vector3(World.DoorX, 4.02f, World.HallFrontZ - .08f);
            keypad = new GameObject("keypad").transform;
            keypad.SetParent(target, false);
            keypad.localPosition = new Vector3(World.DoorX + 1.62f, 1.12f, World.HallFrontZ - .09f);
            var label = GameMenus.Text(keypad, "CODE", .52f, new Color(.06f, .20f, .26f));
            label.transform.localPosition = new Vector3(0, .15f, .012f);
            GameMenus.Add(new Interactable { transform = keypad, radius = .24f, color = gold, title = () => "Golden Keypad",
                info = () => GameOwner.IsThisDevice ? "You are the owner. The door knows you"
                : "Type the secret owner code.\nOnly the owner of the game has it", isAllowed = () => !GameOwner.IsThisDevice,
                onUse = height => Keypad() });
            veil = new InvisibleBarrier(target, Door, Vector3.back, gold, () => "the owner");
            GameMenus.Add(new Interactable { transform = door, offset = new Vector3(0, 1.2f, .1f), radius = .01f, color = gold,
                title = () => "The Golden Door", info = () => "Only the owner of the game can open it",
                isAllowed = () => !GameOwner.IsThisDevice && !open });
            var row = World.OwnerRoot;
            if (!row)
                return;
            ModeratorMenus.Board(row);
            var hq = new Vector3(World.OwnerRoomMinX + .95f, .70f, 16.3f);
            var hold = Quaternion.LookRotation(Vector3.up, Vector3.right);
            show = Helpers.NewObject("hammer on show", row, AssetLoader.Mesh("w_ban"), AssetLoader.Char("Owner")).transform;
            show.position = hq;
            GameMenus.Add(new Interactable { transform = show, offset = new Vector3(0, 0, .45f), radius = .40f,
                color = new Color(1, .6f, .25f), title = () => "The Ban Hammer", info = () => GameOwner.IsThisDevice
                ? "Take it. Hit a player with it to ban them" : "Only the owner can hold it", isAllowed = () => !GameOwner.Hammer,
                onUse = height =>
            {
                if (GameOwner.IsThisDevice)
                {
                    GameOwner.Hammer = true;
                }
                else
                {
                    SoundPlayer.PlayUi("deny");
                    GameMenus.Toast("TOO HEAVY!", "Only the owner can lift it", 2, gold);
                }
            }, tick = deltaTime =>
            {
                bool on = !GameOwner.Hammer;
                if (show.localScale.x < .5f == on)
                    show.localScale = on ? Vector3.one : Vector3.one * .001f;
                show.SetPositionAndRotation(hq, hold);
                if (on && Helpers.Chance(deltaTime * 5))
                    VisualEffects.Emit(VisualEffects.T.Star,
                        hq + new Vector3(Helpers.RandomBetween(-.2f, .2f), Helpers.RandomBetween(.3f, .8f),
                        Helpers.RandomBetween(-.35f, .35f)), Vector3.up * .3f, .13f, .7f, new Color(1, .7f, .3f));
            } });
            var h2 = GameMenus.Text(row, "THE BAN HAMMER", .85f, new Color(1, .7f, .35f));
            h2.transform.localPosition = new Vector3(World.OwnerRoomMinX + .95f, 1.72f, 16.3f);
            h2.transform.localRotation = Quaternion.Euler(0, 275, 0);
            Board(row);
            rude = new CheekyBaboon(row, new Vector3(World.OwnerRoomMinX + 1.25f, .20f, 18.55f));
            var top = GameMenus.Text(row, "", 1.55f, gold, 3.3f);
            top.transform.localPosition = new Vector3(World.DoorX, .135f, World.OwnerRoomMaxZ - 2.05f - .015f);
            GameMenus.Add(new Interactable { transform = top.transform, radius = .01f, tick = deltaTime =>
            {
                string line = Name();
                if (top.text != line)
                    top.text = line;
            } });
            row.gameObject.SetActive(false);
        }

        static string Name()
        {
            string label = GameOwner.IsThisDevice ? SaveSystem.Data.name : null;
            if (label == null)
            {
                foreach (var player in Player.All)
                {
                    if (player.owner)
                        label = player.name;
                }
            }

            return label == null ? "THE OWNER" : label.ToUpper() + "  <size=75%><color=#FFF0CC>made Baboon Below</color></size>";
        }

        static void Board(Transform row)
        {
            var board = GameMenus.Board(row, new Vector3(World.OwnerRoomMaxX - .28f, 1.12f, 17.5f), 270, 1.36f, .92f, "MY CASTLE, MY RULES",
                6, false);
            PushButton B(float x, float y, string line, Color color, Action action, float width = .60f)
            {
                var button = new PushButton(board, new Vector3(x, y, -.014f), width, .13f, line, color, action, .36f);
                button.isAllowed = () => GameOwner.IsThisDevice;
                return button;
            }

            var pushButton = B(0, .245f, "", GameMenus.Green, () =>
            {
                bool on = !guests;
                GameOwner.SendCommand(GameOwner.Command.Door, 255, on ? 1 : 0);
            }, 1.24f);
            pushButton.text = () =>
            {
                pushButton.Color_(guests ? GameMenus.Green : GameMenus.Red);
                return guests ? "GUESTS WELCOME: THE DOOR STAYS OPEN" : "NO GUESTS: ONLY YOU CAN OPEN THE DOOR";
            };
            B(-.32f, .09f, "OPEN MY MENU", GameMenus.Purple, () => OwnerMenu.Open());
            B(.32f, .09f, "BAN LIST", GameMenus.Red, () => OwnerMenu.Open("bans"));
            B(-.32f, -.065f, "FIREWORKS", GameMenus.Blue, () => GameOwner.SendCommand(GameOwner.Command.Works));
            B(.32f, -.065f, "BANANA RAIN", GameMenus.Gold, () => GameOwner.SendCommand(GameOwner.Command.Rain));
            GameMenus.Label(board, ControllerInput.mode == ControllerInput.Mode.Desktop
                ? "Press <color=#FFD36B>Q</color> to open your menu anywhere.\nWith the hammer, left click close to a player to ban them.\nThe game always asks first, so nobody gets banned by accident." : "Press <color=#FFD36B>X</color> on the left controller to open your menu anywhere.\nHold grip with the hammer and hit a player to ban them.\nThe game always asks first, so nobody gets banned by accident.", .44f, new Vector2(0, -.285f), GameMenus.Cream, 1.30f);
        }

        // ---------- typing the secret code
        static string typed = "";
        static bool wait;
        public static void Keypad()
        {
            typed = "";
            wait = false;
            var parent = GameMenus.Open("THE OWNER CODE", .86f, .66f, null, .64f);
            var show_ = GameMenus.Label(parent, "", .50f, new Vector2(0, .205f), Color.white);
            var note = GameMenus.Label(parent, "", .27f, new Vector2(0, .142f), GameMenus.Cream);
            const string key = GameOwner.CodeLetters;
            PushButton ok = null;
            void Fresh_()
            {
                string line = "";
                for (int i = 0; i < GameOwner.CodeLength; i++)
                    line += (i > 0 && i % 4 == 0 ? " - " : "") + (i >= typed.Length ? "<color=#8F8778>_</color>" : i < typed.Length - 4
                        ? "<color=#FFD36B>*</color>" : typed[i].ToString());
                show_.text = line;
                note.text = wait ? "Checking..." : "20 letters and numbers. The owner keeps them in a secret place";
            }

            for (int i = 0; i < key.Length; i++)
            {
                char letter = key[i];
                new PushButton(parent, new Vector3((i % 8 - 3.5f) * .094f, .075f - i / 8 * .082f, -.012f), .086f, .074f, letter.ToString(),
                    GameMenus.Grey, () =>
                {
                    if (typed.Length < GameOwner.CodeLength && !wait)
                        typed += letter;
                    Fresh_();
                }, .38f);
            }

            new PushButton(parent, new Vector3(-.305f, -.275f, -.012f), .20f, .078f, "DELETE", GameMenus.Red, () =>
            {
                if (typed.Length > 0 && !wait)
                    typed = typed.Substring(0, typed.Length - 1);
                Fresh_();
            }, .28f);
            ok = new PushButton(parent, new Vector3(0, -.275f, -.012f), .36f, .078f, "OPEN THE DOOR", GameMenus.Green, () =>
            {
                wait = true;
                Fresh_();
                GameOwner.TryCode(typed, Done);
            }, .30f)
            {
                isAllowed = () => typed.Length == GameOwner.CodeLength && !wait
            };
            new PushButton(parent, new Vector3(.305f, -.275f, -.012f), .20f, .078f, "CLOSE", GameMenus.Wood, GameMenus.Close, .28f);
            if (Application.platform != RuntimePlatform.Android)
                new PushButton(parent, new Vector3(.36f, .285f, -.012f), .11f, .055f, "PASTE", GameMenus.Blue, () =>
                {
                    typed = GameOwner.Norm(GUIUtility.systemCopyBuffer);
                    Fresh_();
                }, .24f);
            Fresh_();
        }

        static void Done(bool ok)
        {
            wait = false;
            GameMenus.Close();
            if (ok)
            {
                SoundPlayer.Jingle("j_clear");
                VisualEffects.Burst(VisualEffects.T.Star, PlayerMovement.Instance.head + PlayerMovement.Instance.Flat * 1.1f, 26, 2.6f,
                    .28f, 1, gold);
                GameMenus.Toast("YOU ARE THE OWNER!", "Welcome to your castle", 5, gold);
            }
            else
            {
                SoundPlayer.PlayUi("deny");
                SoundPlayer.Play("laugh", Door + Vector3.up * 1.5f, .8f);
                GameMenus.Toast("NOPE!", "That is not the owner code", 3, new Color(1, .6f, .45f));
            }
        }

        /// <summary>The owner hops into the room from anywhere in the castle.</summary>
        public static void HopIn()
        {
            if (!GameOwner.IsThisDevice || DungeonRun.phase != RunPhase.Camp || !World.OwnerRoot)
                return;
            Wake(true);
            GameOwner.Poof(PlayerMovement.Instance.head, gold);
            PlayerMovement.Instance.Teleport(new Vector3(World.DoorX, 0, 15.7f), 0);
            HUD.Fade(.25f);
            GameOwner.Poof(PlayerMovement.Instance.head, gold);
        }

        static void Wake(bool on)
        {
            var row = World.OwnerRoot;
            if (!row || row.gameObject.activeSelf == on)
                return;
            row.gameObject.SetActive(on);
            Physics.SyncTransforms();
        }

        /// <summary>The hammer hit something in here that is not a player.</summary>
        public static void Bonk(Vector3 place, Vector3 vector, float speed)
        {
            if (rude != null && World.OwnerRoot && World.OwnerRoot.gameObject.activeSelf)
                rude.Hit(place, vector, speed);
        }

        // ---------- each frame in the castle
        public static void Tick(float deltaTime)
        {
            if (!root || !door)
                return;
            var me = PlayerMovement.Instance.head;
            bool any = false;
            bool inside = false;
            bool near = false;
            bool way = false;
            foreach (var player in Player.All)
            {
                bool o = player.local ? GameOwner.IsThisDevice : player.owner;
                any |= o;
                if (o && (player.head - Door).Flat().magnitude < 2.3f)
                    near = true;
                if (o && Deep(player.head))
                    inside = true;
                if (Mathf.Abs(player.head.x - World.DoorX) < 1.1f && Mathf.Abs(player.head.z - Door.z) < .75f)
                    way = true;
            }

            if (guests && !any)
                guests = false;
            open = guests || near || way && lift > .3f;
            float to = open ? 1 : 0;
            if (lift != to)
            {
                if (open != was)
                {
                    was = open;
                    SoundPlayer.Play(open ? "door_open" : "door_lock", Door + Vector3.up, .9f);
                    if (open)
                        VisualEffects.Burst(VisualEffects.T.Star, Door + new Vector3(0, 1.3f, -.4f), 14, 1.6f, .18f, .8f, gold);
                }

                lift = Mathf.MoveTowards(lift, to, deltaTime * 1.25f);
                door.localPosition = Door + Vector3.up * (2.56f * Helpers.Smooth(0, 1, lift));
                Physics.SyncTransforms();
            }

            bool deep = Deep(me);
            Wake(lift > 0 || deep);
            veil?.Tick(!GameOwner.IsThisDevice && !guests && !deep, lift, deltaTime);
            if (sign)
            {
                string line = guests ? "GUESTS WELCOME" : "OWNER ONLY";
                if (sign.text != line)
                    sign.text = line;
            }

            // nobody stays locked in
            if (deep && !GameOwner.IsThisDevice && !guests && !inside)
            {
                outT += deltaTime;
                if (outT > 2.5f)
                {
                    outT = 0;
                    GameOwner.Poof(me, gold);
                    PlayerMovement.Instance.Teleport(new Vector3(World.DoorX, 0, 12.3f), 180);
                    HUD.Fade(.25f);
                    GameMenus.Toast("BACK TO THE CASTLE", "The golden room is closed now", 3, gold);
                }
            }
            else
            {
                outT = 0;
            }

            if (World.OwnerRoot && World.OwnerRoot.gameObject.activeSelf)
                rude?.Tick(deltaTime);
        }

        /// <summary>A cheeky baboon to practise on. He always comes back.</summary>
        sealed class CheekyBaboon
        {
            readonly BaboonModel baboon;
            readonly Vector3 home;
            readonly TextMeshPro talk;
            Vector3 position, velocity;
            float spin, spinV, time, sayAt, hitAt;
            int n, say;
            bool flying, away;
            static readonly string[] lines =
            {
                "Your game is boring!",
                "I am the REAL owner!",
                "You can't ban me!",
                "Nah nah nah nah nah!",
                "I never play fair!",
                "Bananas are ugly!"
            };
            static readonly string[] again =
            {
                "I'm back! Ha ha!",
                "That was nothing!",
                "Missed me?",
                "My cousin will ban YOU!",
                "Ouch... I mean, nice try!"
            };
            public CheekyBaboon(Transform row, Vector3 place)
            {
                home = position = place;
                baboon = new BaboonModel(row, false);
                var fur = Cosmetics.Furs[6];
                baboon.Look(fur.color, fur.tint, 0);
                baboon.root.rotation = Quaternion.Euler(0, 90, 0);
                talk = GameMenus.Text(row, "", .75f, new Color(1, .93f, .85f), 1.5f);
            }

            public void Hit(Vector3 place, Vector3 vel, float speed)
            {
                if (flying || away
                    || (Helpers.SegClosest(position + Vector3.up * .75f, position + Vector3.up * .15f, place) - place).sqrMagnitude > .42f
                    * .42f)
                    return;
                n++;
                flying = true;
                time = 0;
                var delta = vel.Flat();
                delta = delta.sqrMagnitude < .1f ? Vector3.right : delta.normalized;
                velocity = delta * Mathf.Clamp(speed * .5f, 1.5f, 4) + Vector3.up * 7.5f;
                spinV = Helpers.RandomBetween(500, 900) * (Helpers.Chance(.5f) ? 1 : -1);
                BanHammer.Boom(place);
                VisualEffects.Number(position + Vector3.up * 1.3f, "BANNED!", new Color(1, .35f, .25f), 2.6f);
                SoundPlayer.Play("hurt", position + Vector3.up, .9f, 1.3f);
                SoundPlayer.PlayUi("cheer", .4f);
            }

            public void Tick(float deltaTime)
            {
                time += deltaTime;
                var q = Quaternion.Euler(0, 90, 0);
                if (flying)
                {
                    velocity.y -= 7 * deltaTime;
                    position += velocity * deltaTime;
                    spin += spinV * deltaTime;
                    position.x = Mathf.Clamp(position.x, World.OwnerRoomMinX + .4f, World.OwnerRoomMaxX - .4f);
                    position.z = Mathf.Clamp(position.z, World.OwnerRoomMinZ + .4f, World.OwnerRoomMaxZ - .4f);
                    if (Helpers.Chance(deltaTime * 40))
                        VisualEffects.Emit(VisualEffects.T.Smoke, position + Vector3.up * .5f, UnityEngine.Random.insideUnitSphere * .4f,
                            .25f, .6f, new Color(.7f, .7f, .7f, .5f));
                    if (position.y > 3.1f || time > 1.5f)
                    {
                        flying = false;
                        away = true;
                        time = 0;
                        VisualEffects.Burst(VisualEffects.T.Star, position + Vector3.up * .5f, 20, 2.6f, .3f, .8f, gold);
                        SoundPlayer.Play("poof", position, 1);
                        SoundPlayer.PlayUi("golden", .5f);
                        baboon.Show(false);
                        talk.text = "";
                    }
                }
                else if (away)
                {
                    if (time < 3.2f)
                        return;
                    away = false;
                    time = 0;
                    position = home;
                    spin = 0;
                    baboon.Show(true);
                    GameOwner.Poof(home + Vector3.up * .5f, new Color(.8f, .5f, 1));
                    SoundPlayer.Play("laugh", home, .7f, 1.3f);
                    talk.text = again[n % again.Length];
                    sayAt = Time.time + 5;
                }
                else if (Time.time > sayAt)
                {
                    sayAt = Time.time + 5;
                    talk.text = lines[say++ % lines.Length];
                    if (Helpers.Chance(.6f))
                        SoundPlayer.Play("ooh", home, .4f, 1.4f);
                }

                float sine = Mathf.Sin(Time.time * 6);
                float width = Mathf.Sin(Time.time * 11);
                var look = PlayerMovement.Instance.head - (position + Vector3.up * .7f);
                float yaw = flying ? spin : Helpers.YawOf(look);
                q = Quaternion.Euler(0, yaw, 0);
                var r = flying ? Quaternion.Euler(spin, yaw, 0) : q;
                var h = position + Vector3.up * (.70f + (flying ? 0 : Mathf.Abs(sine) * .05f));
                baboon.Pose(h, r, h + r * new Vector3(-.26f, flying ? .15f : .02f + width * .05f, .16f), r * Quaternion.Euler(-40, 0, 0),
                    h + r * new Vector3(.26f, flying ? .12f : .02f - width * .05f, .16f), r * Quaternion.Euler(-40, 0, 0),
                    Vector4.one * .1f, Vector4.one * .1f, deltaTime);
                talk.transform.position = position + Vector3.up * 1.22f;
                var delta = talk.transform.position - PlayerMovement.Instance.head;
                if (delta.sqrMagnitude > .01f)
                    talk.transform.rotation = Quaternion.LookRotation(delta);
            }
        }
    }
}
