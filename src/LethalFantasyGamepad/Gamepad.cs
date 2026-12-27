using System;
using System.Runtime.InteropServices;
using HarmonyLib;
using UnityEngine;

namespace LethalFantasyGamepad
{
    /// Gamepad support (the game has none). Unity's legacy Input has no right-stick axis in this game's
    /// InputManager, so pads are read directly: XInput (Xbox and compatibles) first, else the winmm
    /// joystick API (DualShock 4 over USB, generic pads). Buttons are named Xbox-style.
    public static class Pad
    {
        [Flags] internal enum B
        {
            None = 0, South = 1, East = 2, West = 4, North = 8, LB = 16, RB = 32, Back = 64, Start = 128,
            LS = 256, RS = 512, Up = 1024, Down = 2048, Left = 4096, Right = 8192, LT = 16384, RT = 32768, Touch = 65536
        }

        public static bool Connected;
        public static string Kind = "";
        internal static Vector2 L, R;
        internal static B Now, Prev;
        static int frame = -1, joyId = -1, scanId;
        static float nextScan;

        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr h, out int pid);
        static readonly int myPid = System.Diagnostics.Process.GetCurrentProcess().Id;
        /// The game window is in front, as Windows sees it: Application.isFocused can be wrong both ways (under XR, or
        /// started in the background), and our clicks and keys would then go to another program.
        internal static bool Focused { get { GetWindowThreadProcessId(GetForegroundWindow(), out int pid); return pid == myPid; } }

        internal static bool Held(B b) => (Now & b) != 0;
        /// The bag is the top screen. It is closed with the inventory key; Escape would open the pause menu instead.
        internal static bool InBag
        {
            get
            {
                var ui = GameUI.Instance;
                return ui != null && ui.bagCanvas != null && ui.bagCanvas.enabled && ui.lastCanvasCloseAction == null && !PauseMenu.IsPaused;
            }
        }
        internal static bool Pressed(B b) => (Now & b) != 0 && (Prev & b) == 0;

        internal static void Poll()
        {
            if (frame == Time.frameCount) return;
            frame = Time.frameCount;
            Prev = Now; Now = B.None; L = R = Vector2.zero;
            if (!Plugin.Enabled.Value) { Connected = false; return; }
            bool was = Connected;
            Connected = PollXInput() || PollJoy();
            if (Connected != was)
            {
                Plugin.Log.LogInfo(Connected ? $"Gamepad connected ({Kind})." : "Gamepad disconnected.");
                if (Connected) Rumble.Reconnect();
                try { if (KiriInputManager.Instance != null) KiriInputManager.Instance.RefreshKeyStrings(); } catch { }
            }
            float dz = Plugin.Deadzone.Value;
            L = Dead(L, dz); R = Dead(R, dz);
        }

        static Vector2 Dead(Vector2 v, float dz)
        {
            float m = v.magnitude;
            if (m < dz) return Vector2.zero;
            return v / m * Mathf.Min(1f, (m - dz) / (1f - dz));
        }

        // ---- XInput ----
        [StructLayout(LayoutKind.Sequential)]
        struct XState { public uint packet; public ushort buttons; public byte lt, rt; public short lx, ly, rx, ry; }
        [DllImport("xinput1_4.dll", EntryPoint = "XInputGetState")] static extern int XInputGetState(int i, out XState s);
        static bool xinputMissing;
        static int xSlot = -1;
        static float nextXScan;

        static bool PollXInput()
        {
            if (xinputMissing) return false;
            try
            {
                // Poll the known slot every frame; probe empty slots only once a second (they are slow).
                XState s = default;
                bool ok = xSlot >= 0 && XInputGetState(xSlot, out s) == 0;
                if (!ok)
                {
                    xSlot = -1;
                    if (Time.unscaledTime < nextXScan) return false;
                    nextXScan = Time.unscaledTime + 1f;
                    for (int i = 0; i < 4 && !ok; i++) if (XInputGetState(i, out s) == 0) { xSlot = i; ok = true; }
                }
                if (ok)
                {
                    Kind = "XInput";
                    int b = s.buttons;
                    Map(b, 0x1000, B.South); Map(b, 0x2000, B.East); Map(b, 0x4000, B.West); Map(b, 0x8000, B.North);
                    Map(b, 0x100, B.LB); Map(b, 0x200, B.RB); Map(b, 0x20, B.Back); Map(b, 0x10, B.Start);
                    Map(b, 0x40, B.LS); Map(b, 0x80, B.RS); Map(b, 1, B.Up); Map(b, 2, B.Down); Map(b, 4, B.Left); Map(b, 8, B.Right);
                    if (s.lt > 100) Now |= B.LT;
                    if (s.rt > 100) Now |= B.RT;
                    L = new Vector2(s.lx / 32767f, s.ly / 32767f);
                    R = new Vector2(s.rx / 32767f, s.ry / 32767f);
                    return true;
                }
            }
            catch (DllNotFoundException) { xinputMissing = true; }
            catch (EntryPointNotFoundException) { xinputMissing = true; }
            return false;
        }

