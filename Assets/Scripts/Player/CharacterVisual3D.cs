using UnityEngine;

/// <summary>
/// ควบคุม Visual โมเดล 3D (Humanoid จาก Mixamo) ของ Player และ CompanionAI
/// แยกออกจากระบบ 2D Physics, Collider2D และ Logic การเดิน/ยิงเดิม
/// </summary>
public class CharacterVisual3D : MonoBehaviour
{
    [Header("3D Model & Animator References")]
    [Tooltip("Animator บน GameObject ลูกที่เป็นโมเดล 3D (หากเว้นว่างจะค้นหาจาก Child อัตโนมัติ)")]
    [SerializeField] private Animator animator;

    [Tooltip("Transform ของ GameObject ลูกที่เป็นโมเดล 3D สำหรับหมุนหันหน้า (หากเว้นว่างจะใช้ Transform ของ Animator)")]
    [SerializeField] private Transform modelRoot;

    [Header("3D Gun Models (Auto-Resolved under hand_r)")]
    [SerializeField] private GameObject m1911Model;
    [SerializeField] private GameObject benelliModel;
    [SerializeField] private GameObject m4Model;
    [SerializeField] private float turnSpeed = 12f;
    [SerializeField] private float defaultYawAngle = -90f; // หันซ้าย (-X) เข้าหาฝั่งซอมบี้

    [Header("Upper Body / Spine Aiming (LateUpdate)")]
    [Tooltip("เปิด/ปิดการหมุนกระดูกสันหลังช่วงอกตามเป้าหมายใน LateUpdate")]
    [SerializeField] private bool enableBoneAimOverride = true;
    [Tooltip("กระดูกสันหลังช่วงอก HumanBodyBones.Chest (หรือ spine_02 / spine_03)")]
    [SerializeField] private Transform chestBone;
    [SerializeField] private float minAimPitch = -45f;
    [SerializeField] private float maxAimPitch = 45f;
    [SerializeField] private float aimSmoothSpeed = 20f;
    [Tooltip("แกนหมุนก้ม-เงยใน World Space ให้ตรงกับ GunPivot ในหน้าจอ 2D (0, 0, -1)")]
    [SerializeField] private Vector3 worldPitchAxis = new Vector3(0f, 0f, -1f);

    [Header("Right Hand Finger Grip (LateUpdate)")]
    [Tooltip("ปรับท่ากำมือขวา (hand_r fingers) ให้โค้งจับด้ามปืนตามชนิดปืนที่ถืออยู่")]
    [SerializeField] private bool enableRightHandFingerGrip = true;
    [SerializeField] private Vector3 fingerCurlAxis = new Vector3(0f, 0f, 1f);
    [SerializeField] private Vector3 thumbCurlAxis = new Vector3(0f, 1f, 0f);
    [SerializeField] private float pistolFingerCurl = 48f;
    [SerializeField] private float shotgunFingerCurl = 40f;
    [SerializeField] private float rifleFingerCurl = 44f;
    [SerializeField] private float thumbCurlAngle = 30f;

    private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
    private static readonly int ShootHash = Animator.StringToHash("Shoot");
    private static readonly int ReloadHash = Animator.StringToHash("Reload");
    private static readonly int WeaponTypeHash = Animator.StringToHash("WeaponType");
    private static readonly int DieHash = Animator.StringToHash("Die");

    private Vector3 aimWorldTarget;
    private bool hasAimTarget;
    private bool isDead;
    private float currentAimPitch;
    private int currentWeaponTypeIndex;
    private float shoulderRecoilPitch;
    private float shoulderRecoilRecoverySpeed = 16f;

    private Transform[] rightFingerJoints;
    private Transform[] rightThumbJoints;

    private void Awake()
    {
        ResolveReferences();
        if (benelliModel != null) benelliModel.SetActive(false);
        if (m4Model != null) m4Model.SetActive(false);
    }

    private void Start()
    {
        ResolveReferences();

        Equipment equipment = GetComponent<Equipment>();
        if (equipment != null && equipment.CurrentWeapon != null && equipment.CurrentWeapon.Stats != null)
        {
            SetWeaponType(equipment.CurrentWeapon.Stats.type);
        }
        else
        {
            SetWeaponType(WeaponType.Pistol);
        }

        WeaponVisualController weaponVisual = GetComponent<WeaponVisualController>();
        if (weaponVisual != null)
        {
            weaponVisual.HideAllWeaponModels();
            weaponVisual.SyncWithEquipment();
        }
    }

