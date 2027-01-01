using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>A stone shelf with a small figure of every monster you have beaten, and their shadows on a sheet above it.</summary>
    public static partial class CastleHub
    {
        const float FigureStep = .44f;
        const float FigureHigh = .33f;
        const float FigureWide = .38f;
        static Material shadowBlack, unknown;

        static readonly (EnemyKind kind, string line)[] shelf =
        {
            (EnemyKind.Gloop, "Squashes itself flat, then jumps.\nBig ones split in two."),
            (EnemyKind.Rattler, "Lifts one arm, then hits.\nBonk it when the arm flashes."),
            (EnemyKind.Flapjaw, "Opens its wings wide, then dives.\nDuck, or bonk it out of the air."),
            (EnemyKind.Sporeling, "Keeps away and throws spores.\nSlap them right back."),
            (EnemyKind.Shellback, "Lowers its head, then charges.\nLet it run into a wall and hit its back."),
            (EnemyKind.Fuseling, "A walking bomb.\nGrab it and throw it at the others."),
            (EnemyKind.Hexer, "Lifts both hands, then throws magic.\nHit the orbs back."),
            (EnemyKind.Skitter, "Runs zigzag, stands up, then jumps.\nHit it while it stands.")
        };

        /// <summary>How many of them you have beaten at least once.</summary>
        static int MonstersMet
        {
            get
            {
                int count = 0;
                foreach (var (kind, _) in shelf)
                {
                    if (SaveSystem.Data.kindKills[(int)kind] > 0)
                        count++;
                }

                return count;
            }
        }

        static void MonsterShelf()
        {
            var wall = new GameObject("monster shelf").transform;
            wall.SetParent(shows, false);
            wall.localPosition = World.ShelfAt;
            Sheet(wall);
            // the figures look into the hall
            for (int i = 0; i < shelf.Length; i++)
            {
                var kind = shelf[i].kind;
                string line = shelf[i].line;
                var type = EnemyType.All[(int)kind];
                int beaten = SaveSystem.Data.kindKills[(int)kind];
                var stand = new GameObject(type.name).transform;
                stand.SetParent(wall, false);
                stand.localPosition = new Vector3((i - (shelf.Length - 1) * .5f) * -FigureStep, 0, World.ShelfDeep * .5f);
                Figure(stand, type, beaten > 0);
                // the front side of a sign looks along its own back
                var plank = new NamePlank(stand, .42f);
                plank.Place(new Vector3(0, -.055f, World.ShelfDeep * .5f + .022f), Quaternion.Euler(0, 180, 0));
                plank.Show(beaten > 0 ? type.name : "???");
                GameMenus.Add(new Interactable
                {
                    transform = stand, offset = Vector3.up * .15f, radius = .13f, color = new Color(1, .82f, .3f),
                    title = () => beaten > 0 ? type.name : "???",
                    info = () => beaten > 0 ? line + "\nBeaten " + beaten + (beaten == 1 ? " time" : " times") : "You have not beaten this one yet"
                });
            }
        }

        /// <summary>A piece of linen between two pegs. It hangs flat, only its light shows a few soft folds.</summary>
        static void Sheet(Transform wall)
        {
            const int across = 24;
            float wide = shelf.Length * FigureStep + .12f;
            float high = FigureHigh * World.ShadowSize + .22f;
            var points = new Vector3[(across + 1) * 2];
            var normals = new Vector3[points.Length];
            var triangles = new int[across * 6];
            for (int i = 0; i <= across; i++)
            {
                float a = i / (float)across;
                float sag = Mathf.Sin(a * Mathf.PI) * .05f;
                for (int k = 0; k < 2; k++)
                {
                    points[i * 2 + k] = new Vector3((a - .5f) * wide, k * high - sag * k - (k == 0 ? Mathf.Abs(Mathf.Sin(a * 9)) * .025f : 0), 0);
                    normals[i * 2 + k] = new Vector3(Mathf.Sin(a * 31 + k * .6f) * .30f, .12f, 1).normalized;
                }

                if (i == across)
                    break;
                int first = i * 6;
                triangles[first] = i * 2;
                triangles[first + 1] = triangles[first + 3] = i * 2 + 2;
                triangles[first + 2] = triangles[first + 5] = i * 2 + 1;
                triangles[first + 4] = i * 2 + 3;
            }

            var mesh = new Mesh { name = "linen", vertices = points, normals = normals, uv = new Vector2[points.Length], triangles = triangles };
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            var linen = Helpers.NewObject("linen", wall, mesh, AssetLoader.Cloth(new Color(.80f, .68f, .50f))).transform;
            linen.localPosition = new Vector3(0, World.SheetLow - .09f, .006f);
        }

        /// <summary>The model of a monster without its bones, small enough for the shelf, and its shadow on the sheet.</summary>
        static void Figure(Transform stand, EnemyType type, bool known)
        {
            var model = Resources.Load<GameObject>("Models/" + type.model);
            var skin = model ? model.GetComponentInChildren<SkinnedMeshRenderer>(true) : null;
            if (!skin)
                return;
            if (!shadowBlack)
            {
                shadowBlack = new Material(AssetLoader.EffectMaterial("", false));
                shadowBlack.SetColor(ShaderIds.Color, new Color(.10f, .07f, .06f));
                unknown = AssetLoader.Char("Props", true);
                unknown.SetColor(ShaderIds.Mul, new Color(.10f, .09f, .10f));
            }

            // the model keeps the turn and size that its file gives it
            var inFile = model.transform.worldToLocalMatrix * skin.transform.localToWorldMatrix;
            var box = new Bounds(inFile.MultiplyPoint3x4(skin.sharedMesh.bounds.center), Vector3.zero);
            for (int corner = 0; corner < 8; corner++)
            {
                var side = new Vector3((corner & 1) * 2 - 1, (corner & 2) - 1, (corner & 4) * .5f - 1);
                box.Encapsulate(inFile.MultiplyPoint3x4(skin.sharedMesh.bounds.center + Vector3.Scale(skin.sharedMesh.bounds.extents, side)));
            }

            float size = Mathf.Min(FigureHigh / box.size.y, FigureWide / box.size.x);
            var foot = new Vector3(-box.center.x, -box.min.y, -box.center.z) * size;
            Copy("figure", stand, foot, Vector3.one * size, known ? AssetLoader.Carved(type.model, 1.05f) : unknown);
            Copy("shadow", stand, foot * World.ShadowSize + new Vector3(0, World.SheetLow, .012f - World.ShelfDeep * .5f - foot.z * World.ShadowSize),
                new Vector3(size, size, .0004f) * World.ShadowSize, shadowBlack);

            void Copy(string name, Transform parent, Vector3 place, Vector3 scale, Material material)
            {
                var holder = new GameObject(name).transform;
                holder.SetParent(parent, false);
                holder.localPosition = place;
                holder.localScale = scale;
                var thing = Helpers.NewObject("model", holder, skin.sharedMesh, material).transform;
                thing.localPosition = inFile.GetPosition();
                thing.localRotation = inFile.rotation;
                thing.localScale = inFile.lossyScale;
            }
        }
    }
}
