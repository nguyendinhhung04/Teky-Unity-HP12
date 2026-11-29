using System.Collections;
using System.Reflection;
using UnityEngine;

// Quái bắn đạn về phía người chơi.
// Bắt buộc: vật thể phải có script Enemy (hoặc kế thừa Enemy) và có attribute "damage".
public class EnemyFire : MonoBehaviour
{
    [Header("Đạn")]
    public GameObject bulletPrefab;     // Kéo Prefab đạn vào (cần Rigidbody2D + Collider2D)
    public float bulletSpeed = 8f;      // Tốc độ đạn
    public float bulletLifeTime = 3f;   // Đạn tự hủy sau bao nhiêu giây

    [Header("Bắn")]
    public float fireCooldown = 1.5f;   // Thời gian chờ giữa 2 lần bắn (giây)
    public float freezeAfterFire = 0.5f; // Thời gian quái đứng yên khi bắn (giây)
    public int bulletPerFire = 1;       // Số viên đạn mỗi lần bắn
    public float spreadAngle = 15f;     // Góc lệch giữa các viên khi bắn nhiều viên
    public float fireRange = 10f;       // Người chơi trong tầm này mới bắn
    public Transform firePoint;         // Điểm bắn ra (để trống = vị trí quái)

    private Enemy enemy;
    private bool isValid = false;
    private float nextFireTime = 0f;
    private bool isFiring = false;     // Đang đứng yên bắn
    private float originalSpeed;       // Tốc độ gốc để trả lại sau khi bắn

    void Start()
    {
        // Kiểm tra vật thể có script Enemy (hoặc kế thừa Enemy) không
        enemy = GetComponent<Enemy>();
        if (enemy == null)
        {
            Debug.Log("EnemyFire trên " + gameObject.name + " KHÔNG hoạt động: thiếu script Enemy (hoặc kế thừa Enemy).");
            return;
        }

        // Kiểm tra có attribute damage không
        FieldInfo damageField = enemy.GetType().GetField("damage", BindingFlags.Public | BindingFlags.Instance);
        if (damageField == null || damageField.FieldType != typeof(float))
        {
            Debug.Log("EnemyFire trên " + gameObject.name + " KHÔNG hoạt động: script " + enemy.GetType().Name + " không có attribute damage.");
            return;
        }

        if (bulletPrefab == null)
        {
            Debug.Log("EnemyFire trên " + gameObject.name + " KHÔNG hoạt động: chưa kéo bulletPrefab vào.");
            return;
        }

        if (bulletPrefab.GetComponent<Rigidbody2D>() == null)
        {
            Debug.Log("EnemyFire trên " + gameObject.name + " KHÔNG hoạt động: bulletPrefab không có Rigidbody2D.");
            return;
        }

        if (firePoint == null) firePoint = transform;

        originalSpeed = enemy.speed;
        isValid = true;
    }

    void Update()
    {
        if (!isValid) return;
        if (isFiring) return;              // Đang bắn thì không làm gì thêm
        if (enemy.target == null) return;
        if (Time.time < nextFireTime) return;

        Vector2 toPlayer = enemy.target.transform.position - firePoint.position;
        if (toPlayer.magnitude <= fireRange)
        {
            StartCoroutine(FireRoutine(toPlayer.normalized));
        }
    }

    IEnumerator FireRoutine(Vector2 direction)
    {
        isFiring = true;

        // Đứng yên: Enemy.Move() dùng speed nên đặt speed = 0
        enemy.speed = 0f;

        Fire(direction);

        // Đứng yên 1 nhịp cho đến khi bắn xong
        yield return new WaitForSeconds(freezeAfterFire);

        // Bắn xong thì di chuyển tiếp
        enemy.speed = originalSpeed;
        isFiring = false;
        nextFireTime = Time.time + fireCooldown;
    }

    // Nếu quái bị tắt giữa lúc bắn (ví dụ Die()) thì trả lại tốc độ
    void OnDisable()
    {
        if (isFiring && enemy != null)
        {
            enemy.speed = originalSpeed;
            isFiring = false;
        }
    }

    void Fire(Vector2 direction)
    {
        int count = Mathf.Max(1, bulletPerFire);

        // Chia đều các viên đạn quanh hướng người chơi
        float startAngle = -spreadAngle * (count - 1) / 2f;

        for (int i = 0; i < count; i++)
        {
            float angle = startAngle + spreadAngle * i;
            Vector2 dir = Quaternion.Euler(0, 0, angle) * direction;

            GameObject clone = Instantiate(bulletPrefab, firePoint.position, Quaternion.identity);

            // Gắn script EnemyBullet để đạn gây sát thương = damage của quái
            EnemyBullet bullet = clone.GetComponent<EnemyBullet>();
            if (bullet == null) bullet = clone.AddComponent<EnemyBullet>();
            bullet.damage = enemy.damage;

            // Quái không bắn trúng chính mình / quái khác
            Collider2D bulletCol = clone.GetComponent<Collider2D>();
            if (bulletCol != null)
            {
                foreach (Collider2D col in GetComponentsInChildren<Collider2D>())
                {
                    Physics2D.IgnoreCollision(bulletCol, col);
                }
            }

            clone.GetComponent<Rigidbody2D>().linearVelocity = dir * bulletSpeed;
            Destroy(clone, bulletLifeTime);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, fireRange);
    }
}
