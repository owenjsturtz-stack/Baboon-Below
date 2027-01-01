using UnityEngine;

namespace BB
{
    /// <summary>Royal guard of the Frozen Palace. His shield stops hits from the front: slam it, throw things at it or run around him.</summary>
    public sealed class RoyalGuard : Enemy
    {
        BodyPart shield;
        float guard;
        float blk = 1;
        float WindupTime => (step == 1 ? .44f : .80f) / SpeedFactor;

        bool Block => state == EnemyState.Move || state == EnemyState.Idle || state == EnemyState.Wind && step == 1
            || state == EnemyState.Act && step == 1;
        protected override string DieSound => "bone_break";
        public override bool ParryOpen => step == 0
            && (state == EnemyState.Wind && StateTime > WindupTime - .26f || state == EnemyState.Act && StateTime < .10f);

        MonsterHitShape halberd, plate;
        MonsterHitShape Plate => plate ??= MonsterHitShape.Make("Shield", HitBone);
        protected override MonsterHitShape Claw => step == 1 ? Plate : halberd ??= MonsterHitShape.Make("Halberd", HitBone);

        protected override float PartDist(BodyPart corridorPart, Vector3 point, float far, out Vector3 on) => Plate.Dist(point, far,
            out on);
        protected override void Setup()
        {
            Ball("Head", new Vector3(0, 1.17f, .03f), .17f, 1.3f);
            Ball("Chest", new Vector3(0, .86f, 0), .21f);
            Ball("Body", new Vector3(0, .56f, 0), .17f);
            Ball("UpLeg_L", new Vector3(-.09f, .36f, 0), .12f, .8f);
            Ball("UpLeg_R", new Vector3(.09f, .36f, 0), .12f, .8f);
            shield = Ball("LoArm_L", new Vector3(-.33f, .62f, .24f), .30f, .12f, false, "shield");
        }

        protected override void Think(float deltaTime)
        {
            guard = Mathf.Max(0, guard - deltaTime * maxHp * .05f);
            if (SpawnThink() || StunThink() || RockThink())
                return;
            var player = Target;
            if (player == null)
                return;
            if (state == EnemyState.Move)
            {
                float range = Dist;
                if (range > 1.75f * scale)
                {
                    if (Chase(type.speed * SpeedFactor * (range > 5 ? 1.35f : 1), deltaTime))
                        return;
                }
                else
                {
                    var target = DirectionTo(player).normalized;
                    Face(target, deltaTime);
                    if (cool > 0)
                        Walk(Vector3.Cross(Vector3.up, target) * (id % 2 == 0 ? 1 : -1) - (range < 1.15f ? target : Vector3.zero),
                            type.speed * .5f, deltaTime, false);
                }

                if (range < 2.1f * scale && player.Feet.y - position.y < 1.2f && MayAttack())
                    SetState(EnemyState.Wind, range < 1.2f && Helpers.Chance(.55f) ? 1 : 0);
            }
            else if (state == EnemyState.Wind)
            {
                if (StateTime < WindupTime * .8f)
                    Face(DirectionTo(player), deltaTime, .8f);
                if (StateTime > WindupTime)
                    SetState(EnemyState.Act, step, player.Chest);
            }
            else if (state == EnemyState.Act)
            {
                World.MoveFoe(ref position, Forward * ((step == 1 ? 4.6f : 1.6f) * Mathf.Clamp01(1 - StateTime / .26f) * deltaTime), radius,
                    false, false);
                if (StateTime > .34f)
                {
                    if (step == 1 && Helpers.Chance(.5f))
                        SetState(EnemyState.Wind, 0);
                    else
                        SetState(EnemyState.Recover, step);
                }
            }
            else if (StateTime > (step == 1 ? .45f : .95f))
            {
                cool = Helpers.RandomBetween(.7f, 1.7f);
                SetState(EnemyState.Move);
            }
        }

        public override void PartTouched(BodyPart corridorPart, float damage)
        {
            if (corridorPart.label == "shield")
            {
                SoundPlayer.Play("parry", corridorPart.Position, .8f, .8f);
                VisualEffects.Number(corridorPart.Position + Vector3.up * .3f, "BLOCK", new Color(.75f, .85f, 1), .9f);
                MultiplayerManager
                    .ToHost(MultiplayerManager.Begin(GameEvent.Status).Int(id).Byte(3).Float(damage / corridorPart.damageFactor));
            }
        }

        public override void PartHit(int i, float damage)
        {
            guard += damage;
            if (guard > maxHp * .55f)
                Open();
        }

        void Open()
        {
            guard = 0;
            stunFor = 2.4f;
            SetState(EnemyState.Stun, 1);
        }

        public override void Apply(HitInfo hit, int from)
        {
            if (Block && !dead)
            {
                if (hit.slam)
                {
                    base.Apply(hit, from);
                    if (!dead)
                        Open();
                    return;
                }

                if (hit.damage < maxHp * .16f)
                    hit.stun = 0;
            }

            base.Apply(hit, from);
        }

        protected override void Enter()
        {
            base.Enter();
            if (state == EnemyState.Wind)
                SoundPlayer.Play("armor", Center, .6f, 1.1f);
            if (state == EnemyState.Act)
                SoundPlayer.Play("swing_heavy", Center, .8f, step == 1 ? .8f : 1.05f);
            if (state == EnemyState.Stun && step == 1)
            {
                SoundPlayer.Play("bone_break", Center, .8f, .8f);
                VisualEffects.Burst(VisualEffects.T.Spark, shield.Position, 16, 3.5f, .07f, .5f, new Color(1, .85f, .5f));
                VisualEffects.Number(Center + Vector3.up * .5f, "GUARD BROKEN!", new Color(1, .85f, .3f), 1.1f);
            }
        }