        static void Map(int bits, int mask, B b) { if ((bits & mask) != 0) Now |= b; }

        // ---- winmm joystick (DualShock 4 layout) ----
        [StructLayout(LayoutKind.Sequential)]
        struct JoyInfoEx
        {
            public int size, flags, x, y, z, r, u, v, buttons, buttonNumber, pov, reserved1, reserved2;
        }
        [DllImport("winmm.dll")] static extern int joyGetPosEx(int id, ref JoyInfoEx info);
        static int lastRawButtons = -1;

        static bool Read(int id, out JoyInfoEx j)
        {
            j = new JoyInfoEx { size = Marshal.SizeOf(typeof(JoyInfoEx)), flags = 0xFF };
            return joyGetPosEx(id, ref j) == 0;
        }

        static bool PollJoy()
        {
            JoyInfoEx j;
            if (joyId < 0 || !Read(joyId, out j))
            {
                joyId = -1;
                if (Time.unscaledTime < nextScan) return false;
                nextScan = Time.unscaledTime + 0.25f;   // probe one id per tick: unplugged ids can be slow
                int id = scanId; scanId = (scanId + 1) % 16;
                if (!Read(id, out j)) return false;
                joyId = id;
            }
            Kind = "joystick " + joyId;
            int b = j.buttons;
            if (Plugin.LogRaw.Value && b != lastRawButtons)
            {
                lastRawButtons = b;
                Plugin.Log.LogInfo($"Pad raw: buttons 0x{b:X} x{j.x} y{j.y} z{j.z} r{j.r} u{j.u} v{j.v} pov{j.pov}");
            }
            // DualShock 4 (DirectInput): 0 Square 1 Cross 2 Circle 3 Triangle 4 L1 5 R1 6 L2 7 R2 8 Share 9 Options 10 L3 11 R3
            Map(b, 1 << 1, B.South); Map(b, 1 << 2, B.East); Map(b, 1 << 0, B.West); Map(b, 1 << 3, B.North);
            Map(b, 1 << 4, B.LB); Map(b, 1 << 5, B.RB); Map(b, 1 << 6, B.LT); Map(b, 1 << 7, B.RT);
            Map(b, 1 << 8, B.Back); Map(b, 1 << 9, B.Start); Map(b, 1 << 10, B.LS); Map(b, 1 << 11, B.RS); Map(b, 1 << 13, B.Touch);
            int p = j.pov;
            if (p >= 0 && p < 36000)
            {
                if (p > 27000 || p < 9000) Now |= B.Up;
                if (p > 0 && p < 18000) Now |= B.Right;
                if (p > 9000 && p < 27000) Now |= B.Down;
                if (p > 18000) Now |= B.Left;
            }
            L = new Vector2(Ax(j.x), -Ax(j.y));
            R = new Vector2(Ax(j.z), -Ax(j.r));   // DS4: Z = right X, Rz = right Y
            return true;
        }

        static float Ax(int v) => Mathf.Clamp((v - 32767.5f) / 32767.5f, -1f, 1f);

        // ---- OS mouse/keyboard injection for menus ----
        [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);
        [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
        [DllImport("user32.dll")] static extern void mouse_event(int flags, int dx, int dy, int data, IntPtr extra);
        [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, int flags, IntPtr extra);
        struct POINT { public int x, y; }

        internal static void MoveMouse(Vector2 delta)
        {
            if (!GetCursorPos(out var p)) return;
            SetCursorPos(p.x + Mathf.RoundToInt(delta.x), p.y - Mathf.RoundToInt(delta.y));
        }
        internal static void LeftButton(bool down) => mouse_event(down ? 0x2 : 0x4, 0, 0, 0, IntPtr.Zero);
        internal static void RightButton(bool down) => mouse_event(down ? 0x8 : 0x10, 0, 0, 0, IntPtr.Zero);
        internal static void Wheel(int clicks) => mouse_event(0x800, 0, 0, clicks * 120, IntPtr.Zero);
        [DllImport("user32.dll")] static extern uint MapVirtualKey(uint code, uint type);
        internal static void KeyHold(byte vk, bool down) => keybd_event(vk, (byte)MapVirtualKey(vk, 0), down ? 0 : 2, IntPtr.Zero);
        internal static void Key(byte vk) { keybd_event(vk, 0, 0, IntPtr.Zero); keybd_event(vk, 0, 2, IntPtr.Zero); }
    }

