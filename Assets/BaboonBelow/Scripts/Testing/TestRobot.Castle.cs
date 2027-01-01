using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>The robot in the castle: walking to the gate and trying what stands there.</summary>
    public static partial class TestRobot
    {
        static void InCamp(float deltaTime)
        {
            think += deltaTime;
            if (TestSettings.stop == -2)
            {
                if (think > 3)
                {
                    TestSettings.Shot("continue");
                    TestSettings.stop = -3;
                    think = 0;
                    DungeonRun.Resume();
                }

                return;
            }

            if (menuAt > 0)
            {
                if (Time.unscaledTime > menuAt)
                {
                    menuAt = 0;
                    GameMenus.Close();
                }

                return;
            }

            if (TestSettings.join != null || MultiplayerManager.role == MultiplayerManager.Role.Client)
            {
                LookAt(new Vector3(0, .6f, 12), deltaTime);
                return;
            }

            if (TestSettings.tour)
            {
                float progress = think / 4;
                Vector3[] at =
                {
                    new Vector3(0, .8f, 6), new Vector3(-2.15f, .8f, 9.1f), new Vector3(7.7f, .8f, 3.3f), new Vector3(7.9f, .84f, .2f),
                    new Vector3(-7.3f, .82f, -2.95f), new Vector3(7.6f, .8f, -3.1f), new Vector3(-3.35f, .98f, -8.5f),
                    new Vector3(2.45f, .8f, -2.2f), new Vector3(7.9f, .84f, 9.6f), new Vector3(3.35f, .98f, -8.5f),
                    new Vector3(-10.75f, 1.6f, -4.6f), new Vector3(11.4f, 1, 10), new Vector3(8.5f, .7f, -9), new Vector3(0, 2, -9.4f)
                };
                float[] face = { 0, 152, 300, 270, 128, 236, 24, 218, 265, 336, 90, 270, 0, 0 };
                int i = (int)progress;
                ControllerInput.Left.grip = ControllerInput.Right.grip = 0;
                if (i >= at.Length)
                {
                    if (!GameMenus.PanelOpen && progress < at.Length + .2f)
                        GameMenus.Pause();
                    if (progress > at.Length + .6f && GameMenus.PanelOpen)
                    {
                        TestSettings.Shot("menu");
                        TestSettings.tour = false;
                        think = 0;
                        menuAt = Time.unscaledTime + 1;
                    }

                    return;
                }

                var tg = at[i];
                var stand = i == 0 ? new Vector3(0, 0, -3)
                    : tg.Flat() + Helpers.OnCircle((90 - face[i]) * Mathf.Deg2Rad, i == 13 ? 6 : i == 11 ? 2.6f : i == 10 ? 3.6f : i == 12
                    ? 1.5f : 1.0f);
                LookAt(tg, deltaTime, 5);
                if (Mathf.Repeat(think, 4) < deltaTime * 1.5f)
                {
                    PlayerMovement.Instance.Teleport(stand, 0);
                    yaw = Helpers.YawOf(tg - stand);
                }

                if (Mathf.Repeat(think, 4) > 2.4f && Mathf.Repeat(think - deltaTime, 4) <= 2.4f)
                    TestSettings.Shot("camp" + i);
                return;
            }

            if (runsDone >= TestSettings.runs)
            {
                TestSettings.Report("finished");
                TestSettings.Quit();
                return;
            }

            if (think < 2.5f)
            {
                LookAt(new Vector3(0, .8f, 13), deltaTime);
                return;
            }

            if (TestSettings.host && Player.All.Count < 2)
                return;
            if (TestSettings.host && think < 5)
                return;
            if (TestSettings.floor >= 0 || TestSettings.seed != 0)
            {
                if (MultiplayerManager.IsHost)
                {
                    runsDone++;
                    think = -99;
                    MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.RunStart).Int(TestSettings.seed != 0 ? TestSettings.seed
                        : UnityEngine.Random.Range(1, 1 << 28)).Byte(TestSettings.curse).Byte(TestSettings.daily)
                        .Float(MultiplayerManager.Clock).Byte(Mathf.Max(0, TestSettings.realm)));
                    if (TestSettings.floor > 0 || TestSettings.boss > 0)
                    {
                        GameManager.Instance.StartCoroutine(Jump(Mathf.Max(0, TestSettings.floor)));
                    }
                }

                return;
            }

            var g = new Vector3(0, .6f, 13.4f);
            LookAt(g, deltaTime);
            Walk(g - PlayerMovement.Instance.Feet);
            if (DungeonRun.phase != RunPhase.Camp)
                runsDone++;
            if (think > 25)
            {
                TestSettings.Log("camp walk failed, starting directly");
                DungeonRun.Begin(false);
                think = 0;
            }
        }

        static System.Collections.IEnumerator Jump(int f)
        {
            while (DungeonRun.phase != RunPhase.Dungeon)
                yield return null;
            for (int i = 0; i < f * 3; i++)
            {
                var boon = (BoonKind)UnityEngine.Random.Range(0, (int)BoonKind.Count);
                if (RunInventory.Level(boon) < BoonType.All[(int)boon].maxLevel)
                    RunInventory.AddBoon(boon, 1);
            }

            for (int i = 0; i < 2; i++)
            {
                var weapon = Weapon.Roll(new SeededRandom(UnityEngine.Random.Range(1, 99999)),
                    new List<int> { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12 }, f, 1);
                weapon.level = f / 2;
                FightingMoves.Instance.weaponHands[i].Weapon = weapon;
            }

            MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.Floor).Short(f));
            if (TestSettings.boss > 0)
            {
                while (DungeonRun.phase == RunPhase.Dungeon)
                    yield return null;
                while (DungeonRun.phase != RunPhase.Dungeon || !World.ready)
                    yield return null;
                yield return new WaitForSeconds(1.2f);
                var room = World.rooms.Find(otherRoom => otherRoom.type == RoomType.Boss);
                if (room != null)
                {
                    var corridor = room.links[0];
                    var vector = (corridor.middle - room.center).Flat().normalized;
                    PlayerMovement.Instance.Teleport(room.center
                        + vector * ((Mathf.Abs(vector.x) > .5f ? room.HalfWidth : room.HalfHeight) - 2.2f), Helpers.YawOf(-vector));
                }
            }
        }

        static void AtEnd(float deltaTime)
        {
            think += deltaTime;
            if (think > 1.2f && think - deltaTime <= 1.2f || think > 3.6f && think - deltaTime <= 3.6f)
                TestSettings.Shot("results");
            if (think < 3.7f)
            {
                if (GameMenus.panel)
                    LookAt(GameMenus.panel.position, deltaTime);
                return;
            }

            foreach (var button in GameMenus.btns)
            {
                if (button.Shown && GameMenus.panel && button.transform.IsChildOf(GameMenus.panel))
                {
                    LookAt(button.transform.position, deltaTime);
                    if (think > 6)
                    {
                        think = 0;
                        button.Press(1);
                    }

                    return;
                }
            }
        }

    }
}
