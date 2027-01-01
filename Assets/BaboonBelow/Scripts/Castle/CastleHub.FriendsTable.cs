using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>Friends who are playing right now sit at the round table. Touch the plank under a name to join them or to invite them.</summary>
    public static partial class CastleHub
    {
        sealed class TableGuest
        {
            public NpcBaboon body;
            public Transform sign;
            public NamePlank name;
            public PushButton button;
            public KnownPlayer friend;
        }

        static readonly List<TableGuest> guests = new List<TableGuest>();
        static float nextGuests;
        const float GuestsEvery = 1;
        const float NearTable = 4.5f;

        static void FriendsTable()
        {
            guests.Clear();
            nextGuests = 0;
            var (place, yaw) = World.Seat(0);
            var kiki = NpcBaboon.Add(root, place, yaw, 2, 1, "Kiki");
            kiki.lines = new[]
            {
                "Friends who are playing sit down here with me.", "Swing your arms, push the floor behind you!", "Vines, ivy, walls... everything is a ladder."
            };
            for (int i = 1; i < World.Seats; i++)
                guests.Add(MakeGuest(i));
        }

        static TableGuest MakeGuest(int seat)
        {
            var (place, yaw) = World.Seat(seat);
            var guest = new TableGuest { body = NpcBaboon.Add(root, place, yaw, 0, 0, "Friend") };
            guest.sign = new GameObject("guest sign").transform;
            guest.sign.SetParent(root, false);
            guest.sign.localPosition = place + Vector3.up * 1.14f;
            guest.name = new NamePlank(guest.sign, 1.0f);
            guest.button = new PushButton(guest.sign, new Vector3(0, -.145f, -.004f), .26f, .070f, "", GameMenus.Green, () => FriendsBoard.Meet(guest.friend), .40f);
            guest.button.text = () => FriendsBoard.MeetWord(guest.friend);
            guest.button.isAllowed = () => guest.friend != null && FriendsBoard.MeetWord(guest.friend) != "PLAYING";
            Seat(guest, null);
            return guest;
        }

        static void Seat(TableGuest guest, KnownPlayer friend)
        {
            guest.friend = friend;
            guest.body.Show(friend != null);
            guest.sign.gameObject.SetActive(friend != null);
            if (friend == null)
                return;
            guest.body.Set(friend.fur, friend.hat, friend.worn);
            guest.name.Show(friend.name);
        }

        /// <summary>Looks who is there, and turns the planks to the player.</summary>
        static void GuestsTick()
        {
            if (guests.Count == 0)
                return;
            var eye = PlayerMovement.Instance.head;
            if ((eye - World.TableAt).sqrMagnitude < NearTable * NearTable)
                FriendsManager.BoardInUse();
            foreach (var guest in guests)
            {
                if (guest.friend == null || !guest.sign)
                    continue;
                var away = (guest.sign.position - eye).Flat();
                if (away.sqrMagnitude > .01f)
                    guest.sign.rotation = Quaternion.LookRotation(away);
            }

            if (Time.unscaledTime < nextGuests)
                return;
            nextGuests = Time.unscaledTime + GuestsEvery;
            var here = FriendsManager.PlayingElsewhere();
            // who already sits keeps the stump
            foreach (var guest in guests)
            {
                if (guest.friend != null && !here.Remove(guest.friend))
                    Seat(guest, null);
            }

            foreach (var guest in guests)
            {
                if (guest.friend != null || here.Count == 0)
                    continue;
                Seat(guest, here[0]);
                here.RemoveAt(0);
            }
        }
    }
}
