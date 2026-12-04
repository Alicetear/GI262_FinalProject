using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum EnemyAttackType
{
    Melee, // โจมตีระยะประชิด (ต้องเดินถึงกำแพง) เช่น Walker, Runner, Fat
    Range  // โจมตีระยะไกล (หยุดยืนยิง/พ่นกรด) เช่น Spitter
}

public class BaseEnemy : MonoBehaviour
{
    [Header("ประเภทศัตรู (Data Classification: Melee vs Range)")]
    [SerializeField] protected EnemyAttackType attackType = EnemyAttackType.Melee;
    public EnemyAttackType AttackType => attackType;

    [Header("ตั้งค่าพื้นฐานศัตรู")]
    [SerializeField] protected int maxHealth = 30;
    protected int currentHealth;
    [SerializeField] protected float moveSpeed = 3f;
    [SerializeField] protected int attackDamage = 10;

    [Header("ระบบแอนิเมชัน (Animator จาก Child เช่น Visual 3D)")]
    [SerializeField] protected Animator animator;

    [Header("เอฟเฟกต์เลือดสาดและ Impact Flash")]
    [SerializeField] protected GameObject bloodVfxPrefab;
    [SerializeField] protected Color hitFlashColor = new Color(1f, 0.25f, 0.25f, 1f);
    [SerializeField] protected float hitFlashDuration = 0.06f;
    [SerializeField] protected float hitFlinchDistance = 0.08f;

    private Coroutine hitReactionCoroutine;
    private Vector3 visualRestPosition;
    private readonly List<Renderer> cachedRenderers = new List<Renderer>();
    private readonly List<Color> cachedBaseColors = new List<Color>();

    [Header("ตั้งค่าการโจมตี")]
    [SerializeField] protected float attackCooldown = 1.5f; // ความเร็วในการตี (วินาที/ครั้ง)
    protected float currentAttackTimer = 0f; // ตัวนับเวลา
    protected Barricade targetBarricade = null; // เก็บเป้าหมายกำแพงที่กำลังตีอยู่

    [Header("รางวัลเมื่อกำจัดได้ (Rewards)")]
    [SerializeField] protected int rewardCash = 15;
    [SerializeField] protected int rewardScrap = 5;
    [SerializeField] protected int rewardScore = 100;

    [Header("สถานะการมีชีวิตและหน่วงเวลาทำลาย")]
    protected bool overrideMovement = false;
    protected bool stopMovement = false;
    protected bool isMovementLocked = false;
    protected bool isStopped = false;
    protected bool canMove = true;
    protected bool hasReachedWall = false;
    protected bool isDead = false;
    [SerializeField] protected float deathDestroyDelay = 3.0f;
    protected Rigidbody2D rb;

    public bool IsDead => isDead;

