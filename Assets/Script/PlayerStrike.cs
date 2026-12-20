using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Class StrikeStats đã chuyển sang PlayerData.cs.
// Thông số chém lấy từ PlayerData.strike (sửa thông số ở PlayerData).

public class PlayerStrike : MonoBehaviour
{
    [Header("Phím chém")]
    public KeyCode keyBind = KeyCode.Mouse0;

    [Header("Chỉ số chém (tự lấy từ PlayerData.strike, chỉ để xem)")]
    public StrikeStats stats;

    [Header("Vùng chém")]
    public Transform attackPoint;      // Để trống = tự tìm GameObject con tên "AttackPoint"
    public LayerMask enemyLayer;       // Chọn Layer của quái (để trống = chém mọi thứ)

    [Header("Animation (kéo Animator vào)")]
    public Animator animator;              // Kéo Animator của Player vào đây
    public string attackTrigger = "Attack"; // Tên Trigger trong Animator Controller

    // Bật nếu muốn gây sát thương đúng khung hình chém bằng Animation Event
    // (thêm Event gọi hàm DealDamage() trong clip chém)
    public bool useAnimationEvent = false;

    [Header("Hiệu ứng đường kiếm (vẽ bằng code, không cần animation)")]
    public float slashDuration = 0.18f;    // Thời gian 1 đường chém (giây)
    public Color slashColor = new Color(0.4f, 0.8f, 1f, 0.7f); // Màu quầng sáng quanh lõi trắng

    private const int SLASH_POINTS = 24;         // Số điểm tạo đường cong (càng nhiều càng mịn)
    private const float SLASH_START_ANGLE = 100f; // Bắt đầu ở trên đầu
    private const float SLASH_END_ANGLE = -80f;   // Kết thúc ở dưới chân

    private LineRenderer slashGlow;     // Quầng sáng màu, rộng
    private LineRenderer slashCore;     // Lõi trắng, mảnh
    private Material slashMaterial;
    private Coroutine slashRoutine;

    private PlayerScript playerScript;  // Để biết nhân vật đang quay bên nào
    private float nextAttackTime = 0f;

    void Start()
    {
        // Lấy thông số từ PlayerData (dùng chung object nên nâng cấp ở PlayerData là áp dụng luôn)
        stats = PlayerData.strike;

        if (animator == null) animator = GetComponent<Animator>();
        if (attackPoint == null) attackPoint = FindAttackPoint();
        playerScript = GetComponent<PlayerScript>();
    }

    // Tìm GameObject con tên "AttackPoint" (kể cả con của con). Không có thì dùng vị trí Player.
    Transform FindAttackPoint()
    {
        foreach (Transform child in GetComponentsInChildren<Transform>(true))
        {
            if (child != transform && child.name == "AttackPoint") return child;
        }

        Debug.LogWarning("PlayerStrike: không tìm thấy GameObject con tên \"AttackPoint\", dùng vị trí Player", this);
        return transform;
    }

    void Update()
    {
        // Đang mở UI chọn/nâng cấp skill thì không chém
        if (LevelManager.IsUIOpen) return;

        if (Input.GetKeyDown(keyBind) && Time.time >= nextAttackTime)
        {
            Strike();
            nextAttackTime = Time.time + stats.strikeCooldown;
        }
    }

    // AttackPoint có đặt lệch sang một bên Player không (đặt ngay giữa thì không cần đổi bên)
    bool IsAttackPointOffset()
    {
        return playerScript != null && attackPoint != transform && attackPoint.IsChildOf(transform)
            && Mathf.Abs(transform.InverseTransformPoint(attackPoint.position).x) > 0.01f;
    }

    // Chuyển AttackPoint sang phía trước mặt nhân vật
    void MoveAttackPointToFront()
    {
        if (!IsAttackPointOffset()) return;

        Vector3 local = transform.InverseTransformPoint(attackPoint.position);
        local.x = Mathf.Abs(local.x) * (playerScript.IsFacingLeft ? -1f : 1f);
        attackPoint.position = transform.TransformPoint(local);
    }

    void Strike()
    {
        MoveAttackPointToFront();

        // Chạy animation chém
        if (animator != null && !string.IsNullOrEmpty(attackTrigger))
        {
            animator.SetTrigger(attackTrigger);
        }

        PlaySlashEffect();

        // Nếu không dùng Animation Event thì gây sát thương ngay
        if (!useAnimationEvent)
        {
            DealDamage();
        }
    }

    // Hàm này public để Animation Event có thể gọi
    public void DealDamage()
    {
        Collider2D[] hits;
        if (enemyLayer.value == 0)
            hits = Physics2D.OverlapCircleAll(attackPoint.position, stats.range);
        else
            hits = Physics2D.OverlapCircleAll(attackPoint.position, stats.range, enemyLayer);

        // Tránh trừ máu 2 lần nếu quái có nhiều Collider
        HashSet<Enemy> damaged = new HashSet<Enemy>();

        foreach (Collider2D hit in hits)
        {
            Enemy enemy = hit.GetComponentInParent<Enemy>();
            if (enemy != null && !damaged.Contains(enemy))
            {
                enemy.health -= stats.damage;
                damaged.Add(enemy);
                Debug.Log("Chém trúng " + enemy.name + " - Máu còn: " + enemy.health);
            }
        }
    }

