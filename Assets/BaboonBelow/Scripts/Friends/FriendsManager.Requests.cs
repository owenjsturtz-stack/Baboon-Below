using System;
using System.Collections.Generic;
using System.Net;
using UnityEngine;

namespace BB
{
    /// <summary>Friend requests, invites and blocking.</summary>
    public static partial class FriendsManager
    {
        static void Remember(KnownPlayer knownPlayer, IPEndPoint iPEndPoint, bool full, bool host, int players, int floor, int join,
            string room)
        {
            var online = Online(knownPlayer.uid);
            if (online == null)
            {
                online = new Seen { person = knownPlayer };
                seen.Add(online);
                changes++;
                if (IsFriend(knownPlayer.uid) && full)
                {
                    GameMenus.Toast(knownPlayer.name.ToUpper() + " IS HERE", "Your friend is playing on this Wi-Fi", 3,
                        new Color(.6f, 1, .7f));
                    SoundPlayer.PlayUi("friend", .5f);
                }
            }

            if (full && (online.host != host || online.players != players || online.floor != floor || online.join != join
                || online.room != room) || online.person.name != knownPlayer.name || online.person.level != knownPlayer.level)
                changes++;
            if (full)
            {
                online.host = host;
                online.players = players;
                online.floor = floor;
                online.join = join;
                online.room = room;
            }

            online.person = knownPlayer;
            online.time = Time.unscaledTime;
            online.address = iPEndPoint;
            Fresh(knownPlayer);
        }

        static void Letter_(string kind, KnownPlayer friend, IPEndPoint address)
        {
            changes++;
            switch (kind)
            {
                case "FR":
                    if (IsFriend(friend.uid))
                    {
                        Tell(friend.uid, "FA");
                        break;
                    }

                    if (Asked(friend.uid))
                    {
                        Join_(friend);
                        Tell(friend.uid, "FA");
                        break;
                    }

                    if (!Data.requests)
                    {
                        Tell(friend.uid, "FD");
                        break;
                    }

                    if (FindIn(Data.wants, friend.uid) == null)
                    {
                        Data.wants.Insert(0, friend);
                        if (Data.wants.Count > 20)
                            Data.wants.RemoveAt(20);
                        SaveSystem.Dirty();
                        GameMenus.Toast("FRIEND REQUEST", friend.name + " wants to be your friend", 5, new Color(.6f, .9f, 1));
                        SoundPlayer.PlayUi("friend");
                    }

                    break;
                case "FA":
                    if (Asked(friend.uid))
                        Join_(friend);
                    else if (!IsFriend(friend.uid))
                        Tell(friend.uid, "FX");
                    break;
                case "FD":
                    Data.asked.RemoveAll(person => person.uid == friend.uid);
                    SaveSystem.Dirty();
                    break;
                case "FC":
                    Data.wants.RemoveAll(person => person.uid == friend.uid);
                    SaveSystem.Dirty();
                    break;
                case "FX":
                    Data.list.RemoveAll(person => person.uid == friend.uid);
                    SaveSystem.Dirty();
                    break;
                case "HI":
                    if (!IsFriend(friend.uid))
                        Tell(friend.uid, "FX");
                    break;
                case "IN":
                    if (address == null || !IsFriend(friend.uid) || !Data.invites)
                        break;
                    inviter = friend;
                    inviteIp = address.Address.ToString();
                    inviteCode = "";
                    inviteTill = Time.unscaledTime + 75;
                    GameMenus.Toast(friend.name.ToUpper() + " INVITES YOU!", DungeonRun.phase == RunPhase.Camp
                        ? "Press JOIN on the friends board" : "Open the menu to join", 6, new Color(1, .85f, .4f));
                    SoundPlayer.PlayUi("friend");
                    break;
                case "NO":
                    GameMenus.Toast(friend.name.ToUpper(), "can't play right now", 3, new Color(1, .75f, .5f));
                    break;
            }
        }

        static void Join_(KnownPlayer friend)
        {
            Data.asked.RemoveAll(person => person.uid == friend.uid);
            Data.wants.RemoveAll(person => person.uid == friend.uid);
            if (!IsFriend(friend.uid))
                Data.list.Add(friend);
            SaveSystem.Dirty();
            GameMenus.Toast("NEW FRIEND!", "You and " + friend.name + " are friends now", 4.5f, new Color(.6f, 1, .7f));
            SoundPlayer.PlayUi("friend");
            Achievement.Check();
        }

