using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>Buttons made of carved planks. They can hang on ropes and swing, or be a slider that follows the finger.</summary>
    public sealed partial class PushButton
    {
        /// <summary>A slider: gets a number from 0 to 1 while a finger or the pointer moves along.</summary>
        public Action<float> onSlide;
        static readonly Dictionary<(Material, int), Material> shades = new Dictionary<(Material, int), Material>();
        readonly Material wood;
        readonly bool hangs;
        readonly Quaternion rest = Quaternion.identity;
        float swing, swingSpeed;
        /// <summary>Where the pointer touches, counted from the left edge (0) to the right edge (1).</summary>
        float hitAt;

        /// <summary>Makes a button out of a thing that is already there. The turn looks away from the reader, like the turn of all signs.</summary>
        public PushButton(GameObject thing, Quaternion turn, Vector2 size, float front, string text, float letters, Color paint, Action action, bool hangs = false)
        {
            width = size.x;
            height = size.y;
            onPress = action;
            color = paint;
            this.hangs = hangs;
            transform = new GameObject("plank button").transform;
            transform.SetParent(thing.transform.parent, false);
            transform.SetPositionAndRotation(thing.transform.position, turn);
            thing.transform.SetParent(transform, true);
            home = transform.localPosition;
            rest = transform.localRotation;
            renderer = thing.GetComponent<MeshRenderer>();
            wood = renderer.sharedMaterial;
            label = Carve(transform, text, new Vector2(width * .88f, height * .78f), letters, paint);
            label.transform.localPosition = new Vector3(0, 0, -front);
            GameMenus.btns.Add(this);
        }

        /// <summary>Painted letters as big as they fit on a piece of wood.</summary>
        public static TextMeshPro Carve(Transform parent, string line, Vector2 space, float biggest, Color paint, TextAlignmentOptions side = TextAlignmentOptions.Center)
        {
            var text = GameMenus.Text(parent, line, biggest, paint, space.x, side);
            text.rectTransform.sizeDelta = space;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.fontSizeMin = biggest * .35f;
            text.fontSizeMax = biggest;
            text.enableAutoSizing = true;
            return text;
        }

        /// <summary>The wood of this button: a little brighter under the hand, and dull when it can not be used.</summary>
        Material Surface(bool dull, bool bright)
        {
            if (!wood)
                return AssetLoader.Painted(dull ? new Color(.30f, .28f, .28f) : bright ? Color.Lerp(color, Color.white, .24f) : color);
            return dull ? Shade(wood, 50) : bright ? Shade(wood, 145) : wood;
        }

        static Material Shade(Material from, int percent)
        {
            if (shades.TryGetValue((from, percent), out var material) && material)
                return material;
            material = new Material(from);
            int property = from.HasProperty(ShaderIds.Mul) ? ShaderIds.Mul : ShaderIds.Tint;
            var now = from.GetColor(property).linear * (percent / 100f);
            material.SetColor(property, now.gamma);
            return shades[(from, percent)] = material;
        }

        /// <summary>A finger that touches a slider moves it.</summary>
        bool Follow(Vector3 local)
        {
            if (Mathf.Abs(local.x) > width * .5f + .03f || Mathf.Abs(local.y) > height * .5f + .015f || local.z < -.05f || local.z > .12f)
                return false;
            hover = 1;
            SlideTo(local.x / width + .5f);
            return true;
        }

        /// <summary>The pointer or the mouse pulls the slider to where it points.</summary>
        public void Drag(int hand)
        {
            SlideTo(hitAt);
            if (hand >= 0)
                hover = 1;
        }

        void SlideTo(float at)
        {
            if (IsUsable)
                onSlide(Mathf.Clamp01(at));
        }

        /// <summary>A plank on ropes gives way to the hand and swings until it is quiet again.</summary>
        void Swing(float deltaTime)
        {
            swingSpeed += (-swing * 110 - swingSpeed * 3.4f) * deltaTime;
            swing = Mathf.Clamp(swing + swingSpeed * deltaTime, -24, 24);
            var turn = rest * Quaternion.Euler(-swing, 0, 0);
            var top = rest * new Vector3(0, height * .9f, 0);
            transform.localRotation = turn;
            transform.localPosition = home + top - turn * new Vector3(0, height * .9f, 0);
        }
    }
}
