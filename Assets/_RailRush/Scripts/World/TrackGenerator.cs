using System.Collections.Generic;
using UnityEngine;
using RailRush.Core;

namespace RailRush.World
{
    /// <summary>
    /// Endless streaming. A ring of chunks is recycled ahead of the player while
    /// hazards, coins and power-ups come from pools, so a ten minute run allocates
    /// nothing new. Content is laid out in 8 m bands with at most two blocked lanes,
    /// and a second blocked lane is always a jumpable barrier, so every band has an
    /// answer. Oncoming trains reserve their whole lane for the chunk they appear in.
    /// </summary>
    public class TrackGenerator : MonoBehaviour
    {
        const int BandsPerChunk = 4;
        const int CoinsPerLine = 6;
        const float CoinSpacing = 1.7f;
        const float CoinHeight = 1f;
        const float PowerUpHeight = 1.35f;

        GameSettings settings;
        Transform player;
        RailRush.Player.PlayerController playerController;
        TrackChunk[] chunks;
        float nextZ;

        Transform poolRoot;
        readonly Dictionary<HazardType, SimplePool<Hazard>> hazardPools = new Dictionary<HazardType, SimplePool<Hazard>>();
        SimplePool<CoinPickup> coinPool;
        SimplePool<PowerUpPickup> powerUpPool;
        readonly List<Hazard> movingTrains = new List<Hazard>();

        public void Initialize(GameSettings gameSettings, RailRush.Player.PlayerController runner)
        {
            settings = gameSettings;
            playerController = runner;
            player = runner != null ? runner.transform : null;

            poolRoot = new GameObject("Pools").transform;
            poolRoot.SetParent(transform, false);

            for (int i = 0; i < 5; i++)
            {
                HazardType type = (HazardType)i;
                hazardPools[type] = new SimplePool<Hazard>(() => Hazard.Create(poolRoot, type), poolRoot, type == HazardType.OncomingTrain ? 2 : 4);
            }

            coinPool = new SimplePool<CoinPickup>(() => CoinPickup.Create(poolRoot), poolRoot, 48);
            powerUpPool = new SimplePool<PowerUpPickup>(() => PowerUpPickup.Create(poolRoot), poolRoot, 3);

            chunks = new TrackChunk[Mathf.Max(4, settings.chunkPoolSize)];
            for (int i = 0; i < chunks.Length; i++)
            {
                GameObject go = new GameObject("Chunk_" + i);
                go.transform.SetParent(transform, false);

                TrackChunk chunk = go.AddComponent<TrackChunk>();
                chunk.Build(settings, PickStyle(i), 1013 + i * 7919);
                chunk.transform.position = new Vector3(0f, 0f, i * settings.chunkLength);

                chunks[i] = chunk;
                SpawnContent(chunk);
            }

            nextZ = chunks.Length * settings.chunkLength;
        }

        public void ResetTrack()
        {
            if (chunks == null) return;

            for (int i = 0; i < movingTrains.Count; i++)
            {
                hazardPools[HazardType.OncomingTrain].Release(movingTrains[i]);
            }
            movingTrains.Clear();

            for (int i = 0; i < chunks.Length; i++)
            {
                TrackChunk chunk = chunks[i];
                ClearContent(chunk);
                chunk.transform.position = new Vector3(0f, 0f, i * settings.chunkLength);
                chunk.RandomizeScenery(1013 + i * 7919);
                SpawnContent(chunk);
            }
            nextZ = chunks.Length * settings.chunkLength;
        }

        void Update()
        {
            if (player == null || chunks == null) return;

            GameManager game = GameManager.Instance;
            if (game == null || game.State != GameState.Running) return;

            RecycleCollectedPickups();

            float recycleLine = player.position.z - settings.recycleBehind;

            for (int i = 0; i < chunks.Length; i++)
            {
                TrackChunk chunk = chunks[i];
                if (chunk.EndZ >= recycleLine) continue;

                ClearContent(chunk);
                chunk.transform.position = new Vector3(0f, 0f, nextZ);
                nextZ += settings.chunkLength;
                chunk.RandomizeScenery(Random.Range(int.MinValue, int.MaxValue));
                SpawnContent(chunk);
            }

            UpdateTrains(game);
            CheckOverlaps();
        }

