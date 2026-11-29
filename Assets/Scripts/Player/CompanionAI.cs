using System.Collections.Generic;
using UnityEngine;

public class CompanionAI : MonoBehaviour
{
    [Header("Weapon and Position")]
    [SerializeField] private Weapon assignedWeapon;
    [SerializeField] private Transform gunPivot;
    [SerializeField] private float attackRange = 14f;
    [SerializeField] private float scanInterval = 0.2f;

    [Header("Current Target")]
    [SerializeField] private BaseEnemy currentTarget;

    [Header("Visual Variants (ถ้าใช้โมเดลลูก 3 แบบใน Prefab เดียว)")]
    [SerializeField] private GameObject[] variantModels;

    [Header("Humanized Timing (สุ่มจังหวะยิงไม่ให้พร้อมกันเป๊ะ)")]
    [SerializeField] private float minRandomShotDelay = 0.05f;
    [SerializeField] private float maxRandomShotDelay = 0.15f;

    private Equipment equipment;
    private CharacterVisual3D visual3D;
    private Transform currentTargetAimPoint;
    private float nextScanTime = 0f;
    private float nextAllowedShotTime = 0f;
    public Weapon AssignedWeapon => equipment != null ? equipment.CurrentWeapon : assignedWeapon;
    public Vector3? CurrentTargetPosition =>
        currentTarget == null || currentTarget.IsDead
            ? (Vector3?)null
            : (currentTargetAimPoint != null ? currentTargetAimPoint.position : currentTarget.transform.position);

    private void Awake()
    {
        equipment = GetComponent<Equipment>();
        visual3D = GetComponent<CharacterVisual3D>() ?? gameObject.AddComponent<CharacterVisual3D>();
        if (GetComponent<WeaponVisualController>() == null)
        {
            gameObject.AddComponent<WeaponVisualController>();
        }
        nextAllowedShotTime = Time.time + Random.Range(0f, maxRandomShotDelay);
    }

    public void SetVisualVariant(int postIndex)
    {
        if (variantModels == null || variantModels.Length == 0) return;

        int activeIdx = Mathf.Abs(postIndex) % variantModels.Length;
        for (int i = 0; i < variantModels.Length; i++)
        {
            if (variantModels[i] != null)
            {
                variantModels[i].SetActive(i == activeIdx);
            }
        }

        if (visual3D == null) visual3D = GetComponent<CharacterVisual3D>();
        visual3D?.RefreshModelReferences();
        GetComponent<WeaponVisualController>()?.SyncWithEquipment();
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;

        // ค้นหาเป้าหมายใหม่ทุก ๆ 0.2 วินาที หรือทันทีเมื่อเป้าหมายเดิมหายไป/ตาย
        bool targetInvalid = currentTarget == null || currentTarget.IsDead || !currentTarget.gameObject.activeInHierarchy;
        if (targetInvalid || Time.time >= nextScanTime)
        {
            FindNearestTarget();
            nextScanTime = Time.time + scanInterval;
        }

        if (currentTarget != null && !currentTarget.IsDead)
        {
            Vector3 targetPos = currentTargetAimPoint != null ? currentTargetAimPoint.position : currentTarget.transform.position;
            AimAtTarget(targetPos);
            visual3D?.FaceWorldPosition(targetPos);
            visual3D?.SetAimTarget(targetPos);
            AutoShoot();
        }
        else
        {
            visual3D?.FaceDefaultDirection();
            visual3D?.ClearAimTarget();
        }
    }

    public void FindNearestTarget()
    {
        if (currentTarget == null || currentTarget.IsDead || !currentTarget.gameObject.activeInHierarchy)
        {
            currentTarget = null;
            currentTargetAimPoint = null;
        }

        BaseEnemy nearestEnemy = null;
        float minDistanceSqr = attackRange * attackRange;
        Vector3 myPos = transform.position;

        if (WaveManager.Instance != null && WaveManager.Instance.ActiveEnemies != null)
        {
            List<BaseEnemy> enemies = WaveManager.Instance.ActiveEnemies;
            for (int i = 0; i < enemies.Count; i++)
            {
                BaseEnemy enemy = enemies[i];
                if (enemy == null || enemy.IsDead || !enemy.gameObject.activeInHierarchy) continue;

                float distSqr = (enemy.transform.position - myPos).sqrMagnitude;
                if (distSqr < minDistanceSqr)
                {
                    minDistanceSqr = distSqr;
                    nearestEnemy = enemy;
                }
            }
        }
        else
        {
            // Fallback กรณีทดสอบในฉากที่ไม่มี WaveManager: ค้นหาจาก Tag "Enemy"
            GameObject[] enemyObjs = GameObject.FindGameObjectsWithTag("Enemy");
            for (int i = 0; i < enemyObjs.Length; i++)
            {
                BaseEnemy enemy = enemyObjs[i].GetComponent<BaseEnemy>() ?? enemyObjs[i].GetComponentInParent<BaseEnemy>();
                if (enemy == null || enemy.IsDead || !enemy.gameObject.activeInHierarchy) continue;

                float distSqr = (enemy.transform.position - myPos).sqrMagnitude;
                if (distSqr < minDistanceSqr)
                {
                    minDistanceSqr = distSqr;
                    nearestEnemy = enemy;
                }
            }
        }

        currentTarget = nearestEnemy;
        currentTargetAimPoint = ResolveTargetHitbox(currentTarget);
    }

    private static Transform ResolveTargetHitbox(BaseEnemy enemy)
    {
        if (enemy == null) return null;
        Transform body = enemy.transform.Find("Body_Hitbox");
        if (body != null) return body;
        Transform head = enemy.transform.Find("Head_Hitbox");
        if (head != null) return head;
        Hitbox hb = enemy.GetComponentInChildren<Hitbox>();
        return hb != null ? hb.transform : enemy.transform;
    }

    private void AimAtTarget(Vector3 targetPos)
    {
        Transform aimTransform = gunPivot != null ? gunPivot : transform;
        Vector3 direction = targetPos - aimTransform.position;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        aimTransform.rotation = Quaternion.Euler(0f, 0f, angle + 180f);
    }

    private void AutoShoot()
    {
        Weapon weapon = AssignedWeapon;
        if (weapon == null) return;

        // ถ้ากระสุนหมดและยังไม่รีโหลด ให้สั่งยิงเพื่อเข้าสู่ท่า Reload ทันที
        if (weapon.CurrentAmmo <= 0 && !weapon.IsReloading)
        {
            weapon.Fire();
            return;
        }

        if (Time.time < nextAllowedShotTime || !weapon.CanFire()) return;

        weapon.Fire();
        float interval = weapon.CurrentStatus.fireInterval > 0f ? weapon.CurrentStatus.fireInterval : 0.25f;
        nextAllowedShotTime = Time.time + interval + Random.Range(minRandomShotDelay, maxRandomShotDelay);
    }
}

