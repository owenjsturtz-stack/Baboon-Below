using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>
    /// Friends: who is around, requests, invites and privacy. Everything is remembered on this headset. Messages travel
    /// over the same Wi-Fi, or through the game itself while you play together from different places.
    /// </summary>
    public static class Social
    {
        public sealed class Seen { public Buddy b = new Buddy(); public int players = 1, floor, join; public string room = ""; public bool host; public float at; public IPEndPoint ep; }
        sealed class Letter { public string uid, kind, id; public int tries; public float next; }
        public static readonly List<Seen> seen = new List<Seen>(); static readonly List<Letter> outbox = new List<Letter>(); static readonly Queue<string> known = new Queue<string>(); static readonly HashSet<string> invited = new HashSet<string>(); public static int changes; public static bool allowPc;
        public static Buddy inviter; static string inviteIp; static float inviteTill; static UdpClient mail, ear; static float next, nextHi, askAt, openAt; static AndroidJavaObject mlock; static int count; const string Tag = "BB2";
        static FriendData F => Save.D.friends;
        /// <summary>Private test mode on a PC: nobody on the Wi-Fi sees this game.</summary>
        public static bool Hidden => Inp.mode == Inp.Mode.Desktop && !allowPc; public static bool Invited => inviter != null && Time.unscaledTime < inviteTill;
        static Buddy In(List<Buddy> l, string uid) => string.IsNullOrEmpty(uid) ? null : l.Find(b => b.uid == uid); public static bool IsFriend(string uid) => In(F.list, uid) != null; public static bool Asked(string uid) => In(F.asked, uid) != null; public static Seen Online(string uid) => seen.Find(s => s.b.uid == uid);
        public static string Hash(string s) { ulong h = 14695981039346656037UL; foreach (char c in "baboon" + s) { h ^= c; h *= 1099511628211UL; } return "#" + h.ToString("x16"); }
        /// <summary>Names come from other people, so nothing in them may change how texts look.</summary>
        public static string Clean(string s) { var o = new StringBuilder(); foreach (char c in s ?? "") if ((char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '_') && o.Length < 14) o.Append(c); var r = o.ToString().Trim(); return r == "" || Words.Bad(r) ? "Baboon" : r; }
        /// <summary>Somebody who plays with us right now, maybe from the other end of the world.</summary>
        static Player With(string uid) => Net.Online && !string.IsNullOrEmpty(uid) ? Player.All.Find(p => !p.local && p.uid == uid) : null;
        public static bool Around(string uid) => Online(uid) != null || With(uid) != null;
        static bool Uid(string s) { if (s == null || s.Length != 12) return false; foreach (char c in s) if (!Uri.IsHexDigit(c)) return false; return true; }

        // ---------- what others may know about you
        static string Card(bool veil) { var d = Save.D; return (veil ? Hash(d.uid) : d.uid) + "|" + (veil ? "" : Clean(d.name)) + "|" + d.level + "|" + d.fur + "|" + d.hat + "|" + d.bestFloor + "|" + d.wins + "|" + d.worn[0] + "|" + d.worn[1] + "|" + d.worn[2] + "|" + d.worn[3]; }
        static int N(string s, int a, int b) => int.TryParse(s, out int v) ? Mathf.Clamp(v, a, b) : a;
        static Buddy ReadCard(string[] p, int i)
        {
            string uid = p[i], name = p[i + 1]; if (uid.StartsWith("#")) { var f = F.list.Find(b => Hash(b.uid) == uid); if (f == null) return null; uid = f.uid; name = f.name; } if (!Uid(uid) || uid == Save.D.uid) return null;
            var q = new Buddy { uid = uid, name = Clean(name), level = N(p[i + 2], 1, 255), fur = N(p[i + 3], 0, Cosmetics.Furs.Length - 1), hat = N(p[i + 4], 0, Cosmetics.Hats.Length - 1), bestFloor = N(p[i + 5], 0, 999), wins = N(p[i + 6], 0, 9999), seen = DateTime.UtcNow.Ticks }; for (int k = 0; k < 4; k++) q.worn[k] = N(p[i + 7 + k], 0, int.MaxValue); return q;
        }
        static void Refresh(List<Buddy> l, Buddy n) { for (int i = 0; i < l.Count; i++) if (l[i].uid == n.uid) { l[i] = n; Save.Dirty(); } }

        // ---------- the only part that knows about Wi-Fi
        static bool Open()
        {
            if (mail != null) return true; if (Time.unscaledTime < openAt) return false; openAt = Time.unscaledTime + 8;
            if (Application.platform == RuntimePlatform.Android) try { using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer")) using (var act = up.GetStatic<AndroidJavaObject>("currentActivity")) using (var wifi = act.Call<AndroidJavaObject>("getApplicationContext").Call<AndroidJavaObject>("getSystemService", "wifi")) { mlock = wifi.Call<AndroidJavaObject>("createMulticastLock", "baboon"); mlock.Call("setReferenceCounted", false); mlock.Call("acquire"); } } catch (Exception e) { Debug.Log("Wi-Fi search is limited: " + e.Message); }
            try { ear = new UdpClient(); ear.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true); ear.Client.Bind(new IPEndPoint(IPAddress.Any, Net.FindPort)); ear.Client.Blocking = false; } catch (Exception e) { Debug.Log("Cannot listen for friends: " + e.Message); ear = null; }
            try { mail = new UdpClient(0) { EnableBroadcast = true }; mail.Client.Blocking = false; } catch (Exception e) { Debug.Log("Cannot talk to friends: " + e.Message); mail = null; } return mail != null;
        }
        public static void Close() { try { ear?.Close(); mail?.Close(); if (mlock != null) mlock.Call("release"); } catch { } ear = mail = null; mlock = null; seen.Clear(); outbox.Clear(); invited.Clear(); inviter = null; openAt = 0; }
        static void Send(string s, IPEndPoint to) { if (to == null) { if (Net.Online) Net.Others(Net.Begin(Ev.Mail).T(s)); return; } if (mail == null) return; try { var d = Encoding.UTF8.GetBytes(s); mail.Send(d, d.Length, to); } catch { } }
        static void Hear(UdpClient c)
        {
            if (c == null) return; for (int n = 0; n < 40; n++) { byte[] d; var ep = new IPEndPoint(IPAddress.Any, 0); try { if (c.Available <= 0) return; d = c.Receive(ref ep); } catch { return; } if (d.Length > 700) continue; try { Got(Encoding.UTF8.GetString(d).Split('|'), ep); } catch (Exception e) { Debug.Log("Odd message ignored: " + e.Message); } }
        }

        // ---------- each frame
        public static void Soon() { next = 0; }
        public static void Tick()
        {
            if (Open()) { Hear(ear); Hear(mail); } float t = Time.unscaledTime; int was = seen.Count; seen.RemoveAll(s => t - s.at > 9); if (was != seen.Count) changes++; if (inviter != null && t > inviteTill) { inviter = null; changes++; }
            if (t > next && Player.Me != null) { next = t + 2; if (!Hidden && F.seeMe < 2) Send(Tag + "|P|" + K.Version + "|" + Card(F.seeMe == 1) + "|" + (Net.role == Net.Role.Host ? 1 : 0) + "|" + Player.All.Count + "|" + (Run.phase == Phase.Dungeon ? Run.floor + 1 : 0) + "|" + (Party.mode == Party.Mode.Public ? 0 : F.joinMe) + "|" + Party.Tag, new IPEndPoint(IPAddress.Broadcast, Net.FindPort)); }
            // people you asked get the request as soon as they show up, even if that is next week
            if (t > askAt) { askAt = t + 4; foreach (var b in F.asked) if (Around(b.uid) && !outbox.Exists(l => l.uid == b.uid && l.kind == "FR")) Tell(b.uid, "FR"); } if (t > nextHi) { nextHi = t + 20; foreach (var b in F.list) if (Around(b.uid)) Tell(b.uid, "HI"); }
            for (int i = outbox.Count - 1; i >= 0; i--) { var l = outbox[i]; if (t < l.next) continue; var s = Online(l.uid); if (s == null && With(l.uid) == null || l.tries++ > 5) { outbox.RemoveAt(i); continue; } l.next = t + .8f; Send(Tag + "|D|" + K.Version + "|" + l.kind + "|" + l.id + "|" + l.uid + "|" + Card(false), s?.ep); }
        }
        static void Tell(string uid, string kind) { outbox.RemoveAll(l => l.uid == uid && l.kind == kind); outbox.Add(new Letter { uid = uid, kind = kind, id = (++count).ToString() + UnityEngine.Random.Range(1000, 9999) }); }
        /// <summary>A letter that came through the game. It has to be from the player who sent it.</summary>
        public static void Mail(string s, int from) { var p = s.Split('|'); var q = Player.Get(from); if (q == null || q.local || p.Length < 4 || p[1] != "D" && p[1] != "K" || p[1] == "D" && (p.Length < 17 || p[6] != q.uid)) return; Got(p, null); }
        static void Got(string[] p, IPEndPoint ep)
        {
            if (p.Length < 4 || p[0] != Tag || p[2] != K.Version) return; if (p[1] == "K") { outbox.RemoveAll(l => l.id == p[3]); return; }
            if (p[1] == "P" && p.Length >= 19)
            {
                var b = ReadCard(p, 3); if (b == null || In(F.blocked, b.uid) != null) return; Remember(b, ep, true, p[14] == "1", N(p[15], 1, 4), N(p[16], 0, 999), N(p[17], 0, 2), p[18]); return;
            }
            if (p[1] != "D" || p.Length < 17 || p[5] != Save.D.uid) return; var f = ReadCard(p, 6); if (f == null || In(F.blocked, f.uid) != null) return; Send(Tag + "|K|" + K.Version + "|" + p[4], ep); if (ep != null) Remember(f, ep, false, false, 1, 0, 0, ""); else Fresh(f); string id = f.uid + p[4]; if (known.Contains(id)) return; known.Enqueue(id); if (known.Count > 80) known.Dequeue(); Letter_(p[3], f, ep);
        }
        static void Fresh(Buddy b) { Refresh(F.list, b); Refresh(F.wants, b); Refresh(F.asked, b); }
        static void Remember(Buddy b, IPEndPoint ep, bool full, bool host, int players, int floor, int join, string room)
        {
            var s = Online(b.uid); if (s == null) { s = new Seen { b = b }; seen.Add(s); changes++; if (IsFriend(b.uid) && full) { UI.Toast(b.name.ToUpper() + " IS HERE", "Your friend is playing on this Wi-Fi", 3, new Color(.6f, 1, .7f)); Snd.Ui("friend", .5f); } }
            if (full && (s.host != host || s.players != players || s.floor != floor || s.join != join || s.room != room) || s.b.name != b.name || s.b.level != b.level) changes++; if (full) { s.host = host; s.players = players; s.floor = floor; s.join = join; s.room = room; } s.b = b; s.at = Time.unscaledTime; s.ep = ep; Fresh(b);
        }
        static void Letter_(string kind, Buddy f, IPEndPoint ep)
        {
            changes++; switch (kind)
            {
                case "FR": if (IsFriend(f.uid)) { Tell(f.uid, "FA"); break; } if (Asked(f.uid)) { Join_(f); Tell(f.uid, "FA"); break; } if (!F.requests) { Tell(f.uid, "FD"); break; } if (In(F.wants, f.uid) == null) { F.wants.Insert(0, f); if (F.wants.Count > 20) F.wants.RemoveAt(20); Save.Dirty(); UI.Toast("FRIEND REQUEST", f.name + " wants to be your friend", 5, new Color(.6f, .9f, 1)); Snd.Ui("friend"); } break;
                case "FA": if (Asked(f.uid)) Join_(f); else if (!IsFriend(f.uid)) Tell(f.uid, "FX"); break;
                case "FD": F.asked.RemoveAll(b => b.uid == f.uid); Save.Dirty(); break; case "FC": F.wants.RemoveAll(b => b.uid == f.uid); Save.Dirty(); break; case "FX": F.list.RemoveAll(b => b.uid == f.uid); Save.Dirty(); break;
                case "HI": if (!IsFriend(f.uid)) Tell(f.uid, "FX"); break;
                case "IN": if (ep == null || !IsFriend(f.uid) || !F.invites) break; inviter = f; inviteIp = ep.Address.ToString(); inviteTill = Time.unscaledTime + 75; UI.Toast(f.name.ToUpper() + " INVITES YOU!", Run.phase == Phase.Camp ? "Press JOIN on the friends board" : "Open the menu to join", 6, new Color(1, .85f, .4f)); Snd.Ui("friend"); break;
                case "NO": UI.Toast(f.name.ToUpper(), "can't play right now", 3, new Color(1, .75f, .5f)); break;
            }
        }
        static void Join_(Buddy f) { F.asked.RemoveAll(b => b.uid == f.uid); F.wants.RemoveAll(b => b.uid == f.uid); if (!IsFriend(f.uid)) F.list.Add(f); Save.Dirty(); UI.Toast("NEW FRIEND!", "You and " + f.name + " are friends now", 4.5f, new Color(.6f, 1, .7f)); Snd.Ui("friend"); Feat.Check(); }

        // ---------- things you can do
        public static void Ask(Buddy b) { if (IsFriend(b.uid) || Asked(b.uid) || b.uid == Save.D.uid) return; if (In(F.wants, b.uid) != null) { Accept(b); return; } F.blocked.RemoveAll(x => x.uid == b.uid); F.asked.Insert(0, b); if (F.asked.Count > 20) F.asked.RemoveAt(20); Tell(b.uid, "FR"); Save.Dirty(); changes++; UI.Toast("REQUEST SENT", Around(b.uid) ? "to " + b.name : b.name + " gets it when you meet again", 3, new Color(.6f, .9f, 1)); }
        public static void Accept(Buddy b) { Join_(b); Tell(b.uid, "FA"); changes++; } public static void Decline(Buddy b) { F.wants.RemoveAll(x => x.uid == b.uid); Tell(b.uid, "FD"); Save.Dirty(); changes++; } public static void Cancel(Buddy b) { F.asked.RemoveAll(x => x.uid == b.uid); Tell(b.uid, "FC"); Save.Dirty(); changes++; }
        public static void Remove(Buddy b) { F.list.RemoveAll(x => x.uid == b.uid); Tell(b.uid, "FX"); Save.Dirty(); changes++; }
        /// <summary>Blocks somebody until you change your mind. If you are playing together right now, that ends too.</summary>
        public static void Block(Buddy b)
        {
            if (Staff.Is && Staff.IsOwner(b.uid)) { UI.Toast("THAT IS THE OWNER", "Moderators can't block the owner", 3, new Color(1, .82f, .3f)); return; } if (IsFriend(b.uid)) Remove(b); F.wants.RemoveAll(x => x.uid == b.uid); F.asked.RemoveAll(x => x.uid == b.uid); outbox.RemoveAll(l => l.uid == b.uid && l.kind != "FX"); invited.Remove(b.uid); if (inviter != null && inviter.uid == b.uid) inviter = null; if (In(F.blocked, b.uid) == null) F.blocked.Insert(0, b); Save.Dirty(); changes++;
            var p = Player.All.Find(x => !x.local && x.uid == b.uid); if (p != null) { if (Net.role == Net.Role.Host) Net.Kick(p.id, "You are back in your own castle"); else Party.Alone("You left the game"); } UI.Toast(b.name.ToUpper() + " IS BLOCKED", "You can undo this under PRIVACY", 3.5f, new Color(1, .75f, .5f));
        }
        public static bool Blocked(string uid) => In(F.blocked, uid) != null;
        /// <summary>What we know about somebody who is playing with us.</summary>
        public static Buddy Of(Player p) => In(F.list, p.uid) ?? In(F.recent, p.uid);
        public static void Unblock(Buddy b) { F.blocked.RemoveAll(x => x.uid == b.uid); Save.Dirty(); changes++; }
        public static void Invite(Buddy b)
        {
            if (Online(b.uid) == null) return; if (Net.role == Net.Role.Client) { UI.Toast("ONLY THE HOST CAN INVITE", "", 2, new Color(1, .7f, .5f)); return; } if (Player.All.Count >= K.MaxPlayers) { UI.Toast("YOUR GAME IS FULL", "", 2, new Color(1, .7f, .5f)); return; } if (Net.role == Net.Role.Solo) Party.Quietly(); invited.Add(b.uid); Tell(b.uid, "IN"); Save.D.invites++; UI.Toast("INVITE SENT", "to " + b.name, 2.5f, new Color(1, .85f, .4f)); changes++;
        }
        public static void Answer(bool yes) { if (!Invited) return; var b = inviter; inviter = null; changes++; if (!yes) { Tell(b.uid, "NO"); return; } UI.Close(); UI.Toast("JOINING " + b.name.ToUpper() + "...", "", 2, Color.white); Party.Visit(inviteIp); }
        /// <summary>You played together: remember them, so you can add them later.</summary>
        public static void Met(Player p) { if (p == null || p.local || !Uid(p.uid) || p.uid == Save.D.uid) return; p.name = Clean(p.name); var b = new Buddy { uid = p.uid, name = p.name, fur = p.fur, hat = p.hat, level = p.level, seen = DateTime.UtcNow.Ticks }; for (int i = 0; i < 4; i++) b.worn[i] = p.worn[i]; F.recent.RemoveAll(x => x.uid == b.uid); F.recent.Insert(0, b); if (F.recent.Count > 12) F.recent.RemoveAt(12); Save.Dirty(); changes++; }
        /// <summary>The host decides who may come in. Returns null for yes, otherwise the reason.</summary>
        public static string MayJoin(Buf b, bool far)
        {
            int r = b.r; b.T(); b.B(); b.B(); b.B(); string uid = b.T(); for (int i = 0; i < 4; i++) b.I(); string code = b.T(); Staff.Heard(b); b.r = r; Bans.Soon(); var ban = Bans.Of(uid); if (ban != null) return Bans.Short(ban); if (Owner.SentHome(uid)) return "The owner sent you home. Try again later"; if (Staff.SentHome(uid)) return "A moderator sent you home. Try again later"; if (In(F.blocked, uid) != null && !(Staff.Is && Staff.IsOwner(uid))) return "You can't join that game"; if (invited.Contains(uid) || Party.mode == Party.Mode.Public || code != "" && code == Party.code) return null; if (Hidden || far) return "That game is private. You need its code"; return F.joinMe == 0 || F.joinMe == 1 && IsFriend(uid) ? null : F.joinMe == 1 ? "Only friends can join that game" : "You need an invite or the code to join";
        }
        /// <summary>Players around you and people you played with, filtered by name.</summary>
        public static List<(Buddy b, bool here)> Search(string text) { var o = new List<(Buddy, bool)>(); foreach (var s in seen) if (!Blocked(s.b.uid) && s.b.name.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0) o.Add((s.b, true)); foreach (var b in F.recent) if (!Blocked(b.uid) && Online(b.uid) == null && b.name.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0) o.Add((b, false)); return o; }
        public static string Status(Buddy b) { if (With(b.uid) != null) return "playing with you"; var s = Online(b.uid); if (s == null) return b.seen > 0 ? "last seen " + Ago(b.seen) : "not on this Wi-Fi"; return (s.floor > 0 ? "in a run, floor " + s.floor : "in the castle") + (s.host || s.players > 1 ? "  " + s.players + "/4" : ""); }
        static string Ago(long t) { var d = DateTime.UtcNow - new DateTime(t, DateTimeKind.Utc); return d.TotalMinutes < 2 ? "just now" : d.TotalHours < 1 ? (int)d.TotalMinutes + " minutes ago" : d.TotalDays < 1 ? (int)d.TotalHours + " hours ago" : (int)d.TotalDays + (d.TotalDays < 2 ? " day ago" : " days ago"); }
        public static int Waiting => F.wants.Count + (Invited ? 1 : 0);
    }

    /// <summary>The friends board in the castle. The pause menu shows the same thing.</summary>
    public static class SocialUi
    {
        static int tab, page; static string typed = "", newName; static Buddy view; public static Npc model; static bool sure, report;
        static readonly Color gold = new Color(1, .85f, .45f), green = new Color(.6f, 1, .7f), grey = new Color(.72f, .68f, .62f);
        static Btn Big(Transform b, float x, float y, float w, float h, string s, Color c, Action a, float size = .28f) => new Btn(b, new Vector3(x, y, -.014f), w, h, s, c, a, size);
        public static string Key() { string k = tab + "/" + page + "/" + typed + "/" + newName + "/" + (view != null ? view.uid : "") + sure + report + "/" + Social.changes + "/" + Net.role + Net.joining + Player.All.Count + (tab == 0 ? PartyUi.Key() : ""); return k; }
        public static bool Viewing => view != null;
        /// <summary>Opens one page of the board. Only the test robot uses it.</summary>
        public static void Test(int t, string text = "", Buddy who = null, bool rep = false) { tab = t; page = 0; typed = text; view = who; report = rep; }
        public static void View(Buddy f) { view = f; sure = report = false; model?.Set(f.fur, f.hat, f.worn); }
        public static void Reset() { tab = page = 0; typed = ""; newName = null; view = null; sure = report = false; model = null; }
        public static void Clear(Transform b) { for (int i = b.childCount - 1; i >= 0; i--) { var c = b.GetChild(i); if (c.name == "text" && c.localPosition.y > .3f || c.name == "slab" || c.name == "leg" || c.name == "board") continue; if (Application.isPlaying) UnityEngine.Object.Destroy(c.gameObject); else UnityEngine.Object.DestroyImmediate(c.gameObject); if (c) c.gameObject.SetActive(false); } }
        public static void Draw(Transform b)
        {
            Clear(b); int w = Save.D.friends.wants.Count; string[] t = { "PLAY", "FRIENDS", "FIND", w > 0 ? "REQUESTS (" + w + ")" : "REQUESTS", "PRIVACY" }; for (int i = 0; i < 5; i++) { int k = i; Big(b, -.504f + i * .252f, .258f, .242f, .072f, t[i], tab == i ? UI.Gold : i == 3 && w > 0 ? UI.Red : UI.Wood, () => { tab = k; page = 0; view = null; newName = null; sure = report = false; }, .245f); }
            if (Social.Invited) { var q = Social.inviter; UI.Label(b, q.name + " invites you to play!", .34f, new Vector2(-.20f, .175f), gold); Big(b, .30f, .175f, .20f, .07f, "JOIN", UI.Green, () => Social.Answer(true), .32f); Big(b, .52f, .175f, .20f, .07f, "NOT NOW", UI.Red, () => Social.Answer(false), .26f); }
            if (view != null) { if (report) Report(b); else Profile(b); return; } switch (tab) { case 0: Play(b); break; case 1: Friends(b); break; case 2: Find(b); break; case 3: Requests(b); break; default: Privacy(b); break; }
        }

        /// <summary>The same page as on the Code Machine.</summary>
        static void Play(Transform bb) { var b = new GameObject("play").transform; b.SetParent(bb, false); b.localPosition = new Vector3(0, Social.Invited ? -.085f : -.005f, 0); b.localScale = Vector3.one * (Social.Invited ? .82f : .97f); PartyUi.Draw(b, View); }
        /// <summary>Somebody stands in front of the board.</summary>
        public static void Near() { if (tab == 0 && view == null) PartyUi.Near(); }

        static void Name(Transform b, Buddy f, float x, float y, string sub, bool here) { var a = UI.Label(b, (here ? "<color=#8BE36B>" : "<color=#C9B99A>") + f.name + "</color>  <size=75%><color=#FFD98A>level " + f.level + "</color></size>\n<size=68%><color=#B8AE9E>" + sub + "</color></size>", .32f, new Vector2(x, y), Color.white, 0, TextAlignmentOptions.Left); a.rectTransform.pivot = new Vector2(0, .5f); a.lineSpacing = -12; }
        static void Pages(Transform b, int n, int per, float x = 0) { if (n <= per) return; int last = (n - 1) / per; var l = Big(b, x - .13f, -.365f, .12f, .066f, "<", UI.Wood, () => page--, .36f); l.can = () => page > 0; var r = Big(b, x + .13f, -.365f, .12f, .066f, ">", UI.Wood, () => page++, .36f); r.can = () => page < last; UI.Label(b, page + 1 + "/" + (last + 1), .25f, new Vector2(x, -.365f), UI.Cream); }
        static void Friends(Transform b)
        {
            var l = new List<Buddy>(Save.D.friends.list); l.Sort((x, y) => { int c = (Social.Online(y.uid) != null).CompareTo(Social.Online(x.uid) != null); return c != 0 ? c : string.Compare(x.name, y.name, StringComparison.OrdinalIgnoreCase); }); float top = Social.Invited ? .09f : .165f; int per = Social.Invited ? 4 : 5; if (l.Count == 0) { UI.Label(b, "No friends yet.\nPlay together, then press FIND and add them.\nPlayers on your Wi-Fi show up there too.", .32f, new Vector2(0, -.03f), UI.Cream, 1.1f); return; } page = Mathf.Clamp(page, 0, (l.Count - 1) / per);
            for (int i = 0; i < per && page * per + i < l.Count; i++) { var f = l[page * per + i]; float y = top - i * .098f; var s = Social.Online(f.uid); Name(b, f, -.60f, y, Social.Status(f), Social.Around(f.uid)); if (s != null && s.host && Net.role == Net.Role.Solo) Big(b, .24f, y, .22f, .078f, "JOIN", UI.Blue, () => Party.Visit(s.ep.Address.ToString()), .30f); else if (s != null && Net.role != Net.Role.Client) Big(b, .24f, y, .22f, .078f, "INVITE", UI.Green, () => Social.Invite(f), .30f); Big(b, .49f, y, .22f, .078f, "PROFILE", UI.Wood, () => View(f), .27f); } Pages(b, l.Count, per);
        }
        static void Profile(Transform b)
        {
            var f = Save.D.friends.list.Find(x => x.uid == view.uid) ?? view; UI.Label(b, f.name, .80f, new Vector2(0, .165f), Color.white); UI.Label(b, "Level " + f.level + "   " + Hero.Title(f.level), .38f, new Vector2(0, .095f), gold); UI.Label(b, Social.Status(f), .28f, new Vector2(0, .045f), Social.Around(f.uid) ? green : grey); string g = ""; foreach (int v in f.worn) if (v != 0) { var q = Gear.Of(v); g += (g == "" ? "" : ",  ") + "<color=#" + ColorUtility.ToHtmlStringRGB(q.Col) + ">" + q.D.name + "</color>"; } UI.Label(b, "Best floor " + f.bestFloor + "      Wins " + f.wins + "\n<size=85%>" + (g == "" ? "Wears no armor yet" : "Wears " + g), .32f, new Vector2(0, -.055f), UI.Cream, 1.16f);
            if (Social.IsFriend(f.uid)) { var iv = Big(b, -.21f, -.20f, .36f, .09f, "INVITE", UI.Green, () => Social.Invite(f), .32f); iv.can = () => Social.Online(f.uid) != null && Net.role != Net.Role.Client; Big(b, .21f, -.20f, .36f, .09f, sure ? "REALLY REMOVE?" : "REMOVE FRIEND", UI.Red, () => { if (!sure) { sure = true; return; } Social.Remove(f); view = null; sure = false; }, .27f); }
            else { bool ask = Social.Asked(f.uid), no = Social.Blocked(f.uid); var ad = Big(b, 0, -.20f, .36f, .09f, no ? "BLOCKED" : ask ? "ASKED" : "ADD FRIEND", ask || no ? UI.Wood : UI.Green, () => Social.Ask(f), .30f); ad.can = () => !Social.Asked(f.uid) && !Social.Blocked(f.uid); }
            Big(b, -.42f, -.33f, .30f, .08f, "BACK", UI.Wood, () => { view = null; sure = false; }, .30f); if (Social.Blocked(f.uid)) Big(b, 0, -.33f, .30f, .08f, "UNBLOCK", UI.Blue, () => Social.Unblock(f), .29f); else Big(b, 0, -.33f, .30f, .08f, "BLOCK", UI.Red, () => { Social.Block(f); view = null; }, .30f); Big(b, .42f, -.33f, .30f, .08f, "REPORT", UI.Red, () => { report = true; sure = false; }, .30f);
        }
        /// <summary>What to do about somebody who is mean. The report itself goes through the headset's own menu, which sends it to the makers of the game.</summary>
        static void Report(Transform b)
        {
            var f = view; bool done = Social.Blocked(f.uid); UI.Label(b, "REPORT " + f.name.ToUpper(), .66f, new Vector2(0, .165f), new Color(1, .75f, .5f)); var l = UI.Label(b, "<color=#FFD98A>1.</color>  Press BLOCK. " + f.name + " can't join your games, invite you or send you requests any more.\n<color=#FFD98A>2.</color>  Press the Meta button on your right controller and choose <color=#FFD98A>Report Abuse</color>. Write down the name " + f.name + " and what happened.\n<size=80%><color=#B8AE9E>You see Report Abuse if you got the game from Meta's store.</color></size>", .33f, new Vector2(0, .105f), UI.Cream, 1.08f, TextAlignmentOptions.TopLeft); l.rectTransform.pivot = new Vector2(.5f, 1); l.lineSpacing = 8;
            Big(b, -.21f, -.33f, .36f, .08f, "BACK", UI.Wood, () => { report = false; if (done) view = null; }, .30f); var q = Big(b, .21f, -.33f, .36f, .08f, done ? "BLOCKED" : "BLOCK", done ? UI.Wood : UI.Red, () => Social.Block(f), .30f); q.can = () => !Social.Blocked(f.uid);
        }
        static void Keys(Transform b, float x, float y, Action<char> hit, Action del) { const string k = "ABCDEFGHIJKLMNOPQRSTUVWXYZ"; for (int i = 0; i < 28; i++) { float px = x + (i % 7 - 3) * .083f, py = y - i / 7 * .083f; if (i < 26) { char c = k[i]; Big(b, px, py, .076f, .075f, c.ToString(), UI.Grey, () => hit(c), .36f); } else if (i == 26) Big(b, px + .041f, py, .158f, .075f, "DELETE", UI.Red, del, .24f); } }
        static string Nice(string s) => s.Length == 0 ? "" : char.ToUpper(s[0]) + s.Substring(1).ToLower();
        static void Find(Transform b)
        {
            UI.Label(b, typed == "" ? "<color=#8F8778>type a name...</color>" : Nice(typed) + "_", .42f, new Vector2(-.34f, .165f), Color.white); Keys(b, -.34f, .075f, c => { if (typed.Length < 12) typed += c; page = 0; }, () => { if (typed.Length > 0) typed = typed.Substring(0, typed.Length - 1); page = 0; }); var l = Social.Search(typed); UI.Label(b, typed == "" ? "PLAYERS AROUND YOU" : "FOUND " + l.Count, .27f, new Vector2(.32f, .185f), gold); if (l.Count == 0) { UI.Label(b, typed == "" ? "Nobody else is playing on\nthis Wi-Fi right now.\n\nPlay with somebody and they\nshow up here too." : "Nobody with that name.\nPlay with them first, then\nthey show up here.", .27f, new Vector2(.32f, .0f), UI.Cream, .58f); return; } const int per = 5; page = Mathf.Clamp(page, 0, (l.Count - 1) / per);
            for (int i = 0; i < per && page * per + i < l.Count; i++) { var (f, here) = l[page * per + i]; float y = .125f - i * .095f; Name(b, f, .04f, y, here ? "here now" : Social.Around(f.uid) ? "playing with you" : "you played together", here || Social.Around(f.uid)); bool fr = Social.IsFriend(f.uid), ask = Social.Asked(f.uid); var q = Big(b, .455f, y, .14f, .074f, fr ? "FRIEND" : ask ? "ASKED" : "ADD", fr ? UI.Gold : ask ? UI.Wood : UI.Green, () => Social.Ask(f), .23f); q.can = () => !fr && !ask; Big(b, .585f, y, .105f, .074f, "MORE", UI.Wood, () => View(f), .21f); } Pages(b, l.Count, per, .32f);
        }
        static void Requests(Transform b)
        {
            var d = Save.D.friends; UI.Label(b, "THEY ASKED YOU", .28f, new Vector2(-.32f, .180f), gold); UI.Label(b, "YOU ASKED THEM", .28f, new Vector2(.34f, .180f), gold); if (d.wants.Count == 0) UI.Label(b, "No requests right now", .27f, new Vector2(-.32f, .05f), UI.Cream); if (d.asked.Count == 0) UI.Label(b, "Nobody is waiting", .27f, new Vector2(.34f, .05f), UI.Cream);
            for (int i = 0; i < Mathf.Min(5, d.wants.Count); i++) { var f = d.wants[i]; float y = .110f - i * .098f; Name(b, f, -.62f, y, Social.Around(f.uid) ? "here now" : "not here now", Social.Around(f.uid)); Big(b, -.235f, y, .105f, .076f, "YES", UI.Green, () => Social.Accept(f), .28f); Big(b, -.12f, y, .105f, .076f, "NO", UI.Red, () => Social.Decline(f), .28f); Big(b, -.005f, y, .105f, .076f, "MORE", UI.Wood, () => View(f), .21f); }
            for (int i = 0; i < Mathf.Min(5, d.asked.Count); i++) { var f = d.asked[i]; float y = .110f - i * .098f; Name(b, f, .08f, y, Social.Around(f.uid) ? "waiting for an answer" : "gets it when you meet", false); Big(b, .54f, y, .19f, .076f, "CANCEL", UI.Red, () => Social.Cancel(f), .26f); }
        }
        static void Privacy(Transform b)
        {
            var d = Save.D.friends; if (newName != null) { UI.Label(b, "Your new name", .30f, new Vector2(0, .185f), gold); UI.Label(b, Nice(newName) + "_", .60f, new Vector2(0, .115f), Color.white); Keys(b, 0, .02f, c => { if (newName.Length < 12) newName += c; }, () => { if (newName.Length > 0) newName = newName.Substring(0, newName.Length - 1); }); Big(b, .48f, -.13f, .24f, .09f, "SAVE", UI.Green, () => { if (newName.Length < 2) return; if (Words.Bad(newName)) { UI.Toast("PLEASE CHOOSE A DIFFERENT NAME", "", 2.5f, new Color(1, .7f, .5f)); newName = ""; return; } Save.D.name = Nice(newName); newName = null; Save.Dirty(); Player.Me.SetInfo(Save.D.name, Save.D.fur, Save.D.hat); Player.Me.SendInfo(); Social.Soon(); }, .32f); Big(b, .48f, -.24f, .24f, .09f, "BACK", UI.Wood, () => newName = null, .30f); return; }
            string[] who = { "EVERYONE", "FRIENDS ONLY", "NOBODY" }, join = { "EVERYONE ON THIS WI-FI", "FRIENDS ONLY", "ONLY WITH INVITE OR CODE" }; void Row(int i, string a, string v, Color c, Action act) { float y = .160f - i * .088f; var l = UI.Label(b, a, .32f, new Vector2(-.60f, y), UI.Cream, 0, TextAlignmentOptions.Left); l.rectTransform.pivot = new Vector2(0, .5f); Big(b, .30f, y, .58f, .078f, v, c, () => { act(); Save.Dirty(); Social.changes++; Social.Soon(); }, .28f); }
            Row(0, "My name", Save.D.name + "   <size=75%>(change)", UI.Wood, () => newName = ""); Row(1, "Who can see me", who[d.seeMe], d.seeMe == 0 ? UI.Green : d.seeMe == 1 ? UI.Blue : UI.Red, () => d.seeMe = (d.seeMe + 1) % 3); Row(2, "Who can join my games", join[d.joinMe], d.joinMe == 0 ? UI.Green : d.joinMe == 1 ? UI.Blue : UI.Red, () => d.joinMe = (d.joinMe + 1) % 3); Row(3, "Friend requests", d.requests ? "ON" : "OFF", d.requests ? UI.Green : UI.Red, () => d.requests = !d.requests); Row(4, "Invites", d.invites ? "ON" : "OFF", d.invites ? UI.Green : UI.Red, () => d.invites = !d.invites); Row(5, "Online play", Party.Allowed ? "ON" : "ONLY THIS WI-FI", Party.Allowed ? UI.Green : UI.Red, () => { if (Party.Allowed) { if (Net.Online || Party.busy) { UI.Toast("LEAVE THE GAME FIRST", "", 2, new Color(1, .7f, .5f)); return; } Party.Allow(false); } else { Party.Allow(true); UI.Toast("ONLINE PLAY IS ON", "For players aged 13 and older. Never use your real name", 4, new Color(1, .85f, .4f)); } });
            if (Save.D.online != "" && Party.mode == Party.Mode.Alone) Big(b, d.blocked.Count > 0 ? .33f : 0, -.365f, .60f, .066f, "DELETE MY ONLINE NUMBER", UI.Wood, Party.ForgetMe, .23f); if (d.blocked.Count > 0) { var f = d.blocked[0]; Big(b, Save.D.online != "" && Party.mode == Party.Mode.Alone ? -.31f : 0, -.365f, .60f, .066f, "UNBLOCK " + f.name + (d.blocked.Count > 1 ? "  (" + (d.blocked.Count - 1) + " more)" : ""), UI.Wood, () => Social.Unblock(f), .23f); }
        }
    }
}
