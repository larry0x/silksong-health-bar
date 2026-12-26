using System.Diagnostics.CodeAnalysis;
using UnityEngine;
using UnityEngine.UI;

namespace SilksongHealthBar
{
    /// <summary>
    /// The wide bar pinned to the bottom of the screen for anything above
    /// <see cref="Style.BossHpThreshold"/> health.
    ///
    /// Unlike the enemy bar it does not time out: once a boss has been hit, its
    /// bar stays up for as long as the fight lasts. Upstream drew the boss's
    /// name above it; this fork does not, which is why the name lookup, the
    /// journal search, and the localization dependency are all gone.
    ///
    /// Showing and hiding go through a CanvasGroup's alpha rather than
    /// SetActive. Re-activating a screen-space canvas rebuilds its layout, and
    /// that shows up as a stutter at the exact moment a boss fight starts.
    /// </summary>
    [SuppressMessage(
        "Performance",
        "CA1812:Avoid uninstantiated internal classes",
        Justification = "Instantiated by Unity via GameObject.AddComponent."
    )]
    internal sealed class BossHealthBar : HealthBarBase
    {
        /// <summary>The name the game gives the boss whose bar must stay hidden at full health.</summary>
        private const string CoyOfFullHealthBoss = "Silk Boss";

        private GameObject root;
        private CanvasGroup group;
        private RectTransform barRect;
        private RectTransform numbersRect;
        private Slider slider;
        private Text numbers;
        private bool hideAtFullHealth;

        protected override float VisibleRange => Style.Boss.VisibleRange;

        /// <summary>
        /// Damage only. Walking past a boss you have not fought should not put
        /// its health bar on the screen.
        /// </summary>
        protected override bool ActivateOnAnyChange => false;

        /// <summary>
        /// One boss keeps a full bar until its real fight begins, so an
        /// untouched 100/100 would give the game away.
        /// </summary>
        protected override bool Suppressed => hideAtFullHealth && CurrentHp == 100 && MaxHp == 100;

        protected override void Build()
        {
            hideAtFullHealth = gameObject.name == CoyOfFullHealthBoss;

            root = new GameObject("SilksongHealthBar_Boss");

            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = Style.Boss.SortingOrder;

            // Sizes below are in 1920x1080 pixels; the scaler maps them onto
            // whatever the screen actually is, 4K in this case.
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = Style.Boss.ReferenceResolution;

            group = root.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            var background = Ui.NewImage("Bar", root.transform, Style.Boss.Background);
            barRect = Ui.RectOf(background.gameObject);
            barRect.anchorMin = new Vector2(0.5f, 0f);
            barRect.anchorMax = new Vector2(0.5f, 0f);
            barRect.pivot = new Vector2(0.5f, 0.5f);
            barRect.sizeDelta = Style.Boss.Size;

            slider = Ui.NewSlider(
                "Slider",
                background.transform,
                Style.Boss.Fill,
                Style.Boss.FillMarginLeft,
                Style.Boss.FillMarginBottom,
                Style.Boss.FillMarginRight,
                Style.Boss.FillMarginTop
            );

            // A child of the canvas, not of the bar, so the fill cannot clip it.
            numbers = Ui.NewText(
                "Numbers",
                root.transform,
                Style.Boss.NumbersFontSize,
                Style.Boss.Numbers
            );
            if (numbers != null)
            {
                numbersRect = Ui.RectOf(numbers.gameObject);
                numbersRect.anchorMin = new Vector2(0.5f, 0f);
                numbersRect.anchorMax = new Vector2(0.5f, 0f);
                numbersRect.pivot = new Vector2(0.5f, 0.5f);
                numbersRect.sizeDelta = Style.Boss.NumbersSize;
            }

            BossBarStack.Track(this);
        }

        /// <summary>Put this bar's height at <paramref name="y"/> pixels above the bottom.</summary>
        internal void PlaceAt(float y)
        {
            var position = new Vector2(0f, y);

            if (barRect != null)
            {
                barRect.anchoredPosition = position;
            }

            if (numbersRect != null)
            {
                numbersRect.anchoredPosition = position;
            }
        }

        protected override void Draw()
        {
            if (slider != null)
            {
                slider.value = Fraction;
            }

            if (numbers != null)
            {
                numbers.text = DisplayHp + "/" + MaxHp;
                numbers.color =
                    Fraction < Style.LowHealthWhiteFraction ? Color.white : Style.Boss.Numbers;
            }
        }

        protected override void SetVisible(bool value)
        {
            if (group != null)
            {
                group.alpha = value ? 1f : 0f;
            }

            BossBarStack.SetShown(this, value);
        }

        protected override void Teardown()
        {
            BossBarStack.Forget(this);
            Ui.Discard(root);
            root = null;
            group = null;
            barRect = null;
            numbersRect = null;
            slider = null;
            numbers = null;
        }
    }
}
