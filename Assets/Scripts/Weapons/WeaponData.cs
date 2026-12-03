using UnityEngine;

namespace QuarantineBreach
{
    public enum WeaponType
    {
        Pistol = 0,
        AssaultRifle = 1,
        Shotgun = 2
    }

    /// <summary>
    /// Configuration data for a firearm in Quarantine Breach.
    /// </summary>
    [CreateAssetMenu(fileName = "NewWeaponData", menuName = "Quarantine Breach/Weapon Data")]
    public class WeaponData : ScriptableObject
    {
        [Header("Identity")]
        public WeaponType weaponType = WeaponType.Pistol;
        public string weaponId = "pistol";
        public string displayName = "Pistol";
        public Color uiTint = new Color(0.85f, 0.85f, 0.85f, 1f);

        [Header("Combat Stats")]
        public float baseDamage = 25f;
        public float headshotMultiplier = 2.0f;
        public float fireRate = 3.5f;
        public bool isAutomatic = false;
        public int pelletsPerShot = 1;
        public float spreadAngle = 1.5f;
        public float range = 18f;
        public float bulletSpeed = 36f;

        [Header("Ammo & Reload")]
        public int baseMagazineSize = 12;
        public float baseReloadDuration = 1.2f;
        public float noiseRadius = 10f;

        [Header("Visuals")]
        public Sprite weaponSprite;
        public float muzzleDistance = 0.65f;
        public Color tracerColor = new Color(1f, 0.9f, 0.45f, 1f);
        public float screenShakeIntensity = 0.08f;
    }
}
