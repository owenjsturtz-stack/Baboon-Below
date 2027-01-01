using UnityEngine;

namespace BB
{
    /// <summary>The newer prizes.</summary>
    public static partial class Rewards
    {
        public static ArmorPiece RollGear(float luck, int minRar = 0) => ArmorPiece.Roll(Random, DungeonRun.floor,
            luck + RunInventory.Luck * .6f + FloorEvents.Luck, minRar);
        /// <summary>A pillar of light over the really good things, so you can see them from across the room.</summary>
        public static Transform Beam(Transform root, Color color, float strength)
        {
            var material = new Material(AssetLoader.EffectMaterial("fx_glow"));
            material.SetColor(ShaderIds.Color, color * strength);
            var board = Helpers.NewObject("loot beam", root, MeshShapes.Quad, material).transform;
            board.localPosition = Vector3.up * 1.9f;
            board.localScale = new Vector3(.55f, 4.6f, 1);
            return board;
        }

        public static void FaceBeam(Transform board, float pulse)
        {
            if (!board)
                return;
            var vector = (board.position - PlayerMovement.Instance.head).Flat();
            if (vector.sqrMagnitude > .01f)
                board.rotation = Quaternion.LookRotation(vector);
            board.localScale = new Vector3(.50f + .08f * Mathf.Sin(Time.time * 2 + pulse), 4.6f, 1);
        }

        static readonly Vector3[] middle =
        {
            new Vector3(0, .755f, 0),
            new Vector3(0, .40f, 0),
            new Vector3(-.565f, .45f, 0),
            new Vector3(0, .02f, 0)
        };
        static readonly float[] showSize = { 1.05f, .92f, 1.25f, 2.0f };
        /// <summary>A piece of armor on a stand. Yours forever once you take it.</summary>
        public static Interactable GearStand(Vector3 place, ArmorPiece piece, Room otherRoom)
        {
            if (otherRoom == null || !otherRoom.root)
                return null;
            var armorType = piece.Type;
            var root = new GameObject("armor").transform;
            root.SetParent(otherRoom.root, false);
            root.position = place;
            var pedestal = Helpers.NewObject("pedestal", root, AssetLoader.Mesh("pedestal"), AssetLoader.Char("Props"));
            pedestal.transform.localScale = new Vector3(.62f, .55f, .62f);
            var piv = new GameObject("piece").transform;
            piv.SetParent(root, false);
            for (int s = 0; s < (armorType.slot == 2 ? 2 : 1); s++)
            {
                var m = Helpers.NewObject("mesh", piv, AssetLoader.Mesh(armorType.mesh), AssetLoader.Char("Gear")).transform;
                m.localScale = new Vector3(s == 1 ? -1 : 1, 1, 1);
                m.localPosition = Vector3.Scale(-middle[armorType.slot], m.localScale)
                    + (armorType.slot == 2 ? new Vector3(s == 0 ? -.10f : .10f, 0, 0) : Vector3.zero);
            }

            var material = new Material(AssetLoader.EffectMaterial("fx_glow"));
            material.SetColor(ShaderIds.Color, piece.Tint.WithAlpha(.7f));
            var gl = Helpers.NewObject("glow", root, MeshShapes.Disc, material).transform;
            gl.localPosition = Vector3.up * .40f;
            gl.localScale = Vector3.one * .85f;
            var beam = piece.rarity >= 2 ? Beam(root, piece.Tint, .16f + .09f * (piece.rarity - 2)) : null;
            if (piece.rarity >= 3)
                SoundPlayer.Jingle("rare");
            else
                SoundPlayer.Play("armor", place, .5f);
            int slot = armorType.slot;
            bool Better()
            {
                int width = SaveSystem.Data.worn[slot];
                return width == 0 || piece.Score > ArmorPiece.FromNumber(width).Score + .01f;
            }

            Interactable thing = null;
            thing = GameMenus.Add(new Interactable { transform = root, offset = Vector3.up * .68f, radius = .28f, room = otherRoom,
                label = "gear", color = piece.Tint, title = () => armorType.name,
                info = () => piece.Head + "  " + ArmorType.SlotName[slot].ToLower() + "\n" + piece.Lines
                + (Better() ? "\n<color=#B8FFB0>Grab it to put it on</color>"
                : "\n<color=#FFD36B>Yours is better. Grab it to send it home</color>"), onUse = height =>
            {
                if (Time.time - thing.bornAt < .4f || thing.gone)
                    return;
                bool better = Better();
                if (better)
                    PlayerArmor.PutOn(piece.Pack);
                else
                    PlayerArmor.Store(piece.Pack);
                SoundPlayer.Play("armor", root.position, 1);
                SoundPlayer.PlayUi("upgrade", .5f);
                HUD.Pulse(piece.Tint, .5f);
                VisualEffects.Burst(VisualEffects.T.Glow, root.position + Vector3.up * .7f, 20, 1.8f, .12f, .6f, piece.Tint);
                GameMenus.Toast(armorType.name.ToUpper(),
                    Weapon.RarName[piece.rarity] + "  -  " + (better ? "you put it on" : "waits in your armoury"), 2.6f, piece.Tint);
                PlayerLevel.AddExperience(5 + 6 * piece.rarity);
                Achievement.Check();
                thing.gone = true;
                Helpers.Kill(root.gameObject);
            } });
            thing.tick = deltaTime =>
            {
                float size = showSize[armorType.slot] * Mathf.Max(.01f, Helpers.OutBack(thing.pop)) * (1 + .1f * thing.hover);
                piv.localPosition = Vector3.up * (.74f + Mathf.Sin(Time.time * 2) * .02f);
                piv.localRotation = Quaternion.Euler(armorType.slot == 2 ? 20 : 0, Time.time * 45, 0);
                piv.localScale = Vector3.one * size;
                FaceBeam(beam, 0);
                if (piece.rarity > 0 && Helpers.Chance(deltaTime * (2 + 2 * piece.rarity)))
                    VisualEffects.Emit(piece.rarity >= 3 ? VisualEffects.T.Star : VisualEffects.T.Glow,
                        root.position + Vector3.up * .6f + UnityEngine.Random.insideUnitSphere * .35f, Vector3.up * .4f, .07f, .9f,
                        piece.Tint);
            };
            return thing;
        }

