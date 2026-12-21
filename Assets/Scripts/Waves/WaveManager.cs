using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using DungeonSurvivor.Enemies;
using DungeonSurvivor.Core;

namespace DungeonSurvivor.Waves
{
    public class WaveManager : MonoBehaviour
    {
        [SerializeField] private WaveManagerConfig config;

        [Header("Run layout")]
        [SerializeField] private RunLayout runLayout;

        [SerializeField] private RunLayout demoLayout;

        [Header("Enemies")]
        [SerializeField] private Enemy goblinPrefab;
        [SerializeField] private Enemy archerPrefab;
        [SerializeField] private Enemy assassinPrefab;

        [SerializeField] private Transform spawnCenter;

        private readonly List<Transform> availablePoints = new List<Transform>();
        private Transform playerTransform;
        private EssenceWallet playerWallet;

        private readonly List<RoomArea> roomAreas = new List<RoomArea>();
        private RunLayout layout;
        private int roomCount;

        public event Action<int> OnWaveStarted;
        public event Action<int> OnWaveCleared;
        public event Action OnAllWavesCleared;

        public event Action<Enemy> OnBossSpawned;

        public event Action<int> OnRoomCleared;

        public event Action<int> OnRoomEntered;

        private int currentRoomIndex;
        private int currentWaveIndex = -1;
        private int aliveCount;
        private bool waitingForNextRoom;

        private bool isShopTimerActive;
        private float shopTimer;
        private int enemiesKilled;

        private WaveDefinition[] Waves =>
            layout != null && currentRoomIndex < layout.rooms.Length
                ? layout.rooms[currentRoomIndex].waves
                : Array.Empty<WaveDefinition>();

        private RoomArea CurrentArea => currentRoomIndex < roomAreas.Count ? roomAreas[currentRoomIndex] : null;

        public int CurrentWaveNumber => Mathf.Clamp(currentWaveIndex + 1, 1, Mathf.Max(1, Waves.Length));
        public int TotalWaves => Waves.Length;
        public int EnemiesRemaining => aliveCount;
        public int CurrentRoomNumber => currentRoomIndex + 1;
        public int TotalRooms => roomCount;
        public bool IsWaitingForNextRoom => waitingForNextRoom;

        public bool IsShopTimerActive => isShopTimerActive;
        public float ShopTimeRemaining => isShopTimerActive ? Mathf.Max(0f, shopTimer) : 0f;

        public int EnemiesKilled => enemiesKilled;

        public bool IsBossWave => currentWaveIndex >= 0 && currentWaveIndex < Waves.Length
            && Waves[currentWaveIndex].boss != null;

        public Enemy NextBoss => currentWaveIndex + 1 < Waves.Length
            ? Waves[currentWaveIndex + 1].boss
            : null;

        private void Start()
        {
            GameObject playerGo = GameObject.FindWithTag("Player");
            playerTransform = playerGo != null ? playerGo.transform : null;
            playerWallet = playerGo != null ? playerGo.GetComponent<EssenceWallet>() : null;

            layout = RunLayoutSelection.DemoMode && demoLayout != null ? demoLayout : runLayout;
            if (layout == null || layout.rooms.Length == 0)
            {
                Debug.LogError("WaveManager has no Run Layout (or it has no rooms) - no waves will spawn.", this);
                return;
            }

            FindRooms();
            StartNextWave();
        }

        private void FindRooms()
        {
            roomAreas.Clear();
            roomAreas.AddRange(FindObjectsByType<RoomArea>(FindObjectsSortMode.None));

            roomAreas.Sort((a, b) => a.RoomNumber.CompareTo(b.RoomNumber));

            roomCount = layout.rooms.Length;
            int roomsInScene = Mathf.Max(1, roomAreas.Count);
            if (roomsInScene < roomCount)
            {
                Debug.LogWarning("Run layout '" + layout.name + "' has " + roomCount + " rooms but the scene only has "
                    + roomsInScene + " - the run ends after room " + roomsInScene + ".", this);
                roomCount = roomsInScene;
            }

            foreach (RoomArea area in roomAreas)
            {
                SetDoor(area.EntryDoor, false);
                SetDoor(area.ExitDoor, false);
            }
        }

