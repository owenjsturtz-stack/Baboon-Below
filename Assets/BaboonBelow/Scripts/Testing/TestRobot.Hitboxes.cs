using System;
using System.Collections;
using UnityEngine;

namespace BB
{
    /// <summary>Robot tests for hitboxes. Only test builds use this.</summary>
    public static partial class TestRobot
    {
        /// <summary>One step of a -bb-do script. False when it does not know the step.</summary>
        static bool StepHit(string first, string[] words, ref Func<bool> ok, ref float max) => false;
        /// <summary>A test of its own, started with a switch from Tests.extra, or null.</summary>
        internal static IEnumerator TestHit() => TestSettings.extra.ContainsKey("-bb-duel") ? Duel() : null;
        /// <summary>Every monster attacks a player who stands still. Counts its attacks, how often the old ball would have hit and how often its body really does.</summary>
        static IEnumerator Duel()
        {
            yield return new WaitForSeconds(2);
            GameManager.cheatGod = true;
            var home = new Vector3(0, 0, .6f);
            for (int k = 0; k < EnemyType.All.Length; k++)
            {
                var enemyKind = (EnemyKind)k;
                if (enemyKind == EnemyKind.Dummy)
                    continue;
                TestSettings.bites.Clear();
                TestSettings.balls.Clear();
                PlayerMovement.Instance.Teleport(home, 0);
                Enemy.Spawn(enemyKind,
                    home + Vector3.forward * (EnemyType.IsBoss(enemyKind) ? 4 : 2.6f) + Vector3.up * (EnemyType.All[k].flies ? .8f : 0),
                    180, EliteKind.None, 1, 1);
                yield return null;
                var enemy = Enemy.All.Find(otherEnemy => otherEnemy.kind == enemyKind);
                int acts = 0;
                var last = EnemyState.Spawn;
                float near = 99;
                float t = 0;
                while (t < 16)
                {
                    t += Time.deltaTime;
                    if (enemy == null || enemy.dead)
                        enemy = Enemy.All.Find(otherEnemy => otherEnemy.kind == enemyKind && !otherEnemy.dead);
                    if (enemy != null)
                    {
                        if (enemy.state == EnemyState.Act && last != EnemyState.Act)
                            acts++;
                        last = enemy.state;
                        near = Mathf.Min(near, (enemy.position - PlayerMovement.Instance.Feet).Flat().magnitude);
                    }

                    if ((PlayerMovement.Instance.Feet - home).Flat().magnitude > .3f)
                        PlayerMovement.Instance.Teleport(home, 0);
                    yield return null;
                }

                TestSettings.Log("DUEL " + enemyKind + ": attacks " + acts + ", old hits " + TestSettings.balls.Count + ", real hits "
                    + TestSettings.bites.Count + ", closest " + near.ToString("0.00") + " m");
                foreach (var otherEnemy in Enemy.All.ToArray())
                {
                    if (otherEnemy.kind != EnemyKind.Dummy)
                        otherEnemy.Vanish();
                }

                Projectile.ClearAll();
                yield return new WaitForSeconds(.3f);
            }

            TestSettings.Report("duel done");
            TestSettings.Quit();
        }
    }
}
