using UnityEngine;

namespace BB
{
    /// <summary>The Mandrill King. Uses the same body as you, just much, much bigger.</summary>
    public sealed partial class MandrillKingBoss : BossEnemy
    {
        protected override Transform HitBone(string name) => made && baboon != null ? baboon.BoneT(name) : null;
        const float Size = 3.3f;
        BaboonModel baboon;
        Vector3 hipPosition, leftHand, rightHand, from, leftGoal, rightGoal;
        float airTime, sway, handPh;
        int waves, shots;
        BodyPart headP;
        bool made;
        float WindupTime => (step == 1 ? .95f : step == 2 ? .75f : step == 5 ? .9f : .7f) / Quick;

        float LeapT => 1.0f / Mathf.Sqrt(Quick);
        public override Vector3 Center => made ? hipPosition - Vector3.up * .35f * Size : position + Vector3.up;
        public override Vector3 AimPoint => Center;
        public override float Bound => 3.3f;
        protected override bool OwnsMotion => state == EnemyState.Act && step == 2;
        public override bool ParryOpen => step == 5
            && (state == EnemyState.Wind && StateTime > WindupTime - .26f || state == EnemyState.Act && StateTime < .08f);

        protected override void Setup()
        {
            baboon = new BaboonModel(GameManager.Instance.transform, false, "King", Size) { turnSpeed = 60, wrist = .05f };
            material = baboon.material;
            material.SetColor(ShaderIds.Rim, new Color(.6f, .45f, .25f));
            material.SetFloat(ShaderIds.Dis, 0);
            hipPosition = position + Vector3.up * .74f * Size;
            leftHand = position + Vector3.left;
            rightHand = position + Vector3.right;
            made = true;
            Pose(1);
            BodyPart Add(string name, Vector3 off, float range, float mul, bool weak = false)
            {
                var target = baboon.BoneT(name);
                var bodyPart = new BodyPart
                {
                    bone = target,
                    offset = target.InverseTransformPoint(target.position + Quaternion.Euler(0, yaw, 0) * off),
                    radius = range * (Size / 2.6f),
                    damageFactor = mul,
                    weak = weak
                };
                parts.Add(bodyPart);
                return bodyPart;
            }

            headP = Add("Head", new Vector3(0, .22f, .1f), .42f, 1.2f);
            Add("Chest", new Vector3(0, .2f, 0), .50f, .9f);
            Add("Body", new Vector3(0, .1f, 0), .46f, .9f);
            Add("Hand_L", Vector3.zero, .24f, .7f);
            Add("Hand_R", Vector3.zero, .24f, .7f);
            Add("LowerArm_L", Vector3.zero, .22f, .7f);
            Add("LowerArm_R", Vector3.zero, .22f, .7f);
        }

        protected override void Entered()
        {
            if (state == EnemyState.Spawn)
                SoundPlayer.Play("roar_king", position, 1);
        }

