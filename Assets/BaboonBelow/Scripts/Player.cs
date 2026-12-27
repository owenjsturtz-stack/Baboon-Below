using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>A weapon model shown in a hand.</summary>
    public sealed class WeaponView
    {
        public readonly Transform t; MeshFilter mf; readonly MeshRenderer mr; int pack = -2; float show; public Wpn w; readonly Transform root;
        public WeaponView(Transform parent) { root = parent; var g = U.Go("weapon", parent, Shapes.Cube, Res.Char("Items")); t = g.transform; mf = g.GetComponent<MeshFilter>(); mr = g.GetComponent<MeshRenderer>(); g.SetActive(false); }
        public void Set(int p) { if (p == pack) return; pack = p; w = Wpn.Unpack(p); if (w.D.mesh != null) { mf.sharedMesh = Res.Mesh(w.D.mesh); mr.sharedMaterial = w.D.Mat; } show = 0; }
        public static Quaternion Aim(Quaternion hand, WK k, float side) => k == WK.Shield ? hand * Quaternion.FromToRotation(Vector3.up, Vector3.right * side) : hand * Quaternion.Euler(-Save.D.weaponPitch, 0, 0);
        public static Vector3 At(Vector3 hand, Quaternion rot, WK k, float side) => k == WK.Shield ? hand + rot * new Vector3(side * .06f, 0, .02f) : hand + rot * new Vector3(0, .005f, .0f);
        public void Pose(Vector3 hand, Quaternion rot, float side, bool drawn, float size, float dt)
        {
            show = Mathf.MoveTowards(show, drawn && w.D.mesh != null ? 1 : 0, dt * 9); bool on = show > .01f; if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on); if (!on) return;
            t.SetPositionAndRotation(At(hand, rot, w.k, side), Aim(rot, w.k, side)); t.localScale = Vector3.one * (Mathf.Max(.02f, U.OutBack(show)) * size);
        }
    }

    public sealed class Player
    {
        public static readonly List<Player> All = new List<Player>(); public static Player Me;
        public static Player Get(int id) { foreach (var p in All) if (p.id == id) return p; return null; }
        public int id, fur, hat, level = 1; public string name, uid = ""; public readonly int[] worn = new int[4]; public bool local, down; public float hp = 100, maxHp = 100, invul, iceReady, novaReady, downAt, reviveT, lastSeen, hurtAt = -9, regenAt; public Baboon body;
        public Vector3 head, vel; public Quaternion headRot = Quaternion.identity; public readonly Vector3[] hand = new Vector3[2]; public readonly Quaternion[] handRot = { Quaternion.identity, Quaternion.identity }; public readonly int[] pack = { 0, 1 }; public readonly bool[] drawn = new bool[2]; readonly float[] grip = new float[2], trig = new float[2];
        Vector3 tHead; Quaternion tHeadRot = Quaternion.identity; readonly Vector3[] tHand = new Vector3[2]; readonly Quaternion[] tRot = { Quaternion.identity, Quaternion.identity }; readonly WeaponView[] view = new WeaponView[2]; TMPro.TextMeshPro tag; Transform root; float sendAt; bool got; public Transform shadow;
        public Vector3 Chest => head + Vector3.down * .24f; public Vector3 Feet => local ? Rig.I.Feet : head + Vector3.down * .64f; public bool Alive => !down;

        public static Player Add(int id, bool local)
        {
            var p = new Player { id = id, local = local }; p.root = new GameObject("Player " + id).transform; p.root.SetParent(Main.I.transform, false); p.body = new Baboon(p.root, local); p.name = "Baboon"; All.Add(p); if (local) Me = p;
            for (int i = 0; i < 2; i++) p.view[i] = new WeaponView(p.root); p.shadow = U.Go("shadow", p.root, Shapes.Disc, Blob).transform;
            if (!local) { p.tag = UI.Text(p.root, "", 1.1f, Color.white); p.body.Show(false); } p.maxHp = p.hp = 100; return p;
        }
        static Material blob; public static Material Blob { get { if (!blob) { blob = new Material(Res.Fx("fx_blob", false)); blob.SetColor(P.Color, new Color(0, 0, 0, .62f)); } return blob; } }
        public static void Remove(int id) { var p = Get(id); if (p == null) return; All.Remove(p); p.body.Destroy(); Object.Destroy(p.root.gameObject); if (Me == p) Me = null; }
        public void SetInfo(string n, int fur, int hat) { name = string.IsNullOrEmpty(n) ? "Baboon " + (id + 1) : n; this.fur = Mathf.Clamp(fur, 0, Cosmetics.Furs.Length - 1); this.hat = hat; Dress(); if (tag) tag.text = name; }
        /// <summary>Shows fur, hat and armor on the body.</summary>
        public void Dress() { if (local) { for (int i = 0; i < 4; i++) worn[i] = Save.D.worn[i]; level = Save.D.level; uid = Save.D.uid; } var f = Cosmetics.Furs[fur]; body.Look(f.c, f.tint, worn[0] != 0 ? 0 : hat); body.Wear(worn); }
        /// <summary>Name, looks, armor and level in one go, for the others.</summary>
        public static Buf WriteLook(Buf b, string name, int fur, int hat, int level, string uid, int[] worn) { b.T(name).B(fur).B(hat).B(Mathf.Min(255, level)).T(uid); for (int i = 0; i < 4; i++) b.I(worn[i]); return b; }
        public Buf WriteLook(Buf b) => WriteLook(b, name, fur, hat, level, uid, worn);
        public static void SkipLook(Buf b) { b.T(); b.B(); b.B(); b.B(); b.T(); for (int i = 0; i < 4; i++) b.I(); }
        public void ReadLook(Buf b) { string n = b.T(); int f = b.B(), h = b.B(); level = Mathf.Max(1, b.B()); uid = b.T(); for (int i = 0; i < 4; i++) worn[i] = b.I(); SetInfo(n, f, h); }
        public void SendInfo() { if (local) Dress(); Net.Others(WriteLook(Net.Begin(Ev.Info).B(id))); }

        // ---------- each frame
        public void Tick(float dt)
        {
            if (local)
            {
                var r = Rig.I; head = r.head; headRot = r.headRot; vel = r.vel; for (int i = 0; i < 2; i++) { hand[i] = r.hands[i].pos; handRot[i] = r.hands[i].rot; grip[i] = r.hands[i].gripV; trig[i] = r.hands[i].trigV; pack[i] = BB.Me.wpn[i].Pack; drawn[i] = Arms.I.arm[i].Drawn; }
                maxHp = BB.Me.MaxHp; if (hp > maxHp) hp = maxHp; if (Net.Online && Time.unscaledTime > sendAt) { sendAt = Time.unscaledTime + .05f; Net.Others(WritePose(Net.Begin(Ev.Pose)), false); }
            }
            else
            {
                if (!got) return; float k = U.Damp(17, dt); var o = head; if ((tHead - head).sqrMagnitude > 9) k = 1; head = Vector3.Lerp(head, tHead, k); headRot = Quaternion.Slerp(headRot, tHeadRot, k); for (int i = 0; i < 2; i++) { hand[i] = Vector3.Lerp(hand[i], tHand[i], k); handRot[i] = Quaternion.Slerp(handRot[i], tRot[i], k); } if (dt > 0) vel = Vector3.Lerp(vel, (head - o) / dt, .2f);
            }
        }
        public void Late(float dt)
        {
            if (!local && !got) return; bool vis = !(local && Tests.hideMe); body.Show(vis); if (!vis) { foreach (var v in view) if (v.t.gameObject.activeSelf) v.t.gameObject.SetActive(false); shadow.gameObject.SetActive(false); return; } Vector4 F(int i) => new Vector4(Mathf.Max(grip[i], drawn[i] ? 1 : 0) * .9f, Mathf.Max(trig[i], drawn[i] ? .8f : grip[i] * .85f), Mathf.Max(grip[i], drawn[i] ? 1 : 0), 0);
            body.Pose(head, down && !local ? headRot * Quaternion.Euler(0, 0, 60) : headRot, hand[0], handRot[0], hand[1], handRot[1], F(0), F(1), dt); float size = local ? Arms.Size : 1; for (int i = 0; i < 2; i++) { view[i].Set(pack[i]); view[i].Pose(hand[i], handRot[i], i == 0 ? -1 : 1, drawn[i] && !down, size, dt); }
            float gy = World.GroundY(head); float h = head.y - gy; shadow.position = new Vector3(head.x, gy + .03f, head.z) - Flat(headRot) * .06f; float sz = .62f + h * .12f; shadow.localScale = new Vector3(sz, 1, sz); shadow.gameObject.SetActive(h < 5 && gy > -1);
            if (tag) { tag.transform.position = head + Vector3.up * .42f; var d = tag.transform.position - Rig.I.head; if (d.sqrMagnitude > .01f) tag.transform.rotation = Quaternion.LookRotation(d); tag.color = down ? new Color(1, .3f, .25f) : hp < maxHp * .35f ? new Color(1, .7f, .3f) : Color.white; tag.text = down ? name + "\n<size=70%>DOWN! Touch to help" : name + "\n<size=60%><color=#FFD98A>Level " + level + "  " + Hero.Title(level); }
        }
        static Vector3 Flat(Quaternion q) => (q * Vector3.forward).Flat().normalized;
        public Buf WritePose(Buf b)
        {
            b.V(head).Rot(headRot); for (int i = 0; i < 2; i++) b.V(hand[i]).Rot(handRot[i]).B((int)(Mathf.Clamp01(grip[i]) * 255)).B((int)(Mathf.Clamp01(trig[i]) * 255)).I(pack[i]).B(drawn[i]); return b.S((int)hp).S((int)maxHp).B(down);
        }
        public void ReadPose(Buf b)
        {
            tHead = b.V(); tHeadRot = b.Rot(); for (int i = 0; i < 2; i++) { tHand[i] = b.V(); tRot[i] = b.Rot(); grip[i] = b.B() / 255f; trig[i] = b.B() / 255f; pack[i] = b.I(); drawn[i] = b.Bool(); } hp = b.S(); maxHp = b.S(); down = b.Bool(); lastSeen = Time.unscaledTime;
            if (!got) { got = true; head = tHead; headRot = tHeadRot; for (int i = 0; i < 2; i++) { hand[i] = tHand[i]; handRot[i] = tRot[i]; } }
        }

        // ---------- health (only the owner decides about its own health)
        public void Heal(float a, bool show = true) { if (!local || down || a <= 0) return; a *= Curse.Heal; float o = hp; hp = Mathf.Min(maxHp, hp + a); if (show && hp - o >= 1) { Fx.Number(head + Rig.I.Flat * .7f + Vector3.down * .15f, "+" + Mathf.RoundToInt(hp - o), new Color(.5f, 1, .45f), 1); HUD.Pulse(new Color(.3f, 1, .35f), .35f); } }
        /// <summary>True when a drawn shield is between you and the danger.</summary>
        public bool Blocks(Vector3 from, Vector3 at)
        {
            for (int i = 0; i < 2; i++) { var a = Arms.I.arm[i]; if (!a.Drawn || a.W.k != WK.Shield) continue; var n = handRot[i] * Vector3.right * (i == 0 ? -1 : 1); var c = hand[i] + n * .06f; var d = from - c; if (Vector3.Dot(d.normalized, n) < .25f) continue; float t = Vector3.Dot(c - at, n) / Mathf.Max(.01f, Vector3.Dot(from - at, n)); if (t < -.1f || t > 1) continue; if (Vector3.Distance(Vector3.Lerp(at, from, Mathf.Clamp01(t)), c) < .46f) { Blocked(i, c, n); return true; } }
            return false;
        }
        void Blocked(int i, Vector3 c, Vector3 n) { Snd.Play("parry", c, .8f, .85f); Fx.Hit(c + n * .05f, n, new Color(1, .85f, .4f), .7f); Inp.Buzz(i, .9f, .1f); Rig.I.Launch(-n.Flat() * 1.6f + Vector3.up * .6f, true); invul = Time.time + .25f; Arms.I.arm[i].Charge(.12f); }
        public bool Hurt(float dmg, Vector3 from, float push = 2.4f, Enemy src = null, bool pierce = false)
        {
            if (!local || down || Run.phase == Phase.Camp && !Run.sparring || Time.time < invul || Main.cheatGod) return false; if (!pierce && Blocks(from, Chest)) return false;
            int ice = BB.Me.L(Bn.IceArmor); if (ice > 0 && Time.time > iceReady) { iceReady = Time.time + 13 - 2 * ice; invul = Time.time + .6f; Fx.Ball(Chest, .8f, new Color(.4f, .8f, 1), .4f); Snd.Play("ice_hit", head, .8f); HUD.Pulse(new Color(.4f, .8f, 1), .5f); Inp.Buzz(0, .5f, .08f); Inp.Buzz(1, .5f, .08f); return false; }
            dmg *= Curse.Dmg * (1 - .1f * BB.Me.L(Bn.ThickSkull)) * (1 - .01f * Wear.S(Gs.Armor)) * (Save.D.easy ? .5f : 1); dmg = Mathf.Max(1, dmg); hp -= dmg; invul = Time.time + .55f; hurtAt = Time.time; Run.stat.taken += dmg; Snd.Play("hurt", head, .8f); HUD.Hurt(from, dmg / maxHp); Inp.Buzz(0, .8f, .12f); Inp.Buzz(1, .8f, .12f);
            if (push > 0 && !Rig.I.frozen) Rig.I.Launch((head - from).Flat().normalized * push + Vector3.up * push * .35f, true);
            int ht = BB.Me.L(Bn.HotTemper); if (ht > 0) BB.Me.hotUntil = Time.time + 5; int fn = BB.Me.L(Bn.FrostNova); if (fn > 0 && Time.time > novaReady) { novaReady = Time.time + 8; float r = 2.5f + fn * .5f; Fx.Shock(Feet, r, new Color(.5f, .9f, 1)); Snd.Play("ice_hit", head); foreach (var e in Enemy.Near(Feet, r)) e.SendHit(new HitInfo { dmg = 4, chill = 1.2f, dir = (e.pos - Feet).normalized, knock = 1.5f }); }
            int sf = BB.Me.L(Bn.StaticFur); if (sf > 0 && src != null && !src.dead) { Fx.Bolt(Chest, src.Center, new Color(.8f, .7f, 1)); Snd.Play("zap", src.Center); src.SendHit(new HitInfo { dmg = 2 + 10 * sf + 10, dir = (src.pos - head).normalized, knock = 1, stun = .4f }); }
            Arms.I.combo = 0; if (hp <= 0) KnockOut(); return true;
        }
        void KnockOut()
        {
            hp = 0; bool lives = !Curse.OneLife && (BB.Me.livesUsed < BB.Me.L(Bn.NineLives) || BB.Me.secondWind > 0) || Run.sparring;
            if (lives)
            {
                if (!Run.sparring) { if (BB.Me.livesUsed < BB.Me.L(Bn.NineLives)) BB.Me.livesUsed++; else BB.Me.secondWind--; } hp = maxHp * .5f; invul = Time.time + 2.5f; Snd.Play("revive", head); Fx.Shock(Feet, 4, new Color(1, .9f, .4f), .6f, 1.2f); HUD.Pulse(new Color(1, .9f, .4f), 1); UI.Toast("NOT TODAY!", "You got back up", 3, new Color(1, .9f, .4f)); foreach (var e in Enemy.Near(Feet, 4)) e.SendHit(new HitInfo { dmg = 5, stun = 1.5f, dir = (e.pos - Feet).normalized, knock = 5 }); return;
            }
            down = true; downAt = Time.time; Save.D.deaths++; Snd.Play("death", head); Net.All(Net.Begin(Ev.Down).B(id)); if (Net.Online && AnyUp()) UI.Toast("YOU ARE DOWN", "A friend can touch you to help you up", 5, new Color(1, .4f, .3f));
        }
        public static bool AnyUp() { foreach (var p in All) if (!p.down) return true; return false; }
        public void GetUp(float frac) { down = false; reviveT = 0; if (local) { hp = Mathf.Max(hp, maxHp * frac); invul = Time.time + 2; Snd.Play("revive", head); HUD.Pulse(new Color(1, .9f, .4f), .8f); } }
        /// <summary>Hold a hand on a friend who is down to lift them back up.</summary>
        public static void TickRevive(float dt)
        {
            if (Me == null || Me.down) return; foreach (var p in All) { if (p == Me || !p.down) { p.reviveT = 0; continue; } bool touch = false; for (int i = 0; i < 2; i++) if (Vector3.Distance(Me.hand[i], p.Chest) < .55f) { touch = true; Inp.Buzz(i, .25f, .03f); } if (!touch) { p.reviveT = Mathf.Max(0, p.reviveT - dt); continue; } p.reviveT += dt; if (U.P(dt * 12)) Fx.Emit(Fx.T.Glow, p.Chest + Random.insideUnitSphere * .4f, Vector3.up, .12f, .6f, new Color(1, .9f, .4f)); if (p.reviveT > 1.8f) { p.reviveT = 0; Save.D.revives++; Net.All(Net.Begin(Ev.Up).B(p.id).F(.45f)); } }
        }
    }
}
