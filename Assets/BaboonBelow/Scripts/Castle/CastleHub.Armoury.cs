using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>The armoury in the castle, and the baboons that live there.</summary>
    public static partial class CastleHub
    {
        static void Armoury()
        {
            var board = GameMenus.Board(root, new Vector3(7.9f, .84f, 9.6f), 265, 1.62f, .98f, "ARMOURY", 8);
            var settings = SaveSystem.Data;
            slot = 0;
            page = 0;
            pick = 0;
            var mine = new List<int>();
            void Fill()
            {
                mine.Clear();
                foreach (int v in settings.gear)
                {
                    if (ArmorPiece.FromNumber(v).Type.slot == slot)
                        mine.Add(v);
                }

                mine.Sort((x, row) => ArmorPiece.FromNumber(row).Score.CompareTo(ArmorPiece.FromNumber(x).Score));
                page = Mathf.Clamp(page, 0, Mathf.Max(0, (mine.Count - 1) / PerPage));
                if (pick != 0 && pick != settings.worn[slot] && !mine.Contains(pick))
                    pick = 0;
                if (pick == 0)
                    pick = settings.worn[slot] != 0 ? settings.worn[slot] : mine.Count > 0 ? mine[0] : 0;
            }

            Fill();
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                var bigButton = BigButton(board, new Vector2(-.585f + i * .39f, .335f), .375f, .115f, "", GameMenus.Grey, () =>
                {
                    slot = k;
                    page = 0;
                    pick = 0;
                    Fill();
                }, .27f);
                bigButton.text = () =>
                {
                    bigButton.Color_(slot == k ? GameMenus.Gold : GameMenus.Blue);
                    int value = settings.worn[k];
                    return "<size=80%>" + ArmorType.SlotName[k] + "</size>\n"
                        + (value == 0 ? "empty" : ArmorPiece.FromNumber(value).Type.name);
                };
            }

            var rows = new List<PushButton>();
            for (int i = 0; i < PerPage; i++)
            {
                int k = i;
                var button = BigButton(board, new Vector2(-.46f, .215f - i * .083f), .62f, .076f, "", GameMenus.Grey, () =>
                {
                    int count = page * PerPage + k;
                    if (count < mine.Count)
                        pick = mine[count];
                }, .27f);
                rows.Add(button);
            }

            var none = GameMenus.Label(board, "", .36f, new Vector2(-.46f, .04f), GameMenus.Cream, .58f);
            var inf = GameMenus.Label(board, "", .35f, new Vector2(.36f, .245f), Color.white, .78f, TextAlignmentOptions.Top);
            inf.rectTransform.pivot = new Vector2(.5f, 1);
            inf.lineSpacing = 4;
            var pushButton = BigButton(board, new Vector2(-.66f, -.315f), .20f, .078f, "<", GameMenus.Wood, () =>
            {
                page--;
                Fill();
            }, .4f);
            pushButton.isAllowed = () => page > 0;
            var a1 = BigButton(board, new Vector2(-.26f, -.315f), .20f, .078f, ">", GameMenus.Wood, () =>
            {
                page++;
                Fill();
            }, .4f);
            a1.isAllowed = () => (page + 1) * PerPage < mine.Count;
            var pg = GameMenus.Label(board, "", .25f, new Vector2(-.46f, -.315f), GameMenus.Cream);
            var wear = BigButton(board, new Vector2(.17f, -.315f), .36f, .10f, "", GameMenus.Green, () =>
            {
                if (pick == 0)
                    return;
                if (settings.worn[slot] == pick)
                {
                    PlayerArmor.TakeOff(slot);
                    SoundPlayer.PlayUi("grab");
                }
                else
                {
                    PlayerArmor.PutOn(pick);
                    SoundPlayer.Play("armor", board.position, 1);
                    HUD.Pulse(ArmorPiece.FromNumber(pick).Tint, .4f);
                }

                Dress();
                Fill();
                Achievement.Check();
            }, .32f);
            wear.isAllowed = () => pick != 0;
            wear.text = () => pick != 0 && settings.worn[slot] == pick ? "TAKE OFF" : "WEAR IT";
            bool sure = false;
            int surefor = 0;
            var scrap = BigButton(board, new Vector2(.56f, -.315f), .36f, .10f, "", GameMenus.Red, () =>
            {
                if (pick == 0 || settings.worn[slot] == pick)
                    return;
                if (!sure || surefor != pick)
                {
                    sure = true;
                    surefor = pick;
                    return;
                }

                sure = false;
                PlayerArmor.Scrap(pick);
                pick = 0;
                Fill();
            }, .28f);
            scrap.isAllowed = () => pick != 0 && settings.worn[slot] != pick;
            scrap.text = () => pick == 0 || settings.worn[slot] == pick ? "MELT DOWN" : sure && surefor == pick ? "REALLY?"
                : "MELT FOR " + ArmorPiece.FromNumber(pick).Scrap + " GOLDEN";
            var tot = GameMenus.Label(board, "", .30f, new Vector2(0, -.425f), new Color(.75f, 1, .65f), 1.55f);
            int seen = -1;
            GameMenus.Add(new Interactable { transform = board, radius = .01f, tick = deltaTime =>
            {
                if (seen != settings.gear.Count)
                {
                    seen = settings.gear.Count;
                    Fill();
                }

                for (int i = 0; i < rows.Count; i++)
                {
                    int count = page * PerPage + i;
                    bool on = count < mine.Count;
                    if (rows[i].transform.gameObject.activeSelf != on)
                        rows[i].transform.gameObject.SetActive(on);
                    if (!on)
                        continue;
                    var piece = ArmorPiece.FromNumber(mine[count]);
                    string t = piece.Type.name + "  <size=80%>" + Weapon.RarName[piece.rarity];
                    if (rows[i].label.text != t)
                        rows[i].label.text = t;
                    rows[i].Color_((pick == mine[count] ? Color.Lerp(piece.Tint, Color.white, .1f) : piece.Tint * .62f).WithAlpha(1));
                }

                string e = mine.Count > 0 ? "" : "No spare " + ArmorType.SlotName[slot].ToLower()
                    + " yet.\nChests, elites and bosses drop armor.";
                if (none.text != e)
                    none.text = e;
                string part = mine.Count > PerPage ? page + 1 + " / " + ((mine.Count - 1) / PerPage + 1) : "";
                if (pg.text != part)
                    pg.text = part;
                string question = "";
                if (pick != 0)
                {
                    var piece = ArmorPiece.FromNumber(pick);
                    question = "<size=130%>" + ColorCode(piece.Tint) + piece.Type.name + "</color></size>\n" + piece.Head
                        + (settings.worn[slot] == pick ? "  <color=#8BE36B>you are wearing this</color>" : "") + "\n" + piece.Lines;
                }

                if (inf.text != question)
                    inf.text = question;
                string word = "Protection " + Mathf.RoundToInt(PlayerArmor.Stat(ArmorStat.Armor)) + "%   Health +"
                    + Mathf.RoundToInt(PlayerArmor.Stat(ArmorStat.Health)) + "   Hits +"
                    + Mathf.RoundToInt(PlayerArmor.Stat(ArmorStat.Melee)) + "%   Specials +"
                    + Mathf.RoundToInt(PlayerArmor.Stat(ArmorStat.Power)) + "%   Bananas +"
                    + Mathf.RoundToInt(PlayerArmor.Stat(ArmorStat.Banana)) + "%";
                if (tot.text != word)
                    tot.text = word;
            } });
        }

        static void Folk()
        {
            foreach (var f in folk)
            {
                var w = new int[4];
                for (int k = 0; k < 3; k++)
                {
                    if (f.set >= 0 && (f.parts & 1 << k) != 0)
                        w[k] = new ArmorPiece { id = f.set * 3 + k, rarity = 3 }.Pack;
                }

                var npc = NpcBaboon.Add(root, f.at, f.yaw, f.fur, f.hat, f.name).Set(f.fur, f.hat, w);
                npc.lines = f.say;
            }
        }

        static void Title()
        {
            var label = GameMenus.Text(root, "BABOON BELOW", 4.6f, new Color(1, .82f, .35f));
            label.transform.localPosition = new Vector3(0, 5.72f, 12.6f);
            var s2 = GameMenus.Text(root, "Win back the Golden Banana", 1.7f, new Color(1, .95f, .85f));
            s2.transform.localPosition = new Vector3(0, 5.22f, 12.6f);
        }

        static void Sounds()
        {
            foreach (float s in new[] { -3.3f, 3.3f })
                SoundPlayer.Loop(root, "l_fire", new Vector3(s, 1, 5), .55f, 7);
            SoundPlayer.Loop(root, "l_fire", new Vector3(11.1f, .8f, 2.75f), .7f, 7);
            SoundPlayer.Loop(root, "l_fire", new Vector3(-11.4f, .8f, -4.6f), .6f, 6);
            for (int i = 0; i < 3; i++)
            {
                if (Open_(i))
                    SoundPlayer.Loop(root, "l_portal", World.PortalAt(i) + Vector3.up * 2, .5f, 7);
            }

            SoundPlayer.Loop(root, "l_portal", new Vector3(0, 1.6f, 13.2f), .5f, 8);
        }

        static void LobbyTick(float deltaTime)
        {
            Displays();
            PortalTick(deltaTime);
            if (kingBanana)
            {
                kingBanana.localRotation = Quaternion.Euler(12, Time.time * 40, 0);
                kingBanana.localPosition = new Vector3(0, 1.0f + Mathf.Sin(Time.time * 1.6f) * .04f, -6.6f);
                if (Helpers.Chance(deltaTime * 6))
                    VisualEffects.Emit(VisualEffects.T.Star, kingBanana.position + UnityEngine.Random.insideUnitSphere * .35f,
                        Vector3.up * .2f, .10f, .8f, new Color(1, .85f, .35f));
            }

            // dust dancing in the light that falls through the windows
            if (World.beams.Count > 0 && Helpers.Chance(deltaTime * 12))
            {
                var(start, center) = World.beams[UnityEngine.Random.Range(0, World.beams.Count)];
                var point = Vector3.Lerp(start, center, Helpers.RandomBetween(.25f, .95f)) + UnityEngine.Random.insideUnitSphere * .7f;
                if ((point - PlayerMovement.Instance.head).sqrMagnitude < 90)
                    VisualEffects.Emit(VisualEffects.T.Glow, point,
                        new Vector3(Helpers.RandomBetween(-.06f, .06f), Helpers.RandomBetween(-.08f, .04f),
                        Helpers.RandomBetween(-.06f, .06f)), Helpers.RandomBetween(.012f, .03f), 3.5f, new Color(1, .88f, .62f, .8f));
            }
        }
    }
}
