using System.Collections.Generic;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [Header("Spawn Data")]
    [SerializeField] private List<GameObject> enemyPrefabs = new();
    [SerializeField] private List<WeightedEnemyEntry> weightedEnemyPrefabs = new();
    [SerializeField] private List<WeightedWeaponEntry> weightedWeaponPrefabs = new();
    [SerializeField] private List<Transform> spawnPoints = new();

    [Header("Options")]
    [SerializeField] private bool spawnOnStart = true;
    [SerializeField] private bool parentSpawnedEnemiesToThisSpawner = false;

    private bool hasSpawned = false;

    private void Start()
    {
        if (spawnOnStart)
            SpawnEnemies();
    }

    public void SpawnEnemies()
    {
        if (hasSpawned)
            return;

        if (enemyPrefabs == null || enemyPrefabs.Count == 0)
        {
            Debug.LogWarning($"[{name}] EnemySpawner has no enemy prefabs assigned.", this);
            return;
        }

        if (spawnPoints == null || spawnPoints.Count == 0)
        {
            Debug.LogWarning($"[{name}] EnemySpawner has no spawn points assigned.", this);
            return;
        }

        for (int i = 0; i < spawnPoints.Count; i++)
        {
            Transform spawnPoint = spawnPoints[i];

            if (spawnPoint == null)
                continue;

            GameObject randomEnemyPrefab = GetRandomEnemyPrefab();
            if (randomEnemyPrefab == null)
                continue;

            Transform parent = parentSpawnedEnemiesToThisSpawner ? transform : null;

            GameObject spawnedEnemy = Instantiate(
                randomEnemyPrefab,
                spawnPoint.position,
                spawnPoint.rotation,
                parent
            );

            Weapon randomWeapon = GetRandomWeaponPrefab();
            if (randomWeapon != null)
            {
                WeaponHolder holder = spawnedEnemy.GetComponentInChildren<WeaponHolder>();
                if (holder != null)
                    holder.SetSingleWeapon(randomWeapon);
            }

            EnemyBase enemyBase = spawnedEnemy.GetComponent<EnemyBase>();
            if (enemyBase != null)
                enemyBase.RefreshCombatRanges();
        }

        hasSpawned = true;
    }

    private GameObject GetRandomEnemyPrefab()
    {
        if (weightedEnemyPrefabs != null && weightedEnemyPrefabs.Count > 0)
            return GetWeightedEnemyPrefab();

        List<GameObject> validPrefabs = new();

        for (int i = 0; i < enemyPrefabs.Count; i++)
        {
            if (enemyPrefabs[i] != null)
                validPrefabs.Add(enemyPrefabs[i]);
        }

        if (validPrefabs.Count == 0)
            return null;

        int randomIndex = Random.Range(0, validPrefabs.Count);
        return validPrefabs[randomIndex];
    }

    private GameObject GetWeightedEnemyPrefab()
    {
        float totalWeight = 0f;
        for (int i = 0; i < weightedEnemyPrefabs.Count; i++)
        {
            WeightedEnemyEntry entry = weightedEnemyPrefabs[i];
            if (entry != null && entry.enemyPrefab != null)
                totalWeight += Mathf.Max(0f, entry.weight);
        }

        if (totalWeight <= 0f)
            return null;

        float roll = Random.value * totalWeight;
        for (int i = 0; i < weightedEnemyPrefabs.Count; i++)
        {
            WeightedEnemyEntry entry = weightedEnemyPrefabs[i];
            if (entry == null || entry.enemyPrefab == null)
                continue;

            roll -= Mathf.Max(0f, entry.weight);
            if (roll <= 0f)
                return entry.enemyPrefab;
        }

        return weightedEnemyPrefabs[weightedEnemyPrefabs.Count - 1].enemyPrefab;
    }

    private Weapon GetRandomWeaponPrefab()
    {
        if (weightedWeaponPrefabs == null || weightedWeaponPrefabs.Count == 0)
            return null;

        float totalWeight = 0f;
        for (int i = 0; i < weightedWeaponPrefabs.Count; i++)
        {
            WeightedWeaponEntry entry = weightedWeaponPrefabs[i];
            if (entry != null && entry.weaponPrefab != null)
                totalWeight += Mathf.Max(0f, entry.weight);
        }

        if (totalWeight <= 0f)
            return null;

        float roll = Random.value * totalWeight;
        for (int i = 0; i < weightedWeaponPrefabs.Count; i++)
        {
            WeightedWeaponEntry entry = weightedWeaponPrefabs[i];
            if (entry == null || entry.weaponPrefab == null)
                continue;

            roll -= Mathf.Max(0f, entry.weight);
            if (roll <= 0f)
                return entry.weaponPrefab;
        }

        return null;
    }

    public void ResetSpawnState()
    {
        hasSpawned = false;
    }
}
