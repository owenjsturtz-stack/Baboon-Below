using System;
using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>The things on a wooden board that you can move: sliders with a brass knob, switches, and planks that show a choice.</summary>
    public static class BoardControls
    {
        static readonly Color onColor = new Color(.64f, 1, .46f);
        static readonly Color offColor = new Color(.80f, .74f, .66f);
        const float NameLeft = -.425f;
        const float RailMiddle = .09f;
        const float RailWide = .35f;
        const float SwitchMiddle = -.025f;
        const float SwitchStep = .056f;

        /// <summary>A model out of the box of carved things, in even light, with its front to the reader.</summary>
        public static Transform Thing(Transform board, string mesh, Vector3 place, Vector3 size, float bright = 1)
        {
            var thing = Helpers.NewObject(mesh, board, AssetLoader.Mesh(mesh), AssetLoader.Carved(AssetLoader.KitOf(mesh), bright)).transform;
            thing.localPosition = place;
            thing.localRotation = Quaternion.Euler(0, 180, 0);
            thing.localScale = size;
            return thing;
        }

        static void Name(Transform board, float y, string name)
        {
            var label = PushButton.Carve(board, name, new Vector2(.34f, .07f), .46f, GameMenus.Cream, TextAlignmentOptions.Left);
            label.rectTransform.pivot = new Vector2(0, .5f);
            label.transform.localPosition = new Vector3(NameLeft, y, -.004f);
        }

        static TextMeshPro Value(Transform board, float x, float y, string text, Color color)
        {
            var label = PushButton.Carve(board, text, new Vector2(.12f, .07f), .46f, color);
            label.transform.localPosition = new Vector3(x, y, -.004f);
            return label;
        }

        static void EachFrame(Transform thing, Action<float> tick) => GameMenus.Add(new Interactable { transform = thing, radius = .01f, tick = tick });

        /// <summary>A rail with a knob. The value goes from 0 to 1 and moves in small steps.</summary>
        public static void Slider(Transform board, float y, string name, Func<float> get, Action<float> set, Func<string> text, int steps = 20)
        {
            Name(board, y, name);
            var rail = Thing(board, "slider_rail", new Vector3(RailMiddle, y, .004f), new Vector3(RailWide / .58f, .80f, .9f));
            var button = new PushButton(rail.gameObject, board.rotation, new Vector2(RailWide, .062f), .012f, "", .1f, Color.white, null);
            button.onSlide = at =>
            {
                float value = Mathf.Round(at * steps) / steps;
                if (Mathf.Approximately(value, get()))
                    return;
                set(value);
                SaveSystem.Dirty();
                SoundPlayer.PlayUi("tick", .35f);
            };
            var knob = Thing(board, "slider_knob", new Vector3(RailMiddle, y, .002f), Vector3.one * .84f);
            var number = Value(board, .36f, y, "", GameMenus.Cream);
            float at = get();
            float shown = -1;
            EachFrame(knob, deltaTime =>
            {
                float value = Mathf.Clamp01(get());
                at = Mathf.Lerp(at, value, Helpers.Damp(22, deltaTime));
                knob.localPosition = new Vector3(RailMiddle + (at - .5f) * (RailWide - .05f), y, .002f - button.hover * .003f);
                if (value == shown)
                    return;
                shown = value;
                number.text = text();
            });
        }

        /// <summary>A switch with a brass knob on the left for OFF, and a green one on the right for ON.</summary>
        public static void Switch(Transform board, float y, string name, Func<bool> get, Action<bool> set)
        {
            Name(board, y, name);
            var slot = Thing(board, "toggle_slot", new Vector3(SwitchMiddle, y, .002f), new Vector3(.66f, .74f, .8f));
            var button = new PushButton(slot.gameObject, board.rotation, new Vector2(.16f, .072f), .012f, "", .1f, Color.white, () =>
            {
                set(!get());
                SaveSystem.Dirty();
            });
            var brass = Thing(board, "toggle_off", new Vector3(SwitchMiddle, y, -.002f), Vector3.one * .66f);
            var green = Thing(board, "toggle_on", new Vector3(SwitchMiddle, y, -.002f), Vector3.one * .66f);
            var word = Value(board, .115f, y, "", offColor);
            float at = get() ? 1 : 0;
            bool shown = !get();
            EachFrame(slot, deltaTime =>
            {
                bool on = get();
                at = Mathf.MoveTowards(at, on ? 1 : 0, deltaTime * 8);
                var place = new Vector3(SwitchMiddle + (at - .5f) * SwitchStep, y, -.002f - button.hover * .003f);
                brass.localPosition = place;
                green.localPosition = place;
                if (on == shown)
                    return;
                shown = on;
                brass.gameObject.SetActive(!on);
                green.gameObject.SetActive(on);
                word.text = on ? "ON" : "OFF";
                word.color = on ? onColor : offColor;
            });
        }

        /// <summary>A plank that shows what is chosen. Every push takes the next one.</summary>
        public static PushButton Choice(Transform board, float y, string name, Func<string> text, Action next)
        {
            Name(board, y, name);
            return new PushButton(board, new Vector3(.14f, y, -.010f), .36f, .062f, text(), GameMenus.Wood, () =>
            {
                next();
                SaveSystem.Dirty();
            }, .34f) { text = text };
        }

        /// <summary>An iron lantern on a chain, next to a board.</summary>
        public static void Lantern(Transform board, Vector3 hook)
        {
            Thing(board, "chain_heavy", hook + Vector3.down * .15f, new Vector3(.16f, .075f, .16f));
            Thing(board, "lantern_old", hook + Vector3.down * .145f, Vector3.one * .62f, 1.1f);
            var glow = Helpers.NewObject("glow", board, MeshShapes.Quad, AssetLoader.EffectMaterial("fx_glow")).transform;
            glow.localPosition = hook + new Vector3(0, -.25f, -.05f);
            glow.localScale = Vector3.one * .34f;
            glow.GetComponent<MeshRenderer>().sharedMaterial = LanternGlow;
        }

        static Material lanternGlow;
        static Material LanternGlow
        {
            get
            {
                if (!lanternGlow)
                {
                    lanternGlow = new Material(AssetLoader.EffectMaterial("fx_glow"));
                    lanternGlow.SetColor(ShaderIds.Color, new Color(1, .62f, .24f, .34f));
                }

                return lanternGlow;
            }
        }
    }
}
