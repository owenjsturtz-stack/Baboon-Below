using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Throwing, and the special attack of every weapon.</summary>
    public sealed partial class WeaponHand
    {
        void Throw()
        {
            var vector = hand.velocity;
            var direction = vector.normalized;
            if (direction.y < -.5f)
                return;
            var target = Enemy.ClosestToAim(hand.position, direction, 14, .72f);
            if (target != null)
                direction = Vector3.Slerp(direction, (target.Center - hand.position).normalized, .85f);
            else
                direction = Vector3.Slerp(direction, (PlayerMovement.Instance.headRot * Vector3.forward), .25f).normalized;
            bool rang = Weapon.kind == WeaponKind.Rang;
            float clamp = Mathf.Clamp(vector.magnitude * 2.1f, 9, 17);
            thrown = true;
            away = 0;
            SoundPlayer.Play("throw", hand.position, 1);
            float damage = Weapon.Damage * (rang ? 1.7f : 1.15f) * (1 + .5f * RunInventory.Level(BoonKind.BoomerArm));
            Projectile.Fire(ProjectileKind.Weapon, hand.position, direction * clamp, damage, 0, Weapon.Pack, index);
            int level = RunInventory.Level(BoonKind.TwinThrow);
            for (int k = 0; k < level; k++)
                Projectile.Fire(ProjectileKind.Ghost, hand.position, Quaternion.Euler(0, (k == 0 ? 14 : -14), 0) * direction * clamp,
                    damage * .6f, 0, Weapon.Pack, index);
            ControllerInput.Buzz(index, .5f, .06f);
        }

        public void Back()
        {
            if (!thrown)
                return;
            thrown = false;
            away = 0;
            SoundPlayer.Play("catch", hand.position, .8f);
            ControllerInput.Buzz(index, .7f, .06f);
        }

        void Special()
        {
            var weapon = Active;
            var weaponType = weapon.Type;
            if (thrown && !Drawn)
                return;
            if (Time.time < specialAt)
                return;
            float need = weaponType.Caster ? weaponType.cost : 1;
            if (charge < need - .001f)
            {
                SoundPlayer.Play("click", hand.position, .35f, .7f);
                HUD.ChargeWarn(index);
                return;
            }

            charge = Mathf.Max(0, charge - need);
            specialAt = Time.time + (weaponType.Caster ? .22f : .5f);
            var place = hand.position;
            var fwd = Forward;
            float dmgMul = RunInventory.DmgMul(false);
            float bestDistance = weapon.Damage * dmgMul;
            int level = RunInventory.Level(BoonKind.ColdSnap);
            if (level > 0)
            {
                VisualEffects.GroundRing(PlayerMovement.Instance.Feet, 4, new Color(.5f, .9f, 1), .4f);
                foreach (var enemy in Enemy.Near(PlayerMovement.Instance.Feet, 4.2f))
                    enemy.SendHit(new HitInfo { damage = 2, chill = .35f * level, direction = Vector3.zero });
            }

            switch (weapon.kind)
            {
                case WeaponKind.Fist:
                    powerUntil = Time.time + 3.5f;
                    SoundPlayer.Play("hex_cast", place, .5f, 1.6f);
                    VisualEffects.Burst(VisualEffects.T.Glow, place, 14, 1.2f, .09f, .5f, new Color(1, .75f, .3f));
                    break;
                case WeaponKind.Club:
                    FightingMoves.Instance.Nova(PlayerMovement.Instance.Feet, 3.6f, bestDistance * 1.7f, 6.5f, .5f, new Color(1, .7f, .35f),
                        "slam");
                    break;
                case WeaponKind.Sword:
                    Projectile.Fire(ProjectileKind.Slash, place + fwd * .5f, AimHelp(place, 14) * 13, bestDistance * 1.5f, 0, 0, index);
                    SoundPlayer.Play("swing_heavy", place, .9f, 1.3f);
                    break;
                case WeaponKind.Hammer:
                    FightingMoves.Instance.Nova(PlayerMovement.Instance.Feet, 5.5f, bestDistance * 1.35f, 4.5f, 1.8f,
                        new Color(1, .6f, .25f), "slam");
                    break;
                case WeaponKind.Dagger:
                    for (int k = -2; k <= 2; k++)
                        Projectile.Fire(ProjectileKind.Dagger, place + fwd * .3f,
                            Quaternion.AngleAxis(k * 9, Vector3.up) * AimHelp(place, 12) * 14, bestDistance * .95f, 0, 0, index);
                    SoundPlayer.Play("throw", place, .9f, 1.4f);
                    break;
                case WeaponKind.Spear:
                {
                    var front = (PlayerMovement.Instance.headRot * Vector3.forward);
                    front.y = Mathf.Clamp(front.y, .12f, .5f);
                    PlayerMovement.Instance.Launch(front.normalized * 9.5f);
                    FightingMoves.Instance.lungeUntil = Time.time + .42f;
                    FightingMoves.Instance.lungeDmg = bestDistance * 1.8f;
                    Player.LocalPlayer.invul = Mathf.Max(Player.LocalPlayer.invul, Time.time + .45f);
                    SoundPlayer.Play("swing_heavy", place, 1, .8f);
                    break;
                }

                case WeaponKind.Axe:
                    whirl = 3.2f;
                    Projectile.Fire(ProjectileKind.Whirl, place, Vector3.zero, bestDistance * .75f, 0, Weapon.Pack, index);
                    SoundPlayer.Play("throw", place, 1, .8f);
                    break;
                case WeaponKind.Rang:
                    for (int k = -1; k <= 1; k++)
                        Projectile.Fire(ProjectileKind.Ghost, place, Quaternion.AngleAxis(k * 16, Vector3.up) * AimHelp(place, 14) * 12,
                            bestDistance * 1.3f, 0, Weapon.Pack, index);
                    SoundPlayer.Play("throw", place, 1);
                    break;
                case WeaponKind.Fire:
                    Projectile.Fire(ProjectileKind.Fireball, WeaponTip(weapon), AimHelp(WeaponTip(weapon), 15) * 12.5f,
                        weapon.Damage * 2.5f * dmgMul, 0, 0, index);
                    SoundPlayer.Play("fire_cast", place, .8f);
                    break;
                case WeaponKind.Frost:
                    for (int k = -1; k <= 1; k++)
                        Projectile.Fire(ProjectileKind.Shard, WeaponTip(weapon),
                            Quaternion.AngleAxis(k * 6, Vector3.up) * AimHelp(WeaponTip(weapon), 14) * 16, weapon.Damage * .95f * dmgMul, 0,
                            0, index);
                    SoundPlayer.Play("ice_cast", place, .7f);
                    break;
                case WeaponKind.Storm:
                    LightningBolt(weapon, dmgMul);
                    break;
                case WeaponKind.Bow:
                    Projectile.Fire(ProjectileKind.Bolt, WeaponTip(weapon), AimHelp(WeaponTip(weapon), 22, .93f) * 24,
                        weapon.Damage * 2.7f * dmgMul, 0, 0, index);
                    SoundPlayer.Play("arrow", place, .9f);
                    break;
                case WeaponKind.Scythe:
                {
                    int count = FightingMoves.Instance.Nova(PlayerMovement.Instance.Feet, 3.3f, bestDistance * 1.3f, 2.4f, .25f,
                        new Color(.45f, 1, .8f), "swing_heavy");
                    if (count > 0)
                        Player.LocalPlayer.Heal(3 * Mathf.Min(count, 6));
                    for (int k = 0; k < 20; k++)
                    {
                        float q = k * .314f;
                        VisualEffects.Emit(VisualEffects.T.Glow, PlayerMovement.Instance.Chest + Helpers.OnCircle(q, 2.6f),
                            Helpers.OnCircle(q + 1.9f, 5), .24f, .35f, new Color(.45f, 1, .8f));
                    }

                    VisualEffects.Slash(PlayerMovement.Instance.Chest, Quaternion.identity, 3.2f, new Color(.5f, 1, .85f), .3f);
                    break;
                }

                case WeaponKind.Claws:
                {
                    var front = PlayerMovement.Instance.headRot * Vector3.forward;
                    var target = Enemy.ClosestToAim(PlayerMovement.Instance.Chest, front, 8, .55f);
                    var to = target != null ? (target.Center - PlayerMovement.Instance.Chest).Flat() : front.Flat().normalized * 3.6f;
                    float length = Mathf.Clamp(to.magnitude, 1.6f, 7);
                    PlayerMovement.Instance.Launch(to.normalized * (length * 1.75f + 1.2f) + Vector3.up * 3.1f);
                    FightingMoves.Instance.lungeUntil = Time.time + .55f;
                    FightingMoves.Instance.lungeDmg = bestDistance * 2.9f;
                    Player.LocalPlayer.invul = Mathf.Max(Player.LocalPlayer.invul, Time.time + .55f);
                    SoundPlayer.Play("swing_heavy", place, 1, 1.35f);
                    VisualEffects.Slash(place + fwd * .4f, Quaternion.LookRotation(front), 1.2f, new Color(1, .7f, .3f), .25f);
                    break;
                }

                case WeaponKind.Cannon:
                    Projectile.Fire(ProjectileKind.Nana, WeaponTip(weapon), AimHelp(WeaponTip(weapon), 14) * 12 + Vector3.up * 1.9f,
                        weapon.Damage * 2.7f * dmgMul, 0, 0, index);
                    SoundPlayer.Play("cannon", place, .9f);
                    VisualEffects.Burst(VisualEffects.T.Smoke, WeaponTip(weapon), 5, 1.2f, .25f, .5f, new Color(.7f, .7f, .7f, .4f));
                    PlayerMovement.Instance.Launch(-fwd * 1.1f, true);
                    break;
                case WeaponKind.Shield:
                    thrown = true;
                    away = 0;
                    Projectile.Fire(ProjectileKind.Weapon, place, AimHelp(place, 14) * 14, bestDistance * 1.6f, 4, Weapon.Pack, index);
                    SoundPlayer.Play("throw", place, 1, .8f);
                    break;
            }

            ControllerInput.Buzz(index, .8f, .1f);
            DungeonRun.stat.specials++;
        }

        Vector3 WeaponTip(Weapon weapon) => hand.position + Forward * weapon.Type.reach * FightingMoves.Size;
        /// <summary>Aim help: bends a shot towards an enemy you are nearly pointing at.</summary>
        Vector3 AimHelp(Vector3 from, float range, float cone = .86f)
        {
            var front = Forward;
            if (Fist)
                front = PlayerMovement.Instance.headRot * Vector3.forward;
            if (ControllerInput.mode != ControllerInput.Mode.XR)
                front = PlayerMovement.Instance.headRot * Vector3.forward;
            var target = Enemy.ClosestToAim(from, front, range, cone);
            return target != null ? Vector3.Slerp(front, (target.AimPoint - from).normalized, .8f).normalized : front;
        }

        void LightningBolt(Weapon weapon, float factor)
        {
            var from = WeaponTip(weapon);
            var front = ControllerInput.mode == ControllerInput.Mode.XR ? Forward : PlayerMovement.Instance.headRot * Vector3.forward;
            var enemy = Enemy.ClosestToAim(from, front, 11, .72f);
            SoundPlayer.Play("zap", from, 1);
            var color = new Color(.8f, .7f, 1);
            if (enemy == null)
            {
                VisualEffects.Bolt(from, from + front * 5, color);
                return;
            }

            var hit = new HashSet<Enemy>();
            int count = 3 + RunInventory.Level(BoonKind.ChainBop);
            float damage = weapon.Damage * 1.9f * factor;
            SharedEffects.Send(1, from, enemy.Center, color);
            for (int k = 0; k < count && enemy != null; k++)
            {
                VisualEffects.Bolt(from, enemy.Center, color, .06f);
                hit.Add(enemy);
                FightingMoves.Instance.Deal(enemy, damage, enemy.Center, (enemy.Center - from).normalized,
                    new HitInfo { knock = .5f, stun = .25f }, weapon, false);
                from = enemy.Center;
                damage *= .85f;
                Enemy next = null;
                float bestDistance = 4.5f * 4.5f;
                foreach (var otherEnemy in Enemy.All)
                {
                    if (!otherEnemy.dead && otherEnemy.Hittable && !hit.Contains(otherEnemy))
                    {
                        float squaredLength = (otherEnemy.Center - from).sqrMagnitude;
                        if (squaredLength < bestDistance)
                        {
                            bestDistance = squaredLength;
                            next = otherEnemy;
                        }
                    }
                }

                enemy = next;
            }

            Atmosphere.AddFlash(from, color * 2, 6, .2f);
        }
    }
}
