using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Shared parts of the three big fights: attack picking, phases, arms that reach for a point.</summary>
    public abstract class BossEnemy : Enemy
    {
        protected int last = -1;
        protected int count;
        protected float rageAt;
        protected int phase2;
        protected bool Rage => CurseRules.Fury;
        protected float Quick => (1 + .12f * phase2) * (Rage ? 1.2f : 1) * CurseRules.Speed;

        protected List<Player> StandingPlayers
        {
            get
            {
                var players = new List<Player>();
                foreach (var player in Player.All)
                {
                    if (!player.down)
                        players.Add(player);
                }

                return players;
            }
        }

        protected int Pick(params (int id, float w)[] o)
        {
            float t = 0;
            foreach (var x in o)
                t += x.id == last ? x.w * .25f : x.w;
            t *= Helpers.Rand;
            foreach (var x in o)
            {
                t -= x.id == last ? x.w * .25f : x.w;
                if (t <= 0)
                {
                    last = x.id;
                    return x.id;
                }
            }

            last = o[0].id;
            return last;
        }

        protected static void Reach(Bone up, Bone bone, Vector3 handLocal, Vector3 target, Vector3 hint)
        {
            up.Reset();
            bone.Reset();
            var start = up.transform.position;
            var e = bone.transform.position;
            var worldPoint = bone.transform.TransformPoint(handLocal);
            float length = (e - start).magnitude;
            float l2 = (worldPoint - e).magnitude;
            var to = target - start;
            float distance = Mathf.Clamp(to.magnitude, Mathf.Abs(length - l2) + .02f, (length + l2) * .998f);
            var direction = to.normalized;
            var bend = Vector3.ProjectOnPlane(hint, direction).normalized;
            float al = (distance * distance + length * length - l2 * l2) / (2 * distance);
            var ne = start + direction * al + bend * Mathf.Sqrt(Mathf.Max(0, length * length - al * al));
            up.transform.rotation = Quaternion.FromToRotation(e - start, ne - start) * up.transform.rotation;
            bone.transform.rotation = Quaternion.FromToRotation(bone.transform.TransformPoint(handLocal) - bone.transform.position,
                start + direction * distance - bone.transform.position) * bone.transform.rotation;
        }

        protected bool Near01(Vector3 center, float radius, float mul, float push)
        {
            var localPlayer = Player.LocalPlayer;
            if (struck || localPlayer == null || localPlayer.down)
                return false;
            var forward = PlayerMovement.Instance.Feet;
            if ((forward - center).Flat().magnitude > radius + PlayerMovement.BodyR || forward.y - center.y > 1.5f)
                return false;
            struck = true;
            localPlayer.Hurt(type.damage * dmgMul * mul, center, push, this);
            return true;
        }

        protected void Ring(Vector3 point, float speed, float reach, float mul) => Projectile.Fire(ProjectileKind.Wave,
            new Vector3(point.x, .02f, point.z), new Vector3(speed, 0, 0), type.damage * dmgMul * mul, 0, (int)(reach / speed * 100), 0,
            -1);
        protected void Minions(int count, params EnemyKind[] enemyKinds)
        {
            int alive = Alive - 1;
            for (int i = 0; i < count && alive + i < 5 + Player.All.Count; i++)
                Spawn(enemyKinds[Random.Range(0, enemyKinds.Length)], World.Spot(position, 3.5f, 8), Helpers.RandomBetween(0, 360),
                    EliteKind.None, DungeonRun.HpMul * .8f, DungeonRun.DmgMul);
        }

        protected void Quake(Vector3 point, float radius, Color color)
        {
            VisualEffects.Shock(point, radius, color, .4f, 1);
            VisualEffects.Dust(point, 14, radius * .6f, new Color(.5f, .45f, .4f, .5f));
            VisualEffects.Chunks("rock_c", AssetLoader.Char("Props"), point + Vector3.up * .1f, 9, 4, .6f);
            SoundPlayer.Play("stomp", point, 1);
            Atmosphere.AddFlash(point + Vector3.up, color * 1.5f, 6, .3f);
            float amount = Mathf.Clamp01(1 - (point - PlayerMovement.Instance.head).magnitude / 9);
            ControllerInput.Buzz(0, amount, .2f);
            ControllerInput.Buzz(1, amount, .2f);
        }

        protected override void Died(HitInfo hit)
        {
            SoundPlayer.Fight(false);
            for (int i = 0; i < 4; i++)
                VisualEffects.Boom(Center + Random.insideUnitSphere * radius * 1.2f, 2.5f, type.color);
            VisualEffects.Burst(VisualEffects.T.Glow, Center, 60, 7, .35f, 1.2f, type.color, default, 3);
            base.Died(hit);
            LastCorpse.Slow(2.2f);
            Loot.Golden(Center, kind == EnemyKind.King ? 7 : 4);
        }

        public override void Apply(HitInfo hit, int from)
        {
            hit.stun = 0;
            hit.knock = 0;
            float b = Hp01;
            base.Apply(hit, from);
            if (!dead)
                CheckPhase(b);
        }

        protected virtual void CheckPhase(float before)
        {
        }

        protected override string DieSound => "slam";
    }
}
