using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Uncle Bo and other baboons that just stand around.</summary>
    public sealed class NpcBaboon
    {
        static readonly List<NpcBaboon> everyone = new List<NpcBaboon>();
        BaboonModel baboon;
        Vector3 position;
        float yaw, wave, next;
        Transform parent;
        Vector3 leftHand, rightHand;
        string name;
        float phase, sayAt;
        int sayI;
        TMPro.TextMeshPro bubble;
        public string[] lines;
        public float cheer;
        public static NpcBaboon Add(Transform parent, Vector3 place, float yaw, int fur, int hat, string name)
        {
            var npc = new NpcBaboon
            {
                parent = parent,
                position = place,
                yaw = yaw,
                name = name,
                baboon = new BaboonModel(parent, false),
                phase = Helpers.Rand * 6
            };
            var f = Cosmetics.Furs[fur];
            npc.baboon.Look(f.color, f.tint, hat);
            everyone.Add(npc);
            return npc;
        }

        public static void Clear()
        {
            everyone.Clear();
        }

        public BaboonModel Body => baboon;

        /// <summary>Everybody stands relaxed. Used for the picture of the camp in Unity.</summary>
        public static void Rest()
        {
            foreach (var npc in everyone)
            {
                var q = Quaternion.Euler(0, npc.yaw, 0);
                var h = npc.position + Vector3.up * .70f;
                npc.baboon.root.rotation = q;
                for (int i = 0; i < 3; i++)
                    npc.baboon.Pose(h, q, npc.position + q * new Vector3(-.24f, .36f, .26f), q * Quaternion.Euler(30, 0, 0),
                        npc.position + q * new Vector3(.24f, .36f, .26f), q * Quaternion.Euler(30, 0, 0), Vector4.one * .35f,
                        Vector4.one * .35f, .1f);
                Atmosphere.Probe(h, npc.baboon.material);
            }

            everyone.Clear();
        }

        public static void Tick(float deltaTime)
        {
            for (int i = everyone.Count - 1; i >= 0; i--)
            {
                var npc = everyone[i];
                if (!npc.baboon.root)
                {
                    everyone.RemoveAt(i);
                    continue;
                }

                if (!npc.baboon.root.gameObject.activeInHierarchy)
                    continue;
                var rotation = Quaternion.Euler(0, npc.yaw, 0);
                npc.Talk(deltaTime);
                float sine = Mathf.Sin(Time.time * 1.8f + npc.phase);
                var head = npc.position + Vector3.up * (.70f + sine * .008f);
                var look = PlayerMovement.Instance.head - head;
                float clamp = Mathf.Clamp(Mathf.DeltaAngle(npc.yaw, Helpers.YawOf(look)), -65, 65);
                float lx = Mathf.Clamp(-Mathf.Atan2(look.y, look.Flat().magnitude) * Mathf.Rad2Deg, -25, 25);
                if (look.magnitude > 6)
                {
                    clamp = Mathf.Sin(Time.time * .4f + npc.phase) * 25;
                    lx = 0;
                }

                if (Time.time > npc.next)
                {
                    npc.next = Time.time + Helpers.RandomBetween(5, 10);
                    if (look.magnitude < 4.5f)
                    {
                        npc.wave = 1.6f;
                        if (Helpers.Chance(.6f))
                            SoundPlayer.Play("ooh", head, .45f, .85f);
                    }
                }

                npc.wave = Mathf.Max(0, npc.wave - deltaTime);
                var local = npc.position + rotation * new Vector3(-.24f, .36f + sine * .01f, .26f);
                var r = npc.position + rotation * (npc.wave > 0 ? new Vector3(.34f + Mathf.Sin(Time.time * 14) * .08f, .86f, .16f)
                    : new Vector3(.24f, .36f - sine * .01f, .26f));
                npc.leftHand = Vector3.Lerp(npc.leftHand == Vector3.zero ? local : npc.leftHand, local, deltaTime * 9);
                npc.rightHand = Vector3.Lerp(npc.rightHand == Vector3.zero ? r : npc.rightHand, r, deltaTime * 9);
                npc.baboon.Pose(head, rotation * Quaternion.Euler(lx, clamp, sine * 2), npc.leftHand, rotation * Quaternion.Euler(30, 0, 0),
                    npc.rightHand, rotation * Quaternion.Euler(npc.wave > 0 ? -70 : 30, 0, 0), new Vector4(.3f, .4f, .4f, 0),
                    new Vector4(npc.wave > 0 ? 0 : .3f, npc.wave > 0 ? 0 : .4f, npc.wave > 0 ? 0 : .4f, 0), deltaTime);
            }
        }

        /// <summary>A little speech bubble when you come close, and jumping for joy.</summary>
        void Talk(float deltaTime)
        {
            if (cheer > 0)
            {
                cheer -= deltaTime;
                wave = 1;
                position.y = Mathf.Max(0, position.y);
            }

            if (lines == null || lines.Length == 0)
                return;
            float distance = (PlayerMovement.Instance.head - position).Flat().magnitude;
            bool on = distance < 2.7f;
            if (on && !bubble)
            {
                bubble = GameMenus.Text(parent, "", .62f, new Color(1, .97f, .88f), 1.25f);
                sayAt = 0;
            }

            if (!bubble)
                return;
            if (on && Time.time > sayAt)
            {
                sayAt = Time.time + 6;
                bubble.text = "<color=#FFD36B>" + name + "</color>\n" + lines[sayI++ % lines.Length];
                if (Helpers.Chance(.5f))
                    SoundPlayer.Play("ooh", position + Vector3.up * .7f, .35f, Helpers.RandomBetween(.85f, 1.2f));
            }

            bubble.color = new Color(1, .97f, .88f, Mathf.MoveTowards(bubble.color.a, on ? 1 : 0, deltaTime * 3));
            bubble.transform.position = position + Vector3.up * 1.18f;
            var vector = bubble.transform.position - PlayerMovement.Instance.head;
            if (vector.sqrMagnitude > .01f)
                bubble.transform.rotation = Quaternion.LookRotation(vector);
        }

        public void Show(bool on)
        {
            if (baboon.root)
                baboon.root.gameObject.SetActive(on);
            if (bubble)
                bubble.gameObject.SetActive(on);
        }

        public NpcBaboon Set(int fur, int hat, int[] worn = null)
        {
            var f = Cosmetics.Furs[fur];
            baboon.Look(f.color, f.tint, worn != null && worn[0] != 0 ? 0 : hat);
            if (worn != null)
                baboon.Wear(worn);
            return this;
        }
    }
}