        /// <summary>
        /// Pure-geometry collision: the runner's box is tested against each live
        /// item's world bounds. No Rigidbody, no trigger callbacks and no physics
        /// query, so it behaves the same on every Unity version and device.
        /// </summary>
        void CheckOverlaps()
        {
            if (playerController == null || playerController.IsDead) return;

            Bounds runner = playerController.GetCollisionBounds();
            bool immune = playerController.JetpackActive;

            for (int c = 0; c < chunks.Length; c++)
            {
                TrackChunk chunk = chunks[c];
                if (runner.max.z < chunk.StartZ - 2f || runner.min.z > chunk.EndZ + 2f) continue;

                if (!immune)
                {
                    List<Hazard> hazards = chunk.Hazards;
                    for (int i = 0; i < hazards.Count; i++)
                    {
                        if (!hazards[i].WorldBounds.Intersects(runner)) continue;
                        playerController.HitHazard();
                        return;
                    }
                }

                List<CoinPickup> coins = chunk.Coins;
                for (int i = 0; i < coins.Count; i++)
                {
                    if (coins[i].WorldBounds.Intersects(runner)) coins[i].Collect();
                }

                List<PowerUpPickup> pickups = chunk.PowerUps;
                for (int i = 0; i < pickups.Count; i++)
                {
                    if (pickups[i].WorldBounds.Intersects(runner)) pickups[i].Collect();
                }
            }

            if (immune) return;

            for (int i = 0; i < movingTrains.Count; i++)
            {
                if (!movingTrains[i].WorldBounds.Intersects(runner)) continue;
                playerController.HitHazard();
                return;
            }
        }

        void UpdateTrains(GameManager game)
        {
            float playerZ = player.position.z;

            for (int i = movingTrains.Count - 1; i >= 0; i--)
            {
                Hazard train = movingTrains[i];
                Vector3 position = train.transform.position;
                position.z -= train.ApproachSpeed * Time.deltaTime;
                train.transform.position = position;

                if (!train.DodgedCounted && position.z < playerZ - 6f)
                {
                    train.DodgedCounted = true;
                    game.ReportTrainDodged();
                }

                if (position.z < playerZ - 45f)
                {
                    hazardPools[HazardType.OncomingTrain].Release(train);
                    movingTrains.RemoveAt(i);
                }
            }

            for (int c = 0; c < chunks.Length; c++)
            {
                List<Hazard> hazards = chunks[c].Hazards;
                for (int i = 0; i < hazards.Count; i++)
                {
                    Hazard hazard = hazards[i];
                    if (!hazard.IsTrain || hazard.DodgedCounted) continue;
                    if (hazard.transform.position.z < playerZ - 6f)
                    {
                        hazard.DodgedCounted = true;
                        game.ReportTrainDodged();
                    }
                }
            }
        }

        void RecycleCollectedPickups()
        {
            for (int c = 0; c < chunks.Length; c++)
            {
                TrackChunk chunk = chunks[c];

                List<CoinPickup> coins = chunk.Coins;
                for (int i = coins.Count - 1; i >= 0; i--)
                {
                    if (!coins[i].Collected) continue;
                    coinPool.Release(coins[i]);
                    coins.RemoveAt(i);
                }

                List<PowerUpPickup> pickups = chunk.PowerUps;
                for (int i = pickups.Count - 1; i >= 0; i--)
                {
                    if (!pickups[i].Collected) continue;
                    powerUpPool.Release(pickups[i]);
                    pickups.RemoveAt(i);
                }
            }
        }

        void ClearContent(TrackChunk chunk)
        {
            for (int i = 0; i < chunk.Hazards.Count; i++)
            {
                Hazard hazard = chunk.Hazards[i];
                if (hazard.ApproachSpeed > 0f) continue;
                hazardPools[hazard.Type].Release(hazard);
            }
            chunk.Hazards.Clear();

            for (int i = 0; i < chunk.Coins.Count; i++) coinPool.Release(chunk.Coins[i]);
            chunk.Coins.Clear();

            for (int i = 0; i < chunk.PowerUps.Count; i++) powerUpPool.Release(chunk.PowerUps[i]);
            chunk.PowerUps.Clear();
        }

        // ------------------------------------------------------------------
        // Content layout
        // ------------------------------------------------------------------

