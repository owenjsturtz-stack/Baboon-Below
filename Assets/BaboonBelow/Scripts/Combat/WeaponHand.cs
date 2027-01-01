using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>One hand of the local player: swinging, throwing, specials.</summary>
    public sealed partial class WeaponHand
    {
        public readonly int index;
        public readonly TrackedHand hand;
        public Weapon Weapon
        {
            get => RunInventory.weapons[index];
            set
            {
                RunInventory.weapons[index] = value;
                charge = value.Type.Caster ? 1 : 0;
                lastA = Vector3.zero;
            }
        }

        public float charge, specialAt, away, powerUntil, swingT, whirl;
        public bool thrown;
        readonly Dictionary<int, float> cooldowns = new Dictionary<int, float>();
        Vector3 lastA, lastB;
        bool swinging, on;
        float drawnAt;
        public WeaponHand(int i)
        {
            this.index = i;
            hand = PlayerMovement.Instance.hands[i];
        }

        public bool Fist => Weapon.kind == WeaponKind.Fist || !Drawn;
        public bool Drawn => Weapon.kind != WeaponKind.Fist && (SaveSystem.Data.toggle ? on : hand.grip) && !thrown && !hand.climb
            && !Player.LocalPlayer.down && whirl <= 0 && !GameMenus.HoldsItem(index);
        public Weapon Active => Drawn ? Weapon : new Weapon(WeaponKind.Fist);
        public Quaternion AimRot => WeaponModel.HoldRotation(hand.rotation, Active.kind, hand.side);
        public Vector3 Forward => Drawn ? AimRot * Vector3.forward : hand.Forward;

        public void Charge(float a)
        {
            bool was = charge >= 1;
            charge = Mathf.Min(1, charge + a * Fast * ((Weapon.bonuses & WeaponBonus.Swift) != 0 ? 1.5f : 1));
            if (!was && charge >= 1 && !Weapon.Type.Caster && Weapon.kind != WeaponKind.Fist)
            {
                SoundPlayer.Play("tick", hand.position, .8f, 1.4f);
                ControllerInput.Buzz(index, .4f, .05f);
                VisualEffects.Burst(VisualEffects.T.Glow, hand.position, 6, 1, .06f, .4f, Weapon.Type.color);
            }
        }

        static float Fast => 1 + .35f * RunInventory.Level(BoonKind.Overcharge) + .01f * PlayerArmor.Stat(ArmorStat.Charge);

        bool Behind()
        {
            var local = Quaternion.Euler(0, -PlayerMovement.Instance.Yaw, 0) * (hand.position - PlayerMovement.Instance.head);
            return local.z < -.04f && local.z > -.42f && local.y > -.26f && local.y < .30f && Mathf.Abs(local.x) < .36f;
        }

        void Points(out Vector3 start, out Vector3 end)
        {
            var weapon = Active;
            if (weapon.kind == WeaponKind.Fist)
            {
                start = hand.position;
                end = hand.position + hand.Forward * .06f;
                return;
            }

            var holdRotation = WeaponModel.HoldRotation(hand.rotation, weapon.kind, hand.side);
            var point = WeaponModel.HoldPosition(hand.position, hand.rotation, weapon.kind, hand.side);
            if (weapon.kind == WeaponKind.Shield)
            {
                start = point + hand.rotation * Vector3.down * .12f;
                end = point + hand.rotation * Vector3.up * .12f;
                return;
            }

            float size = FightingMoves.Size;
            start = point + holdRotation * Vector3.forward * weapon.Type.from * size;
            end = point + holdRotation * Vector3.forward * weapon.Type.reach * size;
        }

        public void Tick(float deltaTime)
        {
            // reach over your shoulder: swap with the weapon on your back
            if (!thrown && !hand.climb && whirl <= 0 && !Player.LocalPlayer.down && DungeonRun.phase == RunPhase.Dungeon
                && !GameMenus.HoldsItem(index) && !(GameOwner.Hammer && index == 1)
                && (hand.gripDown && Behind() || ControllerInput.swapBack && index == 1))
            {
                var weapon = Weapon;
                Weapon = RunInventory.back;
                RunInventory.back = weapon;
                SoundPlayer.Play("grab", hand.position, .8f, .8f);
                SoundPlayer.Play("armor", hand.position, .4f, 1.3f);
                ControllerInput.Buzz(index, .7f, .08f);
                VisualEffects.Burst(VisualEffects.T.Glow, hand.position, 8, 1, .07f, .4f, Weapon.Type.color);
                GameMenus.Toast(Weapon.kind == WeaponKind.Fist ? "HANDS FREE" : Weapon.Name.ToUpper(),
                    RunInventory.back.kind == WeaponKind.Fist ? "" : RunInventory.back.Name + " is on your back", 1.4f, Weapon.Tint);
                drawnAt = Time.time;
            }

            // tap mode: one squeeze takes the weapon out, the next puts it away, a squeeze in mid swing throws it
            if (SaveSystem.Data.toggle && hand.gripDown && Weapon.kind != WeaponKind.Fist && !thrown && !hand.climb && whirl <= 0
                && !Player.LocalPlayer.down && !GameMenus.HoldsItem(index))
            {
                if (on && hand.Speed > 3.2f)
                    Throw();
                else
                    on = !on;
            }

            var active = Active;
            var weaponType = active.Type;
            if (hand.gripDown && Weapon.kind != WeaponKind.Fist && !thrown && Drawn)
            {
                SoundPlayer.Play("grab", hand.position, .5f, 1.2f);
                drawnAt = Time.time;
                lastA = Vector3.zero;
            }

            if (Weapon.Type.Caster && !thrown)
                charge = Mathf.Min(1,
                    charge + Weapon.Type.regen * deltaTime * Fast * ((Weapon.bonuses & WeaponBonus.Swift) != 0 ? 1.4f : 1));
            if (Weapon.kind == WeaponKind.Fist)
                charge = Mathf.Min(1, charge + deltaTime * .22f * Fast);
            Points(out var start, out var end);
            if (lastA == Vector3.zero || (start - lastA).sqrMagnitude > 4)
            {
                lastA = start;
                lastB = end;
            }

            var tv = (end - lastB) / Mathf.Max(deltaTime, 1e-4f) - PlayerMovement.Instance.velocity * .5f;
            float speed = Mathf.Max(hand.Speed, tv.magnitude * .8f);
            swingT = speed > weaponType.minSwingSpeed ? swingT + deltaTime : 0;
            if (speed > 3.4f && !swinging)
            {
                swinging = true;
                SoundPlayer.Play(weaponType.knock > 1.4f && Drawn ? "swing_heavy" : "swing", hand.position,
                    Mathf.Clamp01(speed / 9) * (Drawn ? .6f : .3f), Drawn ? 1 : 1.25f);
            }
            else if (speed < 2)
            {
                swinging = false;
            }

            if (Drawn && speed > 3 && active.kind != WeaponKind.Shield && active.kind != WeaponKind.Bow && Time.time - trailAt > .012f)
            {
                trailAt = Time.time;
                VisualEffects.Emit(VisualEffects.T.Glow, end, Vector3.zero, .05f + .02f * weaponType.knock, .14f,
                    Color.Lerp(weaponType.color, active.Tint, .4f) * .55f);
            }

            if (Player.LocalPlayer.down)
            {
                lastA = start;
                lastB = end;
                return;
            }

            var dots = Dots(active);
            if (speed > weaponType.minSwingSpeed && (!hand.touch || Drawn))
                Sweep(active, dots, end, speed, tv);
            Slap(start, end, speed, weaponType.hitRadius);
            lastA = start;
            lastB = end;
            if (hand.trigDown && !GameMenus.HoldsItem(index) && !GameMenus.PanelOpen && !GameOwner.Steps)
                Special();
            if (!SaveSystem.Data.toggle && hand.gripUp && Weapon.kind != WeaponKind.Fist && !thrown && !hand.climb
                && Time.time - drawnAt > .12f && hand.Speed > 3.2f && !GameMenus.HoldsItem(index))
                Throw();
            if (thrown)
            {
                away += deltaTime;
                if (away > 6)
                    Back();
            }

            if (whirl > 0)
            {
                whirl -= deltaTime;
            }
        }

        float trailAt;
        readonly Vector3[] hitPoints = new Vector3[10];
        readonly Vector3[] lastDot = new Vector3[10];
        int dots;
        int dotAt = -9;
        WeaponKind dotOf;
        /// <summary>Where the balls that cover the weapon are now. Every ball draws its own line through the air, so the sides of an axe or a scythe hit too.</summary>
        Vector4[] Dots(Weapon weapon)
        {
            var l = MonsterHitBoxes.Weapons.TryGetValue(weapon.kind, out var t) ? t : MonsterHitBoxes.Weapons[WeaponKind.Fist];
            bool fist = weapon.kind == WeaponKind.Fist;
            var r = fist ? hand.rotation : WeaponModel.HoldRotation(hand.rotation, weapon.kind, hand.side);
            var point = fist ? hand.position : WeaponModel.HoldPosition(hand.position, hand.rotation, weapon.kind, hand.side);
            float size = fist ? 1 : FightingMoves.Size;
            bool old = dotAt == Time.frameCount - 1 && dotOf == weapon.kind && lastA != Vector3.zero;
            dots = l.Length;
            for (int i = 0; i < dots; i++)
            {
                var normal = point + r * new Vector3(l[i].x, l[i].y, l[i].z) * size;
                lastDot[i] = old && (normal - hitPoints[i]).sqrMagnitude < 4 ? hitPoints[i] : normal;
                hitPoints[i] = normal;
            }

            dotAt = Time.frameCount;
            dotOf = weapon.kind;
            return l;
        }

        void Sweep(Weapon weapon, Vector4[] l, Vector3 end, float speed, Vector3 tv)
        {
            var weaponType = weapon.Type;
            float size = Drawn ? FightingMoves.Size : 1;
            float side = weaponType.wide * size;
            float far = 0;
            for (int q = 0; q < dots; q++)
                far = Mathf.Max(far, (hitPoints[q] - lastDot[q]).sqrMagnitude);
            int steps = Mathf.Clamp((int)(Mathf.Sqrt(far) / .10f) + 1, 1, 9);
            for (int ei = Enemy.All.Count - 1; ei >= 0; ei--)
            {
                if (ei >= Enemy.All.Count)
                    continue;
                var enemy = Enemy.All[ei];
                if (enemy.dead || !enemy.Hittable || cooldowns.TryGetValue(enemy.id, out var t) && Time.time < t)
                    continue;
                if ((enemy.Center - end).sqrMagnitude > (enemy.Bound + 2.2f) * (enemy.Bound + 2.2f))
                    continue;
                Enemy.BodyPart best = null;
                Vector3 place = default;
                for (int s = 1; s <= steps && best == null; s++)
                {
                    for (int q = 0; q < dots && best == null; q++)
                        best = enemy.Touch(Vector3.Lerp(lastDot[q], hitPoints[q], s / (float)steps), l[q].w * size + .02f, out place);
                }

                if (best == null)
                    continue;
                cooldowns[enemy.id] = Time.time + weaponType.cooldown;
                FightingMoves.Instance.Strike(this, weapon, enemy, best, place, tv.sqrMagnitude > .1f ? tv.normalized : hand.Forward,
                    speed);
            }

            World.HitProps(lastB, end, weaponType.hitRadius * size + (weapon.kind == WeaponKind.Fist ? .03f : .02f) + side * .5f, speed,
                tv.normalized);
            if (cooldowns.Count > 60)
                cooldowns.Clear();
        }

        void Slap(Vector3 start, Vector3 end, float speed, float rad)
        {
            for (int k = Projectile.All.Count - 1; k >= 0; k--)
            {
                var projectile = Projectile.All[k];
                if (projectile.owner >= 0 || projectile.done || !projectile.slap)
                    continue;
                var center = Helpers.SegClosest(start, end, projectile.position);
                float range = rad + projectile.radius + .10f;
                if ((center - projectile.position).sqrMagnitude > range * range)
                {
                    center = Helpers.SegClosest(lastB, end, projectile.position);
                    if ((center - projectile.position).sqrMagnitude > range * range)
                        continue;
                }

                if (speed < 1.5f && Weapon.kind != WeaponKind.Shield)
                    continue;
                Deflect(projectile);
            }
        }

        void Deflect(Projectile projectile)
        {
            var direction = hand.velocity.sqrMagnitude > .5f ? hand.velocity.normalized : PlayerMovement.Instance.headRot * Vector3.forward;
            direction.y = Mathf.Clamp(direction.y, -.1f, .5f);
            int level = RunInventory.Level(BoonKind.ReturnToSender);
            var target = Enemy.ClosestToAim(projectile.position, direction, 16, level > 0 ? .3f : .65f);
            float s = Mathf.Max(9, projectile.velocity.magnitude * 1.5f);
            var vector = (target != null ? (target.Center - projectile.position).normalized : direction) * s;
            SoundPlayer.Play("slap", projectile.position, 1);
            SoundPlayer.Play("bonk", projectile.position, .5f, 1.3f);
            VisualEffects.HitSparks(projectile.position, direction, new Color(1, .95f, .7f), .8f);
            ControllerInput.Buzz(index, .9f, .07f);
            FightingMoves.Instance.Combo();
            MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.Turn).Int(projectile.id).Vector(projectile.position)
                .Vector(vector).Int(level > 0 && target != null ? target.id
                : 0).Float((14 + projectile.damage * 1.2f) * (1 + level) * RunInventory.DmgMul(false)));
            if (RunInventory.Has(BoonKind.ColdSnap))
            {
            }
        }

    }
}
