using System;
using UnityEngine;

namespace BB
{
    /// <summary>A lever you really pull with your hand.</summary>
    public sealed class Lever
    {
        public readonly Transform transform, handle;
        public bool locked;
        public readonly Interactable grabPoint;
        readonly Action pulled;
        readonly bool again;
        const float Rest = -26;
        float angle = Rest;
        float auto;
        float back;
        int hand = -1;
        bool fired;
        float clickAt = -99;
        public Lever(Transform parent, Vector3 point, float yaw, Room otherRoom, string title, Func<string> info, Action pulled,
            bool again = false, float size = 1)
        {
            this.pulled = pulled;
            this.again = again;
            transform = new GameObject("lever").transform;
            transform.SetParent(parent, false);
            transform.position = point;
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            transform.localScale = Vector3.one * size;
            Helpers.NewObject("base", transform, AssetLoader.Mesh("lever_base"), AssetLoader.Char("Hall"));
            Helpers.NewBoxCollider(transform, Vector3.up * .39f, new Vector3(.42f, .78f, .42f), GameConstants.World, "lever");
            handle = Helpers.NewObject("arm", transform, AssetLoader.Mesh("lever_arm"), AssetLoader.Char("Hall")).transform;
            handle.localPosition = Vector3.up * .80f;
            handle.localRotation = Quaternion.Euler(angle, 0, 0);
            grabPoint = GameMenus.Add(new Interactable { transform = handle, offset = Vector3.up * .47f, radius = .22f, room = otherRoom,
                label = "lever", color = new Color(1, .82f, .4f), title = () => title, info = info, isAllowed = () => !locked && !fired,
                onUse = height =>
            {
                if ((ControllerInput.mode == ControllerInput.Mode.XR || TestSettings.hands) && height >= 0
                    && PlayerMovement.Instance.hands[height].grip)
                {
                    hand = height;
                    GameMenus.holding[height] = -2;
                    ControllerInput.Buzz(height, .5f, .05f);
                    SoundPlayer.Play("grab", handle.position, .7f);
                }
                else
                {
                    auto = 1;
                }
            }, tick = Tick });
        }

        public void Force()
        {
            angle = 40;
            fired = true;
            handle.localRotation = Quaternion.Euler(angle, 0, 0);
        }

        void Tick(float deltaTime)
        {
            float o = angle;
            if (hand >= 0)
            {
                var trackedHand = PlayerMovement.Instance.hands[hand];
                var local = transform.InverseTransformPoint(trackedHand.position) - Vector3.up * .80f;
                if (!trackedHand.grip || local.magnitude > .85f || locked)
                {
                    GameMenus.holding[hand] = 0;
                    hand = -1;
                }
                else
                {
                    angle = Mathf.MoveTowards(angle, Mathf.Clamp(Mathf.Atan2(local.z, Mathf.Max(.02f, local.y)) * Mathf.Rad2Deg, Rest, 40),
                        deltaTime * 420);
                    if (Mathf.Abs(angle - clickAt) > 11)
                    {
                        clickAt = angle;
                        ControllerInput.Buzz(hand, .35f, .02f);
                        SoundPlayer.Play("tick", handle.position, .35f, .7f);
                    }
                }
            }
            else if (auto > 0)
            {
                angle = Mathf.MoveTowards(angle, 40, deltaTime * 260);
                if (angle >= 40)
                    auto = 0;
            }
            else if (!fired)
            {
                angle = Mathf.MoveTowards(angle, Rest, deltaTime * 200);
            }

            if (!fired && angle > 33)
            {
                fired = true;
                back = Time.time + 1;
                SoundPlayer.Play("lever", handle.position, 1);
                VisualEffects.Burst(VisualEffects.T.Spark, handle.position, 10, 2, .05f, .4f, new Color(1, .8f, .4f));
                if (hand >= 0)
                    ControllerInput.Buzz(hand, 1, .12f);
                pulled?.Invoke();
            }

            if (fired && again && Time.time > back)
            {
                angle = Mathf.MoveTowards(angle, Rest, deltaTime * 120);
                if (angle <= Rest + 1 && hand < 0)
                    fired = false;
            }
            else if (fired && hand < 0)
            {
                angle = 40;
            }

            if (o != angle)
                handle.localRotation = Quaternion.Euler(angle, 0, 0);
        }
    }
}
