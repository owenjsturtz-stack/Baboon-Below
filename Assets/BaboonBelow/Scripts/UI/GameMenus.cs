using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>Signs, buttons and messages in the world.</summary>
    public static partial class GameMenus
    {
        public static readonly List<PushButton> btns = new List<PushButton>();
        public static readonly List<Interactable> things = new List<Interactable>();
        static readonly bool[] busy = new bool[2];
        public static readonly int[] holding = new int[2];
        public static readonly float[] heldAt = new float[2];
        static Transform root, card, cardBg;
        public static Transform Root => root;

        static TextMeshPro cardT, cardB;
        static Interactable cardFor;
        static readonly Transform[] fingerDots = new Transform[2];
        static readonly Transform[] line = new Transform[2];
        public static Transform panel;
        static Action<float> panelTick;
        public static bool PanelOpen => panel;

        static readonly PushButton[] hovB = new PushButton[2];
        static readonly Interactable[] hovT = new Interactable[2];
        public static readonly Color Dark = new Color(.13f, .10f, .10f);
        public static readonly Color Wood = new Color(.60f, .41f, .26f);
        public static readonly Color Green = new Color(.30f, .62f, .26f);
        public static readonly Color Red = new Color(.74f, .24f, .20f);
        public static readonly Color Blue = new Color(.22f, .45f, .72f);
        public static readonly Color Gold = new Color(.86f, .60f, .14f);
        public static readonly Color Purple = new Color(.50f, .30f, .68f);
        public static readonly Color Grey = new Color(.38f, .36f, .38f);
        public static readonly Color Cream = new Color(1f, .94f, .80f);
        /// <summary>True when this hand is busy with a button, an item or a bomb, so it should not swing or shoot.</summary>
        public static bool HoldsItem(int i) => busy[i] || holding[i] != 0;
        /// <summary>This hand carries something so heavy that it can not push you.</summary>
        public static bool CarriesHeavy(int i) => holding[i] == SpecialRooms.IdolCarried;
        public static void Init(Transform parent)
        {
            btns.Clear();
            things.Clear();
            toasts.Clear();
            panel = null;
            holding[0] = holding[1] = 0;
            busy[0] = busy[1] = false;
            root = new GameObject("UI").transform;
            root.SetParent(parent, false);
            card = new GameObject("info card").transform;
            card.SetParent(root, false);
            cardBg = Helpers.NewObject("back", card, MeshShapes.RoundBox(new Vector3(.5f, .5f, .02f), .02f),
                AssetLoader.Wood(Panel)).transform;
            cardT = Text(card, "", .42f, Color.white, .52f);
            cardB = Text(card, "", .27f, Cream, .52f);
            cardB.alignment = TextAlignmentOptions.Top;
            card.gameObject.SetActive(false);
            for (int i = 0; i < 2; i++)
            {
                var material = new Material(AssetLoader.EffectMaterial("fx_glow", true, 8));
                material.SetColor(ShaderIds.Color, new Color(1, .95f, .7f, 1));
                fingerDots[i] = Helpers.NewObject("dot", root, MeshShapes.Quad, material).transform;
                fingerDots[i].GetComponent<Renderer>().sortingOrder = 105;
                fingerDots[i].localScale = Vector3.one * .05f;
                var lm = new Material(AssetLoader.EffectMaterial(""));
                lm.SetColor(ShaderIds.Color, new Color(1, .9f, .6f, .35f));
                line[i] = Helpers.NewObject("line", root, MeshShapes.Cube, lm).transform;
                fingerDots[i].gameObject.SetActive(false);
                line[i].gameObject.SetActive(false);
            }
        }

        // ---------- writing
        /// <summary>World text. Readable when you look along its forward direction. Size 1 is about 10 cm high.</summary>
        public static TextMeshPro Text(Transform parent, string line, float size, Color tint, float width = 0,
            TextAlignmentOptions textAlignmentOptions = TextAlignmentOptions.Center, bool over = false)
        {
            var created = new GameObject("text");
            created.transform.SetParent(parent, false);
            var label = created.AddComponent<TextMeshPro>();
            label.font = AssetLoader.font;
            if (over && AssetLoader.fontOver)
                label.fontSharedMaterial = AssetLoader.fontOver;
            else if (AssetLoader.fontOut)
                label.fontSharedMaterial = AssetLoader.fontOut;
            label.fontSize = size;
            label.color = tint;
            label.alignment = textAlignmentOptions;
            label.textWrappingMode = width > 0 ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.rectTransform.sizeDelta = new Vector2(width > 0 ? width : 4, .1f);
            label.text = line;
            Helpers.Plain(label.renderer);
            if (over)
                label.renderer.sortingOrder = 110;
            return label;
        }

        static readonly Dictionary<Vector4, Mesh> planks = new Dictionary<Vector4, Mesh>();
        static readonly Color Frame = new Color(.95f, .82f, .72f);
        static readonly Color Panel = new Color(.50f, .43f, .41f);
        /// <summary>A wooden plate. Across means the planks lie sideways.</summary>
        static Transform Plank(Transform parent, Vector3 point, float width, float height, float thick, Color color, bool across)
        {
            var k = new Vector4(width, height, thick, across ? 1 : 0);
            if (!planks.TryGetValue(k, out var mesh) || !mesh)
                planks[k] = mesh = MeshShapes.RoundBox(new Vector3(width * .5f, height * .5f, thick * .5f), .02f, across ? -1.05f : 1.3f);
            var created = Helpers.NewObject("slab", parent, mesh, AssetLoader.Wood(color));
            created.transform.localPosition = point;
            return created.transform;
        }

        public static Transform Slab(Transform parent, Vector3 point, float width, float height, Color color, float thick = .03f)
        {
            var created = Helpers.NewObject("slab", parent, MeshShapes.RoundBox(new Vector3(width * .5f, height * .5f, thick * .5f), .02f),
                AssetLoader.Flat(color));
            created.transform.localPosition = point;
            return created.transform;
        }

        /// <summary>A wooden notice board. Its front looks towards the given direction.</summary>
        public static Transform Board(Transform parent, Vector3 position, float faceYaw, float width, float height, string title,
            float tilt = 8, bool legs = true)
        {
            var board = new GameObject("board " + title).transform;
            board.SetParent(parent, false);
            board.localPosition = position;
            board.localRotation = Quaternion.Euler(0, faceYaw + 180, 0) * Quaternion.Euler(tilt, 0, 0);
            if (legs)
            {
                WoodenBoard(board, width, height);
            }
            else
            {
                Plank(board, new Vector3(0, 0, .045f), width + .11f, height + .11f, .06f, Frame, false);
                Plank(board, new Vector3(0, 0, .02f), width, height, .03f, Panel, true);
            }

            if (!string.IsNullOrEmpty(title))
            {
                var label = Text(board, title, .72f, Cream, width * .96f);
                label.transform.localPosition = new Vector3(0, height * .5f - .066f, -.004f);
            }

            if (legs)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    var l = Helpers.NewObject("leg", board, MeshShapes.RoundBox(new Vector3(.03f, .5f, .03f), .012f, 1.3f),
                        AssetLoader.Wood(Frame)).transform;
                    l.localPosition = new Vector3(s * width * .42f, -height * .5f - .32f, .06f);
                }
            }

            Helpers.NewBoxCollider(board, new Vector3(0, 0, .055f), new Vector3(width + .09f, height + .09f, .09f), GameConstants.World,
                "board");
            return board;
        }

        public static TextMeshPro Label(Transform board, string text, float size, Vector2 at, Color color, float width = 0,
            TextAlignmentOptions textAlignmentOptions = TextAlignmentOptions.Center)
        {
            var label = Text(board, text, size, color, width, textAlignmentOptions);
            label.transform.localPosition = new Vector3(at.x, at.y, -.006f);
            return label;
        }

        // ---------- pop-up messages
        sealed class Msg
        {
            public TextMeshPro title, subtitle;
            public float time, life;
            public Transform transform;
            /// <summary>A menu was opened in front of this message, so it waits until the menu is gone.</summary>
            public bool waits;
        }

        static readonly List<Msg> toasts = new List<Msg>();
        public static void Toast(string title, string sub, float time, Color color)
        {
            if (!root)
                return;
            while (toasts.Count >= 2)
            {
                Helpers.Kill(toasts[0].transform.gameObject);
                toasts.RemoveAt(0);
            }

            var row = new GameObject("toast").transform;
            row.SetParent(root, false);
            var msg = new Msg
            {
                transform = row,
                life = time,
                title = Text(row, title, .74f, Color.Lerp(HUD.parchment, color, .30f), 0, TextAlignmentOptions.Center, true),
                subtitle = Text(row, sub, .44f, HUD.parchment, 0, TextAlignmentOptions.Center, true)
            };
            msg.subtitle.transform.localPosition = Vector3.down * .066f;
            msg.title.alpha = msg.subtitle.alpha = 0;
            toasts.Add(msg);
        }

        /// <summary>Host only: shows a message to every player.</summary>
        public static void ToastAll(string title, string sub, float time, Color color) =>
            MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.Toast).Text(title).Text(sub).Float(time).Float(color.r)
            .Float(color.g).Float(color.b));
        static void Toasts(float deltaTime)
        {
            bool up = PanelOpen || OwnerMenu.IsOpen || ModeratorMenus.IsOpen;
            float y = PanelOpen ? .69f : up ? .84f : -.27f;
            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                var toast = toasts[i];
                if (toast.waits && PanelOpen)
                {
                    toast.transform.localScale = Vector3.one * .0001f;
                    continue;
                }

                toast.waits = false;
                toast.time += deltaTime;
                if (toast.time > toast.life)
                {
                    Helpers.Kill(toast.transform.gameObject);
                    toasts.RemoveAt(i);
                    continue;
                }

                HUD.PlaceInView(toast.transform, new Vector3(0, y, 1.35f));
                // messages come and go softly and never cover what is in front of me
                float alpha = Mathf.Clamp01(toast.time / .25f) * Mathf.Clamp01((toast.life - toast.time) / .45f);
                toast.title.alpha = toast.subtitle.alpha = alpha;
                toast.transform.localScale = Vector3.one * (up ? .80f : 1);
                y += .15f;
            }
        }

        public static void ClearToasts()
        {
            foreach (var toast in toasts)
                Helpers.Kill(toast.transform.gameObject);
            toasts.Clear();
        }

        // ---------- hands, pointing and the mouse
        public static Interactable Add(Interactable thing)
        {
            things.Add(thing);
            return thing;
        }

        public static void ClearThings()
        {
            foreach (var thing in things)
                thing.gone = true;
            things.Clear();
            card.gameObject.SetActive(false);
        }

        // ---------- pots, crates and barrels in your hands
        static readonly Transform[] heldT = new Transform[2];
        static readonly int[] heldK = new int[2];
        static readonly string HelpPc =
            "<color=#FFD36B>MOVE</color>  W A S D to walk, the mouse to look. Walk against a block to climb it.\n<color=#FFD36B>FIGHT</color>  Left click swings your right hand, right click your left hand.\n<color=#FFD36B>SPECIAL</color>  Hit things to charge it, then press E (right hand) or F (left hand).\n<color=#FFD36B>SLAM</color>  C smashes the floor with both fists. It stops shockwaves too.\n<color=#FFD36B>PARRY</color>  Hit an enemy right when it glints.\n<color=#FFD36B>SLAP</color>  Hit enemy shots to send them back.\n<color=#FFD36B>USE</color>  Look at a sign, a weapon or a chest and left click.\n<color=#FFD36B>GRAB</color>  Hold G to grab bombs, pots, ivy and vines. Let go to throw.\n<color=#FFD36B>MORE</color>  R swaps with the weapon on your back, Shift frees your hands, H hoots, V takes out the camera, Tab opens this menu.\n<color=#FFD36B>FRIENDS</color>  The Code Machine in the castle opens games with friends and other players.";
        static readonly string HelpVr =
            "<color=#FFD36B>MOVE</color>  Push off the floor and walls with your hands, fast and hard. Turn your own body, or switch Joystick Turning on here.\n<color=#FFD36B>FIGHT</color>  Hold grip to draw a weapon and swing it. Let go while swinging to throw it, it comes back.\n<color=#FFD36B>SPECIAL</color>  Hit things to charge it, then pull the trigger.\n<color=#FFD36B>SLAM</color>  Raise both hands over your head and smash the floor. It stops shockwaves too.\n<color=#FFD36B>PARRY</color>  Hit an enemy right when it glints.\n<color=#FFD36B>SLAP</color>  Knock enemy shots back at them.\n<color=#FFD36B>GRAB</color>  Use grip to climb vines and ivy, pull levers, and pick up bombs, pots and crates to throw them.\n<color=#FFD36B>BACK</color>  Reach over your shoulder and squeeze grip to swap with the weapon on your back.\n<color=#FFD36B>CAMERA</color>  Press the left stick in to take it out. Hold it by the ropes, the trigger takes a photo.\n<color=#FFD36B>HOOT</color>  B or Y. Slap a friend's hand for a high five!\n<color=#FFD36B>FRIENDS</color>  The Code Machine in the castle opens games with friends and other players.";
    }
}
