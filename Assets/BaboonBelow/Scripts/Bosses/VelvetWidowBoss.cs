using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Velvet Widow, queen of the Crystal Deep. Smash her legs: when three are broken she falls down and her soft body is open.</summary>
    public sealed partial class VelvetWidowBoss : BossEnemy
    {
        sealed class Leg
        {
            public Bone upperBone, lowerBone;
            public Vector3 rest, restToe, footPosition, from, footTarget;
            public float stepTime = 1;
            public float hurt;
            public bool broken, left;
            public int rowNumber;
            public readonly List<BodyPart> parts = new List<BodyPart>();
        }

        readonly Leg[] legs = new Leg[8];
        BodyPart head, belly;
        float bodyHeight, drop, low, headY;
        bool init;
        Vector3 from;
        readonly List<(Vector3 p, float at)> fall = new List<(Vector3, float)>();
        int stabs;
        int side = 1;
        float sideAt;
        float WindupTime => (step == 1 ? .72f : step == 2 ? .70f : step == 3 ? .95f : step == 5 ? .72f : 1.15f) / Quick;

        static readonly Vector3[] knee =
        {
            new Vector3(-.73f, 1.98f, .74f),
            new Vector3(-1.01f, 2.12f, .34f),
            new Vector3(-1.01f, 2.10f, -.34f),
            new Vector3(-.73f, 1.96f, -.92f)
        };
        static readonly Vector3[] foot =
        {
            new Vector3(-1.34f, 0, 1.62f),
            new Vector3(-1.68f, 0, .62f),
            new Vector3(-1.66f, 0, -.70f),
            new Vector3(-1.28f, 0, -1.72f)
        };
        public override Vector3 Center => position + Vector3.up * ((1.40f - .55f * low) * scale + bodyHeight);
        public override Vector3 AimPoint => state == EnemyState.Stun ? belly.Position : head.Position;
        public override float Bound => 2.6f * scale;
        protected override bool OwnsMotion => state == EnemyState.Act && step == 3;
        protected override Vector3 VisOff => Vector3.up * (bodyHeight + drop);

        static Vector3 Mirror(Vector3 vector, bool l) => l ? vector : new Vector3(-vector.x, vector.y, vector.z);
        protected override void Setup()
        {
            head = Ball("Head", new Vector3(0, 1.32f, .66f), .36f, 1.15f);
            belly = Ball("Abdomen", new Vector3(0, 1.72f, -1.05f), .78f, .75f);
            Ball("Body", new Vector3(0, 1.32f, 0), .42f, .8f);
            for (int i = 0; i < 8; i++)
            {
                bool l = i < 4;
                int r = i % 4;
                string text = (r + 1) + (l ? "_L" : "_R");
                var leg = legs[i] = new Leg
                {
                    upperBone = FindBone("LegA" + text),
                    lowerBone = FindBone("LegB" + text),
                    rest = Mirror(foot[r], l),
                    left = l,
                    rowNumber = r
                };
                var mirror = Mirror(knee[r], l);
                leg.restToe = leg.lowerBone.transform.InverseTransformPoint(root.TransformPoint(leg.rest));
                leg.parts.Add(Ball("LegB" + text, Vector3.Lerp(mirror, leg.rest, .38f), .19f, .6f, false, "leg" + i));
                leg.parts.Add(Ball("LegB" + text, Vector3.Lerp(mirror, leg.rest, .60f), .19f, .6f, false, "leg" + i));
                leg.parts.Add(Ball("LegB" + text, Vector3.Lerp(mirror, leg.rest, .82f), .17f, .6f, false, "leg" + i));
                leg.parts.Add(Ball("LegB" + text, mirror, .22f, 1.2f, true, "leg" + i));
            }
        }

        protected override void Entered()
        {
            if (state == EnemyState.Spawn)
            {
                drop = 7;
                SoundPlayer.Play("spider", position, 1, .5f);
                VisualEffects.Warn(position, 2.4f, type.color, 1.1f);
            }
        }

        Vector3 Stab(Vector3 target, float max)
        {
            var vector = (target - position).Flat();
            float length = vector.magnitude;
            return position + (length < .1f ? Forward : vector / length) * Mathf.Clamp(length, 1.2f * scale, max * scale);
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
                    MultiplayerManager.SendToAll(Tell(3));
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
                var target = DirectionTo(player).normalized;
                if (Time.time > sideAt)
                {
                    sideAt = Time.time + Helpers.RandomBetween(1.5f, 3.5f);
                    side = -side;
                }

                var start = Vector3.Cross(Vector3.up, target) * side;
                float sp = type.speed * Quick * (1 - .12f * Broken);
                if (Walk((radius > 3.5f * scale ? target + start * .3f : radius < 2.1f * scale ? start - target * .8f
                    : start * .7f).normalized, sp * (radius > 3.5f * scale ? 1 : .6f), deltaTime, false))
                    side = -side;
                Face(DirectionTo(player), deltaTime);
                if (cool > 0)
                    return;
                bool close = radius < 3.5f * scale;
                int a = close ? Pick((1, 4), (5, 2), (2, 1.1f), (3, 1), (4, .5f))
                    : Pick((2, 3), (3, 2.6f), (4, 1), (6, phase2 > 0 ? 2 : 0));
                if (a == 4 && Alive > 4)
                    a = 2;
                stabs = 1 + phase2 + (DungeonRun.floor >= 3 ? 1 : 0);
                SetState(EnemyState.Wind, a, Stab(player.Feet, 3));
            }
            else if (state == EnemyState.Wind)
            {
                if (StateTime < WindupTime * .75f)
                {
                    Face(DirectionTo(player), deltaTime, 1.4f);
                    if (step == 3)
                        aimPoint = World.Clamp(player.Feet + player.velocity.Flat() * .35f, 1.5f);
                    else
                        aimPoint = Stab(player.Feet + player.velocity.Flat() * .2f, 3);
                }

                if (StateTime < WindupTime)
                    return;
                if (step == 4)
                {
                    Minions(2 + phase2 + Player.All.Count / 2, EnemyKind.Skitter);
                    SetState(EnemyState.Recover, 4);
                }
                else if (step == 6)
                {
                    foreach (var otherPlayer in StandingPlayers)
                    {
                        for (int i = 0; i < 4 + phase2; i++)
                        {
                            var offset = World.Clamp(otherPlayer.Feet
                                + (i == 0 ? otherPlayer.velocity.Flat() * .6f
                                : Helpers.OnCircle(Helpers.RandomBetween(0, 6.3f), Helpers.RandomBetween(1.1f, 3.4f))), .5f);
                            MultiplayerManager.SendToAll(Tell(4).Vector(offset).Float(.85f + i * .13f));
                        }
                    }

                    SetState(EnemyState.Recover, 6);
                }
                else
                {
                    SetState(EnemyState.Act, step, step == 2 ? player.Chest : aimPoint);
                    if (step == 2)
                    {
                        foreach (var otherPlayer in StandingPlayers)
                        {
                            for (int i = -1; i <= 1; i++)
                            {
                                var offset = head.Position + Forward * .45f * scale;
                                var target = otherPlayer.Chest + otherPlayer.velocity.Flat() * .25f + Vector3.Cross(Vector3.up,
                                    (otherPlayer.Chest - offset).normalized) * i * 1.0f;
                                Projectile.Fire(ProjectileKind.Web, offset,
                                    Helpers.LobVelocity(offset, target, Mathf.Clamp((target - offset).magnitude / 9.5f, .35f, 1.1f), 5),
                                    type.damage * .45f * dmgMul, 0, 0, 0, -1);
                            }
                        }
                    }
                }
            }
            else if (state == EnemyState.Act)
            {
                if (step == 1)
                {
                    if (StateTime > .36f)
                    {
                        if (stabs-- > 0)
                        {
                            SetState(EnemyState.Wind, 1, Stab(player.Feet, 3));
                            stateStart -= WindupTime * .5f;
                        }
                        else
                        {
                            SetState(EnemyState.Recover, 1);
                        }
                    }
                }
                else if (step == 3)
                {
                    if (StateTime > .80f)
                    {
                        Ring(position, 6.4f, phase2 > 0 ? 9 : 7, .8f);
                        SetState(EnemyState.Recover, 3);
                    }
                }
                else if (StateTime > (step == 5 ? .62f : .45f))
                {
                    SetState(EnemyState.Recover, step);
                }
            }
            else if (StateTime > (step == 3 ? 1.5f : step == 1 ? 1.0f : .7f) / Mathf.Sqrt(Quick))
            {
                cool = Helpers.RandomBetween(.4f, 1.1f) / Quick;
                SetState(EnemyState.Move);
            }
        }

        int Broken
        {
            get
            {
                int count = 0;
                foreach (var leg in legs)
                {
                    if (leg.broken)
                        count++;
                }

                return count;
            }
        }

        public override void OnParry()
        {
        }

        public override void PartTouched(BodyPart corridorPart, float damage)
        {
            if (corridorPart.label != null && corridorPart.label.StartsWith("leg"))
                MultiplayerManager.ToHost(MultiplayerManager.Begin(GameEvent.Status).Int(id).Byte(3 + (corridorPart.label[3] - '0'))
                    .Float(damage));
        }

        public override void PartHit(int i, float damage)
        {
            if (dead || i >= 8 || legs[i].broken || state == EnemyState.Stun)
                return;
            legs[i].hurt += damage;
            if (legs[i].hurt < maxHp * .032f)
                return;
            legs[i].hurt = 0;
            MultiplayerManager.SendToAll(Tell(2).Byte(i));
            if (Broken >= 3)
            {
                stunFor = 5.2f;
                SetState(EnemyState.Stun);
            }
        }

        protected override void CheckPhase(float before)
        {
            if (phase2 == 0 && Hp01 < .5f)
            {
                phase2 = 1;
                MultiplayerManager.SendToAll(Tell(1));
                if (state != EnemyState.Stun)
                    SetState(EnemyState.Wind, 6);
            }
        }

        public override void OnMessage(int code, MessageBuffer message)
        {
            if (code == 1)
            {
                phase2 = 1;
                SoundPlayer.Play("roar_worm", Center, 1, 1.5f);
            }
            else if (code == 2)
            {
                int i = message.Byte();
                if (i > 7)
                    return;
                var leg = legs[i];
                leg.broken = true;
                foreach (var corridorPart in leg.parts)
                    corridorPart.disabled = true;
                var center = leg.parts[1].Position;
                SoundPlayer.Play("bone_break", center, 1, .8f);
                VisualEffects.Burst(VisualEffects.T.Glow, center, 18, 3, .2f, .7f, new Color(1, .6f, .95f));
                VisualEffects.Chunks("p_shard", AssetLoader.Char("Items"), center, 8, 3.5f, 1);
                VisualEffects.Number(center + Vector3.up * .3f, "CRACK!", new Color(1, .8f, .4f), 1.2f);
            }
            else if (code == 3)
            {
                foreach (var leg in legs)
                {
                    leg.broken = false;
                    leg.hurt = 0;
                    foreach (var corridorPart in leg.parts)
                        corridorPart.disabled = false;
                }
            }
            else if (code == 4)
            {
                var point = message.Vector();
                float t = message.Float();
                VisualEffects.Warn(point, .85f, new Color(1, .5f, .95f), t);
                fall.Add((point, Time.time + t));
            }
        }

        public override void Apply(HitInfo hit, int from)
        {
            if (state == EnemyState.Stun)
                hit.damage *= 1.3f;
            base.Apply(hit, from);
        }

    }
}
