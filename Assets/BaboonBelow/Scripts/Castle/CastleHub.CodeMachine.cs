using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>The Code Machine in the castle and the signs that show the code.</summary>
    public static partial class CastleHub
    {
        public static readonly Vector3 MachineAt = new Vector3(-2.15f, 0, -1.15f);
        static Transform screen, marker;
        static string screenKey = "";
        static string signKey = "";
        static TextMeshPro topT, gateT, gateN;
        static Material beamM;
        static bool told;
        static readonly List<Material> steps = new List<Material>();
        static void Machine()
        {
            var vector = (Spawn - MachineAt).Flat().normalized;
            float yawOf = Helpers.YawOf(vector);
            var side = Vector3.Cross(Vector3.up, vector);
            screenKey = signKey = "?";
            CodeMachineScreen.Reset();
            var group = Helpers.NewObject("code machine", root, AssetLoader.Mesh("codemachine"), AssetLoader.Char("Machine")).transform;
            group.localPosition = MachineAt;
            group.localRotation = Quaternion.Euler(0, yawOf, 0);
            Helpers.NewBoxCollider(group, new Vector3(0, .86f, -.10f), new Vector3(1.80f, 1.72f, .50f), GameConstants.World,
                "code machine");
            screen = GameMenus.Board(root, MachineAt + vector * .235f + Vector3.up * .86f, yawOf, 1.30f, .80f, "", 8, false);
            topT = GameMenus.Text(root, "", 1.55f, new Color(1, .86f, .40f));
            topT.transform.localPosition = MachineAt + vector * .385f + Vector3.up * 1.615f;
            topT.transform.localRotation = Quaternion.Euler(0, yawOf + 180, 0);
            var name = GameMenus.Text(root, "CODE MACHINE", 3.1f, new Color(1, .84f, .35f));
            name.transform.localPosition = MachineAt + Vector3.up * 3.02f;
            name.transform.localRotation = Quaternion.Euler(0, yawOf + 180, 0);
            var label = GameMenus.Text(root, "Play alone, with anyone or with friends", 1.05f, new Color(1, .95f, .85f));
            label.transform.localPosition = MachineAt + Vector3.up * 2.72f;
            label.transform.localRotation = name.transform.localRotation;
            // a bouncing arrow and a beam of light that you can see from everywhere in the hall
            marker = Helpers.NewObject("arrow", root, Arrow(true), AssetLoader.Flat(new Color(1, .72f, .18f), .9f)).transform;
            marker.localPosition = MachineAt + Vector3.up * 3.62f;
            beamM = new Material(AssetLoader.EffectMaterial("fx_glow", true));
            beamM.SetColor(ShaderIds.Color, new Color(1, .70f, .25f, .30f));
            for (int i = 0; i < 2; i++)
            {
                var q = Helpers.NewObject("beam", root, MeshShapes.Quad, beamM).transform;
                q.localPosition = MachineAt + Vector3.up * 4.4f;
                q.localRotation = Quaternion.Euler(0, yawOf + i * 90, 0);
                q.localScale = new Vector3(1.5f, 4.6f, 1);
            }

            // glowing steps on the floor lead from the start to the machine
            steps.Clear();
            for (int i = 0; i < 4; i++)
            {
                var material = new Material(AssetLoader.EffectMaterial("", true));
                material.SetColor(ShaderIds.Color, Color.clear);
                steps.Add(material);
                var q = Helpers.NewObject("step", root, Arrow(false), material).transform;
                q.localPosition = Vector3.Lerp(Spawn, MachineAt, .24f + i * .145f) + Vector3.up * .035f;
                q.localRotation = Quaternion.Euler(0, yawOf + 180, 0);
            }

            // the sign over the gate
            var s = new GameObject("code sign").transform;
            s.SetParent(root, false);
            s.localPosition = new Vector3(0, 4.52f, 12.30f);
            // two planks, one above the other
            foreach (float y in new[] { -.195f, .185f })
                BoardControls.Thing(s, "menu_plank", new Vector3(y * .12f, y, .07f), new Vector3(3.5f / 1.62f, .375f / .255f, 1.5f), .78f);
            gateT = GameMenus.Text(s, "", 3.6f, new Color(1, .86f, .40f));
            gateT.transform.localPosition = new Vector3(0, .045f, -.02f);
            gateN = GameMenus.Text(s, "", 1.15f, new Color(.75f, 1, .7f));
            gateN.transform.localPosition = new Vector3(0, -.205f, -.02f);
        }

        /// <summary>A flat arrow. Standing ones point down, lying ones point ahead.</summary>
        static Mesh Arrow(bool down)
        {
            var p = down ? new[]
            {
                new Vector2(0, -.30f),
                new Vector2(.30f, .04f),
                new Vector2(.13f, .04f),
                new Vector2(.13f, .30f),
                new Vector2(-.13f, .30f),
                new Vector2(-.13f, .04f),
                new Vector2(-.30f, .04f)
            }

            : new[]
            {
                new Vector2(0, .17f),
                new Vector2(.20f, -.03f),
                new Vector2(.20f, -.17f),
                new Vector2(0, .03f),
                new Vector2(-.20f, -.17f),
                new Vector2(-.20f, -.03f)
            };
            int[] f = down ? new[] { 0, 1, 6, 2, 3, 4, 2, 4, 5 }

            : new[] { 0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 5 };
            var vertices = new List<Vector3>();
            var n = new List<Vector3>();
            var colors = new List<Color>();
            var triangles = new List<int>();
            int count = p.Length;
            if (!down)
            {
                foreach (var q in p)
                {
                    vertices.Add(new Vector3(q.x, 0, q.y));
                    n.Add(Vector3.up);
                    colors.Add(Color.white);
                }

                for (int i = 0; i < f.Length; i += 3)
                    AddTriangle(triangles, vertices, f[i], f[i + 1], f[i + 2], Vector3.up);
            }
            else
            {
                const float distance = .05f;
                for (int s = -1; s <= 1; s += 2)
                {
                    int offset = vertices.Count;
                    foreach (var q in p)
                    {
                        vertices.Add(new Vector3(q.x, q.y, s * distance));
                        n.Add(Vector3.forward * s);
                        colors.Add(Color.white);
                    }

                    for (int i = 0; i < f.Length; i += 3)
                        AddTriangle(triangles, vertices, offset + f[i], offset + f[i + 1], offset + f[i + 2], Vector3.forward * s);
                }

                for (int i = 0; i < count; i++)
                {
                    var a = p[i];
                    var b = p[(i + 1) % count];
                    var e = b - a;
                    var direction = new Vector3(e.y, -e.x, 0).normalized;
                    if (Vector2.Dot((a + b) * .5f, direction) < 0 && i != 1 && i != 5)
                        direction = -direction;
                    if (i == 1 || i == 5)
                        direction = Vector3.up;
                    int offset = vertices.Count;
                    vertices.Add(new Vector3(a.x, a.y, -distance));
                    vertices.Add(new Vector3(b.x, b.y, -distance));
                    vertices.Add(new Vector3(b.x, b.y, distance));
                    vertices.Add(new Vector3(a.x, a.y, distance));
                    for (int j = 0; j < 4; j++)
                    {
                        n.Add(direction);
                        colors.Add(Color.white);
                    }

                    AddTriangle(triangles, vertices, offset, offset + 1, offset + 2, direction);
                    AddTriangle(triangles, vertices, offset, offset + 2, offset + 3, direction);
                }
            }

            var mesh = new Mesh { name = "arrow" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(n);
            mesh.SetColors(colors);
            mesh.SetUVs(0, new Vector2[vertices.Count]);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        static void AddTriangle(List<int> triangles, List<Vector3> vertices, int a, int b, int c, Vector3 normal)
        {
            if (Vector3.Dot(Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]), normal) < 0)
                (b, c) = (c, b);
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
        }

        static void MachineTick(float deltaTime)
        {
            if (!screen)
                return;
            if (Time.unscaledTime > keyAt || deltaTime == 0)
            {
                keyAt = Time.unscaledTime + .1f;
                Signs();
            }

            float now = Time.time;
            if (marker)
            {
                marker.localPosition = MachineAt + Vector3.up * (3.60f + .12f * Mathf.Abs(Mathf.Sin(now * 2.6f)));
                marker.localRotation = Quaternion.Euler(0, now * 70, 0);
            }

            bool fresh = SaveSystem.Data.online == "" && SaveSystem.Data.myCode == "";
            for (int i = 0; i < steps.Count; i++)
            {
                if (steps[i])
                    steps[i].SetColor(ShaderIds.Color,
                        new Color(1, .66f, .18f) * ((fresh ? .75f : .32f) * Mathf.Pow(Mathf.Max(0, Mathf.Sin(now * 3 - i * .8f)), 2)
                        + .10f));
            }

            if (Helpers.Chance(deltaTime * 5))
                VisualEffects.Emit(VisualEffects.T.Star,
                    MachineAt + Vector3.up * Helpers.RandomBetween(1.9f, 2.5f) + Helpers.OnCircle(Helpers.RandomBetween(0, 6.28f), .8f),
                    Vector3.up * .3f, .10f, .9f, new Color(1, .8f, .35f));
            if (PlayerMovement.Instance != null && (PlayerMovement.Instance.head - MachineAt).Flat().magnitude < 4)
                CodeMachineScreen.Near();
            else if (PlayerMovement.Instance != null && friends && (PlayerMovement.Instance.head - friends.position).Flat().magnitude < 4)
                FriendsBoard.Near();
            CodeMachineScreen.Tick();
            if (!told && fresh && PlayerMovement.Instance != null && OnlineLobby.mode == OnlineLobby.Mode.Alone
                && DungeonRun.phase == RunPhase.Camp && Time.time - shownAt > 4 && !GameMenus.PanelOpen
                && (PlayerMovement.Instance.head - MachineAt).Flat().magnitude > 2.2f)
            {
                told = true;
                GameMenus.Toast("CODE MACHINE", "On your left: play alone, with anyone or with friends", 5, new Color(1, .85f, .4f));
            }
        }

        static float keyAt;
        /// <summary>Draws the screen and the signs again if something has changed.</summary>
        static void Signs()
        {
            string key = CodeMachineScreen.ContentKey() + FriendsManager.Invited;
            if (key != screenKey)
            {
                screenKey = key;
                FriendsBoard.Clear(screen);
                Screen_(screen);
            }

            string sign = OnlineLobby.Sign + "/" + OnlineLobby.Count + "/" + (int)OnlineLobby.mode;
            if (sign != signKey)
            {
                signKey = sign;
                bool on = OnlineLobby.mode != OnlineLobby.Mode.Alone && OnlineLobby.code != "";
                topT.text = OnlineLobby.Sign;
                topT.fontSize = 1.55f;
                CodeMachineScreen.FitText(topT, 1.06f);
                gateT.text = on ? "<size=55%><color=#FFF0CC>CODE  </color></size>" + OnlineLobby.code : OnlineLobby.Sign;
                gateT.fontSize = 3.6f;
                CodeMachineScreen.FitText(gateT, 3.1f);
                gateN.text = on ? (OnlineLobby.mode == OnlineLobby.Mode.Public ? "PUBLIC GAME" : "PRIVATE GAME") + "   " + Player.All.Count
                    + " of 4 players" : "Nobody can join. Change it at the Code Machine";
            }
        }

        static float shownAt;
        /// <summary>The page on the machine, with a line for an invitation if there is one.</summary>
        static void Screen_(Transform board)
        {
            var group = new GameObject("page").transform;
            group.SetParent(board, false);
            bool invited = FriendsManager.Invited;
            group.localPosition = new Vector3(0, invited ? .035f : .112f, 0);
            if (invited)
            {
                var i = new GameObject("invite").transform;
                i.SetParent(board, false);
                GameMenus.Label(i, FriendsManager.inviter.name + " invites you to play!", .34f, new Vector2(-.20f, .325f),
                    new Color(1, .85f, .45f));
                new PushButton(i, new Vector3(.30f, .325f, -.014f), .20f, .07f, "JOIN", GameMenus.Green, () => FriendsManager.Answer(true),
                    .32f);
                new PushButton(i, new Vector3(.52f, .325f, -.014f), .20f, .07f, "NOT NOW", GameMenus.Red,
                    () => FriendsManager.Answer(false), .26f);
            }

            CodeMachineScreen.Draw(group, friend =>
            {
                GameMenus.FriendsPanel();
                FriendsBoard.View(friend);
            }, invited ? 1.06f : 1.25f, invited ? 1.04f : 1.14f);
        }
    }
}
