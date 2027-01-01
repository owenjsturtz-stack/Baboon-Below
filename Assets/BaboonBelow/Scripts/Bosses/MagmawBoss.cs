using UnityEngine;

namespace BB
{
    /// <summary>Lava worm of the Ember Forge. Hit its head after a bite, slap fireballs back, or feed it a Fuseling.</summary>
    public sealed class MagmawBoss : BossEnemy
    {
        protected override MonsterHitShape Claw => null; // his open mouth is hollow, so the ball in it counts

        readonly string[] segmentNames = { "Seg0", "Seg1", "Seg2", "Seg3", "Seg4", "Seg5", "Seg6", "Head" };
        BodyPart head, mouth;
        Vector3 look, headTgt, mouthL;
        float up, open, bubble, geyserTimer;
        int shots;
        bool init;
        public override Vector3 Center => init ? head.Position : position + Vector3.up * (2.5f * scale);
        public override Vector3 AimPoint => head.Position;
        public override float Bound => 5 * scale;
        /// <summary>How much farther its attacks reach because of its size.</summary>
        float Far => Mathf.Lerp(1, scale, .6f);

        float Deep => state == EnemyState.Hide ? 1 - Helpers.Smooth(.0f, .7f, -StateTime + 100) : 0;
        public override bool Hittable => state != EnemyState.Hide && up > .3f;

        float WindupTime => (step == 1 ? .95f : step == 3 ? 1.1f : .8f) / Quick;

        protected override void Setup()
        {
            mouthL = FindBone("Head").transform.InverseTransformPoint(root.TransformPoint(new Vector3(0, 3.75f, 0)));
            head = Ball("Head", new Vector3(0, 3.05f, 0), .72f, 1.15f);
            mouth = Ball("Head", new Vector3(0, 3.55f, 0), .55f, 1.6f, true, "mouth");
            for (int i = 1; i < 7; i++)
                Ball(segmentNames[i], new Vector3(0, -.9f + i * .55f, 0), .66f, .65f);
            up = 0;
            headTgt = position + Vector3.up * (3 * scale);
        }

        protected override void Entered()
        {
            if (state == EnemyState.Spawn)
                SoundPlayer.Play("roar_worm", position, 1, .9f);
        }

