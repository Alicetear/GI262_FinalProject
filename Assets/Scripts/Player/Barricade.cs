using System.Collections;
using UnityEngine;

public class Barricade : MonoBehaviour
{
    public static Barricade Instance { get; private set; }

    public const int StartingHealth = 450;

    [Header("Barricade Stats")]
    public int maxHealth = StartingHealth;
    private int currentHealth;

    [Header("Visual Damage States")]
    [Tooltip("สภาพสมบูรณ์ (เลือด > 60%)")]
    [SerializeField] private Sprite spriteFullHealth;
    [Tooltip("สภาพเริ่มพัง (เลือด <= 60% และ > 30%)")]
    [SerializeField] private Sprite spriteMediumDamage;
    [Tooltip("สภาพใกล้พังวิกฤต (เลือด <= 30%)")]
    [SerializeField] private Sprite spriteHeavyDamage;

    [Header("Hit Impact Feedback")]
    [SerializeField] private Color hitFlashColor = Color.red;
    [SerializeField] private float hitFlashDuration = 0.1f;

    [Header("ระบบสีกำแพงสำรอง (กรณีไม่ได้ใส่ Sprite)")]
    [SerializeField] private Gradient healthGradient;

    private SpriteRenderer spriteRenderer;
    private Coroutine flashCoroutine;

    [Header("Game Over")]
    [SerializeField] private GameObject gameOverPanel; // Assign the game-over panel.

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        currentHealth = maxHealth;
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        if (currentHealth <= 0) currentHealth = maxHealth;
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        UpdateWallVisual();
    }

    public void RestoreHealth(int hp, int maximum)
    {
        maxHealth = maximum;
        currentHealth = hp;
        UpdateWallVisual();
    }

    public void TakeDamage(int damageAmount)
    {
        if (currentHealth <= 0) return;

        int previousHealth = currentHealth;
        currentHealth -= damageAmount;
        if (currentHealth < 0) currentHealth = 0;
        Debug.Log($"Barricade hit. HP: {currentHealth}/{maxHealth}.");

        UpdateWallVisual();
        TriggerHitFlash();
        if (currentHealth < previousHealth)
        {
            NightAudio.PlayEffect(CombatSoundSet.Current?.barricadeHit);
            float criticalHealth = maxHealth * 0.3f;
            if (currentHealth > 0 && previousHealth > criticalHealth && currentHealth <= criticalHealth)
                NightAudio.PlayEffect(CombatSoundSet.Current?.barricadeCritical);
        }

        if (currentHealth <= 0)
        {
            TriggerGameOver();
        }
    }

    public void RepairBarricade(int amount)
    {
        if (currentHealth >= maxHealth) return;
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        Debug.Log($"Barricade repaired. HP: {currentHealth}/{maxHealth}.");
        UpdateWallVisual();
    }

    public void Heal(int amount) => RepairBarricade(amount);

    public void UpgradeMaxHP(int amount)
    {
        maxHealth += amount;
        currentHealth += amount;
        Debug.Log($"Barricade upgraded. New maximum HP: {maxHealth}.");
        UpdateWallVisual();
    }

    private void UpdateWallVisual()
    {
        if (spriteRenderer == null) return;

        float hpPercent = maxHealth > 0 ? (float)currentHealth / maxHealth : 0f;

        if (hpPercent > 0.6f)
        {
            if (spriteFullHealth != null) spriteRenderer.sprite = spriteFullHealth;
        }
        else if (hpPercent > 0.3f && hpPercent <= 0.6f)
        {
            if (spriteMediumDamage != null) spriteRenderer.sprite = spriteMediumDamage;
        }
        else
        {
            if (spriteHeavyDamage != null) spriteRenderer.sprite = spriteHeavyDamage;
        }

        // หากไม่ได้ใส่ Sprite 3 ระดับไว้ ให้ใช้ Gradient เดิมเป็น Fallback
        bool hasAnyDamageSprite = spriteFullHealth != null || spriteMediumDamage != null || spriteHeavyDamage != null;
        if (!hasAnyDamageSprite && healthGradient != null)
        {
            spriteRenderer.color = healthGradient.Evaluate(hpPercent);
        }
        else if (flashCoroutine == null)
        {
            spriteRenderer.color = Color.white;
        }
    }

    private void TriggerHitFlash()
    {
        if (spriteRenderer == null || !gameObject.activeInHierarchy) return;

        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
        }
        flashCoroutine = StartCoroutine(HitFlashRoutine());
    }

    private IEnumerator HitFlashRoutine()
    {
        spriteRenderer.color = hitFlashColor;
        yield return new WaitForSecondsRealtime(hitFlashDuration);

        bool hasAnyDamageSprite = spriteFullHealth != null || spriteMediumDamage != null || spriteHeavyDamage != null;
        if (!hasAnyDamageSprite && healthGradient != null)
        {
            float hpPercent = maxHealth > 0 ? (float)currentHealth / maxHealth : 0f;
            spriteRenderer.color = healthGradient.Evaluate(hpPercent);
        }
        else
        {
            spriteRenderer.color = Color.white;
        }

        flashCoroutine = null;
    }

    private IEnumerator CollapseWall()
    {
        // The battle is over and time is frozen. Settle the damaged timbers into a low pile.
        Vector3 original = transform.localScale;
        Vector3 collapsed = new Vector3(original.x, original.y * 0.2f, original.z);
        for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 0.65f)
        {
            transform.localScale = Vector3.Lerp(original, collapsed, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        transform.localScale = collapsed;
    }

    private IEnumerator PlayDefeatSounds()
    {
        var clips = CombatSoundSet.Current;
        if (!clips) yield break;
        NightAudio.PlayEffect(clips.barricadeCollapse);
        if (!clips.gameOverSting) yield break;
        if (clips.barricadeCollapse) yield return new WaitForSecondsRealtime(clips.barricadeCollapse.length);
        NightAudio.PlayEffect(clips.gameOverSting);
    }

    private void TriggerGameOver()
    {
        Debug.Log("Barricade destroyed. Game over.");
        StartCoroutine(PlayDefeatSounds());
        StartCoroutine(CollapseWall());

        if (GameManager.Instance != null)
        {
            GameManager.Instance.TriggerGameOver();
        }

        foreach (CharacterVisual3D visual in FindObjectsByType<CharacterVisual3D>())
        {
            visual?.TriggerDie();
        }

        Time.timeScale = 0f;
        EndingScreen.Show(gameOverPanel, false, 0.85f);
    }
}
