using UnityEngine;

namespace BB
{
    /// <summary>What every monster does in every frame.</summary>
    public abstract partial class Enemy
    {
        // ---------- each frame
        public static void TickAll(float deltaTime)
        {
            if (GameManager.testing && TestSettings.extra.ContainsKey("-bb-hitview"))
            {
                foreach (var otherEnemy in All)
                    otherEnemy.ShowShape();
            }

            AttackTurns.Count();
            for (int i = All.Count - 1; i >= 0; i--)
            {
                if (i >= All.Count)
                    continue;
                var enemy = All[i];
                if (enemy.dead)
                {
                    All.Remove(enemy);
                    if (enemy.shieldGo)
                        Object.Destroy(enemy.shieldGo);
                    enemy.Gone();
                    continue;
                }

                try
                {
                    enemy.Tick(deltaTime);
                }
                catch (System.Exception error)
                {
                    Debug.LogException(error);
                }
            }

            for (int i = corpses.Count - 1; i >= 0; i--)
            {
                var corpse = corpses[i];
                corpse.time += deltaTime;
                corpse.velocity.y -= 9 * deltaTime * (corpse.spin == Vector3.zero ? 0 : 1);
                corpse.position += corpse.velocity * deltaTime;
                if (corpse.position.y < .02f && corpse.velocity.y < 0 && corpse.spin != Vector3.zero)
                {
                    corpse.position.y = .02f;
                    corpse.velocity *= .5f;
                    corpse.velocity.y = -corpse.velocity.y * .4f;
                    corpse.spin *= .5f;
                }

                corpse.rotation = Quaternion.Euler(corpse.spin * deltaTime) * corpse.rotation;
                var target = corpse.body.model.transform;
                target.SetPositionAndRotation(corpse.position, corpse.rotation);
                float progress = corpse.time / corpse.life;
                corpse.body.material.SetFloat(ShaderIds.Dis, Mathf.Clamp01(progress * 1.05f));
                corpse.body.material.SetColor(ShaderIds.DisCol, EnemyType.All[(int)corpse.kind].color);
                corpse.body.material.SetColor(ShaderIds.Flash, new Color(1, 1, 1, Mathf.Clamp01(.5f - progress * 3)));
                if (corpse.time > corpse.life)
                {
                    corpse.body.model.SetActive(false);
                    target.localScale = Vector3.one;
                    pool[corpse.kind].Push(corpse.body);
                    corpses.RemoveAt(i);
                }
            }

            // tell the others where everyone is
            if (MultiplayerManager.role == MultiplayerManager.Role.Host && MultiplayerManager.Beat)
            {
                var message = MultiplayerManager.Begin(GameEvent.Snap).Float(MultiplayerManager.Clock);
                int at = message.length;
                int count = 0;
                message.Byte(0);
                foreach (var enemy in All)
                {
                    if (count >= 80)
                        break;
                    int row = (int)(Mathf.Repeat(enemy.yaw, 360) / 360 * 255);
                    int height = Mathf.Clamp(Mathf.CeilToInt(enemy.Hp01 * 255), 0, 255);
                    int f = (enemy.Burning ? 1 : 0) | (enemy.Frozen ? 2 : 0) | (enemy.shieldHp > 0 ? 4 : 0);
                    int sum = (row * 31 + height) * 31 + f;
                    if (sum == enemy.toldSum && (enemy.position - enemy.toldPos).sqrMagnitude < .0004f && Time.unscaledTime < enemy.tellAt)
                        continue;
                    enemy.toldSum = sum;
                    enemy.toldPos = enemy.position;
                    enemy.tellAt = Time.unscaledTime + .8f;
                    message.Short(enemy.id).Vector(enemy.position).Byte(row).Byte(height).Byte(f);
                    count++;
                }

                message.data[at] = (byte)count;
                MultiplayerManager.Others(message, false);
            }
        }

