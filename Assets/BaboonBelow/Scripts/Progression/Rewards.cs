using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Prizes you choose or pick up with your hands.</summary>
    public static partial class Rewards
    {
        static SeededRandom Random => new SeededRandom(UnityEngine.Random.Range(1, 1 << 30));

        public static Weapon RollWeapon(float luck)
        {
            var l = new List<int>();
            foreach (int weapon in SaveSystem.Data.weapons)
            {
                if (weapon > 0)
                    l.Add(weapon);
            }

            if (DungeonRun.daily || l.Count < 3)
            {
                for (int i = 1; i < WeaponType.All.Length; i++)
                {
                    if (!l.Contains(i) && (DungeonRun.daily || i <= 6))
                        l.Add(i);
                }
            }

            for (int t = 0; t < 6; t++)
            {
                var roll = Weapon.Roll(Random, l, DungeonRun.floor, luck + RunInventory.Luck);
                if (roll.kind != RunInventory.weapons[0].kind && roll.kind != RunInventory.weapons[1].kind || t == 5
                    || Helpers.Chance(.25f))
                    return roll;
            }

            return new Weapon(WeaponKind.Club);
        }

        static List<(BoonKind b, int n)> Picks(int count, int bonus)
        {
            var random = Random;
            var o = new List<(BoonKind, int)>();
            var w = new float[(int)BoonKind.Count];
            for (int i = 0; i < w.Length; i++)
            {
                var boonType = BoonType.All[i];
                if (RunInventory.boon[i] >= boonType.maxLevel)
                    continue;
                float forward = RunInventory.boon[i] > 0 ? 1.5f : 1;
                int fam = 0;
                foreach (int k in RunInventory.order)
                {
                    if (BoonType.All[k].family == boonType.family)
                        fam++;
                }

                forward *= 1 + .12f * Mathf.Min(fam, 5);
                if (i == (int)BoonKind.NineLives)
                    forward *= CurseRules.OneLife ? 0 : .45f;
                if (i == (int)BoonKind.Shatter && !RunInventory.Has(BoonKind.ColdKnuckles) && !RunInventory.Has(BoonKind.ColdSnap)
                    && !RunInventory.Has(BoonKind.FrostNova))
                    forward *= .15f;
                if (i == (int)BoonKind.Meltdown && !RunInventory.Has(BoonKind.EmberFists))
                    forward *= .3f;
                if (i == (int)BoonKind.Wildfire && !RunInventory.Has(BoonKind.EmberFists))
                    forward *= .2f;
                w[i] = forward;
            }

            for (int c = 0; c < count; c++)
            {
                float s = 0;
                foreach (var x in w)
                    s += x;
                if (s <= .001f)
                    break;
                int weighted = random.Weighted(w);
                if (w[weighted] <= 0)
                    break;
                w[weighted] = 0;
                int number = 1 + bonus;
                float length = .10f + .02f * DungeonRun.floor + .05f * RunInventory.Luck;
                if (random.Chance(length))
                    number++;
                if (random.Chance(length * .3f))
                    number++;
                number = Mathf.Min(number, BoonType.All[weighted].maxLevel - RunInventory.boon[weighted]);
                o.Add(((BoonKind)weighted, Mathf.Max(1, number)));
            }

            return o;
        }

        static Transform Tablet(Transform parent, BoonKind boonKind, int count, string foot)
        {
            var boonType = BoonType.All[(int)boonKind];
            var color = BoonType.FamCol[(int)boonType.family];
            var target = new GameObject("tablet").transform;
            target.SetParent(parent, false);
            var created = Helpers.NewObject("card", target, AssetLoader.Mesh("tablet"), AssetLoader.Char("Items"));
            created.transform.localPosition = Vector3.zero;
            var material = new Material(AssetLoader.EffectMaterial("fx_glow"));
            material.SetColor(ShaderIds.Color, color.WithAlpha(.35f));
            var model = Helpers.NewObject("glow", target, MeshShapes.Quad, material);
            model.transform.localPosition = new Vector3(0, 0, -.06f);
            model.transform.localScale = new Vector3(.95f, 1.15f, 1);
            int have = RunInventory.boon[(int)boonKind];
            var face = new GameObject("face").transform;
            face.SetParent(target, false);
            face.localPosition = new Vector3(0, 0, .045f);
            face.localRotation = Quaternion.Euler(0, 180, 0);
            var icon = World.Icon(face, BoonType.FamIcon[(int)boonType.family], color, .12f);
            icon.transform.localPosition = new Vector3(0, .165f, 0);
            var label = GameMenus.Text(face, boonType.name, .40f, Color.Lerp(color, Color.white, .35f), .37f);
            label.transform.localPosition = new Vector3(0, .075f, 0);
            var tx = GameMenus.Text(face, boonType.text(have + count), .285f, GameMenus.Cream, .345f);
            tx.transform.localPosition = new Vector3(0, -.06f, 0);
            var lv = GameMenus.Text(face,
                foot ?? (have == 0 ? "NEW" + (count > 1 ? "  LEVEL " + GameMenus.Roman(count) : "")
                : "LEVEL " + GameMenus.Roman(have) + " > " + GameMenus.Roman(have + count)), .27f, count > 1 ? new Color(1, .82f, .3f)
                : new Color(.75f, .9f, 1));
            lv.transform.localPosition = new Vector3(0, -.205f, 0);
            return target;
        }

        static void FacePlayer(Transform target, float deltaTime)
        {
            var vector = (PlayerMovement.Instance.head - target.position).Flat();
            if (vector.sqrMagnitude > .04f)
                target.rotation = Quaternion.Slerp(target.rotation, Quaternion.LookRotation(vector), deltaTime * 6);
        }

        /// <summary>Three floating tablets. Take one, the others vanish.</summary>
        public static void Boons(Vector3 place, int bonus, Room otherRoom, bool jingle)
        {
            if (otherRoom == null || !otherRoom.root)
                return;
            var picks = Picks(3, bonus);
            if (picks.Count == 0)
            {
                Loot.Bananas(place + Vector3.up * .5f, 25);
                return;
            }

            if (jingle)
                SoundPlayer.Play("boon", place, .7f);
            var root = new GameObject("boons").transform;
            root.SetParent(otherRoom.root, false);
            root.position = place + Vector3.up * .66f;
            var flat = (PlayerMovement.Instance.head - place).Flat();
            root.rotation = Quaternion.LookRotation(flat.sqrMagnitude < .05f ? Vector3.forward : flat);
            var made = new List<Interactable>();
            PushButton pushButton = null;
            void Fill()
            {
                foreach (var interactable in made)
                {
                    interactable.gone = true;
                    Helpers.Kill(interactable.transform.gameObject);
                }

                made.Clear();
                for (int i = 0; i < picks.Count; i++)
                {
                    var pick = picks[i];
                    float x = (i - (picks.Count - 1) * .5f) * .56f;
                    var target = Tablet(root, pick.b, pick.n, null);
                    target.localPosition = new Vector3(-x, 0, -Mathf.Abs(x) * .0f + Mathf.Abs(x) * .22f);
                    target.localRotation = Quaternion.Euler(0, x * 34, 0);
                    var bp = target.localPosition;
                    int id = i;
                    var tint = BoonType.FamCol[(int)BoonType.All[(int)pick.b].family];
                    Interactable thing = null;
                    thing = GameMenus.Add(new Interactable { transform = target, radius = .25f, room = otherRoom, color = tint,
                        label = "boon", onUse = height => Pick(thing, pick) });
                    thing.pop = -.15f * i;
                    thing.tick = deltaTime =>
                    {
                        float s = Mathf.Max(.01f, Helpers.OutBack(Mathf.Max(0, thing.pop))) * (1 + .09f * thing.hover);
                        target.localScale = Vector3.one * s;
                        target.localPosition = bp + Vector3.up * Mathf.Sin(Time.time * 1.7f + id) * .015f
                            + Vector3.forward * thing.hover * .05f;
                        if (Helpers.Chance(deltaTime * 3))
                            VisualEffects.Emit(VisualEffects.T.Glow, target.position + UnityEngine.Random.insideUnitSphere * .28f,
                                Vector3.up * .25f, .06f, .9f, tint);
                    };
                    made.Add(thing);
                }
            }

            void Pick(Interactable thing, (BoonKind b, int n) pk)
            {
                if (thing.gone || Time.time - thing.bornAt < .5f)
                    return;
                RunInventory.AddBoon(pk.b, pk.n);
                var tint = thing.color;
                SoundPlayer.PlayUi("upgrade", .8f);
                HUD.Pulse(tint, .5f);
                GameMenus.Toast(BoonType.All[(int)pk.b].name.ToUpper(), BoonType.All[(int)pk.b].text(RunInventory.Level(pk.b)), 2.6f, tint);
                foreach (var interactable in made)
                {
                    VisualEffects.Burst(VisualEffects.T.Glow, interactable.Position, 12, 1.4f, .10f, .6f, interactable.color);
                    interactable.gone = true;
                    Helpers.Kill(interactable.transform.gameObject);
                }

                made.Clear();
                Helpers.Kill(root.gameObject);
                Achievement.Check();
            }

            Fill();
            if (RunInventory.rerolls > 0 || true)
            {
                var bt = new GameObject("reroll").transform;
                bt.SetParent(root, false);
                bt.localPosition = new Vector3(0, -.40f, .10f);
                bt.localRotation = Quaternion.Euler(-18, 180, 0);
                pushButton = new PushButton(bt, Vector3.zero, .34f, .085f, "", GameMenus.Purple, () =>
                {
                    int cost = Cost();
                    if (RunInventory.rerolls > 0)
                    {
                        RunInventory.rerolls--;
                    }
                    else
                    {
                        RunInventory.bananas -= cost;
                        paid++;
                    }

                    picks = Picks(3, bonus);
                    SoundPlayer.PlayUi("tick");
                    Fill();
                }, .27f);
                pushButton.isAllowed = () => RunInventory.rerolls > 0 || RunInventory.bananas >= Cost();
                pushButton.text = () => RunInventory.rerolls > 0 ? "NEW CHOICES  (" + RunInventory.rerolls + " free)"
                    : "NEW CHOICES  " + Cost() + " bananas";
            }

            int Cost() => 15 + 15 * paid;
        }

        static int paid;
        public static int WeaponPrice(Weapon weapon) =>
            Price(28 + 24 * weapon.rarity + 14 * weapon.level + 4 * Mathf.Min(DungeonRun.floor, 12));
        public static int Price(float p) => Mathf.Max(1, Mathf.RoundToInt(p * RunInventory.PriceMul * CurseRules.Price));
        static bool TryPay(int p)
        {
            if (RunInventory.bananas < p)
            {
                SoundPlayer.PlayUi("deny");
                GameMenus.Toast("NOT ENOUGH BANANAS", "You need " + p, 1.5f, new Color(1, .5f, .4f));
                return false;
            }

            if (p > 0)
            {
                RunInventory.bananas -= p;
                SoundPlayer.PlayUi("buy", .8f);
            }

            return true;
        }

        /// <summary>A weapon on a stand. Grab it with the hand that should use it; your old weapon stays on the stand.</summary>
        public static Interactable Stand(Vector3 place, Weapon weapon, int price, Room otherRoom, bool camp = false,
            Transform parent = null)
        {
            var root = new GameObject("stand").transform;
            root.SetParent(parent ? parent : otherRoom.root, false);
            root.position = place;
            var pedestal = Helpers.NewObject("pedestal", root, AssetLoader.Mesh("pedestal"), AssetLoader.Char("Props"));
            pedestal.transform.localScale = new Vector3(.62f, .55f, .62f);
            var group = Helpers.NewObject("weapon", root, AssetLoader.Mesh(weapon.Type.mesh ?? "w_club"),
                AssetLoader.Char("Items")).transform;
            var material = new Material(AssetLoader.EffectMaterial("fx_glow"));
            var gl = Helpers.NewObject("glow", root, MeshShapes.Disc, material).transform;
            gl.localPosition = Vector3.up * .40f;
            gl.localScale = Vector3.one * .8f;
            var tg = GameMenus.Text(root, "", .48f, Color.white);
            tg.transform.localPosition = Vector3.up * .22f;
            var cur = weapon;
            int cost = price;
            Interactable thing = null;
            void Show()
            {
                bool has = cur.Type.mesh != null;
                group.gameObject.SetActive(has);
                if (has)
                {
                    group.GetComponent<MeshFilter>().sharedMesh = AssetLoader.Mesh(cur.Type.mesh);
                    group.GetComponent<MeshRenderer>().sharedMaterial = cur.Type.SharedMaterial;
                }

                material.SetColor(ShaderIds.Color, cur.Tint.WithAlpha(has ? .6f : 0));
                tg.text = cost > 0 ? cost + " bananas" : "";
                thing.color = cur.Tint;
            }

            thing = GameMenus.Add(new Interactable { transform = root, offset = Vector3.up * .60f, radius = .26f, room = otherRoom,
                label = "weapon", isAllowed = () => cur.Type.mesh != null, title = () => cur.Name,
                info = () => "<color=#" + ColorUtility.ToHtmlStringRGB(cur.Tint) + ">" + Weapon.RarName[cur.rarity] + "</color>  "
                + cur.Lines + (cost > 0 ? "\n<color=#FFD36B>" + cost + " bananas</color>"
                : "\n<color=#B8FFB0>Grab it to swap with that hand</color>"), onUse = height =>
            {
                if (Time.time - thing.bornAt < .4f || thing.hoverLock > Time.time)
                    return;
                if (cost > 0 && !TryPay(cost))
                    return;
                cost = 0;
                int clamp = Mathf.Clamp(height, 0, 1);
                var old = RunInventory.weapons[clamp];
                FightingMoves.Instance.weaponHands[clamp].Back();
                FightingMoves.Instance.weaponHands[clamp].Weapon = cur;
                SoundPlayer.Play("grab", root.position, 1);
                SoundPlayer.PlayUi("upgrade", .5f);
                VisualEffects.Burst(VisualEffects.T.Glow, root.position + Vector3.up * .6f, 14, 1.4f, .1f, .5f, cur.Tint);
                GameMenus.Toast(cur.Name.ToUpper(), (clamp == 0 ? "Left" : "Right") + " hand  -  " + cur.Type.special, 1.8f, cur.Tint);
                cur = old;
                thing.hoverLock = Time.time + .8f;
                Show();
            } });
            thing.data = () => cur;
            thing.tick = deltaTime =>
            {
                float len = cur.Type.kind == WeaponKind.Shield ? 0 : cur.Type.reach * .5f;
                var rot = Quaternion.Euler(0, Time.time * 40, 0) * Quaternion.Euler(cur.kind == WeaponKind.Shield ? 90 : -28, 0, 0);
                float s = .85f * Mathf.Max(.01f, Helpers.OutBack(thing.pop)) * (1 + .1f * thing.hover);
                group.SetPositionAndRotation(root.position + Vector3.up * (.62f + Mathf.Sin(Time.time * 2) * .02f)
                    - rot * Vector3.forward * len * s, rot);
                group.localScale = Vector3.one * s;
                var vector = (tg.transform.position - PlayerMovement.Instance.head).Flat();
                if (vector.sqrMagnitude > .01f)
                {
                    tg.transform.rotation = Quaternion.LookRotation(vector);
                    tg.transform.position = root.position + Vector3.up * .22f - vector.normalized * .30f;
                }

                if (Helpers.Chance(deltaTime * 3) && cur.rarity > 1)
                    VisualEffects.Emit(VisualEffects.T.Glow, root.position + Vector3.up * .5f + UnityEngine.Random.insideUnitSphere * .25f,
                        Vector3.up * .3f, .06f, .8f, cur.Tint);
            };
            Show();
            return thing;
        }

        /// <summary>Food: heals or makes you permanently healthier for this run.</summary>
        public static void Fruit(Vector3 place, float heal, int maxHp, Room otherRoom, int price = 0)
        {
            var root = new GameObject("fruit").transform;
            root.SetParent(otherRoom.root, false);
            root.position = place;
            var pedestal = Helpers.NewObject("pedestal", root, AssetLoader.Mesh("pedestal"), AssetLoader.Char("Props"));
            pedestal.transform.localScale = new Vector3(.62f, .55f, .62f);
            var group = Helpers.NewObject("heart", root, AssetLoader.Mesh("i_heart"), AssetLoader.Char("Items")).transform;
            group.localScale = Vector3.one * (maxHp > 0 ? 2.4f : 1.9f);
            var tg = GameMenus.Text(root, price > 0 ? price + " bananas" : "", .48f, Color.white);
            tg.transform.localPosition = Vector3.up * .22f;
            Interactable thing = null;
            var tint = maxHp > 0 ? new Color(1, .75f, .3f) : new Color(1, .45f, .45f);
            thing = GameMenus.Add(new Interactable { transform = root, offset = Vector3.up * .58f, radius = .24f, room = otherRoom,
                color = tint, label = "fruit", title = () => maxHp > 0 ? "Big Heart" : "Juicy Heart",
                info = () => (maxHp > 0 ? "+" + maxHp + " maximum health for this run"
                : "Heals " + Mathf.RoundToInt(heal * 100) + "% of your health")
                + (price > 0 ? "\n<color=#FFD36B>" + price + " bananas</color>" : "\n<color=#B8FFB0>Grab it to eat it</color>"),
                onUse = height =>
            {
                if (Time.time - thing.bornAt < .4f || thing.gone)
                    return;
                if (maxHp == 0 && Player.LocalPlayer.health >= Player.LocalPlayer.maxHp - .5f)
                {
                    if (Time.time > thing.hoverLock)
                    {
                        thing.hoverLock = Time.time + 1.5f;
                        GameMenus.Toast("YOU ARE FULL", "Come back when you are hurt", 1.6f, tint);
                    }

                    return;
                }

                if (!TryPay(price))
                    return;
                if (maxHp > 0)
                {
                    RunInventory.bonusHp += maxHp;
                    Player.LocalPlayer.maxHp = RunInventory.MaxHp;
                    Player.LocalPlayer.Heal(maxHp + 10);
                }
                else
                {
                    Player.LocalPlayer.Heal(RunInventory.MaxHp * heal);
                }

                SoundPlayer.Play("heal", root.position, 1);
                VisualEffects.Burst(VisualEffects.T.Glow, root.position + Vector3.up * .6f, 16, 1.5f, .12f, .7f, tint);
                thing.gone = true;
                group.gameObject.SetActive(false);
                tg.text = "";
            } });
            thing.tick = deltaTime =>
            {
                group.SetPositionAndRotation(root.position + Vector3.up * (.58f + Mathf.Sin(Time.time * 2.4f) * .025f),
                    Quaternion.Euler(0, Time.time * 60, 0));
                var vector = (tg.transform.position - PlayerMovement.Instance.head).Flat();
                if (vector.sqrMagnitude > .01f)
                {
                    tg.transform.rotation = Quaternion.LookRotation(vector);
                    tg.transform.position = root.position + Vector3.up * .22f - vector.normalized * .30f;
                }
            };
        }

        /// <summary>Makes one weapon stronger.</summary>
        public static void Anvil(Vector3 place, float price, Room room, int uses)
        {
            var root = new GameObject("anvil").transform;
            root.SetParent(room.root, false);
            root.position = place;
            var model = Helpers.NewObject("anvil", root, AssetLoader.Mesh("anvil"), AssetLoader.Char("Props"));
            model.transform.localScale = Vector3.one * .9f;
            int left = uses;
            var front = (PlayerMovement.Instance.head - place).Flat();
            if (DungeonRun.phase != RunPhase.Dungeon)
                front = DoorDir(room);
            var board = new GameObject("buttons").transform;
            board.SetParent(root, false);
            board.localPosition = Vector3.up * .74f;
            board.rotation = Quaternion.LookRotation(-(front.sqrMagnitude < .1f ? Vector3.forward : front));
            var head = GameMenus.Text(board, "MAKE A WEAPON STRONGER", .42f, new Color(1, .8f, .45f));
            head.transform.localPosition = Vector3.up * .20f;
            int Cost(int i) => price <= 0 ? 0 : Price(price + 22 * RunInventory.weapons[i].level);
            for (int k = 0; k < 2; k++)
            {
                int i = k;
                var button = new PushButton(board, new Vector3(i == 0 ? -.23f : .23f, 0, 0), .42f, .20f, "", GameMenus.Gold, () =>
                {
                    if (!TryPay(Cost(i)))
                        return;
                    left--;
                    var weapon = RunInventory.weapons[i];
                    weapon.level = Mathf.Min(15, weapon.level + 1);
                    RunInventory.weapons[i] = weapon;
                    SoundPlayer.Play("bonk", place, 1);
                    SoundPlayer.PlayUi("upgrade");
                    VisualEffects.Burst(VisualEffects.T.Spark, place + Vector3.up * .5f, 30, 4, .07f, .6f, new Color(1, .7f, .3f), default,
                        2);
                    GameMenus.Toast(weapon.Name.ToUpper(), Mathf.RoundToInt(weapon.Damage) + " damage now", 2, weapon.Tint);
                    if (left <= 0)
                    {
                        head.text = "DONE";
                    }
                }, .27f);
                button.isAllowed = () => left > 0 && RunInventory.bananas >= Cost(i)
                    && (RunInventory.weapons[i].kind != WeaponKind.Fist || true);
                button.text = () => (i == 0 ? "LEFT\n" : "RIGHT\n") + RunInventory.weapons[i].Name + "\n<size=80%>"
                    + Mathf.RoundToInt(RunInventory.weapons[i].Damage) + " > "
                    + Mathf.RoundToInt(new Weapon(RunInventory.weapons[i].kind, RunInventory.weapons[i].rarity,
                    RunInventory.weapons[i].level + 1).Damage) + " damage" + (Cost(i) > 0 ? "\n" + Cost(i) + " bananas" : "");
            }
        }

        public static Vector3 DoorDir(Room room)
        {
            foreach (var corridor in room.links)
            {
                if (!corridor.secret)
                    return (corridor.middle - room.center).Flat().normalized;
            }

            foreach (var corridor in room.links)
                return (corridor.middle - room.center).Flat().normalized;
            return Vector3.forward;
        }
    }
}
