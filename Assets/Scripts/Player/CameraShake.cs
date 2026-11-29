using UnityEngine;

/// <summary>
/// ระบบสั่นกล้องแบบนุ่มนวลสำหรับตอน Player ยิงปืน
/// ใช้ LateUpdate เพื่อไม่ให้ตำแหน่งกล้องคลาดเคลื่อนสะสม
/// </summary>
public class CameraShake : MonoBehaviour
{
    public static CameraShake Instance { get; private set; }

    private Vector3 lastShakeOffset = Vector3.zero;
    private float shakeTimer = 0f;
    private float shakeDuration = 0.08f;
    private float shakeIntensity = 0.05f;

    public static CameraShake GetOrCreate()
    {
        if (Instance != null) return Instance;

        Camera mainCam = Camera.main;
        if (mainCam == null) return null;

        Instance = mainCam.GetComponent<CameraShake>();
        if (Instance == null)
        {
            Instance = mainCam.gameObject.AddComponent<CameraShake>();
        }
        return Instance;
    }

    private void Awake()
    {
        if (Instance == null) Instance = this;
    }

    public void Shake(float intensity, float duration)
    {
        if (intensity <= 0f || duration <= 0f) return;

        // หากมีแรงสั่นที่หนักกว่ากำลังเล่นอยู่ ไม่ให้แรงสั่นเบาไปทับ
        if (shakeTimer <= 0f || intensity >= shakeIntensity)
        {
            shakeIntensity = intensity;
            shakeDuration = duration;
            shakeTimer = duration;
        }
        else
        {
            shakeTimer = Mathf.Max(shakeTimer, duration * 0.5f);
        }
    }

    private void LateUpdate()
    {
        // คืนค่า offset ของเฟรมก่อนหน้าก่อนคำนวณใหม่ เพื่อไม่ให้กล้องเลื่อนหลุดตำแหน่ง
        if (lastShakeOffset != Vector3.zero)
        {
            transform.localPosition -= lastShakeOffset;
            lastShakeOffset = Vector3.zero;
        }

        if (shakeTimer > 0f)
        {
            shakeTimer -= Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(shakeTimer / Mathf.Max(0.001f, shakeDuration));
            float currentStrength = shakeIntensity * progress;

            Vector2 randomCircle = Random.insideUnitCircle * currentStrength;
            lastShakeOffset = new Vector3(randomCircle.x, randomCircle.y, 0f);
            transform.localPosition += lastShakeOffset;
        }
    }

    private void OnDisable()
    {
        if (lastShakeOffset != Vector3.zero)
        {
            transform.localPosition -= lastShakeOffset;
            lastShakeOffset = Vector3.zero;
        }
    }
}
