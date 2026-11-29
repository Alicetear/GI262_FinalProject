using UnityEngine;

public class PlayerShooting : MonoBehaviour
{
    [Header("Shooting Settings")]
    [SerializeField] private GameObject bulletPrefab; // Bullet prefab.
    [SerializeField] private Transform firePoint;     // Projectile spawn point at the muzzle.

    [Header("Single-Shot Timing")]
    [Tooltip("Minimum time in seconds between shots.")]
    [SerializeField] private float fireRate = 0.25f; 

    private float nextFireTime = 0f;

    private Equipment equipment;
    private CharacterVisual3D visual3D;

    private void Awake()
    {
        equipment = GetComponent<Equipment>();
        visual3D = GetComponent<CharacterVisual3D>() ?? gameObject.AddComponent<CharacterVisual3D>();
    }

    private void Update()
    {
        if (Time.timeScale == 0f || (WaveManager.Instance != null && WaveManager.Instance.PauseBlocksInput)) return;
        if (equipment != null && equipment.CurrentWeapon != null)
        {
            Weapon weapon = equipment.CurrentWeapon;
            bool automatic = weapon.Stats != null && weapon.Stats.type == WeaponType.AssaultRifle;
            if (automatic ? Input.GetMouseButton(0) : Input.GetMouseButtonDown(0)) weapon.Fire();
            if (Input.GetKeyDown(KeyCode.R)) equipment.CurrentWeapon.Reload();
            return;
        }
        // Fire once per click, subject to the fire interval.
        if (Input.GetMouseButtonDown(0) && Time.time >= nextFireTime)
        {
            Shoot();
            nextFireTime = Time.time + fireRate;
        }
    }

    private void Shoot()
    {
        if (firePoint == null)
        {
            Debug.LogWarning("Assign a Fire Point in the Inspector before shooting.");
            return;
        }

        Vector3 spawnPos = new Vector3(firePoint.position.x, firePoint.position.y, 0f);
        Quaternion spawnRot = Quaternion.Euler(0f, 0f, firePoint.eulerAngles.z);
        Camera cam = Camera.main;
        if (cam != null)
        {
            Vector3 mouseWorld = cam.ScreenToWorldPoint(Input.mousePosition);
            Vector2 dir = ((Vector2)mouseWorld - (Vector2)spawnPos).normalized;
            if (dir.sqrMagnitude > 0.0001f)
            {
                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                if (angle > -90f && angle < 90f) angle = angle >= 0f ? 90f : -90f;
                spawnRot = Quaternion.Euler(0f, 0f, angle + 180f);
            }
        }

        // Get a bullet from the FIFO pool.
        if (BulletPool.Instance != null)
        {
            BulletPool.Instance.SpawnBullet(spawnPos, spawnRot);
            visual3D?.TriggerShoot();
            return;
        }

        // Instantiate a bullet when there is no pool.
        if (bulletPrefab != null)
        {
            Instantiate(bulletPrefab, spawnPos, spawnRot);
            visual3D?.TriggerShoot();
        }
    }
}
