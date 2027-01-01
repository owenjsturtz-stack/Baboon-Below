using UnityEngine;

namespace BB
{
    /// <summary>The values of one kind of weapon: damage, reach, speed.</summary>
    public sealed class WeaponType
    {
        public WeaponKind kind;
        public string name, mesh, special, what;
        public float damage;
        public float reach;
        public float from;
        public float hitRadius;
        public float wide;
        public float knock = 1;
        public float crit = .05f;
        public float minSwingSpeed = 1.7f;
        public float cooldown = .26f;
        public float cost = 1;
        public float regen;
        public int price;
        public bool free;
        public Color color;
        public string textureSet;
        public bool Caster => regen > 0;
        /// <summary>The newest weapons are painted on the armor picture.</summary>
        public Material SharedMaterial => AssetLoader.Char(textureSet ?? (kind >= WeaponKind.Scythe ? "Gear" : "Items"));

        public static readonly WeaponType[] All =
        {
            new WeaponType
            {
                kind = WeaponKind.Fist,
                name = "Bare Knuckles",
                damage = 11,
                reach = .05f,
                from = 0,
                hitRadius = .115f,
                knock = 1.05f,
                minSwingSpeed = 1.35f,
                cooldown = .2f,
                special = "Power Punch",
                what = "Your next punch hits like a train",
                color = new Color(1, .85f, .6f),
                free = true
            },
            new WeaponType
            {
                kind = WeaponKind.Club,
                name = "Spiky Club",
                mesh = "w_club",
                damage = 17,
                reach = .56f,
                from = .16f,
                hitRadius = .11f,
                knock = 1.5f,
                special = "Ground Pound",
                what = "Smash the floor and knock everyone away",
                color = new Color(.9f, .6f, .35f),
                free = true
            },
            new WeaponType
            {
                kind = WeaponKind.Sword,
                name = "Vine Cutter",
                mesh = "w_sword",
                damage = 17,
                reach = .80f,
                from = .14f,
                hitRadius = .06f,
                knock = .8f,
                crit = .14f,
                special = "Wind Slash",
                what = "Send a slash flying forward",
                color = new Color(.6f, .9f, 1f),
                price = 6
            },
            new WeaponType
            {
                kind = WeaponKind.Hammer,
                name = "Grumble Hammer",
                mesh = "w_hammer",
                damage = 31,
                reach = .52f,
                from = .30f,
                hitRadius = .12f,
                wide = .15f,
                knock = 2.4f,
                minSwingSpeed = 2.1f,
                cooldown = .5f,
                special = "Earthquake",
                what = "Shake the room and stun everything",
                color = new Color(1f, .7f, .3f),
                price = 12
            },
            new WeaponType
            {
                kind = WeaponKind.Dagger, name = "Fang", mesh = "w_dagger", damage = 11, reach = .36f, from = .08f, hitRadius = .06f,
                knock = .45f, crit = .28f, minSwingSpeed = 1.5f, cooldown = .15f, special = "Fan of Fangs", what = "Throw five ghost fangs",
                color = new Color(1f, .95f, .8f), price = 6
            },
            new WeaponType
            {
                kind = WeaponKind.Spear,
                name = "Feather Spear",
                mesh = "w_spear",
                damage = 16,
                reach = 1.10f,
                from = .70f,
                hitRadius = .07f,
                knock = 1f,
                crit = .1f,
                special = "Sky Lunge",
                what = "Dash forward and pierce everything",
                color = new Color(.5f, 1f, .85f),
                price = 10
            },
            new WeaponType
            {
                kind = WeaponKind.Axe, name = "Double Axe", mesh = "w_axe", damage = 22, reach = .52f, from = .30f, hitRadius = .12f,
                wide = .10f, knock = 1.3f, minSwingSpeed = 1.9f, cooldown = .32f, special = "Whirlwind", what = "The axe spins around you",
                color = new Color(1f, .4f, .35f), price = 10
            },
            new WeaponType
            {
                kind = WeaponKind.Rang, name = "Bananarang", mesh = "w_rang", damage = 14, reach = .20f, from = .05f, hitRadius = .10f,
                knock = .8f, special = "Banana Split", what = "Throw three at once", color = new Color(1f, .88f, .3f), price = 8
            },
            new WeaponType
            {
                kind = WeaponKind.Fire,
                name = "Ember Staff",
                mesh = "w_fire",
                damage = 10,
                reach = .56f,
                from = .25f,
                hitRadius = .09f,
                special = "Fireball",
                what = "Shoot exploding fireballs",
                color = new Color(1f, .5f, .15f),
                price = 15,
                cost = .34f,
                regen = .20f
            },
            new WeaponType
            {
                kind = WeaponKind.Frost, name = "Frost Wand", mesh = "w_frost", damage = 9, reach = .46f, from = .18f, hitRadius = .08f,
                special = "Ice Shards", what = "Shoot shards that freeze", color = new Color(.6f, .9f, 1f), price = 15, cost = .25f,
                regen = .24f
            },
            new WeaponType
            {
                kind = WeaponKind.Storm,
                name = "Storm Scepter",
                mesh = "w_storm",
                damage = 10,
                reach = .50f,
                from = .2f,
                hitRadius = .08f,
                special = "Chain Lightning",
                what = "Zap jumps from enemy to enemy",
                color = new Color(.8f, .7f, 1f),
                price = 18,
                cost = .34f,
                regen = .21f
            },
            new WeaponType
            {
                kind = WeaponKind.Bow,
                name = "Bone Crossbow",
                mesh = "w_bow",
                damage = 9,
                reach = .40f,
                from = .1f,
                hitRadius = .09f,
                special = "Bolt",
                what = "Aim and shoot, bolts go through enemies",
                color = new Color(1f, .8f, .6f),
                price = 14,
                cost = .20f,
                regen = .30f,
                crit = .12f
            },
            new WeaponType
            {
                kind = WeaponKind.Shield,
                name = "Sun Shield",
                mesh = "w_shield",
                damage = 13,
                reach = 0,
                from = 0,
                hitRadius = .27f,
                knock = 2f,
                minSwingSpeed = 1.5f,
                special = "Shield Toss",
                what = "Blocks hits. Throw it to bounce between enemies",
                color = new Color(1f, .82f, .35f),
                price = 14
            },
            new WeaponType
            {
                kind = WeaponKind.Scythe,
                name = "Moon Scythe",
                mesh = "w_scythe",
                damage = 23,
                reach = .74f,
                from = .30f,
                hitRadius = .08f,
                wide = .20f,
                knock = 1.3f,
                crit = .10f,
                minSwingSpeed = 1.9f,
                cooldown = .36f,
                special = "Soul Reap",
                what = "Spin around and heal for every enemy you cut",
                color = new Color(.55f, 1f, .85f),
                price = 22
            },
            new WeaponType
            {
                kind = WeaponKind.Claws,
                name = "Tiger Claws",
                mesh = "w_claws",
                damage = 10.5f,
                reach = .30f,
                from = .04f,
                hitRadius = .10f,
                knock = .55f,
                crit = .22f,
                minSwingSpeed = 1.25f,
                cooldown = .13f,
                special = "Pounce",
                what = "Leap at an enemy and shred everything there",
                color = new Color(1f, .62f, .25f),
                price = 16
            },
            new WeaponType
            {
                kind = WeaponKind.Cannon,
                name = "Banana Cannon",
                mesh = "w_cannon",
                damage = 11,
                reach = .42f,
                from = .05f,
                hitRadius = .10f,
                knock = 1.2f,
                special = "Banana Bomb",
                what = "Shoots bananas that explode",
                color = new Color(1f, .85f, .25f),
                price = 25,
                cost = .34f,
                regen = .20f
            }
        };
    }
}
