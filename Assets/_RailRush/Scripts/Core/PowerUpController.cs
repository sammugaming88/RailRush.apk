using System;
using UnityEngine;

namespace RailRush.Core
{
    /// <summary>
    /// Holds the three timed power-ups, drives their visuals and tells the player
    /// when to hover. Timers run on scaled time, so pausing freezes them.
    /// </summary>
    public class PowerUpController : MonoBehaviour
    {
        public GameManager Game;
        public RailRush.Player.PlayerController Player;

        public Transform JetpackVisual;
        public Transform FlameVisual;

        public event Action Changed;

        float magnetTime;
        float jetpackTime;
        float multiplierTime;
        float flamePhase;

        public bool MagnetActive { get { return magnetTime > 0f; } }
        public bool JetpackActive { get { return jetpackTime > 0f; } }
        public bool MultiplierActive { get { return multiplierTime > 0f; } }
        public int Multiplier { get { return MultiplierActive ? 2 : 1; } }

        public float Remaining(PowerUpType type)
        {
            switch (type)
            {
                case PowerUpType.Magnet: return magnetTime;
                case PowerUpType.Jetpack: return jetpackTime;
                case PowerUpType.ScoreMultiplier: return multiplierTime;
                default: return 0f;
            }
        }

        public float Fraction(PowerUpType type)
        {
            if (Game == null) return 0f;
            float duration = Duration(type);
            if (duration <= 0f) return 0f;
            return Mathf.Clamp01(Remaining(type) / duration);
        }

        float Duration(PowerUpType type)
        {
            switch (type)
            {
                case PowerUpType.Magnet: return Game.Settings.magnetDuration;
                case PowerUpType.Jetpack: return Game.Settings.jetpackDuration;
                case PowerUpType.ScoreMultiplier: return Game.Settings.multiplierDuration;
                default: return 1f;
            }
        }

        public void Initialize(GameManager game, RailRush.Player.PlayerController player, Transform jetpackVisual, Transform flameVisual)
        {
            Game = game;
            Player = player;
            JetpackVisual = jetpackVisual;
            FlameVisual = flameVisual;
            ResetAll();
        }

        public void ResetAll()
        {
            magnetTime = 0f;
            jetpackTime = 0f;
            multiplierTime = 0f;
            ApplyJetpack(false);
            UpdateVisuals();
            if (Changed != null) Changed();
        }

        public void Activate(PowerUpType type)
        {
            if (Game == null) return;

            switch (type)
            {
                case PowerUpType.Magnet:
                    magnetTime = Game.Settings.magnetDuration;
                    break;
                case PowerUpType.Jetpack:
                    jetpackTime = Game.Settings.jetpackDuration;
                    ApplyJetpack(true);
                    break;
                case PowerUpType.ScoreMultiplier:
                    multiplierTime = Game.Settings.multiplierDuration;
                    break;
                default:
                    return;
            }

            if (Game.Audio != null) Game.Audio.PlayPowerUp();
            Game.ReportPowerUpUsed();
            if (Changed != null) Changed();
        }

        void Update()
        {
            if (Game == null || Game.State != GameState.Running) return;

            bool changed = false;

            if (magnetTime > 0f)
            {
                magnetTime = Mathf.Max(0f, magnetTime - Time.deltaTime);
                changed = true;
            }

            if (multiplierTime > 0f)
            {
                multiplierTime = Mathf.Max(0f, multiplierTime - Time.deltaTime);
                changed = true;
            }

            if (jetpackTime > 0f)
            {
                jetpackTime = Mathf.Max(0f, jetpackTime - Time.deltaTime);
                if (jetpackTime <= 0f) ApplyJetpack(false);
                changed = true;
            }

            flamePhase += Time.deltaTime * 22f;
            UpdateVisuals();

            if (changed && Changed != null) Changed();
        }

        void ApplyJetpack(bool active)
        {
            if (Player != null) Player.SetJetpack(active);
            if (JetpackVisual != null) JetpackVisual.gameObject.SetActive(active);
        }

        void UpdateVisuals()
        {
            if (FlameVisual == null) return;
            if (!JetpackActive)
            {
                FlameVisual.gameObject.SetActive(false);
                return;
            }

            FlameVisual.gameObject.SetActive(true);
            float pulse = 0.8f + Mathf.Sin(flamePhase) * 0.2f;
            FlameVisual.localScale = new Vector3(0.34f * pulse, 0.34f * pulse, 0.55f * pulse);
        }
    }
}
