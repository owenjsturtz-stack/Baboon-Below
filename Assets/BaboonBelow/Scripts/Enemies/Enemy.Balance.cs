using UnityEngine;

namespace BB
{
    /// <summary>How monsters react to a hit. A light one makes them twitch, a heavy one stops their attack, and several heavy ones make them dizzy.</summary>
    public abstract partial class Enemy
    {
        /// <summary>Marks the stun that means "dizzy". It travels to the other headsets as the step of the state.</summary>
        const int DizzyStep = 5;
        const float DizzyTime = 1.9f;
        const float LostByHeavyHit = .20f;
        const float LostByKnock = .10f;
        const float LostByThrow = .28f;
        const float LostBySlam = .45f;
        const float RestTime = 2.5f;
        const float ComesBackPerSecond = .35f;
        const float LightHitStop = .05f;
        const float HeavyHitStop = .09f;
        const float TrembleSize = .035f;
        float balance = 1;
        float balanceLostAt;
        float dizzyAgainAt;
        Vector3 trembleWay;

        /// <summary>Dizzy monsters can not attack, and every hit does much more damage.</summary>
        public bool Dizzy => state == EnemyState.Stun && step == DizzyStep;

        /// <summary>Host only: takes balance away. True when the monster got dizzy from this hit.</summary>
        bool LosesBalance(HitInfo hit)
        {
            if (Boss || !hit.heavy && !hit.thrown && !hit.slam || Time.time < dizzyAgainAt)
                return false;
            float rested = Mathf.Max(0, Time.time - balanceLostAt - RestTime) * ComesBackPerSecond;
            float lost = hit.slam ? LostBySlam : hit.thrown ? LostByThrow : LostByHeavyHit + LostByKnock * Mathf.Min(hit.knock, 4) * .5f;
            float strength = Mathf.Sqrt(type.weight) * (elite == EliteKind.Giant ? 1.5f : 1);
            balance = Mathf.Min(1, balance + rested) - lost / Mathf.Max(.7f, strength);
            balanceLostAt = Time.time;
            if (balance > 0)
                return false;
            balance = 1;
            dizzyAgainAt = Time.time + DizzyTime + 3;
            if (GameManager.testing)
                Debug.Log("[BB] dizzy: " + kind);
            return true;
        }

        /// <summary>Everybody sees and hears that a monster is dizzy.</summary>
        void ShowDizzy()
        {
            SoundPlayer.Play("stun", Center, .9f, .8f);
            VisualEffects.Number(Center + Vector3.up * (type.height * .5f * scale + .15f), "DIZZY!", new Color(1, .95f, .4f), 1.15f);
            VisualEffects.Burst(VisualEffects.T.Star, Center + Vector3.up * .2f, 7, 1.6f, .16f, .6f, new Color(1, .95f, .4f));
        }

        /// <summary>Only the picture of the monster shakes for a moment. The game never stops, because that feels bad in a headset.</summary>
        void StartTremble(Vector3 direction, bool heavy)
        {
            hitStop = Mathf.Max(hitStop, heavy ? HeavyHitStop : LightHitStop);
            var side = Vector3.Cross(Vector3.up, direction.Flat());
            trembleWay = side.sqrMagnitude > .001f ? side.normalized : Vector3.right;
        }

        /// <summary>How far a blow pushes the body over, in degrees, and how fast it gets up again.</summary>
        const float FallBackAngle = 27;
        Vector3 fallAxis = Vector3.right;
        float fallBack;

        void StartFallBack(Vector3 direction, float amount, bool heavy)
        {
            var way = direction.Flat();
            if (Boss || way.sqrMagnitude < .01f)
                return;
            fallAxis = Vector3.Cross(Vector3.up, way.normalized);
            fallBack = Mathf.Min(1, Mathf.Max(fallBack, (heavy ? 1 : .45f + .55f * amount) / Mathf.Max(1, type.weight)));
        }

        Quaternion FallBack(float deltaTime)
        {
            if (fallBack <= 0)
                return Quaternion.identity;
            // a stunned monster stays bent, all others straighten up quickly
            fallBack = Mathf.MoveTowards(fallBack, state == EnemyState.Stun ? .35f : 0, deltaTime * (hitStop > 0 ? 0 : 2.9f));
            return Quaternion.AngleAxis(FallBackAngle * fallBack * (2 - fallBack), fallAxis);
        }

        Vector3 Tremble => hitStop <= 0 || Boss ? Vector3.zero
            : trembleWay * (Mathf.Sin(Time.time * 157) * TrembleSize * Mathf.Min(1, hitStop / LightHitStop));
    }
}
