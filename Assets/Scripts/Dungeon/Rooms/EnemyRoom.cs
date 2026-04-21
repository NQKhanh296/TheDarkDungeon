using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Assets.Scripts
{
    public class EnemyRoom: RoomBase
    {
        [Header("Enemies (later)")]
        [SerializeField] private int minEnemies = 1;
        [SerializeField] private int maxEnemies = 3;

        [Tooltip("Optional spawn points. If empty, spawn will be random inside bounds later.")]
        [SerializeField] private Transform[] enemySpawnPoints;
        [SerializeField] private EnemySpawner[] enemySpawners;
        [SerializeField] private RandomEnemySpawner[] randomEnemySpawners;

        // runtime state from trigger
        private bool playerInside;
        private int enemyInsideCount;

        private void Start()
        {
            SpawnConfiguredEnemies();
        }

        // You’ll call this later when you have enemy prefabs
        public void SpawnEnemiesLater(GameObject[] enemyPrefabs, LayerMask decorationMask)
        {
            // intentionally empty for now (easy to fill later)
        }

        public void SpawnConfiguredEnemies()
        {
            if (enemySpawners == null || enemySpawners.Length == 0)
                enemySpawners = GetComponentsInChildren<EnemySpawner>(true);

            if (randomEnemySpawners == null || randomEnemySpawners.Length == 0)
                randomEnemySpawners = GetComponentsInChildren<RandomEnemySpawner>(true);

            for (int i = 0; i < enemySpawners.Length; i++)
            {
                if (enemySpawners[i] != null)
                    enemySpawners[i].SpawnEnemies();
            }

            for (int i = 0; i < randomEnemySpawners.Length; i++)
            {
                if (randomEnemySpawners[i] != null)
                    randomEnemySpawners[i].SpawnEnemy();
            }
        }

        public void SetPlayerInside(bool inside)
        {
            playerInside = inside;
            RefreshLockState();
        }

        public void SetEnemyInsideCount(int count)
        {
            enemyInsideCount = count;
            RefreshLockState();
        }

        private void RefreshLockState()
        {
            // Lock only if player + at least 1 enemy are in the room
            if (playerInside && enemyInsideCount > 0) LockRoom();
            else UnlockRoom();
        }

        public override void LockRoom()
        {
            // Doors stay visible, blockers turn ON for currently open sides
            foreach (DoorDir dir in System.Enum.GetValues(typeof(DoorDir)))
            {
                var door = DoorObject(dir);
                var wall = WallObject(dir);
                if (!wall) continue;

                bool isOpen = door && door.activeSelf;
                if (isOpen) wall.SetActive(true);
            }
        }

        public override void UnlockRoom()
        {
            foreach (DoorDir dir in System.Enum.GetValues(typeof(DoorDir)))
            {
                var door = DoorObject(dir);
                var wall = WallObject(dir);
                if (!wall) continue;

                bool isOpen = door && door.activeSelf;
                if (isOpen) wall.SetActive(false);
            }
        }
    }
}
