using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;
using Game.ScriptableObjects.Shop;
using Game.Weapons;
using Game.Weapons.Projectiles;
using Unity.Properties;
using System.Collections.Generic;

public enum WeaponType
{
    None,
    Primary,
    Secondary,
    Tools
}
[GeneratePropertyBag]
[CreateAssetMenu(menuName = "Shop/Weapon")]
public partial class WeaponData : ShopItemData //is this inheritence?
{
    [Header("Weapon Information")]

    [CreateProperty]
    [StatDisplay(displayName: "Clip Size", group: "Weapon Information")]
    public int clipSize;
    [CreateProperty]
    [StatDisplay(displayName: "Weapon type", group: "Weapon Information")]
    public WeaponType weaponType;

    [Header("Weapon stats")]
    [CreateProperty]
    [StatDisplay(displayName: "Fire Rate", group: "Weapon Information", unit: "RPM")]
    public int fireRate;
    [CreateProperty]
    [StatDisplay(displayName: "Reload Time", unit: "s", group: "Weapon Information")]
    public float reloadTime;
    [CreateProperty]
    [StatDisplay(displayName: "Damage", group: "Weapon Information")]
    public float damage;
    public int ammo;
    public int bulletsPerFire = 1;
    public float spread = 0f;

    [Header("Weapon Metadata")]
    public string modelName;
    public ProjectileTypes projectileType = ProjectileTypes.Bullet;

    public override List<(StatDisplay, object)> GetItemAttributeDispatcher(ShopItemData data)
    {
        return GetItemAttributes(this);
    }
}
