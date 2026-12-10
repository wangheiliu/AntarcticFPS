using System;
using Game.Weapons;
using Unity.VisualScripting;
using UnityEngine;

public class PickableWeapon : BasePickableItems
{
    [SerializeField] private WeaponData weaponData;
    [SerializeField] private Rigidbody rb;
    [DoNotSerialize] public WeaponData WeaponData { get; }
    public static event Action<PickableWeapon, Weapon> OnWeaponPickup;
    public event Action<bool> EnablePrompt;
    private bool isWeaponDropped = true;

    void OnEnable()
    {
        RegisterProximityEvents();
        EnablePrompt += EnableProximityPrompt;
    }

    void Start()
    {
        prompt.ChangePromptTextEvent(weaponData.Title, "Pick up weapon");
    }

    void OnDisable()
    {
        UnregisterProximityEvents();
        EnablePrompt -= EnableProximityPrompt;
    }

    void Update()
    {
        if (isWeaponDropped)
        {
            transform.Rotate(50f * Time.deltaTime * Vector3.up, Space.World);
        }
    }

    public override void OnProximityPromptHold()
    {
        
    }

    public override void OnProximityPromptRelease()
    {
        
    }

    public override void OnProximityPromptTrigger()
    {
        Weapon weapon = new(weaponData, weaponData.clipSize);
        EnableProximityPrompt(false);
        OnWeaponPickup?.Invoke(this, weapon);
    }

    private void EnableProximityPrompt(bool state)
    {
        prompt.EnablePrompt(state);

        if (state)
        {
            transform.SetParent(null, worldPositionStays: true);
            transform.rotation = Quaternion.identity;
            transform.localRotation = Quaternion.identity;
            WeaponDropEffects();
            isItemPickedUp = false;
            Debug.Log("Weapon dropped");
        } else
        {
            transform.rotation = Quaternion.identity;
            transform.localRotation = Quaternion.identity;
            WeaponPickupEffects();
            isItemPickedUp = true;
            Debug.Log("Weapon picked up");
        }
    }

    private void WeaponPickupEffects()
    {
        isWeaponDropped = false;
    }
    private void WeaponDropEffects()
    {
        isWeaponDropped = true;
    }

    public void InvokeEnableProximityEvent(bool state)
    {
        EnablePrompt?.Invoke(state);
    }
}
