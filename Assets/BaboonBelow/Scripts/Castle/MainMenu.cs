using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>The beginning of the game: a wooden sign in the clearing in front of the temple. You touch a plank with your hand.</summary>
    public static class MainMenu
    {
        static readonly Color letters = new Color(1, .93f, .76f);
        static readonly List<LightSource> castleLights = new List<LightSource>();
        static Transform castle, folk;
        static bool leaving;

        /// <summary>True while the player stands in front of the temple.</summary>
        public static bool IsOpen { get; private set; }

        /// <summary>Goes to the clearing. The castle is ready behind it and only waits.</summary>
        public static void Open()
        {
            if (!World.YardRoot)
                return;
            if (MultiplayerManager.Online)
            {
                World.DropYard();
                return;
            }

            IsOpen = true;
            leaving = false;
            castle = World.CampRoot;
            castle.gameObject.SetActive(false);
            castleLights.Clear();
            castleLights.AddRange(Atmosphere.lights);
            Atmosphere.lights.Clear();
            World.LightYard();
            Atmosphere.Use(World.YardAir);
            World.YardRoot.gameObject.SetActive(true);
            Sign();
            Campfire();
            Physics.SyncTransforms();
            PlayerMovement.Instance.Teleport(World.YardAt + World.YardSpawn, 6);
        }

        static void Sign()
        {
            PushButton.Carve(World.YardTitle, "BABOON BELOW", new Vector2(.92f, .17f), 1.75f, letters);
            var choices = new (string text, System.Action action)[]
            {
                ("PLAY ALONE", () => Go(CastleHub.Spawn, 0)), ("PLAY WITH FRIENDS", () => Go(CastleHub.FriendsPlace, CastleHub.FriendsYaw)), ("SETTINGS", GameMenus.Settings), ("QUIT", GameMenus.Quit)
            };
            var away = World.YardTitle.rotation;
            for (int i = 0; i < choices.Length; i++)
                new PushButton(World.YardPlanks[i], away, new Vector2(.96f, .150f), .021f, choices[i].text, 1.15f, letters, choices[i].action, true);
        }

        static void Campfire()
        {
            folk = new GameObject("campfire folk").transform;
            folk.SetParent(GameManager.Instance.transform, false);
            var bo = NpcBaboon.Add(folk, World.YardAt + World.YardSeat, 145, 3, 1, "Uncle Bo");
            bo.lines = new[]
            {
                "Good evening! Touch a plank with your hand.", "The castle is right behind that gate.", "Something down there ate my bananas."
            };
            SoundPlayer.Loop(World.YardRoot, "l_fire", World.YardFire + Vector3.up * .3f, .6f, 6);
            foreach (var bowl in World.YardBowls)
                SoundPlayer.Loop(World.YardRoot, "l_fire", bowl, .5f, 7);
        }

        public static void Tick(float deltaTime)
        {
            if (!leaving && World.AtTempleGate(PlayerMovement.Instance.head))
                Go(CastleHub.Spawn, 0);
            // glow worms between the trees and sparks over the fire
            if (Helpers.Chance(deltaTime * 6))
            {
                var place = World.YardAt + new Vector3(Helpers.RandomBetween(-5, 6.5f), Helpers.RandomBetween(.3f, 2.2f), Helpers.RandomBetween(-1, 9));
                VisualEffects.Emit(VisualEffects.T.Glow, place, Random.insideUnitSphere * .22f, .045f, 2.8f, new Color(.85f, 1, .42f));
            }

            if (Helpers.Chance(deltaTime * 8))
                VisualEffects.Emit(VisualEffects.T.Spark, World.YardAt + World.YardFire + Vector3.up * .35f + Random.insideUnitSphere * .10f,
                    Vector3.up * Helpers.RandomBetween(.8f, 1.6f) + Random.insideUnitSphere * .25f, .022f, 1.2f, new Color(1, .6f, .2f));
        }

        static void Go(Vector3 place, float yaw)
        {
            if (leaving || !IsOpen)
                return;
            leaving = true;
            SoundPlayer.Play("door_open", PlayerMovement.Instance.head + Vector3.forward, .7f);
            GameManager.Instance.StartCoroutine(Walk(place, yaw));
        }

        static IEnumerator Walk(Vector3 place, float yaw)
        {
            HUD.Black(true);
            float since = Time.unscaledTime;
            while (!HUD.IsBlack && Time.unscaledTime - since < 1)
                yield return null;
            // a friend can have brought me to another place in the meantime
            if (IsOpen)
            {
                Leave();
                PlayerMovement.Instance.Teleport(place, yaw);
                yield return null;
                yield return null;
            }

            HUD.Black(false);
        }

        /// <summary>Opens the castle. Does nothing when the main menu is not there.</summary>
        public static void Leave()
        {
            if (!IsOpen)
                return;
            if (castle)
                castle.gameObject.SetActive(true);
            Atmosphere.lights.Clear();
            Atmosphere.lights.AddRange(castleLights);
            Atmosphere.Use(Biome.Camp);
            Forget();
            Physics.SyncTransforms();
        }

        /// <summary>Takes the clearing away, because the game goes to another place.</summary>
        public static void Forget()
        {
            if (!IsOpen)
                return;
            IsOpen = false;
            castle = null;
            castleLights.Clear();
            if (folk)
                Helpers.Kill(folk.gameObject);
            folk = null;
            World.DropYard();
        }
    }
}
