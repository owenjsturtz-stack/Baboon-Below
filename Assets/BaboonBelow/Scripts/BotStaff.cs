using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Robot tests for the moderators. Only test builds use this.</summary>
    public static partial class Bot
    {
        static string claimed; static bool removed;
        /// <summary>Reads a code from a file, so that it never stands in a script or in a log: lines like "Room 3:  XXXX-XXXX-XXXX".</summary>
        static string CodeOf(int room, string file) { try { foreach (var l in System.IO.File.ReadAllLines(file)) if (l.StartsWith("Room " + room + ":")) return l.Substring(7); } catch (Exception e) { Tests.Say("STAFF no codes: " + e.Message); } return ""; }
        static string CodeFile => Tests.extra.TryGetValue("-bb-codes", out var f) ? f : ""; static Player Named(string n) => Player.All.Find(p => !p.local && (n == "" || p.name == n));
        /// <summary>One step of a -bb-do script. False when it does not know the step.</summary>
        static bool StepStaff(string a, string[] w, ref Func<bool> ok, ref float max)
        {
            string v = w.Length > 1 ? w[1] : "", x = w.Length > 2 ? w[2] : "", y = w.Length > 3 ? w[3] : ""; int n = int.TryParse(v, out int q) ? q : 0; switch (a)
            {
                // claim DOOR [CODE OF ROOM] [FILE]     used DOOR ...: the same, but it has to be refused
                case "claim": claimed = "waiting"; Staff.Try(n - 1, CodeOf(x == "" ? n : int.Parse(x), y == "" ? CodeFile : y), s => claimed = s); max = 40; ok = () => claimed == null; break;
                case "refused": claimed = "waiting"; Staff.Try(n - 1, CodeOf(x == "" ? n : int.Parse(x), y == "" ? CodeFile : y), s => { claimed = s; Tests.Say("STAFF answer: " + (s ?? "it worked")); }); max = 40; ok = () => claimed != null && claimed != "waiting"; break;
                case "wrongcode": claimed = "waiting"; Staff.Try(n - 1, "ABCD-EFGH-JKLM", s => { claimed = s; Tests.Say("STAFF answer: " + (s ?? "it worked")); }); max = 40; ok = () => claimed != null && claimed != "waiting"; break;
                case "ismod": max = x == "" ? 20 : float.Parse(x); ok = v == "no" ? () => !Staff.Is : (Func<bool>)(() => Staff.Is); break;
                case "sign": { string t = string.Join(" ", w, 2, w.Length - 2); max = 40; ok = () => Staff.Sign(n - 1) == t; break; }
                case "signs": Tests.Say("STAFF signs: " + string.Join(", ", Staff.Sign(0), Staff.Sign(1), Staff.Sign(2), Staff.Sign(3), Staff.Sign(4)) + " | mine " + (Staff.Mine + 1) + " | my bans " + string.Join(", ", Staff.mine.ConvertAll(e => e.who)) + " | " + Staff.state); break;
                case "rename": Staff.Rename(string.Join(" ", w, 1, w.Length - 1), s => Tests.Say("STAFF rename: " + (s ?? "done"))); break;
                case "seemod": max = 25; ok = () => Named(v)?.staff >= 0; break;
                case "nomod": ok = () => !(Named(v)?.staff >= 0); max = x == "" ? 0 : float.Parse(x); break;
                case "touch": { var p = Named(v); Tests.Say("STAFF may touch " + v + ": " + Staff.MayTouch(p)); break; }
                case "dev": max = 25; ok = () => Named(v)?.card.knows == true; break;
                case "sendhome": Staff.Home(Named(v)); break;
                case "modban": { var p = Named(v); if (p != null) Staff.Ban(p.uid, p.name, long.Parse(x), 1); else Tests.Say("STAFF nobody is called " + v); break; }
                case "modlift": if (Staff.mine.Count > 0) Staff.Lift(Staff.mine[0]); break;
                case "modbans": max = 30; ok = () => Staff.mine.Count == n; break;
                case "modsaved": max = 60; ok = () => Staff.Saved; break;
                case "shown": max = 30; ok = () => Bans.Shown().Count == n; break;
                case "ownerlist": Tests.Say("STAFF the owner sees: " + string.Join(", ", Bans.Shown().ConvertAll(e => Bans.Name(e) + (e.by < 0 ? " by the owner" : " by room " + (e.by + 1)) + " " + Bans.Until(e)))); break;
                case "ownerlift": { var e = Bans.Shown().Find(z => z.by >= 0); if (e != null) Bans.Lift(e); else Tests.Say("STAFF no ban of a moderator to take back"); break; }
                // login FILE: the owner logs in on this device, with the code from a file
                case "login": Owner.Try(System.IO.File.ReadAllText(w.Length > 2 ? string.Join(" ", w, 1, w.Length - 1) : v), null); ok = () => Owner.Is; max = 10; break;
                case "sealed": max = 60; ok = () => Staff.Taken(n - 1); break;
                case "remove": removed = false; Staff.Remove(n - 1, x == "undo", s => { removed = true; Tests.Say("STAFF removed: " + (s ?? "done")); }); max = 30; ok = () => removed; break;
                case "newcode": max = 60; ok = () => Staff.Code(n - 1) != "" && Staff.Saved; break;
                case "savecode": try { System.IO.File.WriteAllText(x, "Room " + n + ":  " + Staff.Code(n - 1) + "\n"); } catch (Exception e) { Tests.Say("STAFF " + e.Message); } break;
                case "safe": max = 60; ok = () => Staff.IsOwner(Save.D.uid) && Staff.Saved; break;
                case "modfake": Staff.Fake(v, x == "" ? 0 : int.Parse(x) - 1); break;
                case "blocked": Tests.Say("STAFF blocked people: " + Save.D.friends.blocked.Count); break;
                case "badge": Staff.Badge(v != "off"); break;
                // pretend 3 Kiki: somebody has room 3.  pretend 3 me Bongo: I have it.  pretend 3: free again.  pretend 0: only free rooms
                case "pretend": Staff.Pretend(n - 1, x == "me" ? y == "" ? "Bongo" : y : x, x == "me"); break;
                default: return false;
            }
            return true;
        }
        /// <summary>A test of its own, started with a switch from Tests.extra, or null.</summary>
        internal static IEnumerator TestStaff() => null;
    }
}
