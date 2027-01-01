using UnityEngine;

namespace BB
{
    /// <summary>
    /// Your own baboon the way others see it: with head, hat, armor and badge.
    /// Your eyes look out of a body without a head, so the film camera needs a second one. Only the film camera can see it.
    /// </summary>
    public static class CameraDouble
    {
        static BaboonModel body;
        static Transform badge;
        static int badgeKey, clothes;
        static float dressAt;
        public static void Init()
        {
            body = null;
            badge = null;
            badgeKey = clothes = 0;
        }

        static bool Wanted => CameraController.On && CameraController.View != CameraView.FirstPerson;

        /// <summary>Takes the same pose as you, right after your own body has taken it. The fingers come from the player.</summary>
        public static void Pose(Player localPlayer, Vector4 left, Vector4 right, float deltaTime)
        {
            if (!Wanted)
            {
                Hide();
                return;
            }

            if (body == null)
            {
                body = new BaboonModel(GameManager.Instance.transform, false) { longer = 1.2f, shrug = .08f };
                clothes = 0;
                dressAt = 0;
            }

            body.Show(true);
            Dress(localPlayer);
            body.Pose(localPlayer.head, localPlayer.down ? localPlayer.headRot * Quaternion.Euler(0, 0, 60) : localPlayer.headRot,
                localPlayer.hand[0], localPlayer.handRot[0], localPlayer.hand[1], localPlayer.handRot[1], left, right, deltaTime);
        }

        public static void Hide()
        {
            body?.Show(false);
        }

        /// <summary>Looks twice a second whether you changed your clothes.</summary>
        static void Dress(Player localPlayer)
        {
            if (Time.unscaledTime < dressAt)
                return;
            dressAt = Time.unscaledTime + .5f;
            int kind = !SaveSystem.Data.badge ? 0 : GameOwner.IsThisDevice ? 1 : Moderators.Mine >= 0 ? 2 : 0;
            int now = localPlayer.furIndex + 31 * (localPlayer.hatIndex + 31 * (kind + 1));
            foreach (int width in localPlayer.worn)
                now = now * 31 + width;
            if (now == clothes)
                return;
            clothes = now;
            var fur = Cosmetics.Furs[localPlayer.furIndex];
            body.Look(fur.color, fur.tint, localPlayer.worn[0] != 0 ? 0 : localPlayer.hatIndex);
            body.Wear(localPlayer.worn);
            ChestBadge.Show(body, kind, localPlayer.worn[1] != 0, ref badge, ref badgeKey);
            foreach (var target in body.root.GetComponentsInChildren<Transform>(true))
                target.gameObject.layer = GameConstants.Film;
        }
    }
}
