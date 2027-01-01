using UnityEngine;

namespace BB
{
    /// <summary>The orb rush: collect every orb before the time is over.</summary>
    public static partial class SpecialRooms
    {
        // ---------- orb rush
        static void MakeRush(Room otherRoom, SeededRandom random, Vector3 forward)
        {
            var rush = new OrbRush { room = otherRoom, limit = Mathf.Max(20, 30 - DungeonRun.floor * .8f) };
            int count = 9 + Mathf.Min(4, DungeonRun.floor);
            for (int i = 0; i < count; i++)
            {
                Vector3 best = otherRoom.center;
                float bestDistance = -1;
                for (int k = 0; k < 8; k++)
                {
                    int intBelow = random.IntBelow(otherRoom.width);
                    int z = random.IntBelow(otherRoom.height);
                    char ch = otherRoom.map[intBelow, z];
                    if ("#L~WHYCX".IndexOf(ch) >= 0)
                        continue;
                    var point = otherRoom.TilePos(intBelow, z) + Vector3.up * (ch == 'B' ? 1.75f : ch == 'o' ? 2.6f
                        : random.FloatBetween(.45f, 1.7f));
                    float distance = 99;
                    foreach (var orb in rush.orbs)
                        distance = Mathf.Min(distance, (orb.position - point).magnitude);
                    if (distance > bestDistance)
                    {
                        bestDistance = distance;
                        best = point;
                    }
                }

                var material = new Material(AssetLoader.EffectMaterial("fx_glow"));
                material.SetColor(ShaderIds.Color, new Color(1, .65f, .2f, 1));
                var target = Helpers.NewObject("orb", otherRoom.root, MeshShapes.Sphere,
                    AssetLoader.Flat(new Color(1, .7f, .25f), 1.4f)).transform;
                target.position = best;
                target.localScale = Vector3.one * .13f;
                target.gameObject.SetActive(false);
                rush.orbs.Add(new Orb { transform = target, position = best });
            }

            var board = new GameObject("rush").transform;
            board.SetParent(otherRoom.root, false);
            board.position = World.Free(otherRoom,
                otherRoom.center + forward * Mathf.Max(0, (Mathf.Abs(forward.x) > .5f ? otherRoom.HalfWidth : otherRoom.HalfHeight) - 3))
                + Vector3.up * .66f;
            board.rotation = Quaternion.LookRotation(-forward);
            GameMenus.Sign(board, .72f, .44f, .08f);
            rush.text = GameMenus.Text(board, "ORB RUSH", .8f, new Color(1, .75f, .35f));
            rush.text.transform.localPosition = Vector3.up * .22f;
            rush.button = new PushButton(board, Vector3.zero, .52f, .15f, "", GameMenus.Gold,
                () => MultiplayerManager
                .SendToAll(MultiplayerManager.Begin(GameEvent.Orbs).Byte(otherRoom.id).Byte(255).Float(MultiplayerManager.Clock)), .36f);
            rush.button.isAllowed = () => !rush.running && !rush.won && rush.tries < 3;
            rush.button.text = () => rush.won ? "WELL DONE!" : rush.running ? "GO GO GO!" : rush.tries >= 3 ? "OUT OF TRIES"
                : "START  (" + (3 - rush.tries) + " left)";
            rushes.Add(rush);
        }

