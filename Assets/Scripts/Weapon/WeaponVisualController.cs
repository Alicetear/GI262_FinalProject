using System.Collections;
using UnityEngine;

/// <summary>
/// จัดการการแสดงผลโมเดลปืน 3D ในมือของ Player และ CompanionAI
/// พร้อมคืนค่า FirePoint และเล่น Muzzle Flash ของปืน 3D กระบอกที่ถืออยู่จริง
/// </summary>
public class WeaponVisualController : MonoBehaviour
{
    [Header("โมเดลปืน 3D ในมือ (3D Weapon Models)")]
    [SerializeField] private GameObject pistolModel;
    [SerializeField] private GameObject shotgunModel;
    [SerializeField] private GameObject assaultRifleModel;
    [Tooltip("ซ่อน Sprite 2D ของปืนเดิมอัตโนมัติเมื่อมีโมเดลปืน 3D")]
    [SerializeField] private bool hide2DWeaponSprites = true;

    [Header("จุดปลายกระบอกปืน (FirePoints)")]
    [SerializeField] private Transform pistolFirePoint;
    [SerializeField] private Transform shotgunFirePoint;
    [SerializeField] private Transform assaultRifleFirePoint;

    [Header("Muzzle Flash (แสงไฟปากกระบอกปืน)")]
    [SerializeField] private GameObject pistolFlashObject;
    [SerializeField] private GameObject shotgunFlashObject;
    [SerializeField] private GameObject assaultRifleFlashObject;
    [SerializeField] private Light muzzlePointLight;
    [SerializeField] private float flashDuration = 0.04f;
    [SerializeField] private Color flashColor = new Color(1f, 0.55f, 0.1f);

    [Header("ความสว่างและรัศมีแสงไฟตามชนิดปืน")]
    [SerializeField] private float pistolLightIntensity = 3.5f;
    [SerializeField] private float pistolLightRange = 3.5f;
    [SerializeField] private float shotgunLightIntensity = 7.0f;
    [SerializeField] private float shotgunLightRange = 6.5f;
    [SerializeField] private float rifleLightIntensity = 4.5f;
    [SerializeField] private float rifleLightRange = 4.5f;

    [Header("Weapon Recoil Kickback & Recovery (แยกตามชนิดปืน)")]
    [SerializeField] private float pistolRecoilKick = 0.045f;
    [SerializeField] private float pistolRecoverySpeed = 24f;
    [SerializeField] private float rifleRecoilKick = 0.065f;
    [SerializeField] private float rifleRecoverySpeed = 18f;
    [SerializeField] private float shotgunRecoilKick = 0.16f;
    [SerializeField] private float shotgunRecoverySpeed = 7.5f;

    [Header("Reload Weapon Tilt (เอียงปืนตอนรีโหลดแทนแอนิเมชัน)")]
    [SerializeField] private Vector3 reloadTiltEuler = new Vector3(42f, 0f, 0f);
    [SerializeField] private float tiltEnterSpeed = 14f;
    [SerializeField] private float tiltExitSpeed = 24f;

    private Equipment equipment;
    private WeaponType activeWeaponType = WeaponType.Pistol;
    private Coroutine flashCoroutine;

    private Vector3 pistolBasePos, shotgunBasePos, rifleBasePos;
    private Quaternion pistolBaseRot, shotgunBaseRot, rifleBaseRot;
    private float currentRecoilOffset = 0f;
    private float activeRecoverySpeed = 20f;
    private bool isReloadingVisual = false;
    private float currentReloadTiltWeight = 0f;

    public Transform ActiveFirePoint => GetFirePoint(activeWeaponType);

