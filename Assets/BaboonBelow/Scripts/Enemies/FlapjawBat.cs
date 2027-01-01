using UnityEngine;

namespace BB
{
    /// <summary>Bat. Circles overhead, shrieks, then swoops through you.</summary>
    public sealed class FlapjawBat : Enemy
    {
        Vector3 from;
        float flap;
        protected override string DieSound => "bat";

        protected override void Setup()
        {
            Ball("Body", Vector3.zero, .24f, 1);
        }

        public override bool ParryOpen => state == EnemyState.Act && StateTime > .15f && StateTime < .5f || state == EnemyState.Wind
            && StateTime > WindupTime - .12f;
        protected override bool OwnsMotion => state == EnemyState.Act;

        float WindupTime => .55f / SpeedFactor;

        protected override void Think(float deltaTime)
        {
            if (state == EnemyState.Spawn)
            {
                position.y = Mathf.MoveTowards(position.y, 1.5f, deltaTime * 2);
                if (StateTime > .85f)
                    SetState(EnemyState.Move);
                return;
            }

            if (StunThink())
            {
                position.y = Mathf.MoveTowards(position.y, .35f, deltaTime * 2);
                return;
            }

            var player = Target;
            if (player == null)
                return;
            float want = Mathf.Max(1.15f, player.head.y + .75f + Mathf.Sin(MultiplayerManager.Clock * 1.7f + wobble) * .25f);
            if (state == EnemyState.Move || state == EnemyState.Recover)
            {
                position.y = Mathf.MoveTowards(position.y, Mathf.Min(want, 3.4f), deltaTime * 1.6f);
                var target = DirectionTo(player);
                float radius = target.magnitude;
                var tan = Vector3.Cross(Vector3.up, target / Mathf.Max(.1f, radius)) * (id % 2 == 0 ? 1 : -1);
                var direction = radius > 3.6f ? target.normalized : radius < 2.4f ? -target.normalized * .6f + tan : tan;
                Walk(direction.normalized, type.speed * SpeedFactor * (radius > 6 ? 1.3f : .75f), deltaTime, false);
                Face(target, deltaTime);
                if (state == EnemyState.Recover)
                {
                    if (StateTime > .5f)
                    {
                        cool = Helpers.RandomBetween(1.2f, 2.8f);
                        SetState(EnemyState.Move);
                    }
                }
                else if (radius < 5 && MayAttack() && World.Sees(position, player.Chest))
                {
                    SetState(EnemyState.Wind);
                }
            }
            else if (state == EnemyState.Wind)
            {
                Face(DirectionTo(player), deltaTime);
                position.y += deltaTime * .35f;
                if (StateTime > WindupTime)
                {
                    var t = player.Chest + player.velocity * .15f;
                    var vector = t - position;
                    SetState(EnemyState.Act, 0, t + vector.Flat().normalized * 1.8f + Vector3.up * .75f);
                }
            }
            else if (state == EnemyState.Act && StateTime > .85f)
            {
                SetState(EnemyState.Recover);
            }
        }

        protected override void Enter()
        {
            base.Enter();
            if (state == EnemyState.Wind)
            {
                SoundPlayer.Play("bat", position, .8f);
                Glint(null, Forward * .2f);
            }

            if (state == EnemyState.Act)
            {
                from = position;
                yaw = Helpers.YawOf(aimPoint - position);
                SoundPlayer.Play("swing", position, .8f, .7f);
            }
        }

        protected override void Shared(float deltaTime)
        {
            if (state == EnemyState.Act)
            {
                float progress = Mathf.Clamp01(StateTime / .8f);
                var mid = aimPoint - (aimPoint - from).Flat().normalized * 1.8f - Vector3.up * .75f;
                var center = Vector3.Lerp(from, mid, .62f) + Vector3.down * .1f;
                var np = progress < .55f ? BezierPoint(from, center, mid, progress / .55f)
                    : Vector3.Lerp(mid, aimPoint, (progress - .55f) / .45f);
                if (!Physics.Linecast(position, np, GameConstants.Sight))
                    position = np;
                Bite(position, .27f * scale);
            }

            flap -= deltaTime;
            if (flap < 0 && (PlayerMovement.Instance.head - position).sqrMagnitude < 36)
            {
                flap = .32f;
                SoundPlayer.Play("flap", position, .28f, 1.2f);
            }
        }

        static Vector3 BezierPoint(Vector3 start, Vector3 end, Vector3 center, float t) => Vector3.Lerp(Vector3.Lerp(start, end, t),
            Vector3.Lerp(end, center, t), t);
        protected override void Anim(float deltaTime)
        {
            float speed = state == EnemyState.Wind ? 26 : state == EnemyState.Stun ? 30 : 15;
            float forward = Mathf.Sin(Time.time * speed + wobble);
            float a = forward * 38 + 8;
            float b = Mathf.Sin(Time.time * speed + wobble - .8f) * 36;
            float spread = state == EnemyState.Wind ? Helpers.Smooth(0, WindupTime * .45f, StateTime) : 0;
            float swept = 0;
            if (spread > 0)
            {
                a = Mathf.Lerp(a, 62 + forward * 5, spread);
                b = Mathf.Lerp(b, 24, spread);
            }

            if (state == EnemyState.Act)
            {
                a = 16 + forward * 5;
                b = -34;
                swept = 46;
            }

            FindBone("Wing1_L").Rotate(0, -swept, -a);
            FindBone("Wing1_R").Rotate(0, swept, a);
            FindBone("Wing2_L").Rotate(0, 0, -b);
            FindBone("Wing2_R").Rotate(0, 0, b);
            FindBone("Body").Rotate(state == EnemyState.Wind ? -36 * spread : state == EnemyState.Act ? 30 : 6 + move * 3, 0,
                state == EnemyState.Stun ? Mathf.Sin(StateTime * 14) * 30 : 0);
            FindBone("Body").Move(Vector3.up * (-forward * .035f * (1 - spread) + spread * .16f));
        }
    }
}
