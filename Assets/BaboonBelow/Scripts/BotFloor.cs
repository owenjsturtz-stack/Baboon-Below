using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Robot tests for floors and rooms. Only test builds use this.</summary>
    public static partial class Bot
    {
        /// <summary>One step of a -bb-do script. False when it does not know the step.</summary>
        static bool StepFloor(string a, string[] w, ref Func<bool> ok, ref float max) => false;
        /// <summary>A test of its own, started with a switch from Tests.extra, or null.</summary>
        internal static IEnumerator TestFloor() => null;
    }
}
