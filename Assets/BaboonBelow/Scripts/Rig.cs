using UnityEngine;

namespace BB
{
    public sealed class Hand
    {
        public readonly int i; public readonly float side;
        public Vector3 raw, pos, normal = Vector3.up, localVel, vel, grabAt; public Quaternion rot = Quaternion.identity;
        public bool touch, was, climb, grip, gripDown, gripUp, trig, trigDown, trigUp; public float gripV, trigV, touchAt = -9, highAt = -9, downSpeed; public Collider hitCol;
        Vector3 lastLocal; bool has; readonly Vector3[] h = new Vector3[4]; int n;
        public Hand(int i) { this.i = i; side = i == 0 ? -1 : 1; }
        public float Speed => localVel.magnitude;
        /// <summary>Forgets how the hand moved until now.</summary>
        public void Forget() { has = touch = was = false; n = 0; for (int k = 0; k < 4; k++) h[k] = Vector3.zero; localVel = vel = Vector3.zero; }
        public Vector3 Fwd => rot * Vector3.forward;
        public void Read(HandIn q, float dt, Quaternion rootRot, Vector3 bodyVel)
        {
            bool g = grip ? q.grip > .35f : q.grip > .55f, t = trig ? q.trig > .35f : q.trig > .6f; gripDown = g && !grip; gripUp = !g && grip; trigDown = t && !trig; trigUp = !t && trig; grip = g; trig = t; gripV = q.grip; trigV = q.trig;
            var v = has && dt > 1e-5f ? (q.pos - lastLocal) / dt : Vector3.zero; if (v.sqrMagnitude > 900) v = Vector3.zero; lastLocal = q.pos; has = true; h[n++ & 3] = v; localVel = rootRot * ((h[0] + h[1] + h[2] + h[3]) * .25f); vel = localVel + bodyVel; rot = rootRot * q.rot;
        }
    }

    /// <summary>
    /// The local player's body: push off floors and walls with your hands to run, hop and climb (Gorilla Tag style).
    /// Your hands are the only way to move: there is no walking with a stick and no jump button.
    /// </summary>
    public sealed class Rig
    {
        public static Rig I;
        public const float HandR = .055f, BodyR = .17f, StandH = .64f, Gravity = 9.8f;
        /// <summary>Everybody has arms of the same length, so nobody is faster than the others.</summary>
        const float ArmK = 1.05f, ArmMax = 1.15f;
        public Transform root; public Camera cam; public Transform camT; public readonly Hand[] hands = { new Hand(0), new Hand(1) };
        public Vector3 vel, head; public Quaternion headRot = Quaternion.identity; public bool grounded, anchored; public float airTime, groundTime, bodyH = StandH, freeUntil, launchMul = 1, speedMul = 1, gravMul = 1, webUntil = -1; public Vector3 safe; public bool frozen;
        public float landSpeed; public System.Action<float> onLand; public System.Action<Hand, float> onPalm;
        Vector3 headL; bool has; readonly Vector4[] hist = new Vector4[64]; int hn; float snapReady = 1, turnHeld; CapsuleCollider cap; SphereCollider sph; readonly Collider[] buf = new Collider[24]; bool probeGround; Vector3 groundN = Vector3.up;

        public Rig(Transform parent)
        {
            I = this; root = new GameObject("Player rig").transform; root.SetParent(parent, false); camT = new GameObject("Camera").transform; camT.SetParent(root, false); cam = camT.gameObject.AddComponent<Camera>(); cam.tag = "MainCamera";
            cam.nearClipPlane = .05f; cam.farClipPlane = 140; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.fieldOfView = 78; cam.allowHDR = false; cam.cullingMask = ~(1 << K.Film | 1 << K.Window); camT.gameObject.AddComponent<AudioListener>();
            var p = new GameObject("probe") { layer = 2 }; p.transform.SetParent(parent, false); p.transform.position = new Vector3(0, -900, 0); cap = p.AddComponent<CapsuleCollider>(); cap.isTrigger = true; sph = p.AddComponent<SphereCollider>(); sph.isTrigger = true; sph.radius = HandR;
        }
        public Vector3 Feet => head + Vector3.down * bodyH;
        public Vector3 Chest => head + Vector3.down * .24f + Flat * -.05f;
        public Vector3 Flat { get { var f = (headRot * Vector3.forward).Flat(); if (f.sqrMagnitude < .02f) f = (headRot * Vector3.up).Flat() * (headRot * Vector3.forward).y * -1; return f.sqrMagnitude < 1e-4f ? Vector3.forward : f.normalized; } }
        public float Yaw => U.YawOf(Flat);

