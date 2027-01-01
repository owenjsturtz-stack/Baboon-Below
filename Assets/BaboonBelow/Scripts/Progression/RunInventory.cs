using System;
using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>What you carry during one run: weapons, boons and bananas.</summary>
    public static class RunInventory
    {
        public static readonly int[] boon = new int[(int)BoonKind.Count];
        public static readonly Weapon[] weapons = { new Weapon(WeaponKind.Fist), new Weapon(WeaponKind.Club) };
        /// <summary>The spare weapon on your back.</summary>
        public static Weapon back = new Weapon(WeaponKind.Fist);
        public static int bananas, golden, rerolls, livesUsed, secondWind;
        public static float hotUntil, cryUntil, cryAmt, parryUntil;
        public static int kills, floorsDone;
        public static float dealt;
        public static readonly List<int> order = new List<int>();
        public static int Level(BoonKind boonKind) => boon[(int)boonKind];
        public static bool Has(BoonKind boonKind) => boon[(int)boonKind] > 0;
        public static void Reset()
        {
            Array.Clear(boon, 0, boon.Length);
            order.Clear();
            var data = SaveSystem.Data;
            back = new Weapon(WeaponKind.Fist);
            weapons[0] = new Weapon(WeaponKind.Fist);
            weapons[1] = new Weapon((WeaponKind)(data.weapons.Contains(data.startWeapon) ? data.startWeapon : 1));
            bananas = 20 * UpgradeLevel(UpgradeKind.Pocket);
            golden = 0;
            rerolls = UpgradeLevel(UpgradeKind.Reroll);
            livesUsed = 0;
            secondWind = UpgradeLevel(UpgradeKind.SecondWind);
            hotUntil = cryUntil = parryUntil = -1;
            kills = 0;
            dealt = 0;
            floorsDone = 0;
            bonusHp = 0;
            cryAmt = 0;
        }

        public static int UpgradeLevel(UpgradeKind upgradeKind) => SaveSystem.Data.up[(int)upgradeKind];
        public static float MaxHp => 100 + 10 * UpgradeLevel(UpgradeKind.Fur) + 20 * Level(BoonKind.BigBanana) + bonusHp
            + Mathf.Round(PlayerArmor.Stat(ArmorStat.Health)) + PlayerLevel.HealthBonus;

        public static float bonusHp;
        public static float Luck => Level(BoonKind.TreasureNose) * 1.2f + UpgradeLevel(UpgradeKind.Luck) * .25f
            + PlayerArmor.Stat(ArmorStat.Luck);
        public static float BananaMul => (1 + .1f * UpgradeLevel(UpgradeKind.Luck)) * (1 + .2f * Level(BoonKind.Magnet))
            * (1 + .01f * PlayerArmor.Stat(ArmorStat.Banana) + Relic.Bananas) * FloorEvents.Bananas;
        public static float PriceMul => 1 - .15f * Level(BoonKind.Bargain);
        public static float LaunchMul => 1 + .05f * UpgradeLevel(UpgradeKind.Palms) + PlayerArmor.Stat(ArmorStat.Jump) * .01f;
        public static float SlamMul => (1 + .5f * Level(BoonKind.SilverbackSlam)) * (1 + .05f * UpgradeLevel(UpgradeKind.Arms));
        public static float SlamR => 2.3f + .45f * Level(BoonKind.SilverbackSlam);

        /// <summary>All damage bonuses that do not depend on the target.</summary>
        public static float DmgMul(bool melee)
        {
            float factor = 1 + .05f * UpgradeLevel(UpgradeKind.Arms) + PlayerLevel.DamageBonus
                + .01f * PlayerArmor.Stat(melee ? ArmorStat.Melee : ArmorStat.Power);
            if (melee)
                factor += .15f * Level(BoonKind.HeavyHands) + .08f * Level(BoonKind.GiantGrip);
            float now = Time.time;
            if (now < hotUntil)
                factor += .25f * Level(BoonKind.HotTemper);
            if (now < cryUntil)
                factor += cryAmt;
            var player = Player.LocalPlayer;
            if (player != null && player.health < player.maxHp * .4f)
                factor += .3f * Level(BoonKind.Berserk);
            if (PlayerMovement.Instance.airTime > .35f)
                factor += .35f * Level(BoonKind.DeathFromAbove);
            return factor * GameOwner.Strong;
        }

        public static void AddBoon(BoonKind boonKind, int count)
        {
            int i = (int)boonKind;
            int o = boon[i];
            boon[i] = Mathf.Min(BoonType.All[i].maxLevel, boon[i] + count);
            if (!order.Contains(i))
                order.Add(i);
            if (!SaveSystem.Data.seenBoons.Contains(i))
            {
                SaveSystem.Data.seenBoons.Add(i);
                SaveSystem.Dirty();
            }

            var player = Player.LocalPlayer;
            if (boonKind == BoonKind.BigBanana && player != null)
            {
                int direction = 20 * (boon[i] - o);
                player.maxHp = MaxHp;
                player.Heal(direction + 10);
            }
        }
    }
}