        protected override void Think(float deltaTime)
        {
            var player = Target;
            if (state == EnemyState.Spawn)
            {
                if (StateTime > 2.8f)
                    SetState(EnemyState.Move);
                return;
            }

            if (state == EnemyState.Stun)
            {
                if (StateTime > stunFor)
                {
                    cool = .3f;
                    SetState(EnemyState.Move);
                }

                return;
            }

            if (player == null)
                return;
            if (state == EnemyState.Move)
            {
                float radius = Dist;
                if (radius > 2.6f)
                    Walk(World.FlowBig(position, player.Feet, DirectionTo(player).normalized), type.speed * Quick * (radius > 6 ? 1.4f : 1),
                        deltaTime);
                else
                    Face(DirectionTo(player), deltaTime);
                if (cool > 0)
                    return;
                int a = radius < 3.5f ? Pick((1, 3f), (5, 3f), (2, 1.2f), (7, .4f)) : radius < 6
                    ? Pick((2, 3f), (3, 2f), (4, 1.6f), (1, .5f), (7, .4f)) : Pick((2, 3f), (3, 3f), (4, 2f));
                if (a == 7 && phase2 == 2)
                    a = 1;
                SetState(EnemyState.Wind, a, player.Feet);
            }
            else if (state == EnemyState.Wind)
            {
                if (StateTime < WindupTime * .8f || step == 3 || step == 4)
                    Face(DirectionTo(player), deltaTime, 1.5f);
                if (step == 7)
                {
                    if (StateTime > 2.4f)
                    {
                        cool = .2f;
                        SetState(EnemyState.Move);
                    }

                    return;
                }

                if (step == 8)
                {
                    if (StateTime > 1.6f)
                    {
                        Minions(2 + phase2 + Player.All.Count / 2, EnemyKind.Rattler, EnemyKind.Fuseling, EnemyKind.Skitter,
                            EnemyKind.Flapjaw);
                        SetState(EnemyState.Move);
                        cool = .5f;
                    }

                    return;
                }

                if (StateTime > WindupTime)
                {
                    shots = 0;
                    waves = 0;
                    var target = step == 2 ? World.Clamp(player.Feet + player.velocity.Flat() * .35f - DirectionTo(player).normalized * 1.5f, 1.3f) : position + Forward * 1.9f;
                    SetState(EnemyState.Act, step, target);
                    if (step == 4)
                    {
                        var offset = rightHand;
                        Projectile.Fire(ProjectileKind.Banana, new Vector3(offset.x, .85f, offset.z),
                            (player.Chest - offset).Flat().normalized * 9.5f, type.damage * .8f * dmgMul, 0, 0, 0, -1);
                        if (phase2 > 0)
                            Projectile.Fire(ProjectileKind.Banana, new Vector3(offset.x, .85f, offset.z),
                                Quaternion.Euler(0, 32, 0) * (player.Chest - offset).Flat().normalized * 9.5f, type.damage * .8f * dmgMul,
                                0, 0, 0, -1);
                        SoundPlayer.Play("throw", offset, 1, .7f);
                    }
                }
            }
            else if (state == EnemyState.Act)
            {
                if (step == 1)
                {
                    int number = 1 + phase2;
                    if (waves < number && StateTime > .14f + waves * .55f)
                    {
                        waves++;
                        Ring(aimPoint, 6.4f, 9, .75f);
                    }

                    if (StateTime > .2f + (number - 1) * .55f + .1f)
                        SetState(EnemyState.Recover, 1, aimPoint);
                }
                else if (step == 2)
                {
                    if (StateTime > LeapT)
                    {
                        position = aimPoint;
                        Ring(position, 6.4f, 7 + phase2, .8f);
                        if (phase2 == 2 && count++ % 3 != 2)
                        {
                            SetState(EnemyState.Wind, 2, player.Feet);
                            stateStart -= .35f;
                        }
                        else
                        {
                            SetState(EnemyState.Recover, 2, aimPoint);
                        }
                    }
                }
                else if (step == 3)
                {
                    int number = 3 + phase2 + (Player.All.Count - 1);
                    if (shots < number && StateTime > shots * .28f)
                    {
                        var players = StandingPlayers;
                        if (players.Count > 0)
                        {
                            var otherPlayer = players[shots % players.Count];
                            var offset = shots % 2 == 0 ? rightHand : leftHand;
                            var target = otherPlayer.Feet + Vector3.up * .3f + otherPlayer.velocity.Flat() * .7f;
                            Projectile.Fire(ProjectileKind.Bomb, offset,
                                Helpers.LobVelocity(offset, target, Mathf.Clamp((target - offset).Flat().magnitude / 7, .75f, 1.4f), 9.8f),
                                type.damage * .85f * dmgMul, 0, 0, 0, -1);
                            SoundPlayer.Play("throw", offset, .8f);
                        }

                        shots++;
                    }

                    if (StateTime > number * .28f + .2f)
                        SetState(EnemyState.Recover, 3);
                }
                else if (StateTime > .45f)
                {
                    SetState(EnemyState.Recover, step);
                }
            }
            else if (StateTime > (step == 1 || step == 2 ? 1.5f : .8f) / Mathf.Sqrt(Quick))
            {
                cool = Helpers.RandomBetween(.3f, 1.0f) / Quick;
                SetState(EnemyState.Move);
            }
        }

        public override void OnParry()
        {
            stunFor = 3.4f;
            SetState(EnemyState.Stun);
        }

        protected override void CheckPhase(float before)
        {
            int want = Hp01 < .33f ? 2 : Hp01 < .66f ? 1 : 0;
            if (want > phase2)
            {
                phase2 = want;
                MultiplayerManager.SendToAll(Tell(want));
                SetState(EnemyState.Wind, 8);
            }
        }

        public override void OnMessage(int code, MessageBuffer message)
        {
            phase2 = code;
            SoundPlayer.Play("roar_king", Center, 1);
            GameMenus.Toast(code == 1 ? "THE KING IS ANGRY!" : "THE KING HAS GONE BANANAS!", "", 2.4f, type.color);
            if (code == 2)
                material.SetColor(ShaderIds.Rim, new Color(1.4f, .35f, .2f));
        }

        protected override void Enter()
        {
            base.Enter();
            if (state == EnemyState.Wind)
            {
                if (step == 1)
                    VisualEffects.Warn(position + Forward * 1.9f, 2.4f, new Color(1, .45f, .2f), WindupTime + .1f);
                if (step == 7 || step == 8)
                    SoundPlayer.Play("roar_king", Center, 1, step == 7 ? 1.2f : 1);
                else
                    SoundPlayer.Play("ooh", Center, .8f, .55f);
                if (step == 5)
                    VisualEffects.Warn(position + Forward * 2.2f, 2.1f, new Color(1, .85f, .3f), WindupTime);
            }

            if (state == EnemyState.Act && step == 2)
            {
                from = position;
                SoundPlayer.Play("jump", position, 1, .6f);
                VisualEffects.Warn(aimPoint, 2.7f, new Color(1, .35f, .2f), LeapT);
                VisualEffects.Dust(position, 10, 1.6f, new Color(.55f, .5f, .5f, .5f));
            }

            if (state == EnemyState.Recover && step == 2)
            {
                position = aimPoint;
                Quake(position, 2.8f, new Color(1, .75f, .3f));
                struck = false;
                Near01(position, 2.5f, 1.25f, 6);
            }
        }

        float beatT;
    }
}