    public void RefreshModelReferences()
    {
        animator = null;
        modelRoot = null;
        chestBone = null;
        ResolveReferences();

        Equipment equipment = GetComponent<Equipment>();
        if (equipment != null && equipment.CurrentWeapon != null && equipment.CurrentWeapon.Stats != null)
        {
            SetWeaponType(equipment.CurrentWeapon.Stats.type);
        }

        WeaponVisualController weaponVisual = GetComponent<WeaponVisualController>();
        if (weaponVisual != null)
        {
            weaponVisual.HideAllWeaponModels();
            weaponVisual.SyncWithEquipment();
        }
    }

    private void ResolveReferences()
    {
        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>(true);
        }

        if (animator != null)
        {
            animator.applyRootMotion = false;
            if (modelRoot == null)
            {
                modelRoot = animator.transform;
            }

            if (chestBone == null && animator.isHuman)
            {
                chestBone = animator.GetBoneTransform(HumanBodyBones.Chest)
                    ?? animator.GetBoneTransform(HumanBodyBones.UpperChest)
                    ?? animator.GetBoneTransform(HumanBodyBones.Spine);
            }

            if (chestBone == null)
            {
                foreach (Transform t in animator.GetComponentsInChildren<Transform>(true))
                {
                    if (string.Equals(t.name, "spine_02", System.StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(t.name, "spine_03", System.StringComparison.OrdinalIgnoreCase))
                    {
                        chestBone = t;
                        break;
                    }
                }
            }

            CacheRightHandFingers();
            ResolveGunModelsUnderHand();
        }
    }

    private void ResolveGunModelsUnderHand()
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            if (t == null) continue;
            string n = t.name.Trim();
            if (m1911Model == null && string.Equals(n, "M1911", System.StringComparison.OrdinalIgnoreCase))
                m1911Model = t.gameObject;
            else if (benelliModel == null && (
                string.Equals(n, "Bennelli_M4", System.StringComparison.OrdinalIgnoreCase) ||
                string.Equals(n, "Benelli_M4", System.StringComparison.OrdinalIgnoreCase) ||
                n.IndexOf("Bennelli", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Benelli", System.StringComparison.OrdinalIgnoreCase) >= 0))
                benelliModel = t.gameObject;
            else if (m4Model == null && string.Equals(n, "M4_8", System.StringComparison.OrdinalIgnoreCase))
                m4Model = t.gameObject;
        }
    }

    private void CacheRightHandFingers()
    {
        if (animator == null || !animator.isHuman) return;

        rightFingerJoints = new Transform[]
        {
            animator.GetBoneTransform(HumanBodyBones.RightIndexProximal),
            animator.GetBoneTransform(HumanBodyBones.RightIndexIntermediate),
            animator.GetBoneTransform(HumanBodyBones.RightIndexDistal),
            animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal),
            animator.GetBoneTransform(HumanBodyBones.RightMiddleIntermediate),
            animator.GetBoneTransform(HumanBodyBones.RightMiddleDistal),
            animator.GetBoneTransform(HumanBodyBones.RightRingProximal),
            animator.GetBoneTransform(HumanBodyBones.RightRingIntermediate),
            animator.GetBoneTransform(HumanBodyBones.RightRingDistal),
            animator.GetBoneTransform(HumanBodyBones.RightLittleProximal),
            animator.GetBoneTransform(HumanBodyBones.RightLittleIntermediate),
            animator.GetBoneTransform(HumanBodyBones.RightLittleDistal)
        };

        rightThumbJoints = new Transform[]
        {
            animator.GetBoneTransform(HumanBodyBones.RightThumbProximal),
            animator.GetBoneTransform(HumanBodyBones.RightThumbIntermediate),
            animator.GetBoneTransform(HumanBodyBones.RightThumbDistal)
        };
    }

    public void SetAimTarget(Vector3 worldPos)
    {
        aimWorldTarget = worldPos;
        hasAimTarget = true;
    }

