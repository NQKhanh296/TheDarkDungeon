using Assets.Scripts.Player;
using System.Collections.Generic;
using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class WeaponHolder : MonoBehaviour
{
    [Header("Setup")]
    [SerializeField] private Transform weaponSocket;
    [SerializeField] private int maxCarry = 2;
    [SerializeField] private bool allowScrollSwitching = true;

    [Header("Starting Weapons (optional)")]
    [SerializeField] private List<Weapon> startingWeaponPrefabs = new();

    private readonly List<Weapon> weapons = new();
    private int currentIndex = 0;

    private PlayerMana playerMana;
    public event Action<Weapon> CurrentWeaponChanged;

    public Weapon CurrentWeapon =>
        (weapons.Count == 0 || currentIndex < 0 || currentIndex >= weapons.Count)
        ? null
        : weapons[currentIndex];

    private void Awake()
    {
        playerMana = GetComponentInParent<PlayerMana>();
    }

    private void Start()
    {
        if (weaponSocket == null)
            weaponSocket = transform.Find("WeaponPivot/WeaponSocket");

        for (int i = 0; i < startingWeaponPrefabs.Count; i++)
        {
            if (startingWeaponPrefabs[i] == null)
                continue;

            AddWeapon(startingWeaponPrefabs[i], autoEquip: i == 0);
        }

        SetActiveWeapon(0);
    }

    private void Update()
    {
        if (!allowScrollSwitching || Mouse.current == null)
            return;

        float wheel = Mouse.current.scroll.ReadValue().y;

        if (wheel > 0.1f)
            SwitchNext();
        else if (wheel < -0.1f)
            SwitchPrev();
    }

    public bool HasSpace() => weapons.Count < maxCarry;

    public void AddWeapon(Weapon weaponPrefab, bool autoEquip = true)
    {
        if (weaponPrefab == null || weaponSocket == null || weapons.Count >= maxCarry)
            return;

        Weapon newWeapon = Instantiate(weaponPrefab, weaponSocket);
        newWeapon.transform.localPosition = Vector3.zero;
        newWeapon.transform.localRotation = Quaternion.identity;
        newWeapon.Initialize(weaponPrefab);

        weapons.Add(newWeapon);

        if (autoEquip)
            SetActiveWeapon(weapons.Count - 1);
        else
            newWeapon.gameObject.SetActive(false);
    }

    public void SetSingleWeapon(Weapon weaponPrefab)
    {
        ClearWeapons();

        if (weaponPrefab == null)
            return;

        AddWeapon(weaponPrefab, autoEquip: true);
    }

    public void ClearWeapons()
    {
        for (int i = weapons.Count - 1; i >= 0; i--)
        {
            if (weapons[i] != null)
                Destroy(weapons[i].gameObject);
        }

        weapons.Clear();
        currentIndex = 0;
        CurrentWeaponChanged?.Invoke(null);
    }

    public void PickupOrSwap(WeaponPickup pickup)
    {
        if (pickup == null || pickup.weaponPrefab == null || weaponSocket == null)
            return;

        if (weapons.Count < maxCarry)
        {
            AddWeapon(pickup.weaponPrefab, autoEquip: true);
            Destroy(pickup.gameObject);
            return;
        }

        Weapon current = CurrentWeapon;
        if (current == null)
            return;

        Weapon groundWeaponPrefab = pickup.weaponPrefab;

        pickup.SetWeapon(current.PrefabSource);

        weapons.RemoveAt(currentIndex);
        Destroy(current.gameObject);

        Weapon newWeapon = Instantiate(groundWeaponPrefab, weaponSocket);
        newWeapon.transform.localPosition = Vector3.zero;
        newWeapon.transform.localRotation = Quaternion.identity;
        newWeapon.Initialize(groundWeaponPrefab);

        weapons.Insert(currentIndex, newWeapon);
        SetActiveWeapon(currentIndex);
    }

    public bool Attack()
    {
        Weapon currentWeapon = CurrentWeapon;
        if (currentWeapon == null)
            return false;

        if (!currentWeapon.IsReadyToAttack())
            return false;

        // Player uses mana
        if (playerMana != null)
        {
            if (!playerMana.TrySpendMana(currentWeapon.GetFinalManaCost()))
                return false;
        }

        // Enemies do not have PlayerMana, so they ignore mana automatically
        currentWeapon.Attack();
        return true;
    }

    public void InterruptCurrentAttack()
    {
        Weapon currentWeapon = CurrentWeapon;
        if (currentWeapon == null)
            return;

        int manaRefund = currentWeapon.InterruptAttack();

        if (manaRefund > 0 && playerMana != null)
            playerMana.RestoreMana(manaRefund);
    }

    public void SwitchNext()
    {
        if (weapons.Count <= 1)
            return;

        int next = (currentIndex + 1) % weapons.Count;
        SetActiveWeapon(next);
    }

    public void SwitchPrev()
    {
        if (weapons.Count <= 1)
            return;

        int prev = (currentIndex - 1 + weapons.Count) % weapons.Count;
        SetActiveWeapon(prev);
    }

    private void SetActiveWeapon(int index)
    {
        if (weapons.Count == 0)
            return;

        currentIndex = Mathf.Clamp(index, 0, weapons.Count - 1);

        for (int i = 0; i < weapons.Count; i++)
            weapons[i].gameObject.SetActive(i == currentIndex);

        CurrentWeaponChanged?.Invoke(CurrentWeapon);
    }
}
