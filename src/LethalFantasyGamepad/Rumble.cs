using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using HarmonyLib;
using Microsoft.Win32.SafeHandles;
using UnityEngine;

namespace LethalFantasyGamepad
{
    /// Gamepad rumble for the game's shakes and hits (explosions, giant footsteps, stomps, damage,
    /// knockbacks). Xbox: XInputSetState. DualShock 4 over USB: HID output report 0x05 (written
    /// directly, winmm has no rumble).
    internal static class Rumble
    {
        struct Pulse { public float low, high, end, dur; }
        static readonly List<Pulse> pulses = new List<Pulse>();
        static float sentLow = -1, sentHigh = -1, nextResend;

        /// strength 0..1; low = big heavy motor, high = small buzzy motor.
        internal static void Add(float strength, float seconds, float highRatio = 0.6f, float lowRatio = 1f)
        {
            if (!Plugin.Enabled.Value) return;
            if (strength < 0.08f) return;   // very faint (distant) shakes: nothing
            strength = 0.45f + 0.55f * Mathf.Clamp01(strength * 1.6f);   // punchy: strong floor, saturates early
            strength = Mathf.Clamp01(strength * Plugin.RumbleStrength.Value);
            if (strength < 0.02f || seconds <= 0f) return;
            pulses.Add(new Pulse { low = strength * lowRatio, high = strength * highRatio, dur = seconds, end = Time.unscaledTime + seconds });
        }

        internal static void Update()
        {
            float now = Time.unscaledTime, low = 0, high = 0;
            float kick = Mathf.Clamp01(Plugin.RumbleStrength.Value);   // the spin-up kick follows the strength setting too
            for (int i = pulses.Count - 1; i >= 0; i--)
            {
                var p = pulses[i];
                if (now >= p.end) { pulses.RemoveAt(i); continue; }
                // ERM motors spin up and down slowly: kick at full power for the first 40 ms so the hit is
                // felt at once, hold, fade only over the last 30% (then the low cut below ends it cleanly).
                float age = p.dur - (p.end - now);
                float rest = (p.end - now) / p.dur;
                float k = rest > 0.3f ? 1f : rest / 0.3f;
                float pl = p.low * k, ph = p.high * k;
                if (age < 0.04f) { pl = Mathf.Max(pl, p.low > 0.05f ? kick : 0f); ph = Mathf.Max(ph, p.high > 0.05f ? kick : 0f); }
                low = Mathf.Max(low, pl); high = Mathf.Max(high, ph);
            }
            if (low < 0.22f) low = 0; if (high < 0.22f) high = 0;   // motors only rattle at low power: cut the tail
            if (!Pad.Connected || Time.timeScale <= 0f) low = high = 0;   // pulses are short: they end on their own when unfocused
            // Send on change; resend periodically (the DS4 stops rumbling on its own after a while).
            if (Mathf.Abs(low - sentLow) < 0.02f && Mathf.Abs(high - sentHigh) < 0.02f && (now < nextResend || (low == 0 && high == 0))) return;
            sentLow = low; sentHigh = high; nextResend = now + 0.5f;
            if (Pad.Kind == "XInput") XSet(low, high); else Ds4.Set(low, high);
        }

        /// A pad was plugged in: drop the old HID handle and send once, which opens the new device (and its touchpad).
        internal static void Reconnect() { sentLow = sentHigh = -1; Ds4.Close(); }

        internal static void Stop() { pulses.Clear(); sentLow = sentHigh = -1; XSet(0, 0); Ds4.Set(0, 0); }

        [StructLayout(LayoutKind.Sequential)] struct XVib { public ushort l, r; }
        [DllImport("xinput1_4.dll", EntryPoint = "XInputSetState")] static extern int XInputSetState(int i, ref XVib v);
        static void XSet(float low, float high)
        {
            try { var v = new XVib { l = (ushort)(low * 65535), r = (ushort)(high * 65535) }; for (int i = 0; i < 4; i++) XInputSetState(i, ref v); }
            catch { }
        }
    }

    /// Minimal DualShock 4 USB HID writer (Sony VID 054C, DS4 v1 05C4 / v2 09CC).
    internal static class Ds4
    {
        static SafeFileHandle h;
        static bool ds5;   // DualSense / DualSense Edge (untested): USB output report 0x02
        static float nextTry;
        static bool logged;

