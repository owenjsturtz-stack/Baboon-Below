using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Everything on the floor that hurts: traps, fire, poison and geysers.</summary>
    public static partial class World
    {
        /// <summary>A burning flame at a point.</summary>
        public static void Fire(Transform parent, Vector3 point, float size)
        {
            var keep = new List<(Vector3, float, float, Color)>(flames);
            flames.Clear();
            flames.Add((point, size, 0, biome.torch));
            Flames(parent, parent.position);
            flames.AddRange(keep);
        }

        public static Vector3 Hole(Vector3 near, Vector3 not)
        {
            var room = RoomAt(near);
            if (room == null || room.holes.Count == 0)
                return not;
            var end = room.holes[0];
            float bestDistance = 1e9f;
            foreach (var hole in room.holes)
            {
                if ((hole - not).sqrMagnitude < 1 && room.holes.Count > 1)
                    continue;
                float distance = (hole - near).sqrMagnitude * Helpers.RandomBetween(.6f, 1.6f);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    end = hole;
                }
            }

            return end;
        }

        // ---------- breaking things
        public static bool HitProps(Vector3 start, Vector3 end, float rad, float speed, Vector3 direction)
        {
            if (currentRoom == null || speed < 1.5f)
                return false;
            bool any = false;
            for (int i = 0; i < currentRoom.breakables.Count; i++)
            {
                var breakable = currentRoom.breakables[i];
                if (breakable.gone)
                    continue;
                var center = breakable.position + Vector3.up * Mathf.Clamp(end.y, .1f, breakable.height);
                if ((Helpers.SegClosest(start, end, center) - center).sqrMagnitude < (breakable.radius + rad) * (breakable.radius + rad))
                {
                    if (breakable.kind == "crackwall")
                    {
                        if (Time.time < crackAt)
                            continue;
                        crackAt = Time.time + .28f;
                        breakable.health -= speed > 5 ? 2 : 1;
                        SoundPlayer.Play("hit_rock", end, .9f);
                        VisualEffects.Chunks("rock_c", AssetLoader.Char("Props"), end, 3, 2, .35f);
                        if (breakable.health > 0)
                        {
                            any = true;
                            continue;
                        }
                    }

                    MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.Break).Byte(currentRoom.id).Byte(i).Vector(direction));
                    any = true;
                }
            }

            return any;
        }

        public static void HitPropsRadius(Vector3 point, float range)
        {
            if (currentRoom == null)
                return;
            for (int i = 0; i < currentRoom.breakables.Count; i++)
            {
                var breakable = currentRoom.breakables[i];
                if (!breakable.gone && (breakable.position - point).Flat().magnitude < range + breakable.radius * .6f)
                    MultiplayerManager
                        .SendToAll(MultiplayerManager.Begin(GameEvent.Break).Byte(currentRoom.id).Byte(i)
                        .Vector((breakable.position - point).normalized));
            }
        }

        public static void ReadBreak(MessageBuffer message)
        {
            int ri = message.Byte();
            int i = message.Byte();
            var delta = message.Vector();
            if (ri >= rooms.Count || i >= rooms[ri].breakables.Count)
                return;
            var room = rooms[ri];
            var breakable = room.breakables[i];
            if (breakable.gone)
                return;
            breakable.gone = true;
            breakable.transform.gameObject.SetActive(false);
            var center = breakable.position + Vector3.up * breakable.height * .5f;
            if (breakable.kind == "crackwall")
            {
                breakable.link.opened = true;
                breakable.link.open = 1;
                SoundPlayer.Play("explode", center, .8f, .8f);
                SoundPlayer.Play("j_clear", center, 0);
                VisualEffects.Chunks("rock_c", AssetLoader.Char("Props"), center, 26, 4, .9f, delta * 2);
                VisualEffects.Chunks("rubble", AssetLoader.Char("Props"), center, 6, 3, .5f, delta * 2);
                VisualEffects.Dust(breakable.position, 14, 2, new Color(.55f, .5f, .45f, .6f));
                if (currentRoom == room)
                    GameMenus.Toast("SECRET!", "You found a hidden room", 3, new Color(1, .85f, .4f));
                Physics.SyncTransforms();
                return;
            }

            SoundPlayer.Play(breakable.kind == "pot" ? "break_pot" : "break_wood", center, .85f);
            VisualEffects.Chunks(breakable.kind == "pot" ? "pot" : breakable.kind == "crate" ? "crate" : "barrel",
                AssetLoader.Char("Props"), center, 7, 2.6f, .30f, delta * 2);
            VisualEffects.Dust(breakable.position, 4, .7f, new Color(.6f, .55f, .5f, .4f));
            if (Helpers.Chance(.55f))
                Loot.Bananas(center, Helpers.Chance(.3f) ? 3 : 1);
            if (Helpers.Chance(.055f * FloorEvents.Hearts))
                Loot.Heart(center);
        }

        // ---------- dangers on the floor
        struct DamageCloud
        {
            public Vector3 position;
            public float radius, until, damage, next;
            public bool fire;
        }

        struct Geyser
        {
            public Vector3 position;
            public float radius, time, damage;
            public bool done;
        }

        public static void AddCloud(Vector3 point, float range, float life, float dmg, bool fire = false)
        {
            if (GroundY(point) < -1)
                return;
            clouds.Add(new DamageCloud { position = point.WithY(GroundY(point)), radius = range, until = Time.time + life, damage = dmg,
                fire = fire });
        }

        public static void AddGeyser(Vector3 point, float range, float dmg)
        {
            geysers.Add(new Geyser { position = point, radius = range, time = 0, damage = dmg });
            VisualEffects.Warn(point, range, new Color(1, .4f, .1f), .95f);
        }

        static bool OnMe(Vector3 point, float radius, float height)
        {
            var localPlayer = Player.LocalPlayer;
            if (localPlayer == null || localPlayer.down)
                return false;
            var forward = PlayerMovement.Instance.Feet;
            return (forward - point).Flat().magnitude < radius + .08f && forward.y - point.y < height && forward.y - point.y > -.5f;
        }

        static void Dangers(float deltaTime)
        {
            for (int i = clouds.Count - 1; i >= 0; i--)
            {
                var cloud = clouds[i];
                if (Time.time > cloud.until)
                {
                    clouds.RemoveAt(i);
                    continue;
                }

                if (Helpers.Chance(deltaTime * 26))
                {
                    var offset = cloud.position + Helpers.OnCircle(Helpers.RandomBetween(0, 6.28f),
                        cloud.radius * Mathf.Sqrt(Helpers.Rand));
                    if (cloud.fire)
                        VisualEffects.Emit(VisualEffects.T.Glow, offset + Vector3.up * .1f, Vector3.up * Helpers.RandomBetween(.6f, 1.6f),
                            .35f, .45f, new Color(1, .45f, .1f));
                    else
                        VisualEffects.Emit(VisualEffects.T.Smoke, offset + Vector3.up * .2f, Vector3.up * .25f,
                            Helpers.RandomBetween(.5f, .9f), 1, new Color(.62f, .8f, .22f, .34f));
                }

                if (Time.time > cloud.next && OnMe(cloud.position, cloud.radius, .8f))
                {
                    cloud.next = Time.time + .7f;
                    Player.LocalPlayer.Hurt(cloud.damage, cloud.position, 0, null, true);
                }

                clouds[i] = cloud;
            }

            for (int i = geysers.Count - 1; i >= 0; i--)
            {
                var geyser = geysers[i];
                geyser.time += deltaTime;
                if (!geyser.done && geyser.time > .95f)
                {
                    geyser.done = true;
                    SoundPlayer.Play("fire_hit", geyser.position, .8f);
                    Atmosphere.AddFlash(geyser.position + Vector3.up, new Color(2, .9f, .3f), 5, .4f);
                    if (OnMe(geyser.position, geyser.radius, 2.6f))
                        Player.LocalPlayer.Hurt(geyser.damage, geyser.position, 3, null, true);
                }

                if (geyser.done)
                {
                    for (int k = 0; k < 3; k++)
                        VisualEffects.Emit(VisualEffects.T.Glow,
                            geyser.position + Helpers.OnCircle(Helpers.RandomBetween(0, 6.3f),
                            Helpers.RandomBetween(0, geyser.radius * .7f)), Vector3.up * Helpers.RandomBetween(5, 9), .5f, .45f,
                            new Color(1, .5f, .12f));
                }

                if (geyser.time > 1.45f)
                    geysers.RemoveAt(i);
                else
                    geysers[i] = geyser;
            }

            if (currentRoom == null)
                return;
            float clock = MultiplayerManager.Clock;
            bool fight = currentRoom.state == RoomState.Fight || currentRoom.type == RoomType.Challenge || !currentRoom.Fight;
            foreach (var trap in currentRoom.traps)
            {
                switch (trap.kind)
                {
                    case '^':
                    {
                        float progress = Mathf.Repeat(clock + trap.timeOffset, 3.2f);
                        float y = progress < 2f ? -.95f : progress < 2.5f ? -.62f + Mathf.Sin(progress * 60) * .02f : progress < 2.58f
                            ? Mathf.Lerp(-.62f, 0, (progress - 2.5f) / .08f) : progress < 3f ? 0
                            : Mathf.Lerp(0, -.95f, (progress - 3f) / .2f);
                        trap.transform.position = trap.position + Vector3.up * y;
                        if (progress > 2.5f && progress < 2.6f && trap.sndAt < Time.time)
                        {
                            trap.sndAt = Time.time + 1;
                            SoundPlayer.Play("spikes", trap.position, .5f);
                        }

                        if (progress > 2.5f && progress < 3.05f && Time.time > trap.next)
                        {
                            trap.next = Time.time + .5f;
                            var forward = PlayerMovement.Instance.Feet;
                            if (Player.LocalPlayer != null && !Player.LocalPlayer.down && Mathf.Abs(forward.x - trap.position.x) < .92f
                                && Mathf.Abs(forward.z - trap.position.z) < .92f && forward.y < .5f)
                            {
                                if (Player.LocalPlayer.Hurt(9, trap.position - Vector3.up, 0, null, true))
                                    PlayerMovement.Instance.Launch(Vector3.up * 4 + PlayerMovement.Instance.velocity.Flat() * .5f);
                            }

                            FoeTrap(trap.position, .95f, 14, Vector3.up);
                        }

                        break;
                    }

                    case 'v':
                    {
                        float progress = Mathf.Repeat(clock + trap.timeOffset, 4.4f);
                        var color = lava ? new Color(1, .5f, .12f) : currentRoom != null && (biome == Biome.All[2] || biome == Biome.All[4])
                            ? new Color(.5f, .85f, 1) : new Color(.6f, 1, .3f);
                        if (progress > 2.6f && progress < 3.2f && Helpers.Chance(deltaTime * 22))
                            VisualEffects.Emit(VisualEffects.T.Smoke, trap.position + Vector3.up * .15f, Vector3.up * 1.4f, .28f, .5f,
                                new Color(.8f, .8f, .8f, .35f));
                        if (progress > 3.2f && progress < 4.3f)
                        {
                            if (trap.sndAt < Time.time)
                            {
                                trap.sndAt = Time.time + 2;
                                SoundPlayer.Play("flame", trap.position, .6f);
                                Atmosphere.AddFlash(trap.position + Vector3.up, color * 1.5f, 4.5f, 1.1f);
                            }

                            for (int i = 0; i < 2; i++)
                                VisualEffects.Emit(VisualEffects.T.Glow, trap.position + Vector3.up * .15f + Random.insideUnitSphere * .14f,
                                    Vector3.up * Helpers.RandomBetween(3.5f, 6) + Random.insideUnitSphere * .5f, .42f, .45f, color);
                            if (Time.time > trap.next)
                            {
                                trap.next = Time.time + .45f;
                                if (OnMe(trap.position, .55f, 2.2f))
                                {
                                    Player.LocalPlayer.Hurt(10, trap.position, 2.4f, null, true);
                                    if (biome == Biome.All[2] || biome == Biome.All[4])
                                    {
                                        PlayerMovement.Instance.speedMul = .55f;
                                        HUD.slowUntil = Time.time + 2;
                                    }
                                }

                                FoeTrap(trap.position, .6f, 10, Vector3.zero);
                            }
                        }

                        break;
                    }

                    case 'A':
                    {
                        float angle = Mathf.Sin(clock * 2.0f + trap.timeOffset) * 66;
                        trap.transform.rotation = Quaternion.Euler(0, trap.axis, 0) * Quaternion.Euler(0, 0, angle);
                        var end = trap.transform.TransformPoint(new Vector3(0, -3.0f, 0));
                        if (Mathf.Abs(angle) < 12 && trap.sndAt < Time.time)
                        {
                            trap.sndAt = Time.time + .8f;
                            SoundPlayer.Play("axe", end, .5f);
                        }

                        if (Time.time > trap.next && Player.LocalPlayer != null && !Player.LocalPlayer.down)
                        {
                            var center = Helpers.SegClosest(PlayerMovement.Instance.Feet, Player.LocalPlayer.head, end);
                            if ((center - end).magnitude < .5f + PlayerMovement.BodyR)
                            {
                                trap.next = Time.time + .8f;
                                var sw = trap.transform.right * Mathf.Cos(clock * 2 + trap.timeOffset);
                                Player.LocalPlayer.Hurt(14, end - sw, 4.5f, null, true);
                            }

                            FoeTrap(end.WithY(0), .6f, 22, trap.transform.right * Mathf.Sign(Mathf.Cos(clock * 2 + trap.timeOffset)),
                                false);
                        }

                        break;
                    }

                    case 'o':
                        if (Time.time > trap.next && Player.LocalPlayer != null)
                        {
                            var forward = PlayerMovement.Instance.Feet;
                            float distance = (forward - trap.position).Flat().magnitude;
                            bool hand = false;
                            foreach (var trackedHand in PlayerMovement.Instance.hands)
                            {
                                if ((trackedHand.position - trap.position - Vector3.up * .72f).magnitude < .55f
                                    && trackedHand.velocity.y < -1.2f)
                                    hand = true;
                            }

                            if (distance < .72f && forward.y < 1.05f && PlayerMovement.Instance.velocity.y <= .5f
                                && (forward.y > .35f || distance < .45f) || hand)
                            {
                                trap.next = Time.time + .35f;
                                var vector = PlayerMovement.Instance.velocity.Flat() * 1.25f;
                                PlayerMovement.Instance.Launch(Vector3.ClampMagnitude(vector, 4) + Vector3.up * 8.1f);
                                SoundPlayer.Play("bounce", trap.position, .9f);
                                VisualEffects.Burst(VisualEffects.T.Glow, trap.position + Vector3.up * .8f, 12, 2, .14f, .5f,
                                    new Color(.7f, .5f, 1));
                                ControllerInput.Buzz(0, .5f, .1f);
                                ControllerInput.Buzz(1, .5f, .1f);
                            }
                        }

                        break;
                }
            }
        }

        static void FoeTrap(Vector3 point, float range, float dmg, Vector3 way, bool ground = true)
        {
            if (!MultiplayerManager.IsHost)
                return;
            for (int i = Enemy.All.Count - 1; i >= 0; i--)
            {
                var enemy = Enemy.All[i];
                if (enemy.dead || enemy.Boss || enemy.type.flies && ground || enemy.state == EnemyState.Hide
                    || (enemy.position - point).Flat().magnitude > range + enemy.radius * .6f || foeCd.TryGetValue(enemy.id, out var t)
                    && Time.time < t)
                    continue;
                foeCd[enemy.id] = Time.time + .9f;
                enemy.LocalHit(dmg, way, .3f);
                VisualEffects.Number(enemy.Center, Mathf.RoundToInt(dmg).ToString(), new Color(1, .7f, .6f), .8f);
                enemy.Apply(new HitInfo { damage = dmg * (1 + .15f * DungeonRun.floor), knock = 2.4f, direction = way },
                    MultiplayerManager.myId);
            }

            if (foeCd.Count > 60)
                foeCd.Clear();
        }

    }
}
