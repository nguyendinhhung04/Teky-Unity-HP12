using System.Collections;
using UnityEngine;

public class PlayerFireScript : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    public GameObject bulletPrefab;

    public Transform firePoint; // Vị trí bắn ra (kéo 1 GameObject con của Player vào, để trống = vị trí Player)
    public Camera aimCamera; // Camera dùng để chuyển vị trí chuột sang tọa độ thế giới

    public KeyCode keyBind;

    public float bulletSpeed;

    public float bulletDamage = 10f;    // Sát thương mỗi viên đạn lên quái

    public float fireCooldown = 0.2f;   // Thời gian chờ giữa 2 lần bắn (giây)
    public float bulletLifeTime = 3f;   // Đạn tự hủy sau bao nhiêu giây

    public int bulletPerFire = 1;       // Số viên đạn mỗi lần bắn
    public float spreadAngle = 15f;     // Góc lệch giữa các viên khi bắn nhiều viên
    // Góc bù nếu hình đạn không quay sang phải (sang phải = 0, hướng lên = -90, hướng xuống = 90, sang trái = 180)
    public float bulletAngleOffset = 0f;

    public int turnPerFire = 1;         // Số loạt bắn mỗi lần bắn (3 = bắn 3 loạt liên tiếp)
    public float timeBetweenTurns = 0.1f; // Thời gian giữa các loạt (giây)

    private float nextFireTime = 0f;
    private bool isFiring = false;      // Đang bắn loạt
    private bool loggedMissingCamera = false;

    public Vector3 mouse;
    public Vector3 player;

    void Start()
    {
        if (firePoint == null) firePoint = transform;
        LoadFromPlayerData();
    }

    // Lấy thông số bắn từ PlayerData (sửa thông số ở PlayerData.fire)
    public void LoadFromPlayerData()
    {
        FireStats f = PlayerData.fire;
        bulletDamage = f.bulletDamage;
        bulletSpeed = f.bulletSpeed;
        fireCooldown = f.fireCooldown;
        bulletLifeTime = f.bulletLifeTime;
        bulletPerFire = f.bulletPerFire;
        spreadAngle = f.spreadAngle;
        turnPerFire = f.turnPerFire;
        timeBetweenTurns = f.timeBetweenTurns;
    }

    // Update is called once per frame
    void Update()
    {
        // Đang mở UI chọn/nâng cấp skill thì không bắn
        if (LevelManager.IsUIOpen) return;
        if (bulletPrefab == null) return;

        // Giữ phím để bắn liên tục, nhưng phải chờ hết hồi chiêu và bắn xong loạt trước
        if (Input.GetKey(keyBind) && !isFiring && Time.time >= nextFireTime)
        {
            if (bulletPrefab.GetComponent<Rigidbody2D>() == null)
            {
                Debug.Log("No Rigidbody2D in bulletPrefab");
                return;
            }

            StartCoroutine(FireRoutine());
        }
    }

    IEnumerator FireRoutine()
    {
        isFiring = true;

        // Bắn turnPerFire loạt liên tiếp
        int turns = Mathf.Max(1, turnPerFire);
        for (int t = 0; t < turns; t++)
        {
            // Mỗi loạt ngắm lại vị trí chuột hiện tại
            Vector2 direction;
            if (!TryGetMouseDirection(out direction))
            {
                isFiring = false;
                yield break;
            }

            Fire(direction);

            // Chờ giữa các loạt (loạt cuối thì không cần chờ)
            if (t < turns - 1) yield return new WaitForSeconds(timeBetweenTurns);
        }

        isFiring = false;
        nextFireTime = Time.time + fireCooldown; // Hồi chiêu tính từ lúc bắn xong loạt cuối
    }

    bool TryGetMouseDirection(out Vector2 direction)
    {
        if (aimCamera == null)
        {
            if (!loggedMissingCamera)
            {
                Debug.LogError("Assign a camera to the Aim Camera field on PlayerFireScript.", this);
                loggedMissingCamera = true;
            }

            direction = Vector2.zero;
            return false;
        }

        loggedMissingCamera = false;

        // Đổi vị trí chuột sang tọa độ thế giới
        Vector3 mouseWorldPos = aimCamera.ScreenToWorldPoint(Input.mousePosition);
        mouseWorldPos.z = 0f; // Game 2D nên đặt z = 0

        Transform point = firePoint != null ? firePoint : transform;
        player = point.position;
        mouse = mouseWorldPos;

        direction = (mouseWorldPos - point.position).normalized;
        return true;
    }

    // Nếu Player bị tắt giữa lúc bắn thì cho phép bắn lại
    void OnDisable()
    {
        isFiring = false;
    }

    void Fire(Vector2 direction)
    {
        int count = Mathf.Max(1, bulletPerFire);

        // Chia đều các viên đạn quanh hướng chuột
        float startAngle = -spreadAngle * (count - 1) / 2f;

        for (int i = 0; i < count; i++)
        {
            float angle = startAngle + spreadAngle * i;
            Vector2 dir = Quaternion.Euler(0, 0, angle) * direction;

            // Xoay viên đạn theo hướng bay
            float rotZ = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + bulletAngleOffset;

            // Sinh đạn tại firePoint, KHÔNG làm con của Player (để đạn không chạy theo Player)
            GameObject clone = Instantiate(bulletPrefab, firePoint.position, Quaternion.Euler(0, 0, rotZ));

            // Gắn script PlayerBullet để đạn gây sát thương lên quái
            PlayerBullet bullet = clone.GetComponent<PlayerBullet>();
            if (bullet == null) bullet = clone.AddComponent<PlayerBullet>();
            bullet.damage = bulletDamage;

            // Đạn không va vào chính Player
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
}
