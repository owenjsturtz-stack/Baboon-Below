using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

namespace BB
{
    /// <summary>Talks with the games of friends.</summary>
    public static partial class FriendsManager
    {
        // ---------- the only part that knows about Wi-Fi
        static bool Open()
        {
            if (mail != null)
                return true;
            if (Time.unscaledTime < openAt)
                return false;
            openAt = Time.unscaledTime + 8;
            if (Application.platform == RuntimePlatform.Android)
            {
                try
                {
                    using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var androidJavaObject = up.GetStatic<AndroidJavaObject>("currentActivity"))
                    using (var wifi = androidJavaObject.Call<AndroidJavaObject>("getApplicationContext")
                        .Call<AndroidJavaObject>("getSystemService", "wifi"))
                    {
                        mlock = wifi.Call<AndroidJavaObject>("createMulticastLock", "baboon");
                        mlock.Call("setReferenceCounted", false);
                        mlock.Call("acquire");
                    }
                }
                catch (Exception error)
                {
                    Debug.Log("Wi-Fi search is limited: " + error.Message);
                }
            }

            try
            {
                listener = new UdpClient();
                listener.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                listener.Client.Bind(new IPEndPoint(IPAddress.Any, MultiplayerManager.FindPort));
                listener.Client.Blocking = false;
            }
            catch (Exception error)
            {
                Debug.Log("Cannot listen for friends: " + error.Message);
                listener = null;
            }

            try
            {
                mail = new UdpClient(0) { EnableBroadcast = true };
                mail.Client.Blocking = false;
            }
            catch (Exception error)
            {
                Debug.Log("Cannot talk to friends: " + error.Message);
                mail = null;
            }

            return mail != null;
        }

        public static void Close()
        {
            try
            {
                listener?.Close();
                mail?.Close();
                if (mlock != null)
                    mlock.Call("release");
            }
            catch
            {
            }

            listener = mail = null;
            mlock = null;
            seen.Clear();
            outbox.Clear();
            invited.Clear();
            inviter = null;
            openAt = 0;
            ForgetNotes();
        }

        static void Send(string text, IPEndPoint iPEndPoint)
        {
            if (iPEndPoint == null)
            {
                if (MultiplayerManager.Online)
                    MultiplayerManager.Others(MultiplayerManager.Begin(GameEvent.Mail).Text(text));
                return;
            }

            if (mail == null)
                return;
            try
            {
                var data = Encoding.UTF8.GetBytes(text);
                mail.Send(data, data.Length, iPEndPoint);
            }
            catch
            {
            }
        }

        static void Hear(UdpClient udpClient)
        {
            if (udpClient == null)
                return;
            for (int count = 0; count < 40; count++)
            {
                byte[] data;
                var address = new IPEndPoint(IPAddress.Any, 0);
                try
                {
                    if (udpClient.Available <= 0)
                        return;
                    data = udpClient.Receive(ref address);
                }
                catch
                {
                    return;
                }

                if (data.Length > 700)
                    continue;
                try
                {
                    OnMessage(Encoding.UTF8.GetString(data).Split('|'), address);
                }
                catch (Exception error)
                {
                    Debug.Log("Odd message ignored: " + error.Message);
                }
            }
        }

        // ---------- each frame
        public static void Soon()
        {
            next = 0;
        }

