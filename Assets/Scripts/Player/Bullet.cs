using System.Collections.Generic;
using UnityEngine;

public class Bullet : MonoBehaviour
{
    [SerializeField] private float speed = 48f;

    [Header("ตั้งค่าความแรงกระสุน")]
    [SerializeField] private int bulletDamage = 10;

    [Header("พฤติกรรมกระสุน (Single vs AOE)")]
    [SerializeField] private WeaponBehaviorType behaviorType = WeaponBehaviorType.Single;
    [SerializeField] private float aoeRadius = 2.5f;

    [Header("อายุขัยกระสุน (วินาที)")]
    [SerializeField] private float lifeTime = 2.5f;

    [Header("Bullet Tracer (ลำแสงความเร็วสูงแทนแท่งเหลือง)")]
    [SerializeField] private bool hideBoxSprite = true;
    [SerializeField] private float tracerTime = 0.06f;
    [SerializeField] private float tracerStartWidth = 0.055f;

    private TrailRenderer trailRenderer;
    private float defaultSpeed;
    private float lifeTimer;
    private bool hasHit;

    public int Damage => bulletDamage;
    public WeaponBehaviorType BehaviorType => behaviorType;
    public float AOERadius => aoeRadius;

    private void Awake()
    {
        defaultSpeed = speed;
        SetupTracerVisual();
    }

    private void OnEnable()
    {
        hasHit = false;
        lifeTimer = lifeTime;
        if (defaultSpeed > 0f) speed = defaultSpeed;

        // ล็อคตำแหน่ง Z = 0 และมุมหมุนเฉพาะแกน Z บนระนาบ 2D
        Vector3 pos = transform.position;
        pos.z = 0f;
        transform.position = pos;
        transform.rotation = Quaternion.Euler(0f, 0f, transform.eulerAngles.z);

        if (trailRenderer == null)
        {
            SetupTracerVisual();
        }

        // เคลียร์ TrailRenderer ทุกครั้งที่เกิดใหม่ เพื่อไม่ให้ลากเส้นค้างจากตำแหน่งเดิมใน Pool
        if (trailRenderer != null)
        {
            trailRenderer.Clear();
        }
    }

    private void SetupTracerVisual()
    {
        if (hideBoxSprite)
        {
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null) sr.enabled = false;
        }

        trailRenderer = GetComponentInChildren<TrailRenderer>();
        if (trailRenderer == null)
        {
            trailRenderer = gameObject.AddComponent<TrailRenderer>();
        }

        trailRenderer.time = tracerTime;
        trailRenderer.startWidth = tracerStartWidth;
        trailRenderer.endWidth = 0f;
        trailRenderer.numCornerVertices = 2;
        trailRenderer.numCapVertices = 2;

        if (trailRenderer.sharedMaterial == null)
        {
            Shader defaultShader = Shader.Find("Sprites/Default");
            if (defaultShader != null)
            {
                trailRenderer.material = new Material(defaultShader);
            }
        }

        // เส้นแสงบาง ๆ สีขาว-ส้ม จางหายเร็ว
        Gradient tracerGradient = new Gradient();
        tracerGradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(new Color(1f, 0.72f, 0.25f), 0.35f),
                new GradientColorKey(new Color(1f, 0.42f, 0.05f), 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(0.8f, 0.4f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        trailRenderer.colorGradient = tracerGradient;
    }

    private void Update()
    {
        if (hasHit) return;

        // บังคับให้อยู่บนระนาบ 2D (Z = 0, หมุนเฉพาะแกน Z) ตลอดเวลา
        float zAngleRad = transform.eulerAngles.z * Mathf.Deg2Rad;
        Vector2 moveDir = new Vector2(-Mathf.Cos(zAngleRad), -Mathf.Sin(zAngleRad)).normalized;
        float moveDistance = speed * Time.deltaTime;

        // Raycast ล่วงหน้ากันกระสุนความเร็วสูงทะลุ Hitbox (มองข้าม Layer EnemyMovement และรับเฉพาะ Hitbox)
        RaycastHit2D[] hits = Physics2D.RaycastAll(transform.position, moveDir, moveDistance);
        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D col = hits[i].collider;
            if (!IsValidHitboxCollider(col)) continue;

            transform.position = new Vector3(hits[i].point.x, hits[i].point.y, 0f);
            ProcessHit(col, hits[i].point, moveDir);
            return;
        }

        Vector3 nextPos = transform.position + new Vector3(moveDir.x * moveDistance, moveDir.y * moveDistance, 0f);
        nextPos.z = 0f;
        transform.position = nextPos;

        lifeTimer -= Time.deltaTime;
        if (lifeTimer <= 0f)
        {
            DestroyOrReturnBullet();
        }
    }

