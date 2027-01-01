using UnityEngine;

namespace BB
{
    /// <summary>Stone giant of the Mossy Crypt. Smash the crystals on its fists after a slam, then hit its open heart.</summary>
    public sealed class MossjawBoss : BossEnemy
    {
        static readonly Vector3 fistL = new Vector3(-1.42f, .36f, .28f);
        static readonly Vector3 fistR = new Vector3(1.42f, .36f, .28f);
        Vector3 leftHand, rightHand, handL, handR;
        bool init;
        BodyPart leftCrystal, rightCrystal, core;
        float brk, lean, kneel, headY;
        bool hit1;
        float WindupTime => (step == 2 ? 1.35f : step == 5 ? .85f : 1.1f) / Quick;
        public override Vector3 Center => position + Vector3.up * 1.5f * scale;
        public override Vector3 AimPoint => state == EnemyState.Stun ? core.Position : Center;
        public override float Bound => 3.4f * scale;
        /// <summary>How much farther its blows reach because of its size.</summary>
        float Reach01 => Mathf.Lerp(1, scale, .55f);
        /// <summary>How deep it sinks to its knees, so that everybody can reach the heart.</summary>
        float KneelDepth => .42f + .28f * Mathf.Clamp01(scale - 1);

        bool Right => Vector3.Dot(aimPoint - position, Quaternion.Euler(0, yaw, 0) * Vector3.right) > 0;

        protected override void Setup()
        {
            leftHand = FindBone("LoArm_L").transform.InverseTransformPoint(root.TransformPoint(fistL));
            rightHand = FindBone("LoArm_R").transform.InverseTransformPoint(root.TransformPoint(fistR));
            Ball("Head", new Vector3(0, 2.35f, .35f), .42f, 1.1f);
            Ball("Chest", new Vector3(0, 1.75f, 0), .72f, .6f);
            Ball("Chest", new Vector3(-.8f, 2.0f, 0), .5f, .5f);
            Ball("Chest", new Vector3(.8f, 2.0f, 0), .5f, .5f);
            Ball("Body", new Vector3(0, .95f, 0), .55f, .6f);
            Ball("Leg_L", new Vector3(-.36f, .35f, 0), .34f, .6f);
            Ball("Leg_R", new Vector3(.36f, .35f, 0), .34f, .6f);
            Ball("LoArm_L", new Vector3(-1.36f, .85f, .12f), .34f, .6f);
            Ball("LoArm_R", new Vector3(1.36f, .85f, .12f), .34f, .6f);
            leftCrystal = Ball("LoArm_L", fistL, .52f, .8f, false, "crystal");
            rightCrystal = Ball("LoArm_R", fistR, .52f, .8f, false, "crystal");
            core = Ball("Chest", new Vector3(0, 1.62f, .52f), .30f, .9f);
        }

        protected override void Entered()
        {
            if (state == EnemyState.Spawn)
            {
                SoundPlayer.Play("roar_golem", position, 1);
                Quake(position, 4, type.color);
            }
        }

