using UnityEngine;

namespace BB
{
    /// <summary>Skeleton. Raises its arm, glints, swings. Hit it on the glint to parry. Some throw bones.</summary>
    public sealed class RattlerSkeleton : Enemy
    {
        protected override string DieSound => "bone_break";

        float WindupTime => (step == 2 ? .75f : .68f) / SpeedFactor;

        bool Thrower => id % 3 == 0;
        public override bool ParryOpen => step != 2 && step != 9
            && (state == EnemyState.Wind && StateTime > WindupTime - .26f || state == EnemyState.Act && StateTime < .10f);

        protected override void Setup()
        {
            Ball("Head", new Vector3(0, 1.08f, 0), .14f, 1.25f, false);
            Ball("Chest", new Vector3(0, .80f, 0), .19f);
            Ball("Body", new Vector3(0, .5f, 0), .17f);
            Ball("UpLeg_L", new Vector3(-.08f, .25f, 0), .12f, .8f);
            Ball("UpLeg_R", new Vector3(.08f, .25f, 0), .12f, .8f);
        }

        protected override void Think(float deltaTime)
        {
            if (SpawnThink() || StunThink() || RockThink())
                return;
            if (state == EnemyState.Move)
            {
                if (Dist > 1.15f * scale)
                {
                    if (Chase(type.speed * SpeedFactor * (Dist > 5 ? 1.35f : 1), deltaTime))
                        return;
                }
                else
                {
                    Face(DirectionTo(Target), deltaTime);
                    if (cool > 0)
                        Walk(-DirectionTo(Target).normalized + Vector3.Cross(Vector3.up, DirectionTo(Target).normalized) * (id % 2 == 0 ? 1
                            : -1), type.speed * .45f, deltaTime, false);
                }

                if (Dist < 1.5f * scale && Target != null && Target.Feet.y - position.y < 1.1f)
                {
                    if (MayAttack())
                        SetState(EnemyState.Wind, DungeonRun.floor >= 2 && Helpers.Chance(.35f) ? 1 : 0);
                }
                else if (Thrower && Dist > 3 && Dist < 9 && cool <= 0 && World.Sees(Center, Target.Chest) && MayAttack(false))
                {
                    SetState(EnemyState.Wind, 2);
                }
            }
            else if (state == EnemyState.Wind)
            {
                if (StateTime < WindupTime * .75f)
                    Face(DirectionTo(Target), deltaTime, step == 2 ? 1 : .6f);
                if (StateTime > WindupTime)
                {
                    SetState(EnemyState.Act, step, Target != null ? Target.Chest : position + Forward);
                    if (step == 2)
                    {
                        var forward = FindBone("LoArm_R").transform.position;
                        var vector = (aimPoint - forward).normalized * 8.2f;
                        Projectile.Fire(ProjectileKind.Bone, forward, vector, type.damage * .75f * dmgMul, 0, 0, 0, -1);
                        SoundPlayer.Play("throw", forward, .7f);
                    }
                }
            }
            else if (state == EnemyState.Act)
            {
                World.MoveFoe(ref position,
                    Forward * (step == 2 ? 0 : StateTime < .2f && Target != null
                    ? Mathf.Clamp((Dist - .5f * scale) / Mathf.Max(.04f, .17f - StateTime), 0, 5.5f) : 0) * deltaTime, radius, false,
                    false);
                if (StateTime > .30f)
                {
                    if (step == 1)
                    {
                        step = 0;
                        SetState(EnemyState.Wind, 3);
                    }
                    else
                    {
                        SetState(EnemyState.Recover, step);
                    }
                }
            }
            else if (StateTime > (step == 2 ? .5f : .75f))
            {
                cool = Helpers.RandomBetween(.5f, 1.5f);
                SetState(EnemyState.Move);
            }
        }

