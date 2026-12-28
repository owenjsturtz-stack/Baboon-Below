using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Everything one hit does. Sent to the host, which owns enemy health.</summary>
    public struct HitInfo
    {
        public float dmg, knock, burn, chill, stun; public Vector3 dir; public bool crit, thrown, slam, back; public int by;
        public void Write(Buf b) { b.F(dmg).S((int)(knock * 100)).S((int)(burn * 100)).S((int)(chill * 100)).S((int)(stun * 100)).V(dir).B((crit ? 1 : 0) | (thrown ? 2 : 0) | (slam ? 4 : 0) | (back ? 8 : 0)); }
        public static HitInfo Read(Buf b) { float d = b.F(); var h = new HitInfo { dmg = d >= 0 && d < 1e6f ? d : 0, knock = b.S() / 100f, burn = b.S() / 100f, chill = b.S() / 100f, stun = b.S() / 100f, dir = b.V() }; int f = b.B(); h.crit = (f & 1) != 0; h.thrown = (f & 2) != 0; h.slam = (f & 4) != 0; h.back = (f & 8) != 0; return h; }
    }

    /// <summary>One hand of the local player: swinging, throwing, specials.</summary>
    public sealed class Arm
    {
        public readonly int i; public readonly Hand h; public Wpn W { get => Me.wpn[i]; set { Me.wpn[i] = value; charge = value.D.Caster ? 1 : 0; lastA = Vector3.zero; } }
        public float charge, specialAt, away, powerUntil, swingT, whirl; public bool thrown; readonly Dictionary<int, float> cd = new Dictionary<int, float>(); Vector3 lastA, lastB; bool swinging, on; float drawnAt;
        public Arm(int i) { this.i = i; h = Rig.I.hands[i]; }
        public bool Fist => W.k == WK.Fist || !Drawn; public bool Drawn => W.k != WK.Fist && (Save.D.toggle ? on : h.grip) && !thrown && !h.climb && !Player.Me.down && whirl <= 0 && !UI.HoldsItem(i);
        public Wpn Active => Drawn ? W : new Wpn(WK.Fist);
        public Quaternion AimRot => WeaponView.Aim(h.rot, Active.k, h.side); public Vector3 Fwd => Drawn ? AimRot * Vector3.forward : h.Fwd;
        public void Charge(float a) { bool was = charge >= 1; charge = Mathf.Min(1, charge + a * Fast * ((W.aff & Aff.Swift) != 0 ? 1.5f : 1)); if (!was && charge >= 1 && !W.D.Caster && W.k != WK.Fist) { Snd.Play("tick", h.pos, .8f, 1.4f); Inp.Buzz(i, .4f, .05f); Fx.Burst(Fx.T.Glow, h.pos, 6, 1, .06f, .4f, W.D.col); } }
        static float Fast => 1 + .35f * Me.L(Bn.Overcharge) + .01f * Wear.S(Gs.Charge);
        bool Behind() { var l = Quaternion.Euler(0, -Rig.I.Yaw, 0) * (h.pos - Rig.I.head); return l.z < -.04f && l.z > -.42f && l.y > -.26f && l.y < .30f && Mathf.Abs(l.x) < .36f; }
        void Points(out Vector3 a, out Vector3 b) { var w = Active; if (w.k == WK.Fist) { a = h.pos; b = h.pos + h.Fwd * .06f; return; } var r = WeaponView.Aim(h.rot, w.k, h.side); var p = WeaponView.At(h.pos, h.rot, w.k, h.side); if (w.k == WK.Shield) { a = p + h.rot * Vector3.down * .12f; b = p + h.rot * Vector3.up * .12f; return; } float s = Arms.Size; a = p + r * Vector3.forward * w.D.from * s; b = p + r * Vector3.forward * w.D.tip * s; }

        public void Tick(float dt)
        {
            // reach over your shoulder: swap with the weapon on your back
            if (!thrown && !h.climb && whirl <= 0 && !Player.Me.down && Run.phase == Phase.Dungeon && !UI.HoldsItem(i) && !(Owner.Hammer && i == 1) && (h.gripDown && Behind() || Inp.swapBack && i == 1)) { var o = W; W = Me.back; Me.back = o; Snd.Play("grab", h.pos, .8f, .8f); Snd.Play("armor", h.pos, .4f, 1.3f); Inp.Buzz(i, .7f, .08f); Fx.Burst(Fx.T.Glow, h.pos, 8, 1, .07f, .4f, W.D.col); UI.Toast(W.k == WK.Fist ? "HANDS FREE" : W.Name.ToUpper(), Me.back.k == WK.Fist ? "" : Me.back.Name + " is on your back", 1.4f, W.Col); drawnAt = Time.time; }
            // tap mode: one squeeze takes the weapon out, the next puts it away, a squeeze in mid swing throws it
            if (Save.D.toggle && h.gripDown && W.k != WK.Fist && !thrown && !h.climb && whirl <= 0 && !Player.Me.down && !UI.HoldsItem(i)) { if (on && h.Speed > 3.2f) Throw(); else on = !on; }
            var w = Active; var d = w.D; if (h.gripDown && W.k != WK.Fist && !thrown && Drawn) { Snd.Play("grab", h.pos, .5f, 1.2f); drawnAt = Time.time; lastA = Vector3.zero; }
            if (W.D.Caster && !thrown) charge = Mathf.Min(1, charge + W.D.regen * dt * Fast * ((W.aff & Aff.Swift) != 0 ? 1.4f : 1)); if (W.k == WK.Fist) charge = Mathf.Min(1, charge + dt * .22f * Fast);
            Points(out var a, out var b); if (lastA == Vector3.zero || (a - lastA).sqrMagnitude > 4) { lastA = a; lastB = b; }
            var tv = (b - lastB) / Mathf.Max(dt, 1e-4f) - Rig.I.vel * .5f; float sp = Mathf.Max(h.Speed, tv.magnitude * .8f); swingT = sp > d.min ? swingT + dt : 0;
            if (sp > 3.4f && !swinging) { swinging = true; Snd.Play(d.knock > 1.4f && Drawn ? "swing_heavy" : "swing", h.pos, Mathf.Clamp01(sp / 9) * (Drawn ? .6f : .3f), Drawn ? 1 : 1.25f); } else if (sp < 2) swinging = false;
            if (Drawn && sp > 3 && w.k != WK.Shield && w.k != WK.Bow && Time.time - trailAt > .012f) { trailAt = Time.time; Fx.Emit(Fx.T.Glow, b, Vector3.zero, .05f + .02f * d.knock, .14f, Color.Lerp(d.col, w.Col, .4f) * .55f); }
            if (Player.Me.down) { lastA = a; lastB = b; return; }
            var l = Dots(w); if (sp > d.min && (!h.touch || Drawn)) Sweep(w, l, b, sp, tv);
            Slap(a, b, sp, d.rad); lastA = a; lastB = b;
            if (h.trigDown && !UI.HoldsItem(i) && !UI.PanelOpen && !Owner.Steps) Special();
            if (!Save.D.toggle && h.gripUp && W.k != WK.Fist && !thrown && !h.climb && Time.time - drawnAt > .12f && h.Speed > 3.2f && !UI.HoldsItem(i)) Throw();
            if (thrown) { away += dt; if (away > 6) Back(); } if (whirl > 0) { whirl -= dt; }
        }
        float trailAt;
        readonly Vector3[] dot = new Vector3[10], lastDot = new Vector3[10]; int dots, dotAt = -9; WK dotOf;
        /// <summary>Where the balls that cover the weapon are now. Every ball draws its own line through the air, so the sides of an axe or a scythe hit too.</summary>
        Vector4[] Dots(Wpn w)
        {
            var l = HitData.Weapons.TryGetValue(w.k, out var t) ? t : HitData.Weapons[WK.Fist]; bool fist = w.k == WK.Fist; var r = fist ? h.rot : WeaponView.Aim(h.rot, w.k, h.side); var p = fist ? h.pos : WeaponView.At(h.pos, h.rot, w.k, h.side); float s = fist ? 1 : Arms.Size;
            bool old = dotAt == Time.frameCount - 1 && dotOf == w.k && lastA != Vector3.zero; dots = l.Length; for (int i = 0; i < dots; i++) { var n = p + r * new Vector3(l[i].x, l[i].y, l[i].z) * s; lastDot[i] = old && (n - dot[i]).sqrMagnitude < 4 ? dot[i] : n; dot[i] = n; } dotAt = Time.frameCount; dotOf = w.k; return l;
        }
        void Sweep(Wpn w, Vector4[] l, Vector3 b, float sp, Vector3 tv)
        {
            var d = w.D; float size = Drawn ? Arms.Size : 1, side = d.wide * size, far = 0; for (int q = 0; q < dots; q++) far = Mathf.Max(far, (dot[q] - lastDot[q]).sqrMagnitude); int steps = Mathf.Clamp((int)(Mathf.Sqrt(far) / .10f) + 1, 1, 9);
            for (int ei = Enemy.All.Count - 1; ei >= 0; ei--)
            {
                if (ei >= Enemy.All.Count) continue; var e = Enemy.All[ei]; if (e.dead || !e.Hittable || cd.TryGetValue(e.id, out var t) && Time.time < t) continue; if ((e.Center - b).sqrMagnitude > (e.Bound + 2.2f) * (e.Bound + 2.2f)) continue;
                Enemy.Part best = null; Vector3 at = default; for (int s = 1; s <= steps && best == null; s++) for (int q = 0; q < dots && best == null; q++) best = e.Touch(Vector3.Lerp(lastDot[q], dot[q], s / (float)steps), l[q].w * size + .02f, out at);
                if (best == null) continue; cd[e.id] = Time.time + d.cd; Arms.I.Strike(this, w, e, best, at, tv.sqrMagnitude > .1f ? tv.normalized : h.Fwd, sp);
            }
            World.HitProps(lastB, b, d.rad * size + (w.k == WK.Fist ? .03f : .02f) + side * .5f, sp, tv.normalized); if (cd.Count > 60) cd.Clear();
        }
        void Slap(Vector3 a, Vector3 b, float sp, float rad)
        {
            for (int k = Proj.All.Count - 1; k >= 0; k--) { var p = Proj.All[k]; if (p.owner >= 0 || p.done || !p.slap) continue; var c = U.SegClosest(a, b, p.pos); float r = rad + p.rad + .10f; if ((c - p.pos).sqrMagnitude > r * r) { c = U.SegClosest(lastB, b, p.pos); if ((c - p.pos).sqrMagnitude > r * r) continue; } if (sp < 1.5f && W.k != WK.Shield) continue; Deflect(p); }
        }
        void Deflect(Proj p)
        {
            var dir = h.vel.sqrMagnitude > .5f ? h.vel.normalized : Rig.I.headRot * Vector3.forward; dir.y = Mathf.Clamp(dir.y, -.1f, .5f); int rs = Me.L(Bn.ReturnToSender); var t = Enemy.Aim(p.pos, dir, 16, rs > 0 ? .3f : .65f); float s = Mathf.Max(9, p.vel.magnitude * 1.5f); var v = (t != null ? (t.Center - p.pos).normalized : dir) * s; Snd.Play("slap", p.pos, 1); Snd.Play("bonk", p.pos, .5f, 1.3f); Fx.Hit(p.pos, dir, new Color(1, .95f, .7f), .8f); Inp.Buzz(i, .9f, .07f); Arms.I.Combo();
            Net.All(Net.Begin(Ev.Turn).I(p.id).V(p.pos).V(v).I(rs > 0 && t != null ? t.id : 0).F((14 + p.dmg * 1.2f) * (1 + rs) * Me.DmgMul(false))); if (Me.Has(Bn.ColdSnap)) { }
        }
        void Throw()
        {
            var v = h.vel; var aim = v.normalized; if (aim.y < -.5f) return; var t = Enemy.Aim(h.pos, aim, 14, .72f); if (t != null) aim = Vector3.Slerp(aim, (t.Center - h.pos).normalized, .85f); else aim = Vector3.Slerp(aim, (Rig.I.headRot * Vector3.forward), .25f).normalized; bool rang = W.k == WK.Rang; float s = Mathf.Clamp(v.magnitude * 2.1f, 9, 17); thrown = true; away = 0; Snd.Play("throw", h.pos, 1);
            float dmg = W.Dmg * (rang ? 1.7f : 1.15f) * (1 + .5f * Me.L(Bn.BoomerArm)); Proj.Fire(PK.Weapon, h.pos, aim * s, dmg, 0, W.Pack, i); int tw = Me.L(Bn.TwinThrow); for (int k = 0; k < tw; k++) Proj.Fire(PK.Ghost, h.pos, Quaternion.Euler(0, (k == 0 ? 14 : -14), 0) * aim * s, dmg * .6f, 0, W.Pack, i); Inp.Buzz(i, .5f, .06f);
        }
        public void Back() { if (!thrown) return; thrown = false; away = 0; Snd.Play("catch", h.pos, .8f); Inp.Buzz(i, .7f, .06f); }
        void Special()
        {
            var w = Active; var d = w.D; if (thrown && !Drawn) return; if (Time.time < specialAt) return; float need = d.Caster ? d.cost : 1; if (charge < need - .001f) { Snd.Play("click", h.pos, .35f, .7f); HUD.ChargeWarn(i); return; } charge = Mathf.Max(0, charge - need); specialAt = Time.time + (d.Caster ? .22f : .5f);
            var pos = h.pos; var fwd = Fwd; float m = Me.DmgMul(false); float bd = w.Dmg * m; int cs = Me.L(Bn.ColdSnap); if (cs > 0) { Fx.GroundRing(Rig.I.Feet, 4, new Color(.5f, .9f, 1), .4f); foreach (var e in Enemy.Near(Rig.I.Feet, 4.2f)) e.SendHit(new HitInfo { dmg = 2, chill = .35f * cs, dir = Vector3.zero }); }
            switch (w.k)
            {
                case WK.Fist: powerUntil = Time.time + 3.5f; Snd.Play("hex_cast", pos, .5f, 1.6f); Fx.Burst(Fx.T.Glow, pos, 14, 1.2f, .09f, .5f, new Color(1, .75f, .3f)); break;
                case WK.Club: Arms.I.Nova(Rig.I.Feet, 3.6f, bd * 1.7f, 6.5f, .5f, new Color(1, .7f, .35f), "slam"); break;
                case WK.Sword: Proj.Fire(PK.Slash, pos + fwd * .5f, Aim(pos, 14) * 13, bd * 1.5f, 0, 0, i); Snd.Play("swing_heavy", pos, .9f, 1.3f); break;
                case WK.Hammer: Arms.I.Nova(Rig.I.Feet, 5.5f, bd * 1.35f, 4.5f, 1.8f, new Color(1, .6f, .25f), "slam"); break;
                case WK.Dagger: for (int k = -2; k <= 2; k++) Proj.Fire(PK.Dagger, pos + fwd * .3f, Quaternion.AngleAxis(k * 9, Vector3.up) * Aim(pos, 12) * 14, bd * .95f, 0, 0, i); Snd.Play("throw", pos, .9f, 1.4f); break;
                case WK.Spear: { var f = (Rig.I.headRot * Vector3.forward); f.y = Mathf.Clamp(f.y, .12f, .5f); Rig.I.Launch(f.normalized * 9.5f); Arms.I.lungeUntil = Time.time + .42f; Arms.I.lungeDmg = bd * 1.8f; Player.Me.invul = Mathf.Max(Player.Me.invul, Time.time + .45f); Snd.Play("swing_heavy", pos, 1, .8f); break; }
                case WK.Axe: whirl = 3.2f; Proj.Fire(PK.Whirl, pos, Vector3.zero, bd * .75f, 0, W.Pack, i); Snd.Play("throw", pos, 1, .8f); break;
                case WK.Rang: for (int k = -1; k <= 1; k++) Proj.Fire(PK.Ghost, pos, Quaternion.AngleAxis(k * 16, Vector3.up) * Aim(pos, 14) * 12, bd * 1.3f, 0, W.Pack, i); Snd.Play("throw", pos, 1); break;
                case WK.Fire: Proj.Fire(PK.Fireball, Tip(w), Aim(Tip(w), 15) * 12.5f, w.Dmg * 2.5f * m, 0, 0, i); Snd.Play("fire_cast", pos, .8f); break;
                case WK.Frost: for (int k = -1; k <= 1; k++) Proj.Fire(PK.Shard, Tip(w), Quaternion.AngleAxis(k * 6, Vector3.up) * Aim(Tip(w), 14) * 16, w.Dmg * .95f * m, 0, 0, i); Snd.Play("ice_cast", pos, .7f); break;
                case WK.Storm: Zap(w, m); break;
                case WK.Bow: Proj.Fire(PK.Bolt, Tip(w), Aim(Tip(w), 22, .93f) * 24, w.Dmg * 2.7f * m, 0, 0, i); Snd.Play("arrow", pos, .9f); break;
                case WK.Scythe: { int n = Arms.I.Nova(Rig.I.Feet, 3.3f, bd * 1.3f, 2.4f, .25f, new Color(.45f, 1, .8f), "swing_heavy"); if (n > 0) Player.Me.Heal(3 * Mathf.Min(n, 6)); for (int k = 0; k < 20; k++) { float q = k * .314f; Fx.Emit(Fx.T.Glow, Rig.I.Chest + U.OnCircle(q, 2.6f), U.OnCircle(q + 1.9f, 5), .24f, .35f, new Color(.45f, 1, .8f)); } Fx.Slash(Rig.I.Chest, Quaternion.identity, 3.2f, new Color(.5f, 1, .85f), .3f); break; }
                case WK.Claws: { var f = Rig.I.headRot * Vector3.forward; var t = Enemy.Aim(Rig.I.Chest, f, 8, .55f); var to = t != null ? (t.Center - Rig.I.Chest).Flat() : f.Flat().normalized * 3.6f; float l = Mathf.Clamp(to.magnitude, 1.6f, 7); Rig.I.Launch(to.normalized * (l * 1.75f + 1.2f) + Vector3.up * 3.1f); Arms.I.lungeUntil = Time.time + .55f; Arms.I.lungeDmg = bd * 2.9f; Player.Me.invul = Mathf.Max(Player.Me.invul, Time.time + .55f); Snd.Play("swing_heavy", pos, 1, 1.35f); Fx.Slash(pos + fwd * .4f, Quaternion.LookRotation(f), 1.2f, new Color(1, .7f, .3f), .25f); break; }
                case WK.Cannon: Proj.Fire(PK.Nana, Tip(w), Aim(Tip(w), 14) * 12 + Vector3.up * 1.9f, w.Dmg * 2.7f * m, 0, 0, i); Snd.Play("cannon", pos, .9f); Fx.Burst(Fx.T.Smoke, Tip(w), 5, 1.2f, .25f, .5f, new Color(.7f, .7f, .7f, .4f)); Rig.I.Launch(-fwd * 1.1f, true); break;
                case WK.Shield: thrown = true; away = 0; Proj.Fire(PK.Weapon, pos, Aim(pos, 14) * 14, bd * 1.6f, 4, W.Pack, i); Snd.Play("throw", pos, 1, .8f); break;
            }
            Inp.Buzz(i, .8f, .1f); Run.stat.specials++;
        }
        Vector3 Tip(Wpn w) => h.pos + Fwd * w.D.tip * Arms.Size;
        /// <summary>Aim help: bends a shot towards an enemy you are nearly pointing at.</summary>
        Vector3 Aim(Vector3 from, float range, float cone = .86f) { var f = Fwd; if (Fist) f = Rig.I.headRot * Vector3.forward; if (Inp.mode != Inp.Mode.XR) f = Rig.I.headRot * Vector3.forward; var t = Enemy.Aim(from, f, range, cone); return t != null ? Vector3.Slerp(f, (t.AimPoint - from).normalized, .8f).normalized : f; }
        void Zap(Wpn w, float m)
        {
            var from = Tip(w); var f = Inp.mode == Inp.Mode.XR ? Fwd : Rig.I.headRot * Vector3.forward; var e = Enemy.Aim(from, f, 11, .72f); Snd.Play("zap", from, 1); var c = new Color(.8f, .7f, 1); if (e == null) { Fx.Bolt(from, from + f * 5, c); return; } var hit = new HashSet<Enemy>(); int n = 3 + Me.L(Bn.ChainBop); float dmg = w.Dmg * 1.9f * m; Effects.Send(1, from, e.Center, c);
            for (int k = 0; k < n && e != null; k++) { Fx.Bolt(from, e.Center, c, .06f); hit.Add(e); Arms.I.Deal(e, dmg, e.Center, (e.Center - from).normalized, new HitInfo { knock = .5f, stun = .25f }, w, false); from = e.Center; dmg *= .85f; Enemy next = null; float bd = 4.5f * 4.5f; foreach (var q in Enemy.All) if (!q.dead && q.Hittable && !hit.Contains(q)) { float s = (q.Center - from).sqrMagnitude; if (s < bd) { bd = s; next = q; } } e = next; }
            Look.AddFlash(from, c * 2, 6, .2f);
        }
    }

    /// <summary>All fighting moves of the local player that use the whole body.</summary>
    public sealed class Arms
    {
        public static Arms I; public readonly Arm[] arm = new Arm[2]; public int combo, hitCount, bestCombo; public float comboAt, lungeUntil, lungeDmg, slamAt, clapAt, runnerAt, buddyAt, cryAt; readonly float[] beat = new float[4]; int beats; float lastClapD = 1; readonly HashSet<int> lunged = new HashSet<int>(); Transform[] skulls = new Transform[4]; readonly Dictionary<int, float> skullCd = new Dictionary<int, float>(); Transform buddy; Vector3 buddyP; float hootAt, fiveAt; bool hootWas;
        public static float Size => 1 + .12f * Me.L(Bn.GiantGrip);
        public Arms() { I = this; arm[0] = new Arm(0); arm[1] = new Arm(1); Rig.I.onPalm = Palm; Rig.I.onLand = Land; }
        public void Reset() { foreach (var a in arm) { a.thrown = false; a.whirl = 0; a.charge = a.W.D.Caster ? 1 : 0; a.powerUntil = 0; } combo = 0; bestCombo = 0; }

        // ---------- hitting
        public void Combo() { combo++; comboAt = Time.time; if (combo > bestCombo) bestCombo = combo; if (combo > Save.D.bestCombo) { Save.D.bestCombo = combo; Save.Dirty(); } if (combo == 10 || combo == 20 || combo == 30 || combo == 50) { UI.Toast(combo + " HIT COMBO!", combo >= 30 ? "UNSTOPPABLE" : combo >= 20 ? "GOING BANANAS" : "NICE", 1.6f, new Color(1, .85f, .3f)); Snd.Ui("ooh", .5f); } }
        public void Strike(Arm a, Wpn w, Enemy e, Enemy.Part part, Vector3 at, Vector3 dir, float sp)
        {
            var d = w.D; float k = Mathf.Clamp(sp / 4.2f, .62f, 1.55f); float dmg = w.Dmg * k * Me.DmgMul(true); var h = new HitInfo { knock = d.knock * k * 1.9f }; bool power = w.k == WK.Fist && Time.time < a.powerUntil; if (power) { a.powerUntil = 0; dmg *= 3.4f; h.knock += 6; h.stun = .7f; }
            if (w.k == WK.Spear) { float th = Vector3.Dot(a.AimRot * Vector3.forward, dir); if (th > .6f) dmg *= 1.55f; } if (dir.y > .6f) h.knock *= .7f;
            // hitting at the moment the enemy glints is a parry
            if (e.ParryOpen && sp > 2.1f) { e.SendParry(); Save.D.parries++; Run.stat.parries++; dmg *= 1.6f; Snd.Play("parry", at, 1); Fx.Emit(Fx.T.Star, at, Vector3.zero, 1.1f, .22f, Color.white); Fx.Shock(at, 1.2f, new Color(1, .95f, .6f), .25f, .1f); UI.Toast("PARRY!", "", .9f, new Color(1, .95f, .5f)); int pm = Me.L(Bn.ParryMaster); Me.parryUntil = pm > 0 ? Time.time + 5 : 0; Inp.Buzz(a.i, 1, .16f); a.Charge(.4f); }
            else if (Me.parryUntil > Time.time) { Me.parryUntil = 0; dmg *= 2 + Me.L(Bn.ParryMaster); }
            bool dead = Deal(e, dmg * part.mul, at, dir, h, w, true, part); Inp.Buzz(a.i, Mathf.Clamp01(.45f + .16f * d.knock * k), .05f + .03f * d.knock); if (w.k != WK.Fist && !d.Caster) a.Charge(.13f * Mathf.Clamp(d.dmg / 17, .7f, 1.6f)); else if (w.k == WK.Fist) a.Charge(.10f);
        }
        /// <summary>Works out final damage, crits and boon effects, shows it, then tells the host.</summary>
        public bool Deal(Enemy e, float dmg, Vector3 at, Vector3 dir, HitInfo h, Wpn w, bool melee, Enemy.Part part = null, bool boons = true)
        {
            if (e == null || e.dead) return false; float crit = w.D.crit + .08f * Me.L(Bn.Lucky) + ((w.aff & Aff.Keen) != 0 ? .15f : 0) + .01f * Wear.S(Gs.Crit); bool cr = Random.value < crit || part != null && part.weak; if (cr) dmg *= 1.75f + .4f * Me.L(Bn.CritBananas); if (e.Frozen) dmg *= 1.25f + .4f * Me.L(Bn.Shatter); if (e.state == ES.Stun) dmg *= 1.2f; h.crit = cr; h.dir = dir; if ((w.aff & Aff.Heavy) != 0) h.knock *= 1.6f; bool armor = part != null && part.mul < .5f && !e.Frozen;
            if (boons)
            {
                float burn = 3 * Me.L(Bn.EmberFists) * (melee ? 1 : .7f) + ((w.aff & Aff.Burning) != 0 ? 5 : 0); h.burn += burn * (1 + .4f * Me.L(Bn.Wildfire)); int ck = Me.L(Bn.ColdKnuckles); h.chill += (ck > 0 ? .15f + .1f * ck : 0) * (melee ? 1 : .7f) + ((w.aff & Aff.Freezing) != 0 ? .22f : 0);
                if (Wear.Full(3) && U.P(.3f)) h.burn += 5; if (Wear.Full(4) && U.P(.3f)) h.chill += .3f;
                int arc = Me.L(Bn.ChainBop) + ((w.aff & Aff.Shocking) != 0 ? 1 : 0); if (arc > 0 && melee) Arc(e, arc, dmg * .4f); hitCount++; int spk = Me.L(Bn.SparkPlug); if (spk > 0 && hitCount % 6 == 0) { var t = Enemy.Nearest(at, 12, e) ?? e; Proj.Fire(PK.Homing, at + Vector3.up * .3f, Vector3.up * 4 + dir * 2, 12 + 8 * spk, t.id); Snd.Play("fire_cast", at, .5f, 1.3f); }
                if (cr && Me.Has(Bn.CritBananas) && U.P(.35f)) Loot.Bananas(at, 1);
            }
            Combo(); Me.dealt += dmg; Run.stat.dealt += dmg; if (dmg > Run.stat.biggest) Run.stat.biggest = dmg; float pow = Mathf.Clamp01(dmg / 60); var col = armor ? new Color(.7f, .75f, .8f) : cr ? new Color(1, .8f, .2f) : Color.white;
            Fx.Number(at + Vector3.up * .15f, Mathf.Max(1, Mathf.RoundToInt(dmg)).ToString() + (cr ? "!" : ""), col, (cr ? 1.5f : 1) * (.8f + .5f * pow)); Fx.Hit(at, dir, armor ? new Color(.8f, .85f, 1) : w.D.col, pow); if (armor) Snd.Play("parry", at, .5f, 1.5f); else { Snd.Play(e.HitSound, at, .75f + .25f * pow, 1.1f - .25f * pow); if (cr) Snd.Play("crit", at, .8f); else if (melee && w.D.knock > 1.4f) Snd.Play("hit_heavy", at, .6f); else if (melee && w.k == WK.Fist && U.P(.3f)) Snd.Play("bonk", at, .35f); } e.LocalHit(dmg, dir, pow); e.SendHit(h, dmg); if (part != null && part.tag != null) e.PartTouched(part, dmg); return e.dead;
        }
        void Arc(Enemy e, int n, float dmg) { var from = e; for (int k = 0; k < n; k++) { Enemy best = null; float bd = 4f * 4f; foreach (var q in Enemy.All) if (q != e && q != from && !q.dead && q.Hittable) { float s = (q.Center - from.Center).sqrMagnitude; if (s < bd) { bd = s; best = q; } } if (best == null) break; Fx.Bolt(from.Center, best.Center, new Color(.8f, .7f, 1), .035f); Snd.Play("zap", best.Center, .4f, 1.3f); best.LocalHit(dmg, Vector3.zero, .1f); best.SendHit(new HitInfo { stun = .12f }, dmg); Fx.Number(best.Center + Vector3.up * .2f, Mathf.RoundToInt(dmg).ToString(), new Color(.85f, .75f, 1), .7f); from = best; } }
        /// <summary>Shockwave around a point: ground pound, slam, thunder clap.</summary>
        public int Nova(Vector3 p, float r, float dmg, float knock, float stun, Color c, string snd)
        {
            Effects.Send(0, p, new Vector3(r, 0, 0), c); Fx.Shock(p, r, c, .45f, .8f); Fx.Dust(p, 12, r * .5f, new Color(.5f, .45f, .4f, .45f)); Snd.Play(snd, p, 1); Look.AddFlash(p + Vector3.up * .5f, c * 1.6f, r * 1.8f, .3f); int n = 0;
            foreach (var e in Enemy.Near(p, r)) { var d = (e.pos - p).Flat(); d = d.sqrMagnitude < .01f ? Vector3.forward : d.normalized; Deal(e, dmg * (e.Boss ? 1 : 1), e.Center, (d + Vector3.up * .5f).normalized, new HitInfo { knock = knock, stun = stun, slam = true }, new Wpn(WK.Club), false, null, false); n++; }
            World.HitPropsRadius(p, r); return n;
        }
        void Palm(Hand h, float imp)
        {
            if (imp > .7f) { Snd.Play("palm", h.pos, Mathf.Clamp01(imp / 5) * .7f, h.climb ? 1.4f : World.bm == Biome.All[4] || World.bm == Biome.All[2] ? 1.32f : World.bm == Biome.All[1] ? .95f : 1.1f); Inp.Buzz(h.i, Mathf.Clamp01(.12f + imp * .09f), .03f); }
            // both fists from above your head into the floor
            var o = Rig.I.hands[1 - h.i]; if (h.normal.y > .7f && h.downSpeed > 1.9f && Time.time - h.highAt < .75f && Time.time - o.highAt < .75f && (o.touch && Time.time - o.touchAt < .16f || o.pos.y - h.pos.y < .22f && -o.vel.y > 1.5f) && Time.time > slamAt) Slam(h.downSpeed);
        }
        public void Slam(float speed)
        {
            slamAt = Time.time + .75f; var p = (Rig.I.hands[0].pos + Rig.I.hands[1].pos) * .5f; p.y = World.GroundY(p + Vector3.up * .5f); float r = Me.SlamR + Mathf.Clamp(Rig.I.landSpeed * .06f, 0, .6f); float dmg = 21 * Me.SlamMul * Me.DmgMul(false) * Mathf.Clamp(speed / 3.6f, .8f, 1.5f); int n = Nova(p, r, dmg, 4.6f, .35f, new Color(1, .82f, .45f), "slam"); Proj.BreakWaves(p); Save.D.slams += n > 0 ? 1 : 0; Run.stat.slams++; Inp.Buzz(0, 1, .18f); Inp.Buzz(1, 1, .18f); int vs = Me.L(Bn.VolcanoSlam); if (vs > 0) for (int i = 0; i < 2 + vs; i++) { float a = i * 6.283f / (2 + vs) + U.R(0, 1); Proj.Fire(PK.Ember, p + Vector3.up * .3f, U.OnCircle(a, U.R(2.5f, 4)) + Vector3.up * U.R(4, 5.5f), 16 * Me.DmgMul(false), 0); }
            if (Rig.I.vel.y < 3) Rig.I.Launch(Vector3.up * 2.4f, true);
        }
        void Land(float s) { Snd.Play("palm", Rig.I.Feet, Mathf.Clamp01(s / 8), .7f); if (s > 5) Fx.Dust(Rig.I.Feet, 5, .6f, new Color(.6f, .55f, .5f, .35f)); }

        // ---------- each frame
        public void Tick(float dt)
        {
            arm[0].Tick(dt); arm[1].Tick(dt); if (combo > 0 && Time.time - comboAt > 3.2f) combo = 0; var me = Player.Me; if (me == null || me.down) { Extras(dt, false); return; } var r = Rig.I;
            if (Time.time < lungeUntil) { foreach (var e in Enemy.Near(r.Feet, 1.3f)) if (lunged.Add(e.id)) Deal(e, lungeDmg, e.Center, r.vel.normalized, new HitInfo { knock = 4, stun = .4f }, new Wpn(WK.Spear), false); if (U.P(.7f)) Fx.Emit(Fx.T.Glow, r.Chest + Random.insideUnitSphere * .3f, -r.vel * .2f, .1f, .3f, new Color(.5f, 1, .85f)); } else if (lunged.Count > 0) lunged.Clear();
            // clapping
            var L = r.hands[0]; var R = r.hands[1]; float cd = Vector3.Distance(L.pos, R.pos), cs = Vector3.Dot(L.localVel - R.localVel, (R.pos - L.pos).normalized); int tc = Me.L(Bn.ThunderClap); if (cd < .17f && lastClapD >= .17f && cs > 2.2f && Time.time > clapAt) { if (tc > 0 && !arm[0].Drawn && !arm[1].Drawn) { clapAt = Time.time + 5; var p = r.Feet; int n = Nova(p, 4.2f, (16 + 10 * tc) * Me.DmgMul(false), 3, 1.1f, new Color(.8f, .7f, 1), "clap"); foreach (var e in Enemy.Near(p, 4.2f)) Fx.Bolt((L.pos + R.pos) * .5f, e.Center, new Color(.8f, .7f, 1)); Snd.Play("thunder", p, .7f); } else { clapAt = Time.time + .4f; Snd.Play("slap", L.pos, .6f); } Inp.Buzz(0, .7f, .06f); Inp.Buzz(1, .7f, .06f); } lastClapD = cd;
            // hooting and high fives
            bool hb = Inp.L.b || Inp.R.b; if (hb && !hootWas && Time.time > hootAt) { hootAt = Time.time + .45f; float pt = U.R(.8f, 1.35f); string s = U.P(.75f) ? "ooh" : "cheer"; Snd.Play(s, r.head, .9f, pt); Effects.Send(s == "ooh" ? 4 : 5, r.head, new Vector3(pt, 0, 0), Color.white); } hootWas = hb;
            if (Net.Online && Time.time > fiveAt) foreach (var p in Player.All) { if (p.local || p.down) continue; bool hit = false; foreach (var h in r.hands) for (int k = 0; k < 2; k++) if ((h.pos - p.hand[k]).sqrMagnitude < .19f * .19f && h.Speed > .7f) { hit = true; Inp.Buzz(h.i, 1, .14f); } if (!hit) continue; fiveAt = Time.time + 6; var at = (r.head + p.head) * .5f; Snd.Play("slap", at, 1); Snd.Play("cheer", at, .7f, 1.2f); Fx.Burst(Fx.T.Star, at, 14, 2.4f, .2f, .7f, new Color(1, .9f, .4f)); UI.Toast("HIGH FIVE!", "", 1.2f, new Color(1, .9f, .4f)); foreach (var a in arm) a.Charge(.5f); me.Heal(8, false); break; }
            // chest beating
            foreach (var h in r.hands) { var c = r.head + Vector3.down * .27f + r.Flat * .06f; float dc = Vector3.Distance(h.pos, c); bool near = dc < .20f; if (near && !wasNear[h.i] && h.Speed > .9f && !arm[h.i].Drawn) { beat[beats++ & 3] = Time.time; Snd.Play("palm", h.pos, .8f, .75f); Inp.Buzz(h.i, .5f, .05f); if (Time.time - beat[beats & 3] < 1.9f && Time.time > cryAt) { cryAt = Time.time + 14; System.Array.Clear(beat, 0, 4); int wc = Me.L(Bn.WarCry); Snd.Play("cheer", r.head, .9f); if (wc > 0) Net.All(Net.Begin(Ev.Cry).F(.2f + .1f * wc)); else { cryAt = Time.time + 3; Net.All(Net.Begin(Ev.Cry).F(0)); } } } wasNear[h.i] = near; }
            int sr = Me.L(Bn.StormRunner); if (sr > 0 && r.vel.magnitude > 3 && Time.time > runnerAt) { var e = Enemy.Nearest(r.head, 5.5f, null); if (e != null) { runnerAt = Time.time + .8f; Fx.Bolt(r.Chest, e.Center, new Color(.8f, .7f, 1), .04f); Snd.Play("zap", e.Center, .5f, 1.2f); Deal(e, (8 + 6 * sr) * Me.DmgMul(false), e.Center, Vector3.zero, new HitInfo { stun = .1f }, new Wpn(WK.Fist), false, null, false); } } Extras(dt, true);
        }
        readonly bool[] wasNear = new bool[2];
        void Extras(float dt, bool on)
        {
            int n = on && Run.phase == Phase.Dungeon ? Me.L(Bn.OrbitSkulls) : 0; for (int i = 0; i < 4; i++)
            {
                if (i >= n) { if (skulls[i]) skulls[i].gameObject.SetActive(false); continue; } if (!skulls[i]) skulls[i] = U.Go("skull", Main.I.transform, Res.Mesh("skull"), Res.Char("Items")).transform; skulls[i].gameObject.SetActive(true); float a = Time.time * 2.6f + i * 6.283f / n; var p = Rig.I.Chest + U.OnCircle(a, 1.05f) + Vector3.up * Mathf.Sin(Time.time * 3 + i) * .12f; skulls[i].SetPositionAndRotation(p, Quaternion.LookRotation(U.OnCircle(a + 1.57f, 1))); skulls[i].localScale = Vector3.one * 1.25f;
                for (int k = Enemy.All.Count - 1; k >= 0; k--) { var e = Enemy.All[k]; if (e.dead || !e.Hittable || skullCd.TryGetValue(e.id, out var t) && Time.time < t) continue; if (e.Touch(p, .17f, out var at) != null) { skullCd[e.id] = Time.time + .7f; Deal(e, 11 * Me.DmgMul(false), at, (e.pos - Rig.I.head).Flat().normalized, new HitInfo { knock = 1.2f }, new Wpn(WK.Fist), false, null, false); } }
            }
            int lb = on && Run.phase == Phase.Dungeon ? Me.L(Bn.LittleBuddy) : 0; if (lb == 0) { if (buddy) buddy.gameObject.SetActive(false); return; } if (!buddy) { buddy = new GameObject("buddy").transform; buddy.SetParent(Main.I.transform, false); var g = Object.Instantiate(Resources.Load<GameObject>("Models/Gloop"), buddy); var m = Res.Char("Gloop", true); m.SetColor(P.Tint, new Color(1, .8f, .3f)); m.SetFloat(P.TintOn, 1); buddyMat = m; foreach (var s in g.GetComponentsInChildren<Renderer>()) { s.sharedMaterial = m; U.Plain(s); } buddy.localScale = Vector3.one * .42f; buddyP = Rig.I.Feet; }
            buddy.gameObject.SetActive(true); var want = Rig.I.Feet - Rig.I.Flat * .7f + Vector3.Cross(Vector3.up, Rig.I.Flat) * .7f; if ((want - buddyP).sqrMagnitude > 36) buddyP = want; var mv = (want - buddyP).Flat(); float hop = Mathf.Abs(Mathf.Sin(Time.time * 7)) * Mathf.Clamp01(mv.magnitude) * .25f; buddyP += Vector3.ClampMagnitude(mv, 1) * dt * 5; buddyP.y = World.GroundY(buddyP + Vector3.up) ; var tgt = Enemy.Nearest(buddyP, 9, null); buddy.position = buddyP + Vector3.up * hop; buddy.rotation = Quaternion.Slerp(buddy.rotation, Quaternion.LookRotation((tgt != null ? tgt.pos - buddyP : Rig.I.Flat).Flat() + Vector3.forward * .001f), dt * 8); Look.Probe(buddyP, buddyMat);
            if (tgt != null && Time.time > buddyAt) { buddyAt = Time.time + 1.5f; Snd.Play("gloop_hop", buddyP, .5f, 1.5f); Proj.Fire(PK.Spit, buddyP + Vector3.up * .25f, (tgt.Center - buddyP - Vector3.up * .25f).normalized * 9, (8 + 6 * lb) * Me.DmgMul(false), 0); }
        }
        Material buddyMat;
        /// <summary>Called on the headset of whoever beat the enemy.</summary>
        public void OnKill(Enemy e, HitInfo h)
        {
            if (Owner.Hammer) Fx.Number(e.Center + Vector3.up * .55f, "BANNED!", new Color(1, .35f, .25f), 1.7f); Me.kills++; Save.D.kills++; Save.D.kindKills[Mathf.Min(23, (int)e.kind)]++; if (h.thrown) Save.D.thrown++; Save.Dirty(); int v = Me.L(Bn.Vampire); if (v > 0) Player.Me.Heal(1 + v, false); foreach (var a in arm) if (a.Drawn && (a.W.aff & Aff.Vampiric) != 0) { Player.Me.Heal(2, false); break; }
            int gt = Me.L(Bn.GoldenTouch); if (gt > 0 && U.P(.02f * gt) && e.kind != EK.Dummy) Loot.Golden(e.Center, 1); int md = Me.L(Bn.Meltdown); if (md > 0 && e.Burning) { var p = e.Center; float r = 2.7f; Effects.Send(2, p, new Vector3(r, 0, 0), new Color(1, .5f, .15f)); Fx.Boom(p, r, new Color(1, .5f, .15f)); Snd.Play("fire_hit", p, .9f); foreach (var q in Enemy.Near(p.WithY(0), r)) if (q != e) Deal(q, (18 + 12 * md) * Me.DmgMul(false), q.Center, (q.Center - p).normalized, new HitInfo { knock = 2, burn = 4 }, new Wpn(WK.Fire), false, null, false); }
            if (e.Frozen && Me.Has(Bn.Shatter)) for (int i = 0; i < 5; i++) Proj.Fire(PK.Shard, e.Center, U.OnCircle(i * 1.257f, 11) + Vector3.up, 9 * Me.L(Bn.Shatter) * Me.DmgMul(false), 0);
        }
    }

    /// <summary>Small helpers that show an effect on everyone else's headset too.</summary>
    public static class Effects
    {
        public static void Send(int kind, Vector3 a, Vector3 b, Color c) { if (Net.Online) Net.Others(Net.Begin(Ev.Effect).B(kind).V(a).V(b).B((int)(Mathf.Clamp01(c.r) * 255)).B((int)(Mathf.Clamp01(c.g) * 255)).B((int)(Mathf.Clamp01(c.b) * 255))); }
        public static void Read(Buf q) { int k = q.B(); var a = q.V(); var b = q.V(); var c = new Color(q.B() / 255f, q.B() / 255f, q.B() / 255f); switch (k) { case 0: Fx.Shock(a, b.x, c, .45f, .8f); Snd.Play("slam", a, .8f); break; case 1: Fx.Bolt(a, b, c, .06f); Snd.Play("zap", a, .8f); break; case 2: Fx.Boom(a, b.x, c); Snd.Play("explode", a, .8f); break; case 3: Fx.Burst(Fx.T.Glow, a, 12, 1.5f, .12f, .6f, c); break; case 4: Snd.Play("ooh", a, 1, b.x); break; case 5: Snd.Play("cheer", a, 1, b.x); break; } }
    }

    public enum PK { Weapon, Ghost, Whirl, Slash, Dagger, Fireball, Shard, Bolt, Homing, Ember, Spit, Rock, Bone, Spore, Orb, Bomb, Lavaball, Wave, Shard2, Banana, Nana, Pot, Web }

    /// <summary>Anything flying through the air. Runs on every headset from the same start values.</summary>
    public sealed class Proj
    {
        public static readonly List<Proj> All = new List<Proj>(); static int nextId = 1; static readonly Dictionary<PK, Stack<Transform>> pool = new Dictionary<PK, Stack<Transform>>();
        public int id, owner, home, data, hand, pierce; public PK k; public Vector3 pos, vel, start; public float dmg, rad, life, age, g, spin; public bool done, slap, back, lob; Transform t; readonly HashSet<int> hit = new HashSet<int>(); Wpn w; float trailAt; bool Mine => owner == Net.me;
        static readonly Color fire = new Color(1, .5f, .15f), ice = new Color(.6f, .9f, 1), toxic = new Color(.75f, 1, .3f), hex = new Color(1, .35f, .85f);

        /// <summary>Your own shot (or an enemy's when called by the host with owner -1).</summary>
        public static void Fire(PK k, Vector3 p, Vector3 v, float dmg, int home = 0, int data = 0, int hand = 0, int owner = -2) { if (owner == -2) owner = Net.me; Net.All(Net.Begin(Ev.Shot).I(nextId++ * 8 + Net.me).B((int)k).S(owner).V(p).V(v).F(dmg).I(home).I(data).B(hand)); }
        public static void Read(Buf b)
        {
            var p = new Proj { id = b.I(), k = (PK)b.B(), owner = b.S(), pos = b.V(), vel = b.V(), dmg = b.F(), home = b.I(), data = b.I(), hand = b.B() }; p.Setup(); All.Add(p);
        }
        public static Proj Get(int id) { foreach (var p in All) if (p.id == id) return p; return null; }
        void Setup()
        {
            start = pos; rad = .12f; life = 4; string mesh = null; float size = 1; slap = owner < 0; Material mat = Res.Char("Items");
            switch (k)
            {
                case PK.Weapon: case PK.Ghost: w = Wpn.Unpack(data, owner == Net.me ? Owner.Is : Player.Get(owner)?.owner ?? false); mesh = w.D.mesh ?? "w_club"; rad = .24f; life = 5; pierce = w.k == WK.Shield ? home : 3; home = 0; spin = 1300; mat = k == PK.Ghost && w.rar < 5 ? GhostMat(w.k >= WK.Scythe) : w.D.Mat; break;
                case PK.Whirl: w = Wpn.Unpack(data); mesh = w.D.mesh; mat = w.D.Mat; life = 3.2f; rad = .42f; pierce = 999; size = 1.35f; break;
                case PK.Slash: life = .75f; rad = .55f; pierce = 99; break;
                case PK.Dagger: mesh = "w_dagger"; life = 1; rad = .13f; mat = GhostMat(false); break;
                case PK.Fireball: mesh = "p_fire"; size = 1.3f; rad = .20f; life = 2.5f; break;
                case PK.Shard: mesh = "p_shard"; life = 1; rad = .13f; pierce = 0; break;
                case PK.Bolt: mesh = "p_bolt"; life = 1.4f; rad = .12f; pierce = 3; size = 1.3f; break;
                case PK.Homing: mesh = "p_fire"; size = .8f; rad = .2f; life = 3.5f; break;
                case PK.Ember: mesh = "p_fire"; size = .8f; g = 9.8f; rad = .22f; life = 3; break;
                case PK.Spit: mesh = "p_spore"; size = .6f; rad = .14f; life = 1.6f; break;
                case PK.Rock: mesh = "p_rock"; g = 9.8f; rad = .15f; lob = true; size = 1.15f; break;
                case PK.Bone: mesh = "p_bone"; rad = .13f; life = 3; spin = 900; break;
                case PK.Spore: mesh = "p_spore"; g = 9.8f; rad = .14f; lob = true; size = 1.2f; break;
                case PK.Orb: rad = .15f; life = 5.5f; mesh = "p_spore"; size = 1.1f; mat = OrbMat; break;
                case PK.Bomb: mesh = "i_bomb"; g = 9.8f; rad = .17f; lob = true; size = 1.6f; break;
                case PK.Banana: mesh = "w_rang"; rad = .22f; life = 4.5f; spin = 900; size = 1.6f; break;
                case PK.Lavaball: mesh = "p_fire"; g = 7; rad = .24f; lob = true; size = 2.2f; life = 5; break;
                case PK.Wave: life = data > 0 ? data / 100f : 1.4f; slap = false; rad = .3f; break;
                case PK.Nana: mesh = "i_banana"; g = 6; rad = .18f; lob = true; size = 1.5f; life = 3; break;
                case PK.Pot: mesh = data == 1 ? "crate" : data == 2 ? "skull" : data == 3 ? "rock_c" : "pot"; mat = Res.Char(data == 2 ? "Items" : "Props"); g = 9.8f; rad = .24f; lob = true; size = data == 1 ? .5f : data == 2 ? 1.6f : data == 3 ? .7f : .62f; life = 4; break;
                case PK.Web: mesh = "p_shard"; rad = .20f; size = .9f; life = 3; g = 5; break;
                case PK.Shard2: mesh = "p_shard"; rad = .13f; size = 1.4f; life = 3; break;
            }
            if (mesh != null || k == PK.Slash) { if (!pool.TryGetValue(k, out var st)) pool[k] = st = new Stack<Transform>(); if (st.Count > 0) { t = st.Pop(); t.gameObject.SetActive(true); } else { t = U.Go(k.ToString(), Main.I.transform, k == PK.Slash ? Shapes.Arc : Res.Mesh(mesh), k == PK.Slash ? SlashMat : mat).transform; } if (mesh != null) { t.GetComponent<MeshFilter>().sharedMesh = Res.Mesh(mesh); t.GetComponent<MeshRenderer>().sharedMaterial = mat; } t.localScale = Vector3.one * size * (k == PK.Slash ? .9f : 1); }
            Look3();
        }
        static readonly Material[] ghost = new Material[2]; static Material orb, slash; static Material GhostMat(bool gear) { int i = gear ? 1 : 0; if (!ghost[i]) { ghost[i] = new Material(Res.Char(gear ? "Gear" : "Items")); ghost[i].SetColor(P.Flash, new Color(.5f, .8f, 1f, .75f)); } return ghost[i]; }
        static Material OrbMat { get { if (!orb) { orb = new Material(Res.Char("Items")); orb.SetColor(P.Flash, new Color(1f, .35f, .9f, .8f)); } return orb; } }
        static Material SlashMat { get { if (!slash) { slash = new Material(Res.Fx("fx_glow")); slash.SetColor(P.Color, new Color(.6f, .95f, 1f, 1)); } return slash; } }
        void Look3() { if (!t) return; t.position = pos; if (k == PK.Whirl) { t.rotation = Quaternion.Euler(0, age * 900, 0); return; } if (spin > 0) t.rotation = Quaternion.LookRotation(vel.sqrMagnitude > .01f ? vel : Vector3.forward) * (k == PK.Bone ? Quaternion.Euler(0, 0, age * spin) : w.k == WK.Rang || w.k == WK.Shield || k == PK.Banana ? Quaternion.Euler(0, age * spin, 0) : Quaternion.Euler(age * spin, 0, 0)); else if (vel.sqrMagnitude > .01f) t.rotation = Quaternion.LookRotation(vel) * (lob ? Quaternion.Euler(age * 300, 0, 0) : Quaternion.identity); }
        public void Turned(Vector3 p, Vector3 v, int newOwner, int h, float d) { pos = p; vel = v; owner = newOwner; home = h; dmg = d; age = 0; life = 3; slap = false; g = 0; lob = k == PK.Bomb || k == PK.Lavaball || k == PK.Spore; hit.Clear(); if (k == PK.Banana) pierce = 0; }

        public static void TickAll(float dt)
        {
            for (int i = All.Count - 1; i >= 0; i--) { if (i >= All.Count) continue; var p = All[i]; if (!p.done) p.Tick(dt); if (p.done) { if (p.t) { p.t.gameObject.SetActive(false); pool[p.k].Push(p.t); p.t = null; } All.Remove(p); } }
        }
        public static void ClearAll() { foreach (var p in All) { p.done = true; if (p.t) { p.t.gameObject.SetActive(false); pool[p.k].Push(p.t); p.t = null; } } All.Clear(); }
        /// <summary>Forget pooled models (used when the game restarts in the editor).</summary>
        public static void Forget() { All.Clear(); pool.Clear(); }
        void Tick(float dt)
        {
            age += dt; if (k == PK.Wave) { Wave(dt); return; }
            if (k == PK.Whirl) { var pl = Player.Get(owner); if (pl == null || age > life || pl.down) { End(false); return; } float a = age * 7; pos = pl.Chest + U.OnCircle(a, 1.35f); if (Mine) HitFoes(pos - U.OnCircle(a, .5f), pos, dt); Look3(); return; }
            if (home > 0) { var e = Enemy.Get(home); if (e != null && !e.dead) { float s = Mathf.Max(k == PK.Homing ? 9 : 7, vel.magnitude); vel = Vector3.RotateTowards(vel, (e.Center - pos).normalized * s, dt * 7, dt * 12); } }
            else if (k == PK.Orb && owner < 0) { var tp = NearestPlayer(pos); if (tp != null && age < 3.4f) { float s = vel.magnitude; vel = Vector3.RotateTowards(vel, (tp.Chest - pos).normalized * s, dt * 1.35f, 0); } }
            if (k == PK.Weapon || k == PK.Ghost || k == PK.Banana) { float turn = w.k == WK.Rang || k == PK.Banana ? .55f : .75f; if (k == PK.Weapon && !back && age > turn && pierce <= 0 || age > 1.1f && k == PK.Weapon) back = true; if (k == PK.Banana && age > 1.2f && !back) { back = true; hit.Clear(); } if (k == PK.Ghost && age > 1.1f) { End(false); return; } if (back) { if (k == PK.Banana) { var bs = Enemy.FindBoss(); if (bs == null || (bs.Center - pos).magnitude < 1.2f) { End(false); return; } vel = Vector3.MoveTowards(vel, (bs.Center - pos).normalized * 9, dt * 40); } else { var pl = Player.Get(owner); if (pl == null) { End(false); return; } var hp = pl.hand[hand]; var dd = hp - pos; float s = Mathf.Min(24, 11 + age * 6); vel = dd.normalized * s; if (dd.magnitude < s * dt + .28f) { if (Mine) Arms.I.arm[hand].Back(); End(false); return; } } } }
            vel.y -= g * dt; var o = pos; pos += vel * dt; Trail(); if (k == PK.Weapon && !back && w.rar == 5 && Mine) BanHammer.Fly(o, pos, vel);
            RaycastHit hitw = default; bool world = !(k == PK.Weapon && back) && k != PK.Orb && k != PK.Whirl && k != PK.Slash && Physics.Linecast(o, pos, out hitw, K.Sight, QueryTriggerInteraction.Ignore); if (world) pos = hitw.point + hitw.normal * .02f; if (k == PK.Orb && Physics.CheckSphere(pos, .05f, K.Sight)) { End(true); return; }
            if (Mine) { HitFoes(o, pos, dt); if (done) return; if (World.HitProps(o, pos, rad, 9, vel.normalized) && k != PK.Weapon && k != PK.Slash && k != PK.Bolt) { End(true); return; } } if (owner < 0) HitMe(o); if (done) return;
            if (world) { if (k == PK.Weapon) { back = true; Snd.Play("hit_rock", pos, .5f, 1.2f); Fx.Hit(pos, hitw.normal, new Color(1, .9f, .7f), .3f); } else { End(true); return; } }
            if (pos.y < -4) { if (k == PK.Weapon) back = true; else { End(false); return; } } if (age > life) { if (k == PK.Weapon) { if (Mine) Arms.I.arm[hand].Back(); } End(k == PK.Orb || k == PK.Fireball || k == PK.Bomb); return; } Look3();
        }
        void Trail()
        {
            if (Time.time < trailAt) return; trailAt = Time.time + .022f;
            switch (k) { case PK.Fireball: case PK.Homing: case PK.Ember: case PK.Lavaball: Fx.Emit(Fx.T.Glow, pos, Random.insideUnitSphere * .4f + Vector3.up * .4f, rad * 1.9f, .32f, fire); if (U.P(.25f)) Fx.Emit(Fx.T.Smoke, pos, Vector3.up * .5f, .22f, .6f, new Color(.25f, .2f, .2f, .4f)); break; case PK.Shard: case PK.Shard2: Fx.Emit(Fx.T.Glow, pos, Vector3.zero, .10f, .22f, ice * .8f); break; case PK.Orb: Fx.Emit(Fx.T.Glow, pos, Random.insideUnitSphere * .2f, .26f, .35f, owner < 0 ? hex : new Color(.5f, .9f, 1)); break; case PK.Spore: case PK.Spit: Fx.Emit(Fx.T.Glow, pos, Vector3.zero, .12f, .3f, toxic * .6f); break; case PK.Weapon: case PK.Ghost: case PK.Banana: Fx.Emit(Fx.T.Glow, pos, Vector3.zero, .16f, .2f, (k == PK.Ghost ? new Color(.4f, .7f, 1) : k == PK.Banana ? new Color(1, .85f, .2f) : w.Col) * .5f); break; case PK.Bomb: Fx.Emit(Fx.T.Spark, pos + Vector3.up * .25f, Random.insideUnitSphere, .05f, .3f, fire); break; case PK.Bolt: case PK.Dagger: Fx.Emit(Fx.T.Glow, pos, Vector3.zero, .06f, .15f, new Color(1, .9f, .7f) * .6f); break; case PK.Nana: Fx.Emit(Fx.T.Glow, pos, Vector3.zero, .14f, .25f, new Color(1, .85f, .2f) * .6f); break; case PK.Web: Fx.Emit(Fx.T.Smoke, pos, Vector3.zero, .22f, .35f, new Color(.95f, .92f, 1, .5f)); break; }
        }
        void HitFoes(Vector3 a, Vector3 b, float dt)
        {
            int st = Mathf.Clamp((int)((b - a).magnitude / .18f) + 1, 1, 6); for (int i = Enemy.All.Count - 1; i >= 0; i--)
            {
                if (i >= Enemy.All.Count) continue; var e = Enemy.All[i]; if (e.dead || !e.Hittable || k != PK.Whirl && hit.Contains(e.id)) continue; if (k == PK.Whirl && whirlCd.TryGetValue(e.id, out var wt) && age < wt) continue; if ((e.Center - b).sqrMagnitude > (e.Bound + 1.2f) * (e.Bound + 1.2f)) continue; Enemy.Part pt = null; Vector3 at = default; for (int s = 1; s <= st && pt == null; s++) pt = e.Touch(Vector3.Lerp(a, b, s / (float)st), rad, out at); if (pt == null) continue; hit.Add(e.id); var dir = vel.sqrMagnitude > .1f ? vel.normalized : (e.pos - Rig.I.head).Flat().normalized;
                if (k == PK.Fireball || k == PK.Bomb || k == PK.Lavaball || k == PK.Nana) { End(true); return; } float m = pt.mul; var hi = new HitInfo { knock = k == PK.Slash ? 2.5f : k == PK.Weapon ? 2.2f * w.D.knock : 1.1f, thrown = k == PK.Weapon || k == PK.Ghost }; if (k == PK.Pot) { hi.knock = 3; hi.stun = .8f; hi.thrown = true; } var ww = k == PK.Weapon || k == PK.Ghost || k == PK.Whirl ? w : k == PK.Bolt ? new Wpn(WK.Bow) : k == PK.Slash ? new Wpn(WK.Sword) : new Wpn(WK.Fist); if (k == PK.Shard) { hi.chill = .34f; ww = new Wpn(WK.Frost); } if (k == PK.Homing || k == PK.Ember) { hi.burn = 3; ww = new Wpn(WK.Fire); } if (k == PK.Whirl) whirlCd[e.id] = age + .32f;
                Arms.I.Deal(e, dmg * (k == PK.Weapon || k == PK.Ghost ? Me.DmgMul(false) : 1), at, dir, hi, ww, false, pt); if (k == PK.Weapon && w.k == WK.Shield && pierce > 0) { var n = Enemy.Nearest(pos, 6, e, hit); if (n != null) { vel = (n.Center - pos).normalized * vel.magnitude; age = 0; } } if (pierce-- <= 0 && k != PK.Whirl) { if (k == PK.Weapon) back = true; else { End(true); return; } }
            }
        }
        readonly Dictionary<int, float> whirlCd = new Dictionary<int, float>();
        void HitMe(Vector3 o)
        {
            var me = Player.Me; if (me == null || me.down) return; var bot = Rig.I.Feet + Vector3.up * .12f; var c = U.SegClosest(bot, me.head, pos); float r = rad + .17f; if ((c - pos).sqrMagnitude > r * r) { var m = (o + pos) * .5f; if ((U.SegClosest(bot, me.head, m) - m).sqrMagnitude > r * r) return; }
            if (k == PK.Bomb || k == PK.Lavaball) { End(true); return; } if (me.Blocks(pos - vel.normalized * .5f, c)) { Net.All(Net.Begin(Ev.Turn).I(id).V(pos).V(-vel * 1.2f).I(0).F(dmg)); return; } if (me.Hurt(dmg, pos - vel, k == PK.Web ? 0 : 1.8f, null, true)) { if (k == PK.Orb) Snd.Play("hex_port", pos, .7f); if (k == PK.Web) Webbed(2.6f); } if (k != PK.Banana) Net.All(Net.Begin(Ev.ShotEnd).I(id).V(pos)); else hit.Add(-1);
        }
        /// <summary>Sticky webs make you slow for a moment. Shaking your hands gets you out faster.</summary>
        public static void Webbed(float t) { Rig.I.webUntil = Mathf.Max(Rig.I.webUntil, Time.time + t); Snd.Play("splat", Rig.I.head, .8f); HUD.Pulse(new Color(.9f, .85f, 1), .7f); UI.Toast("STUCK!", "Shake your hands to break free", 1.4f, new Color(.9f, .85f, 1)); }
        /// <summary>Smashing the floor stops a shockwave before it gets to you.</summary>
        public static void BreakWaves(Vector3 at) { bool any = false; foreach (var p in All) { if (p.k != PK.Wave || p.owner >= 0 || p.done || p.hit.Contains(-1)) continue; float d = (Rig.I.Feet - p.pos).Flat().magnitude, r = p.age * p.vel.x; if (d < r - .3f || d - r > Mathf.Max(1.6f, p.vel.x * .45f)) continue; p.hit.Add(-1); any = true; } if (!any) return; Fx.Shock(at, 1.6f, waveCol, .35f, .9f); Snd.Play("parry", at, .9f, .8f); UI.Toast("SHOCKWAVE STOPPED!", "", 1.1f, waveCol); }
        /// <summary>Ring that spreads along the floor. Hop over it or smash the floor to stop it.</summary>
        void Wave(float dt)
        {
            float r = age * vel.x, max = life * vel.x; if (age > life) { done = true; return; } if (Time.time > trailAt) { trailAt = Time.time + .05f; int n = (int)(10 + r * 4); for (int i = 0; i < n; i++) { float a = (i + U.Rand) * 6.283f / n; var q = pos + U.OnCircle(a, r); if (World.GroundY(q + Vector3.up) < -1) continue; Fx.Emit(Fx.T.Glow, q + Vector3.up * .12f, Vector3.up * 1.2f, .30f, .28f, waveCol); if (U.P(.25f)) Fx.Emit(Fx.T.Smoke, q, Vector3.up * .8f, .35f, .5f, new Color(.45f, .4f, .35f, .4f)); } }
            var me = Player.Me; if (me == null || me.down || hit.Contains(-1) || owner >= 0) return; var f = Rig.I.Feet; float d = (f - pos).Flat().magnitude; if (Mathf.Abs(d - r) < .28f && f.y - pos.y < .42f && f.y - pos.y > -.6f) { hit.Add(-1); me.Hurt(dmg, pos, 3.5f, null, true); }
        }
        public static Color waveCol = new Color(1, .75f, .35f);
        static Player NearestPlayer(Vector3 p) { Player b = null; float bd = 1e9f; foreach (var q in Player.All) { if (q.down) continue; float d = (q.head - p).sqrMagnitude; if (d < bd) { bd = d; b = q; } } return b; }
        public void End(bool fx)
        {
            if (done) return; done = true; if (!fx) return; switch (k)
            {
                case PK.Fireball: Blast(1.9f, dmg, 5, fire, "fire_hit"); break; case PK.Ember: case PK.Homing: Fx.Burst(Fx.T.Glow, pos, 6, 2, .18f, .3f, fire); Snd.Play("sizzle", pos, .4f); break; case PK.Shard: case PK.Shard2: Fx.Burst(Fx.T.Spark, pos, 6, 2.5f, .05f, .3f, ice); Snd.Play("ice_hit", pos, .35f, 1.3f); break;
                case PK.Spore: Fx.Burst(Fx.T.Smoke, pos, 7, 1, .5f, 1, new Color(.65f, .8f, .25f, .55f)); Fx.Burst(Fx.T.Glow, pos, 6, 1.5f, .12f, .4f, toxic); Snd.Play("spore_pop", pos, .7f); if (owner < 0) World.AddCloud(pos, 1.15f, 2.6f, dmg * .5f); else Blast(1.4f, dmg, 0, toxic, null); break;
                case PK.Bomb: Blast(1.75f, owner < 0 ? dmg : dmg * 1.5f, 0, new Color(1, .8f, .25f), "explode"); break; case PK.Nana: Blast(1.7f, dmg, 0, new Color(1, .85f, .25f), "explode"); Fx.Chunks("i_banana", Res.Char("Items"), pos, 3, 3, .8f); break;
                case PK.Pot: Fx.Chunks(data == 1 ? "crate" : "rock_c", Res.Char("Props"), pos, 6, 3, .3f); Snd.Play(data == 1 ? "break_wood" : "break_pot", pos, .9f); break; case PK.Web: Fx.Burst(Fx.T.Smoke, pos, 6, .8f, .4f, .8f, new Color(.95f, .92f, 1, .5f)); Snd.Play("splat", pos, .5f, 1.3f); break; case PK.Lavaball: Blast(1.5f, dmg, 4, fire, "fire_hit"); if (owner < 0) World.AddCloud(pos, 1.0f, 2.2f, dmg * .5f, true); break;
                case PK.Orb: Fx.Burst(Fx.T.Glow, pos, 8, 2, .15f, .35f, hex); Snd.Play("hex_port", pos, .4f, 1.4f); break; case PK.Rock: Fx.Chunks("rock_c", Res.Char("Props"), pos, 4, 2, .35f); Snd.Play("hit_rock", pos, .6f); break; case PK.Bone: Fx.Chunks("p_bone", Res.Char("Items"), pos, 2, 2, .6f); Snd.Play("hit_bone", pos, .5f); break; default: Fx.Burst(Fx.T.Spark, pos, 3, 2, .04f, .25f, Color.white); break;
            }
        }
        void Blast(float r, float d, float burn, Color c, string snd)
        {
            Fx.Boom(pos, r, c); if (snd != null) Snd.Play(snd, pos, .95f); var me = Player.Me; if (owner < 0 && me != null) { var m = U.SegClosest(Rig.I.Feet, me.head, pos); if ((m - pos).magnitude < r && !Physics.Linecast(pos + Vector3.up * .1f, me.Chest, K.Sight)) me.Hurt(d, pos, 3.6f); }
            if (Mine) { foreach (var e in Enemy.Near(pos.WithY(pos.y - .3f), r)) Arms.I.Deal(e, d, e.Center, (e.Center - pos + Vector3.up * .4f).normalized, new HitInfo { knock = 2.6f, burn = burn }, new Wpn(k == PK.Fireball ? WK.Fire : k == PK.Nana ? WK.Cannon : WK.Fist), false, null, true); World.HitPropsRadius(pos, r); }
        }
    }
}
