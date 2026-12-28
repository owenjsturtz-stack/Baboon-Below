using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>The place between runs: upgrades, weapons, looks, friends and practice.</summary>
    public static partial class Camp
    {
        static Transform root, prize; static Npc model; static Enemy dummy; static readonly bool[] did = new bool[5]; static float moved, beganAt, dps, dpsT, dpsShown; static Vector3 lastP; static TextMeshPro dpsText, how; static string friendKey = ""; static Transform friends; static bool startAsked;
        public static readonly Vector3 Spawn = new Vector3(0, 0, -4.2f), DummyAt = new Vector3(3.0f, 0, .35f);
        static void Furnish() { startAsked = false; shows = null; showKey = ""; friendKey = "?"; SocialUi.Reset(); Gate(); Machine(); Uncle(); Upgrades(); Friends(); Style(); Records(); Learn(); Portals(); Armoury(); HeroBoard(); Folk(); Title(); Displays(); OwnerRoom.Furnish(root); ModHall.Furnish(root); }
        static bool built; static int turn;
        /// <summary>Builds the castle behind the loading sign. Show then only has to open the doors.</summary>
        public static System.Collections.IEnumerator Build() { int my = ++turn; built = false; yield return World.CampSteps(); if (my != turn) yield break; root = World.CampRoot; Furnish(); yield return null; if (my != turn) yield break; Sounds(); Tower(); built = true; yield return null; }
        public static void Show()
        {
            if (!built) { root = World.BuildCamp(); Furnish(); Sounds(); Tower(); } built = false; Physics.SyncTransforms(); Rig.I.Teleport(Spawn + (Net.me > 0 ? U.OnCircle(Net.me * 1.7f, .9f) : Vector3.zero), 0); MakeDummy(); lastP = Rig.I.head; moved = 0; shownAt = Time.time; Run.stat = new RunStat();
        }
        /// <summary>Builds the whole castle without starting the game, so Unity can show it while you are editing.</summary>
        public static Transform Preview()
        {
            UI.btns.Clear(); UI.things.Clear(); Npc.Clear(); root = World.BuildCamp(); Furnish(); FriendsTick(); MachineTick(0); string s = ""; for (int i = 0; i < 5; i++) s += "<color=#FFD36B>" + (i + 1) + ".</color>  <color=#FFF0CC>" + Step(i) + "</color>\n"; how.text = s; dpsText.text = "PRACTICE"; foreach (var b in UI.btns.ToArray()) b.Tick(.01f); foreach (var q in UI.things.ToArray()) q.tick?.Invoke(.01f);
            var dm = U.Go("dummy", root, Res.Mesh("dummy"), Res.Char("Props")).transform; dm.localPosition = DummyAt; dm.localRotation = Quaternion.Euler(0, 214, 0); Npc.Add(root, new Vector3(.55f, 0, -1.6f), 170, 0, 0, "You"); Npc.Rest(); foreach (var k in new[] { "Props", "Items", "Gear", "Hall", "Machine", "Owner" }) Look.Probe(new Vector3(0, 1, 2), Res.Char(k)); var r = root; Hide(); UI.btns.Clear(); UI.things.Clear(); return r;
        }
        public static void Arrive() { Rig.I.Teleport(Spawn + U.OnCircle(Net.me * 1.7f, .9f), 0); MakeDummy(); }
        public static void Hide() { turn++; OwnerRoom.Gone(); ModHall.Gone(); built = false; root = null; dummy = null; model = null; friends = null; prize = null; dpsText = how = null; shows = null; kingBanana = null; SocialUi.model = null; screen = marker = null; steps.Clear(); for (int i = 0; i < 3; i++) { swirl[i] = null; portalT[i] = null; } }
        static void MakeDummy() { if (dummy != null && !dummy.dead) return; var b = new Buf(); b.I(-5).B((int)EK.Dummy).V(DummyAt).S(214).B(0).F(100000).F(0).F(1).F(Net.Clock).B((int)ES.Idle); Enemy.ReadSpawn(b); dummy = Enemy.Get(-5); }
        static Btn Big(Transform b, Vector2 at, float w, float h, string s, Color c, Action a, float size = .3f) => new Btn(b, new Vector3(at.x, at.y, -.014f), w, h, s, c, a, size);

        // ---------- the way in
        static void Gate()
        {
            var b = UI.Board(root, new Vector3(-2.15f, .80f, 9.1f), 152, 1.0f, .82f, "THE DUNGEON", 8); bool kept = Save.D.run.on && !Net.Online; if (kept) { var c = Big(b, new Vector2(-.19f, .17f), .37f, .16f, "CONTINUE\n<size=65%>Floor " + (Save.D.run.floor + 1), UI.Green, () => { if (startAsked) return; startAsked = true; Run.Resume(); }, .44f); c.can = () => !Net.Online; } var go = Big(b, new Vector2(kept ? .20f : 0, .17f), kept ? .34f : .74f, .16f, "", kept ? UI.Gold : UI.Green, () => Go(false), kept ? .40f : .56f); go.can = () => Net.IsHost; go.text = () => !Net.IsHost ? "THE HOST STARTS" : kept ? "NEW RUN" : "START A RUN"; var d = Big(b, new Vector2(0, .03f), .74f, .10f, "", UI.Blue, () => Go(true), .32f); var ez = Big(b, new Vector2(0, -.08f), .74f, .085f, "", UI.Wood, () => { Save.D.easy = !Save.D.easy; Save.Dirty(); }, .30f); ez.text = () => Save.D.easy ? "EASY  (you take half damage)" : "NORMAL  (press for easy)"; d.can = () => Net.IsHost; d.text = () => "DAILY RUN" + (Save.D.dailyBest > 0 ? "  (best floor " + Save.D.dailyBest + ")" : "  same dungeon for everyone today");
            var t = UI.Label(b, "", .29f, new Vector2(0, Save.D.maxCurse > 0 ? -.30f : -.22f), UI.Cream, .9f); UI.Add(new Thing { t = b, r = .01f, tick = dt => { int c = Save.D.curse; t.text = Save.D.maxCurse <= 0 ? "Beat the Mandrill King to unlock curses" : c == 0 ? "No curse" : "<color=#E58BFF>" + Curse.Text[c] + "</color>\n<size=85%>+" + 25 * c + "% golden bananas" + (c > 1 ? ", all lower curses too" : ""); } }); if (Save.D.maxCurse > 0) { var m = Big(b, new Vector2(-.36f, -.185f), .09f, .075f, "-", UI.Purple, () => { Save.D.curse = Mathf.Max(0, Save.D.curse - 1); Save.Dirty(); }, .5f); var p = Big(b, new Vector2(.36f, -.185f), .09f, .075f, "+", UI.Purple, () => { Save.D.curse = Mathf.Min(Save.D.maxCurse, Save.D.curse + 1); Save.Dirty(); }, .5f); var l = UI.Label(b, "", .38f, new Vector2(0, -.185f), new Color(.9f, .6f, 1)); UI.Add(new Thing { t = b, r = .01f, tick = dt => l.text = "CURSE " + Save.D.curse + " / " + Save.D.maxCurse }); }
        }
        static void Go(bool daily) { if (startAsked || !Net.IsHost) return; startAsked = true; Run.Begin(daily); }

        // ---------- weapons
        static void Uncle()
        {
            var at = new Vector3(9.6f, 0, 6.35f); Npc.Add(root, at + new Vector3(.72f, .46f, 0), 270, 1, 1, "Uncle Bo"); var b = UI.Board(root, new Vector3(7.7f, .80f, 3.3f), 300, 1.42f, .82f, "UNCLE BO'S WEAPONS", 8); int sel = Mathf.Clamp(Save.D.startWeapon, 0, WeaponDef.All.Length - 1); var view = new GameObject("view").transform; view.SetParent(root, false); view.localPosition = b.localPosition + new Vector3(-.1f, .75f, 0); var g = U.Go("weapon", view, Res.Mesh("w_club"), Res.Char("Items")).transform;
            UI.Label(b, "Weapons you own can appear in the dungeon", .30f, new Vector2(0, .285f), UI.Cream); for (int i = 0; i < WeaponDef.All.Length; i++) { int k = i, x = i % 4, y = i / 4; var bt = Big(b, new Vector2(-.590f + x * .205f, .195f - y * .118f), .198f, .108f, "", UI.Grey, () => sel = k, .19f); bt.text = () => { bool own = Save.D.weapons.Contains(k) || WeaponDef.All[k].free; bt.Color_(sel == k ? UI.Gold : own ? UI.Green : UI.Grey); return WeaponDef.All[k].name + (own ? Save.D.startWeapon == k ? "\n<size=80%>START WEAPON" : "" : "\n<size=80%>" + WeaponDef.All[k].price + " golden"); }; }
            var inf = UI.Label(b, "", .34f, new Vector2(.42f, .22f), Color.white, .50f, TextAlignmentOptions.Top); inf.rectTransform.pivot = new Vector2(.5f, 1); var act = Big(b, new Vector2(.42f, -.26f), .46f, .12f, "", UI.Green, () => { var d = WeaponDef.All[sel]; bool own = Save.D.weapons.Contains(sel) || d.free; if (own) { Save.D.startWeapon = sel; Me.wpn[1] = new Wpn((WK)sel); Arms.I.Reset(); Snd.Ui("grab"); } else if (Save.D.golden >= d.price) { Save.D.golden -= d.price; Save.D.weapons.Add(sel); Save.D.startWeapon = sel; Me.wpn[1] = new Wpn((WK)sel); Arms.I.Reset(); Snd.Ui("buy"); Snd.Ui("upgrade"); UI.Toast(d.name.ToUpper(), "Unlocked!", 2.5f, d.col); Feat.Check(); } Save.Dirty(); }, .32f); act.can = () => { var d = WeaponDef.All[sel]; return Save.D.weapons.Contains(sel) || d.free || Save.D.golden >= d.price; }; act.text = () => { var d = WeaponDef.All[sel]; bool own = Save.D.weapons.Contains(sel) || d.free; return own ? Save.D.startWeapon == sel ? "READY!" : "START WITH THIS" : "UNLOCK  " + d.price + " GOLDEN"; };
            var gold = UI.Label(b, "", .34f, new Vector2(.42f, -.355f), new Color(1, .75f, .25f)); UI.Add(new Thing { t = b, r = .01f, tick = dt => { var d = WeaponDef.All[sel]; string s = "<size=135%><color=#" + ColorUtility.ToHtmlStringRGB(d.col) + ">" + d.name.ToUpper() + "</color></size>\n" + d.dmg + " damage\n\n<color=#FFD36B>" + d.special + "</color>\n" + d.what; if (inf.text != s) inf.text = s; string q = "You have " + Save.D.golden + " golden"; if (gold.text != q) gold.text = q; g.gameObject.SetActive(d.mesh != null); if (d.mesh != null) { g.GetComponent<MeshFilter>().sharedMesh = Res.Mesh(d.mesh); g.GetComponent<MeshRenderer>().sharedMaterial = d.Mat; var rot = Quaternion.Euler(0, Time.time * 45, 0) * Quaternion.Euler(d.k == WK.Shield ? 90 : -30, 0, 0); g.rotation = rot; g.position = view.position - rot * Vector3.forward * d.tip * .5f; } } });
        }

        // ---------- permanent upgrades
        static void Upgrades()
        {
            var b = UI.Board(root, new Vector3(7.9f, .84f, .2f), 270, 1.34f, .92f, "UPGRADES THAT STAY FOREVER", 8); for (int i = 0; i < (int)Upg.Count; i++)
            {
                int k = i; var d = UpgDef.All[i]; float y = .275f - i * .086f; var ic = World.Icon(b, d.icon, new Color(1, .8f, .4f), .07f); ic.transform.localPosition = new Vector3(-.60f, y, -.006f); ic.transform.localRotation = Quaternion.identity; var n = UI.Label(b, "<color=#FFD36B>" + d.name + "</color>   <size=82%>" + d.what, .365f, new Vector2(-.545f, y), UI.Cream, 0, TextAlignmentOptions.Left); n.rectTransform.pivot = new Vector2(0, .5f); var lv = UI.Label(b, "", .36f, new Vector2(.350f, y), new Color(.7f, 1, .6f)); var bt = Big(b, new Vector2(.535f, y), .22f, .072f, "", UI.Green, () => { int l = Save.D.up[k]; int c = d.Price(l); if (l >= d.max || Save.D.golden < c) return; Save.D.golden -= c; Save.D.up[k]++; Save.Dirty(); Snd.Ui("upgrade"); Fx.Burst(Fx.T.Glow, b.position, 20, 1.6f, .1f, .6f, new Color(1, .8f, .3f)); var me = Player.Me; me.maxHp = Me.MaxHp; me.hp = me.maxHp; }, .30f); bt.can = () => Save.D.up[k] < d.max && Save.D.golden >= d.Price(Save.D.up[k]); bt.text = () => { lv.text = Save.D.up[k] + "/" + d.max; return Save.D.up[k] >= d.max ? "MAX" : d.Price(Save.D.up[k]) + " golden"; };
            }
            var g = UI.Label(b, "", .36f, new Vector2(0, -.415f), new Color(1, .75f, .25f)); UI.Add(new Thing { t = b, r = .01f, tick = dt => { string q = "You have " + Save.D.golden + " golden bananas"; if (g.text != q) g.text = q; } });
        }

        // ---------- playing together
        static void Friends()
        {
            friends = UI.Board(root, new Vector3(-7.3f, .82f, -2.95f), 128, 1.30f, .84f, "PLAY WITH FRIENDS", 8); SocialUi.model = Npc.Add(root, new Vector3(-6.45f, 0, -1.95f), 152, 0, 0, "Friend"); SocialUi.model.Show(false);
        }
        static float friendAt; static void FriendsTick() { if (!friends || Time.unscaledTime < friendAt && friendKey != "?") return; friendAt = Time.unscaledTime + .1f; string key = SocialUi.Key(); if (key == friendKey) return; friendKey = key; SocialUi.Draw(friends); SocialUi.model?.Show(SocialUi.Viewing); }

        // ---------- fur and hats
        static void Style()
        {
            var at = new Vector3(9.4f, .06f, -4.6f); var b = UI.Board(root, new Vector3(7.6f, .80f, -3.1f), 236, 1.16f, .74f, "LOOK GOOD", 8); model = Npc.Add(root, at, 270, Save.D.fur, Save.D.hat, "You").Set(Save.D.fur, Save.D.hat, Save.D.worn); UI.Label(b, "FUR", .34f, new Vector2(-.50f, .208f), UI.Cream); for (int i = 0; i < Cosmetics.Furs.Length; i++) { int k = i; var c = i == 0 ? U.Hex("7C7A45") : Cosmetics.Furs[i].c; Big(b, new Vector2(-.485f + i % 5 * .205f + .04f, .135f - i / 5 * .092f), .19f, .080f, Cosmetics.Furs[i].name, c * .82f, () => { Save.D.fur = k; Dress(); }, .24f); }
            var mine = Big(b, new Vector2(.375f, .224f), .34f, .062f, "", UI.Grey, () => Staff.Badge(!Save.D.badge), .22f); mine.text = () => { mine.Color_(Save.D.badge ? UI.Green : UI.Grey); return Save.D.badge ? "MY BADGE  ON" : "MY BADGE  OFF"; }; mine.t.gameObject.SetActive(false); UI.Add(new Thing { t = b, r = .01f, tick = dt => { bool can = Owner.Is || Staff.Mine >= 0; if (mine.t.gameObject.activeSelf != can) mine.t.gameObject.SetActive(can); if (model != null) Badge.Mirror(model.Body); } });
            UI.Label(b, "HATS", .34f, new Vector2(-.49f, -.045f), UI.Cream); for (int i = 0; i < Cosmetics.Hats.Length; i++) { int k = i; var h = Cosmetics.Hats[i]; var bt = Big(b, new Vector2(-.40f + i % 4 * .267f, -.125f - i / 4 * .10f), .252f, .088f, "", UI.Grey, () => { if (!Save.D.hats.Contains(k)) { if (Save.D.golden < h.price) { Snd.Ui("deny"); return; } Save.D.golden -= h.price; Save.D.hats.Add(k); Snd.Ui("buy"); } Save.D.hat = k; Dress(); }, .24f); bt.can = () => Save.D.hats.Contains(k) || Save.D.golden >= h.price; bt.text = () => { bt.Color_(Save.D.hat == k ? UI.Gold : Save.D.hats.Contains(k) ? UI.Green : UI.Grey); return h.name + (Save.D.hats.Contains(k) ? "" : "\n<size=80%>" + h.price + " golden"); }; }
        }
        static void Dress() { Save.Dirty(); model?.Set(Save.D.fur, Save.D.hat, Save.D.worn); var me = Player.Me; me.SetInfo(Save.D.name, Save.D.fur, Save.D.hat); me.SendInfo(); Snd.Ui("ooh", .5f); }

        // ---------- records and goals
        static void Records()
        {
            var b = UI.Board(root, new Vector3(-3.35f, .98f, -8.5f), 24, 1.86f, 1.12f, "FEATS", 8); var s = Save.D; int page = 0, last = (Feat.All.Length - 1) / 24, shown = -1; var col = new TextMeshPro[2]; for (int k = 0; k < 2; k++) { var l = UI.Label(b, "", .425f, new Vector2(k == 0 ? -.455f : .465f, .425f), UI.Cream, .90f, TextAlignmentOptions.TopLeft); l.rectTransform.pivot = new Vector2(.5f, 1); l.lineSpacing = 36; l.textWrappingMode = TextWrappingModes.NoWrap; col[k] = l; }
            string A(int from, int to) { string q = ""; for (int i = from; i < to && i < Feat.All.Length; i++) { var f = Feat.All[i]; bool d = s.feats.Contains(i); q += (d ? "<color=#8BE36B>" : "<color=#A79C8C>") + f.name + "</color>  <size=78%>" + f.what + (d ? "" : "  <color=#FFC23A>+" + f.pay + "</color>") + "</size>\n"; } return q; } var a0 = Big(b, new Vector2(-.20f, -.455f), .14f, .085f, "<", UI.Wood, () => page--, .42f); a0.can = () => page > 0; var a1 = Big(b, new Vector2(.20f, -.455f), .14f, .085f, ">", UI.Wood, () => page++, .42f); a1.can = () => page < last; var pg = UI.Label(b, "", .30f, new Vector2(0, -.455f), UI.Cream); var done = UI.Label(b, "", .32f, new Vector2(-.60f, -.455f), new Color(.7f, 1, .6f));
            UI.Add(new Thing { t = b, r = .01f, tick = dt => { int key = page * 1000 + s.feats.Count; if (key == shown) return; shown = key; for (int k = 0; k < 2; k++) col[k].text = A(page * 24 + k * 12, page * 24 + k * 12 + 12); pg.text = page + 1 + " / " + (last + 1); done.text = s.feats.Count + " of " + Feat.All.Length + " done"; } });
        }

        // ---------- learning to play
        static readonly string[] step = { "Swing your arms: push the ground behind you to run", "Push off the floor hard with both hands to hop", "Hold grip to draw your club and bonk the dummy", "Lift both hands high and smash the floor", "Hit the dummy to charge up, then pull the trigger" };
        static readonly string[] stepPc = { "Walk around with W A S D and look with the mouse", "Hold G at the ivy on a wall and look down to climb", "Left click to bonk the dummy with your club", "Press C to smash the floor", "Hit the dummy to charge up, then press E" }; static string Step(int i) => Inp.mode == Inp.Mode.Desktop ? stepPc[i] : step[i];
        static void Learn() { var b = UI.Board(root, new Vector3(2.45f, .80f, -2.2f), 218, 1.12f, .66f, "BABOON SCHOOL", 8); how = UI.Label(b, "", .39f, new Vector2(0, -.045f), UI.Cream, 1.04f, TextAlignmentOptions.Left); how.lineSpacing = 16; for (int i = 0; i < 5; i++) did[i] = Save.D.tutorial; var h = UI.Text(root, "DAMAGE", .9f, new Color(1, .8f, .4f)); h.transform.localPosition = DummyAt + Vector3.up * 1.95f; h.transform.localRotation = Quaternion.Euler(0, 34, 0); dpsText = h; }
        static void Teach(float dt)
        {
            var r = Rig.I; var v = (r.head - lastP).Flat(); lastP = r.head; if (v.magnitude < 1 && r.anchored) moved += v.magnitude; if (moved > 5) did[0] = true; if (!r.grounded && r.airTime > .30f || r.hands[0].climb || r.hands[1].climb) did[1] = true; if (dummy != null && Run.stat.dealt > 0) did[2] = true; if (Run.stat.slams > 0) did[3] = true; if (Run.stat.specials > 0) did[4] = true; int n = 0; string s = ""; for (int i = 0; i < 5; i++) { if (did[i]) n++; s += (did[i] ? "<color=#8BE36B>DONE</color>  <color=#8F8778>" : "<color=#FFD36B>" + (i + 1) + ".</color>  <color=#FFF0CC>") + Step(i) + "</color>\n"; } if (Save.D.tutorial) s = UI.Help; if (how && how.text != s) { how.text = s; how.fontSize = Save.D.tutorial ? .262f : .39f; } if (n == 5 && !Save.D.tutorial) { Save.D.tutorial = true; Save.D.golden += 3; Save.Dirty(); Snd.Jingle("j_clear"); UI.Toast("SCHOOL'S OUT!", "+3 golden bananas. The temple is waiting", 4, new Color(1, .85f, .3f)); }
            dpsT += dt; if (Run.stat.dealt > dps) { dps = Run.stat.dealt; if (dpsT > 3) { beganAt = Time.time; dpsShown = dps; } dpsT = 0; } if (dpsText) { string q = dpsT < 4 && dps > dpsShown ? Mathf.RoundToInt((dps - dpsShown) / Mathf.Max(1, Time.time - beganAt)) + " per second" : "PRACTICE"; if (dpsText.text != q) dpsText.text = q; } if (Run.stat.dealt < dps) { dps = dpsShown = Run.stat.dealt; }
        }
        static void Tower()
        {
            int today = DateTime.Now.Year * 1000 + DateTime.Now.DayOfYear; var at = new Vector3(-10.75f, 3.95f, -8.75f); if (Save.D.climbDay == today) return; prize = U.Go("prize", root, Res.Mesh("i_golden"), Res.Char("Items")).transform; prize.localScale = Vector3.one * 2; prize.position = at; UI.Add(new Thing { t = prize, r = .35f, touch = true, col = new Color(1, .8f, .3f), title = () => "Golden Banana", info = () => "One every day for the best climber", use = h => { if (Save.D.climbDay == today) return; Save.D.climbDay = today; Save.D.golden += 2; Save.Dirty(); Snd.Ui("golden"); Snd.Jingle("j_clear"); UI.Toast("TOP OF THE TOWER!", "+2 golden bananas. Come back tomorrow", 3.5f, new Color(1, .85f, .3f)); Fx.Burst(Fx.T.Star, prize.position, 20, 2, .3f, .8f, new Color(1, .85f, .3f)); prize.gameObject.SetActive(false); }, tick = dt => { prize.rotation = Quaternion.Euler(15, Time.time * 60, 0); if (U.P(dt * 5)) Fx.Emit(Fx.T.Star, prize.position + UnityEngine.Random.insideUnitSphere * .3f, Vector3.up * .3f, .15f, .6f, new Color(1, .85f, .3f)); } });
        }

        public static void Tick(float dt)
        {
            if (!root) return; FriendsTick(); MachineTick(dt); Teach(dt); LobbyTick(dt); OwnerRoom.Tick(dt); ModHall.Tick(dt); if (!root || Run.phase != Phase.Camp) return; if (U.P(dt * 7)) { var p = Rig.I.head + U.OnCircle(U.R(0, 6.3f), U.R(2, 9)); Fx.Emit(Fx.T.Glow, p.WithY(U.R(.3f, 2.4f)), UnityEngine.Random.insideUnitSphere * .25f, .05f, 2.6f, new Color(1, .9f, .35f)); } if (U.P(dt * 9)) Fx.Emit(Fx.T.Spark, new Vector3(U.P(.5f) ? 3.3f : -3.3f, 1f, 5f) + UnityEngine.Random.insideUnitSphere * .3f, Vector3.up * U.R(1.5f, 3) + UnityEngine.Random.insideUnitSphere * .4f, .035f, 1.1f, new Color(1, .6f, .2f)); if (Time.time > bounce) { var f = Rig.I.Feet; var s = new Vector3(-7.3f, 0, -8.9f); if ((f - s).Flat().magnitude < .75f && f.y < 1.15f && f.y > .2f && Rig.I.vel.y <= .5f) { bounce = Time.time + .35f; Rig.I.Launch(Vector3.ClampMagnitude(Rig.I.vel.Flat() * 1.25f, 4) + Vector3.up * 8.6f); Snd.Play("bounce", s, .9f); } }
            // walking into the gate starts a run too
            var h = Rig.I.head; if (Net.IsHost && Mathf.Abs(h.x) < 1.4f && h.z > 12.7f && h.y < 3 && !startAsked && Run.phase == Phase.Camp) { startAsked = true; Run.Begin(false); }
        }
        static float bounce;
    }
}