        protected override void Enter()
        {
            base.Enter();
            if (state == EnemyState.Wind)
            {
                SoundPlayer.Play("rattle", Center, .6f);
                if (step == 3)
                    stateStart -= WindupTime * .45f;
            }

            if (state == EnemyState.Act && step != 2 && step != 9)
                SoundPlayer.Play("swing_heavy", Center, .7f, 1.2f);
        }

        protected override void Shared(float deltaTime)
        {
            if (state == EnemyState.Wind && step != 2 && step != 9 && Once(WindupTime - .27f, deltaTime))
                Glint("LoArm_R", new Vector3(0, .1f, .1f));
            if (state == EnemyState.Act && step != 2 && step != 9 && StateTime > .05f && StateTime < .28f)
                Bite(position + Vector3.up * .7f * scale + Forward * .55f * scale, .55f * scale, 1);
        }

        protected override void Anim(float deltaTime)
        {
            float width = Mathf.Sin(phase * 5.2f);
            float amount = Mathf.Clamp01(move / 1.2f);
            float sine = Mathf.Sin(Time.time * 2.4f + wobble);
            float ar = -10 - width * 26 * amount;
            float al = -10 + width * 26 * amount;
            float er = -28;
            float chx = 6 + sine * 2;
            float chy = width * 7 * amount;
            float hy = 0;
            float jaw = 4 + 3 * sine;
            float bob = Mathf.Abs(Mathf.Cos(phase * 5.2f)) * .035f * amount;
            if (state == EnemyState.Wind)
            {
                float progress = Helpers.Smooth(0, WindupTime * .55f, StateTime);
                float tr = Mathf.Sin(StateTime * 55) * 1.5f * Helpers.Smooth(WindupTime * .5f, WindupTime, StateTime);
                ar = Mathf.Lerp(ar, step == 2 || step == 9 ? -140 : -168, progress) + tr;
                er = Mathf.Lerp(er, -70, progress);
                chy = Mathf.Lerp(chy, 28, progress);
                chx = Mathf.Lerp(chx, -12, progress);
                jaw = 18 * progress;
                al = Mathf.Lerp(al, -40, progress);
            }
            else if (state == EnemyState.Act)
            {
                float progress = Helpers.Smooth(0, .13f, StateTime);
                ar = Mathf.Lerp(-168, -28, progress);
                er = Mathf.Lerp(-70, -8, progress);
                chy = Mathf.Lerp(28, -34, progress);
                chx = Mathf.Lerp(-12, 26, progress);
                jaw = 30;
            }
            else if (state == EnemyState.Recover)
            {
                float progress = Helpers.Smooth(.25f, .75f, StateTime);
                ar = Mathf.Lerp(-28, ar, progress);
                chy = Mathf.Lerp(-34, chy, progress);
                chx = Mathf.Lerp(26, chx, progress);
            }
            else if (state == EnemyState.Stun)
            {
                chx = 20 + Mathf.Sin(StateTime * 9) * 6;
                hy = Mathf.Sin(StateTime * 12) * 30;
                ar = al = 12;
                jaw = 26;
            }

            FindBone("Body").Move(new Vector3(0, bob - (state == EnemyState.Stun ? .05f : 0), 0));
            FindBone("Chest").Rotate(chx, chy, 0);
            FindBone("Head").Rotate(-chx * .6f, -chy * .8f + hy, sine * 3);
            FindBone("Jaw").Rotate(jaw);
            FindBone("UpArm_R").Rotate(ar, 0, 6);
            FindBone("LoArm_R").Rotate(er);
            FindBone("UpArm_L").Rotate(al, 0, -6);
            FindBone("LoArm_L").Rotate(-28);
            float lg = state == EnemyState.Act ? 1 : 0;
            FindBone("UpLeg_L").Rotate(width * 34 * amount - lg * 24);
            FindBone("UpLeg_R").Rotate(-width * 34 * amount + lg * 20);
            FindBone("LoLeg_L").Rotate(Mathf.Max(0, -width) * 46 * amount + lg * 10);
            FindBone("LoLeg_R").Rotate(Mathf.Max(0, width) * 46 * amount + lg * 14);
        }
    }
}
