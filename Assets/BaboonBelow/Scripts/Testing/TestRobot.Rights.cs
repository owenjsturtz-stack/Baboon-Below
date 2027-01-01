using System;

namespace BB
{
    /// <summary>
    /// Test steps for rights that belong to a Meta account: "appoint NAME", "offer yes", "kept", "plate owner", "plate 2", "iam owner", "iam nobody".
    /// The switch -bb-dev NAME pretends that the game runs on a headset with this Meta account.
    /// </summary>
    public static partial class TestRobot
    {
        static bool StepRights(string step, string[] words, ref Func<bool> ok, ref float max)
        {
            string value = words.Length > 1 ? words[1] : "";
            switch (step)
            {
                case "appoint":
                {
                    max = 90;
                    string problem = "not tried yet";
                    ok = () =>
                    {
                        // the rooms need a moment after the owner went online
                        if (problem != null)
                            problem = Moderators.Appoint(Named(value));
                        return problem == null;
                    };
                    break;
                }

                case "offer":
                    max = 90;
                    ok = () =>
                    {
                        if (!Moderators.HasOffer)
                            return false;
                        TestSettings.Shot("offer");
                        GameMenus.Close();
                        Moderators.AnswerOffer(value == "yes");
                        return true;
                    };
                    break;
                case "kept":
                    max = 90;
                    ok = () => SaveSystem.Data.ownerKept || SaveSystem.Data.roomKept;
                    break;
                case "allow":
                    OnlineLobby.Allow(true);
                    break;
                case "plate":
                    if (value == "owner")
                        OwnerRoom.TouchPlate();
                    else
                        ModeratorMenus.TouchPlate(int.Parse(value) - 1);
                    break;
                case "iam":
                    max = words.Length > 2 ? float.Parse(words[2]) : value == "nobody" ? 1 : 40;
                    ok = value == "owner" ? () => GameOwner.IsThisDevice : value == "nobody"
                        ? () => !GameOwner.IsThisDevice && !Moderators.IsThisDevice : (Func<bool>)(() => Moderators.IsThisDevice);
                    break;
                case "unmodname":
                {
                    bool gone = false;
                    Moderators.Remove(Named(value)?.staff ?? -1, false, problem =>
                    {
                        gone = problem == null;
                        TestSettings.Log("STAFF taken away: " + (problem ?? "done"));
                    });
                    max = 30;
                    ok = () => gone;
                    break;
                }

                case "logout":
                    if (GameOwner.IsThisDevice)
                        GameOwner.LogOut();
                    else
                        Moderators.LogOut();
                    max = 30;
                    ok = () => !GameOwner.IsThisDevice && !Moderators.IsThisDevice;
                    break;
                default:
                    return false;
            }

            return true;
        }
    }
}
