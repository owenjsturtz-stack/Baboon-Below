using UnityEngine;

namespace BB
{
    /// <summary>What happens when something flying hits.</summary>
    public sealed partial class Projectile
    {
        void HitFoes(Vector3 start, Vector3 end, float deltaTime)
        {
            int clamp = Mathf.Clamp((int)((end - start).magnitude / .18f) + 1, 1, 6);
            for (int i = Enemy.All.Count - 1; i >= 0; i--)
            {
                if (i >= Enemy.All.Count)
                    continue;
                var enemy = Enemy.All[i];
                if (enemy.dead || !enemy.Hittable || kind != ProjectileKind.Whirl && alreadyHit.Contains(enemy.id))
                    continue;
                if (kind == ProjectileKind.Whirl && whirlCd.TryGetValue(enemy.id, out var wt) && age < wt)
                    continue;
                if ((enemy.Center - end).sqrMagnitude > (enemy.Bound + 1.2f) * (enemy.Bound + 1.2f))
                    continue;
                Enemy.BodyPart corridorPart = null;
                Vector3 place = default;
                for (int s = 1; s <= clamp && corridorPart == null; s++)
                    corridorPart = enemy.Touch(Vector3.Lerp(start, end, s / (float)clamp), radius, out place);
                if (corridorPart == null)
                    continue;
                alreadyHit.Add(enemy.id);
                var direction = velocity.sqrMagnitude > .1f ? velocity.normalized
                    : (enemy.position - PlayerMovement.Instance.head).Flat().normalized;
                if (kind == ProjectileKind.Fireball || kind == ProjectileKind.Bomb || kind == ProjectileKind.Lavaball
                    || kind == ProjectileKind.Nana)
                {
                    Finish(true);
                    return;
                }

                float factor = corridorPart.damageFactor;
                var hitInfo = new HitInfo
                {
                    knock = kind == ProjectileKind.Slash ? 2.5f : kind == ProjectileKind.Weapon ? 2.2f * weapon.Type.knock : 1.1f,
                    thrown = kind == ProjectileKind.Weapon || kind == ProjectileKind.Ghost
                };
                if (kind == ProjectileKind.Pot)
                {
                    hitInfo.knock = 3;
                    hitInfo.stun = .8f;
                    hitInfo.thrown = true;
                }

                var ww = kind == ProjectileKind.Weapon || kind == ProjectileKind.Ghost || kind == ProjectileKind.Whirl ? weapon
                    : kind == ProjectileKind.Bolt ? new Weapon(WeaponKind.Bow) : kind == ProjectileKind.Slash ? new Weapon(WeaponKind.Sword)
                    : new Weapon(WeaponKind.Fist);
                if (kind == ProjectileKind.Shard)
                {
                    hitInfo.chill = .34f;
                    ww = new Weapon(WeaponKind.Frost);
                }

                if (kind == ProjectileKind.Homing || kind == ProjectileKind.Ember)
                {
                    hitInfo.burn = 3;
                    ww = new Weapon(WeaponKind.Fire);
                }

                if (kind == ProjectileKind.Whirl)
                    whirlCd[enemy.id] = age + .32f;
                FightingMoves.Instance.Deal(enemy,
                    damage * (kind == ProjectileKind.Weapon || kind == ProjectileKind.Ghost ? RunInventory.DmgMul(false) : 1), place,
                    direction, hitInfo, ww, false, corridorPart);
                if (kind == ProjectileKind.Weapon && weapon.kind == WeaponKind.Shield && pierce > 0)
                {
                    var nearest = Enemy.Nearest(position, 6, enemy, alreadyHit);
                    if (nearest != null)
                    {
                        velocity = (nearest.Center - position).normalized * velocity.magnitude;
                        age = 0;
                    }
                }

                if (pierce-- <= 0 && kind != ProjectileKind.Whirl)
                {
                    if (kind == ProjectileKind.Weapon)
                    {
                        back = true;
                    }
                    else
                    {
                        Finish(true);
                        return;
                    }
                }
            }
        }

        void HitMe(Vector3 offset)
        {
            var localPlayer = Player.LocalPlayer;
            if (localPlayer == null || localPlayer.down)
                return;
            var bot = PlayerMovement.Instance.Feet + Vector3.up * .12f;
            var center = Helpers.SegClosest(bot, localPlayer.head, position);
            float range = radius + .17f;
            if ((center - position).sqrMagnitude > range * range)
            {
                var middle = (offset + position) * .5f;
                if ((Helpers.SegClosest(bot, localPlayer.head, middle) - middle).sqrMagnitude > range * range)
                    return;
            }

            if (kind == ProjectileKind.Bomb || kind == ProjectileKind.Lavaball)
            {
                Finish(true);
                return;
            }

            if (localPlayer.Blocks(position - velocity.normalized * .5f, center))
            {
                MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.Turn).Int(id).Vector(position).Vector(-velocity * 1.2f)
                    .Int(0).Float(damage));
                return;
            }

