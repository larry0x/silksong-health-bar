using System;
using UnityEngine;

namespace SilksongHealthBar
{
    /// <summary>
    /// What both bars have in common: tracking one HealthManager's health, and
    /// deciding whether the bar should currently be on screen.
    ///
    /// Upstream carried two near-identical copies of this logic, one per bar,
    /// and they had drifted apart. Sharing it means the two bars differ only
    /// where they genuinely differ: how they are drawn, how far away they stay
    /// visible, and what makes them appear.
    ///
    /// A bar is attached as soon as the enemy is found, but stays hidden until
    /// the enemy's health changes. That is deliberate: it keeps the screen
    /// clean, and it avoids announcing a boss the player has not engaged.
    /// </summary>
    internal abstract class HealthBarBase : MonoBehaviour
    {
        private bool ready;
        private bool activated;
        private bool visible;
        private float lastChangeTime;
        private float nextTick;

        /// <summary>The game's HealthManager on this same object.</summary>
        protected Component Target { get; private set; }

        protected int CurrentHp { get; private set; }

        /// <summary>The highest health seen, which is what the bar is drawn against.</summary>
        protected int MaxHp { get; private set; }

        protected int DisplayHp => CurrentHp < 0 ? 0 : CurrentHp;

        protected float Fraction => MaxHp > 0 ? Mathf.Clamp01((float)CurrentHp / MaxHp) : 0f;

        protected float TimeSinceChange => Time.time - lastChangeTime;

        /// <summary>Beyond this distance from the player the bar hides.</summary>
        protected abstract float VisibleRange { get; }

        /// <summary>
        /// True if any health change reveals the bar, false if only damage
        /// does. Bosses use damage only, so wandering past one does not spoil
        /// it.
        /// </summary>
        protected abstract bool ActivateOnAnyChange { get; }

        /// <summary>An extra reason to stay hidden, on top of range and death.</summary>
        protected virtual bool Suppressed => false;

        protected abstract void Build();

        protected abstract void Draw();

        protected abstract void SetVisible(bool value);

        protected abstract void Teardown();

        /// <summary>Called every frame while visible, for bars that track the enemy.</summary>
        protected virtual void Follow()
        {
        }

        private void Start()
        {
            Target = GetComponent(GameApi.HealthManagerType) as Component;
            if (Target == null)
            {
                Retire();
                return;
            }

            CurrentHp = GameApi.GetHp(Target);
            MaxHp = CurrentHp;
            lastChangeTime = Time.time;

            try
            {
                Build();
            }
            catch (Exception error)
            {
                Log.Error(GetType().Name + " could not build its UI on " + gameObject.name, error);
                SafeTeardown();
                Retire();
                return;
            }

            ready = true;
            SetVisible(false);
            Draw();
        }

        /// <summary>
        /// Give up on this enemy, but stay attached and inert.
        /// </summary>
        /// <remarks>
        /// Destroying the component instead would put it straight back: the
        /// manager decides what needs a bar by looking for one of these, so an
        /// enemy that fails here would be handed a fresh component on the next
        /// scan, four times a second, forever. Staying attached makes the
        /// failure happen once.
        /// </remarks>
        private void Retire()
        {
            ready = false;
            enabled = false;
        }

        private void Update()
        {
            if (!ready)
            {
                return;
            }

            if (visible)
            {
                Follow();
            }

            if (Time.time < nextTick)
            {
                return;
            }

            nextTick = Time.time + Style.TickInterval;
            Tick();
        }

        private void Tick()
        {
            // The enemy can be torn down while we are still attached to it.
            if (Target == null)
            {
                Apply(false);
                return;
            }

            var hp = GameApi.GetHp(Target);
            if (hp != CurrentHp)
            {
                OnHealthChanged(hp);
            }

            Apply(activated && CurrentHp > 0 && !Suppressed && InRange());
        }

        private void OnHealthChanged(int hp)
        {
            var previous = CurrentHp;
            CurrentHp = hp;
            lastChangeTime = Time.time;

            // Health jumping up by more than half the bar means a boss entered
            // a new phase with a fresh pool, not that it healed. Either way the
            // new value becomes the maximum, as long as it is plausible.
            var phaseReset = hp > previous && hp - previous > MaxHp * 0.5f;
            if ((phaseReset || hp > MaxHp) && hp <= Style.NoBarAboveHp)
            {
                MaxHp = hp;
            }

            if (!activated && (ActivateOnAnyChange || hp < previous))
            {
                activated = true;
            }

            Draw();
        }

        private bool InRange()
        {
            if (!HealthBarManager.TryGetReferencePoint(out var reference))
            {
                return true;
            }

            // Silksong is a 2D game, so compare in the plane. That also keeps
            // the test honest when the reference point is the camera, which
            // sits well back on the z axis.
            var here = transform.position;
            var dx = here.x - reference.x;
            var dy = here.y - reference.y;
            return dx * dx + dy * dy <= VisibleRange * VisibleRange;
        }

        private void Apply(bool show)
        {
            if (show == visible)
            {
                return;
            }

            visible = show;

            if (show)
            {
                Follow();
            }

            SetVisible(show);
        }

        private void OnDisable()
        {
            // The enemy can be pooled and re-enabled, so hide rather than
            // tear down. Tick will bring the bar back if it is still wanted.
            if (ready)
            {
                Apply(false);
            }
        }

        private void OnDestroy()
        {
            SafeTeardown();
        }

        private void SafeTeardown()
        {
            try
            {
                Teardown();
            }
            catch (Exception error)
            {
                Log.Error(GetType().Name + " failed to tear down", error);
            }
        }
    }
}
