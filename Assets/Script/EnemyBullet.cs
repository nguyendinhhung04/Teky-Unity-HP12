using UnityEngine;

// Đạn của quái. EnemyFire tự gắn script này và đặt damage = damage của quái.
// Đạn chỉ gây sát thương lên Player, bỏ qua mọi quái.
public class EnemyBullet : MonoBehaviour
{
    public float damage;

    // Collider của đạn bật Is Trigger
    private void OnTriggerEnter2D(Collider2D other)
    {
        HandleHit(other);
    }

    // Collider của đạn KHÔNG bật Is Trigger
    private void OnCollisionEnter2D(Collision2D collision)
    {
        HandleHit(collision.collider);
    }

    private void HandleHit(Collider2D other)
    {
        // Quái không gây sát thương lên nhau
        if (other.GetComponentInParent<Enemy>() != null)
        {
            Collider2D myCol = GetComponent<Collider2D>();
            if (myCol != null) Physics2D.IgnoreCollision(myCol, other);
            return;
        }

        // Bỏ qua đạn khác
        if (other.GetComponent<EnemyBullet>() != null) return;
        if (other.GetComponent<PlayerBullet>() != null) return;

        PlayerScript player = other.GetComponentInParent<PlayerScript>();
        if (player != null)
        {
            player.health -= damage;
            Debug.Log("Đạn quái trúng Player - Máu còn: " + player.health);
        }

        // Trúng Player hoặc tường thì hủy đạn
        Destroy(gameObject);
    }
}
