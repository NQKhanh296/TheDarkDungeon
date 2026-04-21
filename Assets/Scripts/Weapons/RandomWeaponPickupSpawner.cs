using System.Collections.Generic;
using UnityEngine;

public class RandomWeaponPickupSpawner : MonoBehaviour
{
    [SerializeField] private List<WeightedWeaponEntry> weaponPool = new();
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private bool spawnOnStart = true;
    [SerializeField] private bool replaceExistingWeaponPickup = true;
    [SerializeField] private float healthPotionWeight = 0.9f;
    [SerializeField] private float manaPotionWeight = 0.75f;
    [SerializeField] private float powerPotionWeight = 0.3f;
    [SerializeField] private int healthPotionHeal = LootCatalog.DefaultHealthPotionHeal;
    [SerializeField] private int manaPotionRestore = LootCatalog.DefaultManaPotionRestore;
    [SerializeField] private float powerPotionDamageBuff = LootCatalog.DefaultPowerPotionDamageBuff;
    [SerializeField] private float powerPotionAttackSpeedBuff = LootCatalog.DefaultPowerPotionAttackSpeedBuff;

    private void Start()
    {
        if (spawnOnStart)
            SpawnRandomPickup();
    }

    public MonoBehaviour SpawnRandomPickup()
    {
        ClearExistingPickupIfNeeded();

        Vector3 position = GetSpawnPosition();
        float weaponWeight = GetTotalWeaponWeight();
        float totalWeight = weaponWeight
            + Mathf.Max(0f, healthPotionWeight)
            + Mathf.Max(0f, manaPotionWeight)
            + Mathf.Max(0f, powerPotionWeight);

        if (totalWeight <= 0f)
            return null;

        float roll = Random.value * totalWeight;

        if (weaponWeight > 0f)
        {
            roll -= weaponWeight;
            if (roll <= 0f)
            {
                Weapon weaponPrefab = GetRandomWeapon();
                WeaponPickup weaponPickup = weaponPrefab != null
                    ? WeaponPickupFactory.CreatePickup(weaponPrefab, position)
                    : null;

                if (weaponPickup != null)
                    weaponPickup.transform.SetParent(transform);

                return weaponPickup;
            }
        }

        roll -= Mathf.Max(0f, healthPotionWeight);
        if (roll <= 0f)
        {
            ConsumablePickup healthPickup = ConsumablePickupFactory.CreatePickup(
                ConsumableType.HealthPotion,
                position,
                healthAmount: healthPotionHeal);
            if (healthPickup != null)
                healthPickup.transform.SetParent(transform);
            return healthPickup;
        }

        roll -= Mathf.Max(0f, manaPotionWeight);
        if (roll <= 0f)
        {
            ConsumablePickup manaPickup = ConsumablePickupFactory.CreatePickup(
                ConsumableType.ManaPotion,
                position,
                manaAmount: manaPotionRestore);
            if (manaPickup != null)
                manaPickup.transform.SetParent(transform);
            return manaPickup;
        }

        ConsumablePickup powerPickup = ConsumablePickupFactory.CreatePickup(
            ConsumableType.PowerPotion,
            position,
            damageBuff: powerPotionDamageBuff,
            attackSpeedBuff: powerPotionAttackSpeedBuff);
        if (powerPickup != null)
            powerPickup.transform.SetParent(transform);
        return powerPickup;
    }

    public Weapon GetRandomWeapon()
    {
        float totalWeight = GetTotalWeaponWeight();
        if (totalWeight <= 0f)
            return null;

        float roll = Random.value * totalWeight;

        for (int i = 0; i < weaponPool.Count; i++)
        {
            WeightedWeaponEntry entry = weaponPool[i];
            if (entry == null || entry.weaponPrefab == null)
                continue;

            roll -= Mathf.Max(0f, entry.weight);
            if (roll <= 0f)
                return entry.weaponPrefab;
        }

        return null;
    }

    private float GetTotalWeaponWeight()
    {
        float totalWeight = 0f;
        for (int i = 0; i < weaponPool.Count; i++)
        {
            if (weaponPool[i] != null && weaponPool[i].weaponPrefab != null)
                totalWeight += Mathf.Max(0f, weaponPool[i].weight);
        }

        return totalWeight;
    }

    private Vector3 GetSpawnPosition()
    {
        return spawnPoint != null ? spawnPoint.position : transform.position;
    }

    private void ClearExistingPickupIfNeeded()
    {
        if (!replaceExistingWeaponPickup)
            return;

        WeaponPickup existingWeaponPickup = GetComponentInChildren<WeaponPickup>(true);
        if (existingWeaponPickup != null)
            Object.Destroy(existingWeaponPickup.gameObject);

        ConsumablePickup existingConsumablePickup = GetComponentInChildren<ConsumablePickup>(true);
        if (existingConsumablePickup != null)
            Object.Destroy(existingConsumablePickup.gameObject);
    }
}
