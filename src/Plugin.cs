// HOTD2 Access: NVDA speech for THE HOUSE OF THE DEAD 2 Remake (demo).
// Made by Claude (Anthropic) with smoovgunner.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using BepInEx;
using HarmonyLib;
using MegaPixel.Menus;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HotdAccess
{
    [BepInPlugin("smoovgunner.hotd2access", "HOTD2 Access", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Version = "1.0.5";
        internal static Plugin I;

        void Awake()
        {
            I = this;
            Speech.Init(Path.GetDirectoryName(Info.Location), Path.Combine(Paths.BepInExRootPath, "HotdAccess-history.log"));
            var h = new Harmony("smoovgunner.hotd2access");
            foreach (var t in new[] { typeof(PopupPatch), typeof(TrunkItemPatch), typeof(TrunkAddPatch), typeof(TrunkRemovePatch), typeof(TrunkGroupAddPatch), typeof(ItemPopupPatch), typeof(TabPatch), typeof(DeathPatch) })
                try { h.PatchAll(t); } catch (Exception e) { Logger.LogError(e); Speech.Log("patch failed " + t.Name + ": " + e.Message); }
            try { MP_Menu.OnMenuOpened += Menus.OnMenuOpened; } catch (Exception e) { Logger.LogError(e); }
            Speech.Say("House of the Dead 2 Access loaded.");
            Runner.Ensure();
        }
        // BepInEx's own object can be removed by the game; our runner keeps itself alive.
        void Update() { Runner.Ensure(); }
    }

    internal class Runner : MonoBehaviour
    {
        static Runner instance;
        float beat;
        public static void Ensure()
        {
            if (instance != null) return;
            var go = new GameObject("HotdAccessRunner");
            go.hideFlags = HideFlags.HideAndDontSave;
            DontDestroyOnLoad(go);
            instance = go.AddComponent<Runner>();
            Speech.Log("runner started");
        }
        void Update()
        {
            try { Menus.Tick(); } catch (Exception e) { Speech.Log("menu error: " + e); }
            try { Popups.Tick(); } catch (Exception e) { Speech.Log("popup error: " + e); }
            try { ControllerPopup.Tick(); } catch (Exception e) { Speech.Log("controller popup error: " + e.Message); }
        }
        void LateUpdate()
        {
            try { LockOn.Tick(); } catch (Exception e) { Speech.Log("lock-on error: " + e.Message); }
            if (Time.unscaledTime > beat)
            {
                beat = Time.unscaledTime + 10f;
                var es = EventSystem.current;
                Speech.Log("tick: eventsystem " + (es != null ? es.name : "none") + ", selected " + (es != null && es.currentSelectedGameObject != null ? es.currentSelectedGameObject.name : "none") + ", eventsystems " + FindObjectsOfType<EventSystem>().Length);
            }
        }
        void OnDestroy() { Speech.Log("runner destroyed"); instance = null; }
    }

    // ---------- speech ----------
    internal static class Speech
    {
        [DllImport("nvdaControllerClient.dll", CharSet = CharSet.Unicode)] static extern int nvdaController_speakText(string text);
        [DllImport("nvdaControllerClient.dll")] static extern int nvdaController_cancelSpeech();
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr LoadLibrary(string path);
        static string logPath; static bool ok;
        static string last = ""; static float lastAt;

        public static void Init(string dir, string log)
        {
            logPath = log;
            try { LoadLibrary(Path.Combine(dir, "nvdaControllerClient.dll")); ok = true; } catch { ok = false; }
            try { File.WriteAllText(logPath, "HOTD2 Access " + Plugin.Version + " started " + DateTime.Now + "\r\n"); } catch { }
        }
        public static void Log(string s) { try { File.AppendAllText(logPath, DateTime.Now.ToString("MM-dd HH:mm:ss ") + s + "\r\n"); } catch { } }

        /// <summary>Speak text. interrupt: stop what NVDA is saying first (for moving through menus).</summary>
        public static void Say(string text, bool interrupt = false)
        {
            text = Clean(text);
            if (string.IsNullOrEmpty(text)) return;
            if (text == last && Time.realtimeSinceStartup - lastAt < 0.4f) return;
            last = text; lastAt = Time.realtimeSinceStartup;
            Log((interrupt ? "! " : "") + text);
            if (!ok) return;
            try { if (interrupt) nvdaController_cancelSpeech(); nvdaController_speakText(text); } catch { }
        }

        static readonly Regex Tags = new Regex("<[^>]+>");
        public static string Clean(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = Tags.Replace(s, " ");
            s = s.Replace(" ", " ").Replace("\n", ". ").Replace("\r", " ");
            s = Regex.Replace(s, @"\s+", " ").Trim();
            s = Regex.Replace(s, @"(\. )+", ". ");
            return s.Trim(' ', '.') == "" ? "" : s;
        }
    }

    // ---------- reading text on screen ----------
    internal static class Ui
    {
        public static bool Visible(Component c)
        {
            if (c == null || !c.gameObject.activeInHierarchy) return false;
            var g = c.GetComponentInParent<CanvasGroup>();
            return g == null || g.alpha > 0.05f;
        }

        /// <summary>All visible text under an object, in order, without repeats.</summary>
        public static List<string> Texts(GameObject go)
        {
            var list = new List<string>();
            if (go == null) return list;
            foreach (var t in go.GetComponentsInChildren<TMP_Text>(false))
            {
                if (!Visible(t)) continue;
                var s = Speech.Clean(t.text);
                if (s.Length == 0 || list.Contains(s)) continue;
                list.Add(s);
            }
            foreach (var t in go.GetComponentsInChildren<Text>(false))
            {
                if (!Visible(t)) continue;
                var s = Speech.Clean(t.text);
                if (s.Length == 0 || list.Contains(s)) continue;
                list.Add(s);
            }
            return list;
        }

        /// <summary>How a control reads: its label, then its value or state.</summary>
        public static string Describe(GameObject go)
        {
            if (go == null) return "";
            var parts = Texts(go);
            // a slider or switch often keeps its label beside it, not inside it
            if (parts.Count == 0 && go.transform.parent != null) parts = Texts(go.transform.parent.gameObject);
            var sb = new StringBuilder(string.Join(", ", parts.ToArray()));
            var slider = go.GetComponent<Slider>();
            if (slider != null)
            {
                float range = slider.maxValue - slider.minValue;
                string v = range > 0 && (range == 1f || range == 100f) && !slider.wholeNumbers
                    ? Mathf.RoundToInt((slider.value - slider.minValue) / range * 100) + " percent"
                    : (slider.wholeNumbers ? ((int)slider.value).ToString() : slider.value.ToString("0.##"));
                if (!sb.ToString().Contains(v)) sb.Append(sb.Length > 0 ? ", " : "").Append(v);
                sb.Append(", slider");
            }
            var toggle = go.GetComponent<Toggle>();
            if (toggle != null) sb.Append(toggle.isOn ? ", on" : ", off");
            if (go.GetComponent<TMP_Dropdown>() != null || go.GetComponent<Dropdown>() != null) sb.Append(", list");
            var sel = go.GetComponent<Selectable>();
            if (sel != null && !sel.interactable) sb.Append(", unavailable");
            return sb.ToString();
        }

        /// <summary>A menu's heading, if it has one.</summary>
        public static string Title(GameObject menu)
        {
            foreach (var t in menu.GetComponentsInChildren<TMP_Text>(false))
            {
                if (!Visible(t)) continue;
                var n = t.gameObject.name.ToLowerInvariant();
                if (n.Contains("title") || n.Contains("header") || n.Contains("heading"))
                {
                    var s = Speech.Clean(t.text);
                    if (s.Length > 0) return s;
                }
            }
            return "";
        }
    }

    // ---------- menus: speak what's selected, and values as they change ----------
    internal static class Menus
    {
        static GameObject selected; static string selectedText = "";
        static MP_Menu lastMenu; static string pendingTitle = "";
        static float nextPoll;

        public static void OnMenuOpened(MP_Menu m)
        {
            if (m == null) return;
            pendingTitle = Ui.Title(m.gameObject);
            Speech.Log("menu opened: " + m.GetType().Name + " / " + m.gameObject.name + (pendingTitle != "" ? " title " + pendingTitle : ""));
        }

        public static void Tick()
        {
            var es = EventSystem.current;
            var go = es != null ? es.currentSelectedGameObject : null;
            if (go != selected)
            {
                selected = go;
                if (go == null) { selectedText = ""; return; }
                var menu = go.GetComponentInParent<MP_Menu>();
                string prefix = "";
                if (menu != null && menu != lastMenu)
                {
                    lastMenu = menu;
                    var title = pendingTitle != "" ? pendingTitle : Ui.Title(menu.gameObject);
                    if (title != "") prefix = title + ". ";
                }
                pendingTitle = "";
                selectedText = Ui.Describe(go);
                if (selectedText == "" && go.name.StartsWith("button_")) selectedText = Speech.Clean(go.name.Substring(7)).Replace("  x", ", you have ");
                if (selectedText == "")
                {
                    // a popup whose selected spot has no words of its own: read the popup
                    for (var t = go.transform.parent; t != null; t = t.parent)
                        if (t.name.IndexOf("popup", StringComparison.OrdinalIgnoreCase) >= 0) { selectedText = string.Join(". ", Ui.Texts(t.gameObject).ToArray()); break; }
                }
                Speech.Log("selected " + Path(go));
                Speech.Say(prefix + selectedText, true);
                nextPoll = Time.unscaledTime + 0.2f;
                return;
            }
            // the same control, but its value changed (left and right on a setting)
            if (go != null && Time.unscaledTime >= nextPoll)
            {
                nextPoll = Time.unscaledTime + 0.15f;
                var now = Ui.Describe(go);
                if (now != selectedText && now != "")
                {
                    var before = selectedText.Split(new[] { ", " }, StringSplitOptions.None);
                    var changed = now.Split(new[] { ", " }, StringSplitOptions.None).Where(p => !before.Contains(p)).ToArray();
                    selectedText = now;
                    Speech.Say(changed.Length > 0 ? string.Join(", ", changed) : now, true);
                }
            }
        }

        static string Path(GameObject go)
        {
            var names = new List<string>();
            for (var t = go.transform; t != null && names.Count < 5; t = t.parent) names.Add(t.name);
            names.Reverse();
            return string.Join("/", names.ToArray()) + " [" + string.Join(",", go.GetComponents<Component>().Select(c => c == null ? "?" : c.GetType().Name).ToArray()) + "]";
        }
    }

    // ---------- popups (questions and messages) ----------
    [HarmonyPatch(typeof(MP_TextPopup), nameof(MP_TextPopup.DisplayPopupData))]
    internal static class PopupPatch
    {
        static void Postfix(MP_TextPopup __instance) { Popups.Queue(__instance); }
    }

    // ---------- the trunk: bonus items to take into the game ----------
    internal static class Trunk
    {
        static bool helped;
        public static void SayItem(CR_TrunkHandler h)
        {
            var label = Traverse.Create(h).Field("itemLabelText").GetValue<TMP_Text>();
            var text = label != null ? Speech.Clean(label.text).Replace(" x ", ", you have ") : "";
            if (!helped)
            {
                helped = true;
                text = "Trunk. Pick up to 2 bonus items to take into the game. Bumpers browse, A adds the item, B takes the last one back, X when you're done. " + text;
            }
            Speech.Say(text, true);
        }
        public static string Picked(CR_TrunkHandler h)
        {
            var inv = Traverse.Create(h).Field("playerOneInventory").GetValue<CR_PlayerTrunkInventory>();
            if (inv == null) return "";
            var names = inv.PickedItems.Where(c => c != Collectible.None).Select(c => CR_TranslationsDatabase.GetTerm(c).GetTermTranslation()).ToArray();
            return names.Length == 0 ? "No items picked." : "Your items: " + string.Join(", ", names) + ".";
        }
    }
    [HarmonyPatch(typeof(CR_TrunkHandler), "setCurrentItem")]
    internal static class TrunkItemPatch { static void Postfix(CR_TrunkHandler __instance) { Trunk.SayItem(__instance); } }
    [HarmonyPatch(typeof(CR_TrunkHandler), "addItemToPlayer", new[] { typeof(CR_PlayerTrunkInventory) })]
    internal static class TrunkAddPatch
    {
        static void Prefix(CR_TrunkHandler __instance, out string __state) { __state = Trunk.Picked(__instance); }
        static void Postfix(CR_TrunkHandler __instance, string __state) { var now = Trunk.Picked(__instance); Speech.Say(now == __state ? "Can't add that one. " + now : "Added. " + now, true); }
    }
    [HarmonyPatch(typeof(CR_TrunkHandler), "addItemFromGroup")]
    internal static class TrunkGroupAddPatch
    {
        static void Prefix(CR_TrunkHandler __instance, out string __state) { __state = Trunk.Picked(__instance); }
        static void Postfix(CR_TrunkHandler __instance, string __state) { var now = Trunk.Picked(__instance); Speech.Say(now == __state ? "Can't add that one. " + now : "Added. " + now, true); }
    }
    [HarmonyPatch(typeof(CR_TrunkHandler), "removeItemFromPlayer")]
    internal static class TrunkRemovePatch
    {
        static void Prefix(CR_TrunkHandler __instance, out string __state) { __state = Trunk.Picked(__instance); }
        static void Postfix(CR_TrunkHandler __instance, string __state) { var now = Trunk.Picked(__instance); if (now != __state) Speech.Say("Removed. " + now, true); }
    }

    // a pickup's name when you grab it ("First aid kit")
    [HarmonyPatch(typeof(CR_ItemPopup), nameof(CR_ItemPopup.ShowPopup))]
    internal static class ItemPopupPatch
    {
        static void Postfix(Collectible _pickedUpCollectible)
        {
            try { Speech.Say("Got " + CR_TranslationsDatabase.GetTerm(_pickedUpCollectible).GetTermTranslation() + ".", false); } catch { }
        }
    }

    // "Controller disconnected" and similar: say it, so you know why buttons stopped working
    [HarmonyPatch(typeof(MP_ControllerDisconnectedPopup), "setActive")]
    internal static class ControllerPopupPatch
    {
        static void Postfix(MP_ControllerDisconnectedPopup __instance) { Popups.QueueOther(__instance.gameObject, "Controller not found. Turn on or reconnect your controller, then press A."); }
    }

    // The game stops when player 1's controller is missing. Say so, and let Enter hand player 1 the keyboard.
    internal static class ControllerPopup
    {
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vKey);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
        static bool enterWasDown;
        // The game stops reading the keyboard while this screen is up, so ask Windows directly.
        static bool EnterPressed()
        {
            bool down = (GetAsyncKeyState(0x0D) & 0x8000) != 0;
            bool pressed = down && !enterWasDown;
            enterWasDown = down;
            if (!pressed) return false;
            GetWindowThreadProcessId(GetForegroundWindow(), out var pid);
            return pid == (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
        }
        static bool wasShowing; static float next;
        public static void Tick()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            bool showing = false;
            if (Time.unscaledTime >= next || wasShowing)
            {
                next = Time.unscaledTime + 0.5f;
                var p = UnityEngine.Object.FindObjectOfType<MP_ControllerDisconnectedPopup>();
                showing = p != null && p.gameObject.activeInHierarchy;
            }
            else return;
            if (showing && !wasShowing)
            {
                Speech.Say("Controller not found. Turn your controller back on and press A.", true);
                Speech.Log("controller popup shown");
            }
            wasShowing = showing;
        }
    }

    // Options tabs (LB and RB): say which tab you're on
    [HarmonyPatch(typeof(CR_SettingsMenuTabButton), nameof(CR_SettingsMenuTabButton.SetAsCurrentlySelected))]
    internal static class TabPatch
    {
        static void Postfix(CR_SettingsMenuTabButton __instance)
        {
            var t = string.Join(", ", Ui.Texts(__instance.gameObject).ToArray());
            if (t.Length == 0) t = Speech.Clean(__instance.gameObject.name.Replace("btn_", "").Replace("_", " "));
            Speech.Say(t + " tab", true);
        }
    }

    // Continue screen when you go down: credits left and which button continues
    [HarmonyPatch(typeof(CR_PlayerDeathScreen), nameof(CR_PlayerDeathScreen.RedrawElement))]
    internal static class DeathPatch
    {
        static bool wasUp; static string lastSaid = "";
        static void Postfix(CR_PlayerDeathScreen __instance)
        {
            bool up = __instance.gameObject.activeSelf;
            if (!up) { wasUp = false; lastSaid = ""; return; }
            var tr = Traverse.Create(__instance);
            bool canContinue = tr.Field("playerCanContinue").GetValue<bool>();
            bool canBuy = tr.Field("playerCanBuyTokens").GetValue<bool>();
            var credits = tr.Field("currentContinuesText").GetValue<TMP_Text>();
            var c = credits != null ? Speech.Clean(credits.text) : "";
            string core = (c.Length > 0 ? "Credits: " + c + ". " : "")
                + (canContinue ? "Press Y or Triangle to continue." : canBuy ? "Press X or Square to get a credit, then Y or Triangle to continue." : "No credits left.");
            if (core == lastSaid) { wasUp = true; return; }
            Speech.Say((wasUp ? "" : "You're down. ") + core, true);
            lastSaid = core; wasUp = true;
        }
    }

    internal static class Popups
    {
        static MP_TextPopup pending; static float at;
        static GameObject other; static string otherFallback; static float otherAt;
        public static void Queue(MP_TextPopup p) { pending = p; at = Time.unscaledTime + 0.15f; }
        public static void QueueOther(GameObject go, string fallback) { other = go; otherFallback = fallback; otherAt = Time.unscaledTime + 0.3f; }
        public static void Tick()
        {
            if (other != null && Time.unscaledTime >= otherAt)
            {
                var go = other; other = null;
                if (go.activeInHierarchy)
                {
                    var t = string.Join(". ", Ui.Texts(go).ToArray());
                    Speech.Say(t.Length > 0 ? t : otherFallback, true);
                }
            }
            if (pending == null || Time.unscaledTime < at) return;
            var p = pending; pending = null;
            var parts = new List<string>();
            foreach (var t in new[] { p.SingleTextField, p.TopTextField, p.BottomTextField, p.BottomTextFieldPart1, p.BottomTextFieldPart2 })
            {
                if (t == null || !t.gameObject.activeInHierarchy) continue;
                var s = Speech.Clean(t.text);
                if (s.Length > 0 && !parts.Contains(s)) parts.Add(s);
            }
            if (parts.Count == 0) parts = Ui.Texts(p.gameObject);
            Speech.Say(string.Join(". ", parts.ToArray()), true);
        }
    }
}
