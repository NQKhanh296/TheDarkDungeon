using UnityEngine;

[CreateAssetMenu(fileName = "LootCatalog", menuName = "Loot/Loot Catalog")]
public class LootCatalogAsset : ScriptableObject
{
    [Header("Enemy Loot")]
    [SerializeField, Range(0f, 1f)] private float enemyBaseDropChance = 0.55f;
    [SerializeField] private float enemyWeaponDropWeight = 1f;
    [SerializeField] private float enemyHealthPotionWeight = 1f;
    [SerializeField] private float enemyManaPotionWeight = 0.8f;
    [SerializeField] private float enemyPowerPotionWeight = 0.35f;
    [SerializeField] private int enemyHealthPotionHeal = LootCatalog.DefaultHealthPotionHeal;
    [SerializeField] private int enemyManaPotionRestore = LootCatalog.DefaultManaPotionRestore;
    [SerializeField] private float enemyPowerPotionDamageBuff = LootCatalog.DefaultPowerPotionDamageBuff;
    [SerializeField] private float enemyPowerPotionAttackSpeedBuff = LootCatalog.DefaultPowerPotionAttackSpeedBuff;

    [Header("Consumables")]
    [SerializeField] private GameObject healthPotionPrefab;
    [SerializeField] private float healthPotionWeight = 1f;
    [SerializeField] private GameObject manaPotionPrefab;
    [SerializeField] private float manaPotionWeight = 0.8f;
    [SerializeField] private GameObject powerPotionPrefab;
    [SerializeField] private float powerPotionWeight = 0.35f;

    public float EnemyBaseDropChance => Mathf.Clamp01(enemyBaseDropChance);
    public float EnemyWeaponDropWeight => Mathf.Max(0f, enemyWeaponDropWeight);
    public float EnemyHealthPotionWeight => Mathf.Max(0f, enemyHealthPotionWeight);
    public float EnemyManaPotionWeight => Mathf.Max(0f, enemyManaPotionWeight);
    public float EnemyPowerPotionWeight => Mathf.Max(0f, enemyPowerPotionWeight);
    public int EnemyHealthPotionHeal => Mathf.Max(0, enemyHealthPotionHeal);
    public int EnemyManaPotionRestore => Mathf.Max(0, enemyManaPotionRestore);
    public float EnemyPowerPotionDamageBuff => Mathf.Max(0f, enemyPowerPotionDamageBuff);
    public float EnemyPowerPotionAttackSpeedBuff => Mathf.Max(0f, enemyPowerPotionAttackSpeedBuff);
    public GameObject HealthPotionPrefab => healthPotionPrefab;
    public float HealthPotionWeight => Mathf.Max(0f, healthPotionWeight);
    public GameObject ManaPotionPrefab => manaPotionPrefab;
    public float ManaPotionWeight => Mathf.Max(0f, manaPotionWeight);
    public GameObject PowerPotionPrefab => powerPotionPrefab;
    public float PowerPotionWeight => Mathf.Max(0f, powerPotionWeight);
}