        private void Update()
        {
            TickShopTimer(Time.deltaTime);

            if (waitingForNextRoom)
            {
                CheckNextRoomEntered();
            }
        }

        public void SkipShopTimer()
        {
            if (isShopTimerActive && shopTimer > config.skipZoneSecondsLeft)
            {
                shopTimer = config.skipZoneSecondsLeft;
            }
        }

        public bool CanSkipShopTimer => isShopTimerActive && shopTimer > config.skipZoneSecondsLeft;

        private void TickShopTimer(float deltaTime)
        {
            if (!isShopTimerActive)
            {
                return;
            }

            shopTimer -= deltaTime;
            if (shopTimer <= 0f)
            {
                isShopTimerActive = false;
                StartNextWave();
            }
        }

        private void StartNextWave()
        {
            currentWaveIndex++;

            if (currentWaveIndex >= Waves.Length)
            {
                return;
            }

            WaveDefinition wave = Waves[currentWaveIndex];
            aliveCount = 0;
            availablePoints.Clear();

            SpawnEnemies(goblinPrefab, wave.goblinCount);
            SpawnEnemies(archerPrefab, wave.archerCount);
            SpawnEnemies(assassinPrefab, wave.assassinCount);

            if (wave.boss != null)
            {
                Enemy boss = SpawnEnemy(wave.boss, PickBossSpawnPoint());
                OnBossSpawned?.Invoke(boss);
            }

            OnWaveStarted?.Invoke(currentWaveIndex + 1);
        }

        private void SpawnEnemies(Enemy prefab, int count)
        {
            if (prefab == null)
            {
                return;
            }

            for (int i = 0; i < count; i++)
            {
                SpawnEnemy(prefab, null);
            }
        }

        private Enemy SpawnEnemy(Enemy prefab, Transform at)
        {
            Vector3 spawnPosition;
            if (at != null)
            {
                spawnPosition = NavMesh.SamplePosition(at.position, out NavMeshHit hit, 2f, NavMesh.AllAreas)
                    ? hit.position
                    : at.position;
            }
            else
            {
                spawnPosition = CurrentSpawnPoints.Length > 0
                    ? TakeSpawnPoint()
                    : GetRandomSpawnPosition();
            }

            Quaternion facing = Quaternion.identity;
            if (playerTransform != null)
            {
                Vector3 toPlayer = playerTransform.position - spawnPosition;
                toPlayer.y = 0f;
                if (toPlayer.sqrMagnitude > 0.01f)
                {
                    facing = Quaternion.LookRotation(toPlayer);
                }
            }

            Enemy enemy = Instantiate(prefab, spawnPosition, facing);

            int roomsAfterFirst = currentRoomIndex;
            float health = 1f + config.healthPerRoom * roomsAfterFirst;
            float damage = 1f + config.damagePerRoom * roomsAfterFirst;

            if (enemy is Boss && layout != null && currentRoomIndex < layout.rooms.Length)
            {
                health *= layout.rooms[currentRoomIndex].bossHealthMultiplier;
                damage *= layout.rooms[currentRoomIndex].bossDamageMultiplier;
            }

            enemy.ApplyRoomScaling(health, damage);
            aliveCount++;

            enemy.OnDeath += HandleEnemyDeath;
            return enemy;
        }

