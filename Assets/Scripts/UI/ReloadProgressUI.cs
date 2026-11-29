using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// แสดงหลอดวงกลม (Image แบบ Filled Radial 360) เฉพาะตอน Player กำลังรีโหลด
/// หากไม่ได้ลาก UI Image มาใส่ ระบบจะสร้างหลอดวงกลม World-Space ใต้เท้าตัวละครให้อัตโนมัติ
/// </summary>
public class ReloadProgressUI : MonoBehaviour
{
    [Header("Reload Radial UI (Optional - สร้างให้อัตโนมัติหากเว้นว่าง)")]
    [SerializeField] private Image radialFillImage;
    [SerializeField] private GameObject uiRoot;
    [SerializeField] private bool followMouse = false;
    [SerializeField] private Vector3 feetOffset = new Vector3(0f, -0.95f, -0.2f);
    [SerializeField] private Vector2 worldSize = new Vector2(0.7f, 0.7f);
    [SerializeField] private Color fillColor = new Color(1f, 0.85f, 0.25f, 0.95f);
    [SerializeField] private Color backgroundColor = new Color(0f, 0f, 0f, 0.55f);

    private Camera mainCam;
    private static Sprite cachedRingSprite;

    private void Awake()
    {
        mainCam = Camera.main;
        EnsureUIExists();
        Hide();
    }

    private void EnsureUIExists()
    {
        if (radialFillImage != null)
        {
            if (uiRoot == null) uiRoot = radialFillImage.gameObject;
            radialFillImage.raycastTarget = false;
            radialFillImage.type = Image.Type.Filled;
            radialFillImage.fillMethod = Image.FillMethod.Radial360;
            radialFillImage.fillOrigin = (int)Image.Origin360.Top;
            radialFillImage.fillClockwise = true;
            return;
        }

        // สร้าง World-Space Canvas + วงกลม Radial 360 อัตโนมัติ (ไม่รับ Raycast เพื่อไม่ให้บังปุ่ม Shop)
        GameObject canvasObj = new GameObject("PlayerReloadRadialUI");
        canvasObj.transform.SetParent(transform, false);
        canvasObj.transform.localPosition = feetOffset;

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 10;

        RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();
        canvasRect.sizeDelta = worldSize;

        Sprite ringSprite = GetOrCreateRingSprite();

        // พื้นหลังวงกลมสีเข้ม
        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(canvasObj.transform, false);
        Image bgImage = bgObj.AddComponent<Image>();
        bgImage.sprite = ringSprite;
        bgImage.color = backgroundColor;
        bgImage.raycastTarget = false;
        RectTransform bgRect = bgObj.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        // หลอดความคืบหน้าแบบ Filled Radial 360
        GameObject fillObj = new GameObject("RadialFill");
        fillObj.transform.SetParent(canvasObj.transform, false);
        radialFillImage = fillObj.AddComponent<Image>();
        radialFillImage.sprite = ringSprite;
        radialFillImage.color = fillColor;
        radialFillImage.raycastTarget = false;
        radialFillImage.type = Image.Type.Filled;
        radialFillImage.fillMethod = Image.FillMethod.Radial360;
        radialFillImage.fillOrigin = (int)Image.Origin360.Top;
        radialFillImage.fillClockwise = true;
        radialFillImage.fillAmount = 0f;

        RectTransform fillRect = fillObj.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        uiRoot = canvasObj;
    }

    private static Sprite GetOrCreateRingSprite()
    {
        if (cachedRingSprite != null) return cachedRingSprite;

        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        float outerRadius = size * 0.46f;
        float innerRadius = size * 0.28f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), center);
                float alpha = (dist <= outerRadius && dist >= innerRadius) ? 1f : 0f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();

        cachedRingSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return cachedRingSprite;
    }

    public void SetProgress(float normalizedProgress)
    {
        if (uiRoot == null) EnsureUIExists();
        if (uiRoot != null && !uiRoot.activeSelf) uiRoot.SetActive(true);

        if (radialFillImage != null)
        {
            radialFillImage.fillAmount = Mathf.Clamp01(normalizedProgress);
        }

        UpdatePosition();
    }

    public void Hide()
    {
        if (radialFillImage != null) radialFillImage.fillAmount = 0f;
        if (uiRoot != null && uiRoot.activeSelf) uiRoot.SetActive(false);
    }

    private void LateUpdate()
    {
        if (Time.timeScale == 0f)
        {
            if (uiRoot != null && uiRoot.activeSelf) uiRoot.SetActive(false);
            return;
        }

        if (uiRoot != null && uiRoot.activeSelf)
        {
            UpdatePosition();
        }
    }

    private void UpdatePosition()
    {
        if (uiRoot == null) return;

        if (followMouse)
        {
            if (mainCam == null) mainCam = Camera.main;
            if (mainCam != null)
            {
                Vector3 mouseWorld = mainCam.ScreenToWorldPoint(Input.mousePosition);
                mouseWorld.z = feetOffset.z;
                uiRoot.transform.position = mouseWorld;
            }
        }
        else
        {
            uiRoot.transform.position = transform.position + feetOffset;
        }
    }
}
