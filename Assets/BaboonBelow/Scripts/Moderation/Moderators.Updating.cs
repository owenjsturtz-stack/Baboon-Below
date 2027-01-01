using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace BB
{
    /// <summary>What is checked again and again.</summary>
    public static partial class Moderators
    {
        // ---------- each frame
        public static void Tick(float deltaTime)
        {
            float now = Time.unscaledTime;
            if (check != null || inbox.Count > 0)
                Inbox();
            if (signing != null && signing.IsCompleted)
            {
                var q = signing;
                signing = null;
                if (!q.IsFaulted && GameOwner.IsThisDevice)
                {
                    tryAt = 0;
                    UseRoster(signText, q.Result, -3);
                }
            }

            if (writing != null && writing.IsCompleted)
            {
                var q = writing;
                writing = null;
                if (!q.IsFaulted && IsThisDevice && q.Result.room == Mine)
                {
                    q.Result.open = slot[Mine].open;
                    UseNote(q.Result, -3);
                    storeAt = 0;
                }
            }

            if (opening != null && opening.IsCompleted)
            {
                var q = opening;
                opening = null;
                if (!q.IsFaulted)
                {
                    boxes[q.Result.Item1] = q.Result.Item2;
                    BanList.changes++;
                }
            }

            for (int i = proofs.Count - 1; i >= 0; i--)
            {
                var proof = proofs[i];
                if (!proof.t.IsCompleted)
                    continue;
                proofs.RemoveAt(i);
                if (proof.t.IsFaulted || !MultiplayerManager.Online)
                    continue;
                var message = NewMessage(proof.to, Sub.Proof).Text(proof.way);
                message.RawBytes(proof.t.Result, 0, 64);
                MultiplayerManager.SendTo(proof.to, message);
            }

            for (int i = tests.Count - 1; i >= 0; i--)
            {
                var test = tests[i];
                if (!test.t.IsCompleted)
                    continue;
                tests.RemoveAt(i);
                bool ok = !test.t.IsFaulted && test.t.Result;
                if (GameManager.testing)
                    TestSettings.Log("STAFF proof of " + test.p.id + " " + (ok ? "good" : "BAD"));
                if (!ok || Player.Get(test.p.id) != test.p || test.p.card.room != test.room)
                    continue;
                test.p.card.key = test.key;
                Judge(test.p);
            }

            // somebody came or went: moderators say hello again, and the host tells everybody whom he has checked
            int c = 0;
            if (MultiplayerManager.Online && !MultiplayerManager.joining)
            {
                foreach (var player in Player.All)
                    c = c * 31 + player.GetHashCode();
            }

            if (c != crowd)
            {
                crowd = c;
                helloAt = c != 0 && Player.All.Count > 1 ? now + .5f : -1;
            }

            if (helloAt > 0 && now > helloAt)
                Greet(now);
            if (GameOwner.IsThisDevice != wasOwner)
            {
                wasOwner = GameOwner.IsThisDevice;
                lookAt = 0;
                if (wasOwner)
                    helloAt = now;
                changes++;
            }

            if (now < slowAt)
                return;
            slowAt = now + .25f;
            if (MultiplayerManager.Online && !MultiplayerManager.joining && Idle)
            {
                foreach (var player in Player.All)
                {
                    if (player.card.again)
                    {
                        player.card.again = false;
                        MultiplayerManager.SendTo(player.id, Have(player.id));
                    }
                }
            }

            if (pretend)
                return;
            if (GameOwner.IsThisDevice)
                Duty(now);
            if (!IsThisDevice)
                return;
            KeepRoom(now);
            Work(now);
            if (!GameOwner.IsThisDevice && OnlineLobby.Allowed && now > lookAt)
            {
                lookAt = now + 300;
                GameManager.Instance.StartCoroutine(BanList.Renew());
            }
        }

        static void Greet(float now)
        {
            helloAt = -1;
            if (!MultiplayerManager.Online || MultiplayerManager.joining)
                return;
            if (IsThisDevice)
            {
                bool all = true;
                foreach (var player in Player.All)
                    all &= player.local || player.card.knows;
                MultiplayerManager
                    .Others(NewMessage(Everyone, Sub.Claim).Byte(Mine + 1).Short(myKeys.generation).Byte(SaveSystem.Data.badge));
                if (!all)
                    helloAt = now + 8;
            }

            if (GameOwner.IsThisDevice)
                MultiplayerManager.Others(NewMessage(Everyone, Sub.Badge).Byte(SaveSystem.Data.badge));
            if (MultiplayerManager.IsHost)
            {
                foreach (var player in Player.All)
                {
                    if (player.staff >= 0)
                        MultiplayerManager.Others(NewMessage(Everyone, Sub.Sure).Byte(player.id).Byte(player.staff + 1));
                }
            }
        }

        internal static bool Saved => GameOwner.IsThisDevice ? stamp > 0 && saved == stamp && !Wanted && signing == null && !busy && !making
            : IsThisDevice && note[Mine] != null && kept == note[Mine].stamp && !dirty && writing == null && !storing;

        internal static bool Taken(int row) => slot[row].state == 2;
        /// <summary>For pictures of doors, boards and menus: pretends that somebody (or I) has a room. Nothing of it leaves this game.</summary>
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD"), System.Diagnostics.Conditional("UNITY_EDITOR")]
        internal static void Pretend(int row, string name, bool me)
        {
            if (!pretend)
            {
                pretend = true;
                slot = Blank();
                stamp = 1;
                for (int i = 0; i < Rooms; i++)
                {
                    slot[i].generation = slot[i].state = 1;
                    if (GameOwner.vaultKey != null)
                        slot[i].code = SignatureCheck.Lock(GameOwner.vaultKey, Label(i, slot[i]), "TEST" + new string ((char)('A' + i), 8));
                }
            }

            if (row < 0)
                return;
            note[row] = string.IsNullOrEmpty(name) ? null : new Note
            {
                room = row,
                generation = 1,
                stamp = 1,
                sign = FriendsManager.Clean(name)
            };
            if (me)
            {
                Mine = note[row] == null ? -1 : row;
                myKeys = note[row] == null ? null : new Keys { room = row, generation = 1, sure = true, secretBox = new byte[32] };
            }
            else if (Mine == row)
            {
                Mine = -1;
            }

            state = "Only pretending";
            changes++;
        }

        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD"), System.Diagnostics.Conditional("UNITY_EDITOR")]
        static void Cheat(int from, Player player)
        {
            if (!faking || IsThisDevice)
                return;
            TestSettings.Log("FAKE moderator answers " + from);
            var message = NewMessage(from,
                Sub.Proof).Text(OnlineLobby.RouteText(MultiplayerManager.IsHost ? MultiplayerManager.DoorOf(from) == 1
                : MultiplayerManager.IsThroughRelay));
            message.RawBytes(SignatureCheck.Hash(SignatureCheck.Fresh()), 0, 64);
            MultiplayerManager.SendTo(from, message);
        }

        /// <summary>A cheater: without any key (claim, sure, home, paper), or a real moderator with a changed game who goes for the owner (homeowner, banowner).</summary>
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD"), System.Diagnostics.Conditional("UNITY_EDITOR")]
        internal static void Fake(string what, int row)
        {
            Player otherPlayer = Player.All.Find(player => !player.local && player.owner) ?? Player.All.Find(player => !player.local);
            switch (what)
            {
                case "claim":
                    faking = true;
                    MultiplayerManager.Others(NewMessage(Everyone, Sub.Claim).Byte(row + 1).Short(slot[row].generation).Byte(true));
                    break;
                case "sure":
                    MultiplayerManager.Others(NewMessage(Everyone, Sub.Sure).Byte(MultiplayerManager.myId).Byte(row + 1));
                    break;
                case "home":
                case "homeowner":
                    if (otherPlayer != null)
                        MultiplayerManager.Others(NewMessage(Everyone, Sub.Home).Byte(otherPlayer.id));
                    break;
                case "homeall":
                    foreach (var player in Player.All)
                    {
                        if (!player.local)
                            MultiplayerManager.Others(NewMessage(Everyone, Sub.Home).Byte(player.id));
                    }

                    break;
                case "paper":
                {
                    var key = Fresh32();
                    var note = new Note
                    {
                        room = row,
                        generation = slot[row].generation,
                        stamp = BanList.CurrentTime + 50,
                        sign = "Faker",
                        publicKey = SignatureCheck.ToHex(SignatureCheck.Public(key)),
                        mark = BanList.Mark(SaveSystem.Data.uid),
                        cert = new string ('a', 128)
                    };
                    foreach (var player in Player.All)
                    {
                        if (!player.local)
                            note.bans.Add(new BanList.Entry { playerMark = BanList.Mark(player.uid), since = BanList.CurrentTime,
                                sealedName = "x" });
                    }

                    Seal(note, key);
                    var data = Encoding.UTF8.GetBytes(note.whole);
                    var message = NewMessage(Everyone, Sub.Paper).Byte(row + 1);
                    message.RawBytes(data, 0, data.Length);
                    MultiplayerManager.Others(message);
                    string text = Compose(slot, new List<string>(), BanList.CurrentTime + 60);
                    data = Encoding.UTF8.GetBytes(text + "\n"
                        + Convert.ToBase64String(SignatureCheck.Sign(key, Encoding.UTF8.GetBytes(HeadR + text))));
                    message = NewMessage(Everyone, Sub.Paper).Byte(0);
                    message.RawBytes(data, 0, data.Length);
                    MultiplayerManager.Others(message);
                    break;
                }

                case "banowner":
                    if (IsThisDevice)
                    {
                        foreach (var m in safe)
                            mine.Add(new BanList.Entry { playerMark = m.Length == 16 ? m : BanList.Mark("x" + m),
                                headsetMark = m.Length == 20 ? m : "", sealedName = "Owner", since = BanList.CurrentTime, byRoom = Mine,
                                plain = true });
                        if (otherPlayer != null)
                            mine.Add(new BanList.Entry { playerMark = BanList.Mark(otherPlayer.uid), sealedName = "Owner",
                                since = BanList.CurrentTime, byRoom = Mine, plain = true });
                        Change();
                    }

                    break;
            }

            TestSettings.Log("FAKE " + what);
        }
    }
}
