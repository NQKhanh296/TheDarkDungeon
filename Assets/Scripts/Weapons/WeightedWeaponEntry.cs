using UnityEngine;

[System.Serializable]
public class WeightedWeaponEntry
{
    public Weapon weaponPrefab;
    [Min(0f)] public float weight = 1f;
}