        public void Teleport(Vector3 feet, float yaw)
        {
            headL = Inp.headPos; root.rotation = Quaternion.Euler(0, yaw - (Quaternion.Inverse(root.rotation) * Quaternion.LookRotation(Flat)).eulerAngles.y, 0); bodyH = StandH; root.position += feet + Vector3.up * (StandH + .02f) - root.TransformPoint(headL);
            head = root.TransformPoint(headL); vel = Vector3.zero; safe = feet; for (int i = 0; i < hist.Length; i++) hist[i] = Vector4.zero; foreach (var h in hands) { h.climb = false; h.raw = h.pos = Reach(h); if (Physics.CheckSphere(h.pos, HandR, K.HandMask)) h.pos = Chest; } has = true; airTime = 0; if (Inp.mode != Inp.Mode.XR) { camT.localPosition = Inp.headPos; camT.localRotation = Inp.headRot; }
        }
        /// <summary>Sticky spider web: slow hands and small jumps until it wears off or you shake it off.</summary>
        public bool Webbed => Time.time < webUntil; float lostT; float Push => launchMul * speedMul * (Webbed ? .42f : 1);
        /// <summary>Throws the player through the air.</summary>
        public void Launch(Vector3 v, bool add = false) { vel = add ? vel + v : v; freeUntil = Time.time + .18f; foreach (var h in hands) { h.touch = false; } grounded = false; }

        Vector3 Reach(Hand h)
        {
            var p = root.TransformPoint((h.i == 0 ? Inp.L : Inp.R).pos); var c = head + Vector3.down * .16f; return c + Vector3.ClampMagnitude((p - c) * ArmK, ArmMax);
        }
        void Caps(Vector3 p, out Vector3 a, out Vector3 b) { a = p + Vector3.up * (.08f - BodyR + .06f); b = p + Vector3.down * (bodyH - BodyR); if (b.y > a.y) b.y = a.y; }
        Vector3 Depen(Vector3 p)
        {
            for (int it = 0; it < 3; it++)
            {
                Caps(p, out var a, out var b); int n = Physics.OverlapCapsuleNonAlloc(a, b, BodyR, buf, K.Solid, QueryTriggerInteraction.Ignore); if (n == 0) break; cap.radius = BodyR; cap.height = a.y - b.y + BodyR * 2; var c = (a + b) * .5f; bool moved = false;
                for (int i = 0; i < n; i++) if (Physics.ComputePenetration(cap, c, Quaternion.identity, buf[i], buf[i].transform.position, buf[i].transform.rotation, out var dir, out var dist)) { p += dir * (dist + .001f); c += dir * (dist + .001f); moved = true; float vn = Vector3.Dot(vel, dir); if (vn < 0) vel -= dir * vn; }
                if (!moved) break;
            }
            return p;
        }
        Vector3 MoveBody(Vector3 p, Vector3 d, bool step)
        {
            p = Depen(p);
            for (int it = 0; it < 4; it++)
            {
                float len = d.magnitude; if (len < 1e-5f) break; var dir = d / len; Caps(p, out var a, out var b);
                if (!Physics.CapsuleCast(a, b, BodyR - .004f, dir, out var hit, len + .008f, K.Solid, QueryTriggerInteraction.Ignore)) { p += d; break; }
                float adv = Mathf.Max(0, hit.distance - .008f); p += dir * adv; float left = len - adv; if (left <= 0) break;
                if (step && hit.normal.y < .35f && dir.y < .5f)
                {
                    var fd = dir.Flat(); if (fd.sqrMagnitude > .01f)
                    {
                        fd.Normalize(); var up = p + Vector3.up * .36f; Caps(up, out a, out b);
                        if (!Physics.CheckCapsule(a, b, BodyR - .01f, K.Solid, QueryTriggerInteraction.Ignore) && !Physics.CapsuleCast(a, b, BodyR - .01f, fd, .07f, K.Solid, QueryTriggerInteraction.Ignore))
                        { up += fd * .06f; Caps(up, out a, out b); if (Physics.CapsuleCast(a, b, BodyR - .01f, Vector3.down, out var h2, .37f, K.Solid, QueryTriggerInteraction.Ignore) && h2.normal.y > .6f) { p = up + Vector3.down * Mathf.Max(0, h2.distance - .01f); d = dir * Mathf.Max(0, left - .06f); continue; } }
                    }
                }
                d = Vector3.ProjectOnPlane(dir * left, hit.normal); float vn = Vector3.Dot(vel, hit.normal); if (vn < 0) vel -= hit.normal * vn;
            }
            p = Depen(p); { Caps(p, out var a, out var b); probeGround = Physics.SphereCast(b + Vector3.up * .03f, BodyR * .93f, Vector3.down, out var g, .03f + BodyR * .07f + .035f, K.Solid, QueryTriggerInteraction.Ignore) && g.normal.y > .5f; if (probeGround) groundN = g.normal; }
            return p;
        }
        bool SweepHand(Hand h, Vector3 to, float slide, out Vector3 end)
        {
            end = to; var d = to - h.pos; float len = d.magnitude; if (len < 1e-5f) return h.touch && Physics.CheckSphere(h.pos, HandR + .01f, K.HandMask, QueryTriggerInteraction.Ignore);
            if (!Physics.SphereCast(h.pos, HandR, d / len, out var hit, len + .002f, K.HandMask, QueryTriggerInteraction.Ignore)) return false;
            h.normal = hit.normal; h.hitCol = hit.collider; var at = h.pos + d / len * Mathf.Max(0, hit.distance - .003f); var al = Vector3.ProjectOnPlane(to - at, hit.normal) * slide; float l2 = al.magnitude;
            if (l2 > 1e-4f) { if (Physics.SphereCast(at, HandR, al / l2, out var h2, l2 + .002f, K.HandMask, QueryTriggerInteraction.Ignore)) at += al / l2 * Mathf.Max(0, h2.distance - .003f); else at += al; }
            end = at; return true;
        }
        void FreeHand(Hand h)
        {
            int n = Physics.OverlapSphereNonAlloc(h.pos, HandR * .9f, buf, K.HandMask, QueryTriggerInteraction.Ignore); if (n == 0) return; sph.radius = HandR;
            for (int i = 0; i < n; i++) if (Physics.ComputePenetration(sph, h.pos, Quaternion.identity, buf[i], buf[i].transform.position, buf[i].transform.rotation, out var dir, out var dist)) h.pos += dir * (dist + .003f);
        }