        public static void ReadOrbs(MessageBuffer message)
        {
            int id = message.Byte();
            int i = message.Byte();
            var rush = rushes.Find(orbRush => orbRush.room.id == id);
            if (rush == null)
                return;
            if (i == 255)
            {
                rush.start = message.Float();
                rush.running = true;
                rush.tries++;
                foreach (var orb in rush.orbs)
                {
                    orb.collected = false;
                    orb.transform.gameObject.SetActive(true);
                }

                SoundPlayer.Play("charge", rush.room.center, .8f);
                SoundPlayer.Fight(true);
                GameMenus.Toast("GRAB " + rush.orbs.Count + " ORBS!", Mathf.RoundToInt(rush.limit) + " seconds", 1.6f,
                    new Color(1, .75f, .3f));
                return;
            }

            if (i >= rush.orbs.Count || rush.orbs[i].collected || !rush.running)
                return;
            var q = rush.orbs[i];
            q.collected = true;
            q.transform.gameObject.SetActive(false);
            int left = 0;
            foreach (var orb in rush.orbs)
            {
                if (!orb.collected)
                    left++;
            }

            SoundPlayer.Play("tick", q.position, 1, 1.9f - .9f * left / rush.orbs.Count, 0);
            VisualEffects.Burst(VisualEffects.T.Glow, q.position, 14, 2, .12f, .5f, new Color(1, .7f, .3f));
            if (left > 0)
                return;
            rush.running = false;
            rush.won = true;
            SoundPlayer.Fight(false);
            SoundPlayer.Jingle("j_clear");
            GameMenus.Toast("ORB MASTER!", "", 2.2f, new Color(1, .85f, .3f));
            var place = World.Free(rush.room, rush.room.center);
            Loot.Golden(place + Vector3.up * .8f, rush.tries == 1 ? 3 : 2);
            Loot.Bananas(place + Vector3.up * .8f, 18 + 3 * DungeonRun.floor);
        }

        public static void Tick(float deltaTime)
        {
            TickNew(deltaTime);
            foreach (var rush in rushes)
            {
                if (!rush.running)
                {
                    if (rush.text && rush.text.text != "ORB RUSH")
                        rush.text.text = "ORB RUSH";
                    continue;
                }

                float left = rush.limit - (MultiplayerManager.Clock - rush.start);
                rush.text.text = Mathf.CeilToInt(Mathf.Max(0, left)).ToString();
                HUD.wait = Mathf.CeilToInt(Mathf.Max(0, left)) + " s";
                for (int i = 0; i < rush.orbs.Count; i++)
                {
                    var orb = rush.orbs[i];
                    if (orb.collected)
                        continue;
                    orb.transform.position = orb.position + Vector3.up * Mathf.Sin(Time.time * 3 + i) * .05f;
                    if (Helpers.Chance(deltaTime * 5))
                        VisualEffects.Emit(VisualEffects.T.Glow, orb.position, UnityEngine.Random.insideUnitSphere * .3f, .22f, .5f,
                            new Color(1, .6f, .2f));
                    if (Player.LocalPlayer.down)
                        continue;
                    bool hit = (PlayerMovement.Instance.Chest - orb.position).magnitude < .42f;
                    foreach (var hand in PlayerMovement.Instance.hands)
                    {
                        if ((hand.position - orb.position).magnitude < .30f)
                            hit = true;
                    }

                    if (hit)
                    {
                        MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.Orbs).Byte(rush.room.id).Byte(i));
                        break;
                    }
                }

                if (left <= 0 && MultiplayerManager.IsHost && rush.running)
                {
                    rush.running = false;
                    MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.Chest).Byte(rush.room.id));
                }
            }
        }

        public static void ReadRushFail(MessageBuffer message)
        {
            int id = message.Byte();
            var rush = rushes.Find(orbRush => orbRush.room.id == id);
            if (rush == null || rush.won)
                return;
            rush.running = false;
            SoundPlayer.Fight(false);
            HUD.wait = "";
            foreach (var orb in rush.orbs)
                orb.transform.gameObject.SetActive(false);
            SoundPlayer.PlayUi("deny");
            GameMenus.Toast("TOO SLOW!", rush.tries < 3 ? "Try again" : "Better luck next time", 1.8f, new Color(1, .5f, .4f));
            if (rush.tries >= 3)
                Loot.Bananas(World.Free(rush.room, rush.room.center) + Vector3.up * .8f, 8);
        }
    }
}
