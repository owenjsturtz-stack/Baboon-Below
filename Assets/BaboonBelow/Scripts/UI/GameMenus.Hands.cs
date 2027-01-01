using UnityEngine;

namespace BB
{
    /// <summary>How fingers press buttons and pick things up.</summary>
    public static partial class GameMenus
    {
        public static void Tick(float deltaTime)
        {
            btns.RemoveAll(button => !button.transform);
            things.RemoveAll(thing => thing.gone || !thing.transform);
            var movement = PlayerMovement.Instance;
            bool dead = Player.LocalPlayer != null && Player.LocalPlayer.down && !panel;
            for (int i = 0; i < btns.Count; i++)
            {
                if (btns[i].Shown)
                    btns[i].Tick(deltaTime);
            }

            Interactable near = null;
            float nd = 1.25f;
            var eye = movement.camT.position;
            if (ControllerInput.mode == ControllerInput.Mode.Desktop)
            {
                Mouse(deltaTime);
                if (CameraTablet.Hand(1, PlayerMovement.Instance.hands[1]))
                    busy[0] = busy[1] = true;
            }
            else
            {
                for (int i = 0; i < 2; i++)
                    HandUse(i, dead);
            }

            for (int i = 0; i < things.Count; i++)
            {
                var thing = things[i];
                if (thing.gone || !thing.transform)
                    continue;
                thing.hover = Mathf.MoveTowards(thing.hover, 0, deltaTime * 5);
                thing.pop = Mathf.MoveTowards(thing.pop, 1, deltaTime * 3);
                thing.tick?.Invoke(deltaTime);
                if (!thing.transform || !thing.IsAvailable || thing.info == null)
                    continue;
                float distance = (thing.Position - movement.Chest).magnitude;
                if (thing.hover > .5f)
                    distance -= .8f;
                if (distance < nd)
                {
                    nd = distance;
                    near = thing;
                }
            }

            Card(near, eye);
            Toasts(deltaTime);
            panelTick?.Invoke(deltaTime);
            Bombs();
        }

        static void HandUse(int i, bool dead)
        {
            var hand = PlayerMovement.Instance.hands[i];
            hovB[i] = null;
            var was = hovT[i];
            hovT[i] = null;
            busy[i] = false;
            fingerDots[i].gameObject.SetActive(false);
            line[i].gameObject.SetActive(false);
            if (dead || ControllerInput.away)
                return;
            if (CameraTablet.HeldBy == i)
            {
                busy[i] = true;
                return;
            }

            var tip = hand.position + hand.Forward * .075f;
            PushButton best = null;
            float bk = 1e9f;
            float max = panel || MainMenu.IsOpen ? 3 : 2.2f;
            for (int k = 0; k < btns.Count; k++)
            {
                var button = btns[k];
                if (!button.Shown || panel && !button.transform.IsChildOf(panel) || i == 0
                    && (OwnerMenu.Held && button.transform.IsChildOf(OwnerMenu.Held) || ModeratorMenus.Held
                    && button.transform.IsChildOf(ModeratorMenus.Held)) || button.film
                    && (Player.LocalPlayer.drawn[i] || !CameraTablet.Calm(hand)))
                    continue;
                if (button.Poke(i, tip))
                {
                    button.Press(i);
                    busy[i] = true;
                    return;
                }

                if (button.hover > .9f && (button.transform.position - tip).sqrMagnitude < .2f)
                    busy[i] = true;
                if (button.HitByRay(hand.position, hand.Forward, button.film ? .9f : max, out float distance) && distance < bk)
                {
                    bk = distance;
                    best = button;
                }
            }

            if (panel)
            {
                busy[i] = true;
            }
            else if (CameraTablet.Hand(i, hand))
            {
                busy[i] = true;
                return;
            }

            if (!panel && holding[i] == 0)
            {
                Interactable interactable = null;
                float bestDistance = 1e9f;
                foreach (var thing in things)
                {
                    if (!thing.IsAvailable || thing.onUse == null)
                        continue;
                    float distance = Mathf.Min((thing.Position - hand.position).magnitude, (thing.Position - tip).magnitude);
                    if (distance < thing.radius + .05f && distance < bestDistance)
                    {
                        bestDistance = distance;
                        interactable = thing;
                    }
                }

                if (interactable != null)
                {
                    busy[i] = true;
                    if (interactable != was)
                    {
                        ControllerInput.Buzz(i, .25f, .03f);
                        SoundPlayer.PlayUi("tick", .25f);
                    }

                    interactable.hover = 1;
                    hovT[i] = interactable;
                    if (hand.gripDown || hand.trigDown || interactable.touch)
                        interactable.onUse(i);
                    return;
                }
            }

            if (best != null)
            {
                best.hover = Mathf.Max(best.hover, .8f);
                hovB[i] = best;
                busy[i] = true;
                var point = hand.position + hand.Forward * bk;
                fingerDots[i].gameObject.SetActive(true);
                fingerDots[i].position = point - hand.Forward * .02f;
                fingerDots[i].rotation = best.transform.rotation;
                line[i].gameObject.SetActive(true);
                var start = hand.position + hand.Forward * .10f;
                float length = Mathf.Max(.01f, bk - .10f);
                line[i].SetPositionAndRotation(start + hand.Forward * length * .5f, Quaternion.LookRotation(hand.Forward));
                line[i].localScale = new Vector3(.004f, .004f, length);
                if (best.onSlide != null && hand.trig)
                    best.Drag(i);
                else if (best.onSlide == null && hand.trigDown)
                    best.Press(i);
            }
        }

