using System;
using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Takes pictures of monsters and rooms to check how they look.</summary>
    public static partial class TestRobot
    {
        public static System.Collections.IEnumerator Gallery()
        {
            yield return new WaitForSeconds(.6f);
            var place = new Vector3(0, 0, .6f);
            PlayerMovement.Instance.Teleport(place + Vector3.back * 1.05f, 0);
            galAt = place + Vector3.up * .5f;
            var player = Player.Add(3, false);
            var packs = new[]
            {
                (WeaponKind.Club, WeaponKind.Shield),
                (WeaponKind.Sword, WeaponKind.Dagger),
                (WeaponKind.Hammer, WeaponKind.Fist),
                (WeaponKind.Bow, WeaponKind.Axe),
                (WeaponKind.Fire, WeaponKind.Storm),
                (WeaponKind.Spear, WeaponKind.Rang),
                (WeaponKind.Fist, WeaponKind.Fist)
            };
            for (int i = 0; i < packs.Length; i++)
            {
                player.SetInfo("Test " + i, i % Cosmetics.Furs.Length, i % Cosmetics.Hats.Length);
                float yw = i == 5 ? 215 : i == 6 ? 90 : 165;
                var rotation = Quaternion.Euler(0, yw, 0);
                var message = new MessageBuffer();
                message.Vector(place + Vector3.up * .68f).Rotation(rotation * Quaternion.Euler(4, 0, 0));
                for (int height = 0; height < 2; height++)
                {
                    float s = height == 0 ? -1 : 1;
                    message.Vector(place + rotation * new Vector3(s * .30f, i == 6 ? .06f : .44f, .30f))
                        .Rotation(rotation * Quaternion.Euler(i == 6 ? 60 : 0, 0, 0)).Byte(i == 6 ? 0
                        : 255).Byte(0).Int(new Weapon(height == 0 ? packs[i].Item1 : packs[i].Item2).Pack).Byte(i != 6);
                }

                message.Short(100).Short(100).Byte(false);
                player.ReadPose(message);
                yield return new WaitForSeconds(.7f);
                player.ReadPose(Copy(message));
                yield return new WaitForSeconds(.5f);
                TestSettings.Shot("baboon" + i);
                yield return null;
                yield return null;
                if (i == 0)
                {
                    PlayerMovement.Instance.Teleport(player.hand[1] + new Vector3(.05f, -.52f, -.42f), 0);
                    galAt = player.hand[1];
                    yield return new WaitForSeconds(.4f);
                    TestSettings.Shot("grip");
                    yield return null;
                    yield return null;
                    PlayerMovement.Instance.Teleport(place + Vector3.back * 1.05f, 0);
                    galAt = place + Vector3.up * .5f;
                }
            }

            Player.Remove(3);
            GameManager.cheatGod = true;
            for (int k = 0; k < EnemyType.All.Length; k++)
            {
                var enemyKind = (EnemyKind)k;
                if (enemyKind == EnemyKind.Dummy || TestSettings.only >= 0 && k < TestSettings.only)
                    continue;
                bool boss = EnemyType.IsBoss(enemyKind);
                float dist = boss ? 5 : 2.1f;
                PlayerMovement.Instance.Teleport(place + Vector3.back * dist, 0);
                galAt = place + Vector3.up * (boss ? 1.5f : .5f);
                Enemy.Spawn(enemyKind, place + Vector3.up * (EnemyType.All[k].flies ? .8f : 0), 180,
                    k < 8 && k % 3 == 2 ? (EliteKind)(1 + k / 2) : EliteKind.None, 1, 1);
                yield return new WaitForSeconds(boss ? 3 : 1.4f);
                var enemy = Enemy.All.Find(otherEnemy => otherEnemy.kind == enemyKind);
                for (int s = 0; s < (boss ? 6 : 3); s++)
                {
                    if (enemy != null)
                        galAt = enemy.AimPoint;
                    yield return new WaitForSeconds(.12f);
                    TestSettings.Shot(enemyKind + "_" + s + "_" + (enemy != null ? enemy.state + "" + enemy.step : "gone"));
                    yield return new WaitForSeconds(boss ? 1.4f : .8f);
                    if (!boss)
                        PlayerMovement.Instance.Teleport((enemy != null ? enemy.position.Flat() : place) + Vector3.back * dist, 0);
                }

                foreach (var otherEnemy in Enemy.All.ToArray())
                {
                    if (otherEnemy.kind != EnemyKind.Dummy)
                        otherEnemy.Vanish();
                }

                Projectile.ClearAll();
                yield return new WaitForSeconds(.2f);
            }

            TestSettings.Report("gallery done");
            TestSettings.Quit();
        }

        /// <summary>Visits every room of a floor and takes pictures.</summary>
        public static System.Collections.IEnumerator Rooms()
        {
            yield return new WaitForSeconds(.6f);
            MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.RunStart).Int(TestSettings.seed != 0 ? TestSettings.seed
                : 5).Byte(0).Byte(0).Float(MultiplayerManager.Clock).Byte(Mathf.Max(0, TestSettings.realm)));
            GameManager.Instance.StartCoroutine(Jump(Mathf.Max(0, TestSettings.floor)));
            yield return new WaitForSeconds(1);
            while (DungeonRun.phase != RunPhase.Dungeon || !World.ready || DungeonRun.floor != Mathf.Max(0, TestSettings.floor))
                yield return null;
            yield return new WaitForSeconds(1);
            foreach (var room in World.rooms)
            {
                room.state = RoomState.Done;
                room.taken = true;
            }

            RunInventory.bananas = 500;
            foreach (var room in new List<Room>(World.rooms))
            {
                var corridor = room.links[0];
                var vector = (corridor.middle - room.center).Flat().normalized;
                float half = Mathf.Abs(vector.x) > .5f ? room.HalfWidth : room.HalfHeight;
                PlayerMovement.Instance.Teleport(World.Clamp(room.center + vector * (half - .9f), .3f), Helpers.YawOf(-vector));
                galAt = room.center + Vector3.up * .8f;
                yield return new WaitForSeconds(1.1f);
                TestSettings.Shot("room" + room.id + "_" + room.type + "_" + room.reward);
                yield return null;
                yield return null;
                if (!room.Fight && room.type != RoomType.Start)
                {
                    PlayerMovement.Instance.Teleport(World.Clamp(room.center + vector * (room.type == RoomType.Shop ? 1.4f : 1.9f), .3f),
                        Helpers.YawOf(-vector));
                    galAt = room.center + Vector3.up * .55f;
                    yield return new WaitForSeconds(1.4f);
                    TestSettings.Shot("near" + room.id + "_" + room.type);
                    yield return null;
                    yield return null;
                }
            }

            foreach (char letter in "=HbWo~")
            {
                if (LookAt(letter))
                {
                    yield return new WaitForSeconds(1.2f);
                    TestSettings.Shot("tile_" + (int)letter);
                    yield return null;
                    yield return null;
                }
            }

            GameMenus.Pause();
            yield return new WaitForSecondsRealtime(.7f);
            TestSettings.Shot("menu");
            yield return new WaitForSecondsRealtime(.3f);
            GameMenus.Close();
            TestSettings.Report("rooms done");
            Gaps();
            TestSettings.Quit();
        }

        // ---------- real hand work: pots, the weapon on the back, a lever and climbing
        static PushButton Nearest(string what)
        {
            PushButton pushButton = null;
            foreach (var btn in GameMenus.btns)
            {
                if (btn.Shown && (!GameMenus.panel || btn.transform.IsChildOf(GameMenus.panel))
                    && btn.label.text.StartsWith(what, StringComparison.OrdinalIgnoreCase)
                    && (pushButton == null
                    || (btn.transform.position - PlayerMovement.Instance.head).sqrMagnitude
                    < (pushButton.transform.position - PlayerMovement.Instance.head).sqrMagnitude))
                    pushButton = btn;
            }

            return pushButton;
        }

    }
}