    /// Per-frame menu control: left stick / d-pad moves the mouse, A clicks, B / Start = Escape.
    internal static class GamepadMenu
    {
        static bool clickHeld, hooked;
        static Vector2 sub;

        internal static void Hook()
        {
            if (hooked) return;
            hooked = true;
            Application.onBeforeRender += Tick;   // survives scene loads (the game destroys plugin objects)
            Application.quitting += () => { Release(); Rumble.Stop(); };
            UnityEngine.SceneManagement.SceneManager.sceneUnloaded += _ => Release();
        }

        static void Tick()
        {
            Pad.Poll();
            Rumble.Update();
            if (!Pad.Connected || !Pad.Focused) { Release(); return; }
            if (Pad.Pressed(Pad.B.Start)) Pad.Key(0x1B);
            bool menu = Cursor.lockState != CursorLockMode.Locked;
            HandleWithCare.Tick(!menu);
            if (!menu) { Touchpad.Tick(false); if (clickHeld) { Pad.LeftButton(false); clickHeld = false; } return; }

            Vector2 dir = Pad.L;
            if (Pad.Held(Pad.B.Up)) dir.y += 1; if (Pad.Held(Pad.B.Down)) dir.y -= 1;
            if (Pad.Held(Pad.B.Left)) dir.x -= 1; if (Pad.Held(Pad.B.Right)) dir.x += 1;
            dir = Vector2.ClampMagnitude(dir, 1f);
            sub += dir * dir.magnitude * Plugin.CursorSpeed.Value * Screen.height * Time.unscaledDeltaTime;
            var whole = new Vector2(Mathf.Round(sub.x), Mathf.Round(sub.y));
            if (whole != Vector2.zero) { Pad.MoveMouse(whole); sub -= whole; }
            if (Mathf.Abs(Pad.R.y) > 0.5f && Time.frameCount % 6 == 0) Pad.Wheel(Pad.R.y > 0 ? 1 : -1);

            Touchpad.Tick(true);
            bool a = Pad.Held(Pad.B.South) || Pad.Held(Pad.B.Touch);
            if (a != clickHeld) { Pad.LeftButton(a); clickHeld = a; }
            if (Pad.Pressed(Pad.B.East) && !Pad.InBag) Pad.Key(0x1B);   // in the bag B is the inventory key (GamepadKeys)
        }



        internal static void Release() { HandleWithCare.Release(); if (clickHeld) { Pad.LeftButton(false); clickHeld = false; } }
    }

    /// Gameplay: OR the pad into the game's key states (keyboard keeps working).
    [HarmonyPatch(typeof(KiriKeyboardController), nameof(KiriKeyboardController.Update))]
    internal static class GamepadKeys
    {
        static bool sprintLatch;
        static Pad.B blocked;   // held since a menu was open: ignored until released (B closes a menu, it must not crouch too)

        static bool Prefix(KiriKeyboardController __instance, PlayerDriver playerDriver)
        {
            Pad.Poll();
            if (!Pad.Connected) return true;
            bool play = Cursor.lockState == CursorLockMode.Locked;
            blocked = play ? blocked & Pad.Now : Pad.Now;
            if (playerDriver == null) return false;
            bool bag = !play && Pad.InBag;
            if (Pad.Pressed(Pad.B.LS)) sprintLatch = true;
            if (Pad.L.magnitude < 0.3f) sprintLatch = false;
            foreach (var m in __instance.keys.Values)
            {
                bool on = __instance.keybinds[m.key].IsOn(__instance);
                if (play) on |= PadKey(m.key);
                else if (bag && m.key == KiriKey.Inventory) on |= Pad.Held(Pad.B.North) || Pad.Held(Pad.B.East);
                m.SinglePressBehaviour(on);
            }
            // KiriController.Update (base) body:
            if (__instance.disableLeftClick && Input.GetMouseButtonUp(0)) __instance.disableLeftClick = false;
            if (__instance.disableRightClick && Input.GetMouseButtonUp(1)) __instance.disableRightClick = false;
            return false;
        }

        internal static bool Held(Pad.B b) => Pad.Held(b & ~blocked);
        internal static bool HeldSinceMenu(Pad.B b, bool play) => play ? Held(b) : Pad.Held(b);

