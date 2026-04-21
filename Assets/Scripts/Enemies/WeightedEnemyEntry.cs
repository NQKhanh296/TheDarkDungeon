using UnityEngine;

[System.Serializable]
public class WeightedEnemyEntry
{
    public GameObject enemyPrefab;
    [Min(0f)] public float weight = 1f;
}
