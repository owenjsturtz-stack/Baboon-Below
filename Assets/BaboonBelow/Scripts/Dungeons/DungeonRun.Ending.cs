using System;
using System.Collections;
using UnityEngine;

namespace BB
{
    /// <summary>The way to the next floor, winning, losing and going home.</summary>
    public static partial class DungeonRun
    {
        // ---------- the hole to the next floor
        public static void MakeExit(Room room, Vector3 point)
        {
            exitR = room;
            exitP = point;
            exitT = new GameObject("way down").transform;
            exitT.SetParent(room.root, false);
            exitT.position = point;
            Helpers.NewObject("rim", exitT, AssetLoader.Mesh("pitrim"), AssetLoader.Char("Props"));
            if (room.plug && room.plug.activeSelf)
            {
                room.plug.SetActive(false);
                VisualEffects.Chunks("rock_c", AssetLoader.Char("Props"), point + Vector3.up * .1f, 14, 3, .8f);
                VisualEffects.Dust(point, 12, 1.2f, new Color(.5f, .45f, .4f, .5f));
                SoundPlayer.Play("slam", point, .8f, .8f);
            }

            var material = new Material(AssetLoader.EffectMaterial("fx_rune"));
            material.SetColor(ShaderIds.Color, World.biome.accent.WithAlpha(.9f));
            var created = Helpers.NewObject("rune", exitT, MeshShapes.Disc, material);
            created.transform.localPosition = Vector3.up * .05f;
            created.transform.localScale = new Vector3(2, 1, 2);
            var label = GameMenus.Text(exitT, FloorInWorld == 5 ? "GO DEEPER" : "DROP IN", 1.5f, new Color(.7f, .95f, 1));
            label.transform.localPosition = Vector3.up * 1.5f;
            label.name = "sign";
            Atmosphere.AddFlash(point + Vector3.up, World.biome.accent * 2, 6, .6f);
            SoundPlayer.Play("boon", point, .8f);
        }

