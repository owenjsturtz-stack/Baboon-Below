using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>The boards in the castle: upgrades, friends, looks and records.</summary>
    public static partial class CastleHub
    {
        // ---------- permanent upgrades
        static void Upgrades()
        {
            var board = GameMenus.Board(root, new Vector3(7.9f, .84f, .2f), 270, 1.34f, .92f, "UPGRADES THAT STAY FOREVER", 8);
            for (int i = 0; i < (int)UpgradeKind.Count; i++)
            {
                int k = i;
                var upgradeType = UpgradeType.All[i];
                float y = .275f - i * .086f;
                var model = World.Icon(board, upgradeType.icon, new Color(1, .8f, .4f), .07f);
                model.transform.localPosition = new Vector3(-.60f, y, -.006f);
                model.transform.localRotation = Quaternion.identity;
                var label = GameMenus.Label(board, "<color=#FFD36B>" + upgradeType.name + "</color>   <size=82%>" + upgradeType.what, .365f,
                    new Vector2(-.545f, y), GameMenus.Cream, 0, TextAlignmentOptions.Left);
                label.rectTransform.pivot = new Vector2(0, .5f);
                var lv = GameMenus.Label(board, "", .36f, new Vector2(.350f, y), new Color(.7f, 1, .6f));
                var button = BigButton(board, new Vector2(.535f, y), .22f, .072f, "", GameMenus.Green, () =>
                {
                    int level = SaveSystem.Data.up[k];
                    int price = upgradeType.Price(level);
                    if (level >= upgradeType.maxLevel || SaveSystem.Data.golden < price)
                        return;
                    SaveSystem.Data.golden -= price;
                    SaveSystem.Data.up[k]++;
                    SaveSystem.Dirty();
                    SoundPlayer.PlayUi("upgrade");
                    VisualEffects.Burst(VisualEffects.T.Glow, board.position, 20, 1.6f, .1f, .6f, new Color(1, .8f, .3f));
                    var localPlayer = Player.LocalPlayer;
                    localPlayer.maxHp = RunInventory.MaxHp;
                    localPlayer.health = localPlayer.maxHp;
                }, .30f);
                button.isAllowed = () => SaveSystem.Data.up[k] < upgradeType.maxLevel
                    && SaveSystem.Data.golden >= upgradeType.Price(SaveSystem.Data.up[k]);
                button.text = () =>
                {
                    lv.text = SaveSystem.Data.up[k] + "/" + upgradeType.maxLevel;
                    return SaveSystem.Data.up[k] >= upgradeType.maxLevel ? "MAX" : upgradeType.Price(SaveSystem.Data.up[k]) + " golden";
                };
            }

            var g = GameMenus.Label(board, "", .36f, new Vector2(0, -.415f), new Color(1, .75f, .25f));
            GameMenus.Add(new Interactable { transform = board, radius = .01f, tick = deltaTime =>
            {
                string question = "You have " + SaveSystem.Data.golden + " golden bananas";
                if (g.text != question)
                    g.text = question;
            } });
        }

        // ---------- playing together
        /// <summary>In front of the friends board. PLAY WITH FRIENDS in the main menu leads here.</summary>
        public static readonly Vector3 FriendsPlace = new Vector3(-6.55f, 0, -4.50f);
        public const float FriendsYaw = 302;

        static void Friends()
        {
            friends = GameMenus.Board(root, new Vector3(-7.45f, .84f, -2.55f), 150, 1.30f, .84f, "FRIENDS", 8);
            FriendsBoard.model = NpcBaboon.Add(root, new Vector3(-6.45f, 0, -1.85f), 168, 0, 0, "Friend");
            FriendsBoard.model.Show(false);
        }

        static void FriendsTick()
        {
            if (!friends || Time.unscaledTime < friendAt && friendKey != "?")
                return;
            friendAt = Time.unscaledTime + .1f;
            string key = FriendsBoard.ContentKey();
            if (key == friendKey)
                return;
            friendKey = key;
            FriendsBoard.Draw(friends);
            FriendsBoard.model?.Show(FriendsBoard.Viewing);
        }

        // ---------- fur and hats
        static void Style()
        {
            var place = new Vector3(9.4f, .06f, -4.6f);
            var board = GameMenus.Board(root, new Vector3(7.6f, .80f, -3.1f), 236, 1.16f, .74f, "LOOK GOOD", 8);
            model = NpcBaboon.Add(root, place, 270, SaveSystem.Data.fur, SaveSystem.Data.hat, "You").Set(SaveSystem.Data.fur,
                SaveSystem.Data.hat, SaveSystem.Data.worn);
            GameMenus.Label(board, "FUR", .34f, new Vector2(-.50f, .208f), GameMenus.Cream);
            for (int i = 0; i < Cosmetics.Furs.Length; i++)
            {
                int k = i;
                var tint = i == 0 ? Helpers.ColorFromHex("7C7A45") : Cosmetics.Furs[i].color;
                BigButton(board, new Vector2(-.485f + i % 5 * .205f + .04f, .135f - i / 5 * .092f), .19f, .080f, Cosmetics.Furs[i].name,
                    tint * .82f, () =>
                {
                    SaveSystem.Data.fur = k;
                    Dress();
                }, .24f);
            }

            var mine = BigButton(board, new Vector2(.375f, .224f), .34f, .062f, "", GameMenus.Grey,
                () => Moderators.Badge(!SaveSystem.Data.badge), .22f);
            mine.text = () =>
            {
                mine.Color_(SaveSystem.Data.badge ? GameMenus.Green : GameMenus.Grey);
                return SaveSystem.Data.badge ? "MY BADGE  ON" : "MY BADGE  OFF";
            };
            mine.transform.gameObject.SetActive(false);
            GameMenus.Add(new Interactable { transform = board, radius = .01f, tick = deltaTime =>
            {
                bool can = GameOwner.IsThisDevice || Moderators.Mine >= 0;
                if (mine.transform.gameObject.activeSelf != can)
                    mine.transform.gameObject.SetActive(can);
                if (model != null)
                    ChestBadge.Mirror(model.Body);
            } });
            GameMenus.Label(board, "HATS", .34f, new Vector2(-.49f, -.045f), GameMenus.Cream);
            for (int i = 0; i < Cosmetics.Hats.Length; i++)
            {
                int k = i;
                var h = Cosmetics.Hats[i];
                var button = BigButton(board, new Vector2(-.40f + i % 4 * .267f, -.125f - i / 4 * .10f), .252f, .088f, "", GameMenus.Grey,
                    () =>
                {
                    if (!SaveSystem.Data.hats.Contains(k))
                    {
                        if (SaveSystem.Data.golden < h.price)
                        {
                            SoundPlayer.PlayUi("deny");
                            return;
                        }

                        SaveSystem.Data.golden -= h.price;
                        SaveSystem.Data.hats.Add(k);
                        SoundPlayer.PlayUi("buy");
                    }

                    SaveSystem.Data.hat = k;
                    Dress();
                }, .24f);
                button.isAllowed = () => SaveSystem.Data.hats.Contains(k) || SaveSystem.Data.golden >= h.price;
                button.text = () =>
                {
                    button.Color_(SaveSystem.Data.hat == k ? GameMenus.Gold : SaveSystem.Data.hats.Contains(k) ? GameMenus.Green
                        : GameMenus.Grey);
                    return h.name + (SaveSystem.Data.hats.Contains(k) ? "" : "\n<size=80%>" + h.price + " golden");
                };
            }
        }

        static void Dress()
        {
            SaveSystem.Dirty();
            model?.Set(SaveSystem.Data.fur, SaveSystem.Data.hat, SaveSystem.Data.worn);
            var localPlayer = Player.LocalPlayer;
            localPlayer.SetInfo(SaveSystem.Data.name, SaveSystem.Data.fur, SaveSystem.Data.hat);
            localPlayer.SendInfo();
            SoundPlayer.PlayUi("ooh", .5f);
        }

        // ---------- records and goals
        static void Records()
        {
            var board = GameMenus.Board(root, new Vector3(-3.35f, .98f, -8.5f), 24, 1.86f, 1.12f, "FEATS", 8);
            var settings = SaveSystem.Data;
            int page = 0;
            int last = (Achievement.All.Length - 1) / 24;
            int shown = -1;
            var labels = new TextMeshPro[2];
            for (int k = 0; k < 2; k++)
            {
                var label = GameMenus.Label(board, "", .425f, new Vector2(k == 0 ? -.455f : .465f, .425f), GameMenus.Cream, .90f,
                    TextAlignmentOptions.TopLeft);
                label.rectTransform.pivot = new Vector2(.5f, 1);
                label.lineSpacing = 36;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                labels[k] = label;
            }

            string A(int from, int targetId)
            {
                string question = "";
                for (int i = from; i < targetId && i < Achievement.All.Length; i++)
                {
                    var achievement = Achievement.All[i];
                    bool contains = settings.feats.Contains(i);
                    question += (contains ? "<color=#8BE36B>" : "<color=#DCCFB6>") + achievement.name + "</color>  <size=78%>"
                        + achievement.what + (contains ? "" : "  <color=#FFC23A>+" + achievement.reward + "</color>") + "</size>\n";
                }

                return question;
            }

            var bigButton = BigButton(board, new Vector2(-.20f, -.455f), .14f, .085f, "<", GameMenus.Wood, () => page--, .42f);
            bigButton.isAllowed = () => page > 0;
            var pushButton = BigButton(board, new Vector2(.20f, -.455f), .14f, .085f, ">", GameMenus.Wood, () => page++, .42f);
            pushButton.isAllowed = () => page < last;
            var pg = GameMenus.Label(board, "", .30f, new Vector2(0, -.455f), GameMenus.Cream);
            var done = GameMenus.Label(board, "", .32f, new Vector2(-.60f, -.455f), new Color(.7f, 1, .6f));
            GameMenus.Add(new Interactable { transform = board, radius = .01f, tick = deltaTime =>
            {
                int key = page * 1000 + settings.feats.Count;
                if (key == shown)
                    return;
                shown = key;
                for (int k = 0; k < 2; k++)
                    labels[k].text = A(page * 24 + k * 12, page * 24 + k * 12 + 12);
                pg.text = page + 1 + " / " + (last + 1);
                done.text = settings.feats.Count + " of " + Achievement.All.Length + " done";
            } });
        }

    }
}
