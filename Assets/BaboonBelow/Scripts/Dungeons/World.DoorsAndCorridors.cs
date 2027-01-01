using UnityEngine;

namespace BB
{
    /// <summary>Doors, corridors and what you can see through them.</summary>
    public static partial class World
    {
        static void DigPit(Room room, Vector3 point, int x, int z)
        {
            bool P(int a, int b) => a >= 0 && b >= 0 && a < room.width && b < room.height && Deep(room.map[a, b]);
            float bot = lava ? -1.2f : -4;
            void Side(Vector3 offset)
            {
                var side = Vector3.Cross(Vector3.up, offset);
                var start = point + offset - side;
                var end = point + offset + side;
                int count = wallMesh.vertices.Count;
                for (int j = 0; j <= 2; j++)
                {
                    for (int i = 0; i <= 2; i++)
                    {
                        float y = j == 0 ? 0 : j == 1 ? bot * .35f : bot;
                        var vector = Vector3.Lerp(start, end, i / 2f);
                        vector.y = y;
                        wallMesh.AddVertex(vector, -offset, side, new Vector2((side.x != 0 ? vector.x : vector.z) / 2.6f, y / 2.6f),
                            y == 0 ? .5f : 0, lava ? 1 : j == 0 ? .75f : j == 1 ? .3f : 0);
                    }
                }

                for (int j = 0; j < 2; j++)
                {
                    for (int i = 0; i < 2; i++)
                    {
                        int k = count + j * 3 + i;
                        wallMesh.Quad(k, k + 1, k + 4, k + 3);
                        wallMesh.Quad(k, k + 3, k + 4, k + 1);
                    }
                }

                Helpers.NewBoxCollider(room.root, point - room.center + offset * 1.02f + Vector3.up * (bot - 1) * .5f,
                    new Vector3(Mathf.Abs(offset.x) > .5f ? .04f : 2, -bot - .9f, Mathf.Abs(offset.z) > .5f ? .04f : 2),
                    GameConstants.World, "pitside");
            }

            if (!P(x + 1, z))
                Side(Vector3.right);
            if (!P(x - 1, z))
                Side(Vector3.left);
            if (!P(x, z - 1))
                Side(Vector3.forward);
            if (!P(x, z + 1))
                Side(Vector3.back);
        }

        static Material Dark
        {
            get
            {
                if (!dark)
                {
                    dark = new Material(AssetLoader.EffectMaterial("", false));
                    dark.SetColor(BB.ShaderIds.Color, new Color(.01f, .015f, .02f, 1));
                    dark.renderQueue = 2050;
                }

                return dark;
            }
        }

