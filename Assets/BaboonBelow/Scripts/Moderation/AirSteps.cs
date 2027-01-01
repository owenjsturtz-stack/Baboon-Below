using UnityEngine;

namespace BB
{
    /// <summary>An owner power: hold a trigger and a glowing step appears under that hand.</summary>
    public static class AirSteps
    {
        static readonly Transform[] steps = new Transform[2];
        static readonly bool[] wasPressed = new bool[2];
        public static void Tick()
        {
            for (int i = 0; i < 2; i++)
            {
                var hand = PlayerMovement.Instance.hands[i];
                bool on = GameOwner.Steps && hand.trig && !GameMenus.HoldsItem(i) && !GameMenus.PanelOpen
                    && DungeonRun.phase != RunPhase.Loading;
                if (on && !wasPressed[i])
                {
                    if (!steps[i])
                    {
                        steps[i] = new GameObject("air step").transform;
                        steps[i].SetParent(GameManager.Instance.transform, false);
                        Helpers.NewBoxCollider(steps[i], Vector3.zero, new Vector3(.42f, .03f, .42f), GameConstants.World, "step");
                        var created = Helpers.NewObject("glow", steps[i], MeshShapes.RoundBox(new Vector3(.21f, .014f, .21f), .012f),
                            AssetLoader.Flat(new Color(.95f, .70f, .16f), .8f));
                        var row = Helpers.NewObject("ring", steps[i], MeshShapes.Disc,
                            new Material(AssetLoader.EffectMaterial("fx_ring", true))).transform;
                        row.localPosition = Vector3.up * .02f;
                        row.localScale = Vector3.one * .62f;
                        row.GetComponent<Renderer>().sharedMaterial.SetColor(ShaderIds.Color, new Color(1, .85f, .4f, .9f));
                    }

                    steps[i].gameObject.SetActive(true);
                    steps[i].position = hand.position + Vector3.down * (PlayerMovement.HandR + .024f);
                    Physics.SyncTransforms();
                    SoundPlayer.Play("rune", hand.position, .35f, 1.6f);
                    VisualEffects.Burst(VisualEffects.T.Glow, hand.position, 5, .8f, .06f, .4f, new Color(1, .85f, .4f));
                }

                wasPressed[i] = on;
                if (!on && steps[i] && steps[i].gameObject.activeSelf)
                {
                    steps[i].gameObject.SetActive(false);
                    Physics.SyncTransforms();
                }
            }
        }
    }
}
