using UnityEngine;
using UnityEngine.Serialization;

public class Equipment : MonoBehaviour
{
    [Header("Weapon instances for this character")]
    [FormerlySerializedAs("primaryWeapon"), SerializeField] private Weapon firstWeapon;
    [FormerlySerializedAs("secondaryWeapon"), SerializeField] private Weapon secondWeapon;
    [SerializeField] private Weapon reserveWeapon;
    [SerializeField] private bool aiControlled;

    public Weapon PrimaryWeapon { get; private set; }
    public Weapon SecondaryWeapon { get; private set; }
    public Weapon CurrentWeapon { get; private set; }
    public event System.Action Changed;

    private CharacterVisual3D visual3D;
    private WeaponVisualController weaponVisualController;

    private void Awake()
    {
        visual3D = GetComponent<CharacterVisual3D>() ?? gameObject.AddComponent<CharacterVisual3D>();
        weaponVisualController = GetComponent<WeaponVisualController>() ?? gameObject.AddComponent<WeaponVisualController>();
        weaponVisualController.ResolveWeaponModelsAndFirePoints();
        weaponVisualController.HideAllWeaponModels();

        PrimaryWeapon = null;
        SecondaryWeapon = null;
        CurrentWeapon = null;

        foreach (var weapon in new[] { firstWeapon, secondWeapon, reserveWeapon })
        {
            if (weapon == null) continue;
            weapon.gameObject.SetActive(false);
            if (weapon.Stats != null && weapon.Stats.type == WeaponType.Pistol)
                PrimaryWeapon = weapon;
        }
        EquipWeapon(PrimaryWeapon);
    }

    private void Start()
    {
        if (weaponVisualController != null)
        {
            weaponVisualController.HideAllWeaponModels();
            weaponVisualController.SyncWithEquipment();
        }
    }

    public KitCheckpoint Capture()
    {
        var kit = new KitCheckpoint {
            primary = (PrimaryWeapon != null && PrimaryWeapon.Stats != null) ? (int)PrimaryWeapon.Stats.type : 0,
            secondary = (SecondaryWeapon != null && SecondaryWeapon.Stats != null) ? (int)SecondaryWeapon.Stats.type : -1,
            active = (CurrentWeapon != null && CurrentWeapon.Stats != null) ? (int)CurrentWeapon.Stats.type : 0
        };
        foreach (var w in new[] {firstWeapon, secondWeapon, reserveWeapon})
            if (w != null && w.Stats != null) kit.weapons.Add(new GunCheckpoint { type = (int)w.Stats.type, level = w.currentLevel, ammo = w.CurrentAmmo });
        return kit;
    }

    public void Restore(KitCheckpoint kit)
    {
        foreach (var gun in kit.weapons)
            FindWeapon((WeaponType)gun.type)?.RestoreStats(gun.level, gun.ammo);
        PrimaryWeapon = FindWeapon((WeaponType)kit.primary);
        SecondaryWeapon = FindWeapon((WeaponType)kit.secondary);
        EquipWeapon(FindWeapon((WeaponType)kit.active));
    }

    private void Update()
    {
        if (aiControlled || (WaveManager.Instance != null && WaveManager.Instance.PauseBlocksInput)) return;
        if (Input.GetKeyDown(KeyCode.Alpha1)) EquipWeapon(PrimaryWeapon);
        else if (Input.GetKeyDown(KeyCode.Alpha2)) EquipWeapon(SecondaryWeapon);
        else if (Input.GetKeyDown(KeyCode.Q)) SwitchWeapon();
    }

    // The armory assigns a weapon to this character. Combat input only selects occupied slots.
    public void SelectWeapon(WeaponType type)
    {
        if (type != WeaponType.Pistol && (ShopManager.Instance == null || !ShopManager.Instance.IsUnlocked(type))) return;
        Weapon wanted = FindWeapon(type);
        if (wanted == null) return;
        if (wanted != PrimaryWeapon && wanted != SecondaryWeapon)
        {
            if (PrimaryWeapon == null) PrimaryWeapon = wanted;
            else if (SecondaryWeapon == null) SecondaryWeapon = wanted;
            else if (CurrentWeapon == PrimaryWeapon) PrimaryWeapon = wanted;
            else SecondaryWeapon = wanted;
        }
        EquipWeapon(wanted);
    }

    private Weapon FindWeapon(WeaponType type)
    {
        if (firstWeapon != null && firstWeapon.Stats != null && firstWeapon.Stats.type == type) return firstWeapon;
        if (secondWeapon != null && secondWeapon.Stats != null && secondWeapon.Stats.type == type) return secondWeapon;
        if (reserveWeapon != null && reserveWeapon.Stats != null && reserveWeapon.Stats.type == type) return reserveWeapon;
        return null;
    }

    public void SwitchWeapon()
    {
        if (SecondaryWeapon == null) return;
        EquipWeapon(CurrentWeapon == PrimaryWeapon ? SecondaryWeapon : PrimaryWeapon);
    }

    public void EquipWeapon(Weapon weapon)
    {
        if (weapon == null || weapon == CurrentWeapon || (weapon != PrimaryWeapon && weapon != SecondaryWeapon)) return;
        if (CurrentWeapon != null) CurrentWeapon.gameObject.SetActive(false);
        CurrentWeapon = weapon;
        weapon.gameObject.SetActive(true);

        if (visual3D == null) visual3D = GetComponent<CharacterVisual3D>();
        if (visual3D != null && weapon.Stats != null)
        {
            visual3D.SetWeaponType(weapon.Stats.type);
        }

        if (weaponVisualController == null) weaponVisualController = GetComponent<WeaponVisualController>();
        if (weaponVisualController != null && weapon.Stats != null)
        {
            weaponVisualController.SetActiveWeapon(weapon.Stats.type);
        }

        Changed?.Invoke();
    }

    /// <summary>
    /// เติมกระสุนให้เต็มความจุและยกเลิกสถานะรีโหลดของอาวุธทุกกระบอกในตัวละครนี้ (รวมถึงกระบอกที่ไม่ได้ถืออยู่)
    /// </summary>
    public void RefillAllWeapons()
    {
        foreach (var weapon in new[] { firstWeapon, secondWeapon, reserveWeapon })
        {
            if (weapon != null)
            {
                weapon.RefillAmmoAndCancelReload();
            }
        }
        Changed?.Invoke();
    }
}
