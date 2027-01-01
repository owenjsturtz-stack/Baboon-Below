using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>A small wooden plank with a name on it, as long as the name needs.</summary>
    public sealed class NamePlank
    {
        readonly Transform wood;
        readonly TextMeshPro label;
        readonly float height;
        const float ModelWide = .62f;
        const float ModelHigh = .138f;

        /// <summary>The size of the letters is the same as for all other signs: 1 is about 10 cm high.</summary>
        public NamePlank(Transform parent, float letters)
        {
            height = letters * .125f;
            wood = BoardControls.Thing(parent, "plank_button", Vector3.zero, Vector3.one, 1.05f);
            label = GameMenus.Text(parent, "", letters, GameMenus.Cream);
            label.transform.localPosition = new Vector3(0, 0, -.024f);
        }

        /// <summary>Puts the plank behind a text that somebody else writes.</summary>
        public NamePlank(TextMeshPro text)
        {
            label = text;
            wood = BoardControls.Thing(text.transform, "plank_button", new Vector3(0, 0, .024f), Vector3.one, 1.05f);
        }

        /// <summary>Moves plank and name together.</summary>
        public void Place(Vector3 place, Quaternion turn)
        {
            label.transform.localRotation = turn;
            label.transform.localPosition = place + turn * new Vector3(0, 0, -.024f);
            wood.localPosition = place;
            wood.localRotation = turn * Quaternion.Euler(0, 180, 0);
        }

        public void Show(string name)
        {
            label.text = name.ToUpperInvariant();
            Fit();
        }

        /// <summary>Makes the plank fit to the text. Only needed after the text changed.</summary>
        public void Fit()
        {
            label.ForceMeshUpdate();
            float wide = Mathf.Max(.30f, label.preferredWidth + .09f);
            float high = height > 0 ? height : label.preferredHeight + .035f;
            wood.localScale = new Vector3(wide / ModelWide, high / ModelHigh, 1);
        }
    }
}