        static void Mouse(float deltaTime)
        {
            busy[0] = busy[1] = false;
            var cam = PlayerMovement.Instance.camera;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            Ray ray = ControllerInput.locked || mouse == null ? new Ray(cam.transform.position, cam.transform.forward)
                : cam.ScreenPointToRay(mouse.position.ReadValue());
            PushButton best = null;
            float bk = 1e9f;
            foreach (var button in btns)
            {
                if (!button.Shown || panel && !button.transform.IsChildOf(panel))
                    continue;
                if (button.HitByRay(ray.origin, ray.direction, 6, out float distance) && distance < bk)
                {
                    bk = distance;
                    best = button;
                }
            }

            if (best != null)
            {
                best.hover = 1;
                busy[0] = busy[1] = true;
                if (best.onSlide != null && mouse != null && mouse.leftButton.isPressed)
                    best.Drag(-1);
                else if (best.onSlide == null && ControllerInput.click)
                    best.Press(-1);
                return;
            }

            if (panel)
                return;
            Interactable interactable = null;
            float bs = .20f;
            foreach (var thing in things)
            {
                if (!thing.IsAvailable || thing.onUse == null)
                    continue;
                var vector = thing.Position - ray.origin;
                float length = Vector3.Dot(vector, ray.direction);
                if (length < 0 || length > 2.3f)
                    continue;
                float o = (vector - ray.direction * length).magnitude - thing.radius;
                if (o < bs)
                {
                    bs = o;
                    interactable = thing;
                }
            }

            if (interactable != null)
            {
                interactable.hover = 1;
                busy[0] = busy[1] = true;
                if (ControllerInput.click || interactable.touch)
                    interactable.onUse(1);
            }
        }

        static void Card(Interactable thing, Vector3 eye)
        {
            bool on = thing != null;
            if (card.gameObject.activeSelf != on)
                card.gameObject.SetActive(on);
            if (!on)
            {
                cardFor = null;
                return;
            }

            string first = thing.title?.Invoke() ?? "";
            string second = thing.info();
            if (cardFor != thing || cardT.text != first || cardB.text != second)
            {
                cardFor = thing;
                cardT.text = first;
                cardB.text = second;
                cardT.color = thing.color;
                cardB.ForceMeshUpdate();
                float hh = Mathf.Max(.04f, cardB.preferredHeight);
                float tot = hh + .11f;
                cardBg.localScale = new Vector3(.58f, tot, 1);
                cardBg.localPosition = new Vector3(0, 0, .02f);
                cardT.transform.localPosition = new Vector3(0, tot * .5f - .045f, 0);
                cardB.transform.localPosition = new Vector3(0, tot * .5f - .085f - .05f, 0);
                cardBg.localScale = new Vector3(.58f, tot, .5f);
            }

            var point = thing.Position + Vector3.up * (.30f + cardBg.localScale.y * .5f);
            var delta = point - eye;
            card.position = Vector3.Lerp(card.position, point, (card.position - point).sqrMagnitude > .5f ? 1 : .2f);
            card.rotation = Quaternion.LookRotation(delta.sqrMagnitude < .01f ? Vector3.forward : delta);
            card.localScale = Vector3.one * Mathf.Clamp(delta.magnitude * .85f, .55f, 1.2f);
        }

