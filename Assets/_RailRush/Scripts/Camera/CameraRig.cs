using UnityEngine;
using RailRush.Core;
using RailRush.Player;

namespace RailRush.CameraSystem
{
    /// <summary>
    /// Third-person chase camera. It follows the runner with a damped offset,
    /// trails the lane change slightly, widens the field of view as speed rises
    /// and shakes on impact. Uses unscaled time so it still settles while paused.
    /// </summary>
    public class CameraRig : MonoBehaviour
    {
        public Transform Target;
        public PlayerController Player;
        public UnityEngine.Camera Camera;

        public Vector3 offset = new Vector3(0f, 3.35f, -6.4f);
        public float laneFollowFactor = 0.62f;
        public float lookAhead = 8f;
        public float followSmoothTime = 0.09f;
        public float rotationSharpness = 9f;

        public float baseFov = 60f;
        public float maxFov = 76f;
        public Vector3 menuOffset = new Vector3(0f, 4.4f, -9.5f);

        Vector3 velocity;
        float shakeTime;
        float shakeStrength;

        public void Initialize(Transform target, PlayerController player, UnityEngine.Camera camera)
        {
            Target = target;
            Player = player;
            Camera = camera;
            if (Camera != null) Camera.fieldOfView = baseFov;
            Snap();
        }

        /// <summary>Jumps straight to the target pose (used on start and after a retry).</summary>
        public void Snap()
        {
            if (Target == null) return;
            transform.position = DesiredPosition();
            transform.rotation = DesiredRotation();
            velocity = Vector3.zero;
        }

        public void Shake(float strength, float duration)
        {
            shakeStrength = Mathf.Max(shakeStrength, strength);
            shakeTime = Mathf.Max(shakeTime, duration);
        }

        Vector3 DesiredPosition()
        {
            Vector3 position = Target.position;
            Vector3 currentOffset = offset;

            RailRush.Core.GameManager game = RailRush.Core.GameManager.Instance;
            if (game != null && (game.State == RailRush.Core.GameState.Menu || game.State == RailRush.Core.GameState.Boot))
            {
                currentOffset = menuOffset;
            }

            return new Vector3(position.x * laneFollowFactor, 0f, position.z) + currentOffset;
        }

        Quaternion DesiredRotation()
        {
            float feet = Player != null ? Player.FeetHeight : 0f;
            Vector3 focus = new Vector3(Target.position.x * laneFollowFactor, 1.5f + feet * 0.7f, Target.position.z + lookAhead);
            Vector3 direction = focus - transform.position;
            if (direction.sqrMagnitude < 0.0001f) return transform.rotation;
            return Quaternion.LookRotation(direction, Vector3.up);
        }

        void LateUpdate()
        {
            if (Target == null) return;

            float dt = Time.unscaledDeltaTime;

            transform.position = Vector3.SmoothDamp(transform.position, DesiredPosition(), ref velocity, followSmoothTime, Mathf.Infinity, dt);
            transform.rotation = Quaternion.Slerp(transform.rotation, DesiredRotation(), 1f - Mathf.Exp(-rotationSharpness * dt));

            if (Camera != null)
            {
                float speed = Player != null ? Player.Speed : 0f;
                float t = Mathf.InverseLerp(12f, 27f, speed);
                Camera.fieldOfView = Mathf.Lerp(Camera.fieldOfView, Mathf.Lerp(baseFov, maxFov, t), 1f - Mathf.Exp(-3f * dt));
            }

            if (shakeTime > 0f)
            {
                shakeTime -= dt;
                float falloff = Mathf.Clamp01(shakeTime * 3f);
                Vector3 shakeOffset = Random.insideUnitSphere * (shakeStrength * falloff);
                transform.position += new Vector3(shakeOffset.x, shakeOffset.y, 0f) * 0.35f;
                if (shakeTime <= 0f) shakeStrength = 0f;
            }
        }
    }
}
