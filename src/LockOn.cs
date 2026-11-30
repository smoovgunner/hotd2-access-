// Lock-on: RB (or Tab on the keyboard) puts the crosshair on the most dangerous zombie and keeps it there.
// Civilians are never targeted. D-pad up (or Q) says how many zombies there are and where.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using HarmonyLib;

namespace HotdAccess
{
    internal static class LockOn
    {
        class Target
        {
            public Component Who; public Vector3 Aim; public Vector3 Screen; public float Distance; public bool Attacking; public bool Boss; public bool Blocked; public bool Thrown; public string Name;
        }

        static Component locked;       // the zombie we're following
        static bool active;            // lock-on switched on by the player
        static float nextScan; static List<Target> targets = new List<Target>(), items = new List<Target>();
        static bool itemMode;          // D-pad down: aiming at a pickup or something to shoot open
        static Vector3 openedAt; static float watchUntil; // a crate we just shot open: look for what falls out
        static string lastItemSummary = "";

        static bool InGameplay(out CR_Crosshair crosshair, out Camera cam)
        {
            crosshair = null; cam = null;
            try { crosshair = CR_Crosshair.GetCrosshair(PlayerType.Player1); } catch { }
            cam = CR_PlayerCamera.MainCamera;
            return crosshair != null && crosshair.isActiveAndEnabled && cam != null && Time.timeScale > 0.01f;
        }

        static bool Pressed(Func<Gamepad, UnityEngine.InputSystem.Controls.ButtonControl> pad, Key key)
        {
            var g = Gamepad.current;
            if (g != null && pad(g).wasPressedThisFrame) return true;
            var k = Keyboard.current;
            return k != null && k[key].wasPressedThisFrame;
        }

        public static void Tick()
        {
            if (!InGameplay(out var crosshair, out var cam)) { locked = null; return; }
            if (Time.unscaledTime >= nextScan) { nextScan = Time.unscaledTime + 0.1f; Scan(cam); }

            if (Pressed(g => g.rightShoulder, Key.Tab)) { itemMode = false; Next(); }
            if (Pressed(g => g.dpad.down, Key.R)) NextItem();
            if (Pressed(g => g.dpad.up, Key.Q)) Report();

            if (!active) return;
            // something thrown at you always comes first
            var thrown = targets.Where(x => x.Thrown).OrderBy(x => x.Distance).FirstOrDefault();
            if (thrown != null && !itemMode) { if (locked != thrown.Who) { locked = thrown.Who; Sounds.Click(); } Aim(crosshair, cam, thrown); return; }
            if (itemMode)
            {
                // a zombie attacking or something thrown at you matters more than an item
                if (targets.Any(x => (x.Attacking || x.Thrown) && !x.Blocked)) { itemMode = false; locked = null; }
                else
                {
                    var it = items.FirstOrDefault(x => x.Who == locked);
                    if (it != null) { Aim(crosshair, cam, it); return; }
                    var gone = locked;
                    locked = null;
                    if (gone is CR_DestroyableBase d && d != null) { openedAt = d.transform.position; watchUntil = Time.unscaledTime + 2.5f; }
                    else if (Time.unscaledTime > watchUntil) itemMode = false; // picked up or gone: back to zombies
                }
            }
            // what dropped out of the crate we shot: lock onto it
            if (itemMode && locked == null && Time.unscaledTime <= watchUntil)
            {
                var drop = items.Where(x => x.Who is CR_Collectible && Vector3.Distance(x.Who.transform.position, openedAt) < 4f).OrderBy(x => x.Distance).FirstOrDefault();
                if (drop != null) { locked = drop.Who; watchUntil = 0; Sounds.Click(); Speech.Say(drop.Name + ".", true); Aim(crosshair, cam, drop); return; }
                return; // keep the crosshair where it is while we wait
            }
            if (itemMode && locked == null) itemMode = false;
            var t = targets.FirstOrDefault(x => x.Who == locked);
            if (t == null)
            {
                // our zombie is down or gone: move to the next most dangerous one, quietly
                locked = null;
                var next = Best(null);
                if (next == null) return;
                locked = next.Who;
                t = next;
                Sounds.Click();
            }
            Aim(crosshair, cam, t);
        }

        /// <summary>RB: lock on, or jump to the next zombie.</summary>
        static void Next()
        {
            var t = Best(active ? locked : null);
            if (t == null)
            {
                Speech.Say(targets.Count == 0 ? "No zombies." : "No clear shot, a civilian is in the way.", true);
                return;
            }
            active = true; locked = t.Who;
            Sounds.Click();
            Speech.Log("locked " + t.Who.name + " " + Side(t.Screen) + " " + t.Distance.ToString("0.0") + "m" + (t.Attacking ? " attacking" : ""));
        }

