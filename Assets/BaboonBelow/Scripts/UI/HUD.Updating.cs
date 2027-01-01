using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>Moves the health bar, the rings and the map.</summary>
    public static partial class HUD
    {
        public static void Tick(float deltaTime)
        {
            var movement = PlayerMovement.Instance;
            var localPlayer = Player.LocalPlayer;
            if (localPlayer == null || !root)
                return;
            var front = movement.camT.rotation * Vector3.forward;
            float yawOf = Helpers.YawOf(front.Flat().sqrMagnitude > .03f ? front : movement.Flat);
            float clamp = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(front.y, -1, 1)) * Mathf.Rad2Deg, -40, 40);
            if (ControllerInput.mode != ControllerInput.Mode.XR)
            {
                yaw = yawOf;
                pitch = clamp;
            }
            else
            {
                float turn = Mathf.DeltaAngle(yaw, yawOf);
                float dp = Mathf.DeltaAngle(pitch, clamp);
                yaw += Mathf.Sign(turn) * Mathf.Max(0, Mathf.Abs(turn) - 5) * Helpers.Damp(7, deltaTime) + turn * Helpers.Damp(1.1f,
                    deltaTime);
                pitch += Mathf.Sign(dp) * Mathf.Max(0, Mathf.Abs(dp) - 6) * Helpers.Damp(7, deltaTime) + dp * Helpers.Damp(1.1f, deltaTime);
            }

            view = Quaternion.Euler(pitch, yaw, 0);
            if (ControllerInput.mode != ControllerInput.Mode.XR)
                view = movement.camT.rotation;
            // slow effects wear off
            if (slowUntil > 0 && Time.time > slowUntil)
            {
                slowUntil = -1;
                movement.speedMul = 1;
            }

            bool run = DungeonRun.phase == RunPhase.Dungeon || DungeonRun.phase == RunPhase.End || DungeonRun.sparring;
            bool show = run && !GameMenus.PanelOpen && blackA < .9f;
            bottomPanel.gameObject.SetActive(show);
            if (show)
            {
                if (SaveSystem.Data.hud || ControllerInput.mode != ControllerInput.Mode.XR)
                {
                    PlaceInView(bottomPanel, new Vector3(0, -.47f, 1.06f));
                    bottomPanel.localScale = Vector3.one;
                }
                else
                {
                    var trackedHand = movement.hands[SaveSystem.Data.leftHanded ? 1 : 0];
                    var point = trackedHand.position - trackedHand.Forward * .05f + trackedHand.rotation * Vector3.up * .08f;
                    bottomPanel.SetPositionAndRotation(point, Quaternion.LookRotation(point - movement.camT.position));
                    bottomPanel.localScale = Vector3.one * .42f;
                }

                float progress = localPlayer.health / Mathf.Max(1, localPlayer.maxHp);
                hpShow = Mathf.Lerp(hpShow, progress, Helpers.Damp(14, deltaTime));
                hpGhost = hpGhost > hpShow ? Mathf.MoveTowards(hpGhost, hpShow, deltaTime * .35f) : hpShow;
                Fill(healthFill, .34f, hpShow, .025f);
                Fill(healthGhost, .34f, hpGhost, .025f);
                healthMaterial.SetColor(ShaderIds.Color,
                    progress < .3f ? Color.Lerp(new Color(1, .2f, .15f), new Color(1, .6f, .5f), Mathf.PingPong(Time.time * 3, 1))
                    : progress < .6f ? new Color(1, .70f, .25f) : new Color(.45f, .88f, .38f));
                SetNumber(healthText, ref shownHealth, Mathf.CeilToInt(localPlayer.health) * 10000 + Mathf.RoundToInt(localPlayer.maxHp),
                    value => value / 10000 + " / " + value % 10000);
                if (RunInventory.bananas != banWas)
                {
                    if (RunInventory.bananas > banWas)
                        banPop = 1;
                    banWas = RunInventory.bananas;
                    banT.text = banWas.ToString();
                }

                banPop = Mathf.MoveTowards(banPop, 0, deltaTime * 5);
                banT.transform.localScale = Vector3.one * (1 + .35f * banPop);
                SetNumber(golT, ref golN, SaveSystem.Data.golden, value => value.ToString());
            }

            // boss bar
            var enemy = run ? Enemy.FindBoss() : null;
            bool tb = enemy != null && enemy.state != EnemyState.Spawn && !GameMenus.PanelOpen;
            topPanel.gameObject.SetActive(tb);
            if (tb)
            {
                PlaceInView(topPanel, new Vector3(0, .46f, 1.5f));
                float progress = enemy.Hp01;
                bossGhost = bossGhost > progress ? Mathf.MoveTowards(bossGhost, progress, deltaTime * .18f) : progress;
                Fill(bossF, .90f, progress, 0);
                Fill(bossG, .90f, bossGhost, 0);
                if (bossT.text != enemy.type.name)
                    bossT.text = enemy.type.name;
            }

            // map
            bool mp = run && DungeonRun.phase == RunPhase.Dungeon && !DungeonRun.InFight && show && SaveSystem.Data.hud && World.ready
                && World.currentRoom != null;
            mapG.gameObject.SetActive(mp);
            if (mp)
            {
                PlaceInView(mapG, new Vector3(.50f, -.40f, 1.05f));
                int key = World.currentRoom.id + 1;
                foreach (var room in World.rooms)
                    key = key * 7 + (room.seen ? 1 : 0) + (int)room.state * 2;
                if (key != mapKey)
                {
                    mapKey = key;
                    if (mapA)
                        Helpers.Kill(mapA.gameObject);
                    mapA = new GameObject("m").transform;
                    mapA.SetParent(mapG, false);
                    MapInto(mapA, .036f, 2, true);
                }
            }

            // combo
            int c = FightingMoves.Instance.combo;
            bool cb = c >= 4 && show;
            combo.gameObject.SetActive(cb);
            if (cb)
            {
                PlaceInView(combo, new Vector3(.52f, .06f, 1.15f));
                SetNumber(comboT, ref comboN, c, value => value + "<size=55%> HITS");
                combo.localScale = Vector3.one * (1 + .3f * Mathf.Clamp01(1 - (Time.time - FightingMoves.Instance.comboAt) * 6));
                comboT.color = c >= 30 ? new Color(1, .45f, .3f) : c >= 15 ? new Color(1, .7f, .25f) : new Color(1, .92f, .5f);
            }

            bool wt = !string.IsNullOrEmpty(wait);
            waitT.gameObject.SetActive(wt);
            if (wt)
            {
                PlaceInView(waitT.transform, new Vector3(0, -.16f, 1.2f));
                if (waitT.text != wait)
                    waitT.text = wait;
            }

            // playing with keyboard and mouse: how to start, the keys and a small dot to aim with
            if (askT)
            {
                float hv = Mathf.Tan(movement.camera.fieldOfView * .5f * Mathf.Deg2Rad) * 1.2f;
                PlaceInView(modeT.transform, new Vector3(0, hv - .055f, 1.2f));
                bool ok = !GameMenus.PanelOpen && blackA < .5f && DungeonRun.phase != RunPhase.Loading;
                bool ask = ok && !ControllerInput.locked;
                bool keys = ok && (ask || DungeonRun.phase == RunPhase.Camp || Time.unscaledTime < keysTill);
                if (DungeonRun.phase == RunPhase.Camp || ask)
                    keysTill = Time.unscaledTime + 25;
                askT.gameObject.SetActive(ask);
                if (ask)
                {
                    PlaceInView(askT.transform, new Vector3(0, .10f, 1.2f));
                    askT.transform.localScale = Vector3.one * (1 + .04f * Mathf.Sin(Time.unscaledTime * 4));
                }

                keysT.gameObject.SetActive(keys);
                if (keys)
                {
                    float hh = Mathf.Tan(movement.camera.fieldOfView * .5f * Mathf.Deg2Rad) * 1.2f;
                    PlaceInView(keysT.transform, new Vector3(-hh * movement.camera.aspect + .10f, -hh + .27f, 1.2f));
                }

                crosshair.gameObject.SetActive(ok && ControllerInput.locked);
                if (ok && ControllerInput.locked)
                    PlaceInView(crosshair, new Vector3(0, 0, 1.1f));
            }

            // charge bars above the hands
            for (int i = 0; i < 2; i++)
            {
                var weaponHand = FightingMoves.Instance.weaponHands[i];
                var weaponType = weaponHand.Active.Type;
                float progress = weaponHand.Drawn ? weaponHand.charge : weaponHand.Weapon.kind == WeaponKind.Fist ? weaponHand.charge : 0;
                bool on = show && !ControllerInput.away && !localPlayer.down && !weaponHand.thrown
                    && (weaponHand.Drawn || weaponHand.Weapon.kind == WeaponKind.Fist && (progress > .98f || warn[i] > 0)
                    && DungeonRun.InFight);
                chargeBars[i].gameObject.SetActive(on);
                warn[i] = Mathf.MoveTowards(warn[i], 0, deltaTime * 3);
                if (!on)
                    continue;
                var point = weaponHand.hand.position + Vector3.up * .085f - (weaponHand.hand.position - movement.camT.position).normalized
                    * .02f;
                chargeBars[i].SetPositionAndRotation(point, Quaternion.LookRotation(point - movement.camT.position));
                Fill(chgF[i], .088f, progress, 0);
                float need = weaponType.Caster ? weaponType.cost : 1;
                chgM[i].SetColor(ShaderIds.Color, warn[i] > 0 ? new Color(1, .2f, .15f) : progress >= need - .001f
                    ? Color.Lerp(new Color(1, .85f, .3f), Color.white, .5f + .5f * Mathf.Sin(Time.time * 9)) : new Color(.55f, .65f, .8f));
            }

            // screen tints
            vigA = Mathf.MoveTowards(vigA, 0, deltaTime * 1.6f);
            pulseA = Mathf.MoveTowards(pulseA, 0, deltaTime * 1.8f);
            float lowHp = run && !localPlayer.down && localPlayer.health < localPlayer.maxHp * .3f ? .30f + .14f * Mathf.Sin(Time.time * 6)
                : localPlayer.down ? .65f : 0;
            float va = Mathf.Max(vigA, Mathf.Max(lowHp, pulseA));
            bool von = va > .01f;
            if (vignette.gameObject.activeSelf != von)
                vignette.gameObject.SetActive(von);
            if (von)
                vigM.SetColor(ShaderIds.Color,
                    (pulseA > vigA && pulseA > lowHp ? pulseC : new Color(.80f, .04f, .03f)).WithAlpha(va * .8f));
            float want = 0;
            if (ControllerInput.mode == ControllerInput.Mode.XR && SaveSystem.Data.vignette > 0)
                want = Mathf.Clamp01((movement.velocity.magnitude - 1.6f) / 5) * SaveSystem.Data.vignette;
            tunA = Mathf.MoveTowards(tunA, want, deltaTime * 3);
            bool ton = tunA > .02f;
            if (tunnel.gameObject.activeSelf != ton)
                tunnel.gameObject.SetActive(ton);
            if (ton)
                tunM.SetColor(ShaderIds.Color, new Color(0, 0, 0, tunA));
            dirA = Mathf.MoveTowards(dirA, 0, deltaTime * 1.3f);
            bool don = dirA > .02f;
            dirM.gameObject.SetActive(don);
            if (don)
            {
                var local = Quaternion.Inverse(movement.camT.rotation) * (hurtFrom - movement.camT.position);
                float angle = Mathf.Atan2(local.x, local.z);
                var other = new Vector3(Mathf.Sin(angle) * .42f, Mathf.Cos(angle) * .30f - .05f, .9f);
                dirM.SetPositionAndRotation(movement.camT.position + movement.camT.rotation * other,
                    movement.camT.rotation * Quaternion.Euler(0, 0, -angle * Mathf.Rad2Deg));
                MaterialOf(dirM).SetColor(ShaderIds.Color, new Color(1, .12f, .08f, dirA));
            }

            blackA = Mathf.MoveTowards(blackA, blackTo, deltaTime * (blackTo > blackA ? 4 : 2.4f));
            bool bon = blackA > .004f;
            if (black.gameObject.activeSelf != bon)
                black.gameObject.SetActive(bon);
            if (bon)
                blackM.SetColor(ShaderIds.Color, new Color(.01f, .008f, .012f, Mathf.Clamp01(blackA)));
        }

        static void SetNumber(TextMeshPro label, ref int old, int value, Func<int, string> s)
        {
            if (old == value && label.text.Length > 0)
                return;
            old = value;
            label.text = s(value);
        }

        // ---------- map
        /// <summary>Draws the rooms you know about. The map is two small meshes: squares and icons.</summary>
        public static void MapInto(Transform parent, float s, int range, bool follow)
        {
            var va = new List<Vector3>();
            var colors = new List<Color>();
            var ia = new List<int>();
            var vb = new List<Vector3>();
            var cb = new List<Color>();
            var ub = new List<Vector2>();
            var ib = new List<int>();
            void Sq(float x, float y, float width, float height, Color color)
            {
                int count = va.Count;
                va.Add(new Vector3(x - width, y - height));
                va.Add(new Vector3(x + width, y - height));
                va.Add(new Vector3(x + width, y + height));
                va.Add(new Vector3(x - width, y + height));
                for (int i = 0; i < 4; i++)
                    colors.Add(color);
                ia.AddRange(new[] { count, count + 2, count + 1, count, count + 3, count + 2 });
            }

            void Ic(float x, float y, float width, int i, Color color)
            {
                int count = vb.Count;
                vb.Add(new Vector3(x - width, y - width, -.001f));
                vb.Add(new Vector3(x + width, y - width, -.001f));
                vb.Add(new Vector3(x + width, y + width, -.001f));
                vb.Add(new Vector3(x - width, y + width, -.001f));
                float u = i % 4 * .25f;
                float v = 1 - (i / 4 + 1) * .25f;
                ub.Add(new Vector2(u, v));
                ub.Add(new Vector2(u + .25f, v));
                ub.Add(new Vector2(u + .25f, v + .25f));
                ub.Add(new Vector2(u, v + .25f));
                for (int q = 0; q < 4; q++)
                    cb.Add(color);
                ib.AddRange(new[] { count, count + 2, count + 1, count, count + 3, count + 2 });
            }

            var room = World.currentRoom;
            Vector2 mid = room.cell;
            if (!follow)
            {
                Vector2 lo = Vector2.one * 99;
                Vector2 hi = -lo;
                foreach (var otherRoom in World.rooms)
                {
                    if (Known(otherRoom))
                    {
                        lo = Vector2.Min(lo, otherRoom.cell);
                        hi = Vector2.Max(hi, otherRoom.cell);
                    }
                }

                mid = (lo + hi) * .5f;
            }

            foreach (var corridor in World.links)
            {
                if (!Known(corridor.roomA) || !Known(corridor.roomB) || corridor.secret && !corridor.opened || !corridor.roomA.seen
                    && !corridor.roomB.seen)
                    continue;
                var a = (Vector2)corridor.roomA.cell - mid;
                var b = (Vector2)corridor.roomB.cell - mid;
                if (follow && (Mathf.Max(Mathf.Abs(a.x), Mathf.Abs(a.y)) > range || Mathf.Max(Mathf.Abs(b.x), Mathf.Abs(b.y)) > range))
                    continue;
                var m = (a + b) * .5f * s;
                Sq(m.x, m.y, corridor.direction % 2 == 1 ? s * .2f : s * .07f, corridor.direction % 2 == 1 ? s * .07f : s * .2f,
                    new Color(.75f, .70f, .62f, .8f));
            }

            foreach (var otherRoom in World.rooms)
            {
                if (!Known(otherRoom))
                    continue;
                var p = (Vector2)otherRoom.cell - mid;
                if (follow && Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) > range)
                    continue;
                bool here = otherRoom == room;
                Sq(p.x * s, p.y * s, s * .40f, s * .40f, here ? new Color(1, .95f, .75f, .95f) : new Color(.10f, .08f, .09f, .85f));
                Sq(p.x * s, p.y * s, s * .34f, s * .34f, otherRoom.state == RoomState.Done || otherRoom.seen && !otherRoom.Fight
                    ? new Color(.33f, .40f, .34f, .92f) : otherRoom.seen ? new Color(.62f, .25f, .2f, .92f)
                    : new Color(.24f, .20f, .24f, .85f));
                bool empty = otherRoom.type == RoomType.Start || otherRoom.state == RoomState.Done && otherRoom.Fight
                    && otherRoom.type != RoomType.Boss;
                if (!empty)
                    Ic(p.x * s, p.y * s, s * .30f, World.Emblem(otherRoom),
                        World.TypeCol(otherRoom.type).WithAlpha(otherRoom.seen ? .75f : 1));
            }

            var mesh = new Mesh { name = "map" };
            mesh.SetVertices(va);
            mesh.SetColors(colors);
            mesh.SetUVs(0, new Vector2[va.Count]);
            mesh.SetTriangles(ia, 0);
            mesh.RecalculateBounds();
            var created = Helpers.NewObject("map squares", parent, mesh, AssetLoader.EffectMaterial("", false, 8));
            created.GetComponent<Renderer>().sortingOrder = 100;
            if (vb.Count == 0)
                return;
            var mi = new Mesh { name = "map icons" };
            mi.SetVertices(vb);
            mi.SetColors(cb);
            mi.SetUVs(0, ub);
            mi.SetTriangles(ib, 0);
            mi.RecalculateBounds();
            created = Helpers.NewObject("map icons", parent, mi, AssetLoader.EffectMaterial("icons", false, 8));
            created.GetComponent<Renderer>().sortingOrder = 101;
        }

        static bool Known(Room room)
        {
            if (room.seen)
                return true;
            if (room.type == RoomType.Secret)
                return false;
            foreach (var corridor in room.links)
            {
                if (corridor.Other(room).seen)
                    return true;
            }

            return false;
        }
    }
}
