using UnityEngine;

namespace BB
{
    /// <summary>Spider. Zigzags in fast, rears up, then pounces.</summary>
    public sealed class SkitterSpider : Enemy
    {
        float height;
        Vector3 from;
        float WindupTime => .48f / SpeedFactor;
        protected override Vector3 VisOff => Vector3.up * height;
        public override Vector3 Center => position + Vector3.up * (.24f * scale + height);
        protected override bool OwnsMotion => state == EnemyState.Act;
        protected override string DieSound => "spider";
        public override bool ParryOpen => state == EnemyState.Wind && StateTime > WindupTime - .14f || state == EnemyState.Act
            && StateTime < .24f;

        protected override void Setup()
        {
            Ball("Body", new Vector3(0, .24f, .08f), .20f, 1.1f);
            Ball("Abdomen", new Vector3(0, .30f, -.18f), .24f);
        }

        protected override void Think(float deltaTime)
        {
            if (SpawnThink() || StunThink() || RockThink())
                return;
            var player = Target;
            if (player == null)
                return;
            if (state == EnemyState.Move)
            {
                var forward = World.Flow(position, player.Feet);
                if (forward == Vector3.zero)
                    forward = DirectionTo(player).normalized;
                float range = Dist;
                var side = Vector3.Cross(Vector3.up, forward) * Mathf.Sign(Mathf.Sin(MultiplayerManager.Clock * 3.1f + wobble));
                if (range < 2.2f && cool > 0)
                    forward = -forward * .7f;
                Walk((forward + side * (range < 6 ? .95f : .35f)).normalized, type.speed * SpeedFactor, deltaTime, false);
                Face(DirectionTo(player), deltaTime);
                highT = player.Feet.y - position.y > 1.6f ? highT + deltaTime : 0;
                if (highT > 2.5f && cool <= 0)
                {
                    highT = 0;
                    SetState(EnemyState.Wind, 9, player.Chest);
                    return;
                }

                if (range < 3.8f && range > .8f && MayAttack() && World.Sees(Center, player.Chest))
                    SetState(EnemyState.Wind);
            }
            else if (state == EnemyState.Wind)
            {
                Face(DirectionTo(player), deltaTime);
                if (StateTime > WindupTime)
                {
                    var target = player.Feet + player.velocity.Flat() * .22f;
                    var vector = (target - position).Flat();
                    SetState(EnemyState.Act, 0,
                        World.Clamp(position + Vector3.ClampMagnitude(vector + vector.normalized * .5f, 4.6f), radius));
                }
            }
            else if (state == EnemyState.Act)
            {
                if (StateTime > .46f)
                    SetState(EnemyState.Recover);
            }
            else if (StateTime > .6f)
            {
                cool = Helpers.RandomBetween(.8f, 1.7f);
                SetState(EnemyState.Move);
            }
        }

        protected override void Enter()
        {
            base.Enter();
            if (state == EnemyState.Wind)
            {
                SoundPlayer.Play("spider", position, .8f);
            }

            if (state == EnemyState.Act && step == 0)
            {
                from = position;
                yaw = Helpers.YawOf(aimPoint - position);
                SoundPlayer.Play("swing", position, .7f, .8f);
            }
        }

        protected override void Shared(float deltaTime)
        {
            if (state == EnemyState.Act && step == 0)
            {
                float progress = Mathf.Clamp01(StateTime / .42f);
                height = Mathf.Sin(progress * Mathf.PI) * .75f;
                position = Vector3.Lerp(from, aimPoint, progress);
                Bite(Center, .30f * scale);
            }
            else
            {
                height = Mathf.MoveTowards(height, 0, deltaTime * 5);
            }

            if (state == EnemyState.Wind && Once(WindupTime * .55f, deltaTime))
                Glint("Body", new Vector3(0, .15f, .2f));
            if (state == EnemyState.Move && move > 1 && Helpers.Chance(deltaTime * 3))
                SoundPlayer.Play("skitter", position, .35f);
        }

        protected override void Anim(float deltaTime)
        {
            float radius = Mathf.Clamp01(move / 1.2f);
            float up = state == EnemyState.Wind ? Helpers.Smooth(0, WindupTime * .6f, StateTime) : 0;
            FindBone("Body").Rotate(-34 * up, 0, 0);
            FindBone("Body").Move(new Vector3(0, .07f * up + Mathf.Abs(Mathf.Sin(phase * 9)) * .02f * radius, 0));
            FindBone("Abdomen").Rotate(24 * up + Mathf.Sin(Time.time * 3 + wobble) * 5);
            for (int i = 1; i <= 4; i++)
            {
                float angle = phase * 9 + i * 2.1f;
                float length = Mathf.Sin(angle) * 26 * radius;
                float h = Mathf.Max(0, Mathf.Cos(angle)) * 22 * radius;
                float tw = Mathf.Sin(Time.time * 2 + i) * 2;
                float lift = (i <= 2 ? 48 : -6) * up;
                if (state == EnemyState.Act && height > .05f)
                {
                    lift = 22;
                    length = (i - 2.5f) * 16;
                }

                if (state == EnemyState.Stun)
                {
                    h = 26 + Mathf.Sin(StateTime * 20 + i) * 12;
                }

                FindBone("Leg" + i + "_L").Rotate(0, length + tw, -h - lift);
                FindBone("Leg" + i + "_R").Rotate(0, length + tw, h + lift);
            }
        }
    }
}