        protected override void Think(float deltaTime)
        {
            knockback = Vector3.zero;
            var player = Target;
            if (state == EnemyState.Spawn)
            {
                if (StateTime > 2.4f)
                    SetState(EnemyState.Move);
                return;
            }

            if (state == EnemyState.Stun)
            {
                if (StateTime > stunFor)
                {
                    cool = .5f;
                    SetState(EnemyState.Move);
                }

                return;
            }

            if (player == null)
                return;
            if (state == EnemyState.Move)
            {
                Face(DirectionTo(player), deltaTime);
                if (cool > 0)
                    return;
                float radius = Dist;
                if (StateTime > 9 || radius > 8.5f * Far || count >= 4)
                {
                    count = 0;
                    SetState(EnemyState.Hide, 0, World.Hole(player.Feet, position));
                    return;
                }

                count++;
                int a = radius < 5.6f * Far ? Pick((1, 4f), (2, 1.6f), (3, 1.4f), (4, .8f), (6, phase2 > 0 ? 1.5f : 0f))
                    : Pick((2, 3f), (3, 1.2f), (4, 1.2f), (6, phase2 > 0 ? 2f : 0f));
                if (a == 4 && Alive > 4)
                    a = 2;
                SetState(EnemyState.Wind, a, player.Feet);
            }
            else if (state == EnemyState.Hide)
            {
                if (StateTime > 1.0f && StateTime < 2.0f && (position - aimPoint).sqrMagnitude > .01f)
                {
                    position = aimPoint;
                }

                if (StateTime > 2.1f / Quick)
                {
                    yaw = Helpers.YawOf(DirectionTo(player));
                    cool = .7f;
                    SetState(EnemyState.Move, 7);
                }
            }
            else if (state == EnemyState.Wind)
            {
                if (StateTime < WindupTime * .8f)
                {
                    Face(DirectionTo(player), deltaTime, 1.6f);
                    aimPoint = player.Feet + player.velocity.Flat() * .18f;
                    var vector = (aimPoint - position).Flat();
                    aimPoint = position + vector.normalized * Mathf.Clamp(vector.magnitude, 1.9f * Far, 4.9f * scale);
                }

                if (StateTime > WindupTime)
                {
                    shots = 0;
                    SetState(EnemyState.Act, step, aimPoint);
                }
            }
            else if (state == EnemyState.Act)
            {
                if (step == 1)
                {
                    if (StateTime > .42f)
                    {
                        if (phase2 > 0)
                            Ring(aimPoint, 6.2f, 5.5f, .7f);
                        SetState(EnemyState.Recover, 1, aimPoint);
                    }
                }
                else if (step == 2)
                {
                    int number = 4 + 2 * phase2 + (Player.All.Count - 1);
                    if (shots < number && StateTime > shots * .24f)
                    {
                        var players = StandingPlayers;
                        if (players.Count > 0)
                        {
                            var otherPlayer = players[shots % players.Count];
                            var offset = FindBone("Head").transform.TransformPoint(mouthL);
                            var target = otherPlayer.Chest + otherPlayer.velocity.Flat() * .6f
                                + (shots % 3 == 2 ? Helpers.OnCircle(Helpers.RandomBetween(0, 6.3f), 1.6f) : Vector3.zero);
                            Projectile.Fire(ProjectileKind.Lavaball, offset,
                                Helpers.LobVelocity(offset, target, Mathf.Clamp((target - offset).Flat().magnitude / 7.5f, .85f, 1.5f), 7),
                                type.damage * .75f * dmgMul, 0, 0, 0, -1);
                            SoundPlayer.Play("fire_cast", offset, .8f);
                        }

                        shots++;
                    }

                    if (StateTime > number * .24f + .4f)
                        SetState(EnemyState.Recover, 2);
                }
                else if (step == 3)
                {
                    if (StateTime > 2.6f)
                        SetState(EnemyState.Recover, 3);
                }
                else if (step == 4)
                {
                    if (shots < 2 + phase2 && StateTime > .15f + shots * .3f)
                    {
                        shots++;
                        var start = World.Spot(player.Feet, 2.5f, 5.5f);
                        Spawn(EnemyKind.Fuseling, start, yaw, EliteKind.None, DungeonRun.HpMul, DungeonRun.DmgMul);
                        SoundPlayer.Play("spore_shoot", Center, .9f, .7f);
                    }

                    if (StateTime > 1.3f)
                        SetState(EnemyState.Recover, 4);
                }
                else if (step == 6)
                {
                    if (shots < 9 && StateTime > shots * .16f)
                    {
                        shots++;
                        var players = StandingPlayers;
                        if (players.Count > 0)
                        {
                            var otherPlayer = players[shots % players.Count];
                            var start = World.Clamp(otherPlayer.Feet + otherPlayer.velocity.Flat() * .7f
                                + Helpers.OnCircle(Helpers.RandomBetween(0, 6.3f), shots % 3 == 0 ? .2f : Helpers.RandomBetween(1, 3.2f)),
                                .5f);
                            MultiplayerManager.SendToAll(Tell(3).Vector(start));
                        }
                    }

                    if (StateTime > 2.4f)
                        SetState(EnemyState.Recover, 6);
                }
            }
            else if (StateTime > (step == 1 ? 1.75f / Mathf.Sqrt(Quick) : .6f))
            {
                cool = Helpers.RandomBetween(.4f, 1.1f) / Quick;
                SetState(EnemyState.Move, 0);
            }
        }

        protected override void CheckPhase(float before)
        {
            if (phase2 == 0 && Hp01 < .5f)
            {
                phase2 = 1;
                MultiplayerManager.SendToAll(Tell(1));
                count = 9;
            }
        }

        public override void OnMessage(int code, MessageBuffer message)
        {
            if (code == 1)
            {
                phase2 = 1;
                SoundPlayer.Play("roar_worm", Center, 1);
                GameMenus.Toast("MAGMAW IS FURIOUS!", "", 2, type.color);
            }
            else if (code == 3)
            {
                var point = message.Vector();
                World.AddGeyser(point, .85f, type.damage * dmgMul);
            }
            else if (code == 4)
            {
                GameMenus.Toast("TASTY!", "Magmaw swallowed a bomb", 2.5f, new Color(1, .85f, .3f));
                VisualEffects.Boom(Center, 3, type.color);
                SoundPlayer.Play("explode", Center, 1, .7f);
            }
        }

        public override void Apply(HitInfo hit, int from)
        {
            if (dead)
                return;
            if (hit.knock > 5 && hit.damage > 40 && (state == EnemyState.Wind || state == EnemyState.Act || state == EnemyState.Recover))
            {
                MultiplayerManager.SendToAll(Tell(4));
                hit.damage *= 2.2f;
                stunFor = 4;
                SetState(EnemyState.Stun);
            }

            if (state == EnemyState.Stun)
                hit.damage *= 1.25f;
            base.Apply(hit, from);
        }

