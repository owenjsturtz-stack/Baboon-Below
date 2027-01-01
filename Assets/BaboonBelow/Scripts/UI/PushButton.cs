using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>A button you push with your hand, point at and pull the trigger, or click with the mouse.</summary>
    public sealed partial class PushButton
    {
        public readonly Transform transform;
        public readonly float width, height;
        public Action onPress;
        public Func<string> text;
        public Func<bool> isAllowed;
        public readonly TextMeshPro label;
        readonly MeshRenderer renderer;
        public Color color;
        public float hover, push;
        float cooldown;
        /// <summary>A button on the film camera: only for a free hand that is close.</summary>
        public bool film;
        readonly bool[] front = new bool[2];
        /// <summary>A new button waits until the hand has moved away. So the push that opened its page does not push it too.</summary>
        readonly bool[] fresh = { true, true };
        readonly Vector3 home;
        static readonly Dictionary<int, Mesh> boxes = new Dictionary<int, Mesh>();
        bool highlighted, dimmed;
        public static void Forget()
        {
            boxes.Clear();
            shades.Clear();
        }

        static Mesh BoxMesh(float width, float height)
        {
            int k = Mathf.RoundToInt(width * 1000) * 4096 + Mathf.RoundToInt(height * 1000);
            if (!boxes.TryGetValue(k, out var mesh) || !mesh)
                boxes[k] = mesh = MeshShapes.RoundBox(new Vector3(width * .5f, height * .5f, .016f), .012f, -1.6f);
            return mesh;
        }

        public PushButton(Transform parent, Vector3 lp, float w, float h, string text, Color tint, Action action, float size = .30f,
            int icon = -1)
        {
            this.width = w;
            this.height = h;
            this.onPress = action;
            color = tint;
            home = lp;
            var created = Helpers.NewObject("button", parent, BoxMesh(w, h), AssetLoader.Painted(tint));
            transform = created.transform;
            transform.localPosition = lp;
            renderer = created.GetComponent<MeshRenderer>();
            label = GameMenus.Text(transform, text, size, Color.white, w * .94f - (icon >= 0 ? h * .8f : 0));
            label.transform.localPosition = new Vector3(icon >= 0 ? h * .38f : 0, 0, -.019f);
            label.rectTransform.sizeDelta = new Vector2(w * .92f - (icon >= 0 ? h * .8f : 0), h * .90f);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true;
            label.fontSizeMin = size * .5f;
            label.fontSizeMax = size * 1.4f;
            if (icon >= 0)
            {
                var model = World.Icon(transform, icon, Color.white, h * .72f);
                model.transform.localPosition = new Vector3(-w * .5f + h * .52f, 0, -.019f);
                model.transform.localRotation = Quaternion.identity;
            }

            GameMenus.btns.Add(this);
        }

        public bool IsUsable => isAllowed == null || isAllowed();
        public bool Shown => transform && transform.gameObject.activeInHierarchy;

        /// <summary>Did this fingertip just push the button in?</summary>
        public bool Poke(int i, Vector3 tip)
        {
            var local = transform.InverseTransformPoint(tip);
            if (onSlide != null)
            {
                Follow(local);
                return false;
            }

            bool over = Mathf.Abs(local.x) < width * .5f + .012f && Mathf.Abs(local.y) < height * .5f + .012f;
            if (!over || local.z < -.30f || local.z > .16f)
            {
                front[i] = local.z < -.03f && over;
                fresh[i] = false;
                return false;
            }

            if (fresh[i] && local.z > -.07f)
                return false;
            fresh[i] = false;

            if (local.z < -.035f)
            {
                front[i] = true;
                if (local.z > -.10f)
                    hover = 1;
                return false;
            }

            hover = 1;
            if (front[i])
            {
                front[i] = false;
                return true;
            }

            return false;
        }

        public bool HitByRay(Vector3 offset, Vector3 delta, float max, out float k)
        {
            k = 0;
            var start = transform.InverseTransformPoint(offset);
            var end = transform.InverseTransformDirection(delta);
            if (start.z > -.03f || end.z < .15f)
                return false;
            k = -start.z / end.z;
            var other = start + end * k;
            hitAt = other.x / width + .5f;
            return k < max && Mathf.Abs(other.x) < width * .5f && Mathf.Abs(other.y) < height * .5f;
        }

        public void Press(int hand)
        {
            if (Time.unscaledTime < cooldown)
                return;
            cooldown = Time.unscaledTime + .28f;
            push = 1;
            swingSpeed = 150;
            if (!IsUsable)
            {
                SoundPlayer.PlayUi("deny");
                if (hand >= 0)
                    ControllerInput.Buzz(hand, .3f, .05f);
                return;
            }

            SoundPlayer.PlayUi("click");
            if (hand >= 0)
                ControllerInput.Buzz(hand, .7f, .05f);
            onPress?.Invoke();
        }

        public void Tick(float deltaTime)
        {
            hover = Mathf.MoveTowards(hover, 0, deltaTime * 7);
            push = Mathf.MoveTowards(push, 0, deltaTime * 6);
            if (hangs)
                Swing(deltaTime);
            else
                transform.localPosition = home + rest * (Vector3.forward * (push * (film ? .004f : .014f)) + Vector3.back * (hover * .006f));
            bool l = hover > .25f;
            bool q = !IsUsable;
            if (l != highlighted || q != dimmed)
            {
                highlighted = l;
                dimmed = q;
                renderer.sharedMaterial = Surface(q, l);
                label.color = q ? new Color(.62f, .60f, .58f) : wood ? color : Color.white;
            }

            if (text != null)
            {
                var line = text();
                if (label.text != line)
                    label.text = line;
            }
        }

        public void Color_(Color tint)
        {
            if (tint == color)
                return;
            color = tint;
            highlighted = !highlighted;
        }
    }
}
