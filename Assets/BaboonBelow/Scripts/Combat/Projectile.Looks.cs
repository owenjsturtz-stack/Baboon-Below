using UnityEngine;

namespace BB
{
    /// <summary>How every flying thing looks.</summary>
    public sealed partial class Projectile
    {
        void Look3()
        {
            if (!model)
                return;
            model.position = position;
            if (kind == ProjectileKind.Whirl)
            {
                model.rotation = Quaternion.Euler(0, age * 900, 0);
                return;
            }

            if (spin > 0)
                model.rotation = Quaternion.LookRotation(velocity.sqrMagnitude > .01f ? velocity : Vector3.forward)
                    * (kind == ProjectileKind.Bone ? Quaternion.Euler(0, 0, age * spin) : weapon.kind == WeaponKind.Rang
                    || weapon.kind == WeaponKind.Shield || kind == ProjectileKind.Banana ? Quaternion.Euler(0, age * spin, 0)
                    : Quaternion.Euler(age * spin, 0, 0));
            else if (velocity.sqrMagnitude > .01f)
                model.rotation = Quaternion.LookRotation(velocity) * (lob ? Quaternion.Euler(age * 300, 0, 0) : Quaternion.identity);
        }

        public void Turned(Vector3 point, Vector3 vector, int newOwner, int height, float distance)
        {
            position = point;
            velocity = vector;
            owner = newOwner;
            home = height;
            damage = distance;
            age = 0;
            life = 3;
            slap = false;
            gravity = 0;
            lob = kind == ProjectileKind.Bomb || kind == ProjectileKind.Lavaball || kind == ProjectileKind.Spore;
            alreadyHit.Clear();
            if (kind == ProjectileKind.Banana)
                pierce = 0;
        }

    }
}
