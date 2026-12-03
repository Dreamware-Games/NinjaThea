using Steamworks;
using UnityEngine;

namespace NinjaThea.Steamworks.NET
{
    // With Steam Input on, Steam hands the game an emulated Xbox pad whatever is plugged in.
    // Valve's recommended way to find the real controller (for button prompts) is to ask Steam Input.
    public static class SteamControllerType
    {
        private static bool initialized;
        private static readonly InputHandle_t[] handles = new InputHandle_t[Constants.STEAM_INPUT_MAX_COUNT];

        // After the first scene's Awake (SteamManager is up), so the controller list is ready by first use
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InitOnLoad()
        {
            initialized = false;
            TryInit();
        }

        private static bool TryInit()
        {
            if (initialized) return true;
            if (!SteamManager.Initialized) return false;
            // false: SteamManager's SteamAPI.RunCallbacks also runs Steam Input's frame
            initialized = SteamInput.Init(false);
            if (initialized) Application.quitting += () => SteamInput.Shutdown();
            return initialized;
        }

        /// <summary>The real type of the player's controller, or Unknown when Steam can't tell.</summary>
        public static ESteamInputType Get()
        {
            InputHandle_t handle = GetHandle();
            return handle.m_InputHandle == 0
                ? ESteamInputType.k_ESteamInputType_Unknown
                : SteamInput.GetInputTypeForHandle(handle);
        }

        /// <summary>Label ("A", "B", "X", "Y") of the Switch button the emulated Xbox button is mapped to.
        /// Follows the player's Steam button-layout setting. Null when not a Switch controller.</summary>
        public static string GetSwitchLabel(EXboxOrigin xboxOrigin)
        {
            InputHandle_t handle = GetHandle();
            if (handle.m_InputHandle == 0) return null;
            return SteamInput.GetActionOriginFromXboxOrigin(handle, xboxOrigin) switch
            {
                EInputActionOrigin.k_EInputActionOrigin_Switch_A => "A",
                EInputActionOrigin.k_EInputActionOrigin_Switch_B => "B",
                EInputActionOrigin.k_EInputActionOrigin_Switch_X => "X",
                EInputActionOrigin.k_EInputActionOrigin_Switch_Y => "Y",
                _ => null
            };
        }

        // Single player: the controller behind the first emulated pad, else the first connected one
        private static InputHandle_t GetHandle()
        {
            if (!TryInit()) return default;
            InputHandle_t handle = SteamInput.GetControllerForGamepadIndex(0);
            if (handle.m_InputHandle != 0) return handle;
            return SteamInput.GetConnectedControllers(handles) > 0 ? handles[0] : default;
        }
    }
}