        public static void ReadSnap(MessageBuffer message)
        {
            MultiplayerManager.SyncClock(message.Float());
            float now = Time.unscaledTime;
            if (now - gotAt < .5f)
                gotGap = Mathf.Lerp(gotGap, now - gotAt, .1f);
            gotAt = now;
            int count = message.Byte();
            for (int i = 0; i < count; i++)
            {
                int id = message.Short() & 0xFFFF;
                var point = message.Vector();
                float y = message.Byte() / 255f * 360;
                float height = message.Byte() / 255f;
                int f = message.Byte();
                Enemy enemy = null;
                foreach (var otherEnemy in All)
                {
                    if ((otherEnemy.id & 0xFFFF) == id)
                    {
                        enemy = otherEnemy;
                        break;
                    }
                }

                if (enemy == null)
                    continue;
                enemy.pace = (point - enemy.position).magnitude / (gotGap * 1.25f + .01f);
                enemy.netPos = point;
                enemy.netYaw = y;
                enemy.health = height * enemy.maxHp;
                enemy.hpShown = Mathf.Min(enemy.hpShown, enemy.health + enemy.maxHp * .1f);
                if (enemy.health > enemy.hpShown + enemy.maxHp * .1f)
                    enemy.hpShown = enemy.health;
                enemy.fxBurn = (f & 1) != 0;
                enemy.fxFrozen = (f & 2) != 0;
                enemy.fxShield = (f & 4) != 0;
                enemy.hasNet = true;
            }
        }

        void Tick(float deltaTime)
        {
            var offset = position;
            bool frozen;
            if (MultiplayerManager.IsHost)
            {
                hpShown = health;
                frozen = Time.time < frozenUntil;
                fxFrozen = frozen;
                fxBurn = Time.time < burnUntil;
                fxShield = shieldHp > 0;
                chill = Mathf.Max(0, chill - deltaTime * .12f);
                if (fxBurn)
                {
                    burnTick += deltaTime;
                    if (burnTick > .5f)
                    {
                        burnTick = 0;
                        float a = burnDps * .5f;
                        health -= a;
                        VisualEffects.Number(Center + Vector3.up * .2f, Mathf.Max(1, Mathf.RoundToInt(a)).ToString(),
                            new Color(1, .55f, .2f), .65f);
                        if (health <= 0)
                        {
                            Die(new HitInfo { attackerId = MultiplayerManager.myId, direction = Vector3.up });
                            return;
                        }

                        if (RunInventory.Has(BoonKind.Wildfire) && Time.time > spreadAt)
                        {
                            spreadAt = Time.time + 1;
                            var otherEnemy = Nearest(Center, 2.2f, this);
                            if (otherEnemy != null && !otherEnemy.Burning)
                            {
                                otherEnemy.burnDps = burnDps;
                                otherEnemy.burnUntil = Time.time + 3;
                            }
                        }
                    }
                }

                if (frozen)
                {
                    stateStart += deltaTime;
                }
                else if (state != EnemyState.Dead)
                {
                    retarget -= deltaTime;
                    if (retarget <= 0 || Target == null || Target.down)
                    {
                        retarget = Helpers.RandomBetween(2, 4);
                        targetId = PickTarget();
                    }

                    cool -= deltaTime;
                    Think(deltaTime);
                    if (dead)
                        return;
                }

                Knock(deltaTime);
                if (dead)
                    return;
            }
            else
            {
                float damp = Helpers.Damp(13, deltaTime);
                if (hasNet || true)
                {
                    if ((netPos - position).sqrMagnitude > 6)
                        position = netPos;
                    else if (!OwnsMotion)
                        position = Vector3.MoveTowards(position, netPos, Mathf.Max(pace, .4f) * deltaTime);
                    yaw = Mathf.LerpAngle(yaw, netYaw, damp);
                }

                frozen = fxFrozen;
            }

            velocity = deltaTime > 0 ? Vector3.Lerp(velocity, (position - offset) / deltaTime, .3f) : velocity;
            move = Mathf.Lerp(move, velocity.Flat().magnitude, Helpers.Damp(12, deltaTime));
            if (!frozen)
            {
                if (hitStop > 0)
                    hitStop -= deltaTime;
                else
                    phase += deltaTime * Mathf.Max(.25f, move);
                Shared(deltaTime);
                if (type.idle != null && state == EnemyState.Move && Time.time > idleAt)
                {
                    if (idleAt > 0)
                        SoundPlayer.Play(type.idle, Center, .30f, Helpers.RandomBetween(.8f, 1.1f) / Mathf.Sqrt(scale));
                    idleAt = Time.time + Helpers.RandomBetween(4, 11);
                }
            }

            Visual(deltaTime, frozen);
        }

