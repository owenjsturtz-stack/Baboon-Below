namespace BB
{
    /// <summary>How two headsets agree on a secret while others may listen (Diffie-Hellman on the same curve as the signatures).</summary>
    public static partial class SignatureCheck
    {
        /// <summary>
        /// Both sides get the same 32 bytes when each uses its own secret and the open half of the other one. Somebody who only listens can
        /// not calculate them. Null when the other half is not a real key.
        /// </summary>
        public static byte[] Shared(byte[] seed, byte[] theirs)
        {
            var point = P4();
            if (seed == null || theirs == null || theirs.Length != 32 || !Point(point, theirs))
                return null;
            var result = P4();
            Times(result, point, Scalar(seed), 0);
            var bytes = new byte[32];
            Pack(bytes, 0, result);
            bool isNothing = bytes[0] == 1;
            for (int i = 1; i < bytes.Length; i++)
                isNothing &= bytes[i] == 0;
            return isNothing ? null : Part(Hash(bytes), 0, 32);
        }
    }
}