        /// <summary>D-pad down: lock onto the nearest pickup or thing to shoot open; again for the next.</summary>
        static void NextItem()
        {
            var list = items.Where(x => !x.Blocked).OrderBy(x => x.Distance).ToList();
            if (list.Count == 0) { Speech.Say("No items.", true); return; }
            int i = itemMode ? list.FindIndex(x => x.Who == locked) : -1;
            var t = list[(i + 1) % list.Count];
            itemMode = true; active = true; locked = t.Who;
            Sounds.Click();
            Speech.Say(t.Name + ", " + Side(t.Screen) + (list.Count > 1 ? ". " + list.Count + " items." : "."), true);
        }

        /// <summary>D-pad up: how many zombies, and where.</summary>
        static void Report()
        {
            var live = targets.Where(x => !x.Blocked).ToList();
            var itemNote = items.Count == 0 ? "" : " " + items.Count + (items.Count == 1 ? " item." : " items.");
            if (targets.Count(x => !x.Thrown) == 0) { Speech.Say("No zombies." + itemNote, true); return; }
            var zs = targets.Where(x => !x.Thrown).ToList();
            var groups = zs.GroupBy(x => Side(x.Screen)).Select(gr => gr.Count() + " " + gr.Key).ToArray();
            var near = zs.Count(x => x.Distance < 6f);
            var text = zs.Count + (zs.Count == 1 ? " zombie" : " zombies") + ": " + string.Join(", ", groups) + ".";
            if (near > 0) text += " " + near + " close.";
            if (targets.Any(x => x.Attacking)) text += " Attacking!";
            if (targets.Any(x => x.Boss)) text = "Boss. " + text;
            Speech.Say(text + itemNote, true);
        }

        static string Side(Vector3 s)
        {
            float x = s.x / Screen.width;
            return x < 0.38f ? "left" : x > 0.62f ? "right" : "ahead";
        }

        /// <summary>The most dangerous zombie: attacking first, then the closest. Skips "skip" so RB moves on.</summary>
        static Target Best(Component skip)
        {
            var list = targets.Where(x => !x.Blocked && !x.Thrown).OrderByDescending(x => x.Attacking).ThenBy(x => x.Distance).ToList();
            if (list.Count == 0) return null;
            if (skip == null) return list[0];
            var i = list.FindIndex(x => x.Who == skip);
            return list[(i + 1) % list.Count];
        }

        static void Scan(Camera cam)
        {
            targets.Clear();
            var camPos = cam.transform.position;
            foreach (var e in UnityEngine.Object.FindObjectsOfType<CR_Enemy>())
            {
                if (e == null || !e.isActiveAndEnabled) continue;
                var h = e.Health;
                if (h == null || h.HasDied || h.CurrentHP <= 0) continue;
                Vector3 aim;
                if (e.Body != null && e.Body.TryGetPart(BodyPartType.Torso, out var torso) && torso != null) aim = torso.transform.position;
                else aim = e.transform.position + Vector3.up * 1.3f;
                bool attacking = false;
                try { var st = e.StateMachine?.CurrentState; attacking = st != null && (st == e.StateMachine.PlayerAttack || st == e.StateMachine.ReadyToAttack); } catch { }
                Add(cam, camPos, e, aim, attacking, false);
            }
            foreach (var w in UnityEngine.Object.FindObjectsOfType<CR_EnemyProjectileWeapon>())
            {
                if (w == null || !w.isActiveAndEnabled || !w.WasThrown || w.WasShotDown || w.HasReachedTarget) continue;
                var t = Add(cam, camPos, w, w.transform.position, true, false);
                if (t != null) t.Thrown = true;
            }
            items.Clear();
            foreach (var c in UnityEngine.Object.FindObjectsOfType<CR_Collectible>())
            {
                if (c == null || !c.isActiveAndEnabled) continue;
                string name = "Item";
                try { name = CR_TranslationsDatabase.GetTerm(Traverse.Create(c).Field("collectibleType").GetValue<Collectible>()).GetTermTranslation(); } catch { }
                AddItem(cam, camPos, c, c.transform.position, name);
            }
            foreach (var d in UnityEngine.Object.FindObjectsOfType<CR_DestroyableBase>())
            {
                if (d == null || !d.isActiveAndEnabled || d.WasDestroyed) continue;
                // only the ones hiding something
                if (d.GetComponentInChildren<CR_CollectibleSpawner>(true) == null && d.GetComponentInParent<CR_CollectibleSpawner>() == null) continue;
                var r = d.MainRenderer; AddItem(cam, camPos, d, r != null ? r.bounds.center : d.transform.position, "Something to shoot open");
            }
            foreach (var o in UnityEngine.Object.FindObjectsOfType<CR_ShootableObject>())
            {
                if (o == null || !o.isActiveAndEnabled || o.WasShot || o is CR_DestroyableBase) continue;
                if (!(o is CR_ChainController) && !(o is CR_InteractiveCollectible)) continue;
                AddItem(cam, camPos, o, o.transform.position, o is CR_ChainController ? "Chain or lock to shoot" : "Something to shoot");
            }
            var summary = items.Count(x => x.Who is CR_Collectible) + " pickups, " + items.Count(x => x.Who is CR_DestroyableBase) + " crates, " + items.Count(x => x.Who is CR_ShootableObject && !(x.Who is CR_DestroyableBase)) + " other";
            if (summary != lastItemSummary) { lastItemSummary = summary; Speech.Log("items on screen: " + summary + (items.Count > 0 ? " (" + string.Join(", ", items.Select(x => x.Name + "/" + x.Who.name).ToArray()) + ")" : "")); }
            foreach (var b in UnityEngine.Object.FindObjectsOfType<CR_Boss>())
            {
                if (b == null || !b.isActiveAndEnabled) continue;
                Vector3 aim = b.transform.position + Vector3.up * 1.5f;
                try { var fp = b.GetFocusPoint(); if (fp != null) aim = fp.transform.position; } catch { }
                Add(cam, camPos, b, aim, false, true);
            }
        }