        // ---------- things you can do
        public static void AskFriend(KnownPlayer person)
        {
            if (IsFriend(person.uid) || Asked(person.uid) || person.uid == SaveSystem.Data.uid)
                return;
            if (FindIn(Data.wants, person.uid) != null)
            {
                Accept(person);
                return;
            }

            Data.blocked.RemoveAll(other => other.uid == person.uid);
            Data.asked.Insert(0, person);
            if (Data.asked.Count > 20)
                Data.asked.RemoveAt(20);
            Tell(person.uid, "FR");
            SaveSystem.Dirty();
            changes++;
            GameMenus.Toast("REQUEST SENT", Around(person.uid) ? "to " + person.name : person.name + " gets it when you meet again", 3,
                new Color(.6f, .9f, 1));
        }

        public static void Accept(KnownPlayer person)
        {
            Join_(person);
            Tell(person.uid, "FA");
            changes++;
        }

        public static void Decline(KnownPlayer person)
        {
            Data.wants.RemoveAll(other => other.uid == person.uid);
            Tell(person.uid, "FD");
            SaveSystem.Dirty();
            changes++;
        }

        public static void Cancel(KnownPlayer person)
        {
            Data.asked.RemoveAll(other => other.uid == person.uid);
            Tell(person.uid, "FC");
            SaveSystem.Dirty();
            changes++;
        }

        public static void Remove(KnownPlayer person)
        {
            Data.list.RemoveAll(other => other.uid == person.uid);
            Tell(person.uid, "FX");
            SaveSystem.Dirty();
            changes++;
        }

        /// <summary>Blocks somebody until you change your mind. If you are playing together right now, that ends too.</summary>
        public static void Block(KnownPlayer person)
        {
            if (Moderators.IsThisDevice && Moderators.IsOwner(person.uid))
            {
                GameMenus.Toast("THAT IS THE OWNER", "Moderators can't block the owner", 3, new Color(1, .82f, .3f));
                return;
            }

            if (IsFriend(person.uid))
                Remove(person);
            Data.wants.RemoveAll(other => other.uid == person.uid);
            Data.asked.RemoveAll(other => other.uid == person.uid);
            outbox.RemoveAll(letter => letter.uid == person.uid && letter.kind != "FX");
            invited.Remove(person.uid);
            if (inviter != null && inviter.uid == person.uid)
                inviter = null;
            if (FindIn(Data.blocked, person.uid) == null)
                Data.blocked.Insert(0, person);
            SaveSystem.Dirty();
            changes++;
            var player = Player.All.Find(x => !x.local && x.uid == person.uid);
            if (player != null)
            {
                if (MultiplayerManager.role == MultiplayerManager.Role.Host)
                    MultiplayerManager.Kick(player.id, "You are back in your own castle");
                else
                    OnlineLobby.Alone("You left the game");
            }

            GameMenus.Toast(person.name.ToUpper() + " IS BLOCKED", "You can undo this under PRIVACY", 3.5f, new Color(1, .75f, .5f));
        }

        public static bool Blocked(string uid) => FindIn(Data.blocked, uid) != null;
        /// <summary>What we know about somebody who is playing with us.</summary>
        public static KnownPlayer FindKnown(Player player) => FindIn(Data.list, player.uid) ?? FindIn(Data.recent, player.uid);
        public static void Unblock(KnownPlayer person)
        {
            Data.blocked.RemoveAll(other => other.uid == person.uid);
            SaveSystem.Dirty();
            changes++;
        }

        public static void Invite(KnownPlayer person)
        {
            bool far = Online(person.uid) == null;
            if (far && Far(person.uid) == null)
                return;
            if (MultiplayerManager.role == MultiplayerManager.Role.Client)
            {
                GameMenus.Toast("ONLY THE HOST CAN INVITE", "", 2, new Color(1, .7f, .5f));
                return;
            }

            if (Player.All.Count >= GameConstants.MaxPlayers)
            {
                GameMenus.Toast("YOUR GAME IS FULL", "", 2, new Color(1, .7f, .5f));
                return;
            }

            if (MultiplayerManager.role == MultiplayerManager.Role.Solo)
                OnlineLobby.Quietly();
            invited.Add(person.uid);
            if (far)
                InviteFar(person);
            else
                Tell(person.uid, "IN");
            SaveSystem.Data.invites++;
            GameMenus.Toast("INVITE SENT", "to " + person.name, 2.5f, new Color(1, .85f, .4f));
            changes++;
        }

