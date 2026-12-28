using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Royal guard of the Frozen Palace. His shield stops hits from the front: slam it, throw things at it or run around him.</summary>
    public sealed class Guard : Enemy
    {
        Part shield; float guard, blk = 1; float W => (sub == 1 ? .44f : .80f) / Spd; bool Block => state == ES.Move || state == ES.Idle || state == ES.Wind && sub == 1 || state == ES.Act && sub == 1; protected override string DieSound => "bone_break";
        public override bool ParryOpen => sub == 0 && (state == ES.Wind && T > W - .26f || state == ES.Act && T < .10f);
        HitShape halberd, plate; HitShape Plate => plate ??= HitShape.Make("Shield", HitBone); protected override HitShape Claw => sub == 1 ? Plate : halberd ??= HitShape.Make("Halberd", HitBone); protected override float PartDist(Part q, Vector3 p, float far, out Vector3 on) => Plate.Dist(p, far, out on);
        protected override void Setup() { Ball("Head", new Vector3(0, 1.17f, .03f), .17f, 1.3f); Ball("Chest", new Vector3(0, .86f, 0), .21f); Ball("Body", new Vector3(0, .56f, 0), .17f); Ball("UpLeg_L", new Vector3(-.09f, .36f, 0), .12f, .8f); Ball("UpLeg_R", new Vector3(.09f, .36f, 0), .12f, .8f); shield = Ball("LoArm_L", new Vector3(-.33f, .62f, .24f), .30f, .12f, false, "shield"); }
        protected override void Think(float dt)
        {
            guard = Mathf.Max(0, guard - dt * maxHp * .05f); if (SpawnThink() || StunThink() || RockThink()) return; var p = Tgt; if (p == null) return;
            if (state == ES.Move) { float r = Dist; if (r > 1.75f * scale) { if (Chase(d.speed * Spd * (r > 5 ? 1.35f : 1), dt)) return; } else { var t = To(p).normalized; Face(t, dt); if (cool > 0) Go(Vector3.Cross(Vector3.up, t) * (id % 2 == 0 ? 1 : -1) - (r < 1.15f ? t : Vector3.zero), d.speed * .5f, dt, false); } if (r < 2.1f * scale && p.Feet.y - pos.y < 1.2f && May()) Set(ES.Wind, r < 1.2f && U.P(.55f) ? 1 : 0); }
            else if (state == ES.Wind) { if (T < W * .8f) Face(To(p), dt, .8f); if (T > W) Set(ES.Act, sub, p.Chest); }
            else if (state == ES.Act) { World.MoveFoe(ref pos, Fwd * ((sub == 1 ? 4.6f : 1.6f) * Mathf.Clamp01(1 - T / .26f) * dt), radius, false, false); if (T > .34f) { if (sub == 1 && U.P(.5f)) Set(ES.Wind, 0); else Set(ES.Recover, sub); } } else if (T > (sub == 1 ? .45f : .95f)) { cool = U.R(.7f, 1.7f); Set(ES.Move); }
        }
        public override void PartTouched(Part q, float dmg) { if (q.tag == "shield") { Snd.Play("parry", q.P, .8f, .8f); Fx.Number(q.P + Vector3.up * .3f, "BLOCK", new Color(.75f, .85f, 1), .9f); Net.ToHost(Net.Begin(Ev.Status).I(id).B(3).F(dmg / q.mul)); } }
        public override void PartHit(int i, float dmg) { guard += dmg; if (guard > maxHp * .55f) Open(); }
        void Open() { guard = 0; stunFor = 2.4f; Set(ES.Stun, 1); }
        public override void Apply(HitInfo h, int from) { if (Block && !dead) { if (h.slam) { base.Apply(h, from); if (!dead) Open(); return; } if (h.dmg < maxHp * .16f) h.stun = 0; } base.Apply(h, from); }
        protected override void Enter() { base.Enter(); if (state == ES.Wind) Snd.Play("armor", Center, .6f, 1.1f); if (state == ES.Act) Snd.Play("swing_heavy", Center, .8f, sub == 1 ? .8f : 1.05f); if (state == ES.Stun && sub == 1) { Snd.Play("bone_break", Center, .8f, .8f); Fx.Burst(Fx.T.Spark, shield.P, 16, 3.5f, .07f, .5f, new Color(1, .85f, .5f)); Fx.Number(Center + Vector3.up * .5f, "GUARD BROKEN!", new Color(1, .85f, .3f), 1.1f); } }
        protected override void Shared(float dt) { shield.off = !Block; if (state == ES.Wind && sub == 0 && Once(W - .27f, dt)) Glint("Head", new Vector3(.3f, .5f, .3f)); if (state != ES.Act) return; if (sub == 1) { if (T > .02f && T < .24f) Bite(pos + Vector3.up * .6f * scale + Fwd * .5f * scale, .36f * scale, .6f, 7); } else if (sub == 0 && T > .06f && T < .22f) { if (!Bite(pos + Vector3.up * .6f * scale + Fwd * 1.35f * scale, .42f * scale, 1, 3)) Bite(pos + Vector3.up * .7f * scale + Fwd * .75f * scale, .34f * scale, 1, 3); if (Once(.13f, dt)) { Fx.Dust(pos + Fwd * 1.5f * scale, 6, .6f, new Color(.7f, .75f, .9f, .4f)); Snd.Play("hit_rock", pos + Fwd * 1.5f, .6f); } } }
        protected override void Anim(float dt)
        {
            float w = Mathf.Sin(phase * 5.0f), run = Mathf.Clamp01(move / 1.1f), br = Mathf.Sin(Time.time * 2 + wob), ur = -14 - w * 10 * run, lr = 14 + w * 8 * run, chx = 4 + br, chy = w * 5 * run, hy = 0; blk = Mathf.MoveTowards(blk, Block ? 1 : 0, dt * 6); float ulx = -32 * blk, ulz = 24 * blk, lla = 30 * blk;
            if (state == ES.Wind && sub == 0) { float k = U.Smooth(0, W * .6f, T); ur = Mathf.Lerp(ur, -128, k); lr = Mathf.Lerp(lr, 96, k) + Mathf.Sin(T * 50) * 1.5f * k; chy = Mathf.Lerp(chy, 24, k); chx = Mathf.Lerp(chx, -12, k); }
            else if (state == ES.Act && sub == 0) { float k = U.Smooth(0, .13f, T); ur = Mathf.Lerp(-128, -62, k); lr = Mathf.Lerp(96, 158, k); chy = Mathf.Lerp(24, -26, k); chx = Mathf.Lerp(-12, 26, k); }
            else if (state == ES.Recover && sub == 0) { float k = U.Smooth(.35f, .9f, T); ur = Mathf.Lerp(-62, ur, k); lr = Mathf.Lerp(158, lr, k); chy = Mathf.Lerp(-26, chy, k); chx = Mathf.Lerp(26, chx, k); }
            else if (state == ES.Wind && sub == 1) { float k = U.Smooth(0, W * .7f, T); chy = 26 * k; chx = 12 * k; ulx = Mathf.Lerp(ulx, -8, k); } else if (state == ES.Act && sub == 1) { float k = U.Smooth(0, .10f, T); chy = Mathf.Lerp(26, -14, k); chx = 18; ulx = Mathf.Lerp(-8, -74, k); lla = Mathf.Lerp(30, 66, k); }
            else if (state == ES.Stun) { chx = 24 + Mathf.Sin(T * 8) * 6; hy = Mathf.Sin(T * 11) * 26; ur = 16; lr = 10; ulx = 14; ulz = -24; lla = 0; }
            B("Body").Pos(new Vector3(0, Mathf.Abs(Mathf.Cos(phase * 5)) * .03f * run - (state == ES.Stun ? .05f : 0), 0)); B("Chest").Rot(chx, chy, 0); B("Head").Rot(-chx * .6f, -chy * .8f + hy, br * 2); B("UpArm_R").Rot(ur, 0, 4); B("LoArm_R").Rot(lr); B("UpArm_L").Rot(ulx + w * 6 * run, 0, ulz); B("LoArm_L").Rot(lla, 0, -ulz * .7f); float lg = state == ES.Act ? 1 : 0; B("UpLeg_L").Rot(w * 32 * run - lg * 26); B("UpLeg_R").Rot(-w * 32 * run + lg * 20); B("LoLeg_L").Rot(Mathf.Max(0, -w) * 44 * run + lg * 12); B("LoLeg_R").Rot(Mathf.Max(0, w) * 44 * run + lg * 16);
        }
    }

    /// <summary>Ice spirit. Floats around, throws icicles you can slap back and freezes the floor when you get too close. Hates fire.</summary>
    public sealed class Wisp : Enemy
    {
        int shots; float W => (sub == 1 ? .95f : .75f) / Spd; protected override string DieSound => "ice_hit"; protected override Vector3 VisOff => Vector3.up * (-.50f * scale + Mathf.Sin(Time.time * 2.1f + wob) * .06f); public override Vector3 Center => pos; public override bool ParryOpen => state == ES.Wind && T > W - .16f;
        protected override void Setup() { Ball("Body", new Vector3(0, .50f, 0), .22f); Ball("Head", new Vector3(0, .72f, 0), .16f, 1.3f); }
        protected override void Think(float dt)
        {
            var p = Tgt; if (state == ES.Spawn) { pos.y = Mathf.MoveTowards(pos.y, 1.05f, dt); if (T > .85f) Set(ES.Move); return; } if (StunThink()) { pos.y = Mathf.MoveTowards(pos.y, .5f, dt * 1.6f); return; } if (p == null) return; pos.y = Mathf.MoveTowards(pos.y, Mathf.Clamp(p.head.y + .30f, .8f, 2.6f), dt * .9f);
            if (state == ES.Move) { var to = To(p); float r = to.magnitude; var t = to / Mathf.Max(.1f, r); bool see = World.Sees(pos, p.Chest); var side = Vector3.Cross(Vector3.up, t) * Mathf.Sign(Mathf.Sin(Net.Clock * .5f + wob)); if (r > 6 || !see) Go(World.Flow(pos, p.Feet), d.speed * Spd, dt, false); else Go((r < 3.2f ? -t : Vector3.zero) + side, d.speed * .75f * Spd, dt, false); Face(to, dt); if (r < 2.1f && May()) Set(ES.Wind, 1); else if (see && r < 10 && May(false)) Set(ES.Wind, 0); }
            else if (state == ES.Wind) { Face(To(p), dt); if (T > W) { shots = 0; Set(ES.Act, sub); } }
            else if (state == ES.Act) { Face(To(p), dt); if (sub == 0) { int n = 3 + (elite != El.None ? 2 : 0); if (shots < n && T > shots * .20f) { var o = pos + Fwd * .35f + Vector3.up * .15f; var v = (p.Chest + p.vel.Flat() * .15f * shots - o).normalized; v = Quaternion.Euler(0, (shots % 3 - 1) * 7, 0) * v; Proj.Fire(PK.Shard2, o, v * 7.2f, d.dmg * dmgMul, 0, 0, 0, -1); Snd.Play("ice_cast", o, .55f, 1.3f); shots++; } if (T > n * .20f + .3f) { cool = U.R(1.6f, 2.8f) / Spd; Set(ES.Move); } } else if (T > .6f) { cool = U.R(1.4f, 2.4f); Set(ES.Move); } }
        }
        public override void Apply(HitInfo h, int from) { if (h.burn > 0) h.dmg *= 1.4f; h.chill = 0; base.Apply(h, from); }
        protected override void Enter() { base.Enter(); if (state == ES.Wind) { Snd.Play("ice_cast", pos, .7f, .8f); if (sub == 1) Fx.Warn(pos.WithY(World.GroundY(pos)), 1.9f * scale, d.col, W); } if (state == ES.Act && sub == 1) { var c = pos.WithY(World.GroundY(pos)); Fx.Shock(c, 1.9f * scale, d.col, .4f, .9f); Fx.Burst(Fx.T.Glow, c + Vector3.up * .3f, 26, 3.5f, .18f, .6f, d.col); Snd.Play("ice_hit", c, 1, .8f); var me = Player.Me; if (me != null && !me.down && (Rig.I.Feet - c).Flat().magnitude < 1.9f * scale && Rig.I.Feet.y - c.y < 1.1f) { me.Hurt(d.dmg * dmgMul, pos, 3, this); Rig.I.speedMul = .5f; HUD.slowUntil = Time.time + 2.2f; } } }
        protected override void Shared(float dt) { if (state == ES.Wind && Once(W * .72f, dt)) Glint("Head", Vector3.up * .3f); if (U.P(dt * 9)) Fx.Emit(Fx.T.Glow, pos + Random.insideUnitSphere * .3f * scale - Vector3.up * .2f, Vector3.down * .3f, .08f, .8f, d.col); }
        protected override void Died(HitInfo h) { Fx.Burst(Fx.T.Spark, pos, 26, 4, .07f, .6f, d.col); base.Died(h); }
        protected override void Anim(float dt) { float b = Mathf.Sin(Time.time * 2.4f + wob), up = state == ES.Wind ? U.Smooth(0, W * .6f, T) : state == ES.Act ? 1 : 0; B("Ring").Rot(8 * b, Time.time * (70 + 380 * up) + wob * 40, 6 * b); B("Tail").Rot(b * 12 - move * 14, 0, Mathf.Sin(Time.time * 1.6f + wob) * 12); B("Body").Rot(move * 6 - up * 10, 0, state == ES.Stun ? Mathf.Sin(T * 13) * 20 : b * 3); B("Head").Rot(-up * 10, Mathf.Sin(Time.time * 1.1f) * 8, 0); B("Hand_L").Pos(new Vector3(-.03f - .05f * up, .03f * b + up * .26f, up * .08f)); B("Hand_R").Pos(new Vector3(.03f + .05f * up, -.03f * b + up * .26f, up * .08f)); }
    }

    /// <summary>Banana Thief. Grabs some of your bananas and runs for it. Catch him to get everything back and more.</summary>
    public sealed class Thief : Enemy
    {
        int loot; bool got, away; float hop, turnAt; Vector3 run; protected override string DieSound => "poof"; protected override void Setup() { Ball("Body", new Vector3(0, .34f, 0), .21f); Ball("Head", new Vector3(0, .60f, .02f), .18f, 1.2f); }
        protected override void Think(float dt)
        {
            if (SpawnThink() || StunThink()) return; var p = Tgt; if (p == null) return;
            if (state == ES.Move) { var f = World.Flow(pos, p.Feet); if (f == Vector3.zero) f = To(p).normalized; Go(f, d.speed * Spd, dt); if (Dist < 1.25f && p.Feet.y - pos.y < .9f) Set(ES.Act, 0); else if (T > 16) Set(ES.Recover, 1); }
            else if (state == ES.Act) { Go(To(p).normalized, d.speed * 1.25f * Spd, dt); if (got) Set(ES.Recover, 1); else if (T > .55f) { Set(ES.Recover, 0); } }
            else if (state == ES.Recover) { if (sub == 0) { if (T > .7f) Set(ES.Move); return; } if (Time.time > turnAt) { turnAt = Time.time + .28f; float best = -99; for (int i = 0; i < 12; i++) { var v = U.OnCircle(i * .5236f + wob, 1); var q = pos + v * 1.6f; if ((World.Clamp(q, radius) - q).Flat().magnitude > .25f) continue; float s = Vector3.Dot(v, run) * .7f; foreach (var pl in Player.All) if (!pl.down) s += Mathf.Min(6, (q - pl.Feet).Flat().magnitude) * .9f; if (s > best) { best = s; run = v; } } } Go(run, d.speed * 1.12f * Spd, dt); if (T > 13) { Net.All(Tell(2)); Die(new HitInfo { by = Net.me, dir = Vector3.up, back = true }); } }
        }
        public override void Msg(int code, Buf b) { if (code == 1) { loot += b.S(); got = true; Snd.Play("laugh", Center, 1); Fx.Number(Center + Vector3.up * .5f, "HEE HEE!", new Color(1, .85f, .3f), 1.1f); Loot3(); } else if (code == 2) { away = true; UI.Toast("THE THIEF GOT AWAY", "", 2, new Color(1, .7f, .5f)); Snd.Play("laugh", Center, 1, 1.15f); } }
        void Loot3() { for (int i = 0; i < 6; i++) Fx.Emit(Fx.T.Star, Center + Random.insideUnitSphere * .3f, Vector3.up * U.R(.5f, 1.5f), .14f, .6f, new Color(1, .85f, .3f)); }
        protected override void Enter() { base.Enter(); if (state == ES.Act) Snd.Play("swing", Center, .8f, 1.3f); if (state == ES.Recover && sub == 1) run = (pos - (Tgt != null ? Tgt.Feet : pos + Vector3.back)).Flat().normalized; }
        protected override void Shared(float dt) { if (state == ES.Act && T > .05f && !struck) { var me = Player.Me; if (me != null && !me.down && (U.SegClosest(Rig.I.Feet, me.head, Center) - Center).magnitude < .42f * scale + Rig.BodyR) { struck = true; int n = Mathf.Min(Me.bananas, 6 + 2 * Run.floor + Me.bananas / 6); if (n > 0) { Me.bananas -= n; Fx.Number(me.head + Rig.I.Flat * .5f, "-" + n, new Color(1, .6f, .3f), 1.2f); HUD.Pulse(new Color(1, .7f, .2f), .5f); UI.Toast("STOP, THIEF!", "He took " + n + " bananas. Catch him!", 2.4f, new Color(1, .8f, .3f)); } Net.All(Tell(1).S(n)); } } if (state == ES.Recover && sub == 1 && U.P(dt * 5)) Fx.Emit(Fx.T.Star, pos + Vector3.up * .4f, Vector3.up * .3f, .12f, .6f, new Color(1, .85f, .3f)); if (move > 1.5f) { hop -= dt * move; if (hop < 0) { hop = 1.1f; Snd.Play("palm", pos, .2f, 1.7f); } } }
        protected override void Died(HitInfo h) { if (!away && !h.back) { Loot.Bananas(Center, loot + 6 + Run.floor); Save.D.thieves++; Save.Dirty(); Feat.Check(); UI.Toast("THIEF CAUGHT!", "", 1.8f, new Color(.7f, 1, .6f)); Snd.Ui("golden", .6f); if (U.P(.35f * Events.GearLuck)) Rewards.GearStand(World.Free(World.At(pos), pos), Rewards.RollGear(1.2f), World.At(pos)); } base.Died(h); }
        protected override void Anim(float dt) { float w = Mathf.Sin(phase * 6.2f), r = Mathf.Clamp01(move / 2), b = Mathf.Sin(Time.time * 3 + wob); float ar = state == ES.Act ? -95 : -w * 48 * r; B("Body").Rot(12 * r + (state == ES.Stun ? Mathf.Sin(T * 14) * 14 : 0), 0, w * 5 * r); B("Body").Pos(Vector3.up * Mathf.Abs(w) * .06f * r); B("Head").Rot(-10 * r, state == ES.Recover && sub == 1 ? Mathf.Sin(Time.time * 4) * 40 : b * 6, 0); B("Sack").Rot(w * 7 * r, 0, b * 4); float sk = 1 + Mathf.Min(.35f, loot * .012f); B("Sack").Scale(sk, sk, sk); B("Arm_L").Rot(state == ES.Act ? ar : -ar); B("Arm_R").Rot(ar); B("Leg_L").Rot(w * 56 * r); B("Leg_R").Rot(-w * 56 * r); B("Tail1").Rot(b * 8 - 14 * r, w * 12 * r, 0); B("Tail2").Rot(b * 14 - 20 * r, w * 16 * r, 0); }
    }

    /// <summary>Swamp Brute. Slow and very strong. Pounds the floor, swipes with his long arms and gets angry near the end.</summary>
    public sealed class Brute : Enemy
    {
        protected override HitShape Claw => sub == 0 ? null : Shape; // his pound hits everybody inside the ring on the floor
        bool mad; float stepT; float W => (sub == 1 ? .72f : 1.0f) / Spd / (mad ? 1.25f : 1); public override bool ParryOpen => sub == 1 && (state == ES.Wind && T > W - .24f || state == ES.Act && T < .10f); protected override string DieSound => "growl";
        protected override void Setup() { Ball("Head", new Vector3(0, 1.32f, .20f), .24f, 1.3f); Ball("Chest", new Vector3(0, 1.05f, -.05f), .36f); Ball("Body", new Vector3(0, .66f, 0), .32f, 1.1f); Ball("LoArm_L", new Vector3(-.60f, .45f, .10f), .17f, .7f); Ball("LoArm_R", new Vector3(.60f, .45f, .10f), .17f, .7f); }
        protected override void Think(float dt)
        {
            if (SpawnThink() || StunThink() || RockThink()) return; var p = Tgt; if (p == null) return; if (!mad && Hp01 < .4f) { mad = true; Net.All(Tell(1)); }
            if (state == ES.Move) { float r = Dist; if (r > 1.5f * scale) { if (Chase(d.speed * Spd * (mad ? 1.7f : r > 5 ? 1.35f : 1), dt)) return; } else Face(To(p), dt); if (r < 1.95f * scale && p.Feet.y - pos.y < 1.3f && Vector3.Angle(Fwd, To(p)) < 50 && May()) Set(ES.Wind, U.P(.5f) ? 1 : 0, pos + Fwd * 1.15f * scale); }
            else if (state == ES.Wind) { if (T < W * .7f) { Face(To(p), dt, .7f); aim = pos + Fwd * Mathf.Clamp(Dist, .9f, 1.5f) * scale; } if (T > W) Set(ES.Act, sub, aim); }
            else if (state == ES.Act) { if (sub == 0 && T > .13f && !hit) { hit = true; if (Run.floor >= 3 || elite != El.None) Proj.Fire(PK.Wave, new Vector3(aim.x, .02f, aim.z), new Vector3(5.6f, 0, 0), d.dmg * dmgMul * .6f, 0, 62, 0, -1); } if (T > .42f) Set(ES.Recover, sub, aim); } else if (T > (sub == 0 ? 1.15f : .7f) / (mad ? 1.3f : 1)) { cool = U.R(.5f, 1.4f) / (mad ? 1.6f : 1); Set(ES.Move); }
        }
        bool hit; public override void Msg(int code, Buf b) { mad = true; Snd.Play("growl", Center, 1, 1.15f); Fx.Burst(Fx.T.Smoke, Center + Vector3.up * .6f, 8, 1.5f, .3f, .7f, new Color(1, .5f, .4f, .5f)); }
        protected override void Enter() { base.Enter(); hit = false; if (state == ES.Wind) { Snd.Play("growl", Center, .7f); if (sub == 0) Fx.Warn(aim, 1.25f * scale, new Color(1, .45f, .2f), W + .1f); } if (state == ES.Act && sub == 1) Snd.Play("swing_heavy", Center, .9f, .75f); }
        protected override void Shared(float dt)
        {
            if (state == ES.Wind && Once(W - .25f, dt)) Glint("Head", new Vector3(0, .3f, .2f)); if (state == ES.Act && sub == 0 && Once(.13f, dt)) { Fx.Shock(aim, 1.5f * scale, new Color(.8f, .9f, .4f), .35f, .6f); Fx.Dust(aim, 10, 1.2f, new Color(.5f, .5f, .35f, .5f)); Fx.Chunks("rock_c", Res.Char("Props"), aim + Vector3.up * .1f, 5, 3, .4f); Snd.Play("stomp", aim, .9f); struck = false; Bite(aim + Vector3.up * .15f, 1.0f * scale, 1.15f, 5); } if (state == ES.Act && sub == 1 && T > .05f && T < .30f) if (!Bite(B("LoArm_R").t.TransformPoint(Vector3.zero) + Fwd * .3f * scale, .42f * scale, 1, 6)) Bite(pos + Vector3.up * .5f + Fwd * .8f * scale, .42f * scale, 1, 6);
            if (move > .3f) { stepT -= dt * (mad ? 1.6f : 1); if (stepT < 0) { stepT = .55f; Snd.Play("stomp", pos, .28f, 1.5f); } }
        }
        protected override Color Extra(Color c) => mad ? Color.Lerp(c, new Color(1, .25f, .1f, .35f), .5f + .4f * Mathf.Sin(Time.time * 9)) : c;
        protected override void Anim(float dt)
        {
            float w = Mathf.Sin(phase * 4.2f), r = Mathf.Clamp01(move / .8f), br = Mathf.Sin(Time.time * 1.9f + wob), al = -14 + w * 24 * r, ar = -14 - w * 24 * r, el = -14, er = -14, cx = 10 + br * 2, cy = w * 8 * r, jaw = 6 + br * 4, az = 0, hx = 0;
            if (state == ES.Wind && sub == 0) { float k = U.Smooth(0, W * .65f, T); al = ar = Mathf.Lerp(al, -172, k); el = er = Mathf.Lerp(el, -18, k); cx = Mathf.Lerp(cx, -16, k); jaw = 26 * k; } else if (state == ES.Act && sub == 0) { float k = U.Smooth(0, .13f, T); al = ar = Mathf.Lerp(-172, -52, k); el = er = Mathf.Lerp(-18, -6, k); cx = Mathf.Lerp(-16, 46, k); jaw = 30; } else if (state == ES.Recover && sub == 0) { float k = U.Smooth(.5f, 1.1f, T); al = Mathf.Lerp(-52, al, k); ar = Mathf.Lerp(-52, ar, k); cx = Mathf.Lerp(46, cx, k); }
            else if (state == ES.Wind && sub == 1) { float k = U.Smooth(0, W * .6f, T); ar = Mathf.Lerp(ar, -70, k); az = 62 * k; er = Mathf.Lerp(er, -30, k); cy = Mathf.Lerp(cy, 48, k); jaw = 20 * k; } else if (state == ES.Act && sub == 1) { float k = U.Smooth(0, .28f, T); ar = -78; az = Mathf.Lerp(62, -18, k); er = -8; cy = Mathf.Lerp(48, -56, k); cx = 18; jaw = 30; } else if (state == ES.Stun) { cx = 26 + Mathf.Sin(T * 7) * 6; hx = Mathf.Sin(T * 10) * 22; al = ar = 10; jaw = 24; }
            B("Body").Pos(new Vector3(0, Mathf.Abs(w) * .05f * r, 0)); B("Body").Rot(0, 0, w * 5 * r); B("Chest").Rot(cx, cy, 0); B("Head").Rot(-cx * .6f, -cy * .7f + hx, br * 3); B("Jaw").Rot(jaw); B("UpArm_L").Rot(al, 0, -4); B("LoArm_L").Rot(el); B("UpArm_R").Rot(ar, 0, 4 + az); B("LoArm_R").Rot(er); B("UpLeg_L").Rot(w * 30 * r); B("UpLeg_R").Rot(-w * 30 * r); B("LoLeg_L").Rot(Mathf.Max(0, -w) * 34 * r); B("LoLeg_R").Rot(Mathf.Max(0, w) * 34 * r);
        }
    }

    /// <summary>Velvet Widow, queen of the Crystal Deep. Smash her legs: when three are broken she falls down and her soft body is open.</summary>
    public sealed class Widow : BossBase
    {
        sealed class Leg { public Bone a, b; public Vector3 rest, toe, at, from, to; public float t = 1, hurt; public bool off, left; public int row; public readonly List<Part> parts = new List<Part>(); }
        readonly Leg[] leg = new Leg[8]; Part head, belly; float y, drop, low, headY; bool init; Vector3 from; readonly List<(Vector3 p, float at)> fall = new List<(Vector3, float)>(); int stabs, side = 1; float sideAt; float Wd => (sub == 1 ? .72f : sub == 2 ? .70f : sub == 3 ? .95f : sub == 5 ? .72f : 1.15f) / Quick;
        static readonly Vector3[] knee = { new Vector3(-.73f, 1.98f, .74f), new Vector3(-1.01f, 2.12f, .34f), new Vector3(-1.01f, 2.10f, -.34f), new Vector3(-.73f, 1.96f, -.92f) }, foot = { new Vector3(-1.34f, 0, 1.62f), new Vector3(-1.68f, 0, .62f), new Vector3(-1.66f, 0, -.70f), new Vector3(-1.28f, 0, -1.72f) };
        public override Vector3 Center => pos + Vector3.up * ((1.40f - .55f * low) * scale + y); public override Vector3 AimPoint => state == ES.Stun ? belly.P : head.P; public override float Bound => 2.6f * scale; protected override bool OwnsMotion => state == ES.Act && sub == 3; protected override Vector3 VisOff => Vector3.up * (y + drop); static Vector3 Mir(Vector3 v, bool l) => l ? v : new Vector3(-v.x, v.y, v.z);
        protected override void Setup()
        {
            head = Ball("Head", new Vector3(0, 1.32f, .66f), .36f, 1.15f); belly = Ball("Abdomen", new Vector3(0, 1.72f, -1.05f), .78f, .75f); Ball("Body", new Vector3(0, 1.32f, 0), .42f, .8f);
            for (int i = 0; i < 8; i++) { bool l = i < 4; int r = i % 4; string s = (r + 1) + (l ? "_L" : "_R"); var g = leg[i] = new Leg { a = B("LegA" + s), b = B("LegB" + s), rest = Mir(foot[r], l), left = l, row = r }; var k = Mir(knee[r], l); g.toe = g.b.t.InverseTransformPoint(root.TransformPoint(g.rest)); g.parts.Add(Ball("LegB" + s, Vector3.Lerp(k, g.rest, .38f), .19f, .6f, false, "leg" + i)); g.parts.Add(Ball("LegB" + s, Vector3.Lerp(k, g.rest, .60f), .19f, .6f, false, "leg" + i)); g.parts.Add(Ball("LegB" + s, Vector3.Lerp(k, g.rest, .82f), .17f, .6f, false, "leg" + i)); g.parts.Add(Ball("LegB" + s, k, .22f, 1.2f, true, "leg" + i)); }
        }
        protected override void Entered() { if (state == ES.Spawn) { drop = 7; Snd.Play("spider", pos, 1, .5f); Fx.Warn(pos, 2.4f, d.col, 1.1f); } }
        Vector3 Stab(Vector3 t, float max) { var v = (t - pos).Flat(); float m = v.magnitude; return pos + (m < .1f ? Fwd : v / m) * Mathf.Clamp(m, 1.2f * scale, max * scale); }
        protected override void Think(float dt)
        {
            var p = Tgt; if (state == ES.Spawn) { if (T > 2.6f) Set(ES.Move); return; } if (state == ES.Stun) { if (T > stunFor) { Net.All(Tell(3)); cool = .3f; Set(ES.Move); } return; } if (p == null) return;
            if (state == ES.Move)
            {
                float r = Dist; var t = To(p).normalized; if (Time.time > sideAt) { sideAt = Time.time + U.R(1.5f, 3.5f); side = -side; } var s = Vector3.Cross(Vector3.up, t) * side; float sp = d.speed * Quick * (1 - .12f * Broken); if (Go((r > 3.5f * scale ? t + s * .3f : r < 2.1f * scale ? s - t * .8f : s * .7f).normalized, sp * (r > 3.5f * scale ? 1 : .6f), dt, false)) side = -side; Face(To(p), dt); if (cool > 0) return; bool close = r < 3.5f * scale;
                int a = close ? Pick((1, 4), (5, 2), (2, 1.1f), (3, 1), (4, .5f)) : Pick((2, 3), (3, 2.6f), (4, 1), (6, phase2 > 0 ? 2 : 0)); if (a == 4 && Alive > 4) a = 2; stabs = 1 + phase2 + (Run.floor >= 3 ? 1 : 0); Set(ES.Wind, a, Stab(p.Feet, 3));
            }
            else if (state == ES.Wind)
            {
                if (T < Wd * .75f) { Face(To(p), dt, 1.4f); if (sub == 3) aim = World.Clamp(p.Feet + p.vel.Flat() * .35f, 1.5f); else aim = Stab(p.Feet + p.vel.Flat() * .2f, 3); } if (T < Wd) return;
                if (sub == 4) { Minions(2 + phase2 + Player.All.Count / 2, EK.Skitter); Set(ES.Recover, 4); }
                else if (sub == 6) { foreach (var q in Up) for (int i = 0; i < 4 + phase2; i++) { var o = World.Clamp(q.Feet + (i == 0 ? q.vel.Flat() * .6f : U.OnCircle(U.R(0, 6.3f), U.R(1.1f, 3.4f))), .5f); Net.All(Tell(4).V(o).F(.85f + i * .13f)); } Set(ES.Recover, 6); }
                else { Set(ES.Act, sub, sub == 2 ? p.Chest : aim); if (sub == 2) foreach (var q in Up) for (int i = -1; i <= 1; i++) { var o = head.P + Fwd * .45f * scale; var t = q.Chest + q.vel.Flat() * .25f + Vector3.Cross(Vector3.up, (q.Chest - o).normalized) * i * 1.0f; Proj.Fire(PK.Web, o, U.Lob(o, t, Mathf.Clamp((t - o).magnitude / 9.5f, .35f, 1.1f), 5), d.dmg * .45f * dmgMul, 0, 0, 0, -1); } }
            }
            else if (state == ES.Act)
            {
                if (sub == 1) { if (T > .36f) { if (stabs-- > 0) { Set(ES.Wind, 1, Stab(p.Feet, 3)); t0 -= Wd * .5f; } else Set(ES.Recover, 1); } }
                else if (sub == 3) { if (T > .80f) { Ring(pos, 6.4f, phase2 > 0 ? 9 : 7, .8f); Set(ES.Recover, 3); } } else if (T > (sub == 5 ? .62f : .45f)) Set(ES.Recover, sub);
            }
            else if (T > (sub == 3 ? 1.5f : sub == 1 ? 1.0f : .7f) / Mathf.Sqrt(Quick)) { cool = U.R(.4f, 1.1f) / Quick; Set(ES.Move); }
        }
        int Broken { get { int n = 0; foreach (var l in leg) if (l.off) n++; return n; } }
        public override void OnParry() { }
        public override void PartTouched(Part q, float dmg) { if (q.tag != null && q.tag.StartsWith("leg")) Net.ToHost(Net.Begin(Ev.Status).I(id).B(3 + (q.tag[3] - '0')).F(dmg)); }
        public override void PartHit(int i, float dmg) { if (dead || i >= 8 || leg[i].off || state == ES.Stun) return; leg[i].hurt += dmg; if (leg[i].hurt < maxHp * .032f) return; leg[i].hurt = 0; Net.All(Tell(2).B(i)); if (Broken >= 3) { stunFor = 5.2f; Set(ES.Stun); } }
        protected override void CheckPhase(float before) { if (phase2 == 0 && Hp01 < .5f) { phase2 = 1; Net.All(Tell(1)); if (state != ES.Stun) Set(ES.Wind, 6); } }
        public override void Msg(int code, Buf b)
        {
            if (code == 1) { phase2 = 1; Snd.Play("roar_worm", Center, 1, 1.5f); } else if (code == 2) { int i = b.B(); if (i > 7) return; var l = leg[i]; l.off = true; foreach (var q in l.parts) q.off = true; var c = l.parts[1].P; Snd.Play("bone_break", c, 1, .8f); Fx.Burst(Fx.T.Glow, c, 18, 3, .2f, .7f, new Color(1, .6f, .95f)); Fx.Chunks("p_shard", Res.Char("Items"), c, 8, 3.5f, 1); Fx.Number(c + Vector3.up * .3f, "CRACK!", new Color(1, .8f, .4f), 1.2f); }
            else if (code == 3) { foreach (var l in leg) { l.off = false; l.hurt = 0; foreach (var q in l.parts) q.off = false; } } else if (code == 4) { var p = b.V(); float t = b.F(); Fx.Warn(p, .85f, new Color(1, .5f, .95f), t); fall.Add((p, Time.time + t)); }
        }
        public override void Apply(HitInfo h, int from) { if (state == ES.Stun) h.dmg *= 1.3f; base.Apply(h, from); }
        protected override void Enter()
        {
            base.Enter(); if (state == ES.Wind) { if (sub == 1) Fx.Warn(aim, .8f, new Color(1, .4f, .6f), Wd + .1f); else if (sub == 5) Fx.Warn(pos, 2.7f * scale, new Color(1, .4f, .6f), Wd); else if (sub == 4 || sub == 6) Snd.Play("roar_worm", pos, .9f, 1.5f); Snd.Play("skitter", pos, .9f, .6f); if (sub == 3) Snd.Play("spider", pos, 1, .6f); }
            if (state == ES.Act) { if (sub == 3) { from = pos; yaw = U.YawOf(aim - pos); Snd.Play("swing_heavy", pos, 1, .5f); Fx.Warn(aim, 2.0f * scale, new Color(1, .4f, .6f), .8f); } else if (sub == 5) Snd.Play("swing_heavy", pos, 1, .7f); else if (sub == 2) Snd.Play("spore_shoot", head.P, 1, .8f); }
            if (state == ES.Stun) { Snd.Play("roar_worm", pos, 1, 1.7f); Quake(pos, 2.6f, d.col); UI.Toast("SHE IS DOWN!", "Hit her soft body", 2.4f, d.col); }
        }
        protected override void Shared(float dt)
        {
            bool st = state == ES.Stun; belly.weak = head.weak = st; belly.mul = st ? 1.35f : .75f; head.mul = st ? 1.4f : 1.15f; if (state == ES.Spawn) { drop = Mathf.Max(0, 7 * (1 - Mathf.Pow(Mathf.Clamp01(T / 1.1f), 2))); if (Once(1.1f, dt)) Quake(pos, 3, d.col); } else drop = 0;
            if (state == ES.Act && sub == 1 && Once(.13f, dt)) { Fx.Shock(aim, .9f, new Color(1, .6f, .8f), .3f, .5f); Fx.Chunks("rock_c", Res.Char("Props"), aim, 4, 3, .3f); Snd.Play("spikes", aim, .9f, .8f); struck = false; Near01(aim, .78f, 1, 3); }
            if (state == ES.Act && sub == 5 && T > .12f && T < .5f) { var me = Rig.I.Feet; var v = (me - pos).Flat(); if (Vector3.Dot(v.normalized, Fwd) > -.35f && v.magnitude > .5f) Near01(pos, 2.55f * scale, 1.05f, 7); }
            if (state == ES.Act && sub == 3) { float k = Mathf.Clamp01(T / .78f); pos = Vector3.Lerp(from, aim, U.Smooth(0, 1, k)); y = Mathf.Sin(k * Mathf.PI) * 2.3f; if (Once(.76f, dt)) { Quake(pos, 2.8f, new Color(1, .6f, .9f)); struck = false; Near01(pos, 1.6f * scale, 1.2f, 6); } } else y = Mathf.MoveTowards(y, 0, dt * 8);
            for (int i = fall.Count - 1; i >= 0; i--) { var (p, at) = fall[i]; float left = at - Time.time; if (left < .30f && left > 0) Fx.Emit(Fx.T.Glow, p + Vector3.up * left * 14, Vector3.down * 9, .30f, .15f, new Color(1, .6f, 1)); if (left > 0) continue; fall.RemoveAt(i); Fx.Chunks("p_shard", Res.Char("Items"), p + Vector3.up * .2f, 7, 3.5f, 1.2f); Fx.Shock(p, .9f, new Color(1, .6f, 1), .3f, .7f); Snd.Play("ice_hit", p, .8f, .8f); var me = Player.Me; if (me != null && !me.down && (Rig.I.Feet - p).Flat().magnitude < .8f && Rig.I.Feet.y - p.y < 1.4f) me.Hurt(d.dmg * dmgMul * .8f, p, 2, this); }
        }
        protected override void Anim(float dt)
        {
            var q = Quaternion.Euler(0, yaw, 0); float br = Mathf.Sin(Time.time * 1.8f); bool st = state == ES.Stun, air = y > .15f || drop > .2f; low = Mathf.MoveTowards(low, st ? 1 : 0, dt * (st ? 4 : 1.6f)); float crouch = state == ES.Wind && sub == 3 ? U.Smooth(0, Wd * .8f, T) : 0; float bx = 0; if (state == ES.Wind && (sub == 1 || sub == 5)) bx = -14 * U.Smooth(0, Wd * .6f, T); else if (state == ES.Act && sub == 1) bx = 10; else if (state == ES.Wind && (sub == 4 || sub == 6)) bx = -20 * U.Smooth(0, .4f, T); if (state == ES.Act && sub == 2) bx = 8;
            B("Body").Pos(new Vector3(0, -.62f * low - .45f * crouch + br * .03f, 0)); B("Body").Rot(bx + 6 * low, state == ES.Act && sub == 5 ? Mathf.Lerp(50, -50, U.Smooth(.08f, .5f, T)) : 0, st ? Mathf.Sin(T * 3) * 4 : 0); B("Abdomen").Rot(-8 * crouch + br * 2.5f + (state == ES.Wind && sub == 4 ? Mathf.Sin(T * 30) * 5 : 0), Mathf.Sin(phase * 3) * 3, 0); var hd = Tgt != null ? Quaternion.Inverse(q) * (Tgt.head - (pos + Vector3.up * 1.35f * scale)) : Vector3.forward; headY = Mathf.Lerp(headY, Mathf.Clamp(U.YawOf(hd), -45, 45), U.Damp(5, dt)); B("Head").Rot(-bx + Mathf.Clamp(-hd.y * 14, -10, 24), headY, st ? Mathf.Sin(T * 9) * 12 : 0); float fg = (state == ES.Wind ? 26 : 8) + br * 5; B("Fang_L").Rot(-fg, 0, -fg * .4f); B("Fang_R").Rot(-fg, 0, fg * .4f);
            bool stepA = false, stepB = false; for (int i = 0; i < 8; i++) if (leg[i].t < 1) { if ((leg[i].row + (leg[i].left ? 0 : 1)) % 2 == 0) stepA = true; else stepB = true; }
            for (int i = 0; i < 8; i++)
            {
                var l = leg[i]; bool A = (l.row + (l.left ? 0 : 1)) % 2 == 0; var want = pos + q * (l.rest * (scale * (1 + .10f * low))) + vel.Flat() * .20f; want.y = 0; if (!init) l.at = want; if (air) { l.at = Vector3.Lerp(l.at, pos + VisOff + q * (l.rest * (scale * .82f)), U.Damp(16, dt)); l.t = 1; } else if (l.t >= 1) { if (l.at.y > .02f) l.at.y = Mathf.MoveTowards(l.at.y, 0, dt * 12); if ((l.at - want).Flat().magnitude > .48f * scale && !(A ? stepB : stepA)) { l.from = l.at; l.to = want + (want - l.at).Flat() * .25f; l.t = 0; } } if (l.t < 1) { l.t = Mathf.Min(1, l.t + dt / .16f); l.at = Vector3.Lerp(l.from, l.to, l.t) + Vector3.up * Mathf.Sin(l.t * Mathf.PI) * .34f * scale; if (l.t >= 1 && U.P(.35f)) Snd.Play("skitter", l.at, .18f, .7f); }
                var g = l.at; if (l.off) g = pos + q * (l.rest * (scale * .55f)) + Vector3.up * (.75f + .06f * Mathf.Sin(Time.time * 9 + i)) * scale;
                else if (l.row == 0 && state == ES.Wind && sub == 1) { bool mine = l.left == (stabs % 2 == 0); if (mine) g = Vector3.Lerp(g, pos + q * new Vector3(l.left ? -.5f : .5f, 2.7f, 1.5f) * scale, U.Smooth(0, Wd * .6f, T)); } else if (l.row == 0 && state == ES.Act && sub == 1) { bool mine = l.left == (stabs % 2 == 0); if (mine) g = Vector3.Lerp(pos + q * new Vector3(l.left ? -.5f : .5f, 2.7f, 1.5f) * scale, aim, U.Smooth(0, .13f, T)); }
                else if (l.row == 0 && state == ES.Wind && sub == 5) g = Vector3.Lerp(g, pos + q * new Vector3(l.left ? .6f : 2.2f, 1.0f, l.left ? 2.0f : .5f) * scale, U.Smooth(0, Wd * .6f, T)); else if (l.row == 0 && state == ES.Act && sub == 5) { float a = Mathf.Lerp(95, -95, U.Smooth(.08f, .5f, T)) + (l.left ? -28 : 0); g = pos + q * Quaternion.Euler(0, a, 0) * new Vector3(0, .5f, 2.4f) * scale; } else if (l.row == 0 && state == ES.Wind && (sub == 4 || sub == 6)) g = Vector3.Lerp(g, pos + q * new Vector3(l.left ? -1.5f : 1.5f, 2.6f, 1.3f) * scale, U.Smooth(0, .4f, T));
                Reach(l.a, l.b, l.toe, g, Vector3.up + q * new Vector3(l.left ? -.45f : .45f, 0, 0));
            }
            init = true; mat.SetColor(P.Glow, Color.white * (st ? 1.7f + Mathf.Sin(Time.time * 10) * .6f : state == ES.Wind ? 1.35f : 1));
        }
        protected override Color Extra(Color c) => state == ES.Stun ? Color.Lerp(c, new Color(1, .7f, 1, .25f), .5f + .5f * Mathf.Sin(Time.time * 8)) : c;
        protected override string DieSound => "roar_worm";
    }
}
