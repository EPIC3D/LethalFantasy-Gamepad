using System;
using System.Runtime.InteropServices;
using System.Threading;
using HarmonyLib;
using Microsoft.Win32.SafeHandles;
using UnityEngine;

namespace LethalFantasyGamepad
{
    /// DualShock 4 / DualSense touchpad as a mouse in menus (USB). winmm does not report the touchpad,
    /// so the controller's HID input reports are read on a background thread.
    internal static class Touchpad
    {
        static Thread thread;
        static volatile bool touching;
        static int x, y;          // raw touch position (written by the reader thread)
        static int lastX, lastY; static bool wasTouching;
        static volatile bool started;

        internal static void Start(string path, bool ds5)
        {
            if (started) return;
            started = true;
            thread = new Thread(() => Read(path, ds5)) { IsBackground = true, Name = "LFGamepad touchpad" };
            thread.Start();
        }

        static void Read(string path, bool ds5)
        {
            try
            {
                using (var h = Ds4.CreateFile(path, 0x80000000 /*GENERIC_READ*/, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
                {
                    if (h.IsInvalid) { Plugin.Log.LogWarning("Touchpad: cannot open the controller for reading."); return; }
                    Plugin.Log.LogInfo("Touchpad: reading.");
                    var buf = new byte[ds5 ? 64 : 64];
                    int off = ds5 ? 33 : 35;   // first touch point (report id 0x01, USB)
                    while (true)
                    {
                        if (!ReadFile(h, buf, buf.Length, out int n, IntPtr.Zero)) { Plugin.Log.LogInfo("Touchpad: controller unplugged."); return; }
                        if (n < off + 4) { Thread.Sleep(100); continue; }
                        if (buf[0] != 0x01) continue;
                        bool t = (buf[off] & 0x80) == 0;
                        if (t)
                        {
                            Interlocked.Exchange(ref x, buf[off + 1] | ((buf[off + 2] & 0x0F) << 8));
                            Interlocked.Exchange(ref y, (buf[off + 2] >> 4) | (buf[off + 3] << 4));
                        }
                        touching = t;
                    }
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("Touchpad: " + e.Message); }
            finally { touching = false; started = false; }   // Start works again after a replug
        }

        /// Called each frame in menus: finger movement moves the OS cursor.
        internal static void Tick(bool menu)
        {
            bool t = touching;
            int cx = Volatile.Read(ref x), cy = Volatile.Read(ref y);
            if (t && wasTouching && menu)
            {
                float k = Plugin.TouchpadSpeed.Value * Screen.height / 1000f;   // pad is ~1920 wide
                Pad.MoveMouse(new Vector2((cx - lastX) * k, -(cy - lastY) * k));
            }
            wasTouching = t; lastX = cx; lastY = cy;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool ReadFile(SafeFileHandle h, byte[] buf, int n, out int read, IntPtr ov);
    }
}