        static bool PadKey(KiriKey k)
        {
            switch (k)
            {
                case KiriKey.Left: return Pad.L.x < -0.5f;
                case KiriKey.Right: return Pad.L.x > 0.5f;
                case KiriKey.Up: return Pad.L.y > 0.5f;
                case KiriKey.Down: return Pad.L.y < -0.5f;
                case KiriKey.Jump: return Held(Pad.B.South);
                case KiriKey.Crouch: return Held(Pad.B.East);
                case KiriKey.Interact: return Held(Pad.B.West);
                case KiriKey.Inventory: return Held(Pad.B.North);
                case KiriKey.Use: return Held(Pad.B.RT);
                case KiriKey.Throw: return Held(Pad.B.LT);
                case KiriKey.Drop: return Held(Pad.B.Down) || Held(Pad.B.Back);
                case KiriKey.Sprint: return sprintLatch;
                case KiriKey.InventoryShiftLeft: return Pad.Pressed(Pad.B.LB);
                case KiriKey.InventoryShiftRight: return Pad.Pressed(Pad.B.RB);
            }
            return false;
        }
    }

    /// Prompts ("Press E to ...") also name the pad button: "E / Square".
    [HarmonyPatch(typeof(KiriKeyboardController), nameof(KiriKeyboardController.GetKeyString))]
    internal static class GamepadPrompts
    {
        static void Postfix(KiriKey key, ref string __result)
        {
            if (!Pad.Connected) return;
            string n = Name(key, Pad.Kind == "XInput");
            if (n != null) __result = $"{__result} / {n}";
        }

        static string Name(KiriKey k, bool xbox)
        {
            switch (k)
            {
                case KiriKey.Jump: return xbox ? "A" : "Cross";
                case KiriKey.Crouch: return xbox ? "B" : "Circle";
                case KiriKey.Interact: return xbox ? "X" : "Square";
                case KiriKey.Inventory: return xbox ? "Y" : "Triangle";
                case KiriKey.Use: return xbox ? "RT" : "R2";
                case KiriKey.Throw: return xbox ? "LT" : "L2";
                case KiriKey.Drop: return "D-pad down";
                case KiriKey.Sprint: return xbox ? "LS" : "L3";
                case KiriKey.InventoryShiftLeft: return xbox ? "LB" : "L1";
                case KiriKey.InventoryShiftRight: return xbox ? "RB" : "R1";
            }
            return null;
        }
    }

    /// Analog movement from the left stick.
    [HarmonyPatch(typeof(KiriInputManager))]
    internal static class GamepadAxes
    {
        static bool Play => Pad.Connected && Cursor.lockState == CursorLockMode.Locked && Pad.L != Vector2.zero;
        [HarmonyPostfix, HarmonyPatch(nameof(KiriInputManager.GetHorizontalAxis))] static void H(ref float __result) { if (Play) __result = Pad.L.x; }
        [HarmonyPostfix, HarmonyPatch(nameof(KiriInputManager.GetVerticalAxis))] static void V(ref float __result) { if (Play) __result = Pad.L.y; }
    }

    /// Right stick turns, and looks up / down on the flat screen (in VR the head does that). With General.SnapTurn > 0 a flick
    /// turns one step; otherwise smooth at Gamepad.TurnSpeed.
    [HarmonyPatch(typeof(PlayerDriver), "UpdateAim")]
    internal static class GamepadTurn
    {
        static readonly AccessTools.FieldRef<PlayerDriver, Vector3> RealRotation = AccessTools.FieldRefAccess<PlayerDriver, Vector3>("realRotation");
        static bool flicked;

        static void Prefix(PlayerDriver __instance)
        {
            if (!Pad.Connected || __instance != PlayerDriver.LocalPlayer || Time.timeScale <= 0f || Cursor.lockState != CursorLockMode.Locked) return;
            // Same guards as the game's UpdateAim: no turning in the bag, dialogue, memories.
            var ui = GameUI.Instance;
            if (ui != null && (ui.bagCanvas.enabled || ui.lastCanvasCloseAction != null)) return;
            if (MemoryManager.IsActive || (DialoguePromptManager.Instance != null && DialoguePromptManager.Instance.playing)) return;
            float x = Pad.R.x, step = Plugin.SnapTurnDegrees.Value;
            ref var rr = ref RealRotation(__instance);
            if (step > 0f)
            {
                if (!flicked && Mathf.Abs(x) > 0.7f) { rr.y += Mathf.Sign(x) * step; flicked = true; }
                else if (Mathf.Abs(x) < 0.3f) flicked = false;
            }
            else rr.y += x * Plugin.TurnSpeed.Value * Time.deltaTime;
            // Up / down: the game clamps it right after.
            if (!VrMod.Active) rr.x -= Pad.R.y * Plugin.LookSpeed.Value * (Plugin.InvertLook.Value ? -1f : 1f) * Time.deltaTime;
        }
    }
}
