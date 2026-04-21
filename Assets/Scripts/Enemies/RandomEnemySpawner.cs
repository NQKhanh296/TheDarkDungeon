using System.Collections.Generic;
using UnityEngine;

public class RandomEnemySpawner : MonoBehaviour
{
    [SerializeField] private List<WeightedEnemyEntry> enemyPool = new();
    [SerializeField] private List<WeightedWeaponEntry> weaponPool = new();
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private bool spawnOnStart = true;
    [SerializeField] private bool parentSpawnedEnemy = true;

    private GameObject spawnedEnemy;

    private void Start()
    {
        if (spawnOnStart)
            SpawnEnemy();
    }

    public GameObject SpawnEnemy()
    {
        GameObject enemyPrefab = GetRandomEnemy();
        if (enemyPrefab == null)
            return null;

        Transform parent = parentSpawnedEnemy ? transform : null;
        spawnedEnemy = Object.Instantiate(enemyPrefab, GetSpawnPosition(), Quaternion.identity, parent);

        Weapon weapon = GetRandomWeapon();
        if (weapon != null)
        {
            WeaponHolder holder = spawnedEnemy.GetComponentInChildren<WeaponHolder>();
            if (holder != null)
                holder.SetSingleWeapon(weapon);
        }

        EnemyBase enemyBase = spawnedEnemy.GetComponent<EnemyBase>();
        if (enemyBase != null)
            enemyBase.RefreshCombatRanges();

        return spawnedEnemy;
    }

    private GameObject GetRandomEnemy()
    {
        return GetWeighted(enemyPool, entry => entry.enemyPrefab, entry => entry.weight);
    }

    private Weapon GetRandomWeapon()
    {
        float totalWeight = 0f;

        for (int i = 0; i < weaponPool.Count; i++)
        {
            Weapon weapon = weaponPool[i] != null ? weaponPool[i].weaponPrefab : null;
            if (weapon != null)
                totalWeight += Mathf.Max(0f, weaponPool[i].weight);
        }

        if (totalWeight <= 0f)
            return null;

        float roll = Random.value * totalWeight;

        for (int i = 0; i < weaponPool.Count; i++)
        {
            Weapon weapon = weaponPool[i] != null ? weaponPool[i].weaponPrefab : null;
            if (weapon == null)
                continue;

            roll -= Mathf.Max(0f, weaponPool[i].weight);
            if (roll <= 0f)
                return weapon;
        }

        return null;
    }

    private Vector3 GetSpawnPosition()
    {
        return spawnPoint != null ? spawnPoint.position : transform.position;
    }

    private static T GetWeighted<TEntry, T>(List<TEntry> entries, System.Func<TEntry, T> valueSelector, System.Func<TEntry, float> weightSelector) where T : Object
    {
        float totalWeight = 0f;
        for (int i = 0; i < entries.Count; i++)
        {
            T value = valueSelector(entries[i]);
            if (value != null)
                totalWeight += Mathf.Max(0f, weightSelector(entries[i]));
        }

        if (totalWeight <= 0f)
            return null;

        float roll = Random.value * totalWeight;
        for (int i = 0; i < entries.Count; i++)
        {
            T value = valueSelector(entries[i]);
            if (value == null)
                continue;

            roll -= Mathf.Max(0f, weightSelector(entries[i]));
            if (roll <= 0f)
                return value;
        }

        return valueSelector(entries[entries.Count - 1]);
    }
}
