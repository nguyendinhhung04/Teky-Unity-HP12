using System.Collections;
using System.Reflection;
using UnityEngine;

// Quái chạm vào người chơi thì gây sát thương.
// Bắt buộc: vật thể phải có script Enemy (hoặc kế thừa Enemy) và có attribute "damage".
// Quái cần Collider2D, Player cần Collider2D + Rigidbody2D (hoặc quái có Rigidbody2D).
public class EnemyHit : MonoBehaviour
{
    [Header("Chạm gây sát thương (sát thương lấy từ damage của quái)")]
    public float hitCooldown = 1f;            // Thời gian chờ giữa 2 lần chạm gây sát thương (giây)

    [Header("Giảm tốc sau khi chạm")]
    [Range(0f, 1f)]
    public float slowMultiplier = 0.3f;       // Tốc độ còn lại sau khi chạm (0.3 = còn 30%, 0 = đứng yên)
    public float slowDuration = 1f;           // Thời gian bị giảm tốc (giây)

    private Enemy enemy;
    private bool isValid = false;
    private float nextHitTime = 0f;
    private bool isSlowed = false;
    private float originalSpeed;

    void Start()
    {
        // Kiểm tra vật thể có script Enemy (hoặc kế thừa Enemy) không
        enemy = GetComponent<Enemy>();
        if (enemy == null)
        {
            Debug.Log("EnemyHit trên " + gameObject.name + " KHÔNG hoạt động: thiếu script Enemy (hoặc kế thừa Enemy).");
            return;
        }

        // Kiểm tra có attribute damage không
        FieldInfo damageField = enemy.GetType().GetField("damage", BindingFlags.Public | BindingFlags.Instance);
        if (damageField == null || damageField.FieldType != typeof(float))
        {
            Debug.Log("EnemyHit trên " + gameObject.name + " KHÔNG hoạt động: script " + enemy.GetType().Name + " không có attribute damage.");
            return;
        }

        originalSpeed = enemy.speed;
        isValid = true;
    }

    // Collider thường (không Is Trigger)
    private void OnCollisionEnter2D(Collision2D collision) { TryHit(collision.collider); }
    private void OnCollisionStay2D(Collision2D collision)  { TryHit(collision.collider); }

    // Collider bật Is Trigger
    private void OnTriggerEnter2D(Collider2D other) { TryHit(other); }
    private void OnTriggerStay2D(Collider2D other)  { TryHit(other); }

    void TryHit(Collider2D other)
    {
        if (!isValid) return;
        if (Time.time < nextHitTime) return;

        // Quái không gây sát thương lên nhau
        if (other.GetComponentInParent<Enemy>() != null) return;

        PlayerScript player = other.GetComponentInParent<PlayerScript>();
        if (player == null) return;

        player.health -= enemy.damage; // Sát thương = damage của quái
        Debug.Log(gameObject.name + " chạm trúng Player - Máu còn: " + player.health);

        nextHitTime = Time.time + hitCooldown;

        if (!isSlowed) StartCoroutine(SlowDown());
    }

    // Chạm xong thì giảm tốc độ chạy một lúc
    IEnumerator SlowDown()
    {
        isSlowed = true;
        enemy.speed = originalSpeed * slowMultiplier;

        yield return new WaitForSeconds(slowDuration);

        enemy.speed = originalSpeed;
        isSlowed = false;
    }

    // Nếu quái bị tắt giữa lúc đang giảm tốc thì trả lại tốc độ
    void OnDisable()
    {
        if (isSlowed && enemy != null)
        {
            enemy.speed = originalSpeed;
            isSlowed = false;
        }
    }
}
