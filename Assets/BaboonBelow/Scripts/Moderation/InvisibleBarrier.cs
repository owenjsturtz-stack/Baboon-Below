using System;
using UnityEngine;

namespace BB
{
    /// <summary>An invisible wall in a doorway. It only exists on the headset of somebody who may not go in, and it glows when a hand or the head comes close.</summary>
    public sealed class InvisibleBarrier
    {
        readonly GameObject box, glow;
        readonly Material material;
        readonly Vector3 position;
        readonly Quaternion rotation;
        readonly Color color;
        readonly Func<string> nameToShow;
        static float sayAt;
        float alpha;
        public InvisibleBarrier(Transform parent, Vector3 place, Vector3 offset, Color tint, Func<string> who)
        {
            this.position = place;
            this.color = tint;
            this.nameToShow = who;
            rotation = Quaternion.LookRotation(-offset);
            box = Helpers.NewBoxCollider(parent, place + Vector3.up * 1.35f, new Vector3(2, 2.7f, .38f), GameConstants.Barrier,
                "invisible wall").gameObject;
            box.transform.localRotation = rotation;
            material = new Material(AssetLoader.Make("Barrier"));
            material.SetColor(ShaderIds.Color, tint);
            material.SetFloat(ShaderIds.Amt, 0);
            glow = Helpers.NewObject("glow", parent, MeshShapes.Quad, material);
            glow.transform.localPosition = place + offset * .21f + Vector3.up * 1.3f;
            glow.transform.localRotation = rotation;
            glow.transform.localScale = new Vector3(1.9f, 2.6f, 1);
            glow.SetActive(false);
        }

        float Dist(Vector3 point)
        {
            point = Quaternion.Inverse(rotation) * (point - position);
            float x = Mathf.Max(0, Mathf.Abs(point.x) - .95f);
            float y = Mathf.Max(0, Mathf.Abs(point.y - 1.3f) - 1.3f);
            float z = Mathf.Max(0, Mathf.Abs(point.z) - .19f);
            return Mathf.Sqrt(x * x + y * y + z * z);
        }

        public void Tick(bool on, float lift, float deltaTime)
        {
            if (box.activeSelf != on)
            {
                box.SetActive(on);
                Physics.SyncTransforms();
            }

            float to = 0;
            if (on && lift > .15f)
            {
                float distance = Dist(PlayerMovement.Instance.head) - .12f;
                int hand = -1;
                for (int i = 0; i < 2; i++)
                {
                    float dist = Dist(PlayerMovement.Instance.hands[i].position);
                    if (dist < distance)
                    {
                        distance = dist;
                        hand = i;
                    }
                }

                to = Mathf.Clamp01(1 - (distance - .1f) / .5f) * lift;
                if (distance < .11f && Time.time > sayAt)
                {
                    sayAt = Time.time + 4;
                    SoundPlayer.PlayUi("deny", .5f);
                    GameMenus.Toast("INVISIBLE WALL", "Only " + nameToShow() + " can go in", 2.5f, color);
                    if (hand >= 0)
                        ControllerInput.Buzz(hand, .5f, .08f);
                }
            }

            alpha = Mathf.MoveTowards(alpha, to, deltaTime * 4);
            bool see = alpha > .01f;
            if (glow.activeSelf != see)
                glow.SetActive(see);
            if (see)
                material.SetFloat(ShaderIds.Amt, alpha);
        }
    }
}