        protected virtual bool OwnsMotion => false;
        protected Player Target => Player.Get(targetId);

        int PickTarget()
        {
            int b = targetId;
            float bestDistance = 1e9f;
            foreach (var player in Player.All)
            {
                if (player.down)
                    continue;
                float q = (player.head - position).sqrMagnitude * Helpers.RandomBetween(.7f, 1.3f);
                if (q < bestDistance)
                {
                    bestDistance = q;
                    b = player.id;
                }
            }

            return b;
        }

        void Knock(float deltaTime)
        {
            if (knockback.sqrMagnitude < .02f)
            {
                knockback = Vector3.zero;
                return;
            }

            if (state == EnemyState.Flung)
                return;
            var start = knockback * deltaTime;
            float speed = knockback.magnitude;
            if (World.MoveFoe(ref position, start, radius, type.flies, true) && speed > 5 && !Boss)
            {
                knockback *= -.25f;
                health -= speed * 1.6f;
                VisualEffects.HitSparks(Center, -start.normalized, Color.white, .5f);
                SoundPlayer.Play("hit_heavy", position, .7f);
                VisualEffects.Number(Center, "SPLAT " + Mathf.RoundToInt(speed * 1.6f), new Color(1, .7f, .5f), .9f);
                if (health <= 0)
                {
                    Die(new HitInfo { attackerId = MultiplayerManager.myId, direction = knockback.normalized });
                    return;
                }
            }

            knockback *= Mathf.Exp(-deltaTime * 4.2f);
            if (!type.flies && !Boss && kind != EnemyKind.Dummy && World.IsPit(position))
            {
                VisualEffects.Number(Center, World.lava ? "SIZZLE!" : "BYE BYE!", new Color(1, .8f, .3f), 1.3f);
                if (World.lava)
                {
                    VisualEffects.Burst(VisualEffects.T.Glow, position, 20, 3, .3f, .6f, new Color(1, .5f, .1f), default, 3);
                    SoundPlayer.Play("sizzle", position);
                }

                Die(new HitInfo { attackerId = targetId >= 0 && Player.Get(targetId) != null ? targetId : MultiplayerManager.myId,
                    direction = Vector3.down, knock = 1 });
            }
        }

        protected abstract void Think(float deltaTime);
        /// <summary>Runs everywhere: attack checks against your own player.</summary>
        protected virtual void Shared(float deltaTime)
        {
        }

        protected virtual void Anim(float deltaTime)
        {
        }

