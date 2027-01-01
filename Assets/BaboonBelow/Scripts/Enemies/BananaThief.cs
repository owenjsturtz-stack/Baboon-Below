using UnityEngine;

namespace BB
{
    /// <summary>Banana Thief. Grabs some of your bananas and runs for it. Catch him to get everything back and more.</summary>
    public sealed class BananaThief : Enemy
    {
        int loot;
        bool hasBananas, away;
        float hopTime, turnAt;
        Vector3 runDirection;
        protected override string DieSound => "poof";

        protected override void Setup()
        {
            Ball("Body", new Vector3(0, .34f, 0), .21f);
            Ball("Head", new Vector3(0, .60f, .02f), .18f, 1.2f);
        }

        protected override void Think(float deltaTime)
        {
            if (SpawnThink() || StunThink())
                return;
            var player = Target;
            if (player == null)
                return;
            if (state == EnemyState.Move)
            {
                var forward = World.Flow(position, player.Feet);
                if (forward == Vector3.zero)
                    forward = DirectionTo(player).normalized;
                Walk(forward, type.speed * SpeedFactor, deltaTime);
                if (Dist < 1.25f && player.Feet.y - position.y < .9f)
                    SetState(EnemyState.Act, 0);
                else if (StateTime > 16)
                    SetState(EnemyState.Recover, 1);
            }
            else if (state == EnemyState.Act)
            {
                Walk(DirectionTo(player).normalized, type.speed * 1.25f * SpeedFactor, deltaTime);
                if (hasBananas)
                {
                    SetState(EnemyState.Recover, 1);
                }
                else if (StateTime > .55f)
                {
                    SetState(EnemyState.Recover, 0);
                }
            }
            else if (state == EnemyState.Recover)
            {
                if (step == 0)
                {
                    if (StateTime > .7f)
                        SetState(EnemyState.Move);
                    return;
                }

                if (Time.time > turnAt)
                {
                    turnAt = Time.time + .28f;
                    float best = -99;
                    for (int i = 0; i < 12; i++)
                    {
                        var vector = Helpers.OnCircle(i * .5236f + wobble, 1);
                        var other = position + vector * 1.6f;
                        if ((World.Clamp(other, radius) - other).Flat().magnitude > .25f)
                            continue;
                        float s = Vector3.Dot(vector, runDirection) * .7f;
                        foreach (var pl in Player.All)
                        {
                            if (!pl.down)
                                s += Mathf.Min(6, (other - pl.Feet).Flat().magnitude) * .9f;
                        }

                        if (s > best)
                        {
                            best = s;
                            runDirection = vector;
                        }
                    }
                }

                Walk(runDirection, type.speed * 1.12f * SpeedFactor, deltaTime);
                if (StateTime > 13)
                {
                    MultiplayerManager.SendToAll(Tell(2));
                    Die(new HitInfo { attackerId = MultiplayerManager.myId, direction = Vector3.up, back = true });
                }
            }
        }

        public override void OnMessage(int code, MessageBuffer message)
        {
            if (code == 1)
            {
                loot += message.Short();
                hasBananas = true;
                SoundPlayer.Play("laugh", Center, 1);
                VisualEffects.Number(Center + Vector3.up * .5f, "HEE HEE!", new Color(1, .85f, .3f), 1.1f);
                Loot3();
            }
            else if (code == 2)
            {
                away = true;
                GameMenus.Toast("THE THIEF GOT AWAY", "", 2, new Color(1, .7f, .5f));
                SoundPlayer.Play("laugh", Center, 1, 1.15f);
            }
        }

        void Loot3()
        {
            for (int i = 0; i < 6; i++)
                VisualEffects.Emit(VisualEffects.T.Star, Center + Random.insideUnitSphere * .3f,
                    Vector3.up * Helpers.RandomBetween(.5f, 1.5f), .14f, .6f, new Color(1, .85f, .3f));
        }

        protected override void Enter()
        {
            base.Enter();
            if (state == EnemyState.Act)
                SoundPlayer.Play("swing", Center, .8f, 1.3f);
            if (state == EnemyState.Recover && step == 1)
                runDirection = (position - (Target != null ? Target.Feet : position + Vector3.back)).Flat().normalized;
        }

