using System;
using UnityEngine;

namespace RailRush.Core
{
    /// <summary>
    /// Owns the run state machine, speed ramp, score, coins, missions and save
    /// commit. Everything else observes it through events, which keeps gameplay,
    /// UI and audio decoupled.
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public partial class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public GameSettings Settings { get; private set; }
        public SaveData Save { get; private set; }
        public GameState State { get; private set; }
        public MissionSystem Missions { get; private set; }
        public PowerUpController PowerUps { get; set; }
        public AudioService Audio { get; set; }

        public event Action<GameState> StateChanged;
        public event Action<int> ScoreChanged;
        public event Action<int> CoinsChanged;
        public event Action<RunResult> RunEnded;

        public int Coins { get { return Save != null ? Save.coins : 0; } }
        public int RunCoins { get { return runCoins; } }
        public float Distance { get { return distance; } }
        public float Speed { get { return speed; } }
        public float RunTime { get { return runTime; } }
        public int Multiplier { get { return PowerUps != null && PowerUps.MultiplierActive ? 2 : 1; } }
        public int Score { get { return Mathf.FloorToInt(distance * Settings.scorePerMetre) + runCoins * Settings.coinValue; } }
        public float Difficulty { get { return Settings.DifficultyAt(speed); } }
        public int CharacterCount { get { return CharacterCatalog.Count; } }

        float distance;
        float speed;
        float runTime;
        int runCoins;
        int lastReportedScore = -1;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            Settings = new GameSettings();
            Save = SaveSystem.Load();
            Save.EnsureValid(CharacterCatalog.Count);

            Missions = new MissionSystem();
            Missions.Initialize(Save);
            Missions.MissionCompleted += OnMissionCompleted;

            SetState(GameState.Boot);
        }

        void Update()
        {
            if (State != GameState.Running) return;

            runTime += Time.deltaTime;

            if (runTime > Settings.rampDelay)
            {
                speed = Mathf.Min(Settings.maxSpeed, speed + Settings.speedRampPerSecond * Time.deltaTime);
            }

            int score = Score;
            if (score != lastReportedScore)
            {
                lastReportedScore = score;
                if (ScoreChanged != null) ScoreChanged(score);
            }
        }

        // ------------------------------------------------------------------
        // Run lifecycle
        // ------------------------------------------------------------------

        public void StartRun()
        {
            distance = 0f;
            runCoins = 0;
            runTime = 0f;
            speed = Settings.startSpeed;
            lastReportedScore = -1;
            if (PowerUps != null) PowerUps.ResetAll();
            SetState(GameState.Running);
        }

        public void PauseRun()
        {
            if (State != GameState.Running) return;
            SetState(GameState.Paused);
            Time.timeScale = 0f;
        }

        public void ResumeRun()
        {
            if (State != GameState.Paused) return;
            Time.timeScale = 1f;
            SetState(GameState.Running);
        }

        public void EndRun()
        {
            if (State != GameState.Running) return;

            Time.timeScale = 1f;

            int score = Score;
            int distanceMetres = Mathf.FloorToInt(distance);

            RunResult result = new RunResult();
            result.score = score;
            result.coins = runCoins;
            result.distance = distanceMetres;
            result.newBest = score > Save.highScore;
            result.missionReward = missionRewardThisRun;

            Save.coins += runCoins;
            Save.totalCoinsEarned += runCoins;
            Save.runsPlayed++;
            if (result.newBest) Save.highScore = score;
            if (distanceMetres > Save.bestDistance) Save.bestDistance = distanceMetres;

            Missions.SaveInto(Save);
            SaveSystem.Save(Save);

            if (CoinsChanged != null) CoinsChanged(Save.coins);
            SetState(GameState.GameOver);
            if (RunEnded != null) RunEnded(result);
        }

        public void ReturnToMenu()
        {
            Time.timeScale = 1f;
            SetState(GameState.Menu);
        }

        public void AddDistance(float metres)
        {
            if (State != GameState.Running || metres <= 0f) return;
            distance += metres * Multiplier;
            if (Missions != null) Missions.Report(MissionEvent.Distance, Mathf.FloorToInt(metres));
        }

        public void AddCoin(int amount)
        {
            if (State != GameState.Running || amount <= 0) return;
            runCoins += amount;
            if (Missions != null) Missions.Report(MissionEvent.Coins, amount);
            if (CoinsChanged != null) CoinsChanged(Save.coins + runCoins);
        }

        public void ReportPowerUpUsed()
        {
            if (Missions != null) Missions.Report(MissionEvent.PowerUps, 1);
        }

        public void ReportTrainDodged()
        {
            if (Missions != null) Missions.Report(MissionEvent.Trains, 1);
        }

        public void SaveProfile()
        {
            if (Save == null) return;
            Missions.SaveInto(Save);
            SaveSystem.Save(Save);
        }

        // ------------------------------------------------------------------
        // Missions and settings
        // ------------------------------------------------------------------

        int missionRewardThisRun;

        void OnMissionCompleted(MissionSlot slot)
        {
            if (slot == null || slot.Definition == null) return;

            int reward = slot.Definition.reward;
            Save.coins += reward;
            missionRewardThisRun += reward;

            if (CoinsChanged != null) CoinsChanged(Save.coins + runCoins);
            if (Audio != null) Audio.PlayMissionComplete();
        }

        public void RefreshMissions()
        {
            missionRewardThisRun = 0;
            if (Missions == null) return;
            Missions.RefreshCompleted();
            Missions.SaveInto(Save);
            SaveSystem.Save(Save);
        }

        public void ApplySettings()
        {
            if (Audio != null) Audio.ApplySettings(Save.sfxEnabled, Save.musicEnabled);

            bool high = Save.highQuality;
            QualitySettings.shadowDistance = high ? 70f : 34f;
            QualitySettings.shadows = high ? ShadowQuality.All : ShadowQuality.HardOnly;
            QualitySettings.antiAliasing = high ? 2 : 0;
        }

        public void ResetProfile()
        {
            SaveSystem.Delete();
            Save = new SaveData();
            Save.EnsureValid(CharacterCatalog.Count);
            Missions.Initialize(Save);
            Missions.SaveInto(Save);
            SaveSystem.Save(Save);
            if (CoinsChanged != null) CoinsChanged(Save.coins);
        }

        void SetState(GameState next)
        {
            if (State == next) return;
            State = next;
            if (StateChanged != null) StateChanged(next);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
        }
    }
}
