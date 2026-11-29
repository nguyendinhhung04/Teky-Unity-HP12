using UnityEngine;

public class Enemy : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    public float health;
    public float speed;
    public float damage;
    public float stamina;

    public GameObject target;

    public float chaseRange = 20f; // Người chơi trong tầm này thì quái đuổi theo

    // Toàn bộ phần di chuyển của quái: xoay về hướng người chơi + đi tới người chơi.
    // Các quái kế thừa (Knight, Acher, Mage) dùng chung, không cần viết lại.
    public void Move()
    {
        if (target == null) return;

        FaceTarget(); // Xoay trái/phải về phía người chơi

        Vector3 direction = target.transform.position - transform.position;

        if (direction.magnitude < chaseRange)
        {
            Vector3 moveDistance = direction.normalized * speed * Time.deltaTime;

            // Space.World để hướng đi không bị ảnh hưởng khi quái bị lật trái/phải
            transform.Translate(moveDistance, Space.World);
        }
    }

    // Xoay quái sang trái/phải theo hướng người chơi.
    // Mặc định hình quái quay sang phải (scale.x dương = nhìn sang phải).
    public void FaceTarget()
    {
        if (target == null) return;

        float dx = target.transform.position.x - transform.position.x;
        if (Mathf.Abs(dx) < 0.05f) return; // Người chơi ngay trên/dưới thì giữ hướng cũ, tránh giật

        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * (dx > 0 ? 1f : -1f);
        transform.localScale = scale;
    }

    public void Die()
    {
        gameObject.SetActive(false);
    }

    private void Start()
    {
        if (target != null)
        {
            return;
        }

        target = GameObject.Find("Player");
        if (target == null)
        {
            Player1 player1 = FindFirstObjectByType<Player1>();
            if (player1 != null)
            {
                target = player1.gameObject;
                return;
            }

            PlayerScript player = FindFirstObjectByType<PlayerScript>();
            if (player != null)
            {
                target = player.gameObject;
            }
        }
    }


    protected virtual void Update()
    {
        if (health <= 0)
        {
            Die();
            return;
        }
        Move();
    }
}
