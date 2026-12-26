using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Doorstop
{
    /// <summary>
    /// The name Unity Doorstop looks for. It resolves exactly
    /// <c>Doorstop.Entrypoint.Start()</c> in the assembly named by
    /// DOORSTOP_TARGET_ASSEMBLY, so neither the namespace nor the method
    /// signature may change.
    /// </summary>
    public static class Entrypoint
    {
        public static void Start()
        {
            try
            {
                SilksongHealthBar.Loader.Start();
            }
            catch (Exception error)
            {
                // Doorstop calls us from inside mono_jit_init, long before the
                // game has a way to report anything. Swallow everything: a
                // crash here takes the whole game down.
                SilksongHealthBar.Log.Error("entrypoint failed", error);
            }
        }
    }
}

namespace SilksongHealthBar
{
    /// <summary>
    /// Runs before Unity does, so it must touch no Unity type at all. The
    /// engine's native side is not up yet, and merely resolving a UnityEngine
    /// type here can load assemblies ahead of the runtime that owns them.
    ///
    /// Mono compiles a method the first time it is called, so keeping the
    /// Unity-facing code in <see cref="UnityBootstrap"/> is enough: nothing in
    /// that class is resolved until <see cref="Arm"/> runs, which happens once
    /// the game's own assembly has loaded and the engine is alive.
    /// </summary>
    internal static class Loader
    {
        private const string GameAssemblyName = "Assembly-CSharp";

        /// <summary>How long the watchdog keeps looking before giving up.</summary>
        private static readonly TimeSpan WatchdogTimeout = TimeSpan.FromMinutes(3);

        private static readonly TimeSpan WatchdogInterval = TimeSpan.FromMilliseconds(250);

        private static int armed;
        private static string modDirectory;

        internal static void Start()
        {
            modDirectory = ResolveModDirectory();
            Log.Init(modDirectory);
            Log.Info("entrypoint reached, mod directory " + modDirectory);

            AppDomain.CurrentDomain.AssemblyResolve += ResolveAssembly;
            AppDomain.CurrentDomain.AssemblyLoad += OnAssemblyLoad;

            // Doorstop normally runs before the game's assembly exists, but do
            // not assume it: if it is already there, arm immediately.
            if (GameAssemblyLoaded())
            {
                Arm("already loaded");
                return;
            }

            StartWatchdog();
            Log.Info("waiting for " + GameAssemblyName);
        }

        private static string ResolveModDirectory()
        {
            // Assembly.Location is the path Doorstop opened us from, which is
            // what run.sh put in DOORSTOP_TARGET_ASSEMBLY.
            try
            {
                var location = Assembly.GetExecutingAssembly().Location;
                if (!string.IsNullOrEmpty(location))
                {
                    var directory = Path.GetDirectoryName(Path.GetFullPath(location));
                    if (!string.IsNullOrEmpty(directory))
                    {
                        return directory;
                    }
                }
            }
            catch
            {
                // Fall through to the environment variable.
            }

            try
            {
                var invoked = Environment.GetEnvironmentVariable("DOORSTOP_INVOKE_DLL_PATH");
                if (!string.IsNullOrEmpty(invoked))
                {
                    var directory = Path.GetDirectoryName(Path.GetFullPath(invoked));
                    if (!string.IsNullOrEmpty(directory))
                    {
                        return directory;
                    }
                }
            }
            catch
            {
                // Fall through to the working directory.
            }

            return Directory.GetCurrentDirectory();
        }

        private static bool GameAssemblyLoaded()
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (IsGameAssembly(assembly))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsGameAssembly(Assembly assembly)
        {
            try
            {
                return assembly != null && assembly.GetName().Name == GameAssemblyName;
            }
            catch
            {
                return false;
            }
        }

        private static void OnAssemblyLoad(object sender, AssemblyLoadEventArgs args)
        {
            if (IsGameAssembly(args.LoadedAssembly))
            {
                Arm("assembly load event");
            }
        }

        /// <summary>
        /// A second way to notice the game assembly, in case the AssemblyLoad
        /// event does not reach managed code for an assembly the engine loaded
        /// from native side. Costs one sleeping thread.
        /// </summary>
        private static void StartWatchdog()
        {
            var thread = new Thread(WatchdogLoop)
            {
                Name = "SilksongHealthBar.Watchdog",
                IsBackground = true,
            };

            thread.Start();
        }

        private static void WatchdogLoop()
        {
            var deadline = DateTime.UtcNow + WatchdogTimeout;

            try
            {
                while (DateTime.UtcNow < deadline)
                {
                    if (Volatile.Read(ref armed) != 0)
                    {
                        return;
                    }

                    if (GameAssemblyLoaded())
                    {
                        Arm("watchdog");
                        return;
                    }

                    Thread.Sleep(WatchdogInterval);
                }

                if (Volatile.Read(ref armed) == 0)
                {
                    Log.Error(
                        "gave up waiting for " + GameAssemblyName + ", no health bars this session",
                        null
                    );
                }
            }
            catch (Exception error)
            {
                Log.Error("watchdog failed", error);
            }
        }

        /// <summary>
        /// First caller wins. This is the boundary where Unity types become
        /// legal, so it must not be inlined into anything that runs earlier.
        /// </summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Arm(string trigger)
        {
            if (Interlocked.Exchange(ref armed, 1) != 0)
            {
                return;
            }

            AppDomain.CurrentDomain.AssemblyLoad -= OnAssemblyLoad;
            Log.Info(GameAssemblyName + " seen via " + trigger);

            try
            {
                UnityBootstrap.Arm();
            }
            catch (Exception error)
            {
                Log.Error("could not arm the Unity bootstrap", error);
            }
        }

        /// <summary>
        /// Doorstop loads us from outside the game's Managed folder, which Mono
        /// does not probe. Teach it where we live, so anything that later asks
        /// for this assembly by name finds it, and fall back to the game's own
        /// folder for the framework facades we are compiled against.
        /// </summary>
        private static Assembly ResolveAssembly(object sender, ResolveEventArgs args)
        {
            try
            {
                var simpleName = new AssemblyName(args.Name).Name + ".dll";

                var mine = Path.Combine(modDirectory, simpleName);
                if (File.Exists(mine))
                {
                    return Assembly.LoadFrom(mine);
                }

                var managed = Environment.GetEnvironmentVariable("DOORSTOP_MANAGED_FOLDER_DIR");
                if (!string.IsNullOrEmpty(managed))
                {
                    var theirs = Path.Combine(managed, simpleName);
                    if (File.Exists(theirs))
                    {
                        return Assembly.LoadFrom(theirs);
                    }
                }

                return null;
            }
            catch
            {
                return null;
            }
        }
    }
}