        void Visual(float deltaTime, bool frozen)
        {
            if (body == null)
                return;
            flash = Mathf.MoveTowards(flash, 0, deltaTime * 9);
            squash = Mathf.MoveTowards(squash, 0, deltaTime * 5);
            float size = scale * (state == EnemyState.Spawn && !Boss ? Mathf.Max(.01f, Helpers.OutBack((StateTime - .35f) / .4f)) : 1);
            if (state == EnemyState.Spawn && StateTime < .35f && !Boss)
                size = .01f;
            float q = Mathf.Sin(squash * 9) * squash * .16f;
            root.localScale = new Vector3(size * (1 + q), size * (1 - q), size * (1 + q));
            root.SetPositionAndRotation(position + VisOff + Tremble, FallBack(deltaTime) * Quaternion.Euler(0, yaw, 0));
            if (!frozen && hitStop <= 0)
                Anim(deltaTime);
            var color = frozen ? new Color(.45f, .8f, 1, .62f) : elite != EliteKind.None
                ? EliteCol(elite).WithAlpha(.16f + .07f * Mathf.Sin(Time.time * 5)) : Color.clear;
            if (state == EnemyState.Stun && !Boss)
                color = new Color(1, 1, .8f, .07f);
            color = Extra(color);
            color = Color.Lerp(color, new Color(1, 1, 1, .9f), flash * flash);
            material.SetColor(ShaderIds.Flash, color);
            if (Time.time > probeAt)
            {
                probeAt = Time.time + .12f;
                Atmosphere.Probe(Center, material);
            }

            if (fxBurn && Helpers.Chance(deltaTime * 26))
                VisualEffects.Emit(VisualEffects.T.Glow, Center + Random.insideUnitSphere * type.radius * scale * 1.2f,
                    Vector3.up * Helpers.RandomBetween(.8f, 1.8f), .22f * scale, .4f, new Color(1, .5f, .12f));
            if (elite != EliteKind.None && Helpers.Chance(deltaTime * 9))
                VisualEffects.Emit(VisualEffects.T.Glow, Center + Random.insideUnitSphere * type.radius * scale * 1.3f, Vector3.up * .5f,
                    .11f, .7f, EliteCol(elite));
            if (state == EnemyState.Stun && Helpers.Chance(deltaTime * (Dizzy ? 22 : 8)))
            {
                var angle = Time.time * 6;
                VisualEffects.Emit(VisualEffects.T.Star, position + Vector3.up * (type.flies ? .4f : type.height * scale + .15f)
                    + Helpers.OnCircle(angle, .28f), Vector3.zero, .16f, .4f, new Color(1, .95f, .4f));
            }

            if (fxShield)
            {
                if (!shieldGo)
                {
                    shieldGo = Helpers.NewObject("shield", GameManager.Instance.transform, MeshShapes.Sphere,
                        new Material(AssetLoader.Make("Barrier")));
                    shieldGo.GetComponent<Renderer>().sharedMaterial.SetColor(ShaderIds.Color, new Color(1, .8f, .3f));
                }

                shieldGo.SetActive(true);
                shieldGo.transform.position = Center;
                shieldGo.transform.localScale = Vector3.one * (Mathf.Max(type.radius, type.height * .5f) * scale * 1.35f);
            }
            else if (shieldGo && shieldGo.activeSelf)
            {
                shieldGo.SetActive(false);
            }

            float groundY = World.GroundY(position + Vector3.up * .3f);
            body.shadow.position = new Vector3(position.x, groundY + .025f, position.z);
            body.shadow.localScale = Vector3.one
                * (radius * 2.7f * Mathf.Clamp01(size / Mathf.Max(.01f, scale)) / (1 + Mathf.Max(0, position.y - groundY) * .35f));
            barT -= deltaTime;
            bool bar = SaveSystem.Data.hitNumbers && barT > 0 && !Boss && kind != EnemyKind.Dummy;
            if (body.healthBar.gameObject.activeSelf != bar)
                body.healthBar.gameObject.SetActive(bar);
            if (bar)
            {
                float width = .5f + radius * .5f;
                body.healthBar.position = position + Vector3.up * (type.flies ? .45f * scale : type.height * scale + .22f);
                body.healthBar.rotation = Quaternion.LookRotation(body.healthBar.position - PlayerMovement.Instance.head);
                body.healthBar.localScale = new Vector3(width, .075f, 1);
                float forward = Mathf.Clamp01(hpShown / maxHp);
                body.barFill.localScale = new Vector3(.96f * forward, .7f, 1);
                body.barFill.localPosition = new Vector3(-.48f * (1 - forward), 0, -.01f);
                body.barMat.SetColor(ShaderIds.Color, elite != EliteKind.None ? EliteCol(elite)
                    : Color.Lerp(new Color(1, .25f, .2f), new Color(.5f, 1, .35f), forward));
            }
        }

        protected virtual Vector3 VisOff => Vector3.zero;

        protected virtual Color Extra(Color color) => color;
    }
}
