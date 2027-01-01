using UnityEngine;

namespace BB
{
    /// <summary>One hand of the player and what it touches.</summary>
    public sealed class TrackedHand
    {
        public readonly int index;
        public readonly float side;
        public Vector3 realPosition;
        public Vector3 position;
        public Vector3 normal = Vector3.up;
        public Vector3 localVel;
        public Vector3 velocity;
        public Vector3 grabAt;
        public Quaternion rotation = Quaternion.identity;
        public bool touch, wasTouching, climb, grip, gripDown, gripUp, trig, trigDown, trigUp;
        public float gripV;
        public float trigV;
        public float touchAt = -9;
        public float highAt = -9;
        public float downSpeed;
        public Collider hitCol;
        Vector3 lastLocal;
        bool hasLast, wasFound;
        /// <summary>Metres. No real arm gets further from one picture to the next.</summary>
        const float LongestStep = .45f;
        /// <summary>True in the frame in which the headset puts this hand to a completely different place.</summary>
        public bool Jumped { get; private set; }
        readonly Vector3[] velocityHistory = new Vector3[4];
        int historyCount;
        public TrackedHand(int i)
        {
            this.index = i;
            side = i == 0 ? -1 : 1;
        }

        public float Speed => localVel.magnitude;

        /// <summary>Forgets how the hand moved until now.</summary>
        public void Forget()
        {
            hasLast = touch = wasTouching = false;
            historyCount = 0;
            for (int k = 0; k < 4; k++)
                velocityHistory[k] = Vector3.zero;
            localVel = velocity = Vector3.zero;
        }

        public Vector3 Forward => rotation * Vector3.forward;

        public void Read(HandInput handInput, float deltaTime, Quaternion rootRot, Vector3 bodyVel)
        {
            bool g = grip ? handInput.grip > .35f : handInput.grip > .55f;
            bool t = trig ? handInput.trig > .35f : handInput.trig > .6f;
            gripDown = g && !grip;
            gripUp = !g && grip;
            trigDown = t && !trig;
            trigUp = !t && trig;
            grip = g;
            trig = t;
            gripV = handInput.grip;
            trigV = handInput.trig;
            var vector = hasLast && deltaTime > 1e-5f ? (handInput.position - lastLocal) / deltaTime : Vector3.zero;
            bool tooFast = vector.sqrMagnitude > 900;
            Jumped = hasLast && (handInput.position - lastLocal).sqrMagnitude > LongestStep * LongestStep || handInput.found && !wasFound;
            wasFound = handInput.found;
            if (Jumped || tooFast)
                vector = Vector3.zero;
            lastLocal = handInput.position;
            hasLast = true;
            velocityHistory[historyCount++ & 3] = vector;
            localVel = rootRot * ((velocityHistory[0] + velocityHistory[1] + velocityHistory[2] + velocityHistory[3]) * .25f);
            velocity = localVel + bodyVel;
            rotation = rootRot * handInput.rotation;
        }
    }
}