        internal static void Close() { h?.Dispose(); h = null; nextTry = 0f; }

        internal static void Set(float low, float high)
        {
            if (h == null || h.IsInvalid)
            {
                if (Time.unscaledTime < nextTry) return;
                nextTry = Time.unscaledTime + 3f;
                h = Open();
                if (h == null) return;
            }
            byte[] r;
            if (ds5)
            {
                r = new byte[48];
                r[0] = 0x02; r[1] = 0x03;        // flags0: compatible vibration + haptics select (rumble emulation)
                r[3] = (byte)(high * 255); r[4] = (byte)(low * 255);
            }
            else
            {
            r = new byte[32];
            r[0] = 0x05; r[1] = 0x01;            // report id, flags: rumble only (keep the light bar as is)
            r[4] = (byte)(high * 255); r[5] = (byte)(low * 255);
            }
            if (!WriteFile(h, r, r.Length, out _, IntPtr.Zero)) { h.Dispose(); h = null; }
        }

        static SafeFileHandle Open()
        {
            try
            {
                HidD_GetHidGuid(out Guid g);
                IntPtr set = SetupDiGetClassDevs(ref g, IntPtr.Zero, IntPtr.Zero, 0x12);   // PRESENT | DEVICEINTERFACE
                if (set == IntPtr.Zero || set == new IntPtr(-1)) return null;
                try
                {
                    var ifd = new SP_DEVICE_INTERFACE_DATA { cbSize = Marshal.SizeOf(typeof(SP_DEVICE_INTERFACE_DATA)) };
                    for (int i = 0; SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref g, i, ref ifd); i++)
                    {
                        SetupDiGetDeviceInterfaceDetail(set, ref ifd, IntPtr.Zero, 0, out int need, IntPtr.Zero);
                        if (need < 8) continue;
                        IntPtr buf = Marshal.AllocHGlobal(need);
                        try
                        {
                            Marshal.WriteInt32(buf, IntPtr.Size == 8 ? 8 : 6);
                            if (!SetupDiGetDeviceInterfaceDetail(set, ref ifd, buf, need, out _, IntPtr.Zero)) continue;
                            string path = Marshal.PtrToStringAuto(buf + 4);
                            if (path == null) continue;
                            string p = path.ToLowerInvariant();
                            if (!p.Contains("vid_054c")) continue;
                            bool isDs4 = p.Contains("pid_05c4") || p.Contains("pid_09cc"), isDs5 = p.Contains("pid_0ce6") || p.Contains("pid_0df2");
                            if (!isDs4 && !isDs5) continue;
                            var f = CreateFile(path, 0x40000000 /*GENERIC_WRITE*/, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
                            if (f.IsInvalid) { f.Dispose(); continue; }
                            ds5 = isDs5;
                            Touchpad.Start(path, isDs5);
                            if (!logged) { logged = true; Plugin.Log.LogInfo((ds5 ? "DualSense" : "DualShock 4") + " rumble: HID device opened."); }
                            return f;
                        }
                        finally { Marshal.FreeHGlobal(buf); }
                    }
                }
                finally { SetupDiDestroyDeviceInfoList(set); }
            }
            catch (Exception e) { if (!logged) { logged = true; Plugin.Log.LogWarning("DualShock 4 rumble: " + e.Message); } }
            return null;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct SP_DEVICE_INTERFACE_DATA { public int cbSize; public Guid g; public int flags; public IntPtr reserved; }
        [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid g);
        [DllImport("setupapi.dll", CharSet = CharSet.Auto)] static extern IntPtr SetupDiGetClassDevs(ref Guid g, IntPtr e, IntPtr w, int flags);
        [DllImport("setupapi.dll")] static extern bool SetupDiEnumDeviceInterfaces(IntPtr set, IntPtr d, ref Guid g, int i, ref SP_DEVICE_INTERFACE_DATA ifd);
        [DllImport("setupapi.dll", CharSet = CharSet.Auto)] static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr set, ref SP_DEVICE_INTERFACE_DATA ifd, IntPtr detail, int size, out int need, IntPtr info);
        [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        internal static extern SafeFileHandle CreateFile(string name, uint access, int share, IntPtr sec, int disp, int flags, IntPtr tmpl);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool WriteFile(SafeFileHandle h, byte[] buf, int n, out int written, IntPtr ov);
    }