        protected override void Shared(float deltaTime)
        {
            shield.disabled = !Block;
            if (state == EnemyState.Wind && step == 0 && Once(WindupTime - .27f, deltaTime))
                Glint("Head", new Vector3(.3f, .5f, .3f));
            if (state != EnemyState.Act)
                return;
            if (step == 1)
            {
                if (StateTime > .02f && StateTime < .24f)
                    Bite(position + Vector3.up * .6f * scale + Forward * .5f * scale, .36f * scale, .6f, 7);
            }
            else if (step == 0 && StateTime > .06f && StateTime < .22f)
            {
                if (!Bite(position + Vector3.up * .6f * scale + Forward * 1.35f * scale, .42f * scale, 1, 3))
                    Bite(position + Vector3.up * .7f * scale + Forward * .75f * scale, .34f * scale, 1, 3);
                if (Once(.13f, deltaTime))
                {
                    VisualEffects.Dust(position + Forward * 1.5f * scale, 6, .6f, new Color(.7f, .75f, .9f, .4f));
                    SoundPlayer.Play("hit_rock", position + Forward * 1.5f, .6f);
                }
            }
        }

        protected override void Anim(float deltaTime)
        {
            float width = Mathf.Sin(phase * 5.0f);
            float amount = Mathf.Clamp01(move / 1.1f);
            float sine = Mathf.Sin(Time.time * 2 + wobble);
            float ur = -14 - width * 10 * amount;
            float lr = 14 + width * 8 * amount;
            float chx = 4 + sine;
            float chy = width * 5 * amount;
            float hy = 0;
            blk = Mathf.MoveTowards(blk, Block ? 1 : 0, deltaTime * 6);
            float ulx = -32 * blk;
            float ulz = 24 * blk;
            float lla = 30 * blk;
            if (state == EnemyState.Wind && step == 0)
            {
                float progress = Helpers.Smooth(0, WindupTime * .6f, StateTime);
                ur = Mathf.Lerp(ur, -128, progress);
                lr = Mathf.Lerp(lr, 96, progress) + Mathf.Sin(StateTime * 50) * 1.5f * progress;
                chy = Mathf.Lerp(chy, 24, progress);
                chx = Mathf.Lerp(chx, -12, progress);
            }
            else if (state == EnemyState.Act && step == 0)
            {
                float progress = Helpers.Smooth(0, .13f, StateTime);
                ur = Mathf.Lerp(-128, -62, progress);
                lr = Mathf.Lerp(96, 158, progress);
                chy = Mathf.Lerp(24, -26, progress);
                chx = Mathf.Lerp(-12, 26, progress);
            }
            else if (state == EnemyState.Recover && step == 0)
            {
                float progress = Helpers.Smooth(.35f, .9f, StateTime);
                ur = Mathf.Lerp(-62, ur, progress);
                lr = Mathf.Lerp(158, lr, progress);
                chy = Mathf.Lerp(-26, chy, progress);
                chx = Mathf.Lerp(26, chx, progress);
            }
            else if (state == EnemyState.Wind && step == 1)
            {
                float progress = Helpers.Smooth(0, WindupTime * .7f, StateTime);
                chy = 26 * progress;
                chx = 12 * progress;
                ulx = Mathf.Lerp(ulx, -8, progress);
            }
            else if (state == EnemyState.Act && step == 1)
            {
                float progress = Helpers.Smooth(0, .10f, StateTime);
                chy = Mathf.Lerp(26, -14, progress);
                chx = 18;
                ulx = Mathf.Lerp(-8, -74, progress);
                lla = Mathf.Lerp(30, 66, progress);
            }
            else if (state == EnemyState.Stun)
            {
                chx = 24 + Mathf.Sin(StateTime * 8) * 6;
                hy = Mathf.Sin(StateTime * 11) * 26;
                ur = 16;
                lr = 10;
                ulx = 14;
                ulz = -24;
                lla = 0;
            }

            FindBone("Body").Move(new Vector3(0, Mathf.Abs(Mathf.Cos(phase * 5)) * .03f * amount - (state == EnemyState.Stun ? .05f : 0),
                0));
            FindBone("Chest").Rotate(chx, chy, 0);
            FindBone("Head").Rotate(-chx * .6f, -chy * .8f + hy, sine * 2);
            FindBone("UpArm_R").Rotate(ur, 0, 4);
            FindBone("LoArm_R").Rotate(lr);
            FindBone("UpArm_L").Rotate(ulx + width * 6 * amount, 0, ulz);
            FindBone("LoArm_L").Rotate(lla, 0, -ulz * .7f);
            float lg = state == EnemyState.Act ? 1 : 0;
            FindBone("UpLeg_L").Rotate(width * 32 * amount - lg * 26);
            FindBone("UpLeg_R").Rotate(-width * 32 * amount + lg * 20);
            FindBone("LoLeg_L").Rotate(Mathf.Max(0, -width) * 44 * amount + lg * 12);
            FindBone("LoLeg_R").Rotate(Mathf.Max(0, width) * 44 * amount + lg * 16);
        }
    }
}