        public static void Answer(bool yes)
        {
            if (!Invited)
                return;
            var person = inviter;
            inviter = null;
            changes++;
            if (!yes)
            {
                Tell(person.uid, "NO");
                return;
            }

            GameMenus.Close();
            GameMenus.Toast("JOINING " + person.name.ToUpper() + "...", "", 2, Color.white);
            if (inviteCode != "")
                OnlineLobby.JoinByCode(inviteCode);
            else
                OnlineLobby.Visit(inviteIp);
        }

        /// <summary>You played together: remember them, so you can add them later.</summary>
        public static void RememberPlayer(Player player)
        {
            if (player == null || player.local || !IsValidId(player.uid) || player.uid == SaveSystem.Data.uid)
                return;
            player.name = Clean(player.name);
            var person = new KnownPlayer
            {
                uid = player.uid,
                name = player.name,
                fur = player.furIndex,
                hat = player.hatIndex,
                level = player.level,
                seen = DateTime.UtcNow.Ticks
            };
            for (int i = 0; i < 4; i++)
                person.worn[i] = player.worn[i];
            Data.recent.RemoveAll(other => other.uid == person.uid);
            Data.recent.Insert(0, person);
            if (Data.recent.Count > 12)
                Data.recent.RemoveAt(12);
            SaveSystem.Dirty();
            changes++;
        }

        /// <summary>The host decides who may come in. Returns null for yes, otherwise the reason.</summary>
        public static string MayJoin(MessageBuffer message, bool far)
        {
            int r = message.readPosition;
            message.Text();
            message.Byte();
            message.Byte();
            message.Byte();
            string uid = message.Text();
            for (int i = 0; i < 4; i++)
                message.Int();
            string code = message.Text();
            Moderators.Heard(message);
            message.readPosition = r;
            BanList.Soon();
            var ban = BanList.FindBan(uid);
            if (ban != null)
                return BanList.Short(ban);
            if (GameOwner.SentHome(uid))
                return "The owner sent you home. Try again later";
            if (Moderators.SentHome(uid))
                return "A moderator sent you home. Try again later";
            if (FindIn(Data.blocked, uid) != null && !(Moderators.IsThisDevice && Moderators.IsOwner(uid)))
                return "You can't join that game";
            if (invited.Contains(uid) || OnlineLobby.mode == OnlineLobby.Mode.Public || code != "" && code == OnlineLobby.code)
                return null;
            if (Hidden || far)
                return "That game is private. You need its code";
            return Data.joinMe == 0 || Data.joinMe == 1 && IsFriend(uid) ? null : Data.joinMe == 1 ? "Only friends can join that game"
                : "You need an invite or the code to join";
        }

        /// <summary>Players around you and people you played with, filtered by name.</summary>
        public static List<(KnownPlayer b, bool here)> Search(string text)
        {
            var o = new List<(KnownPlayer, bool)>();
            foreach (var s in seen)
            {
                if (!Blocked(s.person.uid) && s.person.name.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0)
                    o.Add((s.person, true));
            }

            foreach (var knownPlayer in Data.recent)
            {
                if (!Blocked(knownPlayer.uid) && Online(knownPlayer.uid) == null
                    && knownPlayer.name.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0)
                    o.Add((knownPlayer, false));
            }

            return o;
        }

        public static string Status(KnownPlayer person)
        {
            if (With(person.uid) != null)
                return "playing with you";
            var online = Online(person.uid);
            var far = online == null ? Far(person.uid) : null;
            if (far != null)
                return (far.floor > 0 ? "online, floor " + far.floor : "online") + (far.players > 1 ? "  " + far.players + "/4" : "");
            if (online == null)
                return person.seen > 0 ? "last seen " + TimeAgo(person.seen) : "not here now";
            return (online.floor > 0 ? "in a run, floor " + online.floor : "in the castle")
                + (online.host || online.players > 1 ? "  " + online.players + "/4" : "");
        }

        static string TimeAgo(long time)
        {
            var timeSpan = DateTime.UtcNow - new DateTime(time, DateTimeKind.Utc);
            return timeSpan.TotalMinutes < 2 ? "just now" : timeSpan.TotalHours < 1 ? (int)timeSpan.TotalMinutes + " minutes ago"
                : timeSpan.TotalDays < 1 ? (int)timeSpan.TotalHours + " hours ago"
                : (int)timeSpan.TotalDays + (timeSpan.TotalDays < 2 ? " day ago" : " days ago");
        }

        public static int Waiting => Data.wants.Count + (Invited ? 1 : 0);
    }
}
