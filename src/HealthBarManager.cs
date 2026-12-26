using System;
using System.Diagnostics.CodeAnalysis;
using UnityEngine;

namespace SilksongHealthBar
{
    /// <summary>
    /// The one persistent object the mod creates. It sweeps the scene a few
    /// times a second and gives a bar to every enemy that lacks one.
    ///
    /// Upstream hooked HealthManager.Awake with Harmony to do this. Polling
    /// instead costs a scan every quarter second and removes the entire Harmony
    /// dependency, which is a megabyte of third-party code and the trickiest
    /// part of the boot chain. The delay is invisible, because a bar stays
    /// hidden until its enemy takes damage, and nothing spawns and gets hit
    /// inside a quarter of a second.
    ///
    /// It also keeps the point that both bars measure their distance from,
    /// so the hero is looked up once per scan rather than once per enemy.
    /// </summary>
    [SuppressMessage(
        "Performance",
        "CA1812:Avoid uninstantiated internal classes",
        Justification = "Instantiated by Unity via GameObject.AddComponent."
    )]
    internal sealed class HealthBarManager : MonoBehaviour
    {
        /// <summary>Scans to wait before complaining that the game types never showed up.</summary>
        private const int PatienceScans = 120;

        private static Component hero;
        private static bool haveReference;
        private static Vector2 reference;

        private float nextScan;
        private int fruitlessScans;
        private bool complained;
        private bool announced;

        /// <summary>
        /// Where the player is, in the 2D plane. False means we could not work
        /// it out, in which case callers should treat everything as in range.
        /// </summary>
        internal static bool TryGetReferencePoint(out Vector2 point)
        {
            point = reference;
            return haveReference;
        }

        private void Update()
        {
            if (Time.time < nextScan)
            {
                return;
            }

            nextScan = Time.time + Style.ScanInterval;

            if (!GameApi.Resolve())
            {
                Complain();
                return;
            }

            try
            {
                UpdateReferencePoint();
                AttachBars();
            }
            catch (Exception error)
            {
                Log.Error("scan failed", error);
            }
        }

        private void Complain()
        {
            if (complained || ++fruitlessScans < PatienceScans)
            {
                return;
            }

            complained = true;
            Log.Error("HealthManager never resolved, so no health bars will appear", null);
        }

        private static void UpdateReferencePoint()
        {
            if (hero == null && GameApi.HeroControllerType != null)
            {
                hero = FindFirst(GameApi.HeroControllerType);
            }

            if (hero != null)
            {
                reference = Flatten(hero.transform.position);
                haveReference = true;
                return;
            }

            // Without HeroController the camera is the next best stand-in: it
            // tracks the player closely in a game of this shape.
            var camera = Camera.main;
            if (camera != null)
            {
                reference = Flatten(camera.transform.position);
                haveReference = true;
                return;
            }

            haveReference = false;
        }

        private void AttachBars()
        {
            var managers = UnityEngine.Object.FindObjectsByType(
                GameApi.HealthManagerType,
                FindObjectsSortMode.None
            );
            var attached = 0;

            foreach (var candidate in managers)
            {
                var manager = candidate as Component;
                if (manager == null)
                {
                    continue;
                }

                var host = manager.gameObject;
                if (host == null || host.GetComponent<HealthBarBase>() != null)
                {
                    continue;
                }

                var hp = GameApi.GetHp(manager);

                // Already dead, or one of the objects that carries a
                // HealthManager with a nonsense health value.
                if (hp <= 0 || hp > Style.NoBarAboveHp)
                {
                    continue;
                }

                if (hp > Style.BossHpThreshold)
                {
                    host.AddComponent<BossHealthBar>();
                }
                else
                {
                    host.AddComponent<EnemyHealthBar>();
                }

                attached++;
            }

            if (!announced && attached > 0)
            {
                announced = true;
                Log.Bars(
                    "first bars attached: "
                        + attached
                        + " of "
                        + managers.Length
                        + " enemies in the scene"
                );
            }
        }

        private static Component FindFirst(Type type)
        {
            var found = UnityEngine.Object.FindObjectsByType(type, FindObjectsSortMode.None);
            return found.Length > 0 ? found[0] as Component : null;
        }

        private static Vector2 Flatten(Vector3 position)
        {
            return new Vector2(position.x, position.y);
        }
    }
}
