using System;
using UnityEngine;
using UnityEngine.EventSystems;
using WyrmspanAccess.Diagnostics;
using WyrmspanAccess.Localization;
using WyrmspanAccess.Speech;
using WyrmspanAccess.UI;

namespace WyrmspanAccess;

/// <summary>Unity component that runs the mod once per frame.</summary>
public class ModBehaviour : MonoBehaviour
{
    public ModBehaviour(IntPtr ptr) : base(ptr) { }

    private void Update() => ModRunner.Tick();
}

internal static class ModRunner
{
    private static int _errorCount;
    private static float _nextHeartbeat;
    private static string _scene;
    private static float _dumpAt = -1f;

    /// <summary>True once the game's UI is up (an EventSystem exists); the load announcement and the update check wait for it.</summary>
    public static bool UiReady { get; private set; }

    public static void Tick()
    {
        try
        {
            if (Time.realtimeSinceStartup >= _nextHeartbeat)
            {
                // Development aid while the mod learns the game's screens; every 30 seconds.
                _nextHeartbeat = Time.realtimeSinceStartup + 30f;
                Plugin.Logger.LogInfo($"[Run] frame {Time.frameCount}, language '{I2.Loc.LocalizationManager.CurrentLanguageCode}', " +
                    $"scene '{UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}', EventSystem {(EventSystem.current != null ? "yes" : "no")}");
            }

            // Development aid: logs every visible text a few seconds after a scene change.
            string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (scene != _scene)
            {
                _scene = scene;
                _dumpAt = Time.realtimeSinceStartup + 4f;
                Plugin.Logger.LogInfo($"[Scene] {scene}");
            }

            if (_dumpAt > 0f && Time.realtimeSinceStartup >= _dumpAt)
            {
                _dumpAt = -1f;
                UiDump.DumpAllVisible();
            }

            Loc.UpdateLanguage();
            if (!UiReady && EventSystem.current != null)
            {
                UiReady = true;
                Plugin.Logger.LogInfo($"[Input] EventSystem module: {EventSystem.current.currentInputModule?.GetIl2CppType().FullName ?? "none"}");
                ScreenReader.SayTransient(Loc.Get("mod.loaded"));
                var module = EventSystem.current.currentInputModule?.TryCast<Rewired.Integration.UnityUI.RewiredStandaloneInputModule>();
                if (module != null)
                    Plugin.Logger.LogInfo($"[Input] module axes '{module.m_HorizontalAxis}'/'{module.m_VerticalAxis}' submit '{module.m_SubmitButton}' cancel '{module.m_CancelButton}' " +
                        $"onePerPress {module.moveOneElementPerAxisPress} allPlayers {module.useAllRewiredGamePlayers} players {string.Join(",", module.rewiredPlayerIds ?? new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<int>(0))}");
            }

            Updates.UpdateChecker.Tick();
            ProblemReportKey.Tick();
            MessageHistory.Tick();
            UiDump.Tick();
            InputDiagnostics.Tick();
            Input.VirtualGamepad.EnsureCreated();
            // Popups handle their keys first and keep them from the gamepad.
            PopupAnnouncer.Tick();
            Game.Zones.Tick();
            Game.HotKeys.Tick();
            Game.ActionKeys.Tick();
            Game.EndScoring.Tick();
            Game.SetupKeys.Tick();
            Input.AreaNavigator.Tick();
            Input.KeyboardBridge.Tick();
            Input.SpatialNavigator.Tick();
            Game.GameWatcher.Tick();
            Game.SupplyWatcher.Tick();
            Game.CaveWatcher.Tick();
            Game.InfoPopups.Tick();
            DecisionAnnouncer.Tick();
            FocusAnnouncer.Tick();
        }
        catch (Exception e)
        {
            if (_errorCount++ < 20)
                Plugin.Logger.LogError($"Tick failed: {e}");
        }
    }
}
