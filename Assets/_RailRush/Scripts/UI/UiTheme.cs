using UnityEngine;
using UnityEngine.UI;

namespace RailRush.UI
{
    /// <summary>Shared palette, font lookup and the factory calls every screen uses.</summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public static partial class UiTheme
    {
        public static readonly Color Ink = new Color(0.06f, 0.08f, 0.12f);
        public static readonly Color Panel = new Color(0.05f, 0.07f, 0.12f, 0.9f);
        public static readonly Color PanelSoft = new Color(0.1f, 0.13f, 0.2f, 0.94f);
        public static readonly Color Accent = new Color(1f, 0.58f, 0.16f);
        public static readonly Color AccentDark = new Color(0.78f, 0.4f, 0.08f);
        public static readonly Color Gold = new Color(1f, 0.82f, 0.26f);
        public static readonly Color Text = new Color(0.98f, 0.98f, 0.99f);
        public static readonly Color Muted = new Color(0.66f, 0.71f, 0.8f);
        public static readonly Color Good = new Color(0.38f, 0.85f, 0.52f);
        public static readonly Color Danger = new Color(0.94f, 0.34f, 0.32f);
        public static readonly Color Card = new Color(0.13f, 0.16f, 0.24f, 0.96f);

        static Font font;

        public static Font Font
        {
            get
            {
                if (font != null) return font;
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                if (font == null) font = UnityEngine.Font.CreateDynamicFontFromOSFont("Roboto", 32);
                return font;
            }
        }

        public static Canvas CreateCanvas(string name, int sortOrder)
        {
            GameObject go = new GameObject(name);
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;

            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static RectTransform Rect(Transform parent, string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.AddComponent<RectTransform>();
        }

        /// <summary>Full-screen background block.</summary>
        public static Image FullScreen(Transform parent, string name, Color color)
        {
            RectTransform rect = Rect(parent, name);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Anchored block. anchor is (0,0) bottom-left to (1,1) top-right.</summary>
        public static Image Box(Transform parent, string name, Color color, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            RectTransform rect = Rect(parent, name);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static Text Label(Transform parent, string name, string content, int size, Color color,
                                 Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 boxSize,
                                 TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            RectTransform rect = Rect(parent, name);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = boxSize;

            Text text = rect.gameObject.AddComponent<Text>();
            text.font = Font;
            text.fontSize = size;
            text.text = content;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;

            Shadow shadow = rect.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.5f);
            shadow.effectDistance = new Vector2(2f, -2f);

            return text;
        }

        public static UiButton Button(Transform parent, string name, string label, Vector2 anchor, Vector2 position,
                                      Vector2 size, Color color, System.Action onClick, int fontSize = 40)
        {
            RectTransform rect = Rect(parent, name);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            Image background = rect.gameObject.AddComponent<Image>();
            background.color = color;
            background.raycastTarget = false;

            Text text = Label(rect, "Label", label, fontSize, Text, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, size, TextAnchor.MiddleCenter);

            UiButton button = rect.gameObject.AddComponent<UiButton>();
            button.Rect = rect;
            button.Background = background;
            button.Label = text;
            button.BaseColor = color;
            button.OnClick = onClick;
            return button;
        }

        /// <summary>Thin progress bar; returns the fill image so callers can resize it.</summary>
        public static Image ProgressBar(Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color fill)
        {
            Image background = Box(parent, "BarBg", new Color(1f, 1f, 1f, 0.14f), anchor, new Vector2(0f, 0.5f), position, size);

            Image fillImage = Box(background.transform, "BarFill", fill, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                Vector2.zero, size);
            return fillImage;
        }
    }
}
