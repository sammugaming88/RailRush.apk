using UnityEngine;

namespace RailRush.Core
{
    /// <summary>
    /// Single source of truth for every tunable number. Plain C# class so the
    /// project runs without authored assets; a designer-facing ScriptableObject
    /// wrapper can be added later without touching call sites.
    /// </summary>
    [System.Serializable]
    public class GameSettings
    {
        [Header("Lanes")]
        public float laneWidth = 2.4f;
        public float laneChangeDuration = 0.14f;

        [Header("Speed / difficulty")]
        public float startSpeed = 14f;
        public float maxSpeed = 30f;
        public float speedRampPerSecond = 0.38f;
        public float rampDelay = 4f;

        [Header("Jump / slide")]
        public float gravity = -44f;
        public float jumpVelocity = 13f;
        public float slideDuration = 0.7f;
        public float standHeight = 1.8f;
        public float slideHeight = 0.85f;
        public float playerWidth = 0.6f;
        public float playerDepth = 0.6f;

        [Header("World streaming")]
        public float chunkLength = 32f;
        public int chunkPoolSize = 10;
        public float recycleBehind = 20f;
        public float safeStartDistance = 70f;

        [Header("Power-ups")]
        public float magnetDuration = 8f;
        public float jetpackDuration = 5.5f;
        public float multiplierDuration = 10f;
        public float jetpackHeight = 3.4f;
        public float magnetRadius = 16f;
        public float powerUpSpawnChance = 0.22f;

        [Header("Trains")]
        public float oncomingTrainSpeed = 16f;
        public float trainChance = 0.22f;

        [Header("Scoring")]
        public float scorePerMetre = 1f;
        public int coinValue = 1;

        public int LaneCount { get { return 3; } }

        public float LaneX(int laneIndex)
        {
            return (laneIndex - 1) * laneWidth;
        }

        public float DifficultyAt(float speed)
        {
            if (maxSpeed <= startSpeed) return 1f;
            return Mathf.Clamp01((speed - startSpeed) / (maxSpeed - startSpeed));
        }
    }
}