        protected override void Think(float deltaTime)
        {
            var player = Target;
            if (state == EnemyState.Spawn)
            {
                if (StateTime > 2.6f)
                    SetState(EnemyState.Move);
                return;
            }

            if (state == EnemyState.Stun)
            {
                if (StateTime > stunFor)
                {
                    brk = 0;
                    cool = .4f;
                    SetState(EnemyState.Move);
                }

                return;
            }

            if (player == null)
                return;
            if (state == EnemyState.Move)
            {
                float radius = Dist;
                if (radius > 2.7f * scale)
                    Walk(World.FlowBig(position, player.Feet, DirectionTo(player).normalized), type.speed * Quick * 1.15f * Reach01, deltaTime);
                else
                    Face(DirectionTo(player), deltaTime);
                if (cool > 0)
                    return;
                bool close = radius < 4.2f * scale;
                bool front = Vector3.Angle(Forward, DirectionTo(player)) < 50;
                int a;
                if (!front && radius < 4 * Reach01)
                    a = Pick((5, 3f), (2, 1f));
                else if (close)
                    a = Pick((1, 4f), (2, phase2 > 0 ? 2.4f : 1f), (5, 1.8f), (4, .5f));
                else
                    a = Pick((3, 3f), (4, phase2 > 0 ? 1.4f : .8f), (1, 0f));
                if (a == 1 && !close)
                    a = 3;
                SetState(EnemyState.Wind, a, Clamp(player.Feet));
            }
            else if (state == EnemyState.Wind)
            {
                if (step != 4 && StateTime < WindupTime * .7f)
                {
                    Face(DirectionTo(player), deltaTime, .8f);
                    aimPoint = Clamp(player.Feet + player.velocity.Flat() * .25f);
                }

                if (step == 3)
                {
                    if (StateTime > 1.1f / Quick)
                    {
                        SetState(EnemyState.Act, 3, player.Chest);
                        int number = 0;
                        foreach (var otherPlayer in StandingPlayers)
                        {
                            for (int i = 0; i < (phase2 > 0 ? 3 : 2) && number < 7; i++, number++)
                            {
                                var offset = position + Vector3.up * 3.3f * scale + Helpers.OnCircle(Helpers.RandomBetween(0, 6.3f), .4f);
                                var target = otherPlayer.Chest
                                    + (i == 0 ? otherPlayer.velocity.Flat() * .5f
                                    : Helpers.OnCircle(Helpers.RandomBetween(0, 6.3f), Helpers.RandomBetween(.8f, 1.8f)));
                                Projectile.Fire(ProjectileKind.Rock, offset,
                                    Helpers.LobVelocity(offset, target,
                                    Mathf.Clamp((target - offset).Flat().magnitude / 8, .8f, 1.5f) + i * .12f, 9.8f),
                                    type.damage * .7f * dmgMul, 0, 0, 0, -1);
                            }
                        }
                    }
                }
                else if (step == 4)
                {
                    if (StateTime > 1.2f)
                    {
                        Minions(2 + phase2 + Player.All.Count / 2, EnemyKind.Gloop, EnemyKind.Gloop, EnemyKind.Sporeling,
                            EnemyKind.Rattler);
                        SetState(EnemyState.Recover, 4);
                    }
                }
                else if (StateTime > WindupTime)
                {
                    SetState(EnemyState.Act, step, aimPoint);
                }
            }
            else if (state == EnemyState.Act)
            {
                if ((step == 1 || step == 2) && StateTime > .18f && !hit1)
                {
                    hit1 = true;
                    Ring(aimPoint, 6.2f * Mathf.Sqrt(Quick), step == 2 ? 9 : 7, .8f);
                }

                if (StateTime > (step == 5 ? .62f : step == 3 ? .5f : .3f))
                {
                    if (step == 2 && phase2 > 0 && count++ % 2 == 0)
                    {
                        SetState(EnemyState.Wind, 2, Clamp(player.Feet));
                        stateStart -= .55f;
                    }
                    else
                    {
                        SetState(EnemyState.Recover, step, aimPoint);
                    }
                }
            }
            else if (StateTime > (step == 1 || step == 2 ? 2.0f / Mathf.Sqrt(Quick) : .7f))
            {
                cool = Helpers.RandomBetween(.5f, 1.3f) / Quick;
                SetState(EnemyState.Move);
            }
        }

        Vector3 Clamp(Vector3 target)
        {
            var vector = (target - position).Flat();
            float length = vector.magnitude;
            return position + (length < .1f ? Forward : vector / length) * Mathf.Clamp(length, 1.5f * scale, 2.75f * scale);
        }

        protected override void Enter()
        {
            base.Enter();
            hit1 = false;
            if (state == EnemyState.Wind)
            {
                if (step == 1 || step == 2)
                    VisualEffects.Warn(aimPoint, (step == 2 ? 1.9f : 1.5f) * Reach01, new Color(1, .4f, .2f), WindupTime + .1f);
                if (step == 4)
                    SoundPlayer.Play("roar_golem", position, 1);
                else
                    SoundPlayer.Play("snort", position, .9f, .6f);
            }

            if (state == EnemyState.Act && step == 5)
                SoundPlayer.Play("swing_heavy", position, 1, .6f);
            if (state == EnemyState.Stun)
            {
                SoundPlayer.Play("bone_break", core.Position, 1, .7f);
                VisualEffects.Burst(VisualEffects.T.Glow, core.Position, 24, 4, .25f, .8f, type.color);
                GameMenus.Toast("ITS HEART IS OPEN!", "Hit the glowing crystal", 2.5f, type.color);
            }
        }

        public override void OnParry()
        {
        }

        protected override void CheckPhase(float before)
        {
            if (phase2 == 0 && Hp01 < .5f)
            {
                phase2 = 1;
                MultiplayerManager.SendToAll(Tell(1));
                SetState(EnemyState.Wind, 4);
            }
        }

        public override void OnMessage(int code, MessageBuffer message)
        {
            if (code == 1)
            {
                phase2 = 1;
            }
            else if (code == 2)
            {
                SoundPlayer.Play("break_pot", message.Vector(), .9f);
            }
        }

        public override void Apply(HitInfo hit, int from)
        {
            if (state == EnemyState.Recover && (step == 1 || step == 2) && StateTime < 1.6f && !dead)
            {
                brk += hit.damage;
                if (brk > maxHp * .11f)
                {
                    stunFor = 4.6f;
                    SetState(EnemyState.Stun);
                }
            }

            if (state == EnemyState.Stun)
                hit.damage *= 1.35f;
            base.Apply(hit, from);
        }

