using System;
using System.Threading;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SilksongHealthBar
{
    /// <summary>
    /// The step from "the game's assembly exists" to "we are running on Unity's
    /// main thread with the engine awake".
    ///
    /// <see cref="Loader"/> calls <see cref="Arm"/> from an assembly-load
    /// callback. Managed code is alive at that point, but there is no promise
    /// the caller is on the main thread, and creating a GameObject anywhere
    /// else is not allowed. So arming only subscribes to events; the real work
    /// happens in the first callback, which Unity always raises on the main
    /// thread.
    ///
    /// Three events are used because this is the one link in the chain with no
    /// second chance. Scene loads and active-scene changes both happen
    /// constantly in this game, and log messages happen constantly in any Unity
    /// game. Whichever arrives first does the work and cancels the others.
    /// </summary>
    internal static class UnityBootstrap
    {
        private static int started;

        internal static void Arm()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.activeSceneChanged += OnActiveSceneChanged;
            Application.logMessageReceived += OnLogMessage;
            Log.Info("armed on sceneLoaded, activeSceneChanged and logMessageReceived");
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Go("sceneLoaded");

        private static void OnActiveSceneChanged(Scene from, Scene to) => Go("activeSceneChanged");

        private static void OnLogMessage(string condition, string stackTrace, LogType type) =>
            Go("logMessageReceived");

        private static void Go(string trigger)
        {
            if (Interlocked.Exchange(ref started, 1) != 0)
            {
                return;
            }

            try
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
                SceneManager.activeSceneChanged -= OnActiveSceneChanged;
                Application.logMessageReceived -= OnLogMessage;

                var host = new GameObject("SilksongHealthBar");
                UnityEngine.Object.DontDestroyOnLoad(host);
                host.AddComponent<HealthBarManager>();

                Log.Info("manager created via " + trigger + "; Unity " + Application.unityVersion);
            }
            catch (Exception error)
            {
                Log.Error("bootstrap failed via " + trigger, error);
            }
        }
    }
}
