using UnityEngine;

namespace BB
{
    /// <summary>Only the owner can hold it. When it really hits a player, the menu asks how long the ban should be.</summary>
    public static class BanHammer
    {
        public static readonly WeaponType HammerType = new WeaponType
        {
            kind = WeaponKind.Hammer,
            name = "Ban Hammer",
            mesh = "w_ban",
            damage = 420,
            reach = .60f,
            from = .34f,
            hitRadius = .15f,
            wide = .19f,
            knock = 3.2f,
            minSwingSpeed = 1.8f,
            cooldown = .4f,
            special = "Banquake",
            what = "Everybody around you flies away",
            color = new Color(1, .55f, .2f),
            textureSet = "Owner"
        };
        static readonly Weapon HammerWeapon = new Weapon(WeaponKind.Hammer, 5);
        static Weapon before = new Weapon(WeaponKind.Club);
        static Vector3 last;
        static float askAt;
        static bool holding;
        public static int Spare(int pack) => (pack >> 4 & 7) == 5 ? before.Pack : pack;
        public static void Take(bool on)
        {
            if (FightingMoves.Instance == null)
                return;
            var weaponHand = FightingMoves.Instance.weaponHands[1];
            weaponHand.thrown = false;
            if (on)
            {
                if (weaponHand.Weapon.rarity != 5)
                    before = weaponHand.Weapon;
                weaponHand.Weapon = HammerWeapon;
                weaponHand.charge = 1;
                SoundPlayer.Play("thunder", weaponHand.hand.position, .7f, 1.2f);
                SoundPlayer.Play("armor", weaponHand.hand.position, .8f, .8f);
                VisualEffects.Burst(VisualEffects.T.Star, weaponHand.hand.position, 16, 2, .2f, .7f, HammerType.color);
                GameMenus.Toast("THE BAN HAMMER", ControllerInput.mode == ControllerInput.Mode.Desktop ? "Left click to swing it"
                    : "Hold grip with your right hand and hit somebody, or throw it", 3.5f, new Color(1, .6f, .25f));
                ControllerInput.Buzz(1, 1, .3f);
            }
            else
            {
                if (weaponHand.Weapon.rarity == 5)
                    weaponHand.Weapon = before;
                if (RunInventory.back.rarity == 5)
                    RunInventory.back = new Weapon(WeaponKind.Fist);
                SoundPlayer.Play("poof", weaponHand.hand.position, .7f);
            }
        }

        public static void Tick(float deltaTime)
        {
            if (!GameOwner.Hammer || FightingMoves.Instance == null || DungeonRun.phase == RunPhase.Loading)
            {
                holding = false;
                return;
            }

            var weaponHand = FightingMoves.Instance.weaponHands[1];
            if (weaponHand.Weapon.rarity != 5)
            {
                before = weaponHand.Weapon;
                weaponHand.Weapon = HammerWeapon;
            }

            if (!weaponHand.Drawn || deltaTime <= 0)
            {
                holding = false;
                return;
            }

            var aimRot = weaponHand.AimRot;
            var tip = WeaponModel.HoldPosition(weaponHand.hand.position, weaponHand.hand.rotation, WeaponKind.Hammer, 1)
                + aimRot * Vector3.forward * (.52f * FightingMoves.Size);
            var vector = (tip - last) / deltaTime;
            bool ok = holding && (tip - last).sqrMagnitude < 4;
            last = tip;
            holding = true;
            if (!ok || Time.unscaledTime < askAt)
                return;
            float speed = (vector - PlayerMovement.Instance.velocity).magnitude;
            if (speed < 2.4f)
                return;
            foreach (var player in Player.All)
            {
                if (!player.local && Near(player, tip))
                {
                    Bonk(player, tip);
                    return;
                }
            }

            OwnerRoom.Bonk(tip, vector, speed);
        }

        /// <summary>Throwing it at somebody counts too.</summary>
        public static void OnThrown(Vector3 start, Vector3 end, Vector3 vector)
        {
            if (!GameOwner.Hammer || Time.unscaledTime < askAt)
                return;
            foreach (var player in Player.All)
            {
                if (!player.local && Near(player, Helpers.SegClosest(start, end, player.Chest)))
                {
                    Bonk(player, player.Chest);
                    return;
                }
            }

            OwnerRoom.Bonk(end, vector, vector.magnitude);
        }

        static bool Near(Player player, Vector3 place) =>
            (Helpers.SegClosest(player.head + Vector3.up * .08f, player.head + Vector3.down * .45f, place) - place).sqrMagnitude < .36f
            * .36f;
        static void Bonk(Player player, Vector3 place)
        {
            askAt = Time.unscaledTime + 2.5f;
            Boom(place);
            GameOwner.SendCommand(GameOwner.Command.Bounce, player.id, 5);
            OwnerMenu.AskBan(player);
        }

        public static void Boom(Vector3 place)
        {
            SoundPlayer.Play("crit", place, 1);
            SoundPlayer.Play("slam", place, .8f, 1.2f);
            VisualEffects.Emit(VisualEffects.T.Star, place, Vector3.zero, 1.3f, .25f, Color.white);
            VisualEffects.Burst(VisualEffects.T.Star, place, 14, 3, .25f, .7f, HammerType.color);
            VisualEffects.Number(place + Vector3.up * .3f, "BONK!", new Color(1, .75f, .2f), 2);
            Atmosphere.AddFlash(place, HammerType.color.Brighter(2), 4, .25f);
            SharedEffects.Send(0, place, new Vector3(1.6f, 0, 0), HammerType.color);
            ControllerInput.Buzz(1, 1, .25f);
        }
    }
}