        protected override void Shared(float deltaTime)
        {
            bool open = state == EnemyState.Recover && (step == 1 || step == 2) && StateTime < 1.6f;
            leftCrystal.weak = open && (step == 2 || !Right);
            rightCrystal.weak = open && (step == 2 || Right);
            leftCrystal.damageFactor = leftCrystal.weak ? 1.1f : .6f;
            rightCrystal.damageFactor = rightCrystal.weak ? 1.1f : .6f;
            core.weak = state == EnemyState.Stun;
            core.damageFactor = state == EnemyState.Stun ? 1.5f : .9f;
            core.radius = state == EnemyState.Stun ? .42f : .30f;
            if (state == EnemyState.Act && (step == 1 || step == 2))
            {
                if (Once(.16f, deltaTime))
                {
                    Quake(aimPoint, (step == 2 ? 2.4f : 1.9f) * Reach01, new Color(1, .8f, .5f));
                    struck = false;
                    Near01(aimPoint, (step == 2 ? 1.75f : 1.35f) * Reach01, 1.2f, 5);
                }
            }

            if (state == EnemyState.Act && step == 5 && StateTime > .1f && StateTime < .55f)
            {
                var hp = handR;
                if (Bite(new Vector3(hp.x, .55f, hp.z), .62f * scale, 1.1f, 6.5f))
                {
                }
                else
                {
                    Bite(Vector3.Lerp(position + Vector3.up * .55f, new Vector3(hp.x, .55f, hp.z), .6f), .5f * scale, 1.1f, 6.5f);
                }
            }

            if (state == EnemyState.Act && step == 3 && Once(.05f, deltaTime))
                SoundPlayer.Play("throw", Center, 1, .7f);
            if (state == EnemyState.Spawn)
            {
                if (Helpers.Chance(deltaTime * 20))
                    VisualEffects.Dust(position, 2, 2.2f, new Color(.5f, .45f, .4f, .5f));
            }

            if (move > .3f)
            {
                stepT -= deltaTime;
                if (stepT < 0)
                {
                    stepT = .62f / Quick;
                    SoundPlayer.Play("stomp", position, .5f, 1.2f);
                }
            }
        }

        float stepT;
        protected override Vector3 VisOff => state == EnemyState.Spawn
            ? Vector3.up * (-3.6f * (1 - Helpers.Smooth(0, 1.7f, StateTime))) * scale : Vector3.zero;

