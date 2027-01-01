using UnityEngine;

namespace BB
{
    /// <summary>Moves everything that flies.</summary>
    public sealed partial class Projectile
    {
        public static void TickAll(float deltaTime)
        {
            for (int i = All.Count - 1; i >= 0; i--)
            {
                if (i >= All.Count)
                    continue;
                var projectile = All[i];
                if (!projectile.done)
                    projectile.Tick(deltaTime);
                if (projectile.done)
                {
                    if (projectile.model)
                    {
                        projectile.model.gameObject.SetActive(false);
                        pool[projectile.kind].Push(projectile.model);
                        projectile.model = null;
                    }

                    All.Remove(projectile);
                }
            }
        }

        public static void ClearAll()
        {
            foreach (var projectile in All)
            {
                projectile.done = true;
                if (projectile.model)
                {
                    projectile.model.gameObject.SetActive(false);
                    pool[projectile.kind].Push(projectile.model);
                    projectile.model = null;
                }
            }

            All.Clear();
        }

        /// <summary>Forget pooled models (used when the game restarts in the editor).</summary>
        public static void Forget()
        {
            All.Clear();
            pool.Clear();
        }

        void Tick(float deltaTime)
        {
            age += deltaTime;
            if (kind == ProjectileKind.Wave)
            {
                Wave(deltaTime);
                return;
            }

            if (kind == ProjectileKind.Whirl)
            {
                var player = Player.Get(owner);
                if (player == null || age > life || player.down)
                {
                    Finish(false);
                    return;
                }

                float angle = age * 7;
                position = player.Chest + Helpers.OnCircle(angle, 1.35f);
                if (Mine)
                    HitFoes(position - Helpers.OnCircle(angle, .5f), position, deltaTime);
                Look3();
                return;
            }

            if (home > 0)
            {
                var enemy = Enemy.Get(home);
                if (enemy != null && !enemy.dead)
                {
                    float s = Mathf.Max(kind == ProjectileKind.Homing ? 9 : 7, velocity.magnitude);
                    velocity = Vector3.RotateTowards(velocity, (enemy.Center - position).normalized * s, deltaTime * 7, deltaTime * 12);
                }
            }
            else if (kind == ProjectileKind.Orb && owner < 0)
            {
                var tp = NearestPlayer(position);
                if (tp != null && age < 3.4f)
                {
                    float length = velocity.magnitude;
                    velocity = Vector3.RotateTowards(velocity, (tp.Chest - position).normalized * length, deltaTime * 1.35f, 0);
                }
            }

            if (kind == ProjectileKind.Weapon || kind == ProjectileKind.Ghost || kind == ProjectileKind.Banana)
            {
                float turn = weapon.kind == WeaponKind.Rang || kind == ProjectileKind.Banana ? .55f : .75f;
                if (kind == ProjectileKind.Weapon && !back && age > turn && pierce <= 0 || age > 1.1f && kind == ProjectileKind.Weapon)
                    back = true;
                if (kind == ProjectileKind.Banana && age > 1.2f && !back)
                {
                    back = true;
                    alreadyHit.Clear();
                }

                if (kind == ProjectileKind.Ghost && age > 1.1f)
                {
                    Finish(false);
                    return;
                }

                if (back)
                {
                    if (kind == ProjectileKind.Banana)
                    {
                        var boss = Enemy.FindBoss();
                        if (boss == null || (boss.Center - position).magnitude < 1.2f)
                        {
                            Finish(false);
                            return;
                        }

                        velocity = Vector3.MoveTowards(velocity, (boss.Center - position).normalized * 9, deltaTime * 40);
                    }
                    else
                    {
                        var player = Player.Get(owner);
                        if (player == null)
                        {
                            Finish(false);
                            return;
                        }

                        var hp = player.hand[hand];
                        var dd = hp - position;
                        float s = Mathf.Min(24, 11 + age * 6);
                        velocity = dd.normalized * s;
                        if (dd.magnitude < s * deltaTime + .28f)
                        {
                            if (Mine)
                                FightingMoves.Instance.weaponHands[hand].Back();
                            Finish(false);
                            return;
                        }
                    }
                }
            }

            velocity.y -= gravity * deltaTime;
            var offset = position;
            position += velocity * deltaTime;
            Trail();
            if (kind == ProjectileKind.Weapon && !back && weapon.rarity == 5 && Mine)
                BanHammer.OnThrown(offset, position, velocity);
            RaycastHit hitw = default;
            bool world = !(kind == ProjectileKind.Weapon && back) && kind != ProjectileKind.Orb && kind != ProjectileKind.Whirl
                && kind != ProjectileKind.Slash
                && Physics.Linecast(offset, position, out hitw, GameConstants.Sight, QueryTriggerInteraction.Ignore);
            if (world)
                position = hitw.point + hitw.normal * .02f;
            if (kind == ProjectileKind.Orb && Physics.CheckSphere(position, .05f, GameConstants.Sight))
            {
                Finish(true);
                return;
            }

            if (Mine)
            {
                HitFoes(offset, position, deltaTime);
                if (done)
                    return;
                if (World.HitProps(offset, position, radius, 9, velocity.normalized) && kind != ProjectileKind.Weapon
                    && kind != ProjectileKind.Slash && kind != ProjectileKind.Bolt)
                {
                    Finish(true);
                    return;
                }
            }

            if (owner < 0)
                HitMe(offset);
            if (done)
                return;
            if (world)
            {
                if (kind == ProjectileKind.Weapon)
                {
                    back = true;
                    SoundPlayer.Play("hit_rock", position, .5f, 1.2f);
                    VisualEffects.HitSparks(position, hitw.normal, new Color(1, .9f, .7f), .3f);
                }
                else
                {
                    Finish(true);
                    return;
                }
            }

            if (position.y < -4)
            {
                if (kind == ProjectileKind.Weapon)
                {
                    back = true;
                }
                else
                {
                    Finish(false);
                    return;
                }
            }

            if (age > life)
            {
                if (kind == ProjectileKind.Weapon)
                {
                    if (Mine)
                        FightingMoves.Instance.weaponHands[hand].Back();
                }

                Finish(kind == ProjectileKind.Orb || kind == ProjectileKind.Fireball || kind == ProjectileKind.Bomb);
                return;
            }

            Look3();
        }