        static void BuildLink(Corridor corridor)
        {
            var offset = new Vector3(stepX[corridor.direction], 0, stepZ[corridor.direction]);
            var side = Vector3.Cross(Vector3.up, offset);
            float da = corridor.direction % 2 == 0 ? corridor.roomA.HalfHeight : corridor.roomA.HalfWidth;
            float db = corridor.direction % 2 == 0 ? corridor.roomB.HalfHeight : corridor.roomB.HalfWidth;
            var startPoint = corridor.roomA.center + offset * da;
            var p1 = corridor.roomB.center - offset * db;
            float length = (p1 - startPoint).magnitude;
            corridor.middle = (startPoint + p1) * .5f;
            corridor.root = new GameObject("Hall " + corridor.roomA.id + "-" + corridor.roomB.id).transform;
            corridor.root.SetParent(root, false);
            corridor.root.position = corridor.middle;
            var lightSources = corridor.lights;
            Vector3 c = corridor.middle;
            DressLink(corridor, startPoint, p1, side);
            HallShell(corridor, startPoint, offset, side);
            bool xl = corridor.direction % 2 == 1;
            Skin(corridor.root, wallMesh, c);
            AddMeshObject(corridor.root, "walls", wallMesh, wallM, lightSources, noOcc, c);
            AddMeshObject(corridor.root, "floor", floorMesh, floorM, lightSources, noOcc, c);
            AddMeshObject(corridor.root, "props", propMesh, propM, lightSources, noOcc, c);
            Flames(corridor.root, c);
            var rot = Quaternion.LookRotation(offset);
            if (corridor.secret)
            {
                var room = corridor.roomA.type == RoomType.Secret ? corridor.roomB : corridor.roomA;
                bool atA = room == corridor.roomA;
                var wp = atA ? startPoint : p1;
                var inn = atA ? -offset : offset;
                var created = Helpers.NewObject("cracked wall", room.root, AssetLoader.Mesh("crackwall"), AssetLoader.Char("Props"));
                created.transform.position = wp + inn * .02f;
                created.transform.rotation = Quaternion.LookRotation(inn);
                created.transform.localScale = new Vector3(1.2f, 1.08f, 1);
                var boxCollider = Helpers.NewBoxCollider(created.transform, new Vector3(0, 1.45f, 0), new Vector3(2.56f, 2.95f, .5f),
                    GameConstants.World);
                room.breakables.Add(new Breakable { transform = created.transform, position = wp + inn * .1f, radius = 1.2f, height = 3,
                    kind = "crackwall", health = 6, collider = boxCollider, link = corridor });
                corridor.open = 0;
                return;
            }

            var model = Helpers.NewObject("door", corridor.root, slabMesh, slabM);
            corridor.slab = model.transform;
            corridor.slab.localPosition = Vector3.up * 1.55f;
            corridor.slab.localRotation = rot;
            corridor.slabCol = Helpers.NewBoxCollider(corridor.slab, Vector3.zero, new Vector3(3, 3.1f, .4f), GameConstants.World);
            for (int s = 0; s < 2; s++)
            {
                var tr = s == 0 ? corridor.roomB : corridor.roomA;
                var inn = s == 0 ? -offset : offset;
                var icon = Icon(corridor.slab, Emblem(tr), TypeCol(tr.type), 1.0f);
                icon.transform.position = corridor.slab.position + inn * .17f + Vector3.up * .25f;
                icon.transform.rotation = Quaternion.LookRotation(-inn);
                var label = GameMenus.Text(corridor.slab, tr.type == RoomType.Combat || tr.type == RoomType.Elite ? RewardName(tr.reward)
                    : TypeName[(int)tr.type], 1.5f, TypeCol(tr.type));
                label.transform.position = corridor.slab.position + inn * .175f + Vector3.down * .55f;
                label.transform.rotation = Quaternion.LookRotation(-inn);
                if (corridor.sealedDoor && tr.type is RoomType.Boss or RoomType.Exit)
                {
                    corridor.sealText = label;
                }

                var sg = Icon(s == 0 ? corridor.roomA.root : corridor.roomB.root, Emblem(tr), TypeCol(tr.type), .62f);
                sg.transform.position = (s == 0 ? startPoint : p1) + inn * .42f + Vector3.up * 3.72f;
                sg.transform.rotation = Quaternion.LookRotation(-inn);
                corridor.sign[s] = sg;
            }

            for (int s = 0; s < 2; s++)
            {
                var material = new Material(AssetLoader.Make("Barrier"));
                material.SetColor(ShaderIds.Color, biome.accent);
                material.SetFloat(ShaderIds.Amt, 0);
                var created = Helpers.NewObject("barrier", s == 0 ? corridor.roomA.root : corridor.roomB.root, MeshShapes.Quad, material);
                created.transform.position = (s == 0 ? startPoint : p1) + Vector3.up * 1.5f;
                created.transform.rotation = rot;
                created.transform.localScale = new Vector3(3, 3.1f, 1);
                created.SetActive(false);
                corridor.gateBars[s] = created.transform;
                var boxCollider = Helpers.NewBoxCollider(s == 0 ? corridor.roomA.root : corridor.roomB.root, Vector3.zero,
                    new Vector3(xl ? .3f : 3, 3.1f, xl ? 3 : .3f), GameConstants.Barrier, "lock");
                boxCollider.transform.position = created.transform.position + (s == 0 ? offset : -offset) * .12f;
                boxCollider.enabled = false;
                corridor.barCol[s] = boxCollider;
            }
        }

