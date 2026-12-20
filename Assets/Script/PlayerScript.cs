using UnityEngine;

public class PlayerScript : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public float health;

    public float speed;

    [Header("Animation")]
    public Sprite[] idleAnimationFrames;
    public Sprite[] runAnimationFrames;
    public Sprite[] shootAnimationFrames;
    public float idleFrameDuration = 0.18f;
    public float moveFrameDuration = 0.08f;
    public float shootFrameDuration = 0.08f;

    private bool isDead = false;
    private bool hasWon = false; 
    private bool isShooting = false;
    private SpriteRenderer spriteRenderer;
    private AnimationState currentAnimation;
    private bool hasAnimationState;
    private float animationTimer;
    private int animationFrameIndex;

    private enum AnimationState
    {
        Idle,
        Run,
        Shoot
    }

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }
    }

    private void Update()
    {
        if (hasWon) return;

        // Hết máu -> thua -> chơi lại level hiện tại (giữ nguyên level và skill)
        if (!isDead && health <= 0)
        {
            Die();
            return;
        }
        if (isDead) return;

        float moveX = Input.GetAxis("Horizontal");
        float moveY = Input.GetAxis("Vertical");

        if (spriteRenderer != null)
        {
            if (moveX > 0f) spriteRenderer.flipX = false;
            else if (moveX < 0f) spriteRenderer.flipX = true;
        }

        UpdateAnimation(moveX, moveY);

        Vector3 moveDirection = new Vector3(moveX, moveY, 0) * speed * Time.deltaTime;

        transform.Translate(moveDirection);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryWin(other.gameObject);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryWin(collision.gameObject);
    }

    private void TryWin(GameObject touchedObject)
    {
        if (hasWon || touchedObject.name != "Env_Spot") return;

        hasWon = true;
        if (LevelManager.Instance == null)
        {
            Debug.LogError("PlayerScript: không tìm thấy LevelManager để hiển thị thắng cuộc");
            Time.timeScale = 0f;
            return;
        }

        LevelManager.Instance.ShowWinScreen();
    }

    public void SetShooting(bool shooting)
    {
        isShooting = shooting;
    }

    public void SetFacingDirection(float horizontalDirection)
    {
        if (spriteRenderer == null || Mathf.Abs(horizontalDirection) < 0.01f) return;
        spriteRenderer.flipX = horizontalDirection < 0f;
    }

    private void UpdateAnimation(float moveX, float moveY)
    {
        if (spriteRenderer == null) return;

        Sprite[] frames;
        float frameDuration;
        AnimationState nextAnimation;

        if (isShooting && shootAnimationFrames != null && shootAnimationFrames.Length > 0)
        {
            frames = shootAnimationFrames;
            frameDuration = shootFrameDuration;
            nextAnimation = AnimationState.Shoot;
        }
        else if ((Mathf.Abs(moveX) > 0.01f || Mathf.Abs(moveY) > 0.01f)
            && runAnimationFrames != null && runAnimationFrames.Length > 0)
        {
            frames = runAnimationFrames;
            frameDuration = moveFrameDuration;
            nextAnimation = AnimationState.Run;
        }
        else if (idleAnimationFrames != null && idleAnimationFrames.Length > 0)
        {
            frames = idleAnimationFrames;
            frameDuration = idleFrameDuration;
            nextAnimation = AnimationState.Idle;
        }
        else
        {
            return;
        }

        if (!hasAnimationState || currentAnimation != nextAnimation)
        {
            currentAnimation = nextAnimation;
            hasAnimationState = true;
            animationFrameIndex = 0;
            animationTimer = 0f;
        }

        frameDuration = Mathf.Max(0.01f, frameDuration);
        animationTimer += Time.deltaTime;
        while (animationTimer >= frameDuration)
        {
            animationTimer -= frameDuration;
            animationFrameIndex = (animationFrameIndex + 1) % frames.Length;
        }

        spriteRenderer.sprite = frames[animationFrameIndex];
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
