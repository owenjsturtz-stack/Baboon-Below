using UnityEngine;

namespace BB
{
    /// <summary>Moves all running effects and clears them away.</summary>
    public static partial class VisualEffects
    {
        public static void Tick(float deltaTime)
        {
            SwingRibbon.TickAll();
            for (int i = pops.Count - 1; i >= 0; i--)
            {
                var pop = pops[i];
                pop.time += deltaTime;
                if (pop.time >= pop.life)
                {
                    pop.gameObject.SetActive(false);
                    free[pop.gameObject.name].Push(pop);
                    pops.RemoveAt(i);
                }
                else
                {
                    Place(pop);
                }
            }

            var cam = PlayerMovement.Instance.head;
            for (int i = nums.Count - 1; i >= 0; i--)
            {
                var num = nums[i];
                num.time += deltaTime;
                if (num.time > .85f)
                {
                    num.label.gameObject.SetActive(false);
                    freeNum.Push(num);
                    nums.RemoveAt(i);
                    continue;
                }

                num.velocity.y -= 3.6f * deltaTime;
                num.position += num.velocity * deltaTime;
                var delta = num.position - cam;
                float length = Mathf.Max(.15f, delta.magnitude);
                float pull = Mathf.Min(.25f, length * .3f);
                float s = num.size * Mathf.Clamp((length - pull) * .37f, .06f, 2.6f) * (num.time < .12f ? Helpers.OutBack(num.time / .12f)
                    : 1) * (num.time > .6f ? 1 - (num.time - .6f) / .25f : 1);
                num.label.transform.SetPositionAndRotation(num.position - delta / length * pull, Quaternion.LookRotation(delta));
                num.label.transform.localScale = Vector3.one * s;
            }

            foreach (var chunk in chunks)
            {
                for (int i = chunk.bits.Count - 1; i >= 0; i--)
                {
                    var bit = chunk.bits[i];
                    bit.time -= deltaTime;
                    if (bit.time <= 0)
                    {
                        chunk.bits[i] = chunk.bits[chunk.bits.Count - 1];
                        chunk.bits.RemoveAt(chunk.bits.Count - 1);
                        continue;
                    }

                    bit.velocity.y -= 11 * deltaTime;
                    bit.position += bit.velocity * deltaTime;
                    if (bit.position.y < .04f && bit.velocity.y < 0)
                    {
                        bit.position.y = .04f;
                        bit.velocity = new Vector3(bit.velocity.x * .55f, -bit.velocity.y * .32f, bit.velocity.z * .55f);
                        bit.spin *= .5f;
                    }

                    bit.rotation = Quaternion.Euler(bit.spin * deltaTime) * bit.rotation;
                    chunk.bits[i] = bit;
                }

                if (chunk.bits.Count == 0)
                    continue;
                for (int i = 0; i < chunk.bits.Count; i++)
                {
                    var bit = chunk.bits[i];
                    chunk.matrices[i] = Matrix4x4.TRS(bit.position, bit.rotation, Vector3.one * (bit.size * Mathf.Min(1, bit.time * 3)));
                }

                if (!AssetLoader.Draws)
                    continue;
                var renderParams = new RenderParams(chunk.material) { worldBounds = new Bounds(cam, Vector3.one * 60) };
                Graphics.RenderMeshInstanced(renderParams, chunk.mesh, 0, chunk.matrices, chunk.bits.Count);
            }
        }

        public static void ClearAll()
        {
            SwingRibbon.ForgetAll();
            foreach (var chunk in chunks)
                chunk.bits.Clear();
            for (int i = pops.Count - 1; i >= 0; i--)
            {
                pops[i].gameObject.SetActive(false);
                free[pops[i].gameObject.name].Push(pops[i]);
            }

            pops.Clear();
            foreach (var num in nums)
            {
                num.label.gameObject.SetActive(false);
                freeNum.Push(num);
            }

            nums.Clear();
            foreach (var system in systems)
            {
                if (system)
                    system.Clear();
            }
        }
    }
}
