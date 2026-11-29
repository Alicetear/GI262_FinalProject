using UnityEngine;

public class PlayerAim : MonoBehaviour
{
    private Camera mainCam;
    private CharacterVisual3D visual3D;

    [Header("Aim Angle")]
    public float rotationOffset = 180f; // Use a 180-degree offset for sprites facing the opposite direction.

    private void Start()
    {
        mainCam = Camera.main;
        visual3D = GetComponentInParent<CharacterVisual3D>();
    }

    private void Update()
    {
        if (Time.timeScale == 0f || (WaveManager.Instance != null && WaveManager.Instance.PauseBlocksInput)) return;
        if (mainCam == null) mainCam = Camera.main;
        if (mainCam == null) return;

        Vector3 mousePos = mainCam.ScreenToWorldPoint(Input.mousePosition);
        mousePos.z = 0f;
        Vector3 lookDir = mousePos - transform.position;

        float angle = Mathf.Atan2(lookDir.y, lookDir.x) * Mathf.Rad2Deg;

        // Limit aim to the left half of the screen (90 to 180 or -180 to -90 degrees).
        if (angle > -90 && angle < 90)
        {
            angle = angle >= 0f ? 90f : -90f;
        }

        transform.rotation = Quaternion.Euler(0f, 0f, angle + rotationOffset);

        if (visual3D == null) visual3D = GetComponentInParent<CharacterVisual3D>();
        visual3D?.SetAimTarget(mousePos);
    }
}