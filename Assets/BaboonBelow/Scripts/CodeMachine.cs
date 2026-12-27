using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>What the Code Machine shows: single player, public games and your own code. The friends board and the menu show the same page.</summary>
    public static class PartyUi
    {
        static int page, first, then; static string typed = ""; static float seenAt;
        static readonly Color gold = new Color(1, .85f, .45f), green = new Color(.6f, 1, .7f), warn = new Color(1, .72f, .5f), grey = new Color(.72f, .68f, .62f);
        /// <summary>The machine has a taller screen than the friends board, so everything gets more room and bigger letters there.</summary>
        static float K = 1, F = 1;
        static Btn Big(Transform b, float x, float y, float w, float h, string s, Color c, Action a, float size = .28f) => new Btn(b, new Vector3(x, y * K, -.014f), w, h * K, s, c, a, size * F);
        static TextMeshPro Say(Transform b, string s, float size, Vector2 at, Color c, float width = 0, TextAlignmentOptions al = TextAlignmentOptions.Center) => UI.Label(b, s, size * F, new Vector2(at.x, at.y * K), c, width, al);
        public static void Reset() { page = first = 0; typed = ""; }
        /// <summary>Opens one page. Only the test robot uses it.</summary>
        public static void Test(int p, string text = "") { page = p; first = 0; typed = text; }
        /// <summary>When this changes, the screen has to be drawn again.</summary>
        public static string Key() => page + "/" + first + "/" + typed + "/" + Party.changes + "/" + Party.busy + Party.internet + (int)Party.mode + "/" + (int)Net.role + Net.joining + Player.All.Count + "/" + Social.changes;
        /// <summary>Somebody stands in front of a screen: keep the list of games fresh.</summary>
        public static void Near() { seenAt = Time.unscaledTime; if (page == 1 && !Party.busy && !Net.Online) Party.Look(); }
        /// <summary>Nobody looks any more: the next visitor starts at the first page.</summary>
        public static void Tick() { if (page != 0 && Time.unscaledTime - seenAt > 12) Reset(); }
        /// <summary>Writes something as big as it fits.</summary>
        public static TextMeshPro Fit(TextMeshPro t, float max) { float w = t.preferredWidth; if (w > max) t.fontSize *= max / w; return t; }

        public static void Draw(Transform b, Action<Buddy> look, float k = 1, float f = 1) { K = k; F = f; if (Party.busy || Net.joining) Busy(b); else if (Net.Online) Inside(b, look); else if (page == 1) Public(b); else if (page == 2) Own(b); else if (page == 3) Ask(b); else Home(b); }
        static void Go(int p, bool ask) { page = ask ? 3 : p; then = p; first = 0; typed = ""; Near(); }
        static void Home(Transform b)
        {
            Say(b, "HOW DO YOU WANT TO PLAY?", .46f, new Vector2(0, .168f), gold); void Card(float x, string a, string s, Color c, Action act, bool ok = true) { var q = Big(b, x, .015f, .40f, .235f, a + "\n<size=60%>" + s, c, act, .42f); q.can = () => ok; q.label.lineSpacing = 6; }
            Card(-.42f, "SINGLE PLAYER", "Just you.\nNobody can join.", UI.Gold, () => { Party.Alone(); Snd.Ui("cheer", .5f); UI.Toast("SINGLE PLAYER", "Nobody can join. Go through the gate to start!", 3.5f, new Color(1, .85f, .35f)); }); Card(0, "PUBLIC GAME", Social.Hidden ? "Only with a headset.\nThis is the private test mode." : "Play with anyone.\nYou get a random code.", UI.Green, () => Go(1, !Party.Allowed), !Social.Hidden); Card(.42f, "MY OWN CODE", "Pick a secret word. Friends\ntype the same one.", UI.Blue, () => Go(2, !Party.Asked));
            Say(b, Party.say != "" ? Party.say : "You are playing alone right now", .34f, new Vector2(0, -.150f), Party.say != "" ? warn : UI.Cream, 1.2f); Say(b, "GAMES ON YOUR WI-FI", .32f, new Vector2(0, -.215f), gold); var l = Social.seen.FindAll(s => s.host && s.join < 2 && (s.join == 0 || Social.IsFriend(s.b.uid)));
            if (l.Count == 0) Say(b, "Nobody has an open game right now", .31f, new Vector2(0, -.280f), grey); for (int i = 0; i < Mathf.Min(3, l.Count); i++) { var g = l[i]; Big(b, l.Count == 1 ? 0 : l.Count == 2 ? -.21f + i * .42f : -.42f + i * .42f, -.295f, .40f, .082f, "JOIN " + g.b.name + "  " + g.players + "/4", UI.Blue, () => Party.Visit(g.ep.Address.ToString()), .27f); }
        }
        /// <summary>Comes up once, before the game talks to the internet for the first time.</summary>
        static void Ask(Transform b)
        {
            Say(b, "PLAYING ONLINE", .56f, new Vector2(0, .150f), gold); var t = Say(b, "To find other players, the game talks to servers of the company Unity. They see your internet address and a random number, never who you are.\nOther players see your player name <color=#FFD98A>" + Save.D.name + "</color>, so never use your real name.\n<color=#FFD98A>Online play is for players aged 13 and older.</color>", .365f, new Vector2(0, .092f), UI.Cream, 1.16f, TextAlignmentOptions.Top); t.rectTransform.pivot = new Vector2(.5f, 1); t.lineSpacing = 8;
            Big(b, -.36f, -.290f, .48f, .115f, "YES, PLAY ONLINE", UI.Green, () => { Party.Allow(true); page = then; Near(); }, .34f); Big(b, .11f, -.290f, .40f, .115f, "ONLY THIS WI-FI", UI.Blue, () => { Party.Allow(false); page = 2; Near(); }, .30f); Big(b, .47f, -.290f, .26f, .115f, "BACK", UI.Wood, () => page = 0, .30f);
        }
        static void Public(Transform b)
        {
            const float x = -.36f; Big(b, x, .105f, .52f, .15f, "JOIN ANY GAME", UI.Green, Party.Any, .42f); Big(b, x, -.050f, .52f, .12f, "OPEN A NEW ONE", UI.Blue, Party.New, .36f); Say(b, "A new game gets a random code.\nUp to 4 baboons play together.", .30f, new Vector2(x, -.175f), UI.Cream, .60f); Big(b, x, -.310f, .30f, .085f, "BACK", UI.Wood, () => page = 0, .30f);
            var l = Party.games; Say(b, l.Count == 0 ? "PUBLIC GAMES" : "PUBLIC GAMES  (" + l.Count + ")", .40f, new Vector2(.30f, .170f), gold); if (l.Count == 0) { Say(b, Party.say != "" ? Party.say : !Party.looked ? "Looking..." : "No open games right now.\nOpen one! Others see it\nin this list.", .38f, new Vector2(.30f, -.02f), Party.say != "" ? warn : UI.Cream, .60f); return; }
            const int per = 5; first = Mathf.Clamp(first, 0, (l.Count - 1) / per); for (int i = 0; i < per && first * per + i < l.Count; i++)
            {
                var g = l[first * per + i]; float y = .100f - i * .088f; var a = Say(b, g.code + "\n<size=62%><color=#FFD98A>" + g.players + "/4 players, " + (g.floor > 0 ? "floor " + g.floor : "in the castle") + "</color></size>", .38f, new Vector2(-.03f, y), Color.white, 0, TextAlignmentOptions.Left); a.rectTransform.pivot = new Vector2(0, .5f); a.lineSpacing = -14; Big(b, .545f, y, .17f, .076f, "JOIN", UI.Green, () => Party.Join(g), .32f);
            }
            if (l.Count > per) { int last = (l.Count - 1) / per; var p = Big(b, .17f, -.345f, .12f, .066f, "<", UI.Wood, () => first--, .36f); p.can = () => first > 0; var n = Big(b, .43f, -.345f, .12f, .066f, ">", UI.Wood, () => first++, .36f); n.can = () => first < last; Say(b, first + 1 + "/" + (last + 1), .26f, new Vector2(.30f, -.345f), UI.Cream); }
        }
        static void Own(Transform b)
        {
            Say(b, typed == "" ? "<color=#8F8778><size=60%>type your code...</size></color>" : typed + (typed.Length < Party.Max ? "<color=#8F8778>_</color>" : ""), .92f, new Vector2(-.19f, .160f), Color.white); string[] rows = { "1234567890", "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" };
            for (int r = 0; r < 4; r++) for (int i = 0; i < rows[r].Length; i++) { char c = rows[r][i]; Big(b, -.5635f + i * .083f + (r == 2 ? .0415f : 0), .055f - r * .083f, .076f, .075f, c.ToString(), r == 0 ? UI.Wood : UI.Grey, () => { if (typed.Length < Party.Max) typed += c; }, .38f); } Big(b, .1005f, .055f - 3 * .083f, .242f, .075f, "DELETE", UI.Red, () => { if (typed.Length > 0) typed = typed.Substring(0, typed.Length - 1); }, .28f);
            string old = Party.Norm(Save.D.myCode); var go = Big(b, .455f, .010f, .32f, .165f, "GO!", UI.Green, () => Party.Go(typed), .62f); go.can = () => typed.Length >= Party.Min; var la = Big(b, .455f, -.120f, .32f, .080f, old == "" ? "NO LAST CODE" : "LAST: " + old, UI.Gold, () => typed = old, .27f); la.can = () => old != ""; Big(b, .455f, -.215f, .32f, .080f, "BACK", UI.Wood, () => page = 0, .30f);
            Say(b, Party.say != "" ? Party.say : (Party.Allowed ? "Everyone who types the same code plays together, on any Wi-Fi in the world.\nPick one that strangers can't guess. " : "Everyone on this Wi-Fi who types the same code plays together.\n") + Party.Min + " to " + Party.Max + " letters or numbers.", .29f, new Vector2(0, -.320f), Party.say != "" ? warn : UI.Cream, 1.22f);
        }
        static void Busy(Transform b) { Say(b, Party.say != "" ? Party.say : "Joining...", .60f, new Vector2(0, .05f), Color.white, 1.2f); Big(b, 0, -.20f, .36f, .10f, "CANCEL", UI.Red, () => { page = 0; Party.Alone("Cancelled"); }, .34f); }
        static void Inside(Transform b, Action<Buddy> look)
        {
            bool open = Party.mode == Party.Mode.Public, host = Net.role == Net.Role.Host; Say(b, (Party.code == "" ? "SAME WI-FI" : open ? "PUBLIC GAME" : "PRIVATE GAME") + "     <color=#FFFFFF>" + Player.All.Count + " of 4 players</color>", .34f, new Vector2(0, .175f), open ? green : gold); Fit(Say(b, Party.code == "" ? "NO CODE" : Party.code, 1.75f, new Vector2(0, .068f), new Color(1, .85f, .35f)), 1.16f);
            var t = Say(b, Party.code == "" ? "" : open ? "Anyone can join. Friends can also type this code into their Code Machine." : "Tell your friends this code. They type it into their Code Machine" + (Party.Allowed ? ", on any Wi-Fi." : "."), .28f, new Vector2(-.33f, -.045f), UI.Cream, .56f, TextAlignmentOptions.Top); t.rectTransform.pivot = new Vector2(.5f, 1);
            string s = Party.say != "" ? Party.say : host && !Party.internet && Party.Allowed && Party.code != "" ? "Connecting to the internet..." : !host ? "The host starts the run" : ""; if (s != "") Say(b, s, .25f, new Vector2(-.33f, -.205f), host ? warn : green, .58f); Big(b, -.33f, -.310f, .36f, .095f, "LEAVE", UI.Red, () => { page = 0; Party.Alone(host ? "You closed your game" : "You left the game"); }, .34f);
            float y = -.045f; foreach (var p in Player.All) { var a = Say(b, p.name + (p == Player.Me ? "  (you)" : "") + "\n<size=68%><color=#FFD98A>level " + p.level + (p.id == 0 ? ",  host" : "") + "</color></size>", .34f, new Vector2(.05f, y), Color.white, 0, TextAlignmentOptions.Left); a.rectTransform.pivot = new Vector2(0, .5f); a.lineSpacing = -12; var f = p.local ? null : Social.Of(p); if (f != null) Big(b, .540f, y, .18f, .072f, "PROFILE", UI.Wood, () => look(f), .25f); y -= .088f; }
        }
    }

    /// <summary>The Code Machine in the castle and the signs that show the code.</summary>
    public static partial class Camp
    {
        public static readonly Vector3 MachineAt = new Vector3(-2.15f, 0, -1.15f); static Transform screen, marker; static string screenKey = "", signKey = ""; static TextMeshPro topT, gateT, gateN; static Material beamM; static bool told; static readonly List<Material> steps = new List<Material>();
        static void Machine()
        {
            var v = (Spawn - MachineAt).Flat().normalized; float yaw = U.YawOf(v); var side = Vector3.Cross(Vector3.up, v); screenKey = signKey = "?"; PartyUi.Reset(); var g = U.Go("code machine", root, Res.Mesh("codemachine"), Res.Char("Machine")).transform; g.localPosition = MachineAt; g.localRotation = Quaternion.Euler(0, yaw, 0); U.Box(g, new Vector3(0, .86f, -.10f), new Vector3(1.80f, 1.72f, .50f), K.World, "code machine");
            screen = UI.Board(root, MachineAt + v * .235f + Vector3.up * .86f, yaw, 1.30f, .80f, "", 8, false); topT = UI.Text(root, "", 1.55f, new Color(1, .86f, .40f)); topT.transform.localPosition = MachineAt + v * .385f + Vector3.up * 1.615f; topT.transform.localRotation = Quaternion.Euler(0, yaw + 180, 0);
            var name = UI.Text(root, "CODE MACHINE", 3.1f, new Color(1, .84f, .35f)); name.transform.localPosition = MachineAt + Vector3.up * 3.02f; name.transform.localRotation = Quaternion.Euler(0, yaw + 180, 0); var sub = UI.Text(root, "Play alone, with anyone or with friends", 1.05f, new Color(1, .95f, .85f)); sub.transform.localPosition = MachineAt + Vector3.up * 2.72f; sub.transform.localRotation = name.transform.localRotation;
            // a bouncing arrow and a beam of light that you can see from everywhere in the hall
            marker = U.Go("arrow", root, Arrow(true), Res.Flat(new Color(1, .72f, .18f), .9f)).transform; marker.localPosition = MachineAt + Vector3.up * 3.62f; beamM = new Material(Res.Fx("fx_glow", true)); beamM.SetColor(P.Color, new Color(1, .70f, .25f, .30f)); for (int i = 0; i < 2; i++) { var q = U.Go("beam", root, Shapes.Quad, beamM).transform; q.localPosition = MachineAt + Vector3.up * 4.4f; q.localRotation = Quaternion.Euler(0, yaw + i * 90, 0); q.localScale = new Vector3(1.5f, 4.6f, 1); }
            // glowing steps on the floor lead from the start to the machine
            steps.Clear(); for (int i = 0; i < 4; i++) { var m = new Material(Res.Fx("", true)); m.SetColor(P.Color, Color.clear); steps.Add(m); var q = U.Go("step", root, Arrow(false), m).transform; q.localPosition = Vector3.Lerp(Spawn, MachineAt, .24f + i * .145f) + Vector3.up * .035f; q.localRotation = Quaternion.Euler(0, yaw + 180, 0); }
            // the sign over the gate
            var s = new GameObject("code sign").transform; s.SetParent(root, false); s.localPosition = new Vector3(0, 4.34f, 12.30f); UI.Slab(s, new Vector3(0, 0, .06f), 3.5f, .74f, new Color(.30f, .19f, .12f), .08f); UI.Slab(s, new Vector3(0, 0, .03f), 3.34f, .58f, new Color(.13f, .10f, .10f), .06f); gateT = UI.Text(s, "", 3.6f, new Color(1, .86f, .40f)); gateT.transform.localPosition = new Vector3(0, .045f, -.02f); gateN = UI.Text(s, "", 1.15f, new Color(.75f, 1, .7f)); gateN.transform.localPosition = new Vector3(0, -.205f, -.02f);
        }
        /// <summary>A flat arrow. Standing ones point down, lying ones point ahead.</summary>
        static Mesh Arrow(bool down)
        {
            var p = down ? new[] { new Vector2(0, -.30f), new Vector2(.30f, .04f), new Vector2(.13f, .04f), new Vector2(.13f, .30f), new Vector2(-.13f, .30f), new Vector2(-.13f, .04f), new Vector2(-.30f, .04f) } : new[] { new Vector2(0, .17f), new Vector2(.20f, -.03f), new Vector2(.20f, -.17f), new Vector2(0, .03f), new Vector2(-.20f, -.17f), new Vector2(-.20f, -.03f) }; int[] f = down ? new[] { 0, 1, 6, 2, 3, 4, 2, 4, 5 } : new[] { 0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 5 };
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>(); int k = p.Length; if (!down) { foreach (var q in p) { v.Add(new Vector3(q.x, 0, q.y)); n.Add(Vector3.up); c.Add(Color.white); } for (int i = 0; i < f.Length; i += 3) Tri(t, v, f[i], f[i + 1], f[i + 2], Vector3.up); }
            else
            {
                const float d = .05f; for (int s = -1; s <= 1; s += 2) { int o = v.Count; foreach (var q in p) { v.Add(new Vector3(q.x, q.y, s * d)); n.Add(Vector3.forward * s); c.Add(Color.white); } for (int i = 0; i < f.Length; i += 3) Tri(t, v, o + f[i], o + f[i + 1], o + f[i + 2], Vector3.forward * s); }
                for (int i = 0; i < k; i++) { var a = p[i]; var b = p[(i + 1) % k]; var e = b - a; var w = new Vector3(e.y, -e.x, 0).normalized; if (Vector2.Dot((a + b) * .5f, w) < 0 && i != 1 && i != 5) w = -w; if (i == 1 || i == 5) w = Vector3.up; int o = v.Count; v.Add(new Vector3(a.x, a.y, -d)); v.Add(new Vector3(b.x, b.y, -d)); v.Add(new Vector3(b.x, b.y, d)); v.Add(new Vector3(a.x, a.y, d)); for (int j = 0; j < 4; j++) { n.Add(w); c.Add(Color.white); } Tri(t, v, o, o + 1, o + 2, w); Tri(t, v, o, o + 2, o + 3, w); }
            }
            var m = new Mesh { name = "arrow" }; m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetUVs(0, new Vector2[v.Count]); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
        }
        static void Tri(List<int> t, List<Vector3> v, int a, int b, int c, Vector3 n) { if (Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), n) < 0) (b, c) = (c, b); t.Add(a); t.Add(b); t.Add(c); }
        static void MachineTick(float dt)
        {
            if (!screen) return; if (Time.unscaledTime > keyAt || dt == 0) { keyAt = Time.unscaledTime + .1f; Signs(); }
            float t = Time.time; if (marker) { marker.localPosition = MachineAt + Vector3.up * (3.60f + .12f * Mathf.Abs(Mathf.Sin(t * 2.6f))); marker.localRotation = Quaternion.Euler(0, t * 70, 0); } bool fresh = Save.D.online == "" && Save.D.myCode == ""; for (int i = 0; i < steps.Count; i++) if (steps[i]) steps[i].SetColor(P.Color, new Color(1, .66f, .18f) * ((fresh ? .75f : .32f) * Mathf.Pow(Mathf.Max(0, Mathf.Sin(t * 3 - i * .8f)), 2) + .10f)); if (U.P(dt * 5)) Fx.Emit(Fx.T.Star, MachineAt + Vector3.up * U.R(1.9f, 2.5f) + U.OnCircle(U.R(0, 6.28f), .8f), Vector3.up * .3f, .10f, .9f, new Color(1, .8f, .35f));
            if (Rig.I != null && (Rig.I.head - MachineAt).Flat().magnitude < 4) PartyUi.Near(); else if (Rig.I != null && friends && (Rig.I.head - friends.position).Flat().magnitude < 4) SocialUi.Near(); PartyUi.Tick(); if (!told && fresh && Rig.I != null && Party.mode == Party.Mode.Alone && Run.phase == Phase.Camp && Time.time - shownAt > 4 && !UI.PanelOpen && (Rig.I.head - MachineAt).Flat().magnitude > 2.2f) { told = true; UI.Toast("CODE MACHINE", "On your left: play alone, with anyone or with friends", 5, new Color(1, .85f, .4f)); }
        }
        static float keyAt;
        /// <summary>Draws the screen and the signs again if something has changed.</summary>
        static void Signs()
        {
            string key = PartyUi.Key() + Social.Invited; if (key != screenKey) { screenKey = key; SocialUi.Clear(screen); Screen_(screen); } string sign = Party.Sign + "/" + Party.Count + "/" + (int)Party.mode; if (sign != signKey) { signKey = sign; bool on = Party.mode != Party.Mode.Alone && Party.code != ""; topT.text = Party.Sign; topT.fontSize = 1.55f; PartyUi.Fit(topT, 1.06f); gateT.text = on ? "<size=55%><color=#FFF0CC>CODE  </color></size>" + Party.code : Party.Sign; gateT.fontSize = 3.6f; PartyUi.Fit(gateT, 3.1f); gateN.text = on ? (Party.mode == Party.Mode.Public ? "PUBLIC GAME" : "PRIVATE GAME") + "   " + Player.All.Count + " of 4 players" : "Nobody can join. Change it at the Code Machine"; }
        }
        static float shownAt;
        /// <summary>The page on the machine, with a line for an invitation if there is one.</summary>
        static void Screen_(Transform b)
        {
            var g = new GameObject("page").transform; g.SetParent(b, false); bool q = Social.Invited; g.localPosition = new Vector3(0, q ? .035f : .112f, 0); if (q) { var i = new GameObject("invite").transform; i.SetParent(b, false); UI.Label(i, Social.inviter.name + " invites you to play!", .34f, new Vector2(-.20f, .325f), new Color(1, .85f, .45f)); new Btn(i, new Vector3(.30f, .325f, -.014f), .20f, .07f, "JOIN", UI.Green, () => Social.Answer(true), .32f); new Btn(i, new Vector3(.52f, .325f, -.014f), .20f, .07f, "NOT NOW", UI.Red, () => Social.Answer(false), .26f); } PartyUi.Draw(g, f => { UI.FriendsPanel(); SocialUi.View(f); }, q ? 1.06f : 1.25f, q ? 1.04f : 1.14f);
        }
    }
}