        protected override void Shared(float deltaTime)
        {
            if (state == EnemyState.Act && StateTime > .05f && !struck)
            {
                var localPlayer = Player.LocalPlayer;
                if (localPlayer != null && !localPlayer.down
                    && (Helpers.SegClosest(PlayerMovement.Instance.Feet, localPlayer.head, Center) - Center).magnitude < .42f * scale
                    + PlayerMovement.BodyR)
                {
                    struck = true;
                    int count = Mathf.Min(RunInventory.bananas, 6 + 2 * DungeonRun.floor + RunInventory.bananas / 6);
                    if (count > 0)
                    {
                        RunInventory.bananas -= count;
                        VisualEffects.Number(localPlayer.head + PlayerMovement.Instance.Flat * .5f, "-" + count, new Color(1, .6f, .3f),
                            1.2f);
                        HUD.Pulse(new Color(1, .7f, .2f), .5f);
                        GameMenus.Toast("STOP, THIEF!", "He took " + count + " bananas. Catch him!", 2.4f, new Color(1, .8f, .3f));
                    }

                    MultiplayerManager.SendToAll(Tell(1).Short(count));
                }
            }

            if (state == EnemyState.Recover && step == 1 && Helpers.Chance(deltaTime * 5))
                VisualEffects.Emit(VisualEffects.T.Star, position + Vector3.up * .4f, Vector3.up * .3f, .12f, .6f, new Color(1, .85f, .3f));
            if (move > 1.5f)
            {
                hopTime -= deltaTime * move;
                if (hopTime < 0)
                {
                    hopTime = 1.1f;
                    SoundPlayer.Play("palm", position, .2f, 1.7f);
                }
            }
        }

        protected override void Died(HitInfo hit)
        {
            if (!away && !hit.back)
            {
                Loot.Bananas(Center, loot + 6 + DungeonRun.floor);
                SaveSystem.Data.thieves++;
                SaveSystem.Dirty();
                Achievement.Check();
                GameMenus.Toast("THIEF CAUGHT!", "", 1.8f, new Color(.7f, 1, .6f));
                SoundPlayer.PlayUi("golden", .6f);
                if (Helpers.Chance(.35f * FloorEvents.GearLuck))
                    Rewards.GearStand(World.Free(World.RoomAt(position), position), Rewards.RollGear(1.2f), World.RoomAt(position));
            }

            base.Died(hit);
        }

        protected override void Anim(float deltaTime)
        {
            float width = Mathf.Sin(phase * 6.2f);
            float radius = Mathf.Clamp01(move / 2);
            float sine = Mathf.Sin(Time.time * 3 + wobble);
            float ar = state == EnemyState.Act ? -95 : -width * 48 * radius;
            FindBone("Body").Rotate(12 * radius + (state == EnemyState.Stun ? Mathf.Sin(StateTime * 14) * 14 : 0), 0, width * 5 * radius);
            FindBone("Body").Move(Vector3.up * Mathf.Abs(width) * .06f * radius);
            FindBone("Head").Rotate(-10 * radius, state == EnemyState.Recover && step == 1 ? Mathf.Sin(Time.time * 4) * 40 : sine * 6, 0);
            FindBone("Sack").Rotate(width * 7 * radius, 0, sine * 4);
            float sk = 1 + Mathf.Min(.35f, loot * .012f);
            FindBone("Sack").Scale(sk, sk, sk);
            FindBone("Arm_L").Rotate(state == EnemyState.Act ? ar : -ar);
            FindBone("Arm_R").Rotate(ar);
            FindBone("Leg_L").Rotate(width * 56 * radius);
            FindBone("Leg_R").Rotate(-width * 56 * radius);
            FindBone("Tail1").Rotate(sine * 8 - 14 * radius, width * 12 * radius, 0);
            FindBone("Tail2").Rotate(sine * 14 - 20 * radius, width * 16 * radius, 0);
        }
    }
}