        public static int Emblem(Room room) => room.type == RoomType.Combat ? room.reward switch
        {
            RewardType.Bananas => 3,
            RewardType.Boon => 5,
            RewardType.Weapon => 1,
            RewardType.Heal => 4,
            RewardType.MaxHp => 4,
            RewardType.Golden => 3,
            RewardType.Gear => 10,
            _ => 0
        } : IconOf[(int)room.type];
        public static string RewardName(RewardType rewardType) => rewardType switch
        {
            RewardType.Bananas => "Bananas",
            RewardType.Boon => "Boon",
            RewardType.Weapon => "Weapon",
            RewardType.Heal => "Fruit",
            RewardType.MaxHp => "More Health",
            RewardType.Golden => "Golden Banana",
            RewardType.Upgrade => "Upgrade",
            RewardType.Gear => "Armor",
            _ => "Fight"
        };
        public static void Forget()
        {
            iconM.Clear();
            iconC.Clear();
            LitMeshBuilder.Forget();
        }

        public static GameObject Icon(Transform parent, int i, Color color, float size)
        {
            if (!iconM.TryGetValue(i, out var mesh) || !mesh)
            {
                mesh = Object.Instantiate(MeshShapes.Quad);
                float x = i % 4 * .25f;
                float y = 1 - (i / 4 + 1) * .25f;
                mesh.uv = new[] { new Vector2(x, y), new Vector2(x + .25f, y), new Vector2(x + .25f, y + .25f), new Vector2(x, y + .25f) };
                iconM[i] = mesh;
            }

            if (!iconC.TryGetValue(color, out var material) || !material)
            {
                iconC[color] = material = new Material(AssetLoader.EffectMaterial("icons", false));
                material.SetColor(ShaderIds.Color, color);
            }

            var created = Helpers.NewObject("icon", parent, mesh, material);
            created.transform.localScale = Vector3.one * size;
            return created;
        }

        static void Doors(float deltaTime)
        {
            bool busy = DungeonRun.InFight;
            foreach (var corridor in links)
            {
                if (!corridor.secret)
                {
                    if (!corridor.opened && !busy)
                    {
                        bool seal = corridor.sealedDoor && DungeonRun.SealsLeft > 0;
                        if (corridor.sealText && Time.frameCount % 20 == 0)
                            corridor.sealText.text = seal ? "LOCKED\n<size=70%>Clear " + DungeonRun.SealsLeft + " more "
                                + (DungeonRun.SealsLeft == 1 ? "room" : "rooms")
                                : (corridor.roomA.type is RoomType.Boss or RoomType.Exit ? corridor.roomA : corridor.roomB).type
                                == RoomType.Boss ? "BOSS" : "Way Down";
                        if (!seal)
                        {
                            foreach (var player in Player.All)
                            {
                                if (!player.down && (player.head - corridor.middle).Flat().sqrMagnitude < 3.1f * 3.1f)
                                {
                                    if (player.local)
                                        MultiplayerManager
                                            .SendToAll(MultiplayerManager.Begin(GameEvent.Door).Byte(links.IndexOf(corridor)));
                                    break;
                                }
                            }
                        }
                    }

                    float to = corridor.opened ? 1 : 0;
                    if (corridor.open != to)
                    {
                        corridor.open = Mathf.MoveTowards(corridor.open, to, deltaTime / .95f);
                        float e = corridor.open * corridor.open * (3 - 2 * corridor.open);
                        corridor.slab.localPosition = Vector3.up * (1.55f - 3.2f * e) + (corridor.open < 1 ? Random.insideUnitSphere * .008f
                            : Vector3.zero);
                        if (Helpers.Chance(deltaTime * 20))
                            VisualEffects.Dust(corridor.middle, 1, 1, new Color(.55f, .5f, .45f, .4f));
                        if (corridor.open >= 1)
                        {
                            corridor.slab.gameObject.SetActive(false);
                        }

                        Physics.SyncTransforms();
                    }
                }

                for (int s = 0; s < 2; s++)
                {
                    if (!corridor.gateBars[s])
                        continue;
                    var room = s == 0 ? corridor.roomA : corridor.roomB;
                    bool on = room.state == RoomState.Fight;
                    corridor.barA[s] = Mathf.MoveTowards(corridor.barA[s], on ? 1 : 0, deltaTime * 2.5f);
                    bool act = corridor.barA[s] > .01f;
                    if (corridor.gateBars[s].gameObject.activeSelf != act)
                        corridor.gateBars[s].gameObject.SetActive(act);
                    if (act)
                        corridor.gateBars[s].GetComponent<MeshRenderer>().sharedMaterial.SetFloat(ShaderIds.Amt, corridor.barA[s]);
                    bool col = on && room.Contains(PlayerMovement.Instance.head, .15f);
                    if (corridor.barCol[s].enabled != col)
                        corridor.barCol[s].enabled = col;
                }
            }
        }