    private void Awake()
    {
        equipment = GetComponent<Equipment>();
        ResolveWeaponModelsAndFirePoints();

        if (pistolModel != null)
        {
            pistolBasePos = pistolModel.transform.localPosition;
            pistolBaseRot = pistolModel.transform.localRotation;
        }
        if (shotgunModel != null)
        {
            shotgunBasePos = shotgunModel.transform.localPosition;
            shotgunBaseRot = shotgunModel.transform.localRotation;
        }
        if (assaultRifleModel != null)
        {
            rifleBasePos = assaultRifleModel.transform.localPosition;
            rifleBaseRot = assaultRifleModel.transform.localRotation;
        }
        EnsureMuzzleLight();
        HideAllFlashObjects();
        HideLegacy2DWeaponSprites();
        HideAllWeaponModels();
        SyncWithEquipment();
    }

    public void HideAllWeaponModels()
    {
        if (pistolModel != null) pistolModel.SetActive(false);
        if (shotgunModel != null) shotgunModel.SetActive(false);
        if (assaultRifleModel != null) assaultRifleModel.SetActive(false);
    }

    public void ResolveWeaponModelsAndFirePoints()
    {
        Transform[] allChildren = GetComponentsInChildren<Transform>(true);

        // ค้นหาจากชื่อโมเดล 3D ใต้ hand_r (M1911, Bennelli_M4 / Benelli_M4, M4_8) เสมอ
        GameObject foundM1911 = FindChildByName(allChildren, "M1911");
        GameObject foundBenelli = FindChildByName(allChildren, "Bennelli_M4")
            ?? FindChildByName(allChildren, "Benelli_M4")
            ?? FindChildContains(allChildren, "Bennelli")
            ?? FindChildContains(allChildren, "Benelli");
        GameObject foundM4 = FindChildByName(allChildren, "M4_8");

        if (foundM1911 != null) pistolModel = foundM1911;
        if (foundBenelli != null) shotgunModel = foundBenelli;
        if (foundM4 != null) assaultRifleModel = foundM4;

        if (pistolFirePoint == null && pistolModel != null) pistolFirePoint = FindFirePointIn(pistolModel.transform);
        if (shotgunFirePoint == null && shotgunModel != null) shotgunFirePoint = FindFirePointIn(shotgunModel.transform);
        if (assaultRifleFirePoint == null && assaultRifleModel != null) assaultRifleFirePoint = FindFirePointIn(assaultRifleModel.transform);
    }