        public override void OnParry()
        {
        }

        protected override void Enter()
        {
            base.Enter();
            if (state == EnemyState.Wind)
            {
                SoundPlayer.Play(step == 1 ? "snort" : "roar_worm", Center, .8f, step == 1 ? .7f : 1.3f);
                if (step == 1)
                    VisualEffects.Warn(aimPoint, 1.25f * Far, new Color(1, .4f, .15f), WindupTime + .3f);
            }

            if (state == EnemyState.Hide)
            {
                SoundPlayer.Play("sizzle", position, 1);
            }

            if (state == EnemyState.Move && step == 7)
            {
                SoundPlayer.Play("roar_worm", position, 1);
                SoundPlayer.Play("explode", position, .6f);
                VisualEffects.Burst(VisualEffects.T.Glow, position + Vector3.up * .3f, 26, 5, .4f, .8f, type.color, default, 5);
                struck = false;
                Near01(position, 2f * Far, .8f, 6);
            }

            if (state == EnemyState.Act && step == 3)
                SoundPlayer.Play("flame", Center, 1);
        }

        protected override void Shared(float deltaTime)
        {
            bool op = state == EnemyState.Wind && step != 1 && StateTime > .2f || state == EnemyState.Act && step != 1
                || state == EnemyState.Recover && step == 1 || state == EnemyState.Stun;
            mouth.disabled = !op;
            open = Mathf.MoveTowards(open, op || state == EnemyState.Act || state == EnemyState.Wind && StateTime > WindupTime * .4f ? 1
                : .12f, deltaTime * 6);
            up = Mathf.MoveTowards(up, state == EnemyState.Hide || state == EnemyState.Spawn && StateTime < .8f ? 0 : 1, deltaTime * 1.9f);
            if (state == EnemyState.Hide && StateTime > 1)
            {
                bubble -= deltaTime;
                if (bubble < 0)
                {
                    bubble = .07f;
                    VisualEffects.Emit(VisualEffects.T.Glow,
                        aimPoint + Helpers.OnCircle(Helpers.RandomBetween(0, 6.3f), Helpers.RandomBetween(0, .9f)) + Vector3.up * .1f,
                        Vector3.up * Helpers.RandomBetween(1, 3), .35f, .6f, type.color);
                    if (Helpers.Chance(.2f))
                        SoundPlayer.Play("sizzle", aimPoint, .4f, .8f);
                }

                if (Once(1.05f, deltaTime))
                    VisualEffects.Warn(aimPoint, 1.9f * Far, new Color(1, .4f, .1f), 1);
            }

            if (state == EnemyState.Act && step == 1)
            {
                if (StateTime > .08f)
                    Bite(head.Position, .72f * scale, 1.25f, 6);
                if (Once(.30f, deltaTime))
                    Quake(aimPoint, 2 * Far, new Color(1, .6f, .3f));
            }

            if (state == EnemyState.Wind && Once(WindupTime * .72f, deltaTime))
                Glint("Head", Vector3.up * .8f);
            if (state == EnemyState.Act && step == 3)
            {
                var middle = FindBone("Head").transform.TransformPoint(mouthL);
                var beamAt = BeamAt;
                for (int i = 0; i < 3; i++)
                {
                    float progress = Helpers.Rand;
                    VisualEffects.Emit(VisualEffects.T.Glow, Vector3.Lerp(middle, beamAt, progress),
                        (beamAt - middle).normalized * 5 + Random.insideUnitSphere, Mathf.Lerp(.25f, .7f, progress), .3f, type.color);
                }

                if (Helpers.Chance(.4f))
                    VisualEffects.Emit(VisualEffects.T.Smoke, beamAt, Vector3.up * 2 + Random.insideUnitSphere, .6f, .7f,
                        new Color(.25f, .2f, .2f, .5f));
                beamT -= deltaTime;
                if (beamT < 0)
                {
                    var localPlayer = Player.LocalPlayer;
                    if (localPlayer != null && !localPlayer.down)
                    {
                        var center = Helpers.SegClosest(middle, beamAt, localPlayer.Chest);
                        var segClosest = Helpers.SegClosest(PlayerMovement.Instance.Feet, localPlayer.head, center);
                        if ((center - segClosest).magnitude < .55f * Far)
                        {
                            beamT = .5f;
                            localPlayer.Hurt(type.damage * dmgMul * .6f, middle, 2, this, false);
                        }
                    }
                }

                if (Mathf.Repeat(StateTime, .4f) < deltaTime)
                    Atmosphere.AddFlash(beamAt + Vector3.up * .4f, type.color * 1.6f, 6, .45f);
                if (Once(1.1f, deltaTime))
                    SoundPlayer.Play("flame", Center, 1);
            }
        }

