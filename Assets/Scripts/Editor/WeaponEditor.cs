using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(Weapon), true)]
public class WeaponEditor : Editor
{
    SerializedProperty displayNameOverride;
    SerializedProperty rarity;
    SerializedProperty damage;
    SerializedProperty attackSpeed;
    SerializedProperty manaCost;
    SerializedProperty type;
    SerializedProperty graphicRoot;
    SerializedProperty mirrorGraphicRotationOnFlip;
    SerializedProperty enemyOverrides;
    SerializedProperty playerSwingRangeMultiplier;
    SerializedProperty playerMeleeCanDestroyProjectiles;
    SerializedProperty projectilePrefab;
    SerializedProperty bulletSpeed;
    SerializedProperty knockbackForce;
    SerializedProperty bulletsPerShot;
    SerializedProperty spreadDegrees;
    SerializedProperty firePoint;
    SerializedProperty projectileSpawnForwardOffset;
    SerializedProperty projectileSpawnClearanceRadius;
    SerializedProperty projectileSpawnMaxForwardSearch;
    SerializedProperty playerProjectileTint;
    SerializedProperty enemyProjectileTint;
    SerializedProperty damageArea;
    SerializedProperty swingActiveTime;
    SerializedProperty swingAngle;
    SerializedProperty retractDistance;
    SerializedProperty retractTime;
    SerializedProperty thrustDistance;
    SerializedProperty thrustTime;
    SerializedProperty recoverTime;

    private void OnEnable()
    {
        displayNameOverride = serializedObject.FindProperty("displayNameOverride");
        rarity = serializedObject.FindProperty("rarity");
        damage = serializedObject.FindProperty("damage");
        attackSpeed = serializedObject.FindProperty("attackSpeed");
        manaCost = serializedObject.FindProperty("manaCost");
        type = serializedObject.FindProperty("type");
        graphicRoot = serializedObject.FindProperty("graphicRoot");
        mirrorGraphicRotationOnFlip = serializedObject.FindProperty("mirrorGraphicRotationOnFlip");
        enemyOverrides = serializedObject.FindProperty("enemyOverrides");
        playerSwingRangeMultiplier = serializedObject.FindProperty("playerSwingRangeMultiplier");
        playerMeleeCanDestroyProjectiles = serializedObject.FindProperty("playerMeleeCanDestroyProjectiles");
        projectilePrefab = serializedObject.FindProperty("projectilePrefab");
        bulletSpeed = serializedObject.FindProperty("bulletSpeed");
        knockbackForce = serializedObject.FindProperty("knockbackForce");
        bulletsPerShot = serializedObject.FindProperty("bulletsPerShot");
        spreadDegrees = serializedObject.FindProperty("spreadDegrees");
        firePoint = serializedObject.FindProperty("firePoint");
        projectileSpawnForwardOffset = serializedObject.FindProperty("projectileSpawnForwardOffset");
        projectileSpawnClearanceRadius = serializedObject.FindProperty("projectileSpawnClearanceRadius");
        projectileSpawnMaxForwardSearch = serializedObject.FindProperty("projectileSpawnMaxForwardSearch");
        playerProjectileTint = serializedObject.FindProperty("playerProjectileTint");
        enemyProjectileTint = serializedObject.FindProperty("enemyProjectileTint");
        damageArea = serializedObject.FindProperty("damageArea");
        swingActiveTime = serializedObject.FindProperty("swingActiveTime");
        swingAngle = serializedObject.FindProperty("swingAngle");
        retractDistance = serializedObject.FindProperty("retractDistance");
        retractTime = serializedObject.FindProperty("retractTime");
        thrustDistance = serializedObject.FindProperty("thrustDistance");
        thrustTime = serializedObject.FindProperty("thrustTime");
        recoverTime = serializedObject.FindProperty("recoverTime");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.PropertyField(displayNameOverride);
        EditorGUILayout.PropertyField(rarity);
        EditorGUILayout.PropertyField(type);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Player Stats", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(damage);
        EditorGUILayout.PropertyField(attackSpeed);
        EditorGUILayout.PropertyField(manaCost);

        EditorGUILayout.Space();
        EditorGUILayout.PropertyField(enemyOverrides, includeChildren: true);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Visual", EditorStyles.boldLabel);
        EditorGUILayout.PropertyField(graphicRoot);
        EditorGUILayout.PropertyField(mirrorGraphicRotationOnFlip);

        WeaponType selectedType = (WeaponType)type.enumValueIndex;

        if (selectedType == WeaponType.Melee || selectedType == WeaponType.Spear)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Melee", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(damageArea);
            EditorGUILayout.PropertyField(knockbackForce);
            EditorGUILayout.PropertyField(swingActiveTime);
            EditorGUILayout.PropertyField(swingAngle);
            EditorGUILayout.PropertyField(playerSwingRangeMultiplier);
            EditorGUILayout.PropertyField(playerMeleeCanDestroyProjectiles);
        }

        if (selectedType == WeaponType.Spear)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Spear Motion", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(retractDistance);
            EditorGUILayout.PropertyField(retractTime);
            EditorGUILayout.PropertyField(thrustDistance);
            EditorGUILayout.PropertyField(thrustTime);
            EditorGUILayout.PropertyField(recoverTime);
        }

        if (selectedType == WeaponType.Ranged || selectedType == WeaponType.MagicStaff)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Ranged", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(projectilePrefab);
            EditorGUILayout.PropertyField(bulletSpeed);
            EditorGUILayout.PropertyField(knockbackForce);
            EditorGUILayout.PropertyField(bulletsPerShot);
            EditorGUILayout.PropertyField(spreadDegrees);
            EditorGUILayout.PropertyField(firePoint);
            EditorGUILayout.PropertyField(projectileSpawnForwardOffset);
            EditorGUILayout.PropertyField(projectileSpawnClearanceRadius);
            EditorGUILayout.PropertyField(projectileSpawnMaxForwardSearch);
            EditorGUILayout.PropertyField(playerProjectileTint);
            EditorGUILayout.PropertyField(enemyProjectileTint);
        }

        serializedObject.ApplyModifiedProperties();
    }
}
