using UnityEngine;

namespace RailRush.Player
{
    /// <summary>
    /// Code-driven animation: a run cycle with opposed limbs and a speed-scaled
    /// stride, a tucked jump pose, a slide that tips the body forward, a jetpack
    /// pose with trailing legs, and a death tumble. No Animator, no clips.
    /// </summary>
    public class ProceduralRunAnimator : MonoBehaviour
    {
        public PlayerController Controller;
        public PlayerRig Rig;

        public float strideFrequency = 1.7f;
        public float legSwingDegrees = 52f;
        public float armSwingDegrees = 44f;
        public float bobHeight = 0.06f;
        public float slideAngle = 70f;
        public float slideLift = 0.45f;

        float phase;
        float tilt;
        float deathTilt;
        float idleTime;

        void LateUpdate()
        {
            if (Controller == null || Rig == null || Rig.VisualRoot == null) return;

            float dt = Time.deltaTime;
            float speed = Controller.Speed;
            bool running = Controller.Game != null && Controller.Game.State == RailRush.Core.GameState.Running;
            bool sliding = Controller.IsSliding;
            bool airborne = !Controller.IsGrounded && !Controller.JetpackActive;
            bool jetpack = Controller.JetpackActive;
            bool dead = Controller.IsDead;

            if (running && !sliding && !dead)
            {
                phase += dt * strideFrequency * Mathf.Max(0.7f, speed / 13f);
            }
            else if (!running)
            {
                idleTime += dt;
                phase = Mathf.Lerp(phase, Mathf.Round(phase / Mathf.PI) * Mathf.PI, dt * 5f);
            }

            float swing = Mathf.Sin(phase);
            float amplitude = (running && !sliding && !jetpack && !dead) ? 1f : 0f;

            float legSwing = swing * legSwingDegrees * amplitude;
            float armSwing = swing * armSwingDegrees * amplitude;

            if (airborne && !dead)
            {
                legSwing = 26f;
                armSwing = -58f;
            }

            if (jetpack && !dead)
            {
                legSwing = -22f + Mathf.Sin(idleTime * 4f) * 6f;
                armSwing = -72f;
            }

            if (Rig.LeftLeg != null) Rig.LeftLeg.localRotation = Quaternion.Euler(legSwing, 0f, 0f);
            if (Rig.RightLeg != null) Rig.RightLeg.localRotation = Quaternion.Euler(-legSwing, 0f, 0f);
            if (Rig.LeftArm != null) Rig.LeftArm.localRotation = Quaternion.Euler(armSwing, 0f, -8f);
            if (Rig.RightArm != null) Rig.RightArm.localRotation = Quaternion.Euler(-armSwing, 0f, 8f);

            if (Rig.Torso != null)
            {
                float lean = running ? Mathf.Lerp(5f, 16f, Mathf.InverseLerp(13f, 30f, speed)) : 0f;
                if (jetpack) lean = -6f;
                float breath = running ? 0f : Mathf.Sin(idleTime * 2.2f) * 1.6f;
                Rig.Torso.localRotation = Quaternion.Euler(lean + breath, 0f, 0f);
            }

            float targetTilt = sliding ? slideAngle : 0f;
            tilt = Mathf.Lerp(tilt, targetTilt, dt * 15f);

            if (dead)
            {
                deathTilt = Mathf.Min(96f, deathTilt + 340f * dt);
            }
            else
            {
                deathTilt = Mathf.Lerp(deathTilt, 0f, dt * 10f);
            }

            float bob = (running && !sliding && !jetpack) ? Mathf.Abs(Mathf.Sin(phase)) * bobHeight : 0f;
            float lift = Mathf.Sin(tilt * Mathf.Deg2Rad) * slideLift;

            Vector3 localPosition = new Vector3(0f, Controller.FeetHeight + bob + lift, 0f);
            Rig.VisualRoot.localPosition = Vector3.Lerp(Rig.VisualRoot.localPosition, localPosition, dt * 22f);
            Rig.VisualRoot.localRotation = Quaternion.Euler(tilt + deathTilt, 0f, dead ? deathTilt * 0.25f : 0f);
        }
    }
}