    private static GameObject FindChildContains(Transform[] transforms, string partialName)
    {
        for (int i = 0; i < transforms.Length; i++)
        {
            if (transforms[i] != null && transforms[i].name.IndexOf(partialName, System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return transforms[i].gameObject;
            }
        }
        return null;
    }

    private static GameObject FindChildByName(Transform[] transforms, string targetName)
    {
        for (int i = 0; i < transforms.Length; i++)
        {
            if (transforms[i] != null && string.Equals(transforms[i].name.Trim(), targetName, System.StringComparison.OrdinalIgnoreCase))
            {
                return transforms[i].gameObject;
            }
        }
        for (int i = 0; i < transforms.Length; i++)
        {
            if (transforms[i] != null && transforms[i].name.Trim().StartsWith(targetName, System.StringComparison.OrdinalIgnoreCase))
            {
                return transforms[i].gameObject;
            }
        }
        return null;
    }

    private static Transform FindFirePointIn(Transform weaponRoot)
    {
        Transform direct = weaponRoot.Find("FirePoint");
        if (direct != null) return direct;

        foreach (Transform t in weaponRoot.GetComponentsInChildren<Transform>(true))
        {
            if (t != weaponRoot && t.name.Trim().StartsWith("FirePoint", System.StringComparison.OrdinalIgnoreCase))
            {
                return t;
            }
        }
        return null;
    }

    private void HideLegacy2DWeaponSprites()
    {
        if (!hide2DWeaponSprites) return;
        bool hasAny3DModel = pistolModel != null || shotgunModel != null || assaultRifleModel != null;
        if (!hasAny3DModel) return;

        foreach (Weapon weapon in GetComponentsInChildren<Weapon>(true))
        {
            foreach (SpriteRenderer sr in weapon.GetComponentsInChildren<SpriteRenderer>(true))
            {
                sr.enabled = false;
            }
        }
    }

    private void Update()
    {
        if (currentRecoilOffset > 0.0001f)
        {
            currentRecoilOffset = Mathf.Lerp(currentRecoilOffset, 0f, activeRecoverySpeed * Time.deltaTime);
            ApplyRecoilOffset(currentRecoilOffset);
        }
        else if (currentRecoilOffset != 0f)
        {
            currentRecoilOffset = 0f;
            ApplyRecoilOffset(0f);
        }

        float targetTilt = isReloadingVisual ? 1f : 0f;
        float tiltSpeed = isReloadingVisual ? tiltEnterSpeed : tiltExitSpeed;
        if (Mathf.Abs(currentReloadTiltWeight - targetTilt) > 0.001f)
        {
            currentReloadTiltWeight = Mathf.Lerp(currentReloadTiltWeight, targetTilt, tiltSpeed * Time.deltaTime);
            ApplyReloadTilt(currentReloadTiltWeight);
        }
        else if (currentReloadTiltWeight != targetTilt)
        {
            currentReloadTiltWeight = targetTilt;
            ApplyReloadTilt(currentReloadTiltWeight);
        }
    }

    public void SetReloading(bool reloading)
    {
        isReloadingVisual = reloading;
        if (!reloading)
        {
            // ดีดกลับขึ้นมาเล็งตรงทันทีเมื่อรีโหลดเสร็จ
            currentReloadTiltWeight = 0f;
            ApplyReloadTilt(0f);
        }
    }

    private void ApplyReloadTilt(float weight)
    {
        Quaternion tilt = Quaternion.Euler(reloadTiltEuler * weight);
        if (pistolModel != null) pistolModel.transform.localRotation = pistolBaseRot * tilt;
        if (shotgunModel != null) shotgunModel.transform.localRotation = shotgunBaseRot * tilt;
        if (assaultRifleModel != null) assaultRifleModel.transform.localRotation = rifleBaseRot * tilt;
    }

    private void ApplyRecoilOffset(float offset)
    {
        if (pistolModel != null) pistolModel.transform.localPosition = pistolBasePos - Vector3.forward * offset;
        if (shotgunModel != null) shotgunModel.transform.localPosition = shotgunBasePos - Vector3.forward * offset;
        if (assaultRifleModel != null) assaultRifleModel.transform.localPosition = rifleBasePos - Vector3.forward * offset;
    }

    private void EnsureMuzzleLight()
    {
        if (muzzlePointLight == null)
        {
            GameObject lightObj = new GameObject("MuzzleFlash_PointLight");
            lightObj.transform.SetParent(transform);
            muzzlePointLight = lightObj.AddComponent<Light>();
            muzzlePointLight.type = LightType.Point;
            muzzlePointLight.color = flashColor;
        }
        muzzlePointLight.enabled = false;
    }

    private void HideAllFlashObjects()
    {
        if (pistolFlashObject != null) pistolFlashObject.SetActive(false);
        if (shotgunFlashObject != null) shotgunFlashObject.SetActive(false);
        if (assaultRifleFlashObject != null) assaultRifleFlashObject.SetActive(false);
    }

    private void OnEnable()
    {
        if (equipment != null)
        {
            equipment.Changed += SyncWithEquipment;
        }
    }

    private void OnDisable()
    {
        if (equipment != null)
        {
            equipment.Changed -= SyncWithEquipment;
        }

        if (muzzlePointLight != null) muzzlePointLight.enabled = false;
        HideAllFlashObjects();
    }

    private void Start()
    {
        SyncWithEquipment();
    }

    public void SyncWithEquipment()
    {
        if (equipment != null && equipment.CurrentWeapon != null && equipment.CurrentWeapon.Stats != null)
        {
            SetActiveWeapon(equipment.CurrentWeapon.Stats.type);
        }
        else
        {
            SetActiveWeapon(WeaponType.Pistol);
        }
    }

    /// <summary>
    /// เปิดใช้งานเฉพาะโมเดลปืน 3D ที่ตรงกับปืนที่ถืออยู่ และปิดกระบอกอื่นทั้งหมด
    /// </summary>
    public void SetActiveWeapon(WeaponType weaponType)
    {
        activeWeaponType = weaponType;

        if (pistolModel != null) pistolModel.SetActive(weaponType == WeaponType.Pistol);
        if (shotgunModel != null) shotgunModel.SetActive(weaponType == WeaponType.Shotgun);
        if (assaultRifleModel != null) assaultRifleModel.SetActive(weaponType == WeaponType.AssaultRifle);
    }

    public Transform GetFirePoint(WeaponType weaponType)
    {
        return weaponType switch
        {
            WeaponType.Pistol => pistolFirePoint,
            WeaponType.Shotgun => shotgunFirePoint,
            WeaponType.AssaultRifle => assaultRifleFirePoint,
            _ => pistolFirePoint
        };
    }

    public void PlayRecoil(WeaponType weaponType)
    {
        switch (weaponType)
        {
            case WeaponType.Shotgun:
                currentRecoilOffset = shotgunRecoilKick;
                activeRecoverySpeed = shotgunRecoverySpeed;
                break;
            case WeaponType.AssaultRifle:
                // ปืนกลสั่นถี่ต่อเนื่องตามอัตราการยิง
                currentRecoilOffset = Mathf.Min(rifleRecoilKick * 1.4f, currentRecoilOffset * 0.4f + rifleRecoilKick);
                activeRecoverySpeed = rifleRecoverySpeed;
                break;
            default:
                currentRecoilOffset = pistolRecoilKick;
                activeRecoverySpeed = pistolRecoverySpeed;
                break;
        }
        ApplyRecoilOffset(currentRecoilOffset);
    }

    public void PlayMuzzleFlash(WeaponType weaponType)
    {
        if (!gameObject.activeInHierarchy) return;

        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
        }
        flashCoroutine = StartCoroutine(MuzzleFlashRoutine(weaponType));
    }

