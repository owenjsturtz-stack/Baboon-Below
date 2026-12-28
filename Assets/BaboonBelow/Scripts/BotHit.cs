using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Robot tests for hitboxes. Only test builds use this.</summary>
    public static partial class Bot
    {
        /// <summary>One step of a -bb-do script. False when it does not know the step.</summary>
        static bool StepHit(string a, string[] w, ref Func<bool> ok, ref float max) => false;
        /// <summary>A test of its own, started with a switch from Tests.extra, or null.</summary>
        internal static IEnumerator TestHit() => Tests.extra.ContainsKey("-bb-duel") ? Duel() : null;
        /// <summary>Every monster attacks a player who stands still. Counts its attacks, how often the old ball would have hit and how often its body really does.</summary>
        static IEnumerator Duel()
        {
            yield return new WaitForSeconds(2); Main.cheatGod = true; var home = new Vector3(0, 0, .6f);
            for (int k = 0; k < EDef.All.Length; k++)
            {
                var kd = (EK)k; if (kd == EK.Dummy) continue; Tests.bites.Clear(); Tests.balls.Clear(); Rig.I.Teleport(home, 0); Enemy.Spawn(kd, home + Vector3.forward * (EDef.IsBoss(kd) ? 4 : 2.6f) + Vector3.up * (EDef.All[k].fly ? .8f : 0), 180, El.None, 1, 1); yield return null;
                var e = Enemy.All.Find(x => x.kind == kd); int acts = 0; var last = ES.Spawn; float near = 99, t = 0; while (t < 16) { t += Time.deltaTime; if (e == null || e.dead) e = Enemy.All.Find(x => x.kind == kd && !x.dead); if (e != null) { if (e.state == ES.Act && last != ES.Act) acts++; last = e.state; near = Mathf.Min(near, (e.pos - Rig.I.Feet).Flat().magnitude); } if ((Rig.I.Feet - home).Flat().magnitude > .3f) Rig.I.Teleport(home, 0); yield return null; }
                Tests.Say("DUEL " + kd + ": attacks " + acts + ", old hits " + Tests.balls.Count + ", real hits " + Tests.bites.Count + ", closest " + near.ToString("0.00") + " m"); foreach (var x in Enemy.All.ToArray()) if (x.kind != EK.Dummy) x.Vanish(); Proj.ClearAll(); yield return new WaitForSeconds(.3f);
            }
            Tests.Report("duel done"); Tests.Quit();
        }
    }
}
