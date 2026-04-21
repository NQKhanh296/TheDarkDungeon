using UnityEngine;

public class MeleeWeapon : Weapon
{
    protected override void Reset()
    {
        base.Reset();
        type = WeaponType.Melee;
    }

    public override void Initialize(Weapon prefabSource = null)
    {
        base.Initialize(prefabSource);
        type = WeaponType.Melee;
    }
}
