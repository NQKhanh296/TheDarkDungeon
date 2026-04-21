using System;
using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    public class ItemRoom: RoomBase
    {
        [Header("Items (later)")]
        [SerializeField] private Transform[] itemSpawnPoints;
        [SerializeField] private RandomWeaponPickupSpawner[] weaponSpawners;
        [SerializeField] private List<WeightedWeaponEntry> roomWeaponPool = new();

        private enum ItemRoomLootKind
        {
            Weapon,
            HealthPotion,
            ManaPotion,
            PowerPotion
        }

        private sealed class ItemRoomLootEntry
        {
            public ItemRoomLootKind kind;
            public Weapon weaponPrefab;
            public float weight;
        }

        private void Start()
        {
            SpawnRandomWeapons();
        }

        // Call this later when you have items:
        public void SpawnItemsLater(GameObject[] itemPrefabs, int min, int max)
        {
            // intentionally empty for now
        }

        public void SpawnRandomWeapons()
        {
            Transform[] spawnPoints = GetValidSpawnPoints();
            if (spawnPoints.Length == 0)
                return;

            ClearSpawnedPickups();

            List<ItemRoomLootEntry> lootPool = BuildLootPool();
            int spawnCount = Mathf.Min(spawnPoints.Length, lootPool.Count);

            for (int i = 0; i < spawnCount; i++)
            {
                ItemRoomLootEntry chosenEntry = DrawWeightedEntryWithoutReplacement(lootPool);
                if (chosenEntry == null)
                    break;

                SpawnEntryAtPoint(chosenEntry, spawnPoints[i]);
            }
        }

        private List<ItemRoomLootEntry> BuildLootPool()
        {
            List<ItemRoomLootEntry> lootPool = new();
            Dictionary<Weapon, ItemRoomLootEntry> uniqueWeapons = new();

            for (int i = 0; i < roomWeaponPool.Count; i++)
            {
                WeightedWeaponEntry entry = roomWeaponPool[i];
                if (entry == null || entry.weaponPrefab == null)
                    continue;

                AddOrAccumulateWeaponEntry(uniqueWeapons, lootPool, entry.weaponPrefab, entry.weight);
            }

            AddConsumableEntry(lootPool, ItemRoomLootKind.HealthPotion, LootCatalog.GetConsumableWeight(ConsumableType.HealthPotion));
            AddConsumableEntry(lootPool, ItemRoomLootKind.ManaPotion, LootCatalog.GetConsumableWeight(ConsumableType.ManaPotion));
            AddConsumableEntry(lootPool, ItemRoomLootKind.PowerPotion, LootCatalog.GetConsumableWeight(ConsumableType.PowerPotion));

            return lootPool;
        }

        private void AddOrAccumulateWeaponEntry(
            Dictionary<Weapon, ItemRoomLootEntry> uniqueWeapons,
            List<ItemRoomLootEntry> lootPool,
            Weapon weaponPrefab,
            float weight)
        {
            if (weaponPrefab == null)
                return;

            float safeWeight = Mathf.Max(0f, weight);
            if (safeWeight <= 0f)
                return;

            if (uniqueWeapons.TryGetValue(weaponPrefab, out ItemRoomLootEntry existingEntry))
            {
                existingEntry.weight += safeWeight;
                return;
            }

            ItemRoomLootEntry newEntry = new()
            {
                kind = ItemRoomLootKind.Weapon,
                weaponPrefab = weaponPrefab,
                weight = safeWeight
            };

            uniqueWeapons.Add(weaponPrefab, newEntry);
            lootPool.Add(newEntry);
        }

        private void AddConsumableEntry(List<ItemRoomLootEntry> lootPool, ItemRoomLootKind kind, float weight)
        {
            float safeWeight = Mathf.Max(0f, weight);
            if (safeWeight <= 0f)
                return;

            lootPool.Add(new ItemRoomLootEntry
            {
                kind = kind,
                weight = safeWeight
            });
        }

        private ItemRoomLootEntry DrawWeightedEntryWithoutReplacement(List<ItemRoomLootEntry> lootPool)
        {
            float totalWeight = 0f;
            for (int i = 0; i < lootPool.Count; i++)
                totalWeight += lootPool[i].weight;

            if (totalWeight <= 0f)
                return null;

            float roll = UnityEngine.Random.value * totalWeight;
            for (int i = 0; i < lootPool.Count; i++)
            {
                ItemRoomLootEntry entry = lootPool[i];
                roll -= entry.weight;
                if (roll > 0f)
                    continue;

                lootPool.RemoveAt(i);
                return entry;
            }

            ItemRoomLootEntry fallback = lootPool[lootPool.Count - 1];
            lootPool.RemoveAt(lootPool.Count - 1);
            return fallback;
        }

        private void SpawnEntryAtPoint(ItemRoomLootEntry entry, Transform spawnPoint)
        {
            if (entry == null || spawnPoint == null)
                return;

            MonoBehaviour spawnedPickup = entry.kind switch
            {
                ItemRoomLootKind.Weapon => entry.weaponPrefab != null
                    ? WeaponPickupFactory.CreatePickup(entry.weaponPrefab, spawnPoint.position)
                    : null,
                ItemRoomLootKind.HealthPotion => ConsumablePickupFactory.CreatePickup(
                    ConsumableType.HealthPotion,
                    spawnPoint.position),
                ItemRoomLootKind.ManaPotion => ConsumablePickupFactory.CreatePickup(
                    ConsumableType.ManaPotion,
                    spawnPoint.position),
                ItemRoomLootKind.PowerPotion => ConsumablePickupFactory.CreatePickup(
                    ConsumableType.PowerPotion,
                    spawnPoint.position),
                _ => null
            };

            if (spawnedPickup != null)
                spawnedPickup.transform.SetParent(spawnPoint, true);
        }

        private Transform[] GetValidSpawnPoints()
        {
            if (itemSpawnPoints == null || itemSpawnPoints.Length == 0)
                return System.Array.Empty<Transform>();

            List<Transform> validPoints = new();
            HashSet<Transform> uniquePoints = new();
            for (int i = 0; i < itemSpawnPoints.Length; i++)
            {
                Transform spawnPoint = itemSpawnPoints[i];
                if (spawnPoint == null || !uniquePoints.Add(spawnPoint))
                    continue;

                validPoints.Add(spawnPoint);
            }

            return validPoints.ToArray();
        }

        private void ClearSpawnedPickups()
        {
            WeaponPickup[] existingWeaponPickups = GetComponentsInChildren<WeaponPickup>(true);
            for (int i = 0; i < existingWeaponPickups.Length; i++)
                Destroy(existingWeaponPickups[i].gameObject);

            ConsumablePickup[] existingConsumablePickups = GetComponentsInChildren<ConsumablePickup>(true);
            for (int i = 0; i < existingConsumablePickups.Length; i++)
                Destroy(existingConsumablePickups[i].gameObject);
        }
    }
}
