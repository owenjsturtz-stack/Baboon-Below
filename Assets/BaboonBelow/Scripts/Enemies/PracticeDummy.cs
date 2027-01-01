using UnityEngine;

namespace BB
{
    /// <summary>Practice dummy in the camp.</summary>
    public sealed class PracticeDummy : Enemy
    {
        float swing, swingSpeed;
        protected override void Setup()
        {
            Ball(null, new Vector3(0, .95f, 0), .22f);
            Ball(null, new Vector3(0, .62f, 0), .26f);
            Ball(null, new Vector3(0, 1.1f, 0), .19f, 1, true);
            state = EnemyState.Idle;
        }

        protected override void Think(float deltaTime)
        {
            health = maxHp;
            knockback = Vector3.zero;
            if (state != EnemyState.Idle)
                state = EnemyState.Idle;
        }

        public override bool Hittable => true;

        public override void Apply(HitInfo hit, int from)
        {
        }

        protected override void Anim(float deltaTime)
        {
            if (squash > .5f)
                swingSpeed += squash * deltaTime * 60;
            swingSpeed += (-swing * 60 - swingSpeed * 3) * deltaTime;
            swing += swingSpeed * deltaTime;
            FindBone("Body").Rotate(Mathf.Clamp(swing * 9, -28, 28), Mathf.Sin(Time.time * 20) * squash * 12, 0);
        }
    }
}
