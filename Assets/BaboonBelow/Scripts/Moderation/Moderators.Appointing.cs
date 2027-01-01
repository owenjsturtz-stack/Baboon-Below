using System;
using System.Collections;
using System.Threading.Tasks;
using UnityEngine;

namespace BB
{
    /// <summary>
    /// The owner makes somebody a moderator with one press. The owner's game hands over the key of a free room, locked so that only the other
    /// headset can open it. The two must be connected directly, so that no game in between can read or swap anything.
    /// </summary>
    public static partial class Moderators
    {
        /// <summary>A room that the owner is giving away right now, seen from the owner's side or from the other one.</summary>
        sealed class RoomOffer
        {
            public Player player;
            public int room;
            public byte[] secret, theirs;
            public float till;
            public bool IsOpen => Time.unscaledTime < till && Player.Get(player.id) == player;
        }

        const float OfferTime = 120;
        static RoomOffer given, received;

        /// <summary>The owner asked me and is waiting for an answer.</summary>
        public static bool HasOffer => received != null && received.IsOpen;

        static bool IsDirect(Player player) => MultiplayerManager.IsHost || player.id == 0;

        static int FreeRoom()
        {
            for (int i = 0; i < Rooms; i++)
            {
                if (Code(i) != "")
                    return i;
            }

            return -1;
        }

        static bool AllTaken()
        {
            for (int i = 0; i < Rooms; i++)
            {
                if (!Claimed(i))
                    return false;
            }

            return true;
        }

        /// <summary>Asks a player to become a moderator. The answer is null, or the reason why that does not work right now.</summary>
        public static string Appoint(Player player)
        {
            int room = FreeRoom();
            string device = GameOwner.DeviceOf(player.uid);
            int has = Array.FindIndex(slot, roomSlot => BelongsTo(Array.IndexOf(slot, roomSlot), device));
            string problem = !GameOwner.IsThisDevice ? "Only the owner can do that" : player.staff >= 0 ? player.name + " is a moderator already"
                : has >= 0 ? "Room " + (has + 1) + " already belongs to " + player.name + ". They only have to touch the hand next to the door"
                : !player.knows ? "One moment, this player's game is still checking you" : !IsDirect(player)
                ? "Invite " + player.name + " into your own game first" : !OnlineLobby.Allowed ? "Turn on online play first"
                : AllTaken() ? "All five rooms are taken. Press UNMOD on somebody first" : room < 0
                ? "The rooms are not ready yet. Try again in a minute" : given != null && given.IsOpen && given.player == player
                ? player.name + " has not answered yet" : null;
            if (problem == null)
                GameManager.Instance.StartCoroutine(Ask_(player, room));
            return problem;
        }

        static IEnumerator Ask_(Player player, int room)
        {
            var offer = given = new RoomOffer { player = player, room = room, secret = Fresh32(), till = Time.unscaledTime + OfferTime };
            var run = Task.Run(() => SignatureCheck.Public(offer.secret));
            while (!run.IsCompleted)
                yield return null;
            if (run.IsFaulted || given != offer || !offer.IsOpen)
                yield break;
            var message = NewMessage(player.id, Sub.Invite).Byte(room + 1);
            message.RawBytes(run.Result, 0, 32);
            MultiplayerManager.SendTo(player.id, message);
            GameMenus.Toast("ASKING " + player.name.ToUpper(), "They see it now. You hear it when they answer", 3.5f, new Color(.7f, .86f, 1));
        }

        /// <summary>The owner asks me. Only the real owner gets this far, and only over a direct connection.</summary>
        static void HearOffer(Player player, MessageBuffer message)
        {
            int room = message.Byte() - 1;
            if (!player.owner || !IsDirect(player) || IsThisDevice || GameOwner.IsThisDevice || room < 0 || room >= Rooms
                || message.length - message.readPosition < 32)
                return;
            received = new RoomOffer { player = player, room = room, secret = Fresh32(), theirs = message.Slice(32),
                till = Time.unscaledTime + OfferTime };
            if (GameManager.testing)
                TestSettings.Log("STAFF the owner offers me room " + (room + 1));
            ModeratorMenus.ShowOffer();
        }

