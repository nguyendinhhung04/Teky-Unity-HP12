using UnityEngine;

public class PlayerScript : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public float health;

    public float speed;

    private bool isDead = false;

    private void Update()
    {
        // Hết máu -> thua -> chơi lại level hiện tại (giữ nguyên level và skill)
        if (!isDead && health <= 0)
        {
            Die();
            return;
        }
        if (isDead) return;

        float moveX = Input.GetAxis("Horizontal");
        float moveY = Input.GetAxis("Vertical");

        Vector3 moveDirection = new Vector3(moveX, moveY, 0) * speed * Time.deltaTime;

        transform.Translate(moveDirection);
    }

    void Die()
    {
        isDead = true;
        Debug.Log("Player thua ở level " + PlayerData.PLAYER_LEVEL + " - chơi lại");

        if (LevelManager.Instance != null)
        {
            LevelManager.Instance.RestartLevel();
        }
        else
        {
            // Không có LevelManager thì tự load lại scene
            UnityEngine.SceneManagement.SceneManager.LoadScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }
    }
}