        static void AddItem(Camera cam, Vector3 camPos, Component who, Vector3 aim, string name)
        {
            var t = Make(cam, camPos, who, aim);
            if (t == null) return;
            t.Name = string.IsNullOrEmpty(name) ? "Item" : name;
            items.Add(t);
        }

        static Target Add(Camera cam, Vector3 camPos, Component who, Vector3 aim, bool attacking, bool boss)
        {
            var t = Make(cam, camPos, who, aim);
            if (t == null) return null;
            t.Attacking = attacking; t.Boss = boss;
            targets.Add(t);
            return t;
        }

        static Target Make(Camera cam, Vector3 camPos, Component who, Vector3 aim)
        {
            var s = cam.WorldToScreenPoint(aim);
            if (s.z <= 0.3f || s.x < 0 || s.x > Screen.width || s.y < 0 || s.y > Screen.height) return null; // not on screen
            var t = new Target { Who = who, Aim = aim, Screen = s, Distance = Vector3.Distance(camPos, aim) };
            // never fire through a civilian: what does a shot down this line hit first?
            var dir = aim - camPos;
            foreach (var hit in Physics.RaycastAll(camPos, dir.normalized, dir.magnitude, ~0, QueryTriggerInteraction.Ignore).OrderBy(x => x.distance))
            {
                if (hit.collider == null) continue;
                if (hit.collider.GetComponentInParent<CR_Civilian>() != null) { t.Blocked = true; break; }
                if (hit.collider.transform.IsChildOf(who.transform)) break;
            }
            return t;
        }

        static void Aim(CR_Crosshair crosshair, Camera cam, Target t)
        {
            var rt = crosshair.transform as RectTransform;
            var parent = rt != null ? rt.parent as RectTransform : null;
            var canvas = crosshair.GetComponentInParent<Canvas>();
            if (rt == null || parent == null || canvas == null) return;
            var p = t.Aim;
            if (t.Who is CR_Enemy e && e.Body != null && e.Body.TryGetPart(BodyPartType.Torso, out var torso) && torso != null) p = torso.transform.position;
            else if (t.Thrown || t.Who is CR_Collectible) p = t.Who.transform.position;
            var s = cam.WorldToScreenPoint(p); // fresh, so it follows a moving target
            var uiCam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, s, uiCam, out var local))
                rt.localPosition = new Vector3(local.x, local.y, rt.localPosition.z);
        }

        public static void Reset() { active = false; locked = null; }
    }

    // A soft click so you know the lock moved, without any talking. Played by Windows, apart from the game's audio.
    internal static class Sounds
    {
        [System.Runtime.InteropServices.DllImport("winmm.dll")] static extern bool PlaySound(byte[] data, IntPtr mod, uint flags);
        const uint SND_ASYNC = 0x1, SND_MEMORY = 0x4, SND_NODEFAULT = 0x2;
        static byte[] wav;
        public static void Click()
        {
            try
            {
                if (wav == null) wav = Tone(1800, 40, 0.3f);
                PlaySound(wav, IntPtr.Zero, SND_ASYNC | SND_MEMORY | SND_NODEFAULT);
            }
            catch { }
        }
        static byte[] Tone(float freq, int ms, float vol)
        {
            int rate = 22050, n = rate * ms / 1000;
            var ms_ = new System.IO.MemoryStream(); var w = new System.IO.BinaryWriter(ms_);
            w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + n * 2); w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
            w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(n * 2);
            for (int i = 0; i < n; i++) w.Write((short)(Math.Sin(i * 2 * Math.PI * freq / rate) * (1f - (float)i / n) * vol * 32767));
            return ms_.ToArray();
        }
    }
}
