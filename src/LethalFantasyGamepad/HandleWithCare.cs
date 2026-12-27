using System;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using UnityEngine;

namespace LethalFantasyGamepad
{
    /// Handle With Care (soft link, no reference): in the lobby it reads the real mouse buttons and a few raw
    /// keys, which the pad's game actions never press. While the matching pad button is held, the real button or
    /// key is held too, so its short touches, long strokes, taps and holds all work:
    ///   play:             RT = left mouse, LT = right mouse, R3 = its walk key, D-pad up = L (listen), A = Space
    ///   with free cursor: LT = right mouse, X = its put-down key (A is the left click already, see GamepadMenu)
    /// The game's own actions do not fire twice: they are OR-ed with the pad in GamepadKeys, so the real button
    /// only prolongs a press that is already on. If the player bound that button to something else, it is left alone.
    internal static class HandleWithCare
    {
        const string PluginGuid = "com.epicopy.lfpoke";
        static bool looked, left, right, down;
        static BaseUnityPlugin mod;
        static readonly HeldKey walk = new HeldKey(), listen = new HeldKey(), jump = new HeldKey(), putDown = new HeldKey();

        sealed class HeldKey
        {
            byte vk;   // 0 = up
            internal void Set(bool on, KeyCode key)
            {
                byte want = on ? Vk(key) : (byte)0;
                if (want == vk) return;
                if (vk != 0) Pad.KeyHold(vk, false);
                vk = want;
                if (vk != 0) Pad.KeyHold(vk, true);
            }
        }

        /// Every frame while the pad is connected and the game has the focus; everything else calls Release.
        internal static void Tick(bool play)
        {
            if (!InLobby || !Installed) { Release(); return; }
            var c = KiriInputManager.Instance != null ? KiriInputManager.Instance.controller as KiriKeyboardController : null;   // not in the game's one-handed mouse mode
            if (c == null || PauseMenu.IsPaused || MemoryManager.IsActive || Pad.InBag) { Release(); return; }

            bool l = play && GamepadKeys.Held(Pad.B.RT) && Free(c, new KiriKeyInputMouse(0), KiriKey.Use);
            bool r = GamepadKeys.HeldSinceMenu(Pad.B.LT, play) && Free(c, new KiriKeyInputMouse(1), KiriKey.Throw);
            if (l != left) { left = l; Pad.LeftButton(l); }
            if (r != right) { right = r; Pad.RightButton(r); }
            walk.Set(play && GamepadKeys.Held(Pad.B.RS), Key("Walk", "WalkKey"));
            listen.Set(play && GamepadKeys.Held(Pad.B.Up), KeyCode.L);
            jump.Set(play && GamepadKeys.Held(Pad.B.South) && Free(c, new KiriKeyInputKeyboard(KeyCode.Space), KiriKey.Jump), KeyCode.Space);
            down = !play && (Pad.Pressed(Pad.B.West) || (down && Pad.Held(Pad.B.West)));   // pressed anew: the X that got you up there does not count
            putDown.Set(down, Key("Lobby", "PutDownKey"));
        }

        internal static void Release()
        {
            down = false;
            if (left) { left = false; Pad.LeftButton(false); }
            if (right) { right = false; Pad.RightButton(false); }
            walk.Set(false, 0); listen.Set(false, 0); jump.Set(false, 0); putDown.Set(false, 0);
        }

        static bool InLobby => SetupManager.Instance != null && SetupManager.Instance.isLobby && !SceneLoader.InSceneTransition;

        static bool Installed
        {
            get
            {
                if (!looked)   // first asked in the lobby: every plugin is loaded by then
                {
                    looked = true;
                    if (Chainloader.PluginInfos.TryGetValue(PluginGuid, out var info))
                    {
                        mod = info.Instance;
                        Plugin.Log.LogInfo($"Handle With Care {info.Metadata.Version} found: pad buttons for its touches and keys are on.");
                    }
                }
                return !(mod is null);   // not ==: the game destroys plugin objects, the settings stay readable
            }
        }

        /// The key from that mod's own settings (None if this version of it has no such setting).
        static KeyCode Key(string section, string key)
            => mod.Config.TryGetEntry<KeyCode>(section, key, out var e) ? e.Value : KeyCode.None;

        /// No other game action is bound to this button or key.
        static bool Free(KiriKeyboardController c, KiriKeyInput input, KiriKey own)
        {
            foreach (var kv in c.keybinds.keybinds) if (kv.Key != own && kv.Value != null && kv.Value.IsSame(input)) return false;
            return true;
        }

        /// Windows key code (0 = not supported).
        static byte Vk(KeyCode k)
        {
            if (k >= KeyCode.A && k <= KeyCode.Z) return (byte)(0x41 + (k - KeyCode.A));
            if (k >= KeyCode.Alpha0 && k <= KeyCode.Alpha9) return (byte)(0x30 + (k - KeyCode.Alpha0));
            if (k >= KeyCode.Keypad0 && k <= KeyCode.Keypad9) return (byte)(0x60 + (k - KeyCode.Keypad0));
            if (k >= KeyCode.F1 && k <= KeyCode.F12) return (byte)(0x70 + (k - KeyCode.F1));
            return k == KeyCode.Space ? (byte)0x20 : k == KeyCode.Tab ? (byte)0x09 : k == KeyCode.Return ? (byte)0x0D : (byte)0;
        }
    }

    /// LethalFantasy VirtualReality is showing the game in a headset (soft link).
    internal static class VrMod
    {
        static bool looked;
        static FieldInfo active;
        internal static bool Active
        {
            get
            {
                if (!looked)
                {
                    looked = true;
                    foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
                        if (a.GetName().Name == "LFVR") { active = a.GetType("LethalFantasyVR.Plugin", false)?.GetField("VrActive", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic); break; }
                }
                return active != null && active.GetValue(null) is bool b && b;
            }
        }
    }
}
