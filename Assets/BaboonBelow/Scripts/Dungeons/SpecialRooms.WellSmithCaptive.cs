using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>The wishing well, the smith and the captive.</summary>
    public static partial class SpecialRooms
    {
        // ---------- throw bananas in, hope for the best
        static void Well(Room room, Vector3 forward, float yaw)
        {
            var place = room.center - forward * .9f;
            HProp(room, "well", place, yaw, 1, new Vector3(1.3f, .75f, 1.3f));
            World.AddLight(room, place + Vector3.up * .9f, new Color(.4f, .8f, 1), 4.5f);
            int count = 0;
            int Cost() => Rewards.Price(12 + 8 * count + 2 * Mathf.Min(DungeonRun.floor, 12));
            var board = new GameObject("wish").transform;
            board.SetParent(room.root, false);
            board.position = room.center + forward * .55f + Vector3.up * .60f;
            board.rotation = Quaternion.LookRotation(-forward) * Quaternion.Euler(10, 0, 0);
            GameMenus.Sign(board, .76f, .40f, .06f);
            var heading = GameMenus.Text(board, "WISHING WELL", .62f, new Color(.6f, .9f, 1));
            heading.transform.localPosition = Vector3.up * .17f;
            var button = new PushButton(board, Vector3.zero, .62f, .17f, "", GameMenus.Blue, () =>
            {
                if (RunInventory.bananas < Cost())
                    return;
                RunInventory.bananas -= Cost();
                count++;
                SoundPlayer.Play("splash", place, .9f);
                for (int i = 0; i < 14; i++)
                    VisualEffects.Emit(VisualEffects.T.Glow,
                        place + Vector3.up * .8f + Helpers.OnCircle(Helpers.RandomBetween(0, 6.3f), .3f),
                        Vector3.up * Helpers.RandomBetween(1.5f, 3.5f), .10f, .8f, new Color(.5f, .85f, 1));
                float radius = Helpers.Rand - .02f * RunInventory.Luck;
                var offset = World.Free(room, room.center + forward * 1.9f + Vector3.Cross(Vector3.up, forward) * (count - 2) * 1.2f);
                if (radius < .10f)
                {
                    Rewards.GearStand(offset, Rewards.RollGear(2.5f, 1), room);
                }
                else if (radius < .24f)
                {
                    Loot.Golden(place + Vector3.up, 3);
                    GameMenus.Toast("GOLDEN WISH!", "", 1.6f, new Color(1, .8f, .3f));
                }
                else if (radius < .42f)
                {
                    RunInventory.bonusHp += 12;
                    Player.LocalPlayer.maxHp = RunInventory.MaxHp;
                    Player.LocalPlayer.Heal(20);
                    GameMenus.Toast("YOU FEEL BIGGER", "+12 maximum health for this run", 2, new Color(.6f, 1, .6f));
                }
                else if (radius < .62f)
                {
                    Player.LocalPlayer.Heal(RunInventory.MaxHp * .4f);
                    GameMenus.Toast("REFRESHING!", "", 1.6f, new Color(.6f, 1, .6f));
                }
                else if (radius < .80f)
                {
                    Loot.Bananas(place + Vector3.up, Mathf.RoundToInt(Cost() * 1.9f));
                    GameMenus.Toast("IT THREW THEM BACK!", "and a few more", 1.8f, new Color(1, .85f, .3f));
                }
                else
                {
                    GameMenus.Toast("BLUB...", "The well says thank you", 1.8f, new Color(.6f, .8f, 1));
                }
            }, .34f);
            button.isAllowed = () => count < 4 && RunInventory.bananas >= Cost();
            button.text = () => count >= 4 ? "THE WELL IS FULL" : "MAKE A WISH\n<size=80%>throw in " + Cost() + " bananas";
        }

        // ---------- better weapons for bananas
        static void Smith(Room otherRoom, Vector3 forward, Vector3 side, float yaw)
        {
            var middle = otherRoom.center;
            HProp(otherRoom, "furnace", middle - forward * 2.6f, yaw, 1, new Vector3(1.4f, 2, 1));
            World.Fire(otherRoom.root, middle - forward * 2.15f + Vector3.up * .42f, .22f);
            World.AddLight(otherRoom, middle - forward * 1.7f + Vector3.up * .8f, new Color(1.5f, .7f, .25f), 7);
            Prop(otherRoom, "anvil", middle - forward * 1.3f + side * 1.15f, yaw + 30, 1, true, new Vector3(.6f, .6f, .5f));
            NpcBaboon.Add(otherRoom.root, middle - forward * 1.45f - side * .15f, yaw, 1, 0, "Smithy").Set(1, 0,
                new[] { 0, new ArmorPiece { id = 10, rarity = 2 }.Pack, new ArmorPiece { id = 11, rarity = 2 }.Pack, 0 });
            int left = 3;
            var board = new GameObject("smith").transform;
            board.SetParent(otherRoom.root, false);
            board.position = middle + forward * .30f + Vector3.up * .66f;
            board.rotation = Quaternion.LookRotation(-forward) * Quaternion.Euler(8, 0, 0);
            GameMenus.Sign(board, 1.40f, .58f, .10f);
            var heading = GameMenus.Text(board, "", .5f, new Color(1, .8f, .45f));
            heading.transform.localPosition = Vector3.up * .30f;
            GameMenus.Add(new Interactable { transform = board, radius = .01f, room = otherRoom, tick = deltaTime =>
            {
                string line = left > 0 ? "THE SMITH  <size=75%>" + left + (left == 1 ? " job left" : " jobs left") : "THE FIRE IS OUT";
                if (heading.text != line)
                    heading.text = line;
            } });
            for (int k = 0; k < 2; k++)
            {
                int i = k;
                float x = k == 0 ? -.34f : .34f;
                int Up() => Rewards.Price(38 + 34 * RunInventory.weapons[i].rarity + 3 * Mathf.Min(DungeonRun.floor, 12));
                int Count()
                {
                    int count = 0;
                    foreach (var weaponBonus in Weapon.AffAll)
                    {
                        if ((RunInventory.weapons[i].bonuses & weaponBonus) != 0)
                            count++;
                    }

                    return count;
                }

                int En() => Rewards.Price(34 + 30 * Count() + 3 * Mathf.Min(DungeonRun.floor, 12));
                void Spark()
                {
                    left--;
                    SoundPlayer.Play("bonk", middle, 1);
                    SoundPlayer.PlayUi("upgrade");
                    VisualEffects.Burst(VisualEffects.T.Spark, middle - forward * 1.3f + side * 1.15f + Vector3.up * .7f, 40, 4, .07f, .7f,
                        new Color(1, .7f, .3f), default, 2);
                }

                string hand = k == 0 ? "LEFT  " : "RIGHT  ";
                var pushButton = new PushButton(board, new Vector3(x, .13f, 0), .64f, .17f, "", GameMenus.Gold, () =>
                {
                    int p = Up();
                    if (RunInventory.bananas < p)
                        return;
                    RunInventory.bananas -= p;
                    var weapon = RunInventory.weapons[i];
                    weapon.rarity++;
                    RunInventory.weapons[i] = weapon;
                    Spark();
                    GameMenus.Toast(weapon.Name.ToUpper(), Weapon.RarName[weapon.rarity] + " now!  " + Mathf.RoundToInt(weapon.Damage)
                        + " damage", 2.4f, weapon.Tint);
                }, .27f);
                pushButton.isAllowed = () => left > 0 && RunInventory.weapons[i].kind != WeaponKind.Fist
                    && RunInventory.weapons[i].rarity < 4 && RunInventory.bananas >= Up();
                pushButton.text = () => hand + RunInventory.weapons[i].Name + "\n<size=85%>"
                    + (RunInventory.weapons[i].rarity >= 4 ? "already legendary"
                    : "make it " + Weapon.RarName[RunInventory.weapons[i].rarity + 1] + "  " + Up() + " bananas");
                var a1 = new PushButton(board, new Vector3(x, -.06f, 0), .64f, .17f, "", GameMenus.Purple, () =>
                {
                    int p = En();
                    if (RunInventory.bananas < p)
                        return;
                    RunInventory.bananas -= p;
                    var weapon = RunInventory.weapons[i];
                    var weaponBonuss = new List<WeaponBonus>();
                    foreach (var q2 in Weapon.AffAll)
                    {
                        if ((weapon.bonuses & q2) == 0)
                            weaponBonuss.Add(q2);
                    }

                    var pick = weaponBonuss[UnityEngine.Random.Range(0, weaponBonuss.Count)];
                    weapon.bonuses |= pick;
                    RunInventory.weapons[i] = weapon;
                    Spark();
                    GameMenus.Toast("ENCHANTED!", Weapon.AffText(pick), 3, new Color(.85f, .6f, 1));
                }, .27f);
                a1.isAllowed = () => left > 0 && RunInventory.weapons[i].kind != WeaponKind.Fist && Count() < 3
                    && RunInventory.bananas >= En();
                a1.text = () => "ENCHANT " + hand.Trim() + "\n<size=85%>"
                    + (Count() >= 3 ? "it is full of magic" : "a random power  " + En() + " bananas");
            }
        }

        static void Captive(Room otherRoom, Vector3 forward, float yaw)
        {
            var place = World.Local(otherRoom, otherRoom.center - forward * 9);
            place = otherRoom.center + (place - otherRoom.center) * .62f;
            HProp(otherRoom, "cage", place, yaw, 1);
            var box = Helpers.NewBoxCollider(otherRoom.root, place - otherRoom.root.position + Vector3.up * .95f,
                new Vector3(1.05f, 1.9f, 1.05f), GameConstants.World, "cage");
            otherRoom.shadeSpots.Add(new Vector4(place.x, place.z, .8f, 2));
            for (int i = 0; i < otherRoom.walkable.Length; i++)
            {
                if ((otherRoom.CellPos(i) - place).Flat().magnitude < 1.05f)
                    otherRoom.walkable[i] = 1;
            }

            otherRoom.spots.RemoveAll(start => (start - place).Flat().magnitude < 1.4f);
            var rot = Quaternion.Euler(0, yaw, 0);
            var hinge = new GameObject("hinge").transform;
            hinge.SetParent(otherRoom.root, false);
            hinge.position = place + rot * new Vector3(.29f, .07f, .50f);
            hinge.rotation = rot * Quaternion.Euler(0, 180, 0);
            Helpers.NewObject("door", hinge, AssetLoader.Mesh("cage_door"), AssetLoader.Char("Hall"));
            var random = new SeededRandom(otherRoom.seed + 41);
            var npc = NpcBaboon.Add(otherRoom.root, place + Vector3.up * .10f, yaw, random.IntBelow(Cosmetics.Furs.Length), 0, "Prisoner");
            npc.lines = new[] { "Help! Over here!", "Beat them! I believe in you!" };
            float open = 0;
            bool free = false;
            GameMenus.Add(new Interactable { transform = hinge, radius = .01f, room = otherRoom, tick = deltaTime =>
            {
                if (otherRoom.state != RoomState.Done)
                    return;
                if (!free)
                {
                    free = true;
                    SoundPlayer.Play("door_open", place, .8f, 1.3f);
                    SoundPlayer.Play("cheer", place, 1);
                    npc.lines = thanks;
                    npc.cheer = 6;
                }

                if (open < 1)
                {
                    open = Mathf.Min(1, open + deltaTime * 1.5f);
                    hinge.rotation = rot * Quaternion.Euler(0, 180 - 118 * Helpers.OutBack(open), 0);
                }
            } });
        }

        /// <summary>Extra presents after the fights in the new rooms.</summary>
        public static void RewardNew(Room room, Vector3 place)
        {
            var forward = Rewards.DoorDir(room);
            var side = Vector3.Cross(Vector3.up, forward);
            if (room.type == RoomType.Arena)
            {
                Rewards.GearStand(World.Free(room, room.center + side * 1.5f), Rewards.RollGear(2.6f, 2), room);
                Rewards.Boons(World.Free(room, room.center - side * 1.6f + forward * .5f), 1, room, true);
                Loot.Bananas(place + Vector3.up * .6f, 20 + 4 * Mathf.Min(DungeonRun.floor, 12));
                Loot.Golden(place + Vector3.up * .6f, 2);
            }
            else
            {
                Rewards.GearStand(World.Free(room, room.center + forward * .5f), Rewards.RollGear(1.4f, 1), room);
                Loot.Bananas(place + Vector3.up * .6f, 12 + 3 * Mathf.Min(DungeonRun.floor, 12));
                GameMenus.Toast("YOU SAVED A BABOON!", "They want you to have this", 3, new Color(.7f, 1, .6f));
            }
        }

        /// <summary>What a chest holds.</summary>
        static void ChestLoot(Room room, Vector3 point, float luck)
        {
            float radius = Helpers.Rand;
            if (room.type == RoomType.Secret && Helpers.Chance(.55f))
            {
                Rewards.RelicStand(point, room);
                return;
            }

            if (room.type == RoomType.Climb && Helpers.Chance(.30f))
            {
                Rewards.RelicStand(point, room);
                return;
            }

            if (radius < .34f)
                Rewards.GearStand(point, Rewards.RollGear(luck, luck > 1.5f ? 1 : 0), room);
            else if (radius < .66f)
                Rewards.Stand(point, Rewards.RollWeapon(luck), 0, room);
            else
                Rewards.Boons(point, luck > 1 ? 1 : 0, room, true);
        }
    }
}
