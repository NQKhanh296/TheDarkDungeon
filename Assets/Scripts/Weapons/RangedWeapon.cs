using UnityEngine;

public class RangedWeapon : Weapon
{
    protected override void Reset()
    {
        base.Reset();
        type = WeaponType.Ranged;
    }

    public override void Initialize(Weapon prefabSource = null)
    {
        base.Initialize(prefabSource);
        type = WeaponType.Ranged;
    }
}
