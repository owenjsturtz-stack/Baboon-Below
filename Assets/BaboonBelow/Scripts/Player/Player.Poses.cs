using UnityEngine;

namespace BB
{
    /// <summary>Sends the own movement and shows the movement of the others smoothly.</summary>
    public sealed partial class Player
    {
        static Vector3 Flat(Quaternion rotation) => (rotation * Vector3.forward).Flat().normalized;
        /// <summary>Over the internet, somebody who sits still says so only twice a second.</summary>
        bool Moved()
        {
            float now = Time.unscaledTime;
            int mix = ((pack[0] * 31 + pack[1]) * 31 + (int)health) * 8 + (drawn[0] ? 1 : 0) + (drawn[1] ? 2 : 0) + (down ? 4 : 0);
            if (MultiplayerManager.Wide && !TestSettings.glide && now - toldAt < .45f && mix == toldMix
                && (told.head - head).sqrMagnitude < .0001f && (told.leftHand - hand[0]).sqrMagnitude < .0002f
                && (told.rightHand - hand[1]).sqrMagnitude < .0002f && Quaternion.Angle(told.headRotation, headRot) < 2
                && Quaternion.Angle(told.leftRotation, handRot[0]) < 4 && Quaternion.Angle(told.rightRotation, handRot[1]) < 4)
                return false;
            toldMix = mix;
            toldAt = now;
            told = new Pose
            {
                head = head,
                leftHand = hand[0],
                rightHand = hand[1],
                headRotation = headRot,
                leftRotation = handRot[0],
                rightRotation = handRot[1]
            };
            return true;
        }

        public MessageBuffer WritePose(MessageBuffer message)
        {
            var glide = TestSettings.Glide(head);
            message.Short((int)(Time.unscaledTimeAsDouble * 1000 % 65536)).Vector(glide).Turn(headRot);
            for (int i = 0; i < 2; i++)
            {
                int width = pack[i] & 0x7FFFF | (drawn[i] ? 1 << 23 : 0) | (down ? 1 << 22 : 0);
                message.Near(hand[i] - head).Turn(handRot[i])
                    .Byte(Mathf.RoundToInt(Mathf.Clamp01(grip[i]) * 15) | Mathf.RoundToInt(Mathf.Clamp01(trig[i]) * 15) << 4).Short(width)
                    .Byte(width >> 16);
            }

            return message.Short((int)health).Short((int)maxHp);
        }

        public void ReadPose(MessageBuffer message)
        {
            float now = Time.unscaledTime;
            lastSeen = now;
            int ms = message.Short() & 0xFFFF;
            int direction = (short)(ushort)(ms - lastMs);
            if (hasPose && direction <= 0 && direction > -3000)
                return;
            var pose = new Pose { head = message.Vector(), headRotation = message.Turn() };
            pose.leftHand = pose.rightHand = pose.head;
            for (int i = 0; i < 2; i++)
            {
                var place = pose.head + message.Near();
                var rotation = message.Turn();
                if (i == 0)
                {
                    pose.leftHand = place;
                    pose.leftRotation = rotation;
                }
                else
                {
                    pose.rightHand = place;
                    pose.rightRotation = rotation;
                }

                int g = message.Byte();
                grip[i] = (g & 15) / 15f;
                trig[i] = (g >> 4) / 15f;
                int width = message.Short() & 0xFFFF;
                width |= message.Byte() << 16;
                pack[i] = width & 0x7FFFF;
                drawn[i] = (width & 1 << 23) != 0;
                down = (width & 1 << 22) != 0;
            }

            health = message.Short();
            maxHp = message.Short();
            lastMs = ms;
            if (!hasPose || direction <= 0 || direction > 2500)
            {
                hasPose = true;
                pasts = 0;
                stamp = 0;
                shift = now;
                gap = 1 / 15f;
                late = .02f;
                delay = .08f;
            }
            else
            {
                stamp += direction / 1000f;
                if (direction < 220)
                    gap = Mathf.Lerp(gap, direction / 1000f, .1f);
                float off = now - stamp;
                shift = off < shift ? off : Mathf.Min(off, shift + direction * .00002f);
                float length = off - shift;
                late = length > late ? Mathf.Lerp(late, length, .5f) : Mathf.Max(length, late * (1 - Mathf.Min(direction, 300) * .0003f));
            }

            pose.time = stamp;
            if (pasts == past.Length)
            {
                System.Array.Copy(past, 1, past, 0, pasts - 1);
                pasts--;
            }

            past[pasts++] = pose;
        }

