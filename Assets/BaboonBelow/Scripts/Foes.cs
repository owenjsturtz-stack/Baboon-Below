using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Bouncy slime. Hops at you, squashes down, then leaps. Big ones split in two.</summary>
    public sealed class Gloop : Enemy
    {
        float y; Vector3 from; protected override void Setup() { Ball("Body", new Vector3(0, .22f, 0), .33f); } protected override string DieSound => "gloop_die"; protected override Vector3 VisOff => Vector3.up * y; public override Vector3 Center => pos + Vector3.up * (.25f * scale + y); protected override bool OwnsMotion => state == ES.Act;
        public override bool ParryOpen => state == ES.Act && T < .2f || state == ES.Wind && T > .34f / Spd; float W => .52f / Spd;
        protected override void Think(float dt)
        {
            if (SpawnThink() || StunThink() || RockThink()) return;
            if (state == ES.Move) { float c = Mathf.Repeat(Net.Clock * 1.25f * Spd + wob, 1); if (c < .55f) { if (Chase(d.speed * 1.7f * Spd, dt)) return; } else Face(To(Tgt), dt); if (Dist < 2.5f && May() && World.Sees(Center, Tgt.Chest)) Set(ES.Wind); }
            else if (state == ES.Wind) { Face(To(Tgt), dt); if (T > W) { var p = Tgt; var t = p == null ? pos + Fwd * 2 : p.Feet + p.vel.Flat() * .2f; var v = (t - pos).Flat(); Set(ES.Act, 0, World.Clamp(pos + Vector3.ClampMagnitude(v + v.normalized * .35f, 3.4f), radius)); } }
            else if (state == ES.Act) { if (T > .55f) Set(ES.Recover); } else if (T > .55f) { cool = U.R(.7f, 1.8f); Set(ES.Move); }
        }
        protected override void Enter() { base.Enter(); if (state == ES.Act && sub == 0) { from = pos; Snd.Play("gloop_hop", pos, .7f, .9f); yaw = U.YawOf(aim - pos); } if (state == ES.Wind) { if (sub == 0) Snd.Play("gloop_hop", pos, .3f, .6f); } if (state == ES.Recover) { squash = 1; Fx.Dust(pos, 4, .5f, new Color(.5f, .9f, .6f, .4f)); } }
        protected override void Shared(float dt)
        {
            if (state == ES.Act && sub == 0) { float k = Mathf.Clamp01(T / .5f); y = Mathf.Sin(k * Mathf.PI) * .85f; pos = Vector3.Lerp(from, aim, k); Bite(Center, .34f * scale); } else if (state == ES.Move) { float c = Mathf.Repeat(Net.Clock * 1.25f * Spd + wob, 1); y = c < .55f ? Mathf.Sin(c / .55f * Mathf.PI) * .26f : 0; } else y = Mathf.MoveTowards(y, 0, dt * 4); if (state == ES.Wind && Once(W * .65f, dt)) Glint("Top", Vector3.up * .1f);
        }
        protected override void Anim(float dt)
        {
            float c = Mathf.Repeat(Net.Clock * 1.25f * Spd + wob, 1), sq = Mathf.Sin(Time.time * 4 + wob) * .03f; if (state == ES.Move) sq += c < .55f ? .16f * Mathf.Sin(c / .55f * Mathf.PI) - .03f : -.22f * U.Bump((c - .55f) / .45f); if (state == ES.Wind) sq = -.34f * U.Smooth(0, W * .6f, T) + Mathf.Sin(T * 60) * .02f; if (state == ES.Act) sq = .28f * (1 - T / .5f); if (state == ES.Stun) sq = -.2f + Mathf.Sin(T * 18) * .05f; B("Body").Scale(1 - sq * .55f, 1 + sq, 1 - sq * .55f); B("Top").Rot(-Mathf.Clamp(move * 7, 0, 30) + Mathf.Sin(Time.time * 7 + wob) * 6, 0, Mathf.Sin(Time.time * 5.3f + wob) * 8);
        }
        protected override void Died(HitInfo h) { if (Net.IsHost && scale > .85f && !h.back && !Run.clearing) for (int i = 0; i < 2; i++) { int s = i == 0 ? -1 : 1; var side = Vector3.Cross(Vector3.up, h.dir.Flat().sqrMagnitude > .01f ? h.dir.Flat().normalized : Fwd) * s; Spawn(EK.Gloop, World.Clamp(pos + side * .45f, .3f), yaw, El.None, maxHp / d.hp * .30f, dmgMul * .65f, scale * .6f, ES.Move); } base.Died(h); }
    }

    /// <summary>Skeleton. Raises its arm, glints, swings. Hit it on the glint to parry. Some throw bones.</summary>
    public sealed class Rattler : Enemy
    {
        protected override string DieSound => "bone_break"; float W => (sub == 2 ? .75f : .68f) / Spd; bool Thrower => id % 3 == 0; public override bool ParryOpen => sub != 2 && sub != 9 && (state == ES.Wind && T > W - .26f || state == ES.Act && T < .10f);
        protected override void Setup() { Ball("Head", new Vector3(0, 1.08f, 0), .14f, 1.25f, false); Ball("Chest", new Vector3(0, .80f, 0), .19f); Ball("Body", new Vector3(0, .5f, 0), .17f); Ball("UpLeg_L", new Vector3(-.08f, .25f, 0), .12f, .8f); Ball("UpLeg_R", new Vector3(.08f, .25f, 0), .12f, .8f); }
        protected override void Think(float dt)
        {
            if (SpawnThink() || StunThink() || RockThink()) return;
            if (state == ES.Move)
            {
                if (Dist > 1.15f * scale) { if (Chase(d.speed * Spd * (Dist > 5 ? 1.35f : 1), dt)) return; } else { Face(To(Tgt), dt); if (cool > 0) Go(-To(Tgt).normalized + Vector3.Cross(Vector3.up, To(Tgt).normalized) * (id % 2 == 0 ? 1 : -1), d.speed * .45f, dt, false); }
                if (Dist < 1.5f * scale && Tgt != null && Tgt.Feet.y - pos.y < 1.1f) { if (May()) Set(ES.Wind, Run.floor >= 2 && U.P(.35f) ? 1 : 0); } else if (Thrower && Dist > 3 && Dist < 9 && cool <= 0 && World.Sees(Center, Tgt.Chest) && May(false)) Set(ES.Wind, 2);
            }
            else if (state == ES.Wind) { if (T < W * .75f) Face(To(Tgt), dt, sub == 2 ? 1 : .6f); if (T > W) { Set(ES.Act, sub, Tgt != null ? Tgt.Chest : pos + Fwd); if (sub == 2) { var f = B("LoArm_R").t.position; var v = (aim - f).normalized * 8.2f; Proj.Fire(PK.Bone, f, v, d.dmg * .75f * dmgMul, 0, 0, 0, -1); Snd.Play("throw", f, .7f); } } }
            else if (state == ES.Act) { World.MoveFoe(ref pos, Fwd * (sub == 2 ? 0 : T < .2f && Tgt != null ? Mathf.Clamp((Dist - .5f * scale) / Mathf.Max(.04f, .17f - T), 0, 5.5f) : 0) * dt, radius, false, false); if (T > .30f) { if (sub == 1) { sub = 0; Set(ES.Wind, 3); } else Set(ES.Recover, sub); } } else if (T > (sub == 2 ? .5f : .75f)) { cool = U.R(.5f, 1.5f); Set(ES.Move); }
        }
        protected override void Enter() { base.Enter(); if (state == ES.Wind) { Snd.Play("rattle", Center, .6f); if (sub == 3) t0 -= W * .45f; } if (state == ES.Act && sub != 2 && sub != 9) Snd.Play("swing_heavy", Center, .7f, 1.2f); }
        protected override void Shared(float dt) { if (state == ES.Wind && sub != 2 && sub != 9 && Once(W - .27f, dt)) Glint("LoArm_R", new Vector3(0, .1f, .1f)); if (state == ES.Act && sub != 2 && sub != 9 && T > .05f && T < .28f) Bite(pos + Vector3.up * .7f * scale + Fwd * .55f * scale, .55f * scale, 1); }
        protected override void Anim(float dt)
        {
            float w = Mathf.Sin(phase * 5.2f), run = Mathf.Clamp01(move / 1.2f), br = Mathf.Sin(Time.time * 2.4f + wob); float ar = -10 - w * 26 * run, al = -10 + w * 26 * run, er = -28, chx = 6 + br * 2, chy = w * 7 * run, hy = 0, jaw = 4 + 3 * br; float bob = Mathf.Abs(Mathf.Cos(phase * 5.2f)) * .035f * run;
            if (state == ES.Wind) { float k = U.Smooth(0, W * .55f, T), tr = Mathf.Sin(T * 55) * 1.5f * U.Smooth(W * .5f, W, T); ar = Mathf.Lerp(ar, sub == 2 || sub == 9 ? -140 : -168, k) + tr; er = Mathf.Lerp(er, -70, k); chy = Mathf.Lerp(chy, 28, k); chx = Mathf.Lerp(chx, -12, k); jaw = 18 * k; al = Mathf.Lerp(al, -40, k); }
            else if (state == ES.Act) { float k = U.Smooth(0, .13f, T); ar = Mathf.Lerp(-168, -28, k); er = Mathf.Lerp(-70, -8, k); chy = Mathf.Lerp(28, -34, k); chx = Mathf.Lerp(-12, 26, k); jaw = 30; } else if (state == ES.Recover) { float k = U.Smooth(.25f, .75f, T); ar = Mathf.Lerp(-28, ar, k); chy = Mathf.Lerp(-34, chy, k); chx = Mathf.Lerp(26, chx, k); }
            else if (state == ES.Stun) { chx = 20 + Mathf.Sin(T * 9) * 6; hy = Mathf.Sin(T * 12) * 30; ar = al = 12; jaw = 26; }
            B("Body").Pos(new Vector3(0, bob - (state == ES.Stun ? .05f : 0), 0)); B("Chest").Rot(chx, chy, 0); B("Head").Rot(-chx * .6f, -chy * .8f + hy, br * 3); B("Jaw").Rot(jaw); B("UpArm_R").Rot(ar, 0, 6); B("LoArm_R").Rot(er); B("UpArm_L").Rot(al, 0, -6); B("LoArm_L").Rot(-28); float lg = state == ES.Act ? 1 : 0; B("UpLeg_L").Rot(w * 34 * run - lg * 24); B("UpLeg_R").Rot(-w * 34 * run + lg * 20); B("LoLeg_L").Rot(Mathf.Max(0, -w) * 46 * run + lg * 10); B("LoLeg_R").Rot(Mathf.Max(0, w) * 46 * run + lg * 14);
        }
    }

    /// <summary>Bat. Circles overhead, shrieks, then swoops through you.</summary>
    public sealed class Flapjaw : Enemy
    {
        Vector3 from; float fl; protected override string DieSound => "bat"; protected override void Setup() { Ball("Body", Vector3.zero, .24f, 1); } public override bool ParryOpen => state == ES.Act && T > .15f && T < .5f || state == ES.Wind && T > W - .12f; protected override bool OwnsMotion => state == ES.Act; float W => .55f / Spd;
        protected override void Think(float dt)
        {
            if (state == ES.Spawn) { pos.y = Mathf.MoveTowards(pos.y, 1.5f, dt * 2); if (T > .85f) Set(ES.Move); return; } if (StunThink()) { pos.y = Mathf.MoveTowards(pos.y, .35f, dt * 2); return; }
            var p = Tgt; if (p == null) return; float want = Mathf.Max(1.15f, p.head.y + .75f + Mathf.Sin(Net.Clock * 1.7f + wob) * .25f);
            if (state == ES.Move || state == ES.Recover) { pos.y = Mathf.MoveTowards(pos.y, Mathf.Min(want, 3.4f), dt * 1.6f); var to = To(p); float r = to.magnitude; var tan = Vector3.Cross(Vector3.up, to / Mathf.Max(.1f, r)) * (id % 2 == 0 ? 1 : -1); var dir = r > 3.6f ? to.normalized : r < 2.4f ? -to.normalized * .6f + tan : tan; Go(dir.normalized, d.speed * Spd * (r > 6 ? 1.3f : .75f), dt, false); Face(to, dt); if (state == ES.Recover) { if (T > .5f) { cool = U.R(1.2f, 2.8f); Set(ES.Move); } } else if (r < 5 && May() && World.Sees(pos, p.Chest)) Set(ES.Wind); }
            else if (state == ES.Wind) { Face(To(p), dt); pos.y += dt * .35f; if (T > W) { var t = p.Chest + p.vel * .15f; var v = t - pos; Set(ES.Act, 0, t + v.Flat().normalized * 1.8f + Vector3.up * .75f); } } else if (state == ES.Act && T > .85f) Set(ES.Recover);
        }
        protected override void Enter() { base.Enter(); if (state == ES.Wind) { Snd.Play("bat", pos, .8f); Glint(null, Fwd * .2f); } if (state == ES.Act) { from = pos; yaw = U.YawOf(aim - pos); Snd.Play("swing", pos, .8f, .7f); } }
        protected override void Shared(float dt) { if (state == ES.Act) { float k = Mathf.Clamp01(T / .8f); var mid = aim - (aim - from).Flat().normalized * 1.8f - Vector3.up * .75f; var c = Vector3.Lerp(from, mid, .62f) + Vector3.down * .1f; var np = k < .55f ? Bez(from, c, mid, k / .55f) : Vector3.Lerp(mid, aim, (k - .55f) / .45f); if (!Physics.Linecast(pos, np, K.Sight)) pos = np; Bite(pos, .27f * scale); } fl -= dt; if (fl < 0 && (Rig.I.head - pos).sqrMagnitude < 36) { fl = .32f; Snd.Play("flap", pos, .28f, 1.2f); } }
        static Vector3 Bez(Vector3 a, Vector3 b, Vector3 c, float t) => Vector3.Lerp(Vector3.Lerp(a, b, t), Vector3.Lerp(b, c, t), t);
        protected override void Anim(float dt) { float sp = state == ES.Wind ? 26 : state == ES.Stun ? 30 : 15, f = Mathf.Sin(Time.time * sp + wob); float a = f * 38 + 8, b = Mathf.Sin(Time.time * sp + wob - .8f) * 36; if (state == ES.Act) { a = 34 + f * 6; b = -30; } B("Wing1_L").Rot(0, state == ES.Act ? -24 : 0, -a); B("Wing1_R").Rot(0, state == ES.Act ? 24 : 0, a); B("Wing2_L").Rot(0, 0, -b); B("Wing2_R").Rot(0, 0, b); B("Body").Rot(state == ES.Wind ? -24 : state == ES.Act ? 22 : 6 + move * 3, 0, state == ES.Stun ? Mathf.Sin(T * 14) * 30 : 0); B("Body").Pos(Vector3.up * (-f * .035f)); }
    }

    /// <summary>Mushroom. Keeps away and lobs spores that you can slap back.</summary>
    public sealed class Sporeling : Enemy
    {
        protected override string DieSound => "spore_pop"; float W => .8f / Spd; protected override void Setup() { Ball("Body", new Vector3(0, .24f, 0), .18f); Ball("Cap", new Vector3(0, .50f, 0), .28f, 1.15f); }
        protected override void Think(float dt)
        {
            if (SpawnThink() || StunThink()) return; var p = Tgt; if (p == null) return;
            if (state == ES.Move) { float r = Dist; bool see = World.Sees(Center + Vector3.up * .2f, p.Chest); if (r < 3.2f) { if (Go((-To(p).normalized + Vector3.Cross(Vector3.up, To(p).normalized) * (id % 2 == 0 ? .5f : -.5f)).normalized, d.speed * 1.5f * Spd, dt, false)) stuck += dt; Face(To(p), dt); } else if (r > 6.5f || !see) { var f = World.Flow(pos, p.Feet); Go(f == Vector3.zero ? To(p).normalized : f, d.speed * Spd, dt); } else { Face(To(p), dt); Go(Vector3.Cross(Vector3.up, To(p).normalized) * Mathf.Sign(Mathf.Sin(Net.Clock * .4f + wob)), d.speed * .4f, dt, false); } if (see && r < 9 && May(false)) Set(ES.Wind); }
            else if (state == ES.Wind) { Face(To(p), dt); if (T > W) { var t = p.Chest + p.vel.Flat() * .35f; Set(ES.Act, 0, t); var o = pos + Vector3.up * .62f * scale; int n = Run.floor >= 3 || elite != El.None ? 3 : 1; for (int i = 0; i < n; i++) { var q = t + (i == 0 ? Vector3.zero : U.OnCircle(U.R(0, 6.28f), 1.3f)); Proj.Fire(PK.Spore, o, U.Lob(o, q, Mathf.Clamp((q - o).magnitude / 6.5f, .7f, 1.5f), 9.8f), d.dmg * dmgMul, 0, 0, 0, -1); } } }
            else if (state == ES.Act) { if (T > .3f) Set(ES.Recover); } else if (T > .5f) { cool = U.R(1.5f, 2.8f) / Spd; Set(ES.Move); }
        }
        protected override void Enter() { base.Enter(); if (state == ES.Act) { Snd.Play("spore_shoot", Center, .8f); Fx.Burst(Fx.T.Smoke, pos + Vector3.up * .6f, 5, 1.2f, .3f, .6f, new Color(.75f, .85f, .35f, .5f)); } }
        protected override void Shared(float dt) { if (state == ES.Wind && Once(W * .7f, dt)) Glint("Cap", Vector3.up * .3f); }
        protected override void Anim(float dt) { float w = Mathf.Sin(phase * 7), r = Mathf.Clamp01(move / 1.1f), b = Mathf.Sin(Time.time * 2.6f + wob); float cy = 1 + b * .02f, bx = 0; if (state == ES.Wind) { float k = U.Smooth(0, W, T); cy = 1 - .30f * k + Mathf.Sin(T * 50) * .02f * k; bx = -8 * k; } else if (state == ES.Act) cy = 1 + .45f * (1 - T / .3f); if (state == ES.Stun) bx = Mathf.Sin(T * 12) * 14; B("Cap").Scale(2 - cy, cy, 2 - cy); B("Cap").Rot(b * 3, 0, w * 6 * r); B("Body").Rot(bx, 0, w * 8 * r); B("Body").Pos(Vector3.up * Mathf.Abs(w) * .04f * r); B("Leg_L").Rot(w * 42 * r); B("Leg_R").Rot(-w * 42 * r); float ar = state == ES.Wind ? -120 * U.Smooth(0, W * .5f, T) : w * 30 * r; B("Arm_L").Rot(ar); B("Arm_R").Rot(state == ES.Wind ? ar : -ar); }
    }

    /// <summary>Armoured charger. The front shrugs off hits. Make it crash into a wall, then bonk its back.</summary>
    public sealed class Shellback : Enemy
    {
        Part soft; float W => .95f / Spd; public override bool ParryOpen => false; public override Vector3 AimPoint => Center + Vector3.up * .1f;
        protected override void Setup() { Ball("Head", new Vector3(0, .27f, .42f), .22f, .30f); Ball("Body", new Vector3(0, .38f, .12f), .32f, .30f); soft = Ball("Body", new Vector3(0, .32f, -.32f), .27f, 1.5f, true, "back"); }
        protected override void Think(float dt)
        {
            if (SpawnThink() || StunThink() || RockThink()) return; var p = Tgt; if (p == null) return;
            if (state == ES.Move) { if (Chase(d.speed * Spd, dt)) return; if (Dist < 8.5f && Dist > 1.2f && Vector3.Angle(Fwd, To(p)) < 25 && World.Sees(Center, p.Chest) && p.Feet.y - pos.y < 1 && May()) Set(ES.Wind); else if (Dist < 1.2f && May()) Set(ES.Wind); }
            else if (state == ES.Wind) { if (T < W * .8f) Face(To(p), dt, 1.2f); if (T > W) Set(ES.Act, 0, Fwd * 10); }
            else if (state == ES.Act) { float s = Mathf.Min(8.2f, 3 + T * 14) * Spd; bool hit = World.MoveFoe(ref pos, Fwd * s * dt, radius * .9f, false, false); if (hit && T > .12f) { stunFor = 2.6f; Set(ES.Stun, 1); } else if (T > 1.5f) Set(ES.Recover); } else if (T > .9f) { cool = U.R(.8f, 1.8f); Set(ES.Move); }
        }
        public override void Apply(HitInfo h, int from) { if (state == ES.Act) { h.stun = 0; h.knock = 0; } base.Apply(h, from); }
        protected override void Enter() { if (state == ES.Stun && sub == 1) { Snd.Play("slam", pos, .8f); Fx.Shock(pos + Fwd * radius, 1.6f, new Color(1, .9f, .6f), .3f, .3f); Fx.Dust(pos + Fwd * radius, 8, 1, new Color(.55f, .5f, .45f, .5f)); Fx.Chunks("rock_c", Res.Char("Props"), pos + Fwd * .5f + Vector3.up * .5f, 5, 2.5f, .4f); squash = 1; } else base.Enter(); if (state == ES.Wind) Snd.Play("snort", pos, .9f); if (state == ES.Act) Snd.Play("charge", pos, .9f); }
        protected override void Shared(float dt) { soft.mul = state == ES.Stun ? 2 : 1.5f; if (state == ES.Act) { Bite(pos + Vector3.up * .35f * scale + Fwd * .38f * scale, .36f * scale, 1, 5.5f); if (U.P(dt * 20)) Fx.Dust(pos - Fwd * .4f, 1, .4f, new Color(.55f, .5f, .45f, .4f)); } if (state == ES.Wind) { if (U.P(dt * 14)) Fx.Dust(pos - Fwd * .3f, 1, .5f, new Color(.55f, .5f, .45f, .4f)); if (Once(W * .72f, dt)) Glint("Head", new Vector3(0, .2f, .3f)); } }
        protected override void Anim(float dt) { bool ch = state == ES.Act; float sp = ch ? 24 : 0; float w = ch ? Mathf.Sin(Time.time * sp) : Mathf.Sin(phase * 8), r = ch ? 1 : Mathf.Clamp01(move / .7f), hx = Mathf.Sin(Time.time * 1.7f + wob) * 5, bx = 0; float fr = 0; if (state == ES.Wind) { hx = 28; bx = 7; fr = Mathf.Max(0, Mathf.Sin(T * 13)) * -55; } if (ch) { hx = 24; bx = 4; } if (state == ES.Stun) { hx = -18 + Mathf.Sin(T * 13) * 14; bx = -9; } B("Head").Rot(hx, state == ES.Stun ? Mathf.Sin(T * 9) * 22 : 0, 0); B("Body").Rot(bx, 0, w * 3 * r); B("Body").Pos(Vector3.up * Mathf.Abs(w) * .03f * r); B("LegF_L").Rot(w * 34 * r); B("LegF_R").Rot(-w * 34 * r + fr); B("LegB_L").Rot(-w * 34 * r); B("LegB_R").Rot(w * 34 * r); }
    }

    /// <summary>Walking bomb. Bat it away and it blows up whatever it lands on. You can also grab and throw it.</summary>
    public sealed class Fuseling : Enemy
    {
        Vector3 fv; float beep; int holder = -1, holdHand; protected override string DieSound => "poof"; protected override void Setup() { Ball("Body", new Vector3(0, .30f, 0), .24f); } protected override bool OwnsMotion => state == ES.Flung || state == ES.Held; public override bool Hittable => state != ES.Held && base.Hittable; float Fuse => 1.35f / Spd; bool Lit => state == ES.Act || state == ES.Flung || state == ES.Held;
        protected override void Think(float dt)
        {
            if (SpawnThink() || StunThink()) return; var p = Tgt;
            if (state == ES.Move) { if (p == null) return; var f = World.Flow(pos, p.Feet); if (f == Vector3.zero) f = To(p).normalized; Go(f, d.speed * Spd, dt); if (Dist < 1.7f) Set(ES.Act); }
            else if (state == ES.Act) { if (p != null) Go(To(p).normalized, d.speed * .45f, dt); if (T > Fuse) Boom(false); } else if (state == ES.Flung) { if (T > .06f && hitSomething || T > 1.6f) Boom(true); } else if (state == ES.Held && T > 3.2f) Boom(true);
        }
        bool hitSomething; void Boom(bool friendly) { if (dead) return; Net.All(Tell(friendly ? 1 : 0).V(pos)); Die(new HitInfo { by = holderBy, back = !friendly, dir = Vector3.up, knock = 2 }); } int holderBy;
        public override void Msg(int code, Buf b) => Explode(code == 1, b.V());
        public void Explode(bool friendly, Vector3 p) { float r = 2.3f * Mathf.Sqrt(scale); var c = p + Vector3.up * .3f; Fx.Boom(c, r, new Color(1, .7f, .25f)); Snd.Play("explode", c, 1); var me = Player.Me; if (me != null) { var q = U.SegClosest(Rig.I.Feet, me.head, c); if ((q - c).magnitude < r * (friendly ? .75f : 1) && !Physics.Linecast(c, me.Chest, K.Sight)) me.Hurt(d.dmg * dmgMul * (friendly ? .5f : 1), c, 5, this); } if (Net.IsHost) foreach (var e in Near(p, r + .3f)) if (e != this) { e.Apply(new HitInfo { dmg = (friendly ? 62 : 24) * (1 + .18f * Run.floor), knock = 6, dir = (e.pos - p).Flat().normalized, by = holderBy, stun = .6f }, holderBy); } World.HitPropsRadius(p, r); }
        public override void Apply(HitInfo h, int from) { if (dead || state == ES.Spawn) return; if (h.knock > .9f || h.dmg >= hp || state == ES.Act) { holderBy = from; var v = (h.dir.Flat().normalized * Mathf.Clamp(5 + h.knock * 1.3f, 6, 12)); v.y = Mathf.Clamp(2.6f + h.dir.y * 3, 1.5f, 4.5f); hitSomething = false; Set(ES.Flung, from, v); return; } base.Apply(h, from); }
        /// <summary>Host only: a player picked the bomb up.</summary>
        public void Grab(int player, int hand) { if (dead || state == ES.Held || state == ES.Flung || state == ES.Spawn) return; holderBy = player; Set(ES.Held, player * 2 + hand); }
        /// <summary>Host only: the player let go.</summary>
        public void Fling(Vector3 v) { if (dead || state != ES.Held) return; hitSomething = false; Set(ES.Flung, holder, v); }
        protected override void Enter() { base.Enter(); if (state == ES.Held) { holder = sub >> 1; holdHand = sub & 1; Snd.Play("fuse", pos, .8f); } if (state == ES.Act) Snd.Play("fuse", pos, .8f); if (state == ES.Flung) { fv = aim; hitSomething = false; Snd.Play("bonk", pos, .8f, .8f); } }
        protected override void Shared(float dt)
        {
            if (state == ES.Held) { var p = Player.Get(holder); if (p != null) pos = p.hand[holdHand] + p.handRot[holdHand] * new Vector3(0, -.12f, .2f) - Vector3.up * .3f; }
            if (state == ES.Flung) { fv.y -= 9.8f * dt; var np = pos + fv * dt; var c = pos + Vector3.up * .3f; if (Physics.SphereCast(c, .16f, fv.normalized, out _, fv.magnitude * dt + .03f, K.Sight)) hitSomething = true; else pos = np; if (pos.y < .02f && fv.y < 0) { pos.y = .02f; hitSomething = true; } if (Net.IsHost) foreach (var e in All) if (e != this && !e.dead && e.Hittable && (e.Center - pos - Vector3.up * .3f).sqrMagnitude < (e.radius + .35f) * (e.radius + .35f) && T > .05f) hitSomething = true; }
            if (Lit) { beep -= dt; if (beep < 0) { beep = Mathf.Max(.07f, .32f - T * .2f); Snd.Play("tick", pos, .6f, 1 + T * .5f); flash = 1; } if (U.P(dt * 40)) Fx.Emit(Fx.T.Spark, B("Fuse").t.position + Vector3.up * .12f * scale, Random.insideUnitSphere * 1.6f + Vector3.up, .07f, .3f, new Color(1, .8f, .3f)); }
        }
        protected override Color Extra(Color c) => Lit ? Color.Lerp(c, new Color(1, .25f, .1f, .75f), .5f + .5f * Mathf.Sin(T * T * 14 + T * 12)) : c;
        protected override void Anim(float dt) { float w = Mathf.Sin(phase * 7.5f), r = Mathf.Clamp01(move / 1.5f); if (state == ES.Flung) { B("Body").Rot(T * 700); } else { B("Body").Rot(6 * r, 0, w * 10 * r); B("Body").Pos(Vector3.up * Mathf.Abs(w) * .05f * r); } if (Lit) { float s = 1 + .14f * Mathf.Abs(Mathf.Sin(T * T * 9 + T * 7)); B("Body").Scale(s, s, s); } else B("Body").Scale(1, 1, 1); B("Leg_L").Rot(w * 50 * r); B("Leg_R").Rot(-w * 50 * r); float a = Lit ? -150 + Mathf.Sin(Time.time * 30) * 20 : 0; B("Arm_L").Rot(a - w * 40 * r); B("Arm_R").Rot(a + w * 40 * r); B("Fuse").Rot(Mathf.Sin(Time.time * 9) * 8, 0, Mathf.Cos(Time.time * 7) * 8); }
    }

    /// <summary>Witch. Teleports around and sends chasing orbs you can bat straight back.</summary>
    public sealed class Hexer : Enemy
    {
        protected override string DieSound => "hex_port"; float W => 1.0f / Spd; int shots; protected override Vector3 VisOff => Vector3.up * (.08f + Mathf.Sin(Time.time * 2 + wob) * .05f); protected override void Setup() { Ball("Head", new Vector3(0, 1.02f, 0), .17f, 1.3f); Ball("Body", new Vector3(0, .72f, 0), .22f); Ball("Robe", new Vector3(0, .32f, 0), .24f); }
        protected override void Think(float dt)
        {
            if (SpawnThink() || StunThink()) return; var p = Tgt; if (p == null) return;
            if (state == ES.Move) { Face(To(p), dt); Go(Vector3.Cross(Vector3.up, To(p).normalized) * Mathf.Sin(Net.Clock * .7f + wob), d.speed, dt, false); bool see = World.Sees(Center + Vector3.up * .3f, p.Chest); if (Dist < 2.1f && T > .5f || !see && T > 1.6f || T > 5.5f) { var to = World.Spot(p.Feet, 4, 7.5f); Set(ES.Hide, 0, to); } else if (see && Dist < 11 && May(false)) Set(ES.Wind); }
            else if (state == ES.Hide) { if (T > .55f) { pos = aim; yaw = U.YawOf(To(p)); Set(ES.Move); cool = Mathf.Min(cool, .5f); } } else if (state == ES.Wind) { Face(To(p), dt); if (T > W) { shots = 0; Set(ES.Act); } }
            else if (state == ES.Act) { Face(To(p), dt); int n = 3 + (elite != El.None ? 2 : 0); if (shots < n && T > shots * .26f) { var o = pos + Vector3.up * (1.45f * scale) + Quaternion.Euler(0, yaw, 0) * new Vector3((shots - (n - 1) * .5f) * .5f, 0, .2f); Proj.Fire(PK.Orb, o, ((p.Chest - o).normalized + Vector3.up * .25f + Quaternion.Euler(0, yaw, 0) * Vector3.right * (shots - (n - 1) * .5f) * .4f).normalized * 4.4f, d.dmg * dmgMul, 0, 0, 0, -1); Snd.Play("hex_cast", o, .6f, 1.3f); shots++; } if (T > n * .26f + .35f) { cool = U.R(1.8f, 3) / Spd; Set(ES.Move); } }
        }
        public override bool Hittable => state != ES.Hide && base.Hittable; protected override void Reveal() { }
        protected override void Enter() { base.Enter(); if (state == ES.Hide) { Snd.Play("hex_port", Center, .7f); Fx.Burst(Fx.T.Glow, Center, 16, 1.6f, .18f, .5f, d.col); Fx.Warn(aim, .6f, d.col, .55f); } if (state == ES.Move && T < .1f) Fx.Burst(Fx.T.Glow, Center, 12, 1.4f, .16f, .5f, d.col); if (state == ES.Wind) Snd.Play("hex_cast", Center, .5f, .8f); }
        protected override void Shared(float dt) { if (state == ES.Wind) { for (int i = 0; i < 2; i++) if (U.P(dt * 22)) Fx.Emit(Fx.T.Glow, B(i == 0 ? "Hand_L" : "Hand_R").t.position + Vector3.up * .15f, Random.insideUnitSphere * .5f + Vector3.up, .16f, .4f, d.col); if (Once(W * .75f, dt)) Glint("Head", Vector3.up * .3f); } }
        protected override void Anim(float dt) { float b = Mathf.Sin(Time.time * 2.3f + wob), up = state == ES.Wind ? U.Smooth(0, W * .5f, T) : state == ES.Act ? 1 : 0; float hide = state == ES.Hide ? Mathf.Clamp01(1 - T / .22f) : state == ES.Move && T < .25f ? T / .25f : 1; B("Body").Scale(hide, Mathf.Lerp(1.6f, 1, hide), hide); B("Robe").Rot(b * 6 - move * 9, 0, Mathf.Sin(Time.time * 1.7f + wob) * 7); B("Head").Rot(-up * 14, Mathf.Sin(Time.time * 1.3f) * 7, state == ES.Stun ? Mathf.Sin(T * 13) * 24 : 0); B("Hand_L").Pos(new Vector3(-.04f, .05f * b + up * .42f, up * .05f)); B("Hand_R").Pos(new Vector3(.04f, -.05f * b + up * .42f, up * .05f)); }
    }

    /// <summary>Spider. Zigzags in fast, rears up, then pounces.</summary>
    public sealed class Skitter : Enemy
    {
        float y; Vector3 from; float W => .48f / Spd; protected override Vector3 VisOff => Vector3.up * y; public override Vector3 Center => pos + Vector3.up * (.24f * scale + y); protected override bool OwnsMotion => state == ES.Act; protected override string DieSound => "spider"; public override bool ParryOpen => state == ES.Wind && T > W - .14f || state == ES.Act && T < .24f; protected override void Setup() { Ball("Body", new Vector3(0, .24f, .08f), .20f, 1.1f); Ball("Abdomen", new Vector3(0, .30f, -.18f), .24f); }
        protected override void Think(float dt)
        {
            if (SpawnThink() || StunThink() || RockThink()) return; var p = Tgt; if (p == null) return;
            if (state == ES.Move) { var f = World.Flow(pos, p.Feet); if (f == Vector3.zero) f = To(p).normalized; float r = Dist; var side = Vector3.Cross(Vector3.up, f) * Mathf.Sign(Mathf.Sin(Net.Clock * 3.1f + wob)); if (r < 2.2f && cool > 0) f = -f * .7f; Go((f + side * (r < 6 ? .95f : .35f)).normalized, d.speed * Spd, dt, false); Face(To(p), dt); highT = p.Feet.y - pos.y > 1.6f ? highT + dt : 0; if (highT > 2.5f && cool <= 0) { highT = 0; Set(ES.Wind, 9, p.Chest); return; } if (r < 3.8f && r > .8f && May() && World.Sees(Center, p.Chest)) Set(ES.Wind); }
            else if (state == ES.Wind) { Face(To(p), dt); if (T > W) { var t = p.Feet + p.vel.Flat() * .22f; var v = (t - pos).Flat(); Set(ES.Act, 0, World.Clamp(pos + Vector3.ClampMagnitude(v + v.normalized * .5f, 4.6f), radius)); } } else if (state == ES.Act) { if (T > .46f) Set(ES.Recover); } else if (T > .6f) { cool = U.R(.8f, 1.7f); Set(ES.Move); }
        }
        protected override void Enter() { base.Enter(); if (state == ES.Wind) { Snd.Play("spider", pos, .8f); } if (state == ES.Act && sub == 0) { from = pos; yaw = U.YawOf(aim - pos); Snd.Play("swing", pos, .7f, .8f); } }
        protected override void Shared(float dt) { if (state == ES.Act && sub == 0) { float k = Mathf.Clamp01(T / .42f); y = Mathf.Sin(k * Mathf.PI) * .75f; pos = Vector3.Lerp(from, aim, k); Bite(Center, .30f * scale); } else y = Mathf.MoveTowards(y, 0, dt * 5); if (state == ES.Wind && Once(W * .55f, dt)) Glint("Body", new Vector3(0, .15f, .2f)); if (state == ES.Move && move > 1 && U.P(dt * 3)) Snd.Play("skitter", pos, .35f); }
        protected override void Anim(float dt) { float r = Mathf.Clamp01(move / 1.2f), up = state == ES.Wind ? U.Smooth(0, W * .6f, T) : 0; B("Body").Rot(-34 * up, 0, 0); B("Body").Pos(new Vector3(0, .07f * up + Mathf.Abs(Mathf.Sin(phase * 9)) * .02f * r, 0)); B("Abdomen").Rot(24 * up + Mathf.Sin(Time.time * 3 + wob) * 5); for (int i = 1; i <= 4; i++) { float a = phase * 9 + i * 2.1f, l = Mathf.Sin(a) * 26 * r, h = Mathf.Max(0, Mathf.Cos(a)) * 22 * r, tw = Mathf.Sin(Time.time * 2 + i) * 2; float lift = (i <= 2 ? 48 : -6) * up; if (state == ES.Act && y > .05f) { lift = 22; l = (i - 2.5f) * 16; } if (state == ES.Stun) { h = 26 + Mathf.Sin(T * 20 + i) * 12; } B("Leg" + i + "_L").Rot(0, l + tw, -h - lift); B("Leg" + i + "_R").Rot(0, l + tw, h + lift); } }
    }

    /// <summary>Looks exactly like a treasure chest. Until it bites.</summary>
    public sealed class Mimic : Enemy
    {
        float y; Vector3 from; float W => .55f / Spd; protected override Vector3 VisOff => Vector3.up * y; public override Vector3 Center => pos + Vector3.up * (.3f * scale + y); protected override bool OwnsMotion => state == ES.Act; protected override string DieSound => "break_wood"; protected override void Setup() { Ball("Body", new Vector3(0, .26f, 0), .34f); Ball("Tongue", new Vector3(0, .32f, .2f), .16f, 1.6f, true); } public override bool ParryOpen => state == ES.Wind && T > W - .22f || state == ES.Act && T < .16f;
        protected override void Entered() { } public override Vector3 AimPoint => Center;
        protected override void Think(float dt)
        {
            if (state == ES.Hide) { kv = Vector3.zero; foreach (var p in Player.All) if (!p.down && (p.head - pos).Flat().magnitude < 1.7f) { tgt = p.id; Reveal(); return; } return; } if (StunThink()) return; if (state == ES.Spawn) { Set(ES.Move); return; }
            if (state == ES.Move) { float c = Mathf.Repeat(Net.Clock * 2 + wob, 1); if (c < .6f) { if (Chase(d.speed * 1.5f * Spd, dt)) return; } if (Dist < 2.9f && May()) Set(ES.Wind); } else if (RockThink()) return; else if (state == ES.Wind) { Face(To(Tgt), dt); if (T > W) { var v = To(Tgt); Set(ES.Act, 0, World.Clamp(pos + Vector3.ClampMagnitude(v + v.normalized * .3f, 3.4f), radius)); } } else if (state == ES.Act) { if (T > .42f) { if (U.P(.4f)) Set(ES.Wind); else Set(ES.Recover); } } else if (T > .9f) { cool = U.R(.4f, 1.1f); Set(ES.Move); }
        }
        protected override void Reveal() { Set(ES.Wind); UI.ToastAll("MIMIC!", "", 2, new Color(1, .5f, .3f)); Run.MimicWoke(this); } protected override void Enter() { base.Enter(); if (state == ES.Wind) Snd.Play("roar_worm", pos, .45f, 1.7f); if (state == ES.Act) { from = pos; yaw = U.YawOf(aim - pos); Snd.Play("hit_rock", pos, .5f, .8f); } }
        protected override void Shared(float dt) { if (state == ES.Act) { float k = Mathf.Clamp01(T / .38f); y = Mathf.Sin(k * Mathf.PI) * .5f; pos = Vector3.Lerp(from, aim, k); Bite(Center + Fwd * .15f, .36f * scale, 1, 4); } else if (state == ES.Move) { y = Mathf.Max(0, Mathf.Sin(Mathf.Repeat(Net.Clock * 2 + wob, 1) / .6f * Mathf.PI)) * .22f; } else y = Mathf.MoveTowards(y, 0, dt * 4); if (state == ES.Wind && Once(W * .55f, dt)) Glint("Lid", new Vector3(0, .1f, .3f)); }
        protected override void Anim(float dt) { if (state == ES.Hide) { B("Lid").Rot(0); B("Tongue").Scale(.01f, .01f, .01f); B("Leg_L").Pos(Vector3.up * .15f); B("Leg_R").Pos(Vector3.up * .15f); B("Body").Rot(0, 0, Mathf.Repeat(Time.time + wob, 6) < .3f ? Mathf.Sin(Time.time * 40) * 1.2f : 0); return; } B("Tongue").Scale(1, 1, 1); B("Leg_L").Pos(Vector3.zero); B("Leg_R").Pos(Vector3.zero); float w = Mathf.Sin(Time.time * 12), open = state == ES.Wind ? 62 * U.Smooth(0, W * .5f, T) : state == ES.Act ? 62 * (1 - U.Smooth(.2f, .36f, T)) : state == ES.Stun ? 46 + w * 8 : 20 + 14 * w; B("Lid").Rot(-open); B("Tongue").Rot(state == ES.Wind ? -20 : w * 10, w * 14, 0); B("Body").Rot(state == ES.Wind ? -16 : state == ES.Act ? 14 : 0, 0, w * 3); B("Leg_L").Rot(w * 30); B("Leg_R").Rot(-w * 30); }
    }
}
