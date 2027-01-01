using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>One player: you, or a friend in the same game.</summary>
    public sealed partial class Player
    {
        public static readonly List<Player> All = new List<Player>();
        public static Player LocalPlayer;
        public static Player Get(int id)
        {
            foreach (var player in All)
            {
                if (player.id == id)
                    return player;
            }

            return null;
        }

        public int id;
        public int furIndex;
        public int hatIndex;
        public int level = 1;
        public string name;
        public string uid = "";
        public readonly int[] worn = new int[4];
        public bool local, down;
        public float health = 100;
        public float maxHp = 100;
        public float invul;
        public float iceReady;
        public float novaReady;
        public float downAt;
        public float reviveT;
        public float lastSeen;
        public float hurtAt = -9;
        public float regenAt;
        public BaboonModel body;
        /// <summary>Whether this player is the owner of the game: checked by us, and for other guests also confirmed by the host.</summary>
        public bool owner => !local && proven && (sure || MultiplayerManager.IsHost || id == 0);

        public bool proven;
        public bool sure;
        public bool crowned = true;
        public bool knows;
        public bool greeted;
        /// <summary>The moderator room this player looks after, 0 to 4, checked by our own headset. -1 for everybody else.</summary>
        public bool badge = true;
        public Transform badgeOn;
        public int badgeKey;
        public int staff = -1;
        public readonly Moderators.Card card = new Moderators.Card();
        public byte[] ask;
        public float askAt, iceTill;
        Transform crown;
        public Vector3 head, velocity;
        public Quaternion headRot = Quaternion.identity;
        public readonly Vector3[] hand = new Vector3[2];
        public readonly Quaternion[] handRot = { Quaternion.identity, Quaternion.identity };
        public readonly int[] pack = { 0, 1 };
        public readonly bool[] drawn = new bool[2];
        readonly float[] grip = new float[2];
        readonly float[] trig = new float[2];
        struct Pose
        {
            public float time;
            public Vector3 head, leftHand, rightHand;
            public Quaternion headRotation, leftRotation, rightRotation;
        }

        readonly Pose[] past = new Pose[12];
        int pasts, lastMs;
        float stamp, shift, late, gap, delay;
        public string DelayText => "delay " + (delay * 1000).ToString("0") + " ms, uneven " + (late * 1000).ToString("0") + " ms, every "
            + (gap * 1000).ToString("0") + " ms";

        readonly WeaponModel[] view = new WeaponModel[2];
        TMPro.TextMeshPro nameTag;
        NamePlank namePlank;
        string nameShown;
        Transform root;
        bool hasPose;
        public Transform shadow;
        public Vector3 Chest => head + Vector3.down * .24f;
        public Vector3 Feet => local ? PlayerMovement.Instance.Feet : head + Vector3.down * .64f;
        public bool Alive => !down;

        public static Player Add(int id, bool local)
        {
            var player = new Player { id = id, local = local };
            player.root = new GameObject("Player " + id).transform;
            player.root.SetParent(GameManager.Instance.transform, false);
            player.body = new BaboonModel(player.root, local) { longer = 1.2f, shrug = .08f };
            player.name = "Baboon";
            All.Add(player);
            if (local)
                LocalPlayer = player;
            for (int i = 0; i < 2; i++)
                player.view[i] = new WeaponModel(player.root);
            player.shadow = Helpers.NewObject("shadow", player.root, MeshShapes.Disc, Blob).transform;
            if (!local)
            {
                player.nameTag = GameMenus.Text(player.root, "", .95f, GameMenus.Cream);
                player.nameTag.lineSpacing = -14;
                player.namePlank = new NamePlank(player.nameTag);
                player.body.Show(false);
            }

            player.maxHp = player.health = 100;
            return player;
        }

        static Material blob;
        public static Material Blob
        {
            get
            {
                if (!blob)
                {
                    blob = new Material(AssetLoader.EffectMaterial("fx_blob", false));
                    blob.SetColor(ShaderIds.Color, new Color(0, 0, 0, .62f));
                }

                return blob;
            }
        }

        public static void Remove(int id)
        {
            var player = Get(id);
            if (player == null)
                return;
            All.Remove(player);
            player.body.Destroy();
            Object.Destroy(player.root.gameObject);
            if (LocalPlayer == player)
                LocalPlayer = null;
        }

        public void SetInfo(string label, int fur, int hat)
        {
            name = string.IsNullOrEmpty(label) ? "Baboon " + (id + 1) : label;
            this.furIndex = Mathf.Clamp(fur, 0, Cosmetics.Furs.Length - 1);
            this.hatIndex = Mathf.Clamp(hat, 0, Cosmetics.Hats.Length - 1);
            Dress();
            nameShown = null;
        }

        /// <summary>Shows fur, hat and armor on the body.</summary>
        public void Dress()
        {
            if (local)
            {
                for (int i = 0; i < 4; i++)
                    worn[i] = SaveSystem.Data.worn[i];
                level = SaveSystem.Data.level;
                uid = SaveSystem.Data.uid;
            }

            var fur = Cosmetics.Furs[furIndex];
            body.Look(fur.color, fur.tint, worn[0] != 0 ? 0 : hatIndex);
            body.Wear(worn);
        }

        /// <summary>Name, looks, armor and level in one go, for the others.</summary>
        public static MessageBuffer WriteLook(MessageBuffer message, string name, int fur, int hat, int level, string uid, int[] worn)
        {
            message.Text(name).Byte(fur).Byte(hat).Byte(Mathf.Min(255, level)).Text(uid);
            for (int i = 0; i < 4; i++)
                message.Int(worn[i]);
            return message;
        }

        public MessageBuffer WriteLook(MessageBuffer message) => WriteLook(message, name, furIndex, hatIndex, level, uid, worn);
        public static void SkipLook(MessageBuffer message)
        {
            message.Text();
            message.Byte();
            message.Byte();
            message.Byte();
            message.Text();
            for (int i = 0; i < 4; i++)
                message.Int();
        }

        public void ReadLook(MessageBuffer message)
        {
            string name = message.Text();
            int f = message.Byte();
            int height = message.Byte();
            level = Mathf.Max(1, message.Byte());
            uid = message.Text();
            for (int i = 0; i < 4; i++)
                worn[i] = message.Int();
            SetInfo(FriendsManager.Clean(name), f, height);
        }

        public void SendInfo()
        {
            if (local)
                Dress();
            MultiplayerManager.Others(WriteLook(MultiplayerManager.Begin(GameEvent.Info).Byte(id)));
        }

        // ---------- each frame
        public void Tick(float deltaTime)
        {
            if (local)
            {
                var movement = PlayerMovement.Instance;
                head = movement.head;
                headRot = movement.headRot;
                velocity = movement.velocity;
                for (int i = 0; i < 2; i++)
                {
                    hand[i] = movement.hands[i].position;
                    handRot[i] = movement.hands[i].rotation;
                    grip[i] = movement.hands[i].gripV;
                    trig[i] = movement.hands[i].trigV;
                    pack[i] = BB.RunInventory.weapons[i].Pack;
                    drawn[i] = FightingMoves.Instance.weaponHands[i].Drawn;
                }

                maxHp = BB.RunInventory.MaxHp;
                if (health > maxHp)
                    health = maxHp;
                if (MultiplayerManager.Online && MultiplayerManager.Beat && Moved())
                    MultiplayerManager.Others(WritePose(MultiplayerManager.Begin(GameEvent.Pose)), false);
            }
            else
            {
                if (!hasPose)
                    return;
                var offset = head;
                Replay();
                if (deltaTime > 0)
                    velocity = Vector3.Lerp(velocity, (head - offset) / deltaTime, .2f);
            }
        }

        public void Late(float deltaTime)
        {
            if (!local && !hasPose)
                return;
            bool vis = !(local && (TestSettings.hideMe || ControllerInput.away));
            body.Show(vis);
            if (!vis)
            {
                if (local)
                    CameraDouble.Hide();
                foreach (var weaponModel in view)
                {
                    if (weaponModel.transform.gameObject.activeSelf)
                        weaponModel.transform.gameObject.SetActive(false);
                }

                shadow.gameObject.SetActive(false);
                return;
            }

            Vector4 F(int i) => new Vector4(Mathf.Max(grip[i], drawn[i] ? 1 : 0) * .9f, Mathf.Max(trig[i], drawn[i] ? .8f : grip[i] * .85f),
                Mathf.Max(grip[i], drawn[i] ? 1 : 0), 0);
            body.Pose(head, down && !local ? headRot * Quaternion.Euler(0, 0, 60) : headRot, hand[0], handRot[0], hand[1], handRot[1], F(0),
                F(1), deltaTime);
            if (local)
                CameraDouble.Pose(this, F(0), F(1), deltaTime);
            ChestBadge.Tick(this);
            float size = local ? FightingMoves.Size : 1;
            for (int i = 0; i < 2; i++)
            {
                view[i].Show(pack[i], local ? GameOwner.IsThisDevice : owner);
                view[i].Pose(hand[i], handRot[i], i == 0 ? -1 : 1, drawn[i] && !down, size, deltaTime);
            }

            float groundY = World.GroundY(head);
            float height = head.y - groundY;
            shadow.position = new Vector3(head.x, groundY + .03f, head.z) - Flat(headRot) * .06f;
            float sz = .62f + height * .12f;
            shadow.localScale = new Vector3(sz, 1, sz);
            shadow.gameObject.SetActive(height < 5 && groundY > -1);
            if (nameTag)
            {
                nameTag.transform.position = head + Vector3.up * .42f;
                var delta = nameTag.transform.position - PlayerMovement.Instance.head;
                if (delta.sqrMagnitude > .01f)
                    nameTag.transform.rotation = Quaternion.LookRotation(delta);
                nameTag.color = down ? new Color(1, .3f, .25f) : health < maxHp * .35f ? new Color(1, .7f, .3f) : GameMenus.Cream;
                string line = down ? name + "\n<size=70%>DOWN! Touch to help" : owner && crowned
                    ? "<color=#FFCB3D>" + name + "</color>\n<size=72%><color=#FF7A4A>THE OWNER</color>" : staff >= 0
                    && badge ? name + "\n<size=72%><color=#9FD4FF>MODERATOR</color>" : name + "\n<size=60%><color=#FFD98A>Level " + level
                    + "  " + PlayerLevel.Title(level);
                if (line != nameShown)
                {
                    nameShown = line;
                    nameTag.text = line;
                    namePlank.Fit();
                }
            }

            if (local)
                return;
            bool king = owner && crowned;
            if (king && !crown)
            {
                crown = Helpers.NewObject("owner crown", root, AssetLoader.Mesh("h_crown"), AssetLoader.Char("Items")).transform;
                crown.localScale = Vector3.one * 1.7f;
            }

            if (!crown)
                return;
            if (crown.gameObject.activeSelf != king)
                crown.gameObject.SetActive(king);
            if (!king)
                return;
            crown.SetPositionAndRotation(head + Vector3.up * (.66f + .02f * Mathf.Sin(Time.time * 2.2f)),
                Quaternion.Euler(0, Time.time * 70, 0));
            if (deltaTime > 0 && Helpers.Chance(deltaTime * 5))
                VisualEffects.Emit(VisualEffects.T.Star, crown.position + Random.insideUnitSphere * .16f, Vector3.up * .25f, .10f, .6f,
                    new Color(1, .85f, .35f));
        }

        Pose told;
        int toldMix;
        float toldAt;
    }
}
