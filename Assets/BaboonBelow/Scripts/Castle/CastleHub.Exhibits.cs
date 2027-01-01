using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>The show pieces of the castle: portals, armor, weapons, relics, trophies and the baboons who hang around.</summary>
    public static partial class CastleHub
    {
        static Transform shows;
        static string showKey = "";
        static readonly Transform[] swirl = new Transform[3];
        static readonly TextMeshPro[] portalT = new TextMeshPro[3];
        static float sealedAt;
        static Transform kingBanana;
        static readonly string[] needs = { "", "Beat Old Mossjaw to open", "Beat Magmaw to open" };
        public static bool Open_(int realm) => (SaveSystem.Data.realms & 1 << realm) != 0;
        static string ColorCode(Color color) => "<color=#" + ColorUtility.ToHtmlStringRGB(color) + ">";
        static void Portals()
        {
            for (int i = 0; i < 3; i++)
            {
                var point = World.PortalAt(i);
                var biome = Biome.All[i];
                var label = GameMenus.Text(root, biome.name, 2.5f, Color.Lerp(biome.accent, Color.white, .35f));
                label.transform.localPosition = point + new Vector3(.62f, 4.72f, 0);
                label.transform.localRotation = Quaternion.Euler(0, 270, 0);
                var b = GameMenus.Text(root, "", 1.35f, GameMenus.Cream);
                b.transform.localPosition = point + new Vector3(.62f, 4.38f, 0);
                b.transform.localRotation = Quaternion.Euler(0, 270, 0);
                portalT[i] = b;
            }

            PortalLook();
        }

        static void PortalLook()
        {
            for (int i = 0; i < 3; i++)
            {
                bool on = Open_(i);
                var biome = Biome.All[i];
                var point = World.PortalAt(i);
                if (swirl[i])
                    Helpers.Kill(swirl[i].gameObject);
                var color = on ? biome.accent : new Color(.16f, .17f, .22f);
                swirl[i] = World.Swirl(root, point + new Vector3(.10f, 1.97f, 0), 90, 2.76f, 2.76f, color,
                    on ? Color.Lerp(biome.accent, Color.white, .55f) * 1.2f : new Color(.05f, .05f, .07f), true, on ? 1 : .55f);
                if (portalT[i])
                    portalT[i].text = on ? "Step in to start here" : needs[i];
            }
        }

        /// <summary>Walking into a portal starts a run in that world.</summary>
        static void PortalTick(float deltaTime)
        {
            var h = PlayerMovement.Instance.head;
            for (int i = 0; i < 3; i++)
            {
                var point = World.PortalAt(i);
                if (Open_(i) && Helpers.Chance(deltaTime * 9))
                {
                    float angle = Helpers.RandomBetween(0, 6.28f);
                    var offset = new Vector3(0, Mathf.Sin(angle), Mathf.Cos(angle)) * Helpers.RandomBetween(.9f, 1.35f);
                    VisualEffects.Emit(VisualEffects.T.Glow, point + new Vector3(.1f, 1.97f, 0) + offset,
                        new Vector3(Helpers.RandomBetween(.2f, .8f), 0, 0) - offset * .5f, Helpers.RandomBetween(.05f, .12f), 1.1f,
                        Biome.All[i].accent);
                }

                if (h.x > point.x - .05f || Mathf.Abs(h.z - point.z) > 1.35f || h.y > 3.6f || startAsked
                    || DungeonRun.phase != RunPhase.Camp)
                    continue;
                if (!Open_(i))
                {
                    if (Time.time > sealedAt)
                    {
                        sealedAt = Time.time + 3;
                        GameMenus.Toast("SEALED", needs[i], 2.2f, new Color(.7f, .75f, .9f));
                        SoundPlayer.PlayUi("deny");
                        PlayerMovement.Instance.Launch(new Vector3(4, 2, 0));
                    }
                }
                else if (MultiplayerManager.IsHost)
                {
                    startAsked = true;
                    SoundPlayer.Play("portal", point + Vector3.up * 2, 1);
                    DungeonRun.Begin(false, i);
                }
                else if (Time.time > sealedAt)
                {
                    sealedAt = Time.time + 3;
                    GameMenus.Toast("THE HOST GOES FIRST", "", 1.6f, Color.white);
                }
            }
        }

        // ---------- everything you have earned so far
        static void Displays()
        {
            var data = SaveSystem.Data;
            string key = data.weapons.Count + "/" + data.relics.Count + "/" + data.realms + "/" + data.wins + "/" + data.bossKills + "/" + MonstersMet;
            for (int i = 0; i < 18; i++)
                key += PlayerArmor.Best(i) + 1;
            if (key == showKey && shows)
                return;
            if (showKey != "" && shows)
                PortalLook();
            showKey = key;
            if (shows)
                Helpers.Kill(shows.gameObject);
            shows = new GameObject("displays").transform;
            shows.SetParent(root, false);
            Material dark = World.darkM;
            Material items = World.itemM;
            Material gear = World.gearM;
            var A = new List<(string, Vector3, Quaternion, Vector3)>();
            var B = new List<(string, Vector3, Quaternion, Vector3)>();
            var C = new List<(string, Vector3, Quaternion, Vector3)>();
            var D = new List<(string, Vector3, Quaternion, Vector3)>();
            var G = new List<(string, Vector3, Quaternion, Vector3)>();
            // weapons on the two racks: yours shine, the rest are only stone copies
            var rotation = Quaternion.Euler(0, 270, 0);
            for (int k = 1; k < WeaponType.All.Length; k++)
            {
                var weaponType = WeaponType.All[k];
                int count = k - 1;
                int rack = count / 8;
                int row = count % 8 / 4;
                int col = count % 4;
                float hx = (new[] { -.8f, -.27f, .27f, .8f })[col] * .86f;
                float hy = (row == 0 ? .92f : .42f) * 1.32f;
                var point = new Vector3(World.HallWallX - .02f, .75f, rack == 0 ? 4.35f : 6.35f) + rotation * new Vector3(hx, hy, .20f);
                bool flat = weaponType.kind == WeaponKind.Shield || weaponType.kind == WeaponKind.Rang || weaponType.kind == WeaponKind.Bow;
                var up = row == 0 ? Vector3.up : Vector3.down;
                var q = Quaternion.LookRotation(up, flat ? Vector3.left : Vector3.forward);
                bool own = data.weapons.Contains(k) || weaponType.free;
                float s = weaponType.kind == WeaponKind.Spear || weaponType.kind == WeaponKind.Scythe ? .80f
                    : weaponType.kind == WeaponKind.Shield ? .9f : 1;
                (weaponType.kind >= WeaponKind.Scythe ? own ? B : D : own ? A : C).Add((weaponType.mesh, point, q, Vector3.one * s));
            }

            // six stands, one for every set of armor
            for (int s = 0; s < 6; s++)
            {
                var place = new Vector3(11.2f, 0, 8.1f + s * .72f);
                for (int k = 0; k < 3; k++)
                {
                    int id = s * 3 + k;
                    var to = PlayerArmor.Best(id) >= 0 ? B : D;
                    string message = ArmorType.All[id].mesh;
                    if (k < 2)
                    {
                        to.Add((message, place + Vector3.up * .40f, rotation, Vector3.one * 1.2f));
                        continue;
                    }

                    foreach (int side in new[] { -1, 1 })
                        to.Add((message, place + Vector3.up * .40f + rotation * new Vector3(side * .438f, 0, 0), rotation,
                            new Vector3(side * 1.2f, 1.2f, 1.2f)));
                }

                int set = s;
                var name = new GameObject("stand sign").transform;
                name.SetParent(shows, false);
                name.localPosition = place + new Vector3(-.15f, 1.0f, 0);
                GameMenus.Add(new Interactable { transform = name, radius = .01f, color = ArmorType.SetCol[s],
                    title = () => ArmorType.SetName[set], info = () =>
                {
                    string text = "";
                    for (int k = 0; k < 3; k++)
                    {
                        int best = PlayerArmor.Best(set * 3 + k);
                        text += (best >= 0 ? ColorCode(Weapon.RarCol[best]) + ArmorType.All[set * 3 + k].name + "</color>"
                            : "<color=#CFC2AA>" + ArmorType.All[set * 3 + k].name + "  (not found yet)</color>") + "\n";
                    }

                    return text + "<size=90%>All three: " + ArmorType.SetText[set] + "</size>";
                } });
            }

            // relics on the two long tables
            for (int i = 0; i < Relic.All.Length; i++)
            {
                bool contains = data.relics.Contains(i);
                int tb = i < 6 ? 0 : 1;
                int k = tb == 0 ? i : i - 6;
                int count = tb == 0 ? 6 : 5;
                var point = new Vector3((tb == 0 ? 7.4f : 9.6f) + (k - (count - 1) * .5f) * .33f, .665f,
                    -9.0f + (k % 2 == 0 ? .10f : -.12f));
                (contains ? B : D).Add((Relic.All[i].mesh, point, Quaternion.Euler(0, k * 13 - 30, 0), Vector3.one * 1.05f));
                int id = i;
                var s = new GameObject("relic sign").transform;
                s.SetParent(shows, false);
                s.localPosition = point + Vector3.up * .12f;
                GameMenus.Add(new Interactable { transform = s, radius = .06f, color = new Color(1, .82f, .3f),
                    title = () => contains ? Relic.All[id].name : "???", info = () => contains ? Relic.All[id].line
                    : "A relic you have not found yet.\nTry secret rooms and strong chests" });
            }

            // boss trophies on the back wall
            var boss = new[]
            {
                (EnemyKind.Mossjaw, "OLD MOSSJAW", "crystalheart", 1.9f, 0),
                (EnemyKind.Magmaw, "MAGMAW", "r_fang", 1.5f, 1),
                (EnemyKind.Widow, "VELVET WIDOW", "r_eye", 1.7f, 1),
                (EnemyKind.King, "MANDRILL KING", "h_crown", 1.5f, 0)
            };
            for (int i = 0; i < 4; i++)
            {
                var(kind, nm, mesh, sc, set) = boss[i];
                int count = data.kindKills[(int)kind];
                var point = new Vector3((new[] { -4.4f, -3.05f, 3.05f, 4.4f })[i], 2.85f, World.HallBackZ + .06f);
                G.Add(("trophy", point, Quaternion.identity, Vector3.one));
                (set == 1 ? count > 0 ? B : D : count > 0 ? A
                    : C).Add((mesh, point + new Vector3(0, .05f, .20f), Quaternion.Euler(-8, 0, 0), Vector3.one * sc));
                var label = GameMenus.Text(shows,
                    count > 0 ? nm + "\n<size=80%><color=#FFD98A>beaten " + count + (count == 1 ? " time" : " times")
                    : "???\n<size=80%><color=#DCCFB6>not beaten yet", .85f, Color.white, 1.3f);
                label.transform.localPosition = point + new Vector3(0, -.62f, .08f);
                label.transform.localRotation = Quaternion.Euler(0, 180, 0);
            }

            MonsterShelf();
            World.Show(shows, "trophy boards", World.hallM, G);
            World.Show(shows, "items", items, A);
            World.Show(shows, "gear", gear, B);
            World.Show(shows, "stone copies", dark, C);
            World.Show(shows, "stone copies", World.dark2M, D);
            // the place of honour
            kingBanana = null;
            if (data.wins > 0)
            {
                kingBanana = Helpers.NewObject("golden banana", shows, AssetLoader.Mesh("i_golden"), AssetLoader.Char("Items")).transform;
                kingBanana.localPosition = new Vector3(0, 1.0f, -6.6f);
                kingBanana.localScale = Vector3.one * 3.4f;
            }

            var post = new GameObject("banana sign").transform;
            post.SetParent(shows, false);
            post.localPosition = new Vector3(0, .52f, -5.66f);
            post.localRotation = Quaternion.Euler(14, 180, 0);
            BoardControls.Thing(post, "menu_plank", new Vector3(0, 0, .03f), new Vector3(1.36f / 1.62f, .25f / .255f, 1), .9f);
            foreach (float x in new[] { -.46f, .46f })
            {
                var leg = BoardControls.Thing(post, "menu_plank", new Vector3(x, -.26f, .065f), new Vector3(.66f / 1.62f, .07f / .255f, 1), .7f);
                leg.localRotation *= Quaternion.Euler(0, 0, 90);
            }

            var heading = GameMenus.Text(post, data.wins > 0 ? "THE GOLDEN BANANA\n<size=70%>won back " + data.wins
                + (data.wins == 1 ? " time" : " times") : "THE GOLDEN BANANA BELONGS HERE\n<size=70%>the Mandrill King has it", .8f,
                new Color(1, .85f, .4f), 1.7f);
            heading.transform.localPosition = new Vector3(0, .004f, -.012f);
        }

        // ---------- level and numbers
        static void HeroBoard()
        {
            var board = GameMenus.Board(root, new Vector3(3.35f, .98f, -8.5f), 336, 1.50f, 1.12f, "YOUR BABOON", 8);
            var settings = SaveSystem.Data;
            var big = GameMenus.Label(board, "", .95f, new Vector2(-.40f, .315f), Color.white, .66f);
            var bar = new GameObject("bar").transform;
            bar.SetParent(board, false);
            bar.localPosition = new Vector3(-.40f, .165f, -.008f);
            void Q(string name, float width, Color color, float z)
            {
                var material = new Material(AssetLoader.EffectMaterial("", false, 8));
                material.SetColor(ShaderIds.Color, color);
                material.SetFloat(ShaderIds.ZT, 4);
                var created = Helpers.NewObject(name, bar, MeshShapes.Quad, material);
                created.transform.localPosition = new Vector3(0, 0, z);
                created.transform.localScale = new Vector3(width, .042f, 1);
            }

            Q("back", .62f, new Color(.08f, .06f, .07f), 0);
            Q("fill", .60f, new Color(1, .78f, .25f), -.003f);
            var fill = bar.Find("fill");
            var label = GameMenus.Label(board, "", .32f, new Vector2(-.40f, .110f), GameMenus.Cream);
            var l = GameMenus.Label(board, "", .43f, new Vector2(-.40f, .055f), GameMenus.Cream, .64f, TextAlignmentOptions.TopLeft);
            l.rectTransform.pivot = new Vector2(.5f, 1);
            l.lineSpacing = 16;
            var r = GameMenus.Label(board, "", .41f, new Vector2(.37f, .40f), GameMenus.Cream, .66f, TextAlignmentOptions.TopLeft);
            r.rectTransform.pivot = new Vector2(.5f, 1);
            r.lineSpacing = 8;
            float next = 0;
            string R(string first, string value) => "<color=#E4D6B6>" + first + "</color>  <color=#FFFFFF>" + value + "</color>\n";
            string Pc(float v) => "+" + Mathf.RoundToInt(v) + "%";
            GameMenus.Add(new Interactable { transform = board, radius = .01f, tick = deltaTime =>
            {
                if (Time.time < next && deltaTime < .1f && deltaTime != .01f)
                    return;
                next = Time.time + .5f;
                big.text = "LEVEL " + settings.level + "\n<size=55%><color=#FFD36B>" + PlayerLevel.Title(settings.level);
                float progress = Mathf.Clamp01(settings.xp / (float)PlayerLevel.Need(settings.level));
                fill.localScale = new Vector3(Mathf.Max(.002f, .60f * progress), .030f, 1);
                fill.localPosition = new Vector3(-.30f * (1 - progress), 0, -.003f);
                label.text = settings.xp + " / " + PlayerLevel.Need(settings.level) + " XP";
                l.text = "<color=#FFD36B>WHAT YOU BRING TO A RUN</color>\n" + R("Health", Mathf.RoundToInt(RunInventory.MaxHp).ToString())
                    + R("Hit damage",
                    Pc(5 * RunInventory.UpgradeLevel(UpgradeKind.Arms) + 100 * PlayerLevel.DamageBonus + PlayerArmor.Stat(ArmorStat.Melee)))
                    + R("Special damage",
                    Pc(5 * RunInventory.UpgradeLevel(UpgradeKind.Arms) + 100 * PlayerLevel.DamageBonus + PlayerArmor.Stat(ArmorStat.Power)))
                    + R("Protection", Mathf.RoundToInt(PlayerArmor.Stat(ArmorStat.Armor)) + "%")
                    + R("Bananas",
                    Pc(10 * RunInventory.UpgradeLevel(UpgradeKind.Luck) + PlayerArmor.Stat(ArmorStat.Banana) + 100 * Relic.Bananas))
                    + R("Critical hits", Pc(PlayerArmor.Stat(ArmorStat.Crit) + 5));
                r.text = "<color=#FFD36B>YOUR STORY SO FAR</color>\n" + R("Runs", settings.runs + "") + R("Wins", settings.wins + "")
                    + R("Best floor", settings.bestFloor + "") + (settings.bestTime > 0 ? R("Fastest win", Helpers.Time(settings.bestTime))
                    : "") + R("Enemies beaten", settings.kills + "") + R("Bosses beaten", settings.bossKills + "")
                    + R("Best combo", settings.bestCombo + "") + R("Parries", settings.parries + "")
                    + R("Thieves caught", settings.thieves + "") + R("Bananas found", settings.bananasTotal + "")
                    + R("Relics", settings.relics.Count + " of " + Relic.All.Length)
                    + R("Kinds of armor", settings.seenGear.Count + " of " + ArmorType.All.Length)
                    + R("Friends", settings.friends.list.Count + "") + R("Time played", Helpers.Time(settings.playTime));
            } });
        }

        // ---------- the armoury
        static int slot, page, pick;
        const int PerPage = 6;
        // ---------- the regulars
        static readonly (string name, Vector3 at, float yaw, int fur, int hat, int set, int parts, string[] say)[] folk =
        {
            ("Old Rafi", new Vector3(-8.7f, 0, 5.0f), 75, 4, 0, 1, 7,
            new[] { "Each portal is a different world.", "Beat a boss and a new portal wakes up.",
            "The Frozen Palace waits at the very end." }),
            ("Tango", new Vector3(6.7f, 0, 11.4f), 150, 6, 0, 3, 7,
            new[] { "Three pieces of one set give you a bonus!", "Elites carry the good armor.",
            "This? Forged in lava. Itches a little." }),
            ("Zuzu", new Vector3(5.6f, 0, -7.4f), 150, 7, 5, -1, 0,
            new[] { "Eleven relics. I found... none.", "Cracked walls hide secret rooms. Bonk them!",
            "Banana Thieves run fast. Throw something!" }),
            ("Bibi", new Vector3(-6.35f, 0, 9.6f), 120, 8, 0, 4, 5,
            new[] { "Raise both hands and smash the floor!", "Hit them when they glint. That's a parry.",
            "Grab a pot and throw it. Very healthy." })
        };
    }
}
