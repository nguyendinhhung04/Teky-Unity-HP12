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
    public Transform attackPoint;      // Kéo 1 GameObject con (đặt trước mặt Player) vào đây
    public LayerMask enemyLayer;       // Chọn Layer của quái (để trống = chém mọi thứ)

    [Header("Animation (kéo Animator vào)")]
    public Animator animator;              // Kéo Animator của Player vào đây
    public string attackTrigger = "Attack"; // Tên Trigger trong Animator Controller

    // Bật nếu muốn gây sát thương đúng khung hình chém bằng Animation Event
    // (thêm Event gọi hàm DealDamage() trong clip chém)
    public bool useAnimationEvent = false;

    private float nextAttackTime = 0f;

    void Start()
    {
        // Lấy thông số từ PlayerData (dùng chung object nên nâng cấp ở PlayerData là áp dụng luôn)
        stats = PlayerData.strike;

        if (animator == null) animator = GetComponent<Animator>();
        if (attackPoint == null) attackPoint = transform;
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

    void Strike()
    {
        // Chạy animation chém
        if (animator != null && !string.IsNullOrEmpty(attackTrigger))
        {
            animator.SetTrigger(attackTrigger);
        }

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

    // Vẽ vòng tròn vùng chém trong Scene để dễ chỉnh
    void OnDrawGizmosSelected()
    {
        Transform point = attackPoint != null ? attackPoint : transform;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(point.position, stats.range);
    }
}