    public void ClearAimTarget()
    {
        hasAimTarget = false;
    }

    private void LateUpdate()
    {
        if (animator == null || !animator.isActiveAndEnabled || isDead) return;

        // ส่งค่า WeaponType เข้า Animator ต่อเนื่องเพื่อให้ท่าถือปืนตรงกับปืนที่ถืออยู่เสมอ
        animator.SetInteger(WeaponTypeHash, currentWeaponTypeIndex);

        if (enableRightHandFingerGrip)
        {
            ApplyRightHandFingerGrip();
        }

        // ปิดการหมุนกระดูกทับ Animator ชั่วคราวหาก enableBoneAimOverride == false
        if (!enableBoneAimOverride) return;

        float targetPitch = 0f;
        float pitchSign = 1f;
        if (hasAimTarget)
        {
            Vector3 origin = chestBone != null ? chestBone.position : (modelRoot != null ? modelRoot.position : transform.position);
            Vector3 dir = aimWorldTarget - origin;

            float horizontalDist = Mathf.Max(0.01f, Mathf.Abs(dir.x));
            targetPitch = Mathf.Clamp(Mathf.Atan2(dir.y, horizontalDist) * Mathf.Rad2Deg, minAimPitch, maxAimPitch);
            pitchSign = dir.x > 0f ? -1f : 1f;
        }

        currentAimPitch = Mathf.Lerp(currentAimPitch, targetPitch * pitchSign, aimSmoothSpeed * Time.deltaTime);
        if (shoulderRecoilPitch > 0.01f)
        {
            shoulderRecoilPitch = Mathf.Lerp(shoulderRecoilPitch, 0f, shoulderRecoilRecoverySpeed * Time.deltaTime);
        }
        else
        {
            shoulderRecoilPitch = 0f;
        }

        float combinedPitch = Mathf.Clamp(currentAimPitch + shoulderRecoilPitch, minAimPitch - 10f, maxAimPitch + 10f);
        if (Mathf.Abs(combinedPitch) > 0.01f && worldPitchAxis.sqrMagnitude > 0.001f && chestBone != null)
        {
            // หมุนเฉพาะกระดูก Chest/Spine เพื่อให้ลำตัวช่วงบน ไหล่ซ้าย-ขวา และศีรษะก้ม-เงยไปด้วยกันทั้งชุด
            chestBone.rotation = Quaternion.AngleAxis(combinedPitch, worldPitchAxis.normalized) * chestBone.rotation;
        }
    }

    private void ApplyRightHandFingerGrip()
    {
        float fingerAngle = currentWeaponTypeIndex switch
        {
            1 => shotgunFingerCurl,
            2 => rifleFingerCurl,
            _ => pistolFingerCurl
        };

        if (rightFingerJoints != null && fingerCurlAxis.sqrMagnitude > 0.001f)
        {
            Quaternion fingerCurlRot = Quaternion.AngleAxis(fingerAngle, fingerCurlAxis.normalized);
            for (int i = 0; i < rightFingerJoints.Length; i++)
            {
                if (rightFingerJoints[i] != null)
                {
                    rightFingerJoints[i].localRotation *= fingerCurlRot;
                }
            }
        }

        if (rightThumbJoints != null && thumbCurlAxis.sqrMagnitude > 0.001f)
        {
            Quaternion thumbRot = Quaternion.AngleAxis(thumbCurlAngle, thumbCurlAxis.normalized);
            for (int i = 0; i < rightThumbJoints.Length; i++)
            {
                if (rightThumbJoints[i] != null)
                {
                    rightThumbJoints[i].localRotation *= thumbRot;
                }
            }
        }
    }

    public void SetMoving(bool isMoving)
    {
        if (animator == null || !animator.isActiveAndEnabled) return;
        animator.SetBool(IsMovingHash, isMoving);
    }

    public void TriggerShoot()
    {
        if (animator == null || !animator.isActiveAndEnabled) return;
        animator.SetTrigger(ShootHash);
    }

    public void TriggerReload()
    {
        if (animator == null || !animator.isActiveAndEnabled) return;
        animator.SetTrigger(ReloadHash);
    }

    public void SetWeaponType(WeaponType weaponType)
    {
        SetWeaponType((int)weaponType);
    }

