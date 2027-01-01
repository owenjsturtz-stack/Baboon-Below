using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Waves of monsters, and the reward after a fight.</summary>
    public static partial class DungeonRun
    {
        static void FightTick()
        {
            if (fight == null)
            {
                if (MultiplayerManager.IsHost && !SpecialRooms.IdolAwake)
                {
                    foreach (var player in Player.All)
                    {
                        if (player.down)
                            continue;
                        var room = World.RoomAt(player.head);
                        if (room == null || !room.Fight || room.state != RoomState.Fresh || !room.Contains(player.head, 1.25f))
                            continue;
                        room.seen = room.taken = true;
                        StartRoom(room);
                        break;
                    }
                }

                return;
            }

            if (MultiplayerManager.IsHost)
            {
                int cap = 7 + Player.All.Count;
                if (pending.Count > 0)
                {
                    if (Time.time > nextSpawn && Enemy.Alive < cap)
                    {
                        var dequeue = pending.Dequeue();
                        nextSpawn = Time.time + .2f;
                        bool boss = EnemyType.IsBoss(dequeue.k);
                        var place = boss
                            ? (dequeue.k == EnemyKind.Magmaw ? World.Hole(fight.center, fight.center + Vector3.one * 50) : fight.center)
                            : SpawnSpot(fight);
                        if (EnemyType.All[(int)dequeue.k].flies)
                            place.y = 1.1f;
                        var pl = Player.All[0];
                        Enemy.Spawn(dequeue.k, place, Helpers.YawOf((pl.head - place).Flat()), dequeue.e,
                            boss ? BossHp * stageHp[FloorInWorld / 2] / EnemyType.All[(int)dequeue.k].health : HpMul, DmgMul);
                        if (boss)
                            nextSpawn = Time.time + 1;
                    }
                }
                else if (waves.Count > 0)
                {
                    if (Time.time > waveAt && Enemy.Alive <= Mathf.Min(1 + Friends, 3))
                    {
                        foreach (var x in waves.Dequeue())
                            pending.Enqueue(x);
                        waveAt = Time.time + 1.6f;
                    }
                }
                else if (!Left() && Time.time > nextSpawn + .8f)
                {
                    fightsDone++;
                    MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.RoomClear).Byte(fight.id));
                    return;
                }
            }

            HurryUp();
            // stragglers get pulled into the fight
            var localPlayer = Player.LocalPlayer;
            if (localPlayer != null && !localPlayer.down && !fight.Contains(localPlayer.head, .1f))
            {
                outT += Time.deltaTime;
                if (outT > 9 && fight != null)
                {
                    outT = 0;
                    HUD.Fade(.2f);
                    var corridor = fight.links.Count > 0 ? fight.links[0] : null;
                    var point = corridor != null ? World.Free(fight, fight.center + (corridor.middle - fight.center).Flat().normalized * 3)
                        : fight.center;
                    PlayerMovement.Instance.Teleport(point, Helpers.YawOf(fight.center - point));
                    GameMenus.Toast("YOUR FRIENDS NEED YOU!", "", 2, Color.white);
                }
            }
            else
            {
                outT = 0;
            }
        }

        /// <summary>How much faster the last monsters of a fight walk, so that nobody has to look for them.</summary>
        public static float LastOnesHurry { get; private set; } = 1;
        const int LastOnes = 2;
        const float HurryAfter = 9;
        const float HurryFactor = 1.45f;
        static float fewSince;

        static void HurryUp()
        {
            bool few = MultiplayerManager.IsHost && waves.Count == 0 && pending.Count == 0 && fight.type != RoomType.Boss
                && Enemy.Alive <= LastOnes;
            if (!few)
                fewSince = Time.time;
            LastOnesHurry = Time.time - fewSince > HurryAfter ? HurryFactor : 1;
        }

        public static void ReadClear(MessageBuffer message)
        {
            int i = message.Byte();
            if (i >= World.rooms.Count)
                return;
            var room = World.rooms[i];
            bool boss = room.type == RoomType.Boss;
            room.state = RoomState.Done;
            room.clearAt = Time.time;
            fight = null;
            LastOnesHurry = 1;
            stat.rooms++;
            SoundPlayer.Fight(false);
            SoundPlayer.Play("door_open", room.center, .6f);
            Loot.Suck();
            foreach (var player in Player.All)
            {
                if (player.down)
                {
                    player.GetUp(.35f);
                }
            }

            var bm = World.biome;
            if (!boss)
                SoundPlayer.Jingle("j_clear");
            else
                SoundPlayer.Music(bm.music, true);
            GameManager.Instance.StartCoroutine(Later(boss ? 1.6f : .7f, () =>
            {
                if (World.rooms.Contains(room))
                    Reward_(room);
            }));
            if (boss)
            {
                stat.bosses++;
                SaveSystem.Data.bossKills++;
                {
                    var bossKind = BossKind(floor);
                    int bit = bossKind == EnemyKind.Mossjaw ? 2 : bossKind == EnemyKind.Magmaw ? 4 : 0;
                    if (bit != 0 && (SaveSystem.Data.realms & bit) == 0)
                    {
                        SaveSystem.Data.realms |= bit;
                        GameManager.Instance.StartCoroutine(Later(5, () =>
                        {
                            GameMenus.Toast("A NEW PORTAL AWAKES", "Look for it in the castle", 4.5f, Biome.All[bit / 2].accent);
                            SoundPlayer.Jingle("rare");
                        }));
                    }
                }

                if (FloorInWorld == 5)
                {
                    WinRun();
                }
                else
                {
                    GameMenus.Toast(EnemyType.All[(int)BossKind(floor)].name + " IS BEATEN!", "Pick your prize, then drop into the hole", 4,
                        new Color(1, .86f, .42f));
                    SoundPlayer.Jingle("j_win");
                }

                if (Player.LocalPlayer != null)
                    Player.LocalPlayer.Heal(RunInventory.MaxHp * .25f);
                PlayerLevel.AddExperience(60 + 20 * floor);
            }
            else
            {
                GameMenus.Toast("ROOM CLEAR", SealsLeft == 0 && Cleared == Mathf.CeilToInt(Fights * .7f) ? "The last door is open!" : "",
                    1.8f, new Color(.7f, 1, .6f));
            }

            if (PlayerArmor.Stat(ArmorStat.Regen) >= 1 && Player.LocalPlayer != null)
                Player.LocalPlayer.Heal(PlayerArmor.Stat(ArmorStat.Regen));
            if (!boss)
                PlayerLevel.AddExperience(6 + 2 * Mathf.Min(floor, 12));
            Achievement.Check();
            SaveSystem.Dirty();
        }

        static IEnumerator Later(float t, Action action)
        {
            yield return new WaitForSeconds(t);
            action();
        }

        static void Reward_(Room room)
        {
            if (phase != RunPhase.Dungeon)
                return;
            var place = World.Free(room, room.center);
            if (room.type == RoomType.Boss)
            {
                Rewards.Boons(World.Free(room, room.center + Vector3.back * 2.4f), 1, room, true);
                Rewards.Stand(World.Free(room, room.center + Vector3.right * 3.4f), Rewards.RollWeapon(2.2f), 0, room);
                Rewards.GearStand(World.Free(room, room.center + new Vector3(3.0f, 0, -2.6f)), Rewards.RollGear(2.4f + Loop, 2), room);
                if (Helpers.Chance(.25f))
                    Rewards.RelicStand(World.Free(room, room.center + new Vector3(-3.0f, 0, -2.6f)), room);
                MakeExit(room, room.exit);
                if (FloorInWorld == 5)
                    SpecialRooms.Trophy(room, World.Free(room, room.center + Vector3.left * 3.4f));
                return;
            }

            if (room.type == RoomType.Treasure)
            {
                Rewards.Stand(place, Rewards.RollWeapon(2f), 0, room);
                Loot.Bananas(place + Vector3.up * .5f, 20);
                return;
            }

            if (room.type == RoomType.Arena || room.type == RoomType.Captive)
            {
                SpecialRooms.RewardNew(room, place);
                return;
            }

            if (room.type == RoomType.Elite)
            {
                Loot.Bananas(place + Vector3.up * .5f, 10 + 2 * floor);
                if (room.reward != RewardType.Gear && Helpers.Chance(.30f * FloorEvents.GearLuck))
                    Rewards.GearStand(World.Free(room, room.center + Vector3.right * 1.6f), Rewards.RollGear(1.2f), room);
            }
            else if (room.reward != RewardType.Gear && Helpers.Chance(.06f * FloorEvents.GearLuck))
            {
                Rewards.GearStand(World.Free(room, room.center + Vector3.right * 1.6f), Rewards.RollGear(.6f), room);
            }

            switch (room.reward)
            {
                case RewardType.Bananas:
                    Loot.Bananas(place + Vector3.up * .6f, 14 + 4 * Mathf.Min(floor, 12));
                    SoundPlayer.Play("cheer", place, .5f);
                    break;
                case RewardType.Boon:
                    Rewards.Boons(place, room.type == RoomType.Elite ? 1 : 0, room, true);
                    break;
                case RewardType.Weapon:
                    Rewards.Stand(place, Rewards.RollWeapon(room.type == RoomType.Elite ? 1.5f : 0), 0, room);
                    break;
                case RewardType.Heal:
                    Rewards.Fruit(place, .35f, 0, room);
                    break;
                case RewardType.MaxHp:
                    Rewards.Fruit(place, 0, 15, room);
                    break;
                case RewardType.Golden:
                    Loot.Golden(place + Vector3.up * .6f, 2 + (curse >= 3 ? 1 : 0));
                    break;
                case RewardType.Upgrade:
                    Rewards.Anvil(place, 0, room, 1);
                    break;
                case RewardType.Gear:
                    Rewards.GearStand(place, Rewards.RollGear(room.type == RoomType.Elite ? 1.8f : .5f), room);
                    break;
            }
        }

        public static void OnDeath(Enemy enemy)
        {
            if (!enemy.Boss)
                return;
            GameManager.Instance.StartCoroutine(SlowMo());
            if (MultiplayerManager.IsHost)
            {
                waves.Clear();
                pending.Clear();
                foreach (var o in new List<Enemy>(Enemy.All))
                {
                    if (o != enemy && !o.dead && o.kind != EnemyKind.Dummy)
                        o.Die(new HitInfo { attackerId = MultiplayerManager.myId, direction = Vector3.up, knock = 2, back = true });
                }

                nextSpawn = Time.time + 1.2f;
            }
        }

        static IEnumerator SlowMo()
        {
            if (MultiplayerManager.Online || GameManager.baseScale > 1.01f)
                yield break;
            Time.timeScale = .25f;
            float now = Time.unscaledTime;
            while (Time.unscaledTime - now < .8f)
                yield return null;
            if (!GameMenus.PanelOpen)
                Time.timeScale = GameManager.baseScale;
        }

        /// <summary>Host only: the chest was a monster all along.</summary>
        public static void MimicWoke(Enemy enemy)
        {
            var room = World.RoomAt(enemy.position);
            if (fight == null && room != null)
            {
                waves.Clear();
                pending.Clear();
                nextSpawn = Time.time;
                MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.RoomStart).Byte(room.id).Float(MultiplayerManager.Clock));
            }
        }

    }
}