    private IEnumerator MuzzleFlashRoutine(WeaponType weaponType)
    {
        Transform muzzle = GetFirePoint(weaponType);
        GameObject flashObj = weaponType switch
        {
            WeaponType.Pistol => pistolFlashObject,
            WeaponType.Shotgun => shotgunFlashObject,
            WeaponType.AssaultRifle => assaultRifleFlashObject,
            _ => pistolFlashObject
        };

        HideAllFlashObjects();
        if (flashObj != null)
        {
            flashObj.SetActive(true);
            ParticleSystem[] particles = flashObj.GetComponentsInChildren<ParticleSystem>(true);
            foreach (ParticleSystem ps in particles)
            {
                if (ps == null) continue;
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ps.Play(true);
            }
        }

        if (muzzlePointLight != null)
        {
            if (muzzle != null)
            {
                muzzlePointLight.transform.position = new Vector3(muzzle.position.x, muzzle.position.y, -0.35f);
            }

            switch (weaponType)
            {
                case WeaponType.Shotgun:
                    muzzlePointLight.intensity = shotgunLightIntensity;
                    muzzlePointLight.range = shotgunLightRange;
                    break;
                case WeaponType.AssaultRifle:
                    muzzlePointLight.intensity = rifleLightIntensity;
                    muzzlePointLight.range = rifleLightRange;
                    break;
                default:
                    muzzlePointLight.intensity = pistolLightIntensity;
                    muzzlePointLight.range = pistolLightRange;
                    break;
            }

            muzzlePointLight.color = flashColor;
            muzzlePointLight.enabled = true;
        }

        yield return new WaitForSeconds(flashDuration);

        if (flashObj != null) flashObj.SetActive(false);
        if (muzzlePointLight != null) muzzlePointLight.enabled = false;
        flashCoroutine = null;
    }
}
