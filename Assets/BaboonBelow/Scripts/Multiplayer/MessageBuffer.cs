using System;
using System.Text;
using UnityEngine;

namespace BB
{
    /// <summary>A small box of bytes for messages.</summary>
    public sealed class MessageBuffer
    {
        public byte[] data = new byte[256];
        public int length, readPosition;
        void Room(int k)
        {
            if (length + k > data.Length)
                Array.Resize(ref data, Math.Max(data.Length * 2, length + k));
        }

        public MessageBuffer Byte(int value)
        {
            Room(1);
            data[length++] = (byte)value;
            return this;
        }

        public MessageBuffer Byte(bool v) => Byte(v ? 1 : 0);
        public MessageBuffer Short(int value)
        {
            Room(2);
            data[length++] = (byte)value;
            data[length++] = (byte)(value >> 8);
            return this;
        }

        public MessageBuffer Int(int value)
        {
            Room(4);
            data[length++] = (byte)value;
            data[length++] = (byte)(value >> 8);
            data[length++] = (byte)(value >> 16);
            data[length++] = (byte)(value >> 24);
            return this;
        }

        public MessageBuffer Float(float value) => Int(BitConverter.SingleToInt32Bits(value));
        public MessageBuffer Vector(Vector3 vector)
        {
            Short(Quantize(vector.x));
            Short(Quantize(vector.y));
            return Short(Quantize(vector.z));
        }

        static int Quantize(float forward) => Mathf.Clamp(Mathf.RoundToInt(forward * 128), -32768, 32767);
        static int TenBits(float forward, float max) => Mathf.Clamp(Mathf.RoundToInt((forward / max * .5f + .5f) * 1023), 0, 1023);
        static float TenBits(int value, float max) => ((value & 1023) / 1023f - .5f) * 2 * max;
        /// <summary>Something close by, exact to three millimeters, in four bytes.</summary>
        public MessageBuffer Near(Vector3 vector) =>
            Int(TenBits(vector.x, 1.6f) | TenBits(vector.y, 1.6f) << 10 | TenBits(vector.z, 1.6f) << 20);
        public Vector3 Near()
        {
            int k = Int();
            return new Vector3(TenBits(k, 1.6f), TenBits(k >> 10, 1.6f), TenBits(k >> 20, 1.6f));
        }

        /// <summary>A turn in four bytes: the largest of the four numbers follows from the other three.</summary>
        public MessageBuffer Turn(Quaternion rotation)
        {
            int m = 0;
            for (int i = 1; i < 4; i++)
            {
                if (Mathf.Abs(rotation[i]) > Mathf.Abs(rotation[m]))
                    m = i;
            }

            float s = rotation[m] < 0 ? -1 : 1;
            int k = m << 30;
            int o = 0;
            for (int i = 0; i < 4; i++)
            {
                if (i != m)
                {
                    k |= TenBits(rotation[i] * s, .7072f) << o;
                    o += 10;
                }
            }

            return Int(k);
        }

        public Quaternion Turn()
        {
            int k = Int();
            int m = k >> 30 & 3;
            int o = 0;
            var rotation = new Quaternion(0, 0, 0, 0);
            float a = 0;
            for (int i = 0; i < 4; i++)
            {
                if (i != m)
                {
                    float forward = TenBits(k >> o, .7072f);
                    rotation[i] = forward;
                    a += forward * forward;
                    o += 10;
                }
            }

            rotation[m] = Mathf.Sqrt(Mathf.Max(0, 1 - a));
            return rotation.normalized;
        }

        public MessageBuffer Rotation(Quaternion rotation)
        {
            if (rotation.w < 0)
            {
                rotation.x = -rotation.x;
                rotation.y = -rotation.y;
                rotation.z = -rotation.z;
            }

            Short(Mathf.RoundToInt(rotation.x * 32000));
            Short(Mathf.RoundToInt(rotation.y * 32000));
            return Short(Mathf.RoundToInt(rotation.z * 32000));
        }

        public MessageBuffer Text(string text)
        {
            var bytes = Encoding.UTF8.GetBytes(text ?? "");
            int k = Mathf.Min(bytes.Length, 200);
            Byte(k);
            Room(k);
            Array.Copy(bytes, 0, data, length, k);
            length += k;
            return this;
        }

        public int Byte() => readPosition < length ? data[readPosition++] : 0;
        public bool Bool() => Byte() != 0;
        public int Short()
        {
            int a = Byte();
            return (short)(a | Byte() << 8);
        }

        public int Int()
        {
            int a = Byte();
            int b = Byte();
            int c = Byte();
            return a | b << 8 | c << 16 | Byte() << 24;
        }

        public float Float() => BitConverter.Int32BitsToSingle(Int());
        public Vector3 Vector()
        {
            float x = Short() / 128f;
            float y = Short() / 128f;
            return new Vector3(x, y, Short() / 128f);
        }

        public Quaternion Rotation()
        {
            float x = Short() / 32000f;
            float y = Short() / 32000f;
            float z = Short() / 32000f;
            return new Quaternion(x, y, z, Mathf.Sqrt(Mathf.Max(0, 1 - x * x - y * y - z * z))).normalized;
        }

        public string Text()
        {
            int k = Byte();
            if (readPosition + k > length)
                k = Math.Max(0, length - readPosition);
            var text = Encoding.UTF8.GetString(data, readPosition, k);
            readPosition += k;
            return text;
        }

        public void RawBytes(byte[] source, int o, int k)
        {
            Room(k);
            Array.Copy(source, o, data, length, k);
            length += k;
        }

        public byte[] Slice(int k)
        {
            k = Mathf.Clamp(k, 0, length - readPosition);
            var source = new byte[k];
            Array.Copy(data, readPosition, source, 0, k);
            readPosition += k;
            return source;
        }

        public bool AtEnd => readPosition >= length;
    }
}
