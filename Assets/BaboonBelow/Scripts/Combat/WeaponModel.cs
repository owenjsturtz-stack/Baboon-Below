using UnityEngine;

namespace BB
{
    /// <summary>A weapon model shown in a hand.</summary>
    public sealed class WeaponModel
    {
        public readonly Transform transform;
        MeshFilter meshFilter;
        readonly MeshRenderer meshRenderer;
        int pack = -2;
        bool boss;
        float show;
        public Weapon weapon;
        readonly Transform root;
        public WeaponModel(Transform parent)
        {
            root = parent;
            var created = Helpers.NewObject("weapon", parent, MeshShapes.Cube, AssetLoader.Char("Items"));
            transform = created.transform;
            meshFilter = created.GetComponent<MeshFilter>();
            meshRenderer = created.GetComponent<MeshRenderer>();
            created.SetActive(false);
        }

        public void Show(int p, bool owner = false)
        {
            if (p == pack && owner == boss)
                return;
            pack = p;
            boss = owner;
            weapon = Weapon.Unpack(p, owner);
            if (weapon.Type.mesh != null)
            {
                meshFilter.sharedMesh = AssetLoader.Mesh(weapon.Type.mesh);
                meshRenderer.sharedMaterial = weapon.Type.SharedMaterial;
            }

            show = 0;
        }

        public static Quaternion HoldRotation(Quaternion hand, WeaponKind weaponKind, float side) => weaponKind == WeaponKind.Shield
            ? hand * Quaternion.FromToRotation(Vector3.up, Vector3.right * side)
            : hand * Quaternion.Euler(-SaveSystem.Data.weaponPitch, 0, 0);
        public static Vector3 HoldPosition(Vector3 hand, Quaternion rotation, WeaponKind weaponKind, float side) =>
            weaponKind == WeaponKind.Shield ? hand + rotation * new Vector3(side * .06f, 0, .02f)
            : hand + rotation * new Vector3(0, .005f, .0f);
        public void Pose(Vector3 hand, Quaternion rotation, float side, bool drawn, float size, float deltaTime)
        {
            show = Mathf.MoveTowards(show, drawn && weapon.Type.mesh != null ? 1 : 0, deltaTime * 9);
            bool on = show > .01f;
            if (transform.gameObject.activeSelf != on)
                transform.gameObject.SetActive(on);
            if (!on)
                return;
            transform.SetPositionAndRotation(HoldPosition(hand, rotation, weapon.kind, side), HoldRotation(rotation, weapon.kind, side));
            transform.localScale = Vector3.one * (Mathf.Max(.02f, Helpers.OutBack(show)) * size);
        }
    }
}