        private void HandleEnemyDeath(Enemy enemy)
        {
            enemy.OnDeath -= HandleEnemyDeath;
            aliveCount--;
            enemiesKilled++;

            if (aliveCount > 0)
            {
                return;
            }

            bool lastWaveOfRoom = currentWaveIndex >= Waves.Length - 1;

            if (lastWaveOfRoom && currentRoomIndex >= roomCount - 1)
            {
                OnAllWavesCleared?.Invoke();
                return;
            }

            int bonus = NextBoss != null
                ? Mathf.RoundToInt(config.waveClearBonus * config.bossPrepBonusMultiplier)
                : config.waveClearBonus;
            playerWallet?.AddEssence(bonus);

            OnWaveCleared?.Invoke(currentWaveIndex + 1);

            if (lastWaveOfRoom)
            {
                OpenWayForward();
            }
            else
            {
                shopTimer = config.shopTimerDuration;
                isShopTimerActive = true;
            }
        }

        private void OpenWayForward()
        {
            waitingForNextRoom = true;
            SetDoor(CurrentArea.ExitDoor, true);
            SetDoor(roomAreas[currentRoomIndex + 1].EntryDoor, true);
            OnRoomCleared?.Invoke(CurrentRoomNumber);
        }

        private void CheckNextRoomEntered()
        {
            RoomArea next = roomAreas[currentRoomIndex + 1];
            if (playerTransform == null || !next.Contains(playerTransform.position))
            {
                return;
            }

            waitingForNextRoom = false;
            SetDoor(CurrentArea.ExitDoor, false);
            SetDoor(next.EntryDoor, false);

            currentRoomIndex++;
            currentWaveIndex = -1;
            OnRoomEntered?.Invoke(CurrentRoomNumber);

            shopTimer = config.roomStartDelay;
            isShopTimerActive = true;
        }

        private static void SetDoor(RoomDoor door, bool open)
        {
            if (door == null)
            {
                return;
            }

            if (open)
            {
                door.Open();
            }
            else
            {
                door.Close();
            }
        }

        private Transform[] CurrentSpawnPoints => CurrentArea != null ? CurrentArea.SpawnPoints : Array.Empty<Transform>();

        private Vector3 TakeSpawnPoint()
        {
            if (availablePoints.Count == 0)
            {
                FillAvailablePoints();
            }

            int index = UnityEngine.Random.Range(0, availablePoints.Count);
            Vector3 position = availablePoints[index].position;
            availablePoints.RemoveAt(index);

            return NavMesh.SamplePosition(position, out NavMeshHit hit, 2f, NavMesh.AllAreas)
                ? hit.position
                : position;
        }

        private void FillAvailablePoints()
        {
            Transform[] spawnPoints = CurrentSpawnPoints;
            Transform furthest = spawnPoints[0];

            foreach (Transform point in spawnPoints)
            {
                float distance = DistanceToPlayer(point);
                if (distance >= config.minSpawnDistance && distance <= config.maxSpawnDistance)
                {
                    availablePoints.Add(point);
                }

                if (distance > DistanceToPlayer(furthest))
                {
                    furthest = point;
                }
            }

            if (availablePoints.Count == 0)
            {
                availablePoints.Add(furthest);
            }
        }

        private Transform PickBossSpawnPoint()
        {
            if (CurrentArea == null)
            {
                return null;
            }

            Transform best = null;
            float bestError = float.MaxValue;
            foreach (Transform point in CurrentArea.BossSpawnPoints)
            {
                if (point == null)
                {
                    continue;
                }

                float error = Mathf.Abs(DistanceToPlayer(point) - config.bossSpawnDistance);
                if (error < bestError)
                {
                    bestError = error;
                    best = point;
                }
            }
            return best;
        }

        private float DistanceToPlayer(Transform point)
        {
            return playerTransform != null
                ? Vector3.Distance(point.position, playerTransform.position)
                : 0f;
        }

        private Vector3 GetRandomSpawnPosition()
        {
            Vector3 center = spawnCenter != null ? spawnCenter.position : transform.position;

            const int maxAttempts = 10;
            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                Vector2 offset = UnityEngine.Random.insideUnitCircle * config.spawnRadius;
                Vector3 candidate = center + new Vector3(offset.x, 0f, offset.y);

                if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2f, NavMesh.AllAreas))
                {
                    return hit.position;
                }
            }

            return center;
        }
    }
}