    protected virtual void Awake()
    {
        // ดึง Animator จาก Child Object เผื่อกรณีใช้โมเดล 3D ซ้อนอยู่ใน Child "Visual"
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }
    }

    protected virtual void Start()
    {
        int completedNights = Mathf.Clamp(GameManager.Instance.CurrentNight - 1, 0, RunCheckpoint.CampaignNights - 1);
        // Each night adds 20% of the species' base HP, including the first night.
        int healthPercent = 120 + 20 * completedNights;
        maxHealth = Mathf.CeilToInt(maxHealth * healthPercent / 100f);
        currentHealth = maxHealth;
        rb = GetComponent<Rigidbody2D>();

        // ดึง Animator ซ้ำอีกครั้งใน Start เพื่อความแน่นอน
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (animator)
        {
            animator.applyRootMotion = false;
            visualRestPosition = animator.transform.localPosition;
        }
        CacheVisualRenderers();
        if (this is WalkerEnemy) NightAudio.PlayEffect(CombatSoundSet.Current?.walkerZombie);
        else if (this is FatZombie) NightAudio.PlayEffect(CombatSoundSet.Current?.fatZombie);

        // เมื่อเริ่มเดิน ให้เซ็ตแอนิเมชันเดิน (isAttacking = false)
        if (animator != null)
        {
            animator.SetBool("isAttacking", false);
        }
    }

    private void CacheVisualRenderers()
    {
        cachedRenderers.Clear();
        cachedBaseColors.Clear();
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        foreach (Renderer rend in renderers)
        {
            if (rend == null || rend is ParticleSystemRenderer || rend is TrailRenderer) continue;
            cachedRenderers.Add(rend);
            if (rend is SpriteRenderer sr)
            {
                cachedBaseColors.Add(sr.color);
            }
            else if (rend.material != null)
            {
                if (rend.material.HasProperty("_BaseColor"))
                    cachedBaseColors.Add(rend.material.GetColor("_BaseColor"));
                else if (rend.material.HasProperty("_Color"))
                    cachedBaseColors.Add(rend.material.GetColor("_Color"));
                else
                    cachedBaseColors.Add(Color.white);
            }
            else
            {
                cachedBaseColors.Add(Color.white);
            }
        }
    }

    protected virtual void FixedUpdate()
    {
        if (isDead || overrideMovement || stopMovement || isMovementLocked || isStopped || !canMove) return;

        // ถ้ายังไม่ถึงกำแพง ให้เดินหน้าไปทางขวาหา Barricade
        if (!hasReachedWall && rb != null)
        {
            Vector2 newPos = rb.position + Vector2.right * moveSpeed * Time.fixedDeltaTime;
            rb.MovePosition(newPos);
        }
    }

    protected virtual void Update()
    {
        if (isDead || overrideMovement) return;

        // เมื่อซอมบี้ถึงกำแพงแล้ว จะเข้าสู่ลูปโจมตีกำแพงตามคูลดาวน์ (เฉพาะ Melee)
        if (attackType == EnemyAttackType.Melee && hasReachedWall && targetBarricade != null)
        {
            currentAttackTimer -= Time.deltaTime;

            if (currentAttackTimer <= 0f)
            {
                AttackBarricade();
                currentAttackTimer = attackCooldown;
            }
        }

        if (stopMovement || isMovementLocked || isStopped || !canMove) return;
    }

    protected virtual void OnCollisionEnter2D(Collision2D collision)
    {
        if (isDead) return;
        HandleWallContact(collision.gameObject);
    }

    protected virtual void OnTriggerEnter2D(Collider2D other)
    {
        if (isDead) return;
        HandleWallContact(other.gameObject);
    }

    private void HandleWallContact(GameObject hitObj)
    {
        if (hasReachedWall) return;
        if (hitObj.CompareTag("Wall") || hitObj.GetComponent<Barricade>() != null || hitObj.GetComponentInParent<Barricade>() != null)
        {
            stopMovement = true;
            isMovementLocked = true;
            isStopped = true;
            canMove = false;
            hasReachedWall = true;
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
                rb.constraints = RigidbodyConstraints2D.FreezeAll;
            }

            // ถ้าเป็นซอมบี้ตีไกล (Range / SpitterZombie) ห้ามทำดาเมจชนกำแพงและห้าม Die() ให้เป็นหน้าที่ของกระสุนกรดแทน
            if (attackType == EnemyAttackType.Range || this is SpitterZombie)
            {
                return;
            }

            targetBarricade = hitObj.GetComponent<Barricade>() ?? hitObj.GetComponentInParent<Barricade>();

            // สั่งหยุดเดินและเล่นแอนิเมชันโจมตี
            if (animator != null)
            {
                animator.SetBool("isAttacking", true);
            }

            if (targetBarricade != null)
            {
                AttackBarricade();
                currentAttackTimer = attackCooldown;
            }
        }
    }

    protected virtual void AttackBarricade()
    {
        if (targetBarricade != null)
        {
            targetBarricade.TakeDamage(attackDamage);
            Debug.Log($"{gameObject.name} กำลังตีกำแพง! ดาเมจ: {attackDamage}");
        }
    }

    // ฟังก์ชันรับดาเมจพร้อมตำแหน่งปะทะและทิศทางกระสุนสำหรับสร้าง Blood VFX
    public virtual void TakeDamage(int damageAmount, Vector2 hitPoint, Vector2 hitDirection)
    {
        if (isDead) return;

        // 1. เสกเอฟเฟกต์เลือดสาด (Blood VFX) พุ่งสวนทางกับกระสุน
        SpawnBloodVFX(hitPoint, hitDirection);

        // 2. กะพริบสี + กระตุกตัวสั้น ๆ (Hit Flash & Flinch)
        TriggerHitReaction(hitDirection);

        // 3. ลดเลือด
        currentHealth -= damageAmount;
        if (currentHealth <= 0)
        {
            Die();
        }
    }

    // โอเวอร์โหลดรับดาเมจแบบเดิมเพื่อความเข้ากันได้
    public virtual void TakeDamage(int damageAmount)
    {
        TakeDamage(damageAmount, transform.position, Vector2.left);
    }

    protected virtual void SpawnBloodVFX(Vector2 hitPoint, Vector2 hitDirection)
    {
        // ทิศทางเลือดสาดให้พุ่งสวนทางกับกระสุน (-hitDirection)
        Vector2 sprayDir = -hitDirection.normalized;
        if (sprayDir == Vector2.zero) sprayDir = Vector2.right;

        float angle = Mathf.Atan2(sprayDir.y, sprayDir.x) * Mathf.Rad2Deg;
        Quaternion rotation = Quaternion.Euler(0f, 0f, angle);

        if (bloodVfxPrefab != null)
        {
            GameObject bloodObj = Instantiate(bloodVfxPrefab, hitPoint, rotation);
            Destroy(bloodObj, 1.5f);
        }
        else
        {
            SpawnProceduralImpactParticles(hitPoint, sprayDir);
        }
    }

    private void SpawnProceduralImpactParticles(Vector2 hitPoint, Vector2 sprayDir)
    {
        GameObject fxObj = new GameObject("ImpactSparks_Auto");
        fxObj.transform.position = new Vector3(hitPoint.x, hitPoint.y, -0.1f);

        ParticleSystem ps = fxObj.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.duration = 0.25f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 6.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.85f, 0.08f, 0.08f, 1f), new Color(1f, 0.45f, 0.1f, 1f));
        main.gravityModifier = 1.2f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 8) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 35f;
        shape.radius = 0.05f;
        float sprayAngle = Mathf.Atan2(sprayDir.y, sprayDir.x) * Mathf.Rad2Deg;
        fxObj.transform.rotation = Quaternion.Euler(0f, 0f, sprayAngle) * Quaternion.Euler(0f, 90f, 0f);

        var renderer = fxObj.GetComponent<ParticleSystemRenderer>();
        Shader particleShader = Shader.Find("Sprites/Default");
        if (renderer != null && particleShader != null)
        {
            renderer.material = new Material(particleShader);
        }

        ps.Play();
        Destroy(fxObj, 0.6f);
    }

    private void TriggerHitReaction(Vector2 hitDirection)
    {
        if (!gameObject.activeInHierarchy) return;
        if (hitReactionCoroutine != null)
        {
            StopCoroutine(hitReactionCoroutine);
        }
        hitReactionCoroutine = StartCoroutine(HitReactionRoutine(hitDirection));
    }

    private IEnumerator HitReactionRoutine(Vector2 hitDirection)
    {
        for (int i = 0; i < cachedRenderers.Count; i++)
        {
            SetRendererColor(cachedRenderers[i], hitFlashColor);
        }

        Transform visualTransform = animator != null && animator.transform != transform ? animator.transform : null;
        if (visualTransform != null)
        {
            Vector2 nudge = hitDirection.normalized * hitFlinchDistance;
            visualTransform.localPosition = visualRestPosition + new Vector3(nudge.x, nudge.y, 0f);
        }

        yield return new WaitForSeconds(hitFlashDuration);

        for (int i = 0; i < cachedRenderers.Count; i++)
        {
            SetRendererColor(cachedRenderers[i], cachedBaseColors[i]);
        }

        if (visualTransform != null)
        {
            visualTransform.localPosition = visualRestPosition;
        }

        hitReactionCoroutine = null;
    }

    private void SetRendererColor(Renderer rend, Color color)
    {
        if (rend == null) return;
        if (rend is SpriteRenderer sr)
        {
            sr.color = color;
        }
        else if (rend.material != null)
        {
            if (rend.material.HasProperty("_BaseColor"))
                rend.material.SetColor("_BaseColor", color);
            else if (rend.material.HasProperty("_Color"))
                rend.material.SetColor("_Color", color);
        }
    }

    protected virtual void Die()
    {
        if (isDead) return;
        isDead = true;
        var clips = CombatSoundSet.Current;
        if (clips) NightAudio.PlayEffect(this is FatZombie && clips.fatZombieDeath ? clips.fatZombieDeath : clips.zombieDeath);
        canMove = false;

        // 1. หยุดฟิสิกส์และการตกพื้นทันที ป้องกันแรงโน้มถ่วงดึงซอมบี้ร่วงทะลุพื้นหลังปิด Collider
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.simulated = false; // ปิดการคำนวณฟิสิกส์
        }

        // 2. ปิด Collider2D ทั้งหมดบนตัวแม่และตัวลูก (Head_Hitbox, Body_Hitbox)
        Collider2D[] allColliders = GetComponentsInChildren<Collider2D>();
        foreach (var col in allColliders)
        {
            col.enabled = false;
        }

        // 3. สุ่มขยับตำแหน่งแกน Z เล็กน้อย ป้องกันโมเดล 3D ซ้อนทับกันจนภาพกระพริบ (Z-Fighting)
        Vector3 pos = transform.position;
        pos.z += Random.Range(-0.25f, 0.25f);
        transform.position = pos;

        // 4. สั่ง Animator เปลี่ยนไปเล่นแอนิเมชันตาย (isAttacking = false, Die = true)
        if (animator != null)
        {
            animator.SetBool("isAttacking", false);
            animator.SetBool("Die", true);
        }

        // 5. แจ้งเตือน WaveManager และระบบเงิน/คะแนน ทันที
        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddCurrency(CurrencyType.Cash, rewardCash);
            GameManager.Instance.AddCurrency(CurrencyType.Scrap, rewardScrap);
            GameManager.Instance.AddScore(rewardScore);
        }

        if (WaveManager.Instance != null)
        {
            // ส่งศพไปลงทะเบียนเก็บไว้ในฉากระหว่าง Wave
            WaveManager.Instance.RegisterCorpse(gameObject);
            WaveManager.Instance.OnEnemyKilled(this);
        }
        else
        {
            Destroy(gameObject, deathDestroyDelay);
        }
    }
}
