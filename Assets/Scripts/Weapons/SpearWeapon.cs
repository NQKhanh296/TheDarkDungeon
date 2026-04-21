using UnityEngine;

public class SpearWeapon : Weapon
{
    protected override void Reset()
    {
        base.Reset();
        type = WeaponType.Spear;
    }

    public override void Initialize(Weapon prefabSource = null)
    {
        base.Initialize(prefabSource);
        type = WeaponType.Spear;
    }
}