            if (localPlayer.Hurt(damage, position - velocity, kind == ProjectileKind.Web ? 0 : 1.8f, null, true))
            {
                if (kind == ProjectileKind.Orb)
                    SoundPlayer.Play("hex_port", position, .7f);
                if (kind == ProjectileKind.Web)
                    Webbed(2.6f);
            }

            if (kind != ProjectileKind.Banana)
                MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.ShotEnd).Int(id).Vector(position));
            else
                alreadyHit.Add(-1);
        }

        /// <summary>Sticky webs make you slow for a moment. Shaking your hands gets you out faster.</summary>
        public static void Webbed(float t)
        {
            PlayerMovement.Instance.webUntil = Mathf.Max(PlayerMovement.Instance.webUntil, Time.time + t);
            SoundPlayer.Play("splat", PlayerMovement.Instance.head, .8f);
            HUD.Pulse(new Color(.9f, .85f, 1), .7f);
            GameMenus.Toast("STUCK!", "Shake your hands to break free", 1.4f, new Color(.9f, .85f, 1));
        }

        /// <summary>Smashing the floor stops a shockwave before it gets to you.</summary>
        public static void BreakWaves(Vector3 place)
        {
            bool any = false;
            foreach (var projectile in All)
            {
                if (projectile.kind != ProjectileKind.Wave || projectile.owner >= 0 || projectile.done
                    || projectile.alreadyHit.Contains(-1))
                    continue;
                float distance = (PlayerMovement.Instance.Feet - projectile.position).Flat().magnitude;
                float radius = projectile.age * projectile.velocity.x;
                if (distance < radius - .3f || distance - radius > Mathf.Max(1.6f, projectile.velocity.x * .45f))
                    continue;
                projectile.alreadyHit.Add(-1);
                any = true;
            }

            if (!any)
                return;
            VisualEffects.Shock(place, 1.6f, waveCol, .35f, .9f);
            SoundPlayer.Play("parry", place, .9f, .8f);
            GameMenus.Toast("SHOCKWAVE STOPPED!", "", 1.1f, waveCol);
        }

        /// <summary>Ring that spreads along the floor. Hop over it or smash the floor to stop it.</summary>
        void Wave(float deltaTime)
        {
            float radius = age * velocity.x;
            float max = life * velocity.x;
            if (age > life)
            {
                done = true;
                return;
            }

            if (Time.time > trailAt)
            {
                trailAt = Time.time + .05f;
                int count = (int)(10 + radius * 4);
                for (int i = 0; i < count; i++)
                {
                    float angle = (i + Helpers.Rand) * 6.283f / count;
                    var other = position + Helpers.OnCircle(angle, radius);
                    if (World.GroundY(other + Vector3.up) < -1)
                        continue;
                    VisualEffects.Emit(VisualEffects.T.Glow, other + Vector3.up * .12f, Vector3.up * 1.2f, .30f, .28f, waveCol);
                    if (Helpers.Chance(.25f))
                        VisualEffects.Emit(VisualEffects.T.Smoke, other, Vector3.up * .8f, .35f, .5f, new Color(.45f, .4f, .35f, .4f));
                }
            }

            var localPlayer = Player.LocalPlayer;
            if (localPlayer == null || localPlayer.down || alreadyHit.Contains(-1) || owner >= 0)
                return;
            var forward = PlayerMovement.Instance.Feet;
            float distance = (forward - position).Flat().magnitude;
            if (Mathf.Abs(distance - radius) < .28f && forward.y - position.y < .42f && forward.y - position.y > -.6f)
            {
                alreadyHit.Add(-1);
                localPlayer.Hurt(damage, position, 3.5f, null, true);
            }
        }

        static Player NearestPlayer(Vector3 point)
        {
            Player player = null;
            float bestDistance = 1e9f;
            foreach (var otherPlayer in Player.All)
            {
                if (otherPlayer.down)
                    continue;
                float distance = (otherPlayer.head - point).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    player = otherPlayer;
                }
            }

            return player;
        }

        public void Finish(bool fx)
        {
            if (done)
                return;
            done = true;
            if (!fx)
                return;
            switch (kind)
            {
                case ProjectileKind.Fireball:
                    Blast(1.9f, damage, 5, fire, "fire_hit");
                    break;
                case ProjectileKind.Ember:
                case ProjectileKind.Homing:
                    VisualEffects.Burst(VisualEffects.T.Glow, position, 6, 2, .18f, .3f, fire);
                    SoundPlayer.Play("sizzle", position, .4f);
                    break;
                case ProjectileKind.Shard:
                case ProjectileKind.Shard2:
                    VisualEffects.Burst(VisualEffects.T.Spark, position, 6, 2.5f, .05f, .3f, iceColor);
                    SoundPlayer.Play("ice_hit", position, .35f, 1.3f);
                    break;
                case ProjectileKind.Spore:
                    VisualEffects.Burst(VisualEffects.T.Smoke, position, 7, 1, .5f, 1, new Color(.65f, .8f, .25f, .55f));
                    VisualEffects.Burst(VisualEffects.T.Glow, position, 6, 1.5f, .12f, .4f, toxic);
                    SoundPlayer.Play("spore_pop", position, .7f);
                    if (owner < 0)
                        World.AddCloud(position, 1.15f, 2.6f, damage * .5f);
                    else
                        Blast(1.4f, damage, 0, toxic, null);
                    break;
                case ProjectileKind.Bomb:
                    Blast(1.75f, owner < 0 ? damage : damage * 1.5f, 0, new Color(1, .8f, .25f), "explode");
                    break;
                case ProjectileKind.Nana:
                    Blast(1.7f, damage, 0, new Color(1, .85f, .25f), "explode");
                    VisualEffects.Chunks("i_banana", AssetLoader.Char("Items"), position, 3, 3, .8f);
                    break;
                case ProjectileKind.Pot:
                    VisualEffects.Chunks(data == 1 ? "crate" : "rock_c", AssetLoader.Char("Props"), position, 6, 3, .3f);
                    SoundPlayer.Play(data == 1 ? "break_wood" : "break_pot", position, .9f);
                    break;
                case ProjectileKind.Web:
                    VisualEffects.Burst(VisualEffects.T.Smoke, position, 6, .8f, .4f, .8f, new Color(.95f, .92f, 1, .5f));
                    SoundPlayer.Play("splat", position, .5f, 1.3f);
                    break;
                case ProjectileKind.Lavaball:
                    Blast(1.5f, damage, 4, fire, "fire_hit");
                    if (owner < 0)
                        World.AddCloud(position, 1.0f, 2.2f, damage * .5f, true);
                    break;
                case ProjectileKind.Orb:
                    VisualEffects.Burst(VisualEffects.T.Glow, position, 8, 2, .15f, .35f, hexColor);
                    SoundPlayer.Play("hex_port", position, .4f, 1.4f);
                    break;
                case ProjectileKind.Rock:
                    VisualEffects.Chunks("rock_c", AssetLoader.Char("Props"), position, 4, 2, .35f);
                    SoundPlayer.Play("hit_rock", position, .6f);
                    break;
                case ProjectileKind.Bone:
                    VisualEffects.Chunks("p_bone", AssetLoader.Char("Items"), position, 2, 2, .6f);
                    SoundPlayer.Play("hit_bone", position, .5f);
                    break;
                default:
                    VisualEffects.Burst(VisualEffects.T.Spark, position, 3, 2, .04f, .25f, Color.white);
                    break;
            }
        }

        void Blast(float radius, float distance, float burn, Color color, string snd)
        {
            VisualEffects.Boom(position, radius, color);
            if (snd != null)
                SoundPlayer.Play(snd, position, .95f);
            var localPlayer = Player.LocalPlayer;
            if (owner < 0 && localPlayer != null)
            {
                var middle = Helpers.SegClosest(PlayerMovement.Instance.Feet, localPlayer.head, position);
                if ((middle - position).magnitude < radius
                    && !Physics.Linecast(position + Vector3.up * .1f, localPlayer.Chest, GameConstants.Sight))
                    localPlayer.Hurt(distance, position, 3.6f);
            }

            if (Mine)
            {
                foreach (var enemy in Enemy.Near(position.WithY(position.y - .3f), radius))
                    FightingMoves.Instance.Deal(enemy, distance, enemy.Center, (enemy.Center - position + Vector3.up * .4f).normalized,
                        new HitInfo { knock = 2.6f, burn = burn },
                        new Weapon(kind == ProjectileKind.Fireball ? WeaponKind.Fire : kind == ProjectileKind.Nana ? WeaponKind.Cannon
                        : WeaponKind.Fist), false, null, true);
                World.HitPropsRadius(position, radius);
            }
        }
    }
}
