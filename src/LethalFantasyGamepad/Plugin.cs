using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace LethalFantasyGamepad
{
    [BepInPlugin(Guid, "LethalFantasy Gamepad", "0.1.1")]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "com.epicopy.lethalfantasygamepad";

        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> Enabled, InvertLook, LogRaw;
        internal static ConfigEntry<float> TouchpadSpeed, RumbleStrength, Deadzone, TurnSpeed, LookSpeed, CursorSpeed, SnapTurnDegrees;

        void Awake()
        {
            Log = Logger;
            Enabled = Config.Bind("General", "Enabled", true, "Gamepad support (Xbox via XInput, DualShock 4 / generic via the Windows joystick API). Left stick move, right stick turn, A jump, B crouch, X interact, Y inventory, RT use, LT throw, LB/RB inventory, L3 sprint, D-pad down / Back drop, Start pause. Menus: stick moves the cursor, A clicks, B back.");
            RumbleStrength = Config.Bind("General", "Rumble", 1f, new ConfigDescription("Rumble strength for explosions, giant footsteps, hits (0 = off).", new AcceptableValueRange<float>(0f, 2f)));
            Deadzone = Config.Bind("General", "Deadzone", 0.2f, new ConfigDescription("Stick deadzone.", new AcceptableValueRange<float>(0f, 0.9f)));
            TurnSpeed = Config.Bind("General", "TurnSpeed", 120f, new ConfigDescription("Right stick turn speed, degrees per second.", new AcceptableValueRange<float>(30f, 360f)));
            LookSpeed = Config.Bind("General", "LookSpeed", 80f, new ConfigDescription("Right stick up / down look speed on the flat screen, degrees per second (0 = off). Not used in VR: your head does it.", new AcceptableValueRange<float>(0f, 360f)));
            InvertLook = Config.Bind("General", "InvertLook", false, "Right stick up looks down.");
            SnapTurnDegrees = Config.Bind("General", "SnapTurn", 0f, new ConfigDescription("Right stick turns in steps of this many degrees (0 = smooth). Comfort option for VR.", new AcceptableValueRange<float>(0f, 90f)));
            CursorSpeed = Config.Bind("General", "CursorSpeed", 0.8f, new ConfigDescription("Menu cursor speed, screen heights per second.", new AcceptableValueRange<float>(0.2f, 3f)));
            TouchpadSpeed = Config.Bind("General", "TouchpadSpeed", 1.5f, new ConfigDescription("DualShock 4 / DualSense touchpad as menu mouse: cursor speed.", new AcceptableValueRange<float>(0.2f, 5f)));
            LogRaw = Config.Bind("Debug", "LogRaw", false, "Log raw joystick buttons/axes on button changes (to check the button layout).");
            new Harmony(Guid).PatchAll(typeof(Plugin).Assembly);
            GamepadMenu.Hook();
            Log.LogInfo("LethalFantasy Gamepad loaded.");
        }
    }
}
