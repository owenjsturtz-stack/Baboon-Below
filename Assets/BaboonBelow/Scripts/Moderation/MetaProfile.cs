using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace BB
{
    /// <summary>
    /// The Meta account that is playing on this headset. A Quest gives every account its own secret number for our game. The number stays the
    /// same when the game gets updated or installed again, and another account on the same headset has a different one. It never leaves the
    /// headset: the game only uses it to lock and unlock the rights of the owner and of the moderators.
    /// </summary>
    public static class MetaProfile
    {
        /// <summary>Makes guessing slow. It runs in the background and only for the owner and for moderators.</summary>
        const int Rounds = 60000;
        static Task<byte[]> making;
        static string Number => TestSettings.device ?? SystemInfo.deviceUniqueIdentifier;

        /// <summary>A PC has no Meta account. There the rights only lie in the save folder.</summary>
        public static bool Exists => (Application.platform == RuntimePlatform.Android || TestSettings.device != null) && BanList.Device != "";

        /// <summary>The key that only this account on this headset has. Null while it is still being calculated.</summary>
        public static byte[] Secret
        {
            get
            {
                if (making == null && Exists)
                {
                    string number = Number;
                    making = Task.Run(() => Stretch(number));
                }

                return making != null && making.IsCompleted && !making.IsFaulted ? making.Result : null;
            }
        }

        static byte[] Stretch(string number)
        {
            var key = Encoding.UTF8.GetBytes(number);
            var hash = SignatureCheck.Hash(Encoding.UTF8.GetBytes("Baboon Below profile 1|"), key);
            for (int i = 0; i < Rounds; i++)
                hash = SignatureCheck.Hash(hash, key);
            var secret = new byte[32];
            Buffer.BlockCopy(hash, 0, secret, 0, 32);
            return secret;
        }
    }
}
