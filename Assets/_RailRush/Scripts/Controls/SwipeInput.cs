using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace RailRush.Controls
{
    public enum SwipeDirection
    {
        None = 0,
        Left = 1,
        Right = 2,
        Up = 3,
        Down = 4
    }

    /// <summary>
    /// Touch input: swipes for gameplay, taps for UI, back for menus. Compiles
    /// against the new Input System package or the legacy Input Manager, so either
    /// project setting builds. Swipes and taps are queued, so a fast flick during a
    /// frame spike is never dropped.
    /// </summary>
    public class SwipeInput : MonoBehaviour
    {
        [Tooltip("Minimum swipe length as a fraction of screen height.")]
        [Range(0.01f, 0.2f)] public float swipeScreenFraction = 0.045f;
        [Tooltip("A drag longer than this is not treated as a swipe.")]
        public float maxSwipeDuration = 0.8f;
        [Tooltip("A press shorter than this, with no drag, counts as a tap.")]
        public float maxTapDuration = 0.4f;
        public bool keyboardFallback = true;

        SwipeDirection queuedSwipe = SwipeDirection.None;
        bool hasSwipe;
        bool hasTap;
        Vector2 tapPosition;
        bool hasBack;

        Vector2 pointerStart;
        float pointerStartTime;
        bool tracking;

        public bool TryConsumeSwipe(out SwipeDirection direction)
        {
            direction = queuedSwipe;
            if (!hasSwipe) return false;
            hasSwipe = false;
            queuedSwipe = SwipeDirection.None;
            return true;
        }

        public bool ConsumeTap(out Vector2 screenPosition)
        {
            screenPosition = tapPosition;
            if (!hasTap) return false;
            hasTap = false;
            return true;
        }

        public bool ConsumeTap()
        {
            Vector2 ignored;
            return ConsumeTap(out ignored);
        }

        public bool ConsumeBack()
        {
            if (!hasBack) return false;
            hasBack = false;
            return true;
        }

        public void Clear()
        {
            hasSwipe = false;
            hasTap = false;
            hasBack = false;
            tracking = false;
            queuedSwipe = SwipeDirection.None;
        }

        void Update()
        {
            if (keyboardFallback) PollKeyboard();
            PollPointer();
        }

        void QueueSwipe(SwipeDirection direction)
        {
            queuedSwipe = direction;
            hasSwipe = true;
        }

        void QueueTap(Vector2 position)
        {
            tapPosition = position;
            hasTap = true;
        }

        void PollKeyboard()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.escapeKey.wasPressedThisFrame) hasBack = true;
            else if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
            {
                QueueTap(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
            }
            else if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame) QueueSwipe(SwipeDirection.Left);
            else if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame) QueueSwipe(SwipeDirection.Right);
            else if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame) QueueSwipe(SwipeDirection.Up);
            else if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame) QueueSwipe(SwipeDirection.Down);
#else
            if (Input.GetKeyDown(KeyCode.Escape)) hasBack = true;
            else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                QueueTap(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
            }
            else if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) QueueSwipe(SwipeDirection.Left);
            else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) QueueSwipe(SwipeDirection.Right);
            else if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Space)) QueueSwipe(SwipeDirection.Up);
            else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) QueueSwipe(SwipeDirection.Down);
#endif
        }

        void PollPointer()
        {
            bool pressed = false;
            bool released = false;
            Vector2 position = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
            bool resolved = false;
            Touchscreen touchscreen = Touchscreen.current;
            if (touchscreen != null)
            {
                var primaryTouch = touchscreen.primaryTouch;
                bool touchPressed = primaryTouch.press.wasPressedThisFrame;
                bool touchReleased = primaryTouch.press.wasReleasedThisFrame;
                if (touchPressed || touchReleased)
                {
                    pressed = touchPressed;
                    released = touchReleased;
                    position = primaryTouch.position.ReadValue();
                    resolved = true;
                }
            }

            if (!resolved)
            {
                Mouse mouse = Mouse.current;
                if (mouse != null)
                {
                    pressed = mouse.leftButton.wasPressedThisFrame;
                    released = mouse.leftButton.wasReleasedThisFrame;
                    position = mouse.position.ReadValue();
                }
            }
#else
            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);
                pressed = touch.phase == TouchPhase.Began;
                released = touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled;
                position = touch.position;
            }
            else
            {
                pressed = Input.GetMouseButtonDown(0);
                released = Input.GetMouseButtonUp(0);
                position = Input.mousePosition;
            }
#endif

            if (pressed)
            {
                pointerStart = position;
                pointerStartTime = Time.unscaledTime;
                tracking = true;
                return;
            }

            if (!released || !tracking) return;

            tracking = false;

            float duration = Time.unscaledTime - pointerStartTime;
            Vector2 delta = position - pointerStart;
            float threshold = Mathf.Max(30f, Screen.height * swipeScreenFraction);

            if (duration <= maxTapDuration && delta.magnitude < threshold)
            {
                QueueTap(position);
                return;
            }

            if (duration > maxSwipeDuration) return;
            if (delta.magnitude < threshold) return;

            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                QueueSwipe(delta.x > 0f ? SwipeDirection.Right : SwipeDirection.Left);
            else
                QueueSwipe(delta.y > 0f ? SwipeDirection.Up : SwipeDirection.Down);
        }
    }
}
