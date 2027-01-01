using UnityEngine;

namespace BB
{
    /// <summary>Bouncy slime. Hops at you, squashes down, then leaps. Big ones split in two.</summary>
    public sealed class GloopSlime : Enemy
    {
        float height;
        Vector3 from;
        protected override void Setup()
        {
            Ball("Body", new Vector3(0, .22f, 0), .33f);
        }

        protected override string DieSound => "gloop_die";
        protected override Vector3 VisOff => Vector3.up * height;
        public override Vector3 Center => position + Vector3.up * (.25f * scale + height);
        protected override bool OwnsMotion => state == EnemyState.Act;
        public override bool ParryOpen => state == EnemyState.Act && StateTime < .2f || state == EnemyState.Wind
            && StateTime > .34f / SpeedFactor;

        float WindupTime => .52f / SpeedFactor;

        protected override void Think(float deltaTime)
        {
            if (SpawnThink() || StunThink() || RockThink())
                return;
            if (state == EnemyState.Move)
            {
                float repeat = Mathf.Repeat(MultiplayerManager.Clock * 1.25f * SpeedFactor + wobble, 1);
                if (repeat < .55f)
                {
                    if (Chase(type.speed * 1.7f * SpeedFactor, deltaTime))
                        return;
                }
                else
                {
                    Face(DirectionTo(Target), deltaTime);
                }

                if (Dist < 2.5f && MayAttack() && World.Sees(Center, Target.Chest))
                    SetState(EnemyState.Wind);
            }
            else if (state == EnemyState.Wind)
            {
                Face(DirectionTo(Target), deltaTime);
                if (StateTime > WindupTime)
                {
                    var player = Target;
                    var target = player == null ? position + Forward * 2 : player.Feet + player.velocity.Flat() * .2f;
                    var vector = (target - position).Flat();
                    SetState(EnemyState.Act, 0,
                        World.Clamp(position + Vector3.ClampMagnitude(vector + vector.normalized * .35f, 3.4f), radius));
                }
            }
            else if (state == EnemyState.Act)
            {
                if (StateTime > .55f)
                    SetState(EnemyState.Recover);
            }
            else if (StateTime > .55f)
            {
                cool = Helpers.RandomBetween(.7f, 1.8f);
                SetState(EnemyState.Move);
            }
        }

        protected override void Enter()
        {
            base.Enter();
            if (state == EnemyState.Act && step == 0)
            {
                from = position;
                SoundPlayer.Play("gloop_hop", position, .7f, .9f);
                yaw = Helpers.YawOf(aimPoint - position);
            }

            if (state == EnemyState.Wind)
            {
                if (step == 0)
                    SoundPlayer.Play("gloop_hop", position, .3f, .6f);
            }

            if (state == EnemyState.Recover)
            {
                squash = 1;
                VisualEffects.Dust(position, 4, .5f, new Color(.5f, .9f, .6f, .4f));
            }
        }

        protected override void Shared(float deltaTime)
        {
            if (state == EnemyState.Act && step == 0)
            {
                float progress = Mathf.Clamp01(StateTime / .5f);
                height = Mathf.Sin(progress * Mathf.PI) * .85f;
                position = Vector3.Lerp(from, aimPoint, progress);
                Bite(Center, .34f * scale);
            }
            else if (state == EnemyState.Move)
            {
                float repeat = Mathf.Repeat(MultiplayerManager.Clock * 1.25f * SpeedFactor + wobble, 1);
                height = repeat < .55f ? Mathf.Sin(repeat / .55f * Mathf.PI) * .26f : 0;
            }
            else
            {
                height = Mathf.MoveTowards(height, 0, deltaTime * 4);
            }

            if (state == EnemyState.Wind && Once(WindupTime * .65f, deltaTime))
                Glint("Top", Vector3.up * .1f);
        }

        protected override void Anim(float deltaTime)
        {
            float repeat = Mathf.Repeat(MultiplayerManager.Clock * 1.25f * SpeedFactor + wobble, 1);
            float sq = Mathf.Sin(Time.time * 4 + wobble) * .03f;
            if (state == EnemyState.Move)
                sq += repeat < .55f ? .16f * Mathf.Sin(repeat / .55f * Mathf.PI) - .03f : -.22f * Helpers.Bump((repeat - .55f) / .45f);
            if (state == EnemyState.Wind)
                sq = -.34f * Helpers.Smooth(0, WindupTime * .6f, StateTime) + Mathf.Sin(StateTime * 60) * .02f;
            if (state == EnemyState.Act)
                sq = .28f * (1 - StateTime / .5f);
            if (state == EnemyState.Stun)
                sq = -.2f + Mathf.Sin(StateTime * 18) * .05f;
            FindBone("Body").Scale(1 - sq * .55f, 1 + sq, 1 - sq * .55f);
            FindBone("Top").Rotate(-Mathf.Clamp(move * 7, 0, 30) + Mathf.Sin(Time.time * 7 + wobble) * 6, 0,
                Mathf.Sin(Time.time * 5.3f + wobble) * 8);
        }

        protected override void Died(HitInfo hit)
        {
            if (MultiplayerManager.IsHost && scale > .85f && !hit.back && !DungeonRun.clearing)
            {
                for (int i = 0; i < 2; i++)
                {
                    int s = i == 0 ? -1 : 1;
                    var side = Vector3.Cross(Vector3.up, hit.direction.Flat().sqrMagnitude > .01f ? hit.direction.Flat().normalized
                        : Forward) * s;
                    Spawn(EnemyKind.Gloop, World.Clamp(position + side * .45f, .3f), yaw, EliteKind.None, maxHp / type.health * .30f,
                        dmgMul * .65f, scale * .6f, EnemyState.Move);
                }
            }

            base.Died(hit);
        }
    }
}
