using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Weapon : MonoBehaviour
{
    [Header("Weapon Stats")]
    [SerializeField] private WeaponStats weaponStats;
    public int currentLevel = 1;

    [Header("พฤติกรรมอาวุธ (Single vs AOE)")]
    [SerializeField] private WeaponBehaviorType behaviorType = WeaponBehaviorType.Single;
    [SerializeField] private float aoeRadius = 2.5f;

    [Header("Weapon Components")]
    [SerializeField] private GameObject bulletPrefab;
    [SerializeField] private Transform firePoint;

    [Header("Reload Audio")]
    [SerializeField] private AudioClip reloadSoundClip;

    [Header("Camera Shake (ปรับค่าได้ต่อกระบอก - เฉพาะ Player ยิง)")]
    [SerializeField] private bool autoPresetShakeByType = true;
    [SerializeField] private float cameraShakeIntensity = 0.04f;
    [SerializeField] private float cameraShakeDuration = 0.06f;

    // --- Data Structure ตามโจทย์อาจารย์: Struct + Dictionary ---
    // 1. Dictionary เก็บ WeaponStatus Struct ตามเลเวล (Key: int level -> Value: WeaponStatus struct)
    private Dictionary<int, WeaponStatus> statusByLevelDict = new Dictionary<int, WeaponStatus>();

    // 2. Dictionary เก็บสถานะปัจจุบัน (Key: string statName -> Value: object)
    private Dictionary<string, object> currentStatusDict = new Dictionary<string, object>();

    // ตัวแปรสเตตัสปัจจุบันในรูปแบบ struct
    private WeaponStatus currentStatus;

    private int currentAmmo = -1;
    private bool isReloading = false;
    private float nextFireTime = 0f;
    private Coroutine reloadCoroutine;
    private CharacterVisual3D visual3D;
    private WeaponVisualController weaponVisualController;
    private WeaponAudioController weaponAudioController;
    private ReloadProgressUI reloadProgressUI;
    private CompanionAI companionAI;
    private Camera mainCam;
    private bool isPlayerOwned;

    public WeaponStats Stats => weaponStats;
    public WeaponStatus CurrentStatus => currentStatus;
    public Dictionary<int, WeaponStatus> StatusByLevelDict => statusByLevelDict;
    public Dictionary<string, object> CurrentStatusDict => currentStatusDict;

    public string WeaponName => currentStatus.weaponName;
    public int CurrentAmmo => currentAmmo < 0 ? MaxAmmo : currentAmmo;
    public int MaxAmmo => currentStatus.maxAmmo > 0 ? currentStatus.maxAmmo : (weaponStats != null ? weaponStats.GetMaxAmmo(currentLevel) : 12);
    public int CurrentDamage => currentStatus.damage > 0 ? currentStatus.damage : (weaponStats != null ? weaponStats.GetDamage(currentLevel) : 10);
    public float CurrentReloadTime => currentStatus.reloadTime > 0 ? currentStatus.reloadTime : (weaponStats != null ? weaponStats.GetReloadTime(currentLevel) : 1.5f);
    public WeaponBehaviorType BehaviorType => currentStatus.behaviorType;
    public float AOERadius => currentStatus.aoeRadius;
    public bool IsReloading => isReloading;

    private void Awake()
    {
        visual3D = GetComponentInParent<CharacterVisual3D>();
        weaponVisualController = GetComponentInParent<WeaponVisualController>();
        weaponAudioController = GetComponentInParent<WeaponAudioController>();
        if (!weaponAudioController)
        {
            var equipment = GetComponentInParent<Equipment>();
            var owner = equipment ? equipment.gameObject : gameObject;
            weaponAudioController = owner.AddComponent<WeaponAudioController>();
        }
        companionAI = GetComponentInParent<CompanionAI>();
        isPlayerOwned = companionAI == null;
        mainCam = Camera.main;
        if (isPlayerOwned)
        {
            reloadProgressUI = GetComponentInParent<ReloadProgressUI>();
            if (reloadProgressUI == null && transform.parent != null)
            {
                // สร้าง ReloadProgressUI บนตัว Player อัตโนมัติหากยังไม่ได้แปะ
                Transform ownerRoot = weaponVisualController != null ? weaponVisualController.transform : transform.root;
                reloadProgressUI = ownerRoot.GetComponent<ReloadProgressUI>() ?? ownerRoot.gameObject.AddComponent<ReloadProgressUI>();
            }
        }

        if (autoPresetShakeByType && weaponStats != null)
        {
            switch (weaponStats.type)
            {
                case WeaponType.Pistol:
                    cameraShakeIntensity = 0.02f;
                    cameraShakeDuration = 0.04f;
                    break;
                case WeaponType.AssaultRifle:
                    cameraShakeIntensity = 0.05f;
                    cameraShakeDuration = 0.06f;
                    break;
                case WeaponType.Shotgun:
                    cameraShakeIntensity = 0.20f;
                    cameraShakeDuration = 0.12f;
                    break;
            }
        }

        if (statusByLevelDict.Count == 0) InitializeStatusDictionary();
    }

    public void InitializeStatusDictionary()
    {
        statusByLevelDict.Clear();
        int maxLvl = weaponStats != null ? weaponStats.maxLevel : 5;

        for (int lvl = 1; lvl <= maxLvl; lvl++)
        {
            if (weaponStats != null)
            {
                statusByLevelDict[lvl] = weaponStats.GenerateStatus(lvl);
            }
            else
            {
                statusByLevelDict[lvl] = new WeaponStatus(
                    gameObject.name,
                    lvl,
                    10 + (lvl - 1) * 5,
                    12 + (lvl - 1) * 3,
                    0.25f,
                    1.5f,
                    100 * lvl,
                    behaviorType,
                    aoeRadius
                );
            }
        }

        UpdateCurrentStatusFromDictionary();
    }

    private void UpdateCurrentStatusFromDictionary()
    {
        if (statusByLevelDict.TryGetValue(currentLevel, out WeaponStatus status))
        {
            currentStatus = status;
        }
        else
        {
            currentStatus = new WeaponStatus(gameObject.name, currentLevel, 10, 12, 0.25f, 1.5f, 100, behaviorType, aoeRadius);
        }

        currentStatusDict = currentStatus.ToDictionary();
        currentAmmo = currentStatus.maxAmmo;
    }

    public void RestoreStats(int level, int ammo)
    {
        currentLevel = Mathf.Clamp(level, 1, weaponStats.maxLevel);
        InitializeStatusDictionary();
        currentAmmo = Mathf.Clamp(ammo, 0, MaxAmmo);
    }

    private void OnDisable()
    {
        isReloading = false;
        weaponVisualController?.SetReloading(false);
        if (isPlayerOwned) reloadProgressUI?.Hide();
    }

    public bool CanFire()
    {
        if (isReloading) return false;
        if (Time.time < nextFireTime) return false;
        if (currentAmmo <= 0) return false;
        return true;
    }

    public void Fire()
    {
        if (!CanFire())
        {
            if (currentAmmo <= 0 && !isReloading)
            {
                StartReloadCoroutine();
            }
            return;
        }

        if (weaponVisualController == null) weaponVisualController = GetComponentInParent<WeaponVisualController>();
        Transform active3DFirePoint = (weaponVisualController != null && weaponStats != null)
            ? weaponVisualController.GetFirePoint(weaponStats.type)
            : null;

        Transform spawnSource = active3DFirePoint != null ? active3DFirePoint : firePoint;
        if (spawnSource == null) return;

        float fireInterval = currentStatus.fireInterval > 0 ? currentStatus.fireInterval : 0.25f;
        nextFireTime = Time.time + fireInterval;

        Vector3 spawnPos = new Vector3(spawnSource.position.x, spawnSource.position.y, 0f);
        // คำนวณทิศทางการยิงสด ๆ จาก spawnPos ไปยังเป้าหมาย (ไม่ใช้ firePoint.rotation เพื่อกันการเพี้ยนจากแรงดีดมือ)
        Quaternion baseRotation = ComputeAimRotationFrom(spawnPos);

        bool isShotgun = weaponStats != null && weaponStats.type == WeaponType.Shotgun;
        int pellets = isShotgun ? Mathf.Clamp(Mathf.Max(6, weaponStats.pelletCount), 6, 8) : 1;
        float spread = weaponStats != null ? weaponStats.spreadAngle : 6f;
        float halfSpread = Mathf.Min(3f, spread * 0.5f);

        for (int i = 0; i < pellets; i++)
        {
            if (isShotgun)
            {
                // สุ่มมุมกระจายแคบ (-3 ถึง +3 องศา) ให้ลูกปรายเกาะกลุ่มแน่นเข้าเป้า
                float randomAngle = Random.Range(-halfSpread, halfSpread);
                Vector3 randomOffset = new Vector3(Random.Range(-0.04f, 0.04f), Random.Range(-0.04f, 0.04f), 0f);
                float speedMultiplier = Random.Range(0.92f, 1.08f);
                FireProjectile(spawnPos + randomOffset, baseRotation * Quaternion.Euler(0f, 0f, randomAngle), speedMultiplier);
            }
            else
            {
                FireProjectile(spawnPos, baseRotation, 1f);
            }
        }

        currentAmmo--;
        if (visual3D == null) visual3D = GetComponentInParent<CharacterVisual3D>();
        visual3D?.TriggerShoot();

        if (weaponStats != null)
        {
            visual3D?.TriggerShoulderRecoil(weaponStats.type);
            weaponVisualController?.PlayMuzzleFlash(weaponStats.type);
            weaponVisualController?.PlayRecoil(weaponStats.type);
            if (weaponAudioController == null) weaponAudioController = GetComponentInParent<WeaponAudioController>();
            weaponAudioController?.PlayShootSound(weaponStats.type);
        }

        if (isPlayerOwned && cameraShakeIntensity > 0f)
        {
            CameraShake.GetOrCreate()?.Shake(cameraShakeIntensity, cameraShakeDuration);
        }

        if (currentAmmo <= 0)
        {
            StartReloadCoroutine();
        }
    }

    private Quaternion ComputeAimRotationFrom(Vector3 spawnPos)
    {
        Vector2 direction = Vector2.left;

        if (isPlayerOwned)
        {
            if (mainCam == null) mainCam = Camera.main;
            if (mainCam != null)
            {
                Vector3 mouseWorld = mainCam.ScreenToWorldPoint(Input.mousePosition);
                Vector2 rawDir = (Vector2)mouseWorld - (Vector2)spawnPos;
                if (rawDir.sqrMagnitude > 0.0001f)
                {
                    direction = rawDir.normalized;
                }
            }
        }
        else if (companionAI != null && companionAI.CurrentTargetPosition.HasValue)
        {
            Vector2 rawDir = (Vector2)companionAI.CurrentTargetPosition.Value - (Vector2)spawnPos;
            if (rawDir.sqrMagnitude > 0.0001f)
            {
                direction = rawDir.normalized;
            }
        }

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        if (isPlayerOwned && angle > -90f && angle < 90f)
        {
            angle = angle >= 0f ? 90f : -90f;
        }

        // Bullet เคลื่อนที่ตามแกน Vector3.left จึงชดเชยมุม +180 องศาให้ตรงกับทิศทางเป้าหมาย
        return Quaternion.Euler(0f, 0f, angle + 180f);
    }

    private void FireProjectile(Vector3 spawnPos, Quaternion rotation, float speedMultiplier = 1f)
    {
        GameObject bulletObj = null;
        if (BulletPool.Instance != null)
        {
            bulletObj = BulletPool.Instance.SpawnBullet(spawnPos, rotation);
        }
        else if (bulletPrefab != null)
        {
            bulletObj = Instantiate(bulletPrefab, spawnPos, rotation);
        }

        if (bulletObj != null)
        {
            Bullet bullet = bulletObj.GetComponent<Bullet>();
            if (bullet != null)
            {
                bullet.Configure(CurrentDamage, CurrentStatus.behaviorType, CurrentStatus.aoeRadius, speedMultiplier);
            }
        }
    }

    public void Reload()
    {
        if (!isReloading && currentAmmo < MaxAmmo)
        {
            StartReloadCoroutine();
        }
    }

    private void StartReloadCoroutine()
    {
        if (reloadCoroutine != null) StopCoroutine(reloadCoroutine);
        reloadCoroutine = StartCoroutine(ReloadRoutine());
    }

    public void RefillAmmoAndCancelReload()
    {
        if (reloadCoroutine != null)
        {
            StopCoroutine(reloadCoroutine);
            reloadCoroutine = null;
        }

        isReloading = false;
        if (statusByLevelDict.Count == 0) InitializeStatusDictionary();
        currentAmmo = MaxAmmo;

        if (weaponVisualController == null) weaponVisualController = GetComponentInParent<WeaponVisualController>();
        weaponVisualController?.SetReloading(false);

        if (isPlayerOwned)
        {
            reloadProgressUI?.Hide();
        }
    }

    private IEnumerator ReloadRoutine()
    {
        isReloading = true;

        // 1. เอียงปืน 3D ในมือลง 40-45 องศา (ไม่ใช้แอนิเมชัน Reload จาก Animator)
        if (weaponVisualController == null) weaponVisualController = GetComponentInParent<WeaponVisualController>();
        weaponVisualController?.SetReloading(true);

        // 2. เล่นเสียงรีโหลดของปืนกระบอกนี้
        if (weaponAudioController == null) weaponAudioController = GetComponentInParent<WeaponAudioController>();
        if (weaponAudioController != null)
        {
            weaponAudioController.PlayReloadSound(weaponStats ? weaponStats.type : WeaponType.Pistol, reloadSoundClip);
        }
        else if (reloadSoundClip != null)
        {
            AudioSource.PlayClipAtPoint(reloadSoundClip, transform.position);
        }

        // 3. อัปเดตหลอดวงกลม Reload Progress UI (เฉพาะ Player)
        float duration = Mathf.Max(0.05f, CurrentReloadTime);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            if (isPlayerOwned)
            {
                reloadProgressUI?.SetProgress(elapsed / duration);
            }
            yield return null;
        }

        currentAmmo = MaxAmmo;
        isReloading = false;

        // ดีดปืนกลับขึ้นมาเล็งตรงทันที และซ่อนหลอด UI
        weaponVisualController?.SetReloading(false);
        if (isPlayerOwned) reloadProgressUI?.Hide();
    }

    public bool Upgrade()
    {
        int maxLvl = weaponStats != null ? weaponStats.maxLevel : 5;
        if (currentLevel >= maxLvl) return false;

        currentLevel++;
        UpdateCurrentStatusFromDictionary();
        Debug.Log($"[Weapon] อัปเกรดสำเร็จ! เลเวล: {currentLevel} ดาเมจ: {CurrentDamage} พฤติกรรม: {BehaviorType}");
        return true;
    }

    public int GetNextUpgradeCost()
    {
        if (weaponStats == null || currentLevel >= weaponStats.maxLevel) return 0;

        if (statusByLevelDict.TryGetValue(currentLevel, out WeaponStatus status))
        {
            return status.upgradeCost;
        }

        return weaponStats.GetUpgradeCost(currentLevel);
    }
}
