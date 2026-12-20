using System.Collections.Generic;
using JetBrains.Annotations;
using Mono.Cecil;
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

    public LayerMask obstacleLayer; // Layer của tường/vật cản, chọn trong Inspector
    public float repathInterval = 0.5f; // Bao lâu tính lại đường một lần

    private List<Vector3> path;
    private float nextPathTime;

    // Toàn bộ phần di chuyển của quái: xoay về hướng người chơi + tìm đường tới người chơi.
    // Các quái kế thừa (Knight, Acher, Mage) dùng chung, không cần viết lại.
    public void Move()
    {
        if (target == null) return;

        FaceTarget(); // Xoay trái/phải về phía người chơi

        if (Vector3.Distance(transform.position, target.transform.position) >= chaseRange) return;

        if (Time.time >= nextPathTime)
        {
            nextPathTime = Time.time + repathInterval;
            path = Pathfinder.FindPath(transform.position, target.transform.position, obstacleLayer);
        }

        if (path == null) return; // Không có đường tới người chơi

        // Đã tới ô cuối thì đi thẳng tới người chơi, còn không thì đi tới ô kế tiếp
        Vector3 next = path.Count <= 1 ? target.transform.position : path[0];
        transform.position = Vector3.MoveTowards(transform.position, next, speed * Time.deltaTime);

        if (path.Count > 1 && Vector3.Distance(transform.position, next) < 0.05f) path.RemoveAt(0);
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
        target = GameObject.Find("Player");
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
