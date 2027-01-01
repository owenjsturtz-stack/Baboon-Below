using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>Everything about moderators that you press: the keypad at their doors, the small menu, the sign and the owner's board.</summary>
    public static partial class ModeratorMenus
    {
        const int CodeLen = 12;
        const int NameLen = 14;
        const float Width = .43f;
        const float Height = .50f;
        static readonly Color silver = new Color(.72f, .77f, .84f);
        static readonly Color blue = new Color(.07f, .11f, .21f);
        static readonly Color iceColor = new Color(.70f, .86f, 1);
        static readonly Color redColor = new Color(.86f, .08f, .06f);
        static readonly Color badColor = new Color(1, .6f, .45f);
        static Transform Panel(string title, float width, float height) => GameMenus.Open(title, width, height, null, .64f);
        static PushButton ButtonAt(Transform parent, float x, float y, float width, float height, string text, Color color, Action action,
            float size = .28f) => new PushButton(parent, new Vector3(x, y, -.012f), width, height, text, color, action, size);
        static bool OnPc => Application.platform != RuntimePlatform.Android;

        // ---------- the code at a moderator's door
        static string typed = "";
        static int door;
        static bool wait;
        static Transform keypad;
        static TextMeshPro shown, note;
        // ---------- the small menu of a moderator: a board in the left hand, or a panel on the PC
        static Transform hold, face;
        static string page = "home";
        static string shownKey = "";
        static Player selectedPlayer;
        static BanList.Entry entry;
        static int reason, first;
        static bool sure, was, wasE;
        static float keyAt;
        static TextMeshPro foot;
        static readonly (string s, long t)[] times = { ("1 HOUR", 3600), ("1 DAY", 86400), ("1 WEEK", 604800), ("FOREVER", 0) };
        static readonly List<Room> rooms = new List<Room>();
        static readonly List<PushButton> press = new List<PushButton>();
        static readonly PushButton[] rows = new PushButton[Moderators.Rooms];
        static int boardKey = -1;
        static readonly PushButton[] unmod = new PushButton[Moderators.Rooms];
    }
}
