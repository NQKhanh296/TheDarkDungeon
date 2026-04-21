using UnityEngine;

public static class WeaponPickupFactory
{
    public static WeaponPickup CreatePickup(Weapon weaponPrefab, Vector3 position)
    {
        if (weaponPrefab == null)
            return null;

        GameObject pickupObject = new($"Pickup {weaponPrefab.DisplayName}");
        pickupObject.transform.position = position;

        SpriteRenderer iconRenderer = pickupObject.AddComponent<SpriteRenderer>();
        iconRenderer.sortingLayerName = "Entity";
        iconRenderer.sortingOrder = 7;

        BoxCollider2D trigger = pickupObject.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.size = new Vector2(0.2f, 0.2f);

        WeaponPickup pickup = pickupObject.AddComponent<WeaponPickup>();
        pickup.weaponPrefab = weaponPrefab;

        Sprite pickupSprite = weaponPrefab.GetPickupSprite();
        if (pickupSprite != null)
        {
            iconRenderer.sprite = pickupSprite;
            iconRenderer.color = Color.white;
        }

        return pickup;
    }
}