        public static void OpenDoor(int i)
        {
            if (i < links.Count && !links[i].opened)
            {
                links[i].opened = true;
                SoundPlayer.Play("door_open", links[i].middle, .9f);
                VisCheck(true);
            }
        }

        static void VisCheck(bool force = false)
        {
            if (Time.time < visAt && !force)
                return;
            visAt = Time.time + .1f;
            Visible(currentRoom);
        }

        /// <summary>Only the room you are in and what you can see through open doors gets drawn.</summary>
        static void Visible(Room room)
        {
            if (room == null)
                return;
            if (room != currentRoom)
            {
                currentRoom = room;
            }

            Atmosphere.lights.Clear();
            foreach (var r in rooms)
                r.root.gameObject.SetActive(false);
            foreach (var corridor in links)
                corridor.root.gameObject.SetActive(false);
            void On(Room r)
            {
                if (!r.root.gameObject.activeSelf)
                {
                    r.root.gameObject.SetActive(true);
                    Atmosphere.lights.AddRange(r.lights);
                }
            }

            On(room);
            var h = PlayerMovement.Instance != null ? PlayerMovement.Instance.head : room.center;
            foreach (var corridor in room.links)
            {
                corridor.root.gameObject.SetActive(true);
                Atmosphere.lights.AddRange(corridor.lights);
                if (corridor.opened)
                {
                    var otherRoom = corridor.Other(room);
                    On(otherRoom);
                    foreach (var link in otherRoom.links)
                    {
                        if (link != corridor && !link.root.gameObject.activeSelf && (link.middle - h).Flat().magnitude < 20)
                        {
                            link.root.gameObject.SetActive(true);
                        }
                    }
                }
            }
        }

        static void Fall()
        {
            var localPlayer = Player.LocalPlayer;
            if (localPlayer == null)
                return;
            var forward = PlayerMovement.Instance.Feet;
            float lim = lava ? -.62f : -2.6f;
            if (forward.y > lim || !IsPit(forward) && forward.y > -6)
                return;
            if (lava)
            {
                VisualEffects.Burst(VisualEffects.T.Glow, forward, 20, 3, .3f, .6f, new Color(1, .5f, .1f), default, 3);
                SoundPlayer.Play("sizzle", forward, 1);
            }

            localPlayer.invul = 0;
            localPlayer.Hurt(12, forward, 0, null, true);
            SoundPlayer.Play("poof", PlayerMovement.Instance.head, .8f);
            var start = currentRoom != null && currentRoom.Contains(PlayerMovement.Instance.safe, 0) ? PlayerMovement.Instance.safe
                : Clamp(forward.WithY(0), .4f);
            PlayerMovement.Instance.Teleport(start, PlayerMovement.Instance.Yaw);
            localPlayer.invul = Time.time + 1.2f;
            HUD.Fade(.25f);
        }
    }
}