    public void SetWeaponType(int weaponTypeIndex)
    {
        currentWeaponTypeIndex = weaponTypeIndex;

        if (m1911Model != null) m1911Model.SetActive(weaponTypeIndex == (int)WeaponType.Pistol);
        if (benelliModel != null) benelliModel.SetActive(weaponTypeIndex == (int)WeaponType.Shotgun);
        if (m4Model != null) m4Model.SetActive(weaponTypeIndex == (int)WeaponType.AssaultRifle);

        if (animator == null || !animator.isActiveAndEnabled) return;
        animator.SetInteger(WeaponTypeHash, currentWeaponTypeIndex);
    }

    public void TriggerDie()
    {
        if (isDead) return;
        isDead = true;
        hasAimTarget = false;

        if (animator == null || !animator.isActiveAndEnabled) return;
        animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        animator.SetBool(IsMovingHash, false);
        animator.SetTrigger(DieHash);
        // The survivor controller has no death clip. Pose the visual without moving the collider.
        if (!animator.HasState(0, Animator.StringToHash("Base Layer.Die")) && modelRoot)
            StartCoroutine(FallAtBarricade());
    }

    private System.Collections.IEnumerator FallAtBarricade()
    {
        Transform body = modelRoot;
        Quaternion upright = body.rotation;
        Quaternion fallen = Quaternion.AngleAxis(77f, Vector3.forward) * upright;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.95f)
        {
            body.rotation = Quaternion.Slerp(upright, fallen, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        body.rotation = fallen;
    }

    public void TriggerShoulderRecoil(WeaponType weaponType)
    {
        switch (weaponType)
        {
            case WeaponType.Shotgun:
                shoulderRecoilPitch = 10f;
                shoulderRecoilRecoverySpeed = 7.5f;
                break;
            case WeaponType.AssaultRifle:
                shoulderRecoilPitch = Mathf.Min(6f, shoulderRecoilPitch + 3.2f);
                shoulderRecoilRecoverySpeed = 18f;
                break;
            default:
                shoulderRecoilPitch = 2.2f;
                shoulderRecoilRecoverySpeed = 24f;
                break;
        }
    }

    /// <summary>
    /// หมุนเฉพาะ Child ที่เป็นโมเดล 3D หันเฉียงไปหาเป้าหมาย โดยล็อกแกน X และ Z ไม่ให้ตัวละครเอียง
    /// </summary>
    public void FaceWorldPosition(Vector3 targetWorldPos, bool instant = false)
    {
        if (modelRoot == null) return;

        Vector3 dir = targetWorldPos - modelRoot.position;
        if (dir.sqrMagnitude < 0.0001f) return;

        // คำนวณมุมเฉียงของเป้าหมายเทียบกับแนวราบเพื่อให้ตัวละครหันตามมุมยิงชัดเจนขึ้น
        float elevationAngle = Mathf.Atan2(dir.y, Mathf.Max(0.5f, Mathf.Abs(dir.x))) * Mathf.Rad2Deg;
        float baseYaw = dir.x >= 0f ? 90f : -90f;
        float yawOffset = dir.x >= 0f ? -elevationAngle * 1.4f : elevationAngle * 1.4f;
        float targetYaw = Mathf.Clamp(baseYaw + yawOffset, baseYaw - 45f, baseYaw + 45f);

        Quaternion targetRotation = Quaternion.Euler(0f, targetYaw, 0f);

        if (instant)
        {
            modelRoot.rotation = targetRotation;
        }
        else
        {
            modelRoot.rotation = Quaternion.Slerp(modelRoot.rotation, targetRotation, turnSpeed * Time.deltaTime);
        }
    }

    /// <summary>
    /// หมุนโมเดล 3D กลับไปทิศทางตั้งต้น (หันซ้ายเข้าหาแนวหน้า) โดยล็อกแกน X และ Z
    /// </summary>
    public void FaceDefaultDirection()
    {
        if (modelRoot == null) return;
        Quaternion targetRotation = Quaternion.Euler(0f, defaultYawAngle, 0f);
        modelRoot.rotation = Quaternion.Slerp(modelRoot.rotation, targetRotation, turnSpeed * Time.deltaTime);
    }
}
