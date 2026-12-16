namespace RailRush.Core
{
    public enum PowerUpType
    {
        None = 0,
        Magnet = 1,
        Jetpack = 2,
        ScoreMultiplier = 3
    }

    public struct RunResult
    {
        public int score;
        public int coins;
        public int distance;
        public bool newBest;
        public int missionReward;
    }
}
