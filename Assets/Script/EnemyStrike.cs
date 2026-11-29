using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

// Quái chém cận chiến bằng Physics2D.OverlapCircleAll.
// Bắt buộc: vật thể phải có script Enemy (hoặc kế thừa Enemy) và có attribute "damage".
public class EnemyStrike : MonoBehaviour
{
    [Header("Chỉ số chém (sát thương lấy từ damage của quái)")]
    public float strikeRange = 1f;        // Tầm đánh (bán kính vùng chém)
    public float strikeCooldown = 1f;     // Thời gian chờ giữa 2 lần chém (giây)
    public float strikeDuration = 0.5f;   // Thời gian đứng yên để chém (nên bằng độ dài clip chém)
    public Transform attackPoint;         // Điểm tâm vùng chém (để trống = vị trí quái)

    [Header("Animation (kéo Animator vào)")]
    public Animator animator;                // Kéo Animator của quái vào đây
    public string attackTrigger = "Attack";  // Tên Trigger trong Animator Controller

    // Bật nếu muốn gây sát thương đúng khung hình chém bằng Animation Event
    // (thêm Event gọi hàm DealDamage() trong clip chém)
    public bool useAnimationEvent = false;

    private Enemy enemy;
    private bool isValid = false;
    private float nextStrikeTime = 0f;
    private bool isStriking = false;   // Đang đứng yên chém
    private float originalSpeed;       // Tốc độ gốc của quái để trả lại sau khi chém

    void Start()
    {
        // Kiểm tra vật thể có script Enemy (hoặc kế thừa Enemy) không
        enemy = GetComponent<Enemy>();
        if (enemy == null)
        {
            Debug.Log("EnemyStrike trên " + gameObject.name + " KHÔNG hoạt động: thiếu script Enemy (hoặc kế thừa Enemy).");
            return;
        }

        // Kiểm tra có attribute damage không
        FieldInfo damageField = enemy.GetType().GetField("damage", BindingFlags.Public | BindingFlags.Instance);
        if (damageField == null || damageField.FieldType != typeof(float))
        {
            Debug.Log("EnemyStrike trên " + gameObject.name + " KHÔNG hoạt động: script " + enemy.GetType().Name + " không có attribute damage.");
            return;
        }

        if (animator == null) animator = GetComponent<Animator>();
        if (attackPoint == null) attackPoint = transform;

        originalSpeed = enemy.speed;
        isValid = true;
    }

    void Update()
    {
        if (!isValid) return;
        if (isStriking) return;            // Đang chém thì không làm gì thêm
        if (enemy.target == null) return;
        if (Time.time < nextStrikeTime) return;

        // Người chơi vào tầm đánh thì đứng lại chém
        float distance = Vector2.Distance(attackPoint.position, enemy.target.transform.position);
        if (distance <= strikeRange)
        {
            StartCoroutine(Strike());
        }
    }

    IEnumerator Strike()
    {
        isStriking = true;

        // Đứng yên: Enemy.Move() dùng speed nên đặt speed = 0
        enemy.speed = 0f;

        if (animator != null && !string.IsNullOrEmpty(attackTrigger))
        {
            animator.SetTrigger(attackTrigger);
        }

        if (!useAnimationEvent)
        {
            DealDamage();
        }

        // Chờ chém xong (nếu dùng Animation Event, DealDamage() được gọi trong lúc này)
        yield return new WaitForSeconds(strikeDuration);

        // Chém xong thì di chuyển tiếp
        enemy.speed = originalSpeed;
        isStriking = false;
        nextStrikeTime = Time.time + strikeCooldown;
    }

    // Nếu quái bị tắt giữa lúc chém (ví dụ Die()) thì trả lại tốc độ
    void OnDisable()
    {
        if (isStriking && enemy != null)
        {
            enemy.speed = originalSpeed;
            isStriking = false;
        }
    }

    // Public để Animation Event có thể gọi
    public void DealDamage()
    {
        if (!isValid) return;

        Collider2D[] hits = Physics2D.OverlapCircleAll(attackPoint.position, strikeRange);
        HashSet<PlayerScript> damaged = new HashSet<PlayerScript>();

        foreach (Collider2D hit in hits)
        {
            // Quái không gây sát thương lên nhau
            if (hit.GetComponentInParent<Enemy>() != null) continue;

            PlayerScript player = hit.GetComponentInParent<PlayerScript>();
            if (player != null && !damaged.Contains(player))
            {
                player.health -= enemy.damage; // Sát thương = damage của quái
                damaged.Add(player);
                Debug.Log(gameObject.name + " chém trúng Player - Máu còn: " + player.health);
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        Transform point = attackPoint != null ? attackPoint : transform;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(point.position, strikeRange);
    }
}
