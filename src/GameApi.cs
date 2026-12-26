using System;
using System.Reflection;
using UnityEngine;

namespace SilksongHealthBar
{
    /// <summary>
    /// The mod's entire contact surface with the game: one type and one field.
    ///
    /// Both are reached by reflection rather than by referencing
    /// Assembly-CSharp at build time. That keeps the build depending only on
    /// the UnityEngine assemblies, which do not change when Team Cherry ships a
    /// patch, so a game update usually needs no rebuild. It also means the
    /// build needs no publicized copy of Assembly-CSharp, which is what the
    /// upstream project required.
    ///
    /// HealthManager.hp is a public int field. HealthManager.Awake assigns
    /// initHp = hp, so reading hp when the enemy first appears gives its full
    /// health, and the private initHp is never needed.
    /// </summary>
    internal static class GameApi
    {
        private const string GameAssemblyName = "Assembly-CSharp";

        private static FieldInfo hpField;

        /// <summary>The game's HealthManager, or null before it resolves.</summary>
        internal static Type HealthManagerType { get; private set; }

        /// <summary>The game's HeroController, used only as a distance reference.</summary>
        internal static Type HeroControllerType { get; private set; }

        internal static bool Ready => HealthManagerType != null && hpField != null;

        /// <summary>
        /// Idempotent. Returns true once the game types are in hand.
        /// </summary>
        internal static bool Resolve()
        {
            if (Ready)
            {
                return true;
            }

            try
            {
                foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    if (assembly.GetName().Name != GameAssemblyName)
                    {
                        continue;
                    }

                    HealthManagerType = assembly.GetType("HealthManager", false);
                    HeroControllerType = assembly.GetType("HeroController", false);
                    break;
                }

                if (HealthManagerType == null)
                {
                    return false;
                }

                hpField = HealthManagerType.GetField(
                    "hp",
                    BindingFlags.Public | BindingFlags.Instance
                );

                if (hpField == null || hpField.FieldType != typeof(int))
                {
                    Log.Error(
                        "HealthManager has no public int field named hp; the game's API changed",
                        null
                    );
                    HealthManagerType = null;
                    return false;
                }

                Log.Bars(
                    "resolved HealthManager.hp"
                        + (
                            HeroControllerType == null
                                ? ", HeroController missing, will use the camera"
                                : " and HeroController"
                        )
                );
                return true;
            }
            catch (Exception error)
            {
                Log.Error("could not resolve the game types", error);
                return false;
            }
        }

        /// <summary>
        /// Current health, or 0 if it cannot be read. Zero reads as dead, which
        /// hides the bar -- the safe direction to fail in.
        /// </summary>
        internal static int GetHp(Component healthManager)
        {
            try
            {
                return (int)hpField.GetValue(healthManager);
            }
            catch
            {
                return 0;
            }
        }
    }
}
