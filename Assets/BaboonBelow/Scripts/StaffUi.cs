using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>Everything about moderators that you press: the keypad at their doors, the small menu, the sign and the owner's board.</summary>
    public static class StaffUi
    {
        const int CodeLen = 12, NameLen = 14; const float W = .43f, H = .50f;
        static readonly Color silver = new Color(.72f, .77f, .84f), blue = new Color(.07f, .11f, .21f), ice = new Color(.70f, .86f, 1), red = new Color(.86f, .08f, .06f), bad = new Color(1, .6f, .45f);
        static Transform Panel(string title, float w, float h) => UI.Open(title, w, h, null, .64f);
        static Btn At(Transform p, float x, float y, float w, float h, string s, Color c, Action a, float size = .28f) => new Btn(p, new Vector3(x, y, -.012f), w, h, s, c, a, size);
        static bool Pc => Application.platform != RuntimePlatform.Android;

        // ---------- the code at a moderator's door
        static string typed = ""; static int door; static bool wait; static Transform pad; static TextMeshPro shown, note;
        /// <summary>Opens the keypad of a door.</summary>
        public static void Keypad(int room)
        {
            typed = ""; wait = false; door = room; if (!Party.Allowed) { var q = Panel("ROOM " + (room + 1), .86f, .42f); UI.Label(q, "Online play is off.\nAllow it at the Code Machine first.", .36f, new Vector2(0, .03f), UI.Cream, .80f); At(q, 0, -.14f, .26f, .07f, "CLOSE", UI.Wood, UI.Close); return; }
            var p = pad = Panel("CODE FOR ROOM " + (room + 1), .86f, .66f); shown = UI.Label(p, "", .50f, new Vector2(0, .205f), Color.white); note = UI.Label(p, "", .27f, new Vector2(0, .142f), UI.Cream, .82f); const string k = Owner.Abc;
            for (int i = 0; i < k.Length; i++) { char c = k[i]; At(p, (i % 8 - 3.5f) * .094f, .075f - i / 8 * .082f, .086f, .074f, c.ToString(), UI.Grey, () => { if (typed.Length < CodeLen && !wait) typed += c; Typed(); }, .38f); }
            At(p, -.305f, -.275f, .20f, .078f, "DELETE", UI.Red, () => { if (typed.Length > 0 && !wait) typed = typed.Substring(0, typed.Length - 1); Typed(); });
            At(p, 0, -.275f, .36f, .078f, "OPEN THE DOOR", UI.Green, () => { wait = true; Typed(); Staff.Try(door, typed, Tried); }, .30f).can = () => typed.Length == CodeLen && !wait; At(p, .305f, -.275f, .20f, .078f, "CLOSE", UI.Wood, UI.Close);
            if (Pc) At(p, .36f, .285f, .11f, .055f, "PASTE", UI.Blue, () => { if (!wait) typed = Clip(GUIUtility.systemCopyBuffer); Typed(); }, .24f); Typed();
        }
        static string Clip(string s) { var o = ""; foreach (char c in (s ?? "").ToUpperInvariant()) if (Owner.Abc.IndexOf(c) >= 0 && o.Length < CodeLen) o += c; return o; }
        static void Typed(string why = null)
        {
            if (!shown) return; string s = ""; for (int i = 0; i < CodeLen; i++) s += (i > 0 && i % 4 == 0 ? " - " : "") + (i >= typed.Length ? "<color=#8F8778>_</color>" : i < typed.Length - 4 ? "<color=#8FC4FF>*</color>" : typed[i].ToString()); shown.text = s; note.text = wait ? "Checking..." : why ?? "12 letters and numbers. The owner gives you the code"; note.color = why == null || wait ? UI.Cream : bad;
        }
        static void Tried(string why)
        {
            wait = false; if (why != null) { Snd.Ui("deny"); if (pad) Typed(why); else UI.Toast("NO", why, 3, bad); return; }
            typed = ""; Snd.Jingle("j_clear"); Fx.Burst(Fx.T.Star, Rig.I.head + Rig.I.Flat * 1.1f, 26, 2.6f, .28f, 1, ice); int n = door + 1; UI.Toast("ROOM " + n + " IS YOURS!", "You are a moderator now", 5, ice);
            var p = Panel("ROOM " + n + " IS YOURS!", .80f, .44f); UI.Label(p, "Choose the name on the sign above your door.\n" + (Inp.mode == Inp.Mode.Desktop ? "Press Q" : "Press X on your left controller") + " for your menu.", .28f, new Vector2(0, .05f), UI.Cream, .74f); At(p, -.19f, -.13f, .34f, .08f, "CHOOSE THE NAME", UI.Green, NameSign); At(p, .19f, -.13f, .34f, .08f, "LATER", UI.Wood, UI.Close);
        }

        // ---------- the letters for the sign above my door
        /// <summary>Opens the letters for the sign above my own door.</summary>
        public static void NameSign()
        {
            if (!Staff.Is) return; Close(); typed = Staff.Sign(Staff.Mine); if (typed == "ROOM " + (Staff.Mine + 1)) typed = ""; wait = false;
            var p = pad = Panel("THE NAME ON MY DOOR", .86f, .70f); shown = UI.Label(p, "", .50f, new Vector2(0, .222f), Color.white, .80f); note = UI.Label(p, "", .25f, new Vector2(0, .160f), UI.Cream, .82f); const string k = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            for (int i = 0; i < k.Length; i++) { char c = k[i]; At(p, (i % 9 - 4) * .090f, .095f - i / 9 * .078f, .082f, .070f, c.ToString(), UI.Grey, () => Letter(c), .38f); }
            At(p, -.215f, -.225f, .39f, .070f, "SPACE", UI.Grey, () => Letter(' ')); At(p, .215f, -.225f, .39f, .070f, "DELETE", UI.Red, () => { if (typed.Length > 0 && !wait) typed = typed.Substring(0, typed.Length - 1); Named(); });
            At(p, -.215f, -.305f, .39f, .070f, "SAVE", UI.Green, Save_).can = () => typed.Trim().Length > 0 && !wait; At(p, .215f, -.305f, .39f, .070f, "CANCEL", UI.Wood, UI.Close); Named();
        }
        static void Letter(char c) { if (typed.Length < NameLen && !wait && (c != ' ' || typed.Length > 0)) typed += c; Named(); }
        static void Named(string why = null) { if (!shown) return; shown.text = typed + (typed.Length < NameLen ? "<color=#8F8778>_</color>" : ""); note.text = wait ? "Saving..." : why ?? "At most " + NameLen + " letters and numbers"; note.color = why == null || wait ? UI.Cream : bad; }
        static void Save_()
        {
            string s = typed.Trim(); if (s == "") return; if (Words.Bad(s) || Social.Clean(s) != s) { Snd.Ui("deny"); Named("Please choose a nicer name"); return; }
            wait = true; Named(); Staff.Rename(s, why => { wait = false; if (why != null) { Snd.Ui("deny"); if (pad) Named(why); else UI.Toast("NO", why, 3, bad); return; } if (pad) UI.Close(); Snd.Ui("golden", .5f); UI.Toast("SIGN CHANGED", "Your door now says " + s, 3, ice); });
        }

        // ---------- the small menu of a moderator: a board in the left hand, or a panel on the PC
        static Transform hold, face; static string page = "home", key = ""; static Player who; static Bans.Entry entry; static int why, first; static bool sure, was, wasE; static float keyAt; static TextMeshPro foot;
        public static bool On => face; /// <summary>The hand that holds the board does not press it.</summary>
        public static Transform Held => hold;
        static bool Can => Staff.Is && !Owner.Is;
        public static void Close() { if (hold) U.Kill(hold.gameObject); else if (face && UI.panel && face.IsChildOf(UI.panel)) UI.Close(); hold = face = null; page = "home"; sure = false; key = ""; }
        public static void Open(string p = "home")
        {
            if (!Can) return; Close(); page = p; first = 0; Transform parent; if (Inp.mode == Inp.Mode.Desktop || Mod.flat) parent = UI.Open("", W + .06f, H + .06f, null, .58f); else { hold = new GameObject("moderator menu").transform; hold.SetParent(Main.I.transform, false); parent = hold; UI.Slab(hold, new Vector3(0, -H * .5f - .055f, .012f), .030f, .13f, silver, .024f); }
            UI.Slab(parent, new Vector3(0, 0, .022f), W + .03f, H + .03f, silver, .022f); UI.Slab(parent, new Vector3(0, 0, .010f), W, H, blue, .020f); face = new GameObject("face").transform; face.SetParent(parent, false); if (hold) Place(1); Snd.Ui("rune", .5f, 1.4f); Draw();
        }
        static void Place(float k)
        {
            var h = Rig.I.hands[0]; var eye = Rig.I.camT.position; var p = h.pos + Vector3.up * (H * .5f + .115f) + (h.pos - eye).Flat().normalized * .02f; var r = Quaternion.LookRotation(p - eye); hold.position = p; hold.rotation = k >= 1 ? r : Quaternion.Slerp(hold.rotation, r, k);
        }
        public static void Tick(float dt)
        {
            bool x = Inp.L.a; if (x && !was && Can && Run.phase != Phase.Loading && (!UI.PanelOpen || On && !hold)) { if (On) { Close(); Snd.Ui("click", .5f); } else Open(); } was = x; World_();
            if (!On) return; if (!Can || Run.phase == Phase.Loading) { Close(); return; } if (hold) { Place(U.Damp(18, dt)); if (hold.gameObject.activeSelf == UI.PanelOpen) hold.gameObject.SetActive(!UI.PanelOpen); }
            if (who != null && Player.Get(who.id) != who) { who = null; if (page == "player" || page == "ban") { page = "players"; key = ""; } }
            if (Time.unscaledTime < keyAt) return; keyAt = Time.unscaledTime + .1f; if (Key() != key) Draw(); if (foot && foot.text != Staff.state) foot.text = Staff.state;
        }
        static string Key() { string k = page + first + sure + why + "/" + Staff.changes + "/" + Bans.changes + "/" + (int)Run.phase; foreach (var p in Player.All) k += "," + p.id + p.name + p.knows + p.owner + p.staff; return k; }
        static void Clear() { for (int i = face.childCount - 1; i >= 0; i--) { var c = face.GetChild(i).gameObject; c.SetActive(false); U.Kill(c); } foot = null; }
        static Btn B(float col, float row, string s, Color c, Action a, bool wide = false, float size = .27f) => new Btn(face, new Vector3(wide ? 0 : (col - .5f) * .203f, H * .5f - .105f - row * .064f, -.012f), wide ? .396f : .193f, .056f, s, c, () => { a(); key = ""; keyAt = 0; }, size);
        static TextMeshPro Say(string s, float row, Color c, float size = .24f) => UI.Label(face, s, size, new Vector2(0, H * .5f - .105f - row * .064f), c, W * .92f);
        static void To(string p) { page = p; first = 0; sure = false; }
        static void Back(string p) => B(0, 5.55f, "BACK", UI.Wood, () => To(p)); static void Shut() => B(1, 5.55f, "CLOSE", UI.Wood, Close);
        static void Head(string s) { var t = UI.Label(face, s, .44f, new Vector2(0, H * .5f - .038f), ice, 0); PartyUi.Fit(t, W * .94f); }
        static readonly (string s, long t)[] times = { ("1 HOUR", 3600), ("1 DAY", 86400), ("1 WEEK", 604800), ("FOREVER", 0) };
        static void Draw()
        {
            key = Key(); Clear(); switch (page)
            {
                case "players": Players(); break; case "player": One(); break; case "ban": Ban(); break; case "bans": MyBans(); break; case "entry": Lift(); break;
                default:
                    {
                        Head("MODERATOR"); B(0, 0, "PLAYERS", UI.Blue, () => To("players"), true); B(0, 1, "MY BANS", UI.Red, () => To("bans"), true); if (Run.phase == Phase.Camp) B(0, 2, "MY ROOM", UI.Purple, () => { Close(); ModHall.Go(Staff.Mine); }, true); B(0, 3, "CLOSE", UI.Wood, Close, true); if (!Net.Online) Say("To meet players, open a game\nat the Code Machine", 4.4f, UI.Cream, .215f); break;
                    }
            }
        }
        static void Players()
        {
            Head("PLAYERS"); var l = new List<Player>(); foreach (var q in Player.All) if (!q.local) l.Add(q); if (l.Count == 0) Say("Nobody else is here right now", .5f, UI.Cream); first = first < l.Count ? first : 0;
            for (int i = first; i < l.Count && i < first + 6; i++) { var p = l[i]; bool ok = Staff.MayTouch(p); var b = B(0, (i - first) * .9f, p.name + "  <size=75%>" + (p.owner ? "OWNER" : p.staff >= 0 ? "MODERATOR" : "level " + p.level), ok ? UI.Blue : UI.Grey, () => { who = p; To("player"); }, true); b.can = () => Staff.MayTouch(p); }
            Back("home"); if (l.Count > 6) B(1, 5.55f, "MORE", UI.Wood, () => first = first + 6 >= l.Count ? 0 : first + 6); else Shut();
        }
        static void One()
        {
            if (who == null || !Staff.MayTouch(who)) { To("players"); Players(); return; } var p = who; Head(p.name.ToUpper());
            var k = B(0, .5f, p.id == 0 ? "IS THE HOST" : sure ? "REALLY?" : "SEND HOME", UI.Red, () => { if (!sure) { sure = true; return; } sure = false; Staff.Home(p); To("players"); }, true); k.can = () => p.id != 0 && Staff.MayTouch(p);
            B(0, 2, "BAN...", UI.Red, () => { why = 0; To("ban"); }, true).can = () => Staff.MayTouch(p); foot = Say(Staff.state, 4.3f, ice, .22f); Back("players"); Shut();
        }
        static void Ban()
        {
            if (who == null || !Staff.MayTouch(who)) { To("players"); Players(); return; } var p = who; Head("BAN " + p.name.ToUpper() + "?"); B(0, 0, "REASON: " + Bans.Why[why].ToUpper(), UI.Purple, () => why = (why + 1) % Bans.Why.Length, true);
            for (int i = 0; i < 4; i++) { var t = times[i]; B(i % 2, 1 + i / 2, t.s, UI.Red, () => { if (!Staff.MayTouch(p)) return; Staff.Ban(p.uid, p.name, t.t, why); Snd.Ui("thunder", .6f); UI.Toast("BANNED!", p.name + "  -  " + t.s.ToLower(), 3.5f, bad); To("players"); }); }
            B(0, 3, "JUST KIDDING", UI.Green, () => To("player"), true); Say("Banned players can still play alone.\nYou can take a ban back under MY BANS.", 4.25f, UI.Cream, .215f); Shut();
        }
        static void MyBans()
        {
            Head("MY BANS"); var l = Staff.mine.FindAll(e => e.On); if (l.Count == 0) Say("You have not banned anybody.", .5f, UI.Cream); first = first < l.Count ? first : 0;
            for (int i = first; i < l.Count && i < first + 4; i++) { var e = l[i]; B(0, i - first, Bans.Name(e) + "  <size=75%>" + Bans.Until(e), UI.Red, () => { entry = e; To("entry"); }, true); }
            foot = Say(Staff.state, 4.4f, ice, .22f); Back("home"); if (l.Count > 4) B(1, 5.55f, "MORE", UI.Wood, () => first = first + 4 >= l.Count ? 0 : first + 4); else Shut();
        }
        static void Lift()
        {
            var e = entry; if (e == null || !Staff.mine.Contains(e)) { To("bans"); MyBans(); return; } Head(Bans.Name(e).ToUpper()); Say("Banned " + Bans.Until(e) + "\nfor " + Bans.Why[Mathf.Clamp(e.why, 0, Bans.Why.Length - 1)], .5f, UI.Cream, .30f);
            B(0, 2, "TAKE THE BAN BACK", UI.Green, () => { UI.Toast("UNBANNED", Bans.Name(e) + " may play online again", 3, new Color(.6f, 1, .7f)); Staff.Lift(e); entry = null; To("bans"); }, true); Back("bans"); Shut();
        }

        // ---------- boards in the world
        sealed class Room { public Transform root, face; public int room, key = -1; public bool sure; }
        static readonly List<Room> rooms = new List<Room>(); static readonly List<Btn> press = new List<Btn>(); static readonly Btn[] rows = new Btn[Staff.Rooms]; static int boardKey = -1;
        /// <summary>The board inside a moderator's room: change the sign, badge, open the menu, log out.</summary>
        public static void RoomBoard(Transform parent, int room, Vector3 pos, float yaw)
        {
            var b = UI.Board(parent, pos, yaw, .76f, .60f, "", 4, false); rooms.Add(new Room { root = b, room = room });
        }
        static Btn W_(Btn b) { press.RemoveAll(x => !x.t); press.Add(b); return b; }
        static void DrawRoom(Room m)
        {
            if (m.face) { m.face.gameObject.SetActive(false); U.Kill(m.face.gameObject); } var f = m.face = new GameObject("face").transform; f.SetParent(m.root, false); int r = m.room, n = r + 1;
            if (Staff.Mine == r && !Owner.Is)
            {
                UI.Label(f, "MY ROOM", .70f, new Vector2(0, .235f), ice);
                W_(At(f, 0, .125f, .66f, .085f, "CHANGE MY SIGN", UI.Blue, NameSign, .36f)); W_(At(f, 0, .025f, .66f, .085f, "MY BADGE  " + (Save.D.badge ? "ON" : "OFF"), Save.D.badge ? UI.Green : UI.Grey, () => { Staff.Badge(!Save.D.badge); m.key = -1; }, .36f)); W_(At(f, 0, -.075f, .66f, .085f, "OPEN MY MENU", UI.Purple, () => Open(), .36f));
                W_(At(f, 0, -.205f, .66f, .085f, m.sure ? "REALLY? YOU NEED YOUR CODE TO COME BACK" : "LOG OUT", UI.Red, () => { if (!m.sure) { m.sure = true; m.key = -1; return; } m.sure = false; m.key = -1; Close(); Staff.LogOut(); UI.Toast("LOGGED OUT", "Type the code at the door to come back", 3.5f, ice); }, .32f));
            }
            else { m.sure = false; UI.Label(f, "ROOM " + n, .80f, new Vector2(0, .17f), ice); UI.Label(f, Staff.Claimed(r) ? "This room belongs to\n" + Staff.Sign(r) : "Nobody has this room yet", .50f, new Vector2(0, -.03f), UI.Cream, .70f); }
        }
        /// <summary>The owner's list of all moderators in the golden room. Every row has a button that takes the powers away.</summary>
        public static void Board(Transform room)
        {
            var b = UI.Board(room, new Vector3(World.Rx0 + .22f, 1.12f, 17.55f), 90, 1.30f, .78f, "", 4, false); boardKey = -1; UI.Label(b, "MY MODERATORS", .72f, new Vector2(0, .318f), new Color(1, .84f, .36f));
            for (int i = 0; i < Staff.Rooms; i++) { int k = i; rows[i] = At(b, -.15f, .205f - i * .105f, .88f, .090f, "ROOM " + (i + 1), UI.Grey, () => { }, .40f); unmod[i] = W_(At(b, .455f, .205f - i * .105f, .27f, .090f, "UNMOD", UI.Red, () => Ask(k), .40f)); unmod[i].can = () => Owner.Is && Staff.Claimed(k); }
            UI.Label(b, "Free rooms show the code you can give away", .30f, new Vector2(0, -.335f), UI.Cream, 1.2f);
        }
        static readonly Btn[] unmod = new Btn[Staff.Rooms];
        static void Ask(int r)
        {
            if (!Owner.Is || !Staff.Claimed(r)) return; var p = Panel("UNMOD " + Staff.Sign(r).ToUpper() + "?", .84f, .52f); p.position += Vector3.up * .24f; UI.Label(p, "Moderator of room " + (r + 1) + ". The room gets a new code.", .28f, new Vector2(0, .115f), UI.Cream, .78f);
            At(p, 0, .035f, .72f, .08f, "UNMOD AND UNDO THEIR BANS", UI.Red, () => Unmod(r, true), .32f); At(p, 0, -.060f, .72f, .08f, "UNMOD, KEEP THEIR BANS", UI.Red, () => Unmod(r, false), .32f); At(p, 0, -.175f, .72f, .08f, "NO", UI.Green, UI.Close, .36f);
        }
        /// <summary>Takes the powers away, from the board or from the owner's menu.</summary>
        public static void Unmod(int r, bool undo)
        {
            UI.Close(); string name = Staff.Sign(r); Staff.Remove(r, undo, no => { boardKey = -1; if (no != null) { Snd.Ui("deny"); UI.Toast("THAT DID NOT WORK", no, 3.5f, bad); return; } Snd.Ui("thunder", .6f); UI.Toast("UNMODDED", name + " is not a moderator any more. Room " + (r + 1) + " has a new code", 4, new Color(1, .84f, .36f)); });
        }
        static string Dashed(string c) { string s = ""; for (int i = 0; i < c.Length; i++) s += (i > 0 && i % 4 == 0 && c[i] != '-' && c.IndexOf('-') < 0 ? "-" : "") + c[i]; return s; }
        static void Rows()
        {
            for (int i = 0; i < Staff.Rooms; i++)
            {
                var b = rows[i]; if (b == null || !b.t) return; bool on = Staff.Claimed(i); string code = Owner.Is && !on ? Dashed(Staff.Code(i)) : "";
                b.label.text = "ROOM " + (i + 1) + "   " + (on ? Staff.Sign(i) : code == "" ? "free" : "free   <color=#FFD36B>" + code + "</color>"); b.Color_(on ? UI.Blue : UI.Grey);
            }
        }
        /// <summary>Boards look again only when something changed. On the PC, E presses the button you look at.</summary>
        static void World_()
        {
            int k = Staff.changes * 64 + (Staff.Mine + 1) * 8 + (Owner.Is ? 4 : 0) + (Save.D.badge ? 2 : 0);
            for (int i = rooms.Count - 1; i >= 0; i--) { var m = rooms[i]; if (!m.root) { rooms.RemoveAt(i); continue; } if (m.key != k) { m.key = k; DrawRoom(m); } }
            if (boardKey != k) { boardKey = k; Rows(); }
            bool e = Inp.R.trig > .5f; if (Inp.mode == Inp.Mode.Desktop && e && !wasE && !UI.PanelOpen) for (int i = press.Count - 1; i >= 0; i--) { var b = press[i]; if (!b.Shown) { if (!b.t) press.RemoveAt(i); continue; } if (b.hot > .5f && (b.t.position - Rig.I.head).sqrMagnitude < 5) { b.Press(-1); break; } } wasE = e;
        }
    }
}
