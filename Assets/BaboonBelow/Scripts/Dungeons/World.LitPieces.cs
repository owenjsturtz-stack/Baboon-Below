using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Loose things that stay where they are, like furniture and doors. They get the light of their own place, just like the walls.</summary>
    public static partial class World
    {
        static readonly LitMeshBuilder single = new LitMeshBuilder();
        static Material hatM;

        static Material LitMaterial(string mesh)
        {
            switch (AssetLoader.KitOf(mesh))
            {
                case "Ruins":
                    return ruinM;
                case "Camp":
                    return campM;
                case "Hall":
                    return hallM;
                case "Items":
                    return showM;
                case "Gear":
                    return hatM;
                default:
                    return propM;
            }
        }

        /// <summary>Makes one thing with the light of its place painted on. It hangs on its parent without being moved by it.</summary>
        public static GameObject Piece(Transform parent, string mesh, Vector3 place, Quaternion turn, Vector3 size, List<LightSource> lights)
        {
            single.Clear();
            single.Add(mesh, place, turn, size, .8f);
            var created = Helpers.NewObject(mesh, null, single.Bake(mesh, biome, lights, noOcc, place), LitMaterial(mesh));
            single.Clear();
            created.transform.position = place;
            created.transform.SetParent(parent, true);
            return created;
        }

        /// <summary>The same for a place that is given inside of its parent.</summary>
        public static GameObject PieceIn(Transform parent, string mesh, Vector3 place, Quaternion turn, Vector3 size, List<LightSource> lights) =>
            Piece(parent, mesh, parent.TransformPoint(place), parent.rotation * turn, Vector3.Scale(size, parent.lossyScale), lights);

        /// <summary>The lights of a room, or those of the castle when there is no room.</summary>
        public static List<LightSource> LightsOf(Room room) => room != null && room.lights.Count > 0 ? room.lights : Atmosphere.lights;

        /// <summary>Gives a thing that was made with the light of the player the light of its own place.</summary>
        static void LightUp(Transform thing, string mesh, List<LightSource> lights)
        {
            var old = thing.GetComponent<MeshRenderer>();
            if (!old || !AssetLoader.Exists(mesh))
                return;
            Object.Destroy(old);
            Piece(thing, mesh, thing.position, thing.rotation, thing.lossyScale, lights);
        }

        /// <summary>Pots, crates and barrels get the light of their corner.</summary>
        static void LightBreakables(Room room)
        {
            foreach (var breakable in room.breakables)
            {
                if (breakable.transform)
                    LightUp(breakable.transform, breakable.kind, room.lights);
            }
        }
    }
}
