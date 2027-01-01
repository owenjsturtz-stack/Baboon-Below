using UnityEngine;

namespace BB
{
    /// <summary>Looks exactly like a treasure chest. Until it bites.</summary>
    public sealed class MimicChest : Enemy
    {
        float height;
        Vector3 from;
        float WindupTime => .55f / SpeedFactor;
        protected override Vector3 VisOff => Vector3.up * height;
        public override Vector3 Center => position + Vector3.up * (.3f * scale + height);
        protected override bool OwnsMotion => state == EnemyState.Act;
        protected override string DieSound => "break_wood";

        protected override void Setup()
        {
            Ball("Body", new Vector3(0, .26f, 0), .34f);
            Ball("Tongue", new Vector3(0, .32f, .2f), .16f, 1.6f, true);
        }

        public override bool ParryOpen => state == EnemyState.Wind && StateTime > WindupTime - .22f || state == EnemyState.Act
            && StateTime < .16f;

        protected override void Entered()
        {
        }

        public override Vector3 AimPoint => Center;

        protected override void Think(float deltaTime)
        {
            if (state == EnemyState.Hide)
            {
                knockback = Vector3.zero;
                foreach (var player in Player.All)
                {
                    if (!player.down && (player.head - position).Flat().magnitude < 1.7f)
                    {
                        targetId = player.id;
                        Reveal();
                        return;
                    }
                }

                return;
            }

            if (StunThink())
                return;
            if (state == EnemyState.Spawn)
            {
                SetState(EnemyState.Move);
                return;
            }

            if (state == EnemyState.Move)
            {
                float repeat = Mathf.Repeat(MultiplayerManager.Clock * 2 + wobble, 1);
                if (repeat < .6f)
                {
                    if (Chase(type.speed * 1.5f * SpeedFactor, deltaTime))
                        return;
                }

                if (Dist < 2.9f && MayAttack())
                    SetState(EnemyState.Wind);
            }
            else if (RockThink())
            {
                return;
            }
            else if (state == EnemyState.Wind)
            {
                Face(DirectionTo(Target), deltaTime);
                if (StateTime > WindupTime)
                {
                    var vector = DirectionTo(Target);
                    SetState(EnemyState.Act, 0,
                        World.Clamp(position + Vector3.ClampMagnitude(vector + vector.normalized * .3f, 3.4f), radius));
                }
            }
            else if (state == EnemyState.Act)
            {
                if (StateTime > .42f)
                {
                    if (Helpers.Chance(.4f))
                        SetState(EnemyState.Wind);
                    else
                        SetState(EnemyState.Recover);
                }
            }
            else if (StateTime > .9f)
            {
                cool = Helpers.RandomBetween(.4f, 1.1f);
                SetState(EnemyState.Move);
            }
        }

        protected override void Reveal()
        {
            SetState(EnemyState.Wind);
            GameMenus.ToastAll("MIMIC!", "", 2, new Color(1, .5f, .3f));
            DungeonRun.MimicWoke(this);
        }

        protected override void Enter()
        {
            base.Enter();
            if (state == EnemyState.Wind)
                SoundPlayer.Play("roar_worm", position, .45f, 1.7f);
            if (state == EnemyState.Act)
            {
                from = position;
                yaw = Helpers.YawOf(aimPoint - position);
                SoundPlayer.Play("hit_rock", position, .5f, .8f);
            }
        }

        protected override void Shared(float deltaTime)
        {
            if (state == EnemyState.Act)
            {
                float progress = Mathf.Clamp01(StateTime / .38f);
                height = Mathf.Sin(progress * Mathf.PI) * .5f;
                position = Vector3.Lerp(from, aimPoint, progress);
                Bite(Center + Forward * .15f, .36f * scale, 1, 4);
            }
            else if (state == EnemyState.Move)
            {
                height = Mathf.Max(0, Mathf.Sin(Mathf.Repeat(MultiplayerManager.Clock * 2 + wobble, 1) / .6f * Mathf.PI)) * .22f;
            }
            else
            {
                height = Mathf.MoveTowards(height, 0, deltaTime * 4);
            }

            if (state == EnemyState.Wind && Once(WindupTime * .55f, deltaTime))
                Glint("Lid", new Vector3(0, .1f, .3f));
        }

        protected override void Anim(float deltaTime)
        {
            if (state == EnemyState.Hide)
            {
                FindBone("Lid").Rotate(0);
                FindBone("Tongue").Scale(.01f, .01f, .01f);
                FindBone("Leg_L").Move(Vector3.up * .15f);
                FindBone("Leg_R").Move(Vector3.up * .15f);
                FindBone("Body").Rotate(0, 0, Mathf.Repeat(Time.time + wobble, 6) < .3f ? Mathf.Sin(Time.time * 40) * 1.2f : 0);
                return;
            }

            FindBone("Tongue").Scale(1, 1, 1);
            FindBone("Leg_L").Move(Vector3.zero);
            FindBone("Leg_R").Move(Vector3.zero);
            float width = Mathf.Sin(Time.time * 12);
            float open = state == EnemyState.Wind ? 62 * Helpers.Smooth(0, WindupTime * .5f, StateTime) : state == EnemyState.Act
                ? 62 * (1 - Helpers.Smooth(.2f, .36f, StateTime)) : state == EnemyState.Stun ? 46 + width * 8 : 20 + 14 * width;
            FindBone("Lid").Rotate(-open);
            FindBone("Tongue").Rotate(state == EnemyState.Wind ? -20 : width * 10, width * 14, 0);
            FindBone("Body").Rotate(state == EnemyState.Wind ? -16 : state == EnemyState.Act ? 14 : 0, 0, width * 3);
            FindBone("Leg_L").Rotate(width * 30);
            FindBone("Leg_R").Rotate(-width * 30);
        }
    }
}