        /// <summary>My answer to the owner.</summary>
        public static void AnswerOffer(bool yes)
        {
            var offer = received;
            if (offer == null || !offer.IsOpen)
            {
                received = null;
                GameMenus.Toast("TOO LATE", "Ask the owner to send it again", 3, new Color(1, .75f, .5f));
                return;
            }

            if (yes && OnlineLobby.Allowed)
            {
                GameManager.Instance.StartCoroutine(Accept_(offer));
                return;
            }

            received = null;
            MultiplayerManager.SendTo(offer.player.id, NewMessage(offer.player.id, Sub.No).Byte(yes));
        }

        static IEnumerator Accept_(RoomOffer offer)
        {
            var run = Task.Run(() => SignatureCheck.Public(offer.secret));
            while (!run.IsCompleted)
                yield return null;
            if (run.IsFaulted || !offer.IsOpen)
                yield break;
            var message = NewMessage(offer.player.id, Sub.Yes);
            message.RawBytes(run.Result, 0, 32);
            MultiplayerManager.SendTo(offer.player.id, message);
        }

        /// <summary>What the player said, on the owner's side.</summary>
        static void HearAnswer(Player player, MessageBuffer message, bool yes)
        {
            var offer = given;
            if (!GameOwner.IsThisDevice || offer == null || offer.player != player || !offer.IsOpen || !IsDirect(player))
                return;
            given = null;
            if (yes && message.length - message.readPosition >= 32)
            {
                GameManager.Instance.StartCoroutine(HandOver(offer, message.Slice(32)));
                return;
            }

            bool wantedTo = !yes && message.Bool();
            GameMenus.Toast(wantedTo ? "NOT YET" : player.name.ToUpper() + " SAID NO", wantedTo
                ? player.name + " has to allow online play at the Code Machine first" : "", 4, new Color(1, .75f, .5f));
            SoundPlayer.PlayUi("deny");
        }

        static string GiftName(int room) => "give|" + (room + 1);

        static IEnumerator HandOver(RoomOffer offer, byte[] theirs)
        {
            var run = Task.Run(() => SignatureCheck.Shared(offer.secret, theirs));
            while (!run.IsCompleted)
                yield return null;
            string code = Claimed(offer.room) ? null : Secret(offer.room);
            if (run.IsFaulted || run.Result == null || code == null || Player.Get(offer.player.id) != offer.player)
            {
                GameMenus.Toast("THAT DID NOT WORK", "Please try again", 3, new Color(1, .75f, .5f));
                yield break;
            }

            MultiplayerManager.SendTo(offer.player.id, NewMessage(offer.player.id, Sub.Room).Byte(offer.room + 1)
                .Text(SignatureCheck.Lock(run.Result, GiftName(offer.room), code)));
            GameMenus.Toast(offer.player.name.ToUpper() + " SAID YES", "Room " + (offer.room + 1) + " is theirs in a moment", 4,
                new Color(.7f, .86f, 1));
        }

        /// <summary>The key of my new room is here.</summary>
        static void HearRoom(Player player, MessageBuffer message)
        {
            int room = message.Byte() - 1;
            string text = message.Text();
            var offer = received;
            if (offer == null || offer.player != player || offer.room != room || !player.owner || !IsDirect(player))
                return;
            received = null;
            GameManager.Instance.StartCoroutine(Unpack(offer, text));
        }

        static IEnumerator Unpack(RoomOffer offer, string text)
        {
            var run = Task.Run(() => SignatureCheck.Shared(offer.secret, offer.theirs));
            while (!run.IsCompleted)
                yield return null;
            string code = run.IsFaulted || run.Result == null ? null : SignatureCheck.Unlock(run.Result, GiftName(offer.room), text);
            if (code == null)
                GameMenus.Toast("THAT DID NOT WORK", "Ask the owner to send it again", 3, new Color(1, .75f, .5f));
            else
                ModeratorMenus.TakeRoom(offer.room, code);
        }
    }
}
