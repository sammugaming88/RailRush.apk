using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RailRush.UI
{
    /// <summary>
    /// Tap-driven button. It does not use the EventSystem, so it behaves the same
    /// whether the project is set to the new Input System, the legacy Input Manager
    /// or both - the screen manager simply asks which button contains the tap.
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public partial class UiButton : MonoBehaviour
    {
        public RectTransform Rect;
        public Image Background;
        public Text Label;
        public Color BaseColor = Color.white;
        [System.NonSerialized] public Action OnClick;
        public bool Interactable = true;

        static readonly List<UiButton> Registered = new List<UiButton>();

        float flash;

        void OnEnable()
        {
            if (!Registered.Contains(this)) Registered.Add(this);
        }

        void OnDisable()
        {
            Registered.Remove(this);
        }

        void Update()
        {
            if (Background == null) return;

            if (flash > 0f)
            {
                flash = Mathf.Max(0f, flash - Time.unscaledDeltaTime * 4f);
                Background.color = Color.Lerp(BaseColor, Color.white, flash * 0.6f);
            }
            else
            {
                Background.color = BaseColor;
            }
        }

        public void SetLabel(string text)
        {
            if (Label != null) Label.text = text;
        }

        public void SetColor(Color color)
        {
            BaseColor = color;
            if (Background != null) Background.color = color;
        }

        public void SetInteractable(bool value)
        {
            Interactable = value;
            if (Label != null) Label.color = value ? UiTheme.Text : UiTheme.Muted;
            if (Background != null) Background.color = value ? BaseColor : new Color(BaseColor.r * 0.5f, BaseColor.g * 0.5f, BaseColor.b * 0.5f, BaseColor.a);
        }

        public static bool TryClick(Vector2 screenPoint)
        {
            for (int i = Registered.Count - 1; i >= 0; i--)
            {
                UiButton button = Registered[i];
                if (button == null || !button.Interactable) continue;
                if (button.Rect == null || !button.isActiveAndEnabled) continue;
                if (!RectTransformUtility.RectangleContainsScreenPoint(button.Rect, screenPoint, null)) continue;

                button.flash = 1f;
                if (button.OnClick != null) button.OnClick();
                return true;
            }
            return false;
        }

        public static void ClearRegistry()
        {
            Registered.Clear();
        }
    }
}