    // ---- game events ----

    /// Every camera shake the game asks for (giant footsteps, attacks). Runs even when the shake itself is skipped in VR.
    [HarmonyPatch(typeof(CameraShake), nameof(CameraShake.Shake))]
    [HarmonyPriority(Priority.First)]
    internal static class RumbleOnShake
    {
        static void Prefix(float duration, float amount)
        {
            if (Plugin.LogRaw.Value) Plugin.Log.LogInfo($"Shake {duration:F2}s amount {amount:F3}");
            Rumble.Add(amount, Mathf.Clamp(duration * 0.6f, 0.08f, 0.7f), 0.35f);   // heavy: mostly the big low motor
        }
    }

    [HarmonyPatch]
    internal static class RumbleOnEvents
    {
        static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (var m in new[] {
                AccessTools.Method(typeof(PlayerDriver), "DamagePlayer"),
                AccessTools.Method(typeof(PlayerDriver), "SendFlyingStun"),
                AccessTools.Method(typeof(PlayerDriver), "StunKnockup"),
                AccessTools.Method(typeof(PlayerDriver), "Knockup") })
                if (m != null) yield return m;
        }

        static void Prefix(MethodBase __originalMethod)
        {
            switch (__originalMethod.Name)
            {
                case "DamagePlayer": Rumble.Add(0.8f, 0.18f, 1f, 0.5f); break;   // sharp hit: mostly the small high motor
                default: Rumble.Add(0.9f, 0.28f, 0.8f); break;   // stuns / knockbacks
            }
        }
    }
}

namespace LethalFantasyGamepad
{
    /// Giant footsteps. The game only shakes the camera when the player is close (none in the lobby),
    /// so this follows the SimHub-Haptics approach: intensity from the giant's height and the game's
    /// shockwave range, so big giants are felt from further away.
    /// Other mods may mute a step or hold its shake back (RealityCheck stops the call and repeats it when the
    /// ground wave arrives). HarmonyX runs this prefix every time, so it goes last and skips stopped calls.
    [HarmonyPatch(typeof(Armature), "PlayFootstepScreenShake")]
    internal static class RumbleOnFootstep
    {
        [HarmonyPrefix]
        [HarmonyPriority(Priority.Last)]
        static void Prefix(Armature __instance, float volumeModifier, float playerDistance, float scale, bool __runOriginal)
        {
            if (!__runOriginal) return;
            try
            {
                if (__instance == null || __instance.giantess == null || __instance.giantess.footStats == null || Armature.shakeFalloffCurve == null) return;
                var setup = SetupManager.Instance;
                if (setup == null || setup.shockwaveRangeCalculation == null) return;
                float range = setup.shockwaveRangeCalculation.GetValue(scale);
                if (float.IsNaN(range) || range <= 0f) return;
                float power = Mathf.Clamp(__instance.giantess.footStats.screenShake_Power, 0.5f, 3f);
                float radius = Mathf.Clamp(__instance.giantess.footStats.screenShake_Radius, 0.5f, 3f);
                float camFactor = Mathf.InverseLerp(8f * radius * scale, 36f * radius * scale, playerDistance);
                float camShake = 0.25f * Armature.shakeFalloffCurve.Evaluate(camFactor) * volumeModifier * power;
                float height = scale * 30f;
                float heightK = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(30f, 1440f, height));
                float near = Mathf.Lerp(0.15f, 0.2f, Mathf.Clamp01(camShake / 0.9f));
                float dist = Armature.shakeFalloffCurve.Evaluate(Mathf.Clamp01(playerDistance / Mathf.Max(range, height)));
                float intensity = Mathf.Lerp(near, 1f, heightK) * dist;
                if (camShake > 0f) intensity = Mathf.Max(0.15f, intensity);
                float dur = Mathf.Lerp(Mathf.Clamp(0.475f + scale * 0.025f, 0.5f, 1.25f), 0.25f, camFactor);
                if (Plugin.LogRaw.Value) Plugin.Log.LogInfo($"Footstep: intensity {intensity:F2}, {dur:F2}s, distance {playerDistance:F0}, scale {scale:F1}");
                Rumble.Add(intensity, dur * 0.6f, 0.35f);
            }
            catch { }
        }
    }
}