        void SpawnContent(TrackChunk chunk)
        {
            float chunkStart = chunk.StartZ;
            if (chunk.EndZ < settings.safeStartDistance) return;

            float difficulty = GameManager.Instance != null ? GameManager.Instance.Difficulty : 0f;
            System.Random rng = new System.Random(Mathf.RoundToInt(chunkStart) * 31 + 7);

            float bandLength = chunk.Length / BandsPerChunk;
            int oncomingLane = SpawnOncomingTrain(chunk, rng, difficulty);
            bool powerUpPlaced = false;

            for (int band = 0; band < BandsPerChunk; band++)
            {
                float bandStart = chunkStart + band * bandLength;
                if (bandStart < settings.safeStartDistance) continue;

                bool[] used = new bool[3];

                int blocked = 1;
                if (difficulty > 0.7f && rng.NextDouble() < 0.28) blocked = 2;

                float hazardChance = Mathf.Lerp(0.4f, 0.95f, difficulty);

                if (rng.NextDouble() < hazardChance)
                {
                    for (int k = 0; k < blocked; k++)
                    {
                        int lane = rng.Next(0, 3);
                        int guard = 0;
                        while ((used[lane] || lane == oncomingLane) && guard++ < 6) lane = (lane + 1) % 3;
                        if (used[lane] || lane == oncomingLane) break;

                        used[lane] = true;
                        HazardType type = (k == 1) ? HazardType.Barrier : PickHazardType(rng, difficulty);
                        float z = bandStart + Range(rng, 1.5f, bandLength - 1.5f);
                        SpawnHazard(chunk, type, lane, z);
                    }
                }

                if (!powerUpPlaced && !used[0] && rng.NextDouble() < settings.powerUpSpawnChance)
                {
                    int lane = PickFreeLane(rng, used, oncomingLane);
                    if (lane >= 0)
                    {
                        PowerUpPickup pickup = powerUpPool.Get();
                        pickup.Place(new Vector3(settings.LaneX(lane), PowerUpHeight, bandStart + bandLength * 0.5f), PickPowerUp(rng));
                        chunk.PowerUps.Add(pickup);
                        powerUpPlaced = true;
                        used[lane] = true;
                    }
                }

                if (rng.NextDouble() < 0.8f)
                {
                    int lane = PickFreeLane(rng, used, oncomingLane);
                    if (lane >= 0)
                    {
                        float startZ = bandStart + Range(rng, 1.5f, bandLength - CoinsPerLine * CoinSpacing * 0.45f);
                        SpawnCoinLine(chunk, lane, startZ);
                    }
                }
            }
        }

        int SpawnOncomingTrain(TrackChunk chunk, System.Random rng, float difficulty)
        {
            if (difficulty < 0.3f) return -1;
            if (rng.NextDouble() > settings.trainChance * 0.55f) return -1;

            int lane = rng.Next(0, 3);
            Hazard train = hazardPools[HazardType.OncomingTrain].Get();
            train.ApproachSpeed = settings.oncomingTrainSpeed;
            train.DodgedCounted = false;
            train.Place(settings.LaneX(lane), chunk.EndZ + 45f);
            movingTrains.Add(train);
            return lane;
        }

        void SpawnHazard(TrackChunk chunk, HazardType type, int lane, float z)
        {
            Hazard hazard = hazardPools[type].Get();
            hazard.ApproachSpeed = 0f;
            hazard.DodgedCounted = false;
            hazard.Place(settings.LaneX(lane), z);
            chunk.Hazards.Add(hazard);
        }

        void SpawnCoinLine(TrackChunk chunk, int lane, float startZ)
        {
            float laneX = settings.LaneX(lane);
            for (int i = 0; i < CoinsPerLine; i++)
            {
                CoinPickup coin = coinPool.Get();
                coin.Place(new Vector3(laneX, CoinHeight, startZ + i * CoinSpacing));
                chunk.Coins.Add(coin);
            }
        }

        static int PickFreeLane(System.Random rng, bool[] used, int blockedLane)
        {
            int start = rng.Next(0, 3);
            for (int i = 0; i < 3; i++)
            {
                int lane = (start + i) % 3;
                if (!used[lane] && lane != blockedLane) return lane;
            }
            return -1;
        }

        static PowerUpType PickPowerUp(System.Random rng)
        {
            double roll = rng.NextDouble();
            if (roll < 0.42) return PowerUpType.Magnet;
            if (roll < 0.74) return PowerUpType.ScoreMultiplier;
            return PowerUpType.Jetpack;
        }

        static HazardType PickHazardType(System.Random rng, float difficulty)
        {
            double roll = rng.NextDouble();
            if (roll < 0.40) return HazardType.Barrier;
            if (roll < 0.72) return HazardType.OverheadBar;
            if (difficulty < 0.25 || roll < 0.88) return HazardType.Blocker;
            return HazardType.Train;
        }

        static ChunkStyle PickStyle(int index)
        {
            int roll = Mathf.Abs((index * 37) % 100);
            if (roll < 52) return ChunkStyle.OpenYard;
            if (roll < 78) return ChunkStyle.Station;
            return ChunkStyle.Tunnel;
        }

        static float Range(System.Random rng, float min, float max)
        {
            return min + (float)rng.NextDouble() * (max - min);
        }
    }
}
