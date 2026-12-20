using UnityEngine;
using UnityEngine.UI;

public class PlayerScript : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public float health;

    public float speed;

    public bool spriteFacesLeft = false; // Bật nếu hình gốc của nhân vật quay mặt sang trái

    // Nhân vật đang quay sang trái? (PlayerStrike dùng để biết chém bên nào)
    public bool IsFacingLeft { get; private set; }

    private SpriteRenderer spriteRenderer;

    private bool isDead = false;

    // Thanh máu (tự tạo bằng code, không cần kéo gì trong Inspector)
    private float maxHealth;            // Máu tối đa = health lúc bắt đầu màn
    private RectTransform healthFill;   // Phần màu đỏ, co giãn theo máu
    private Text healthText;            // Chữ "máu hiện tại / máu tối đa"

    private void Start()
    {
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        IsFacingLeft = spriteRenderer != null && spriteRenderer.flipX != spriteFacesLeft;

        maxHealth = health;
        BuildHealthBar();
        UpdateHealthBar();
    }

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

        FaceMoveDirection(moveX);
    }

    // Đi sang bên nào thì lật hình sang bên đó. Đứng yên hoặc chỉ đi lên/xuống thì giữ hướng cũ.
    // Chỉ lật hình (flipX), không xoay transform, vì xoay transform sẽ làm Translate đi ngược hướng.
    void FaceMoveDirection(float moveX)
    {
        if (moveX == 0f) return;

        IsFacingLeft = moveX < 0f;
        if (spriteRenderer != null) spriteRenderer.flipX = IsFacingLeft != spriteFacesLeft;
    }

    // Chạy sau mọi Update nên luôn thấy máu mới nhất (kể cả khi quái vừa trừ máu)
    private void LateUpdate()
    {
        UpdateHealthBar();
    }

    void UpdateHealthBar()
    {
        float current = Mathf.Max(health, 0f); // Không hiển thị máu âm
        float percent = maxHealth > 0f ? Mathf.Clamp01(current / maxHealth) : 0f;

        healthFill.anchorMax = new Vector2(percent, 1f);
        healthText.text = Mathf.CeilToInt(current) + " / " + Mathf.CeilToInt(maxHealth);
    }

    // Tạo thanh máu ở góc trên bên trái màn hình
    void BuildHealthBar()
    {
        // Canvas (sortingOrder thấp hơn UI chọn skill của LevelManager = 100)
        GameObject canvasObj = new GameObject("HealthCanvas", typeof(Canvas), typeof(CanvasScaler));
        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        // Nền tối
        RectTransform background = CreateImage("Background", canvasObj.transform, new Color(0f, 0f, 0f, 0.7f));
        background.anchorMin = background.anchorMax = background.pivot = new Vector2(0f, 1f);
        background.anchoredPosition = new Vector2(40f, -40f);
        background.sizeDelta = new Vector2(400f, 40f);

        // Vùng chứa phần máu, thụt vào 4px để tạo viền
        RectTransform fillArea = new GameObject("FillArea", typeof(RectTransform)).GetComponent<RectTransform>();
        fillArea.SetParent(background, false);
        StretchFull(fillArea, 4f);

        // Phần máu
        healthFill = CreateImage("Fill", fillArea, new Color(0.85f, 0.15f, 0.15f, 1f));
        StretchFull(healthFill, 0f);

        // Chữ số máu
        GameObject textObj = new GameObject("HealthText", typeof(Text));
        textObj.transform.SetParent(background, false);
        healthText = textObj.GetComponent<Text>();
        healthText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        healthText.fontSize = 24;
        healthText.alignment = TextAnchor.MiddleCenter;
        healthText.color = Color.white;
        StretchFull(healthText.rectTransform, 0f);
    }

    RectTransform CreateImage(string objName, Transform parent, Color color)
    {
        GameObject obj = new GameObject(objName, typeof(Image));
        obj.transform.SetParent(parent, false);
        obj.GetComponent<Image>().color = color;
        return obj.GetComponent<RectTransform>();
    }

    void StretchFull(RectTransform r, float padding)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(padding, padding);
        r.offsetMax = new Vector2(-padding, -padding);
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
