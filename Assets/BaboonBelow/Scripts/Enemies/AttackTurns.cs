namespace BB
{
    /// <summary>Only a few enemies attack the same player at once, so fights stay fair.</summary>
    static class AttackTurns
    {
        static readonly int[] melee = new int[GameConstants.MaxPlayers];
        static readonly int[] range = new int[GameConstants.MaxPlayers];
        public static void Count()
        {
            System.Array.Clear(melee, 0, 4);
            System.Array.Clear(range, 0, 4);
            foreach (var enemy in Enemy.All)
            {
                if (!enemy.dead && (enemy.state == EnemyState.Wind || enemy.state == EnemyState.Act) && enemy.targetId >= 0
                    && enemy.targetId < 4)
                {
                    if (enemy.kind == EnemyKind.Hexer || enemy.kind == EnemyKind.Sporeling || enemy.kind == EnemyKind.Wisp)
                        range[enemy.targetId]++;
                    else
                        melee[enemy.targetId]++;
                }
            }
        }

        public static bool Take(Enemy enemy, bool m)
        {
            if (enemy.targetId < 0 || enemy.targetId >= 4)
                return false;
            int max = m ? 2 + (DungeonRun.floor >= 3 ? 1 : 0) + (CurseRules.Level >= 5 ? 1 : 0) : 2;
            var a = m ? melee : range;
            if (a[enemy.targetId] >= max)
                return false;
            a[enemy.targetId]++;
            return true;
        }
    }
}