    public void SetDamage(int dmg)
    {
        bulletDamage = dmg;
    }

    public void SetSpeed(float newSpeed)
    {
        if (newSpeed > 0f) speed = newSpeed;
    }

    public void Configure(int dmg, WeaponBehaviorType behavior, float radius = 0f, float speedMultiplier = 1f)
    {
        bulletDamage = dmg;
        behaviorType = behavior;
        if (radius > 0f) aoeRadius = radius;
        speed = (defaultSpeed > 0f ? defaultSpeed : speed) * Mathf.Max(0.1f, speedMultiplier);
    }

    private static bool IsValidHitboxCollider(Collider2D col)
    {
        if (col == null) return false;

        int enemyMovementLayer = LayerMask.NameToLayer("EnemyMovement");
        if (enemyMovementLayer != -1 && col.gameObject.layer == enemyMovementLayer)
        {
            return false;
        }

        // รับดาเมจเฉพาะเมื่อชนกับ Collider ที่มีคอมโพเนนต์ Hitbox (Head_Hitbox / Body_Hitbox) เท่านั้น
        return col.GetComponent<Hitbox>() != null;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (hasHit) return;

        if (IsValidHitboxCollider(collision))
        {
            Vector2 hitPoint = collision.ClosestPoint(transform.position);
            if (hitPoint == Vector2.zero) hitPoint = transform.position;
            Vector2 bulletDir = transform.TransformDirection(Vector3.left);
            ProcessHit(collision, hitPoint, bulletDir);
        }
    }

    private void ProcessHit(Collider2D collision, Vector2 hitPoint, Vector2 bulletDir)
    {
        if (hasHit) return;
        hasHit = true;

        Hitbox targetHitbox = collision.GetComponent<Hitbox>();
        if (targetHitbox && targetHitbox.MainEnemy && !targetHitbox.MainEnemy.IsDead && WaveManager.Instance)
            WaveManager.Instance.Sound.HitZombie();

        if (behaviorType == WeaponBehaviorType.AOE)
        {
            ExplodeAOE();
        }
        else
        {
            // Single target hit (เป้าหมายเดี่ยว)
            if (targetHitbox != null)
            {
                targetHitbox.TakeHit(bulletDamage, hitPoint, bulletDir);
            }
            else
            {
                BaseEnemy enemy = collision.GetComponent<BaseEnemy>() ?? collision.GetComponentInParent<BaseEnemy>();
                if (enemy != null)
                {
                    enemy.TakeDamage(bulletDamage, hitPoint, bulletDir);
                }
            }
        }

        DestroyOrReturnBullet();
    }

    private void ExplodeAOE()
    {
        Collider2D[] colliders = Physics2D.OverlapCircleAll(transform.position, aoeRadius);
        HashSet<BaseEnemy> hitEnemies = new HashSet<BaseEnemy>();

        foreach (Collider2D col in colliders)
        {
            Vector2 hitPt = col.ClosestPoint(transform.position);
            Vector2 explodeDir = (hitPt - (Vector2)transform.position).normalized;
            if (explodeDir == Vector2.zero) explodeDir = Vector2.left;

            Hitbox hb = col.GetComponent<Hitbox>();
            if (hb != null && hb.MainEnemy != null)
            {
                if (!hitEnemies.Contains(hb.MainEnemy))
                {
                    hb.TakeHit(bulletDamage, hitPt, explodeDir);
                    hitEnemies.Add(hb.MainEnemy);
                }
                continue;
            }

            BaseEnemy enemy = col.GetComponent<BaseEnemy>();
            if (enemy != null && !hitEnemies.Contains(enemy))
            {
                enemy.TakeDamage(bulletDamage, hitPt, explodeDir);
                hitEnemies.Add(enemy);
            }
        }

        Debug.Log($"💥 [AOE Explosion] ระเบิดรัศมี {aoeRadius}! โดนศัตรู {hitEnemies.Count} ตัว (ดาเมจ: {bulletDamage})");
    }

    private void DestroyOrReturnBullet()
    {
        if (trailRenderer != null)
        {
            trailRenderer.Clear();
        }

        if (BulletPool.Instance != null)
        {
            BulletPool.Instance.ReturnBullet(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (behaviorType == WeaponBehaviorType.AOE)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, aoeRadius);
        }
    }
}