        /// <summary>
        /// Messages do not arrive evenly. So we show the others a tiny moment late, exactly between two messages, and they move
        /// smoothly. How late depends on how unevenly the messages come: about a tenth of a second over the internet.
        /// </summary>
        void Replay()
        {
            if (pasts == 0)
                return;
            float now = Time.unscaledTime;
            delay = Mathf.MoveTowards(delay, Mathf.Clamp(gap + late + .006f, .03f, .4f), Time.unscaledDeltaTime * .12f);
            float t = now - shift - delay;
            int i = pasts - 1;
            while (i > 0 && past[i].time > t)
                i--;
            var pose = past[i];
            var b = i + 1 < pasts ? past[i + 1] : pose;
            float progress = b.time > pose.time ? Mathf.Clamp01((t - pose.time) / (b.time - pose.time)) : 0;
            if (i == pasts - 1 && i > 0 && t > pose.time && (pose.head - past[i - 1].head).sqrMagnitude < 1)
            {
                b = pose;
                pose = past[i - 1];
                progress = b.time > pose.time ? 1 + Mathf.Min(t - b.time, .05f) / (b.time - pose.time) : 1;
            }

            if ((b.head - pose.head).sqrMagnitude > 9)
                progress = progress < 1 ? 0 : 1;
            head = Between(i, pose.head, b.head, progress, 0);
            headRot = Quaternion.SlerpUnclamped(pose.headRotation, b.headRotation, progress);
            hand[0] = Between(i, pose.leftHand, b.leftHand, progress, 1);
            hand[1] = Between(i, pose.rightHand, b.rightHand, progress, 2);
            handRot[0] = Quaternion.SlerpUnclamped(pose.leftRotation, b.leftRotation, progress);
            handRot[1] = Quaternion.SlerpUnclamped(pose.rightRotation, b.rightRotation, progress);
        }

        static Vector3 PointOf(in Pose pose, int width) => width == 0 ? pose.head : width == 1 ? pose.leftHand : pose.rightHand;
        /// <summary>A swing is a curve and not a line of straight pieces, so the neighbours decide in which direction it passes each point.</summary>
        Vector3 Between(int i, Vector3 start, Vector3 end, float progress, int width)
        {
            if (progress <= 0 || progress >= 1 || i + 1 >= pasts)
                return Vector3.LerpUnclamped(start, end, progress);
            float distance = past[i + 1].time - past[i].time;
            if (distance > .25f || distance <= 0)
                return Vector3.Lerp(start, end, progress);
            var line = (end - start) / distance;
            Vector3 Way(int count)
            {
                if (count < 1 || count + 1 >= pasts)
                    return line;
                float q = past[count + 1].time - past[count - 1].time;
                if (q > .5f || q <= 0)
                    return line;
                var vector = (PointOf(past[count + 1], width) - PointOf(past[count - 1], width)) / q;
                return vector.sqrMagnitude > 900 ? line : vector;
            }

            float k2 = progress * progress;
            float k3 = k2 * progress;
            return start * (2 * k3 - 3 * k2 + 1) + Way(i) * ((k3 - 2 * k2 + progress) * distance) + end * (3 * k2 - 2 * k3)
                + Way(i + 1) * ((k3 - k2) * distance);
        }

    }
}
