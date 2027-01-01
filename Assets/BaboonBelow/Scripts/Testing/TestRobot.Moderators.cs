using System;
using System.Collections;

namespace BB
{
    /// <summary>Robot tests for the moderators. Only test builds use this.</summary>
    public static partial class TestRobot
    {
        static string claimed;
        static bool removed;
        /// <summary>Reads a code from a file, so that it never stands in a script or in a log: lines like "Room 3:  XXXX-XXXX-XXXX".</summary>
        static string CodeOf(int room, string file)
        {
            try
            {
                foreach (var line in System.IO.File.ReadAllLines(file))
                {
                    if (line.StartsWith("Room " + room + ":"))
                        return line.Substring(7);
                }
            }
            catch (Exception error)
            {
                TestSettings.Log("STAFF no codes: " + error.Message);
            }

            return "";
        }

        static string CodeFile => TestSettings.extra.TryGetValue("-bb-codes", out var f) ? f : "";

        static Player Named(string label) => Player.All.Find(player => !player.local && (label == "" || player.name == label));
        /// <summary>One step of a -bb-do script. False when it does not know the step.</summary>
        static bool StepStaff(string first, string[] words, ref Func<bool> ok, ref float max)
        {
            string value = words.Length > 1 ? words[1] : "";
            string other = words.Length > 2 ? words[2] : "";
            string y = words.Length > 3 ? words[3] : "";
            int count = int.TryParse(value, out int q) ? q : 0;
            switch (first)
            {
                // claim DOOR [CODE OF ROOM] [FILE]     used DOOR ...: the same, but it has to be refused
                case "claim":
                    claimed = "waiting";
                    Moderators.TryCode(count - 1, CodeOf(other == "" ? count : int.Parse(other), y == "" ? CodeFile : y),
                        text => claimed = text);
                    max = 40;
                    ok = () => claimed == null;
                    break;
                case "refused":
                    claimed = "waiting";
                    Moderators.TryCode(count - 1, CodeOf(other == "" ? count : int.Parse(other), y == "" ? CodeFile : y), text =>
                    {
                        claimed = text;
                        TestSettings.Log("STAFF answer: " + (text ?? "it worked"));
                    });
                    max = 40;
                    ok = () => claimed != null && claimed != "waiting";
                    break;
                case "wrongcode":
                    claimed = "waiting";
                    Moderators.TryCode(count - 1, "ABCD-EFGH-JKLM", text =>
                    {
                        claimed = text;
                        TestSettings.Log("STAFF answer: " + (text ?? "it worked"));
                    });
                    max = 40;
                    ok = () => claimed != null && claimed != "waiting";
                    break;
                case "ismod":
                    max = other == "" ? 20 : float.Parse(other);
                    ok = value == "no" ? () => !Moderators.IsThisDevice : (Func<bool>)(() => Moderators.IsThisDevice);
                    break;
                case "sign":
                {
                    string t = string.Join(" ", words, 2, words.Length - 2);
                    max = 40;
                    ok = () => Moderators.Sign(count - 1) == t;
                    break;
                }

                case "signs":
                    TestSettings.Log("STAFF signs: " + string.Join(", ", Moderators.Sign(0), Moderators.Sign(1), Moderators.Sign(2),
                        Moderators.Sign(3), Moderators.Sign(4)) + " | mine " + (Moderators.Mine + 1) + " | my bans "
                        + string.Join(", ", Moderators.mine.ConvertAll(entry => entry.sealedName)) + " | " + Moderators.state);
                    break;
                case "rename":
                    Moderators.Rename(string.Join(" ", words, 1, words.Length - 1),
                        text => TestSettings.Log("STAFF rename: " + (text ?? "done")));
                    break;
                case "seemod":
                    max = 25;
                    ok = () => Named(value)?.staff >= 0;
                    break;
                case "nomod":
                    ok = () => !(Named(value)?.staff >= 0);
                    max = other == "" ? 0 : float.Parse(other);
                    break;
                case "touch":
                {
                    var player = Named(value);
                    TestSettings.Log("STAFF may touch " + value + ": " + Moderators.MayTouch(player));
                    break;
                }

                case "dev":
                    max = 25;
                    ok = () => Named(value)?.card.knows == true;
                    break;
                case "sendhome":
                    Moderators.Home(Named(value));
                    break;
                case "modban":
                {
                    var player = Named(value);
                    if (player != null)
                        Moderators.Ban(player.uid, player.name, long.Parse(other), 1);
                    else
                        TestSettings.Log("STAFF nobody is called " + value);
                    break;
                }

                case "modlift":
                    if (Moderators.mine.Count > 0)
                        Moderators.Lift(Moderators.mine[0]);
                    break;
                case "modbans":
                    max = 30;
                    ok = () => Moderators.mine.Count == count;
                    break;
                case "modsaved":
                    max = 60;
                    ok = () => Moderators.Saved;
                    break;
                case "shown":
                    max = 30;
                    ok = () => BanList.Shown().Count == count;
                    break;
                case "ownerlist":
                    TestSettings.Log("STAFF the owner sees: "
                        + string.Join(", ",
                        BanList.Shown().ConvertAll(entry => BanList.Name(entry)
                        + (entry.byRoom < 0 ? " by the owner" : " by room " + (entry.byRoom + 1)) + " " + BanList.Until(entry))));
                    break;
                case "ownerlift":
                {
                    var entry = BanList.Shown().Find(z => z.byRoom >= 0);
                    if (entry != null)
                        BanList.Lift(entry);
                    else
                        TestSettings.Log("STAFF no ban of a moderator to take back");
                    break;
                }

                // login FILE: the owner logs in on this device, with the code from a file
                case "login":
                    GameOwner.TryCode(System.IO.File.ReadAllText(words.Length > 2 ? string.Join(" ", words, 1, words.Length - 1) : value),
                        null);
                    ok = () => GameOwner.IsThisDevice;
                    max = 10;
                    break;
                case "sealed":
                    max = 60;
                    ok = () => Moderators.Taken(count - 1);
                    break;
                case "remove":
                    removed = false;
                    Moderators.Remove(count - 1, other == "undo", text =>
                    {
                        removed = true;
                        TestSettings.Log("STAFF removed: " + (text ?? "done"));
                    });
                    max = 30;
                    ok = () => removed;
                    break;
                case "newcode":
                    max = 60;
                    ok = () => Moderators.Code(count - 1) != "" && Moderators.Saved;
                    break;
                case "savecode":
                    try
                    {
                        System.IO.File.WriteAllText(other, "Room " + count + ":  " + Moderators.Code(count - 1) + "\n");
                    }
                    catch (Exception error)
                    {
                        TestSettings.Log("STAFF " + error.Message);
                    }

                    break;
                case "safe":
                    max = 60;
                    ok = () => Moderators.IsOwner(SaveSystem.Data.uid) && Moderators.Saved;
                    break;
                case "modfake":
                    Moderators.Fake(value, other == "" ? 0 : int.Parse(other) - 1);
                    break;
                case "blocked":
                    TestSettings.Log("STAFF blocked people: " + SaveSystem.Data.friends.blocked.Count);
                    break;
                case "badge":
                    Moderators.Badge(value != "off");
                    break;
                // pretend 3 Kiki: somebody has room 3.  pretend 3 me Bongo: I have it.  pretend 3: free again.  pretend 0: only free rooms
                case "pretend":
                    Moderators.Pretend(count - 1, other == "me" ? y == "" ? "Bongo" : y : other, other == "me");
                    break;
                default:
                    return false;
            }

            return true;
        }

        /// <summary>A test of its own, started with a switch from Tests.extra, or null.</summary>
        internal static IEnumerator TestStaff() => null;
    }
}
