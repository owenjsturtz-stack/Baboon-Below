using UnityEngine;

namespace BB
{
    /// <summary>
    /// Your own baboon the way others see it: with head, hat, armor and badge.
    /// Your eyes look out of a body without a head, so the film camera needs a second one. Only the film camera can see it.
    /// </summary>
    public static class CameraDouble
    {
        static Baboon body;
        static Transform badge;
        static int badgeKey, clothes;
        static float dressAt;

        public static void Init() { body = null; badge = null; badgeKey = clothes = 0; }
        static bool Wanted => CameraController.On && CameraController.View != CameraView.FirstPerson;

        /// <summary>Takes the same pose as you, right after your own body has taken it. The fingers come from the player.</summary>
        public static void Pose(Player me, Vector4 left, Vector4 right, float dt)
        {
            if (!Wanted) { Hide(); return; }
            if (body == null) { body = new Baboon(Main.I.transform, false) { longer = 1.2f, shrug = .08f }; clothes = 0; dressAt = 0; }
            body.Show(true); Dress(me);
            body.Pose(me.head, me.down ? me.headRot * Quaternion.Euler(0, 0, 60) : me.headRot, me.hand[0], me.handRot[0], me.hand[1], me.handRot[1], left, right, dt);
        }
        public static void Hide() { body?.Show(false); }

        /// <summary>Looks twice a second whether you changed your clothes.</summary>
        static void Dress(Player me)
        {
            if (Time.unscaledTime < dressAt) return; dressAt = Time.unscaledTime + .5f;
            int kind = !Save.D.badge ? 0 : Owner.Is ? 1 : Staff.Mine >= 0 ? 2 : 0, now = me.fur + 31 * (me.hat + 31 * (kind + 1)); foreach (int w in me.worn) now = now * 31 + w; if (now == clothes) return; clothes = now;
            var f = Cosmetics.Furs[me.fur]; body.Look(f.c, f.tint, me.worn[0] != 0 ? 0 : me.hat); body.Wear(me.worn); Badge.Put(body, kind, me.worn[1] != 0, ref badge, ref badgeKey);
            foreach (var t in body.root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = K.Film;
        }
    }
}