        float beamT;
        Vector3 BeamAt
        {
            get
            {
                float angle = Mathf.Lerp(-58, 58, Mathf.PingPong(StateTime / 1.3f, 1)) * (id % 2 == 0 ? 1 : -1);
                var vector = (aimPoint - position).Flat();
                return position + Quaternion.Euler(0, angle, 0) * vector.normalized * Mathf.Max(3.2f, vector.magnitude) + Vector3.up * .15f;
            }
        }

        protected override Vector3 VisOff => Vector3.up * ((-4.6f * (1 - Helpers.Smooth(0, 1, up)) - .35f) * scale);

        protected override void Anim(float deltaTime)
        {
            init = true;
            var q = Quaternion.Euler(0, yaw, 0);
            float sine = Mathf.Sin(Time.time * 1.6f);
            Vector3 At(float x, float y, float z) => position + q * new Vector3(x, y, z) * scale;
            Vector3 target = At(sine * .35f, 3.0f + Mathf.Sin(Time.time * 2.3f) * .15f, 1.1f);
            float speed = 5;
            var lookAt = Target != null ? Target.Chest : position + q * Vector3.forward * 4;
            if (state == EnemyState.Wind)
            {
                if (step == 1)
                    target = At(0, 3.5f, -.75f) + Random.insideUnitSphere * .04f;
                else
                    target = At(0, 3.3f, .1f);
            }
            else if (state == EnemyState.Act && step == 1 || state == EnemyState.Recover && step == 1 && StateTime < 1.35f)
            {
                target = aimPoint + Vector3.up * (.62f * scale);
                speed = 26;
                lookAt = aimPoint + (aimPoint - position).Flat().normalized * .4f;
            }
            else if (state == EnemyState.Act && step == 3)
            {
                target = At(0, 2.7f, .9f);
                lookAt = BeamAt;
            }
            else if (state == EnemyState.Stun)
            {
                target = At(sine * .5f, .85f + Mathf.Sin(StateTime * 4) * .10f, 2.5f);
                lookAt = target + q * new Vector3(sine, .1f, 1);
                speed = 4;
            }

            headTgt = Vector3.Lerp(headTgt, target + (state == EnemyState.Hide || state == EnemyState.Spawn ? VisOff : Vector3.zero),
                Helpers.Damp(speed, deltaTime));
            look = Vector3.Lerp(look == Vector3.zero ? lookAt : look, lookAt, Helpers.Damp(9, deltaTime));
            for (int i = 0; i < 8; i++)
                FindBone(segmentNames[i]).Rotate(Mathf.Sin(Time.time * 1.9f - i * .6f) * 2.5f, 0,
                    Mathf.Cos(Time.time * 1.5f - i * .6f) * 2.5f);
            var hd = FindBone("Head").transform;
            for (int it = 0; it < 5; it++)
            {
                for (int i = 6; i >= 0; i--)
                {
                    var board = FindBone(segmentNames[i]).transform;
                    var center = hd.position - board.position;
                    var g = headTgt - board.position;
                    var r = Quaternion.FromToRotation(center, g);
                    r.ToAngleAxis(out float a, out var ax);
                    if (a > 180)
                        a -= 360;
                    if (ax.sqrMagnitude < .1f || float.IsNaN(ax.x))
                        continue;
                    board.rotation = Quaternion.AngleAxis(Mathf.Clamp(a, -9, 9), ax) * board.rotation;
                }
            }

            var fw = hd.TransformPoint(mouthL) - hd.position;
            var want = look - hd.position;
            hd.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(fw, want), .85f) * hd.rotation;
            for (int i = 0; i < 4; i++)
            {
                var bone = FindBone("Jaw" + i);
                var offset = new Vector3(i == 1 || i == 2 ? 1 : -1, 0, i >= 2 ? 1 : -1).normalized;
                bone.Rotate(Quaternion.AngleAxis(open * 46 + Mathf.Sin(Time.time * 13 + i) * 3 * open, Vector3.Cross(Vector3.up, offset)));
            }

            material.SetColor(ShaderIds.Glow, Color.white * (1 + open * .5f + (state == EnemyState.Stun ? .8f : 0)));
        }
    }
}
