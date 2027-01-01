using System;
using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>The training corner that teaches a new player.</summary>
    public static partial class CastleHub
    {
        static string Step(int i) => ControllerInput.mode == ControllerInput.Mode.Desktop ? stepPc[i] : step[i];
        static void Learn()
        {
            var board = GameMenus.Board(root, new Vector3(2.45f, .80f, -2.2f), 218, 1.12f, .66f, "BABOON SCHOOL", 8);
            howToText = GameMenus.Label(board, "", .39f, new Vector2(0, -.045f), GameMenus.Cream, 1.04f, TextAlignmentOptions.Left);
            howToText.lineSpacing = 16;
            for (int i = 0; i < 5; i++)
                did[i] = SaveSystem.Data.tutorial;
            var heading = GameMenus.Text(root, "DAMAGE", .9f, new Color(1, .8f, .4f));
            heading.transform.localPosition = DummyAt + Vector3.up * 1.95f;
            heading.transform.localRotation = Quaternion.Euler(0, 34, 0);
            dpsText = heading;
        }

        static string swingWord = "";
        static float swingWordUntil;

        /// <summary>The dummy was hit: the sign above it says how good the swing was.</summary>
        public static void ShowSwing(float speed)
        {
            swingWord = SwingPower.Word(speed);
            swingWordUntil = Time.time + 1.3f;
        }

        static void Teach(float deltaTime)
        {
            var movement = PlayerMovement.Instance;
            var vector = (movement.head - lastP).Flat();
            lastP = movement.head;
            if (vector.magnitude < 1 && movement.anchored)
                moved += vector.magnitude;
            if (moved > 5)
                did[0] = true;
            if (!movement.grounded && movement.airTime > .30f || movement.hands[0].climb || movement.hands[1].climb)
                did[1] = true;
            if (dummy != null && DungeonRun.stat.dealt > 0)
                did[2] = true;
            if (DungeonRun.stat.slams > 0)
                did[3] = true;
            if (DungeonRun.stat.specials > 0)
                did[4] = true;
            int count = 0;
            string line = "";
            for (int i = 0; i < 5; i++)
            {
                if (did[i])
                    count++;
                line += (did[i] ? "<color=#8BE36B>DONE</color>  <color=#CFC2AA>"
                    : "<color=#FFD36B>" + (i + 1) + ".</color>  <color=#FFF0CC>") + Step(i) + "</color>\n";
            }

            if (SaveSystem.Data.tutorial)
                line = GameMenus.Help;
            if (howToText && howToText.text != line)
            {
                howToText.text = line;
                howToText.fontSize = SaveSystem.Data.tutorial ? .262f : .39f;
            }

            if (count == 5 && !SaveSystem.Data.tutorial)
            {
                SaveSystem.Data.tutorial = true;
                SaveSystem.Data.golden += 3;
                SaveSystem.Dirty();
                SoundPlayer.Jingle("j_clear");
                GameMenus.Toast("SCHOOL'S OUT!", "+3 golden bananas. The temple is waiting", 4, new Color(1, .85f, .3f));
            }

            dpsT += deltaTime;
            if (DungeonRun.stat.dealt > damagePerSecond)
            {
                damagePerSecond = DungeonRun.stat.dealt;
                if (dpsT > 3)
                {
                    beganAt = Time.time;
                    dpsShown = damagePerSecond;
                }

                dpsT = 0;
            }

            if (dpsText)
            {
                string question = dpsT < 4 && damagePerSecond > dpsShown
                    ? Mathf.RoundToInt((damagePerSecond - dpsShown) / Mathf.Max(1, Time.time - beganAt)) + " per second" : "PRACTICE";
                if (Time.time < swingWordUntil)
                    question = swingWord;
                if (dpsText.text != question)
                    dpsText.text = question;
            }

            if (DungeonRun.stat.dealt < damagePerSecond)
            {
                damagePerSecond = dpsShown = DungeonRun.stat.dealt;
            }
        }

        static void Tower()
        {
            int today = DateTime.Now.Year * 1000 + DateTime.Now.DayOfYear;
            var place = new Vector3(-10.75f, 3.95f, -8.75f);
            if (SaveSystem.Data.climbDay == today)
                return;
            prize = Helpers.NewObject("prize", root, AssetLoader.Mesh("i_golden"), AssetLoader.Char("Items")).transform;
            prize.localScale = Vector3.one * 2;
            prize.position = place;
            GameMenus.Add(new Interactable { transform = prize, radius = .35f, touch = true, color = new Color(1, .8f, .3f),
                title = () => "Golden Banana", info = () => "One every day for the best climber", onUse = height =>
            {
                if (SaveSystem.Data.climbDay == today)
                    return;
                SaveSystem.Data.climbDay = today;
                SaveSystem.Data.golden += 2;
                SaveSystem.Dirty();
                SoundPlayer.PlayUi("golden");
                SoundPlayer.Jingle("j_clear");
                GameMenus.Toast("TOP OF THE TOWER!", "+2 golden bananas. Come back tomorrow", 3.5f, new Color(1, .85f, .3f));
                VisualEffects.Burst(VisualEffects.T.Star, prize.position, 20, 2, .3f, .8f, new Color(1, .85f, .3f));
                prize.gameObject.SetActive(false);
            }, tick = deltaTime =>
            {
                prize.rotation = Quaternion.Euler(15, Time.time * 60, 0);
                if (Helpers.Chance(deltaTime * 5))
                    VisualEffects.Emit(VisualEffects.T.Star, prize.position + UnityEngine.Random.insideUnitSphere * .3f, Vector3.up * .3f,
                        .15f, .6f, new Color(1, .85f, .3f));
            } });
        }

    }
}
