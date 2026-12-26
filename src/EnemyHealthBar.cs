using System.Diagnostics.CodeAnalysis;
using UnityEngine;
using UnityEngine.UI;

namespace SilksongHealthBar
{
    /// <summary>
    /// The bar that floats above a normal enemy: a red fill on a translucent
    /// black ground, with "current/max" written above it.
    ///
    /// The bar and the numbers live on two world-space canvases that are not
    /// parented to the enemy. That is the point: enemies flip their transform
    /// to face the other way, and a parented bar would flip with them, drawing
    /// health right to left and mirroring the text.
    /// </summary>
    [SuppressMessage(
        "Performance",
        "CA1812:Avoid uninstantiated internal classes",
        Justification = "Instantiated by Unity via GameObject.AddComponent."
    )]
    internal sealed class EnemyHealthBar : HealthBarBase
    {
        private static readonly Vector3 NumbersOffset = new Vector3(
            0f,
            Style.Enemy.NumbersWorldOffset,
            0f
        );

        private GameObject barRoot;
        private GameObject numbersRoot;
        private Slider slider;
        private Text numbers;
        private Collider2D hitbox;

        protected override float VisibleRange => Style.Enemy.VisibleRange;

        /// <summary>Any change reveals the bar, healing included.</summary>
        protected override bool ActivateOnAnyChange => true;

        protected override bool Suppressed =>
            TimeSinceChange >= Style.Enemy.HideDelay || (hitbox != null && !hitbox.enabled);

        protected override void Build()
        {
            hitbox = GetComponent<Collider2D>();

            barRoot = NewWorldCanvas(
                "SilksongHealthBar_Bar",
                Style.Enemy.Size,
                Style.Enemy.SortingOrder
            );

            var background = Ui.NewImage("Background", barRoot.transform, Style.Enemy.Background);
            Ui.Stretch(Ui.RectOf(background.gameObject));

            slider = Ui.NewSlider(
                "Slider",
                background.transform,
                Style.Enemy.Fill,
                0f,
                Style.Enemy.FillMarginBottom,
                0f,
                Style.Enemy.FillMarginTop
            );

            // The numbers sit on their own canvas so they draw over the bar
            // and are not clipped by it.
            var numbersSize = new Vector2(
                Mathf.Max(100f, Style.Enemy.NumbersFontSize * 6f),
                Mathf.Max(30f, Style.Enemy.NumbersFontSize * 1.5f)
            );

            numbersRoot = NewWorldCanvas(
                "SilksongHealthBar_Numbers",
                numbersSize,
                Style.Enemy.NumbersSortingOrder
            );

            numbers = Ui.NewText(
                "Numbers",
                numbersRoot.transform,
                Style.Enemy.NumbersFontSize,
                Style.Enemy.Numbers
            );
            if (numbers != null)
            {
                Ui.Stretch(Ui.RectOf(numbers.gameObject));
            }

            Follow();
        }

        private static GameObject NewWorldCanvas(string name, Vector2 size, int sortingOrder)
        {
            var host = new GameObject(name);

            var canvas = host.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = sortingOrder;

            var rect = Ui.RectOf(host);
            rect.sizeDelta = size;

            // Canvases are laid out in pixels, so shrink the whole thing to
            // world scale once here rather than sizing everything in fractions.
            rect.localScale = Vector3.one * Style.Enemy.CanvasScale;

            // Set once, not per frame: nothing parents these canvases, so
            // nothing can rotate them afterwards.
            host.transform.rotation = Quaternion.identity;
            return host;
        }

        protected override void Follow()
        {
            var anchor = transform.position + Style.Enemy.WorldOffset;

            if (barRoot != null)
            {
                barRoot.transform.position = anchor;
            }

            if (numbersRoot != null)
            {
                numbersRoot.transform.position = anchor + NumbersOffset;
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

                // Once the fill has retreated past the text, the dark colour
                // would sit on the dark background and vanish.
                numbers.color =
                    Fraction < Style.LowHealthWhiteFraction ? Color.white : Style.Enemy.Numbers;
            }
        }

        protected override void SetVisible(bool value)
        {
            if (barRoot != null)
            {
                barRoot.SetActive(value);
            }

            if (numbersRoot != null)
            {
                numbersRoot.SetActive(value);
            }
        }

        protected override void Teardown()
        {
            Ui.Discard(barRoot);
            Ui.Discard(numbersRoot);
            barRoot = null;
            numbersRoot = null;
            slider = null;
            numbers = null;
        }
    }
}