        /// <summary>One of the eleven relics. Falls back to armor when you have them all.</summary>
        public static void RelicStand(Vector3 place, Room otherRoom)
        {
            int next = Relic.Next(Random);
            if (next < 0)
            {
                GearStand(place, RollGear(2, 2), otherRoom);
                return;
            }

            var root = new GameObject("relic").transform;
            root.SetParent(otherRoom.root, false);
            root.position = place;
            var pedestal = Helpers.NewObject("pedestal", root, AssetLoader.Mesh("pedestal"), AssetLoader.Char("Props"));
            pedestal.transform.localScale = new Vector3(.62f, .55f, .62f);
            var m = Helpers.NewObject("relic", root, AssetLoader.Mesh(Relic.All[next].mesh), AssetLoader.Char("Gear")).transform;
            var tint = new Color(1, .82f, .3f);
            var beam = Beam(root, tint, .34f);
            SoundPlayer.Jingle("rare");
            Interactable thing = null;
            thing = GameMenus.Add(new Interactable { transform = root, offset = Vector3.up * .62f, radius = .26f, room = otherRoom,
                label = "relic", color = tint, title = () => Relic.All[next].name,
                info = () => Relic.All[next].line + "\n<color=#B8FFB0>A relic! Grab it, it stays in the castle forever</color>",
                onUse = height =>
            {
                if (Time.time - thing.bornAt < .4f || thing.gone)
                    return;
                thing.gone = true;
                Relic.Take(next);
                VisualEffects.Burst(VisualEffects.T.Star, root.position + Vector3.up * .7f, 26, 2.2f, .2f, .9f, tint);
                Helpers.Kill(root.gameObject);
            } });
            thing.tick = deltaTime =>
            {
                m.localPosition = Vector3.up * (.46f + Mathf.Sin(Time.time * 1.7f) * .03f);
                m.localRotation = Quaternion.Euler(0, Time.time * 40, 0);
                m.localScale = Vector3.one * 1.9f * Mathf.Max(.01f, Helpers.OutBack(thing.pop));
                FaceBeam(beam, 1);
                if (Helpers.Chance(deltaTime * 7))
                    VisualEffects.Emit(VisualEffects.T.Star, root.position + Vector3.up * .65f + UnityEngine.Random.insideUnitSphere * .35f,
                        Vector3.up * .35f, .09f, .9f, tint);
            };
        }
    }
}