        public static void Tick()
        {
            if (Open())
            {
                Hear(listener);
                Hear(mail);
            }

            float now = Time.unscaledTime;
            TickNotes(now);
            int was = seen.Count;
            seen.RemoveAll(s => now - s.time > 9);
            if (was != seen.Count)
                changes++;
            if (inviter != null && now > inviteTill)
            {
                inviter = null;
                changes++;
            }

            if (now > next && Player.LocalPlayer != null)
            {
                next = now + 2;
                if (!Hidden && Data.seeMe < 2 && !OnlyNotes)
                    Send(MyTag + "|P|" + GameConstants.Version + "|" + Card(Data.seeMe == 1) + "|"
                        + (MultiplayerManager.role == MultiplayerManager.Role.Host ? 1 : 0) + "|" + Player.All.Count + "|"
                        + (DungeonRun.phase == RunPhase.Dungeon ? DungeonRun.floor + 1 : 0) + "|"
                        + (OnlineLobby.mode == OnlineLobby.Mode.Public ? 0 : Data.joinMe) + "|" + OnlineLobby.WifiTag,
                        new IPEndPoint(IPAddress.Broadcast, MultiplayerManager.FindPort));
            }

            // people you asked get the request as soon as they show up, even if that is next week
            if (now > askAt)
            {
                askAt = now + 4;
                foreach (var person in Data.asked)
                {
                    if (Around(person.uid) && !outbox.Exists(letter => letter.uid == person.uid && letter.kind == "FR"))
                        Tell(person.uid, "FR");
                }
            }

            if (now > nextHi)
            {
                nextHi = now + 20;
                foreach (var person in Data.list)
                {
                    if (Around(person.uid))
                        Tell(person.uid, "HI");
                }
            }

            for (int i = outbox.Count - 1; i >= 0; i--)
            {
                var letter = outbox[i];
                if (now < letter.next)
                    continue;
                var online = Online(letter.uid);
                if (online == null && With(letter.uid) == null || letter.tries++ > 5)
                {
                    outbox.RemoveAt(i);
                    continue;
                }

                letter.next = now + .8f;
                Send(MyTag + "|D|" + GameConstants.Version + "|" + letter.kind + "|" + letter.id + "|" + letter.uid + "|" + Card(false) + "|"
                    + (letter.kind == "FR" || letter.kind == "FA" || letter.kind == "HI" ? OnlineLobby.MyNumber : ""),
                    online?.address);
            }
        }

        static void Tell(string uid, string kind)
        {
            outbox.RemoveAll(letter => letter.uid == uid && letter.kind == kind);
            outbox.Add(new Letter { uid = uid, kind = kind, id = (++count).ToString() + UnityEngine.Random.Range(1000, 9999) });
        }

        /// <summary>A letter that came through the game. It has to be from the player who sent it.</summary>
        public static void Mail(string text, int from)
        {
            var parts = text.Split('|');
            var otherPlayer = Player.Get(from);
            if (otherPlayer == null || otherPlayer.local || parts.Length < 4 || parts[1] != "D" && parts[1] != "K" || parts[1] == "D"
                && (parts.Length < 17 || parts[6] != otherPlayer.uid))
                return;
            OnMessage(parts, null);
        }

        static void OnMessage(string[] parts, IPEndPoint address)
        {
            if (parts.Length < 4 || parts[0] != MyTag || parts[2] != GameConstants.Version)
                return;
            if (parts[1] == "K")
            {
                outbox.RemoveAll(letter => letter.id == parts[3]);
                return;
            }

            if (parts[1] == "P" && parts.Length >= 19)
            {
                var person = ReadCard(parts, 3);
                if (person == null || FindIn(Data.blocked, person.uid) != null)
                    return;
                Remember(person, address, true, parts[14] == "1", ParseNumber(parts[15], 1, 4), ParseNumber(parts[16], 0, 999),
                    ParseNumber(parts[17], 0, 2), parts[18]);
                return;
            }

            if (parts[1] != "D" || parts.Length < 17 || parts[5] != SaveSystem.Data.uid)
                return;
            var friend = ReadCard(parts, 6);
            if (friend == null || FindIn(Data.blocked, friend.uid) != null)
                return;
            if (parts.Length > 17 && IsNumber(parts[17]))
                friend.net = parts[17];
            Send(MyTag + "|K|" + GameConstants.Version + "|" + parts[4], address);
            if (address != null)
                Remember(friend, address, false, false, 1, 0, 0, "");
            else
                Fresh(friend);
            string id = friend.uid + parts[4];
            if (known.Contains(id))
                return;
            known.Enqueue(id);
            if (known.Count > 80)
                known.Dequeue();
            Letter_(parts[3], friend, address);
        }

        static void Fresh(KnownPlayer person)
        {
            Refresh(Data.list, person);
            Refresh(Data.wants, person);
            Refresh(Data.asked, person);
        }

    }
}
