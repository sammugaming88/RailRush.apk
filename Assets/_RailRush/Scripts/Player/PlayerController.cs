using UnityEngine;
using RailRush.Controls;
using RailRush.Core;
using RailRush.World;

namespace RailRush.Player
{
    /// <summary>
    /// Three-lane runner movement: swipe to change lane, up to jump, down to slide.
    /// Fully kinematic, so it behaves identically on every Android device.
    /// Collision is a pure geometry test: the runner publishes its box and the
    /// track generator intersects it against each item's world bounds, so jump and
    /// slide clearance is exact and no physics query API is involved.
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        public GameManager Game { get; private set; }
        public GameSettings Settings { get; private set; }
        public SwipeInput Input { get; private set; }
        public Transform VisualRoot { get; private set; }
        public Transform BodyPivot { get; private set; }

        public int LaneIndex { get; private set; }
        public bool IsSliding { get; private set; }
        public bool IsDead { get; private set; }
        public bool JetpackActive { get; private set; }
        public float FeetHeight { get; private set; }
        public float Speed { get { return Game != null ? Game.Speed : 0f; } }
        public bool IsGrounded { get { return !JetpackActive && FeetHeight <= 0.001f && verticalVelocity <= 0f; } }
        public float CurrentHeight { get { return IsSliding ? Settings.slideHeight : Settings.standHeight; } }
        public float ZPosition { get { return transform.position.z; } }

        float laneX;
        float laneVelocity;
        float verticalVelocity;
        float slideTimer;
        bool runStarted;
        float deathTimer;

        public void Initialize(GameManager game, SwipeInput input, Transform visualRoot, Transform bodyPivot)
        {
            Game = game;
            Settings = game.Settings;
            Input = input;
            VisualRoot = visualRoot;
            BodyPivot = bodyPivot;
            ResetToStart();
        }

        public void ResetToStart()
        {
            LaneIndex = 1;
            laneX = Settings.LaneX(LaneIndex);
            laneVelocity = 0f;
            verticalVelocity = 0f;
            FeetHeight = 0f;
            IsSliding = false;
            IsDead = false;
            JetpackActive = false;
            slideTimer = 0f;
            deathTimer = 0f;
            runStarted = false;
            transform.position = new Vector3(laneX, 0f, 0f);
            if (VisualRoot != null)
            {
                VisualRoot.localPosition = Vector3.zero;
                VisualRoot.localRotation = Quaternion.identity;
            }
        }

        public void SetJetpack(bool active)
        {
            JetpackActive = active;
            if (active)
            {
                IsSliding = false;
                slideTimer = 0f;
                verticalVelocity = 0f;
            }
        }

        void Update()
        {
            if (Game == null || Settings == null) return;

            if (Game.State == GameState.Running && !IsDead)
            {
                runStarted = true;
                ReadInput();
                AdvanceForward();
                SimulateVertical();
                SimulateSlide();
                UpdateLanePosition();
            }
            else
            {
                if (IsDead) deathTimer += Time.deltaTime;
                if (!runStarted) UpdateLanePosition();
            }
        }

        void ReadInput()
        {
            if (Input == null) return;

            SwipeDirection direction;
            while (Input.TryConsumeSwipe(out direction))
            {
                switch (direction)
                {
                    case SwipeDirection.Left:
                        LaneIndex = Mathf.Max(0, LaneIndex - 1);
                        break;
                    case SwipeDirection.Right:
                        LaneIndex = Mathf.Min(Settings.LaneCount - 1, LaneIndex + 1);
                        break;
                    case SwipeDirection.Up:
                        TryJump();
                        break;
                    case SwipeDirection.Down:
                        TrySlide();
                        break;
                }
            }
        }

        void TryJump()
        {
            if (!IsGrounded) return;
            verticalVelocity = Settings.jumpVelocity;
            IsSliding = false;
            slideTimer = 0f;
            FeetHeight = 0.001f;
            if (Game.Audio != null) Game.Audio.PlayJump();
        }

        void TrySlide()
        {
            if (!IsGrounded)
            {
                verticalVelocity = Mathf.Min(verticalVelocity, -Settings.jumpVelocity * 1.5f);
                return;
            }

            IsSliding = true;
            slideTimer = Settings.slideDuration;
        }

        void AdvanceForward()
        {
            float step = Game.Speed * Time.deltaTime;
            Vector3 position = transform.position;
            position.z += step;
            transform.position = position;
            Game.AddDistance(step);
        }

        void SimulateVertical()
        {
            if (JetpackActive)
            {
                FeetHeight = Mathf.MoveTowards(FeetHeight, Settings.jetpackHeight, 9f * Time.deltaTime);
                verticalVelocity = 0f;
                return;
            }

            if (FeetHeight <= 0f && verticalVelocity <= 0f)
            {
                FeetHeight = 0f;
                verticalVelocity = 0f;
                return;
            }

            verticalVelocity += Settings.gravity * Time.deltaTime;
            FeetHeight += verticalVelocity * Time.deltaTime;

            if (FeetHeight <= 0f)
            {
                bool wasFalling = verticalVelocity < -6f;
                FeetHeight = 0f;
                verticalVelocity = 0f;
                if (wasFalling && Game.Audio != null) Game.Audio.PlayLand();
            }
        }

        void SimulateSlide()
        {
            if (!IsSliding) return;

            slideTimer -= Time.deltaTime;
            if (slideTimer <= 0f || !IsGrounded) IsSliding = false;
        }

        void UpdateLanePosition()
        {
            float targetX = Settings.LaneX(LaneIndex);
            laneX = Mathf.SmoothDamp(laneX, targetX, ref laneVelocity, Settings.laneChangeDuration, Mathf.Infinity, Time.deltaTime);
            Vector3 position = transform.position;
            position.x = laneX;
            transform.position = position;
        }

        /// <summary>The runner's collision box in world space, used by the track generator.</summary>
        public Bounds GetCollisionBounds()
        {
            float height = CurrentHeight;
            Vector3 center = new Vector3(transform.position.x, FeetHeight + height * 0.5f, transform.position.z);
            return new Bounds(center, new Vector3(Settings.playerWidth, height, Settings.playerDepth));
        }

        /// <summary>Called by the track generator when a hazard box intersects the runner.</summary>
        public void HitHazard()
        {
            Die();
        }

        void Die()
        {
            if (IsDead) return;

            IsDead = true;
            IsSliding = false;
            verticalVelocity = 5f;
            if (Game.Audio != null) Game.Audio.PlayCrash();
            Game.EndRun();
        }

        public float DeathTimer { get { return deathTimer; } }

        public Vector3 FocusPoint
        {
            get { return new Vector3(transform.position.x, FeetHeight + CurrentHeight * 0.5f, transform.position.z); }
        }

        void OnDrawGizmosSelected()
        {
            if (Settings == null) return;
            float height = CurrentHeight;
            Vector3 center = new Vector3(transform.position.x, FeetHeight + height * 0.5f, transform.position.z);
            Vector3 halfExtents = new Vector3(Settings.playerWidth * 0.5f, height * 0.5f, Settings.playerDepth * 0.5f);
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(center, halfExtents * 2f);
        }
    }
}