        static void ExitTick(float deltaTime)
        {
            if (exitR == null || !exitT || leaving)
            {
                HUD.wait = "";
                return;
            }

            exitT.Find("rune").Rotate(0, 40 * deltaTime, 0);
            var find = exitT.Find("sign");
            var vector = (find.position - PlayerMovement.Instance.head).Flat();
            if (vector.sqrMagnitude > .01f)
                find.rotation = Quaternion.LookRotation(vector);
            if (World.currentRoom == exitR && Helpers.Chance(deltaTime * 14))
            {
                float angle = Helpers.RandomBetween(0, 6.28f);
                VisualEffects.Emit(VisualEffects.T.Glow, exitP + Helpers.OnCircle(angle, Helpers.RandomBetween(.3f, 1)) + Vector3.up * .05f,
                    Vector3.up * Helpers.RandomBetween(.5f, 1.3f), .10f, 1, World.biome.accent);
            }

            int inn = 0;
            int up = 0;
            foreach (var player in Player.All)
            {
                if (player.down)
                    continue;
                up++;
                if ((player.head - exitP).Flat().magnitude < 1.15f)
                    inn++;
            }

            bool meIn = (PlayerMovement.Instance.head - exitP).Flat().magnitude < 1.15f;
            HUD.wait = meIn && inn < up ? "Waiting for friends  " + inn + "/" + up : "";
            if (MultiplayerManager.IsHost && inn > 0 && inn == up)
            {
                standT += deltaTime;
                if (standT > .55f)
                {
                    leaving = true;
                    MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.Floor).Short(floor + 1));
                }
            }
            else
            {
                standT = 0;
            }
        }

        public static void ReadFloor(MessageBuffer message)
        {
            int f = message.Short();
            if (exitR != null && exitR.plugCol)
            {
                exitR.plugCol.enabled = false;
                VisualEffects.Burst(VisualEffects.T.Glow, exitP, 24, 3, .16f, .5f, World.biome.accent, default, 2);
            }

            if (exitT)
                exitT.Find("rune").gameObject.SetActive(false);
            RunInventory.floorsDone++;
            SoundPlayer.Play("jump", PlayerMovement.Instance.head, .8f, .7f);
            if (f % 6 == 0 && f > 0)
                SaveSystem.Data.bestLoop = Mathf.Max(SaveSystem.Data.bestLoop, f / 6 - (won ? 1 : 0));
            Load(f);
        }

        // ---------- the end
        static void WinRun()
        {
            bool first = !won;
            won = true;
            float t = MultiplayerManager.Clock - startAt;
            RunInventory.floorsDone++;
            SoundPlayer.Jingle("j_win");
            GameMenus.Toast("THE GOLDEN BANANA IS OURS!", "You beat the Mandrill King in " + Helpers.Time(t), 6, new Color(1, .86f, .3f));
            for (int i = 0; i < 6; i++)
                VisualEffects.Burst(VisualEffects.T.Glow, PlayerMovement.Instance.head + UnityEngine.Random.insideUnitSphere * 2
                    + Vector3.up, 14, 3, .2f, 1.4f, UnityEngine.Random.ColorHSV(0, 1, .7f, .9f, 1, 1), default, 2);
            if (first)
            {
                SaveSystem.Data.wins++;
                SaveSystem.Data.maxCurse = Mathf.Max(SaveSystem.Data.maxCurse, Mathf.Min(10, curse + 1));
                if (SaveSystem.Data.bestTime <= 0 || t < SaveSystem.Data.bestTime)
                    SaveSystem.Data.bestTime = t;
            }
            else
            {
                SaveSystem.Data.bestLoop = Mathf.Max(SaveSystem.Data.bestLoop, Loop);
            }

            SaveSystem.Write();
            Achievement.Check();
        }

        public static void ReadEnd(MessageBuffer message)
        {
            bool home = message.Bool();
            gaveUp = message.Bool();
            if (phase == RunPhase.End || phase == RunPhase.Camp)
                return;
            phase = RunPhase.End;
            if (!MultiplayerManager.Online)
                SaveSystem.Data.run.on = false;
            fight = null;
            endTime = MultiplayerManager.Clock - startAt;
            SoundPlayer.Fight(false);
            payout = Mathf.RoundToInt((RunInventory.floorsDone * 1.5f + (won ? 8 : 0)) * CurseRules.BananaFactor);
            SaveSystem.Data.golden += payout;
            SaveSystem.Data.playTime += endTime;
            if (daily)
            {
                var date = DateTime.Now;
                SaveSystem.Data.dailyDone = date.Year * 10000 + date.Month * 100 + date.Day;
            }

            SaveSystem.Write();
            Achievement.Check();
            if (!won)
            {
                SoundPlayer.Music("", false);
                SoundPlayer.Jingle("j_lose");
            }
            else
            {
                SoundPlayer.Jingle("j_win");
            }

            PlayerMovement.Instance.frozen = true;
            endAt = Time.unscaledTime;
            GameManager.Instance.StartCoroutine(ShowEnd());
        }

        static IEnumerator ShowEnd()
        {
            float now = Time.unscaledTime;
            while (Time.unscaledTime - now < (won || gaveUp ? .3f : 1.5f))
                yield return null;
            if (phase != RunPhase.End)
                yield break;
            GameMenus.ClearToasts();
            foreach (var thing in GameMenus.things)
            {
                if (thing.transform && (thing.Position - PlayerMovement.Instance.head).Flat().magnitude < 1.7f
                    && thing.transform.name != "golden banana" && !thing.transform.name.StartsWith("Room"))
                    thing.transform.gameObject.SetActive(false);
            }

            var parent = GameMenus.Open(won ? "YOU ARE THE NEW KING!" : gaveUp ? "BACK TO THE CASTLE" : "KNOCKED OUT", .86f, .60f, null,
                .66f);
            var color = new Color(1, .86f, .42f);
            string L(string first, string value) => "<color=#C9B99A>" + first + "</color>  " + value + "\n";
            var label = GameMenus.Label(parent, L("Floor reached", (floor + 1).ToString()) + L("Time", Helpers.Time(endTime))
                + L("Enemies beaten", RunInventory.kills.ToString()) + L("Damage dealt", Mathf.RoundToInt(stat.dealt).ToString())
                + L("Biggest hit", Mathf.RoundToInt(stat.biggest).ToString()) + L("Best combo", FightingMoves.Instance.bestCombo.ToString())
                + L("Parries", stat.parries.ToString()) + L("Experience", "+" + PlayerLevel.gained)
                + L("Ground slams", stat.slams.ToString()), .30f, new Vector2(-.21f, .21f), Color.white, .38f,
                TMPro.TextAlignmentOptions.TopLeft);
            label.rectTransform.pivot = new Vector2(.5f, 1);
            var created = World.Icon(parent, 3, new Color(1, .72f, .15f), .15f);
            created.transform.localPosition = new Vector3(.21f, .13f, -.01f);
            created.transform.localRotation = Quaternion.identity;
            GameMenus.Label(parent, "+" + payout + " golden bananas\n<size=70%><color=#C9B99A>and " + RunInventory.golden
                + " found on the way</color>\n<color=#FFD36B>You have " + SaveSystem.Data.golden + "</color>", .40f,
                new Vector2(.21f, -.03f), color, .40f);
            string tip = Tips[UnityEngine.Random.Range(0, Tips.Length)];
            GameMenus.Label(parent, "<color=#9FD7FF>Tip:</color> " + tip, .24f, new Vector2(0, -.165f), GameMenus.Cream, .78f);
            if (MultiplayerManager.IsHost)
                new PushButton(parent, new Vector3(0, -.24f, -.012f), .40f, .085f, "BACK TO THE CASTLE", GameMenus.Green,
                    () => MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.Camp)), .42f);
            else
                GameMenus.Label(parent, "Waiting for the host...", .32f, new Vector2(0, -.24f), Color.white);
        }

        /// <summary>One of the tips for the loading sign.</summary>
        public static string RandomTip => "<color=#9FD7FF>Tip:</color> " + Tips[UnityEngine.Random.Range(0, Tips.Length)];

        public static void ToCamp()
        {
            if (loading != null)
                GameManager.Instance.StopCoroutine(loading);
            loading = GameManager.Instance.StartCoroutine(GoCamp());
        }

        static IEnumerator GoCamp()
        {
            phase = RunPhase.Loading;
            GameMenus.Close();
            HUD.Black(true);
            PlayerMovement.Instance.frozen = true;
            float now = Time.unscaledTime;
            while (!HUD.IsBlack && Time.unscaledTime - now < 1)
                yield return null;
            LoadingScreen.Show("THE CASTLE", RandomTip, new Color(1, .86f, .42f));
            Wipe();
            World.ClearAll();
            yield return CastleHub.Build();
            Enter();
            loading = null;
            GameManager.Replay();
            yield return null;
            LoadingScreen.Hide();
            HUD.Black(false);
        }

    }
}
