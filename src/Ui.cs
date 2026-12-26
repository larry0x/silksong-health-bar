using System;
using UnityEngine;
using UnityEngine.UI;

namespace SilksongHealthBar
{
    /// <summary>
    /// Small helpers for building uGUI objects by hand. Both bars are assembled
    /// in code, because the mod ships no asset bundle.
    /// </summary>
    internal static class Ui
    {
        private static Font font;
        private static bool fontResolved;

        /// <summary>
        /// Unity's built-in font. It was called Arial.ttf until Unity 2022
        /// renamed it to LegacyRuntime.ttf, so try the current name first.
        /// Null means no numbers get drawn; the bars themselves still work.
        /// </summary>
        internal static Font Font
        {
            get
            {
                if (fontResolved)
                {
                    return font;
                }

                fontResolved = true;
                font = LoadBuiltinFont("LegacyRuntime.ttf") ?? LoadBuiltinFont("Arial.ttf");

                if (font == null)
                {
                    Log.Error("no built-in font available, health numbers will not be drawn", null);
                }

                return font;
            }
        }

        private static Font LoadBuiltinFont(string name)
        {
            try
            {
                return Resources.GetBuiltinResource<Font>(name);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// The object's RectTransform, adding one if it has none. Components
        /// like Canvas and Slider bring a RectTransform with them, but a bare
        /// GameObject starts with a plain Transform, so never cast blindly.
        /// </summary>
        internal static RectTransform RectOf(GameObject host)
        {
            return host.GetComponent<RectTransform>() ?? host.AddComponent<RectTransform>();
        }

        /// <summary>A bare child object that only holds a rectangle.</summary>
        internal static RectTransform NewRect(string name, Transform parent)
        {
            var host = new GameObject(name);
            var rect = host.AddComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        internal static Image NewImage(string name, Transform parent, Color color)
        {
            var host = new GameObject(name);
            var image = host.AddComponent<Image>();
            image.transform.SetParent(parent, false);
            image.color = color;

            // No sprite means a plain quad tinted by the colour, which is what
            // both bars want. Filled and sliced modes were only ever used by
            // upstream's custom-texture feature, which is gone.
            image.sprite = null;
            image.type = Image.Type.Simple;
            image.raycastTarget = false;
            return image;
        }

        internal static Text NewText(string name, Transform parent, int fontSize, Color color)
        {
            var typeface = Font;
            if (typeface == null)
            {
                return null;
            }

            var host = new GameObject(name);
            var text = host.AddComponent<Text>();
            text.transform.SetParent(parent, false);
            text.font = typeface;
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        /// <summary>Fill the parent, inset by the given margins.</summary>
        internal static void Stretch(
            RectTransform rect,
            float left = 0f,
            float bottom = 0f,
            float right = 0f,
            float top = 0f
        )
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        /// <summary>
        /// A non-interactive slider whose fill rectangle spans the given
        /// margins. Returns the slider; its fill Image is the caller's to keep.
        /// </summary>
        internal static Slider NewSlider(
            string name,
            Transform parent,
            Color fill,
            float left,
            float bottom,
            float right,
            float top
        )
        {
            var host = new GameObject(name);
            var slider = host.AddComponent<Slider>();
            slider.transform.SetParent(parent, false);
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            slider.interactable = false;
            slider.transition = Selectable.Transition.None;
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            Stretch(RectOf(host));

            var area = NewRect("Fill Area", slider.transform);
            Stretch(area, left, bottom, right, top);

            var fillImage = NewImage("Fill", area, fill);
            var fillRect = RectOf(fillImage.gameObject);
            Stretch(fillRect);

            slider.fillRect = fillRect;
            return slider;
        }

        /// <summary>Destroy a GameObject, tolerating one that is already gone.</summary>
        internal static void Discard(GameObject host)
        {
            try
            {
                if (host != null)
                {
                    UnityEngine.Object.Destroy(host);
                }
            }
            catch (Exception error)
            {
                Log.Error("could not destroy " + (host == null ? "<null>" : host.name), error);
            }
        }
    }
}
