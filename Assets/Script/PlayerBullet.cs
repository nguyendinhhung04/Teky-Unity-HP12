using UnityEngine;

// Đạn của người chơi. Player1 tự gắn script này và đặt damage = bulletDamage.
// Đạn chỉ gây sát thương lên quái (Enemy hoặc kế thừa Enemy), bỏ qua Player.
public class PlayerBullet : MonoBehaviour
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
        // Không gây sát thương lên Player
        if (other.GetComponentInParent<Player1>() != null) return;
        if (other.GetComponentInParent<PlayerScript>() != null) return;

        // Bỏ qua đạn khác (đạn Player và đạn quái)
        if (other.GetComponent<PlayerBullet>() != null) return;
        if (other.GetComponent<EnemyBullet>() != null) return;

        Enemy enemy = other.GetComponentInParent<Enemy>();
        if (enemy != null)
        {
            enemy.health -= damage;
            Debug.Log("Đạn Player trúng " + enemy.name + " - Máu còn: " + enemy.health);
        }

        // Trúng quái hoặc tường thì hủy đạn
        Destroy(gameObject);
    }
}
