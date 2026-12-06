using UnityEngine;

// Gắn vào vật thể (cổng qua màn, rương, ...). Người chơi chạm vào -> mở UI nâng cấp của LevelManager.
// Chọn nâng cấp xong LevelManager sẽ tăng PLAYER_LEVEL và load lại scene.
// Vật thể cần Collider2D (nên bật Is Trigger). Player cần tag "Player" + Collider2D + Rigidbody2D.
public class UpgradeTrigger : MonoBehaviour
{
    private bool used = false; // Chỉ kích hoạt 1 lần

    // Collider bật Is Trigger
    private void OnTriggerEnter2D(Collider2D other)
    {
        TryTrigger(other);
    }

    // Collider KHÔNG bật Is Trigger
    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryTrigger(collision.collider);
    }

    void TryTrigger(Collider2D other)
    {
        if (used) return;

        // Chỉ người chơi mới kích hoạt được
        bool isPlayer = other.CompareTag("Player") || other.GetComponentInParent<PlayerScript>() != null;
        if (!isPlayer) return;

        // Đang chọn skill khởi đầu thì chưa cho nâng cấp
        if (LevelManager.IsUIOpen) return;

        if (LevelManager.Instance == null)
        {
            Debug.Log("UpgradeTrigger: chưa có LevelManager trong scene");
            return;
        }

        used = true;
        LevelManager.Instance.OpenUpgradeUI();
    }
}
