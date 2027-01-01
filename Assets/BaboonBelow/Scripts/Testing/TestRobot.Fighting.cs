using UnityEngine;

namespace BB
{
    /// <summary>How the robot fights.</summary>
    public static partial class TestRobot
    {
        static void Fight(float deltaTime)
        {
            var movement = PlayerMovement.Instance;
            var localPlayer = Player.LocalPlayer;
            doing = "fight";
            Enemy enemy = null;
            float bestDistance = 1e9f;
            foreach (var otherEnemy in Enemy.All)
            {
                if (otherEnemy.dead || otherEnemy.kind == EnemyKind.Dummy || otherEnemy.state == EnemyState.Hide && !otherEnemy.Boss)
                    continue;
                float distance = (otherEnemy.position - movement.Feet).Flat().magnitude - (otherEnemy.state == EnemyState.Stun ? 1 : 0);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    enemy = otherEnemy;
                }
            }

            var here = Here();
            if (DungeonRun.fight != null && here != DungeonRun.fight)
            {
                GoRoom(DungeonRun.fight, deltaTime);
                return;
            }

            if (enemy == null)
            {
                LookAt(DungeonRun.fight != null ? DungeonRun.fight.center + Vector3.up * .5f : movement.head + movement.Flat, deltaTime);
                return;
            }

            var aimPoint = enemy.AimPoint;
            LookAt(aimPoint, deltaTime, 11);
            float dist = (enemy.position - movement.Feet).Flat().magnitude - enemy.radius;
            strafeT -= deltaTime;
            if (strafeT < 0)
            {
                strafeT = Helpers.RandomBetween(.6f, 1.8f);
                if (Helpers.Chance(.5f))
                    strafe = -strafe;
            }

            var target = (enemy.position - movement.Feet).Flat().normalized;
            var side = Vector3.Cross(Vector3.up, target) * strafe;
            bool ranged = false;
            for (int i = 0; i < 2; i++)
            {
                var weaponHand = FightingMoves.Instance.weaponHands[i];
                if (weaponHand.Weapon.Type.Caster)
                    ranged = true;
                float need = weaponHand.Weapon.Type.Caster ? weaponHand.Weapon.Type.cost : 1;
                if (weaponHand.charge >= need
                    && dist < (weaponHand.Weapon.Type.Caster || weaponHand.Weapon.kind == WeaponKind.Sword
                    || weaponHand.Weapon.kind == WeaponKind.Dagger || weaponHand.Weapon.kind == WeaponKind.Rang
                    || weaponHand.Weapon.kind == WeaponKind.Shield ? 9 : 2.2f) && Helpers.Chance(.12f))
                {
                    if (i == 0)
                        ControllerInput.Left.trig = 1;
                    else
                        ControllerInput.Right.trig = 1;
                }
            }

            bool danger = (enemy.state == EnemyState.Wind || enemy.state == EnemyState.Act) && dist < 1.6f && Helpers.Chance(.85f);
            if (enemy.ParryOpen && Helpers.Chance(.35f))
                Swing();
            float close = enemy.Boss ? .55f : .42f;
            Vector3 mv;
            if (danger && !enemy.ParryOpen)
            {
                mv = -target + side * .8f;
            }
            else if (dist > close)
            {
                var forward = World.Flow(movement.Feet, enemy.position.WithY(0));
                mv = forward.sqrMagnitude > .01f ? forward + side * (dist < 2.5f ? .35f : .1f) : target;
            }
            else if (dist < close * .5f)
            {
                mv = -target + side;
            }
            else
            {
                mv = side * .7f;
            }

            if (World.NearPit(movement.Feet + mv.normalized * .55f, .15f))
            {
                mv = World.Flow(movement.Feet,
                    World.Free(World.currentRoom, World.currentRoom.center + (enemy.position - World.currentRoom.center) * .5f));
                if (World.NearPit(movement.Feet + mv.normalized * .4f, .1f))
                    mv = -mv;
            }

            Walk(mv, dist > 2 ? 1 : .8f);
            if (dist < 1.15f || enemy.type.flies && dist < 1.4f)
                Swing();
            if (slamT < 0 && dist < 1.6f && Helpers.Chance(deltaTime * .35f))
                slamT = 0;
            foreach (var projectile in Projectile.All)
            {
                if (projectile.owner < 0 && projectile.slap && (projectile.position - movement.head).magnitude < 1.4f
                    && Helpers.Chance(.4f))
                    Swing();
            }
        }

    }
}