        static bool Prop(int i, TrackedHand hand, bool down)
        {
            if (holding[i] == -1)
            {
                var target = heldT[i];
                if (target)
                {
                    target.position = hand.position + hand.rotation * new Vector3(0, -.10f, .16f);
                    target.rotation = hand.rotation * Quaternion.Euler(-20, 0, 0);
                }

                if (hand.grip && !down)
                    return true;
                holding[i] = 0;
                if (target)
                    Helpers.Kill(target.gameObject);
                heldT[i] = null;
                bool pc = ControllerInput.mode == ControllerInput.Mode.Desktop;
                var vector = pc ? PlayerMovement.Instance.headRot * Vector3.forward * 10 + Vector3.up * 1.4f : hand.velocity * 1.45f;
                if (pc || hand.Speed > 1.5f)
                {
                    var direction = vector.normalized;
                    var toAim = Enemy.ClosestToAim(hand.position, direction, 12, .84f);
                    if (toAim != null)
                    {
                        var aimPoint = toAim.AimPoint;
                        vector = Helpers.LobVelocity(hand.position, aimPoint,
                            Mathf.Clamp((aimPoint - hand.position).magnitude / Mathf.Max(8, vector.magnitude), .2f, 1.2f), 9.8f);
                    }

                    SoundPlayer.Play("throw", hand.position, .8f);
                    ControllerInput.Buzz(i, .5f, .06f);
                }

                Projectile.Fire(ProjectileKind.Pot, hand.position + (pc || hand.Speed > 1.5f ? vector.normalized * .15f : Vector3.zero),
                    vector, (heldK[i] == 1 ? 34 : 26) * (1 + .12f * DungeonRun.floor) * RunInventory.DmgMul(false), 0, heldK[i], i);
                return true;
            }

            if (!hand.gripDown || busy[i] || hand.climb || down || DungeonRun.phase != RunPhase.Dungeon)
                return false;
            int loose = World.Loose(hand.position, ControllerInput.mode == ControllerInput.Mode.Desktop ? .55f : .15f);
            if (loose < 0)
                return false;
            string kind = World.TakeLoose(loose);
            heldK[i] = kind == "pot" ? 0 : 1;
            holding[i] = -1;
            heldT[i] = Helpers.NewObject("held", root, AssetLoader.Mesh(kind), AssetLoader.Char("Props")).transform;
            heldT[i].localScale = Vector3.one * (kind == "pot" ? .62f : .46f);
            SoundPlayer.Play("grab", hand.position, .8f);
            ControllerInput.Buzz(i, .6f, .06f);
            return true;
        }

        // ---------- picking up bombs (Fuselings) and throwing them
        static void Bombs()
        {
            var localPlayer = Player.LocalPlayer;
            if (localPlayer == null)
                return;
            for (int i = 0; i < 2; i++)
            {
                var hand = PlayerMovement.Instance.hands[i];
                if (holding[i] == CameraTablet.Carried || CarriesHeavy(i))
                    continue;
                if (holding[i] == -2)
                {
                    if (!hand.grip)
                        holding[i] = 0;
                    continue;
                }

                if ((holding[i] == 0 || holding[i] == -1) && Prop(i, hand, localPlayer.down))
                    continue;
                if (holding[i] != 0)
                {
                    var enemy = Enemy.Get(holding[i]);
                    if (enemy == null || enemy.dead || Time.time - heldAt[i] > .7f && enemy.state != EnemyState.Held)
                    {
                        holding[i] = 0;
                        continue;
                    }

                    if (!hand.grip || localPlayer.down)
                    {
                        var vector = hand.velocity * 1.5f;
                        if (hand.Speed > 1.6f)
                        {
                            var direction = vector.normalized;
                            var target = Enemy.FindBoss();
                            var aimAt = target != null && Vector3.Dot((target.AimPoint - hand.position).normalized, direction) > .55f
                                ? target : Enemy.ClosestToAim(hand.position, direction, 13, .8f);
                            if (aimAt != null && aimAt.id != holding[i])
                            {
                                var aimPoint = aimAt.AimPoint;
                                float clamp = Mathf.Clamp((aimPoint - hand.position).magnitude / Mathf.Max(7, vector.magnitude), .25f,
                                    1.3f);
                                vector = Helpers.LobVelocity(hand.position, aimPoint, clamp, 9.8f);
                            }
                            else
                            {
                                vector += Vector3.up * 1.2f;
                            }
                        }

                        MultiplayerManager.ToHost(MultiplayerManager.Begin(GameEvent.Drop).Int(holding[i]).Vector(vector));
                        SoundPlayer.Play("throw", hand.position, .8f);
                        holding[i] = 0;
                    }

                    continue;
                }

                if (!hand.gripDown || busy[i] || hand.climb || localPlayer.down)
                    continue;
                foreach (var enemy in Enemy.All)
                {
                    if (enemy is FuselingBomb && !enemy.dead
                        && (enemy.state == EnemyState.Move || enemy.state == EnemyState.Act || enemy.state == EnemyState.Stun
                        || enemy.state == EnemyState.Recover || enemy.state == EnemyState.Idle)
                        && (enemy.Center - hand.position).magnitude < .42f * Mathf.Sqrt(enemy.scale))
                    {
                        holding[i] = enemy.id;
                        heldAt[i] = Time.time;
                        MultiplayerManager.ToHost(MultiplayerManager.Begin(GameEvent.Hold).Int(enemy.id).Byte(i));
                        SoundPlayer.Play("grab", hand.position, .8f);
                        ControllerInput.Buzz(i, .7f, .08f);
                        break;
                    }
                }
            }
        }

    }
}