        void Trail()
        {
            if (Time.time < trailAt)
                return;
            trailAt = Time.time + .022f;
            switch (kind)
            {
                case ProjectileKind.Fireball:
                case ProjectileKind.Homing:
                case ProjectileKind.Ember:
                case ProjectileKind.Lavaball:
                    VisualEffects.Emit(VisualEffects.T.Glow, position, Random.insideUnitSphere * .4f + Vector3.up * .4f, radius * 1.9f,
                        .32f, fire);
                    if (Helpers.Chance(.25f))
                        VisualEffects.Emit(VisualEffects.T.Smoke, position, Vector3.up * .5f, .22f, .6f, new Color(.25f, .2f, .2f, .4f));
                    break;
                case ProjectileKind.Shard:
                case ProjectileKind.Shard2:
                    VisualEffects.Emit(VisualEffects.T.Glow, position, Vector3.zero, .10f, .22f, iceColor * .8f);
                    break;
                case ProjectileKind.Orb:
                    VisualEffects.Emit(VisualEffects.T.Glow, position, Random.insideUnitSphere * .2f, .26f, .35f,
                        owner < 0 ? hexColor : new Color(.5f, .9f, 1));
                    break;
                case ProjectileKind.Spore:
                case ProjectileKind.Spit:
                    VisualEffects.Emit(VisualEffects.T.Glow, position, Vector3.zero, .12f, .3f, toxic * .6f);
                    break;
                case ProjectileKind.Weapon:
                case ProjectileKind.Ghost:
                case ProjectileKind.Banana:
                    VisualEffects.Emit(VisualEffects.T.Glow, position, Vector3.zero, .16f, .2f,
                        (kind == ProjectileKind.Ghost ? new Color(.4f, .7f, 1) : kind == ProjectileKind.Banana ? new Color(1, .85f, .2f)
                        : weapon.Tint) * .5f);
                    break;
                case ProjectileKind.Bomb:
                    VisualEffects.Emit(VisualEffects.T.Spark, position + Vector3.up * .25f, Random.insideUnitSphere, .05f, .3f, fire);
                    break;
                case ProjectileKind.Bolt:
                case ProjectileKind.Dagger:
                    VisualEffects.Emit(VisualEffects.T.Glow, position, Vector3.zero, .06f, .15f, new Color(1, .9f, .7f) * .6f);
                    break;
                case ProjectileKind.Nana:
                    VisualEffects.Emit(VisualEffects.T.Glow, position, Vector3.zero, .14f, .25f, new Color(1, .85f, .2f) * .6f);
                    break;
                case ProjectileKind.Web:
                    VisualEffects.Emit(VisualEffects.T.Smoke, position, Vector3.zero, .22f, .35f, new Color(.95f, .92f, 1, .5f));
                    break;
            }
        }

    }
}