        protected override void Anim(float deltaTime)
        {
            float width = Mathf.Sin(phase * 3.1f);
            float amount = Mathf.Clamp01(move / .5f);
            float sine = Mathf.Sin(Time.time * 1.5f);
            var rotation = Quaternion.Euler(0, yaw, 0);
            var rl = position + rotation * new Vector3(-1.55f, .42f + Mathf.Max(0, width) * .35f * amount,
                .35f + width * .5f * amount) * scale;
            var rrh = position + rotation * new Vector3(1.55f, .42f + Mathf.Max(0, -width) * .35f * amount,
                .35f - width * .5f * amount) * scale;
            var tl = rl;
            var tr = rrh;
            float ln = 4 + sine * 1.5f;
            float kn = 0;
            float tw = width * 4 * amount;
            float jaw = 5 + sine * 3;
            float speed = 9;
            if (state == EnemyState.Wind && (step == 1 || step == 2))
            {
                float progress = Helpers.Smooth(0, WindupTime * .6f, StateTime);
                var up = position + rotation * new Vector3(0, 3.7f, .5f) * scale + Random.insideUnitSphere * .03f * progress;
                if (step == 2)
                {
                    tl = Vector3.Lerp(rl, up - rotation * Vector3.right * .5f * scale, progress);
                    tr = Vector3.Lerp(rrh, up + rotation * Vector3.right * .5f * scale, progress);
                }
                else if (Right)
                {
                    tr = Vector3.Lerp(rrh, up + rotation * Vector3.right * .7f * scale, progress);
                }
                else
                {
                    tl = Vector3.Lerp(rl, up - rotation * Vector3.right * .7f * scale, progress);
                }

                ln = Mathf.Lerp(ln, -14, progress);
                jaw = 22 * progress;
                speed = 14;
            }
            else if ((state == EnemyState.Act || state == EnemyState.Recover && StateTime < 1.45f) && (step == 1 || step == 2))
            {
                var g = aimPoint + Vector3.up * .42f * scale;
                if (step == 2)
                {
                    tl = g - rotation * Vector3.right * .55f * scale;
                    tr = g + rotation * Vector3.right * .55f * scale;
                }
                else if (Right)
                {
                    tr = g;
                }
                else
                {
                    tl = g;
                }

                ln = 24;
                speed = state == EnemyState.Act ? 34 : 20;
                jaw = 28;
                if (state == EnemyState.Recover)
                    jaw = 12;
            }
            else if (state == EnemyState.Wind && step == 5)
            {
                float progress = Helpers.Smooth(0, WindupTime * .6f, StateTime);
                tr = Vector3.Lerp(rrh, position + rotation * new Vector3(2.3f, .8f, -1.1f) * scale, progress);
                tw = 34 * progress;
            }
            else if (state == EnemyState.Act && step == 5)
            {
                float progress = Helpers.Smooth(.05f, .5f, StateTime);
                float angle = Mathf.Lerp(115, -80, progress) * Mathf.Deg2Rad;
                tr = position + rotation * new Vector3(Mathf.Sin(angle) * 2.7f, .55f, Mathf.Cos(angle) * 2.7f) * scale;
                tw = Mathf.Lerp(34, -40, progress);
                ln = 14;
                speed = 40;
            }
            else if (state == EnemyState.Wind && step == 3)
            {
                float progress = Helpers.Smooth(0, .8f / Quick, StateTime);
                tl = Vector3.Lerp(rl, position + rotation * new Vector3(-.55f, 3.5f, .1f) * scale, progress);
                tr = Vector3.Lerp(rrh, position + rotation * new Vector3(.55f, 3.5f, .1f) * scale, progress);
                ln = -16 * progress;
            }
            else if (state == EnemyState.Act && step == 3)
            {
                tl = position + rotation * new Vector3(-.6f, 2, 2.2f) * scale;
                tr = position + rotation * new Vector3(.6f, 2, 2.2f) * scale;
                ln = 22;
                speed = 26;
            }
            else if (state == EnemyState.Wind && step == 4 || state == EnemyState.Spawn && StateTime > 1.4f)
            {
                tl = position + rotation * new Vector3(-2.2f, 1.7f, .3f) * scale;
                tr = position + rotation * new Vector3(2.2f, 1.7f, .3f) * scale;
                ln = -20;
                jaw = 34 + Mathf.Sin(StateTime * 40) * 4;
            }
            else if (state == EnemyState.Stun)
            {
                kn = 1;
                ln = 30;
                tl = position + rotation * new Vector3(-1.1f, .42f, 1.0f) * scale;
                tr = position + rotation * new Vector3(1.1f, .42f, 1.0f) * scale;
                jaw = 26 + sine * 6;
            }

            lean = Mathf.Lerp(lean, ln, Helpers.Damp(9, deltaTime));
            kneel = Mathf.Lerp(kneel, kn, Helpers.Damp(5, deltaTime));
            FindBone("Body").Move(new Vector3(0, -KneelDepth * kneel + Mathf.Abs(width) * .05f * amount, 0));
            FindBone("Body").Rotate(lean * .3f, 0, width * 3 * amount);
            FindBone("Chest").Rotate(lean * .7f, tw, 0);
            var hd = Target != null ? Quaternion.Inverse(rotation) * (Target.head - (position + Vector3.up * 2.9f * scale))
                : Vector3.forward;
            headY = Mathf.Lerp(headY, Mathf.Clamp(Helpers.YawOf(hd), -55, 55), Helpers.Damp(4, deltaTime));
            FindBone("Head").Rotate(-lean * .7f + Mathf.Clamp(-hd.y * 6, -5, 26), headY - tw,
                state == EnemyState.Stun ? Mathf.Sin(StateTime * 5) * 9 : 0);
            FindBone("Jaw").Rotate(jaw);
            float fold = 26 + 52 * Mathf.Clamp01(scale - 1);
            FindBone("Leg_L").Rotate(-width * 24 * amount - kneel * fold);
            FindBone("Leg_R").Rotate(width * 24 * amount - kneel * fold);
            if (!init)
            {
                init = true;
                handL = rl;
                handR = rrh;
            }

            handL = Vector3.Lerp(handL, tl, Helpers.Damp(speed, deltaTime));
            handR = Vector3.Lerp(handR, tr, Helpers.Damp(speed, deltaTime));
            Reach(FindBone("UpArm_L"), FindBone("LoArm_L"), leftHand, handL + VisOff,
                -(rotation * Vector3.right) - rotation * Vector3.forward * .6f);
            Reach(FindBone("UpArm_R"), FindBone("LoArm_R"), rightHand, handR + VisOff,
                rotation * Vector3.right - rotation * Vector3.forward * .6f);
            material.SetColor(ShaderIds.Glow,
                Color.white * (state == EnemyState.Stun ? 1.8f + Mathf.Sin(Time.time * 12) * .7f : leftCrystal.weak || rightCrystal.weak
                ? 1.4f + Mathf.Sin(Time.time * 14) * .6f : 1));
        }
    }
}