    // ================== HIỆU ỨNG ĐƯỜNG KIẾM ==================

    void PlaySlashEffect()
    {
        if (slashGlow == null) CreateSlashLines();

        float side = 1f;
        if (IsAttackPointOffset())
        {
            // AttackPoint ở trước mặt -> đường kiếm chém theo hướng nhân vật đang quay
            if (playerScript.IsFacingLeft) side = -1f;
        }
        else
        {
            // AttackPoint ở giữa Player -> đường kiếm chém về phía chuột
            Camera cam = Camera.main;
            if (cam != null && cam.ScreenToWorldPoint(Input.mousePosition).x < attackPoint.position.x) side = -1f;
        }

        if (slashRoutine != null) StopCoroutine(slashRoutine);
        slashRoutine = StartCoroutine(SlashRoutine(side));
    }

    IEnumerator SlashRoutine(float side)
    {
        slashGlow.enabled = true;
        slashCore.enabled = true;

        float time = 0f;
        while (time < slashDuration)
        {
            float t = time / slashDuration;

            // Mũi kiếm lao xuống trước (nhanh rồi chậm dần), đuôi vệt kiếm đuổi theo sau
            float head = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.6f), 3f);
            float tail = Mathf.Clamp01((t - 0.3f) / 0.7f);
            float thickness = 1f - t * t; // Mảnh dần rồi biến mất

            DrawSlash(side, tail, head, thickness);

            yield return null;
            time += Time.deltaTime;
        }

        HideSlash();
    }

    // Vẽ phần cung tròn từ tail đến head (0 = trên đầu, 1 = dưới chân)
    void DrawSlash(float side, float tail, float head, float thickness)
    {
        // Mép ngoài của vệt kiếm nằm đúng tầm đánh, nên nâng cấp tầm thì vệt kiếm cũng to ra
        float width = stats.range * 0.4f;
        float radius = stats.range - width / 2f;
        Vector3 center = attackPoint.position;

        for (int i = 0; i < SLASH_POINTS; i++)
        {
            float p = Mathf.Lerp(tail, head, i / (SLASH_POINTS - 1f));
            float angle = Mathf.Lerp(SLASH_START_ANGLE, SLASH_END_ANGLE, p) * Mathf.Deg2Rad;
            Vector3 point = center + new Vector3(Mathf.Cos(angle) * side, Mathf.Sin(angle), 0f) * radius;

            slashGlow.SetPosition(i, point);
            slashCore.SetPosition(i, point);
        }

        slashGlow.widthMultiplier = width * thickness;
        slashCore.widthMultiplier = width * 0.35f * thickness;
    }

    void CreateSlashLines()
    {
        slashMaterial = new Material(Shader.Find("Sprites/Default"));
        slashGlow = CreateSlashLine("SlashGlow", slashColor, 32766);
        slashCore = CreateSlashLine("SlashCore", Color.white, 32767);
    }

    LineRenderer CreateSlashLine(string objName, Color color, int sortingOrder)
    {
        GameObject obj = new GameObject(objName);
        obj.transform.SetParent(transform, false);

        LineRenderer line = obj.AddComponent<LineRenderer>();
        line.sharedMaterial = slashMaterial;
        line.useWorldSpace = true;
        line.positionCount = SLASH_POINTS;
        line.sortingOrder = sortingOrder; // Luôn vẽ trên nhân vật và quái

        // Hình lưỡi liềm: nhọn ở đuôi, phình ra gần mũi kiếm rồi nhọn lại
        line.widthCurve = new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.65f, 1f), new Keyframe(1f, 0f));

        // Đuôi trong suốt, đậm dần về phía mũi kiếm
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(color.a, 0.6f), new GradientAlphaKey(color.a, 1f) });
        line.colorGradient = gradient;

        line.enabled = false;
        return line;
    }

    void HideSlash()
    {
        if (slashGlow != null) slashGlow.enabled = false;
        if (slashCore != null) slashCore.enabled = false;
        slashRoutine = null;
    }

    // Skill bị tắt giữa lúc chém thì xóa vệt kiếm đang vẽ dở
    void OnDisable()
    {
        if (slashRoutine != null) StopCoroutine(slashRoutine);
        HideSlash();
    }

    void OnDestroy()
    {
        if (slashMaterial != null) Destroy(slashMaterial);
    }

    // Vẽ vòng tròn vùng chém trong Scene để dễ chỉnh
    void OnDrawGizmosSelected()
    {
        Transform point = attackPoint != null ? attackPoint : transform;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(point.position, stats.range);
    }
}