        /// <summary>While the game is paused you can still look around and use your hands on the menu.</summary>
        /// <summary>Your hands come back from the headset's menu. They start where they are now, so nothing counts as a swing or a push.</summary>
        public void Wake() { foreach (var h in hands) { h.Forget(); h.raw = h.pos = Reach(h); if (h.climb) { h.grabAt = h.raw; continue; } if (Physics.CheckSphere(h.pos, HandR, K.HandMask)) h.pos = Chest; } }
        public void Still(float dt)
        {
            if (Inp.mode != Inp.Mode.XR) { camT.localPosition = Inp.headPos; camT.localRotation = Inp.headRot; } headRot = root.rotation * Inp.headRot; foreach (var h in hands) { h.Read(h.i == 0 ? Inp.L : Inp.R, Mathf.Max(dt, .001f), root.rotation, Vector3.zero); h.raw = root.TransformPoint((h.i == 0 ? Inp.L : Inp.R).pos); if (!h.climb) h.pos = h.raw; }
        }
        public void Tick(float dt)
        {
            dt = Mathf.Clamp(dt, 1e-4f, .05f); if (Inp.mode != Inp.Mode.XR) { camT.localPosition = Inp.headPos; camT.localRotation = Inp.headRot; }
            if (!has) Teleport(root.position, 0); Turn(dt);
            headRot = root.rotation * Inp.headRot; var phys = root.TransformPoint(Inp.headPos); var headD = phys - head; if (headD.sqrMagnitude > 1) { headD = Vector3.zero; root.position += head - phys; phys = head; } headL = Inp.headPos;
            foreach (var h in hands) { h.Read(h.i == 0 ? Inp.L : Inp.R, dt, root.rotation, vel); h.was = h.touch; FreeHand(h); }
            // only the test mode on the PC walks with keys, because it has no real hands
            var st = Inp.mode == Inp.Mode.XR ? Vector2.zero : Inp.walk; var wish = Quaternion.Euler(0, Yaw, 0) * new Vector3(st.x, 0, st.y); if (wish.sqrMagnitude > 1) wish.Normalize(); if (wish.magnitude < .18f) wish = Vector3.zero; if (frozen) wish = Vector3.zero; wish *= 3.3f * speedMul * Owner.Fast * (Webbed ? .4f : 1); if (Webbed) foreach (var h in hands) if (h.Speed > 2.6f) webUntil -= dt * 1.6f; bool walk = wish.sqrMagnitude > .1f, free = Time.time < freeUntil;
            // hands: whatever a hand cannot move through pushes the body the other way
            var disp = Vector3.zero; int n = 0; bool climbAny = false;
            foreach (var h in hands)
            {
                h.raw = Reach(h) ; if (h.raw.y > phys.y + .02f) h.highAt = Time.time;
                if (h.climb && (!h.grip || !h.hitCol || !h.hitCol.enabled)) h.climb = false;
                if (h.gripDown && !h.climb && !frozen) { int c = Physics.OverlapSphereNonAlloc(h.pos, .13f, buf, 1 << K.Climb); if (c > 0) { h.climb = true; h.grabAt = h.pos; h.hitCol = buf[0]; h.touchAt = Time.time; Inp.Buzz(h.i, .5f, .04f); Snd.Play("grab", h.pos, .6f); } }
                if (h.climb) { disp += h.grabAt - h.raw; n++; climbAny = true; h.touch = true; continue; }
                bool hit = SweepHand(h, h.raw + (h.touch && !walk ? Vector3.down * (Gravity * 2 * dt * dt) : Vector3.zero), walk || free || frozen ? 1 : .03f, out var end); h.touch = hit; if (hit) { if (!h.was) { h.touchAt = Time.time; h.downSpeed = -h.vel.y; float imp = Mathf.Max(0, -Vector3.Dot(h.vel, h.normal)); onPalm?.Invoke(h, imp); } disp += end - h.raw; n++; }
            }
            if (n == 2 || n == 1 && hands[0].was && hands[1].was) disp *= .5f; disp = Vector3.ClampMagnitude(disp, 14 * dt + .02f); // a controller that jumps because it lost tracking must not throw you across the room
            bool hold = n > 0 && !walk && !free && !frozen || climbAny; anchored = hold;
            // only the owner can fly
            bool fly = Owner.Fly && !frozen, up = fly && Inp.R.a; if (up) { anchored = hold = climbAny; grounded = false; freeUntil = Time.time + .05f; vel = Vector3.MoveTowards(vel, headRot * Vector3.forward * (Owner.fast ? 13 : 8.5f), 38 * dt); } else if (walk && !climbAny) Ledge(wish);
            // falling and walking
            if (!hold)
            {
                if (grounded && vel.y <= .01f) { var f = vel.Flat(); f = walk ? Vector3.MoveTowards(f, wish, 26 * dt) : f * Mathf.Exp(-dt * 6.5f); vel = new Vector3(f.x, -.4f, f.z); }
                else { if (fly) { if (!up) vel = Vector3.MoveTowards(vel, new Vector3(0, -.25f, 0), 9 * dt); } else vel.y -= Gravity * gravMul * Owner.Grav * dt; if (walk) { var f = vel.Flat(); var t = Vector3.MoveTowards(f, wish, 7 * dt); if (t.magnitude <= Mathf.Max(f.magnitude, wish.magnitude) + .01f) f = t; vel = new Vector3(f.x, vel.y, f.z); } }
                vel = Vector3.ClampMagnitude(vel, 16);
            }
            float fall = -vel.y; bool wasG = grounded || wasHold; wasHold = hold;
            var push = hold ? disp : vel * dt + (n > 0 && !free ? Vector3.Project(disp, Vector3.up) * .0f : Vector3.zero);
            // ducking: the body squashes instead of being pushed up, then slowly stands again
            if (grounded && headD.y < 0) bodyH = Mathf.Max(.36f, bodyH + headD.y); else if (headD.y > 0) bodyH = Mathf.Min(StandH, bodyH + headD.y); bodyH = Mathf.MoveTowards(bodyH, StandH, dt * (grounded ? .30f : 1.2f));
            var v0 = vel; var np = MoveBody(head, headD + push, walk && (grounded || airTime < .1f)); var rootMove = np - (head + headD); root.position += rootMove; var moved = np - head - headD; head = np; bool g0 = grounded; grounded = probeGround && vel.y <= .6f && !(Time.time < freeUntil && v0.y > .5f);
            if (grounded && !wasG && fall > 1.2f) { landSpeed = fall; onLand?.Invoke(fall); }
            if (grounded || hold) { if (grounded) groundTime += dt; airTime = 0; } else { airTime += dt; groundTime = 0; } Remember(dt, climbAny);
            hist[hn++ & 63] = new Vector4(moved.x, moved.y, moved.z, dt);
            if (hold) { var avg = Vector3.zero; float tt = 0; for (int i = 1; i <= 64 && tt < .11f; i++) { var q = hist[hn - i & 63]; if (q.w <= 0) break; avg += (Vector3)q; tt += q.w; } avg /= Mathf.Max(tt, .11f); vel = avg.magnitude > .35f ? Vector3.ClampMagnitude(avg * 1.22f * Push, 7.4f * Push) : Vector3.zero; }
            foreach (var h in hands)
            {
                h.raw = Reach(h); if (h.climb) { h.pos = h.grabAt; continue; }
                if (SweepHand(h, h.raw, walk || free || frozen ? 1 : .03f, out var end)) { h.pos = end; h.touch = true; } else h.pos = h.raw;
                if ((h.raw - h.pos).sqrMagnitude > .55f * .55f) { var o = Chest; var d = h.raw - o; float l = d.magnitude; h.pos = Physics.SphereCast(o, HandR, d / l, out var hit, l, K.HandMask, QueryTriggerInteraction.Ignore) ? o + d / l * Mathf.Max(0, hit.distance - .01f) : h.raw; h.touch = false; }
            }
            // never leave anybody stuck behind a wall
            bool lost = float.IsNaN(head.x + head.y + head.z) || World.Lost(head); lostT = lost ? lostT + dt : 0; if (lostT > .5f || head.y < -20) { lostT = 0; if (Main.testing) Tests.Back(head, safe); if (float.IsNaN(head.x + head.y + head.z)) { root.position = safe; head = safe + Vector3.up; vel = Vector3.zero; } Teleport(safe, Yaw); HUD.Fade(.2f); }
        }
        /// <summary>The PC has no hands to pull itself up, so walking against something low climbs on top of it.</summary>
        void Ledge(Vector3 wish)
        {
            var d = wish.normalized; var f = Feet; if (!Physics.Raycast(f + Vector3.up * .22f, d, BodyR + .14f, K.Solid, QueryTriggerInteraction.Ignore) && !Physics.Raycast(f + Vector3.up * .5f, d, BodyR + .14f, K.Solid, QueryTriggerInteraction.Ignore)) return;
            if (!Physics.SphereCast(f + d * .42f + Vector3.up * 1.75f, .12f, Vector3.down, out var top, 1.6f, K.Solid, QueryTriggerInteraction.Ignore) || top.normal.y < .8f) return; float up = top.point.y - f.y; if (up < .05f || up > 1.4f || Physics.CheckSphere(top.point + Vector3.up * (BodyR + .1f), BodyR, K.Solid, QueryTriggerInteraction.Ignore)) return;
            vel = new Vector3(vel.x, up > .2f ? 2.9f : 1.9f, vel.z); freeUntil = Time.time + .05f; grounded = false;
        }
        bool wasHold; float safeT;
        /// <summary>Keeps the last good place to stand in mind, in case somebody has to be brought back. People who run on their hands hardly ever touch the floor with their feet, so the floor below them counts too.</summary>
        void Remember(float dt, bool climbing)
        {
            safeT += dt; if (safeT < .1f) return; Vector3 p; if (grounded) { if (groundTime < .1f || groundN.y < .9f) return; p = Feet; } else { if (climbing || !Physics.Raycast(head, Vector3.down, out var g, 3, 1 << K.World, QueryTriggerInteraction.Ignore) || g.normal.y < .9f) return; p = g.point; } if (World.NearPit(p, .9f) || World.Lost(head)) return; safeT = 0; safe = p;
        }
        void Turn(float dt)
        {
            float x = (Save.D.leftHanded ? Inp.L.stick : Inp.R.stick).x; float ang = 0; if (Inp.mode != Inp.Mode.XR || frozen || Save.D.turn == 3) x = 0;
            if (Save.D.turn == 0) { if (Mathf.Abs(x) > .2f) ang = x * 130 * dt; }
            else if (Mathf.Abs(x) < .4f) { snapReady = 1; turnHeld = 0; } else { turnHeld += dt; if (snapReady > 0 || turnHeld > .45f) { snapReady = 0; turnHeld = 0; ang = Mathf.Sign(x) * (Save.D.turn == 2 ? 30 : 45); } }
            if (ang != 0) { root.RotateAround(root.TransformPoint(Inp.headPos), Vector3.up, ang); foreach (var h in hands) if (!h.climb) h.pos = head + Quaternion.Euler(0, ang, 0) * (h.pos - head); }
        }
    }
}
