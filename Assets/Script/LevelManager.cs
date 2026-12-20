using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Quản lý level + chọn/nâng cấp skill.
// Cách dùng: tạo 1 GameObject rỗng trong scene, gắn script này, kéo bulletPrefab (đạn của Player) vào.
// UI có thể tự tạo bằng code (để trống phần UI) hoặc tự làm rồi kéo Panel / Title / 3 Button vào.
public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance;

    // Đang mở UI thì skill không chạy (PlayerStrike / PlayerFireScript kiểm tra biến này)
    public static bool IsUIOpen = false;

    [Header("Player")]
    public GameObject player;                 // Để trống = tìm GameObject tên "Player" hoặc tag "Player"

    [Header("Skill Bắn")]
    public GameObject bulletPrefab;           // Prefab đạn (phải có Rigidbody2D + Collider2D)
    public Camera aimCamera;                  // Camera dùng để ngắm, kéo thả trong Inspector
    public KeyCode fireKey = KeyCode.Mouse1;  // Phím bắn
    public float bulletAngleOffset = 0f;

    [Header("Skill Chém")]
    public KeyCode strikeKey = KeyCode.Mouse0; // Phím chém
    public LayerMask enemyLayer;               // Để trống = chém mọi thứ có script Enemy

    [Header("UI (để trống = tự tạo)")]
    public GameObject panel;                  // Panel chứa UI chọn skill
    public Text titleText;                    // Chữ tiêu đề
    public Button[] optionButtons;            // 3 nút lựa chọn (mỗi nút có Text con)

    [Header("Nâng cấp")]
    public int optionCount = 3;               // Số lựa chọn mỗi lần nâng cấp

    // 1 lựa chọn trong UI: chữ hiển thị + hành động khi bấm
    class Option
    {
        public string label;
        public System.Action apply;
        public Option(string label, System.Action apply) { this.label = label; this.apply = apply; }
    }

    private bool isUpgrading = false; // Đã chạm vật nâng cấp (tránh mở UI 2 lần)
    private bool hasWon = false;

    void Awake()
    {
        Instance = this;
        IsUIOpen = false;
        Time.timeScale = 1f;
    }

    void Start()
    {
        if (player == null) player = GameObject.Find("Player");
        if (player == null) player = GameObject.FindGameObjectWithTag("Player");

        if (panel == null) BuildUI();
        panel.SetActive(false);

        // Gắn skill mà người chơi đã có (lưu trong PlayerData) vào Player
        ApplySkillsToPlayer();

        // Level 1 và chưa có skill nào -> cho chọn Chém hoặc Bắn
        if (!PlayerData.HasAnySkill)
        {
            ShowOptions("Level " + PlayerData.PLAYER_LEVEL + " - Chọn skill khởi đầu", new List<Option>
            {
                new Option("CHÉM\nSát thương " + PlayerData.strike.damage + " - Tầm " + PlayerData.strike.range,
                    () => PlayerData.hasStrike = true),
                new Option("BẮN\nSát thương " + PlayerData.fire.bulletDamage + " - " + PlayerData.fire.bulletPerFire + " viên",
                    () => PlayerData.hasFire = true),
            }, false);
        }
    }

    // ================== GẮN SKILL VÀO PLAYER ==================

    void ApplySkillsToPlayer()
    {
        if (player == null)
        {
            Debug.Log("LevelManager: không tìm thấy Player");
            return;
        }

        // ----- Chém -----
        PlayerStrike strike = player.GetComponent<PlayerStrike>();
        if (PlayerData.hasStrike)
        {
            if (strike == null)
            {
                strike = player.AddComponent<PlayerStrike>();
                strike.keyBind = strikeKey;
                strike.enemyLayer = enemyLayer;
            }
            strike.stats = PlayerData.strike;
            strike.enabled = true;
        }
        else if (strike != null) strike.enabled = false;

        // ----- Bắn -----
        PlayerFireScript fire = player.GetComponent<PlayerFireScript>();
        if (PlayerData.hasFire)
        {
            if (fire == null)
            {
                fire = player.AddComponent<PlayerFireScript>();
                fire.keyBind = fireKey;
                fire.bulletAngleOffset = bulletAngleOffset;
            }
            if (fire.bulletPrefab == null) fire.bulletPrefab = bulletPrefab;
            fire.aimCamera = aimCamera;
            if (fire.bulletPrefab == null) Debug.Log("LevelManager: chưa kéo bulletPrefab vào nên skill Bắn chưa dùng được");
            fire.LoadFromPlayerData();
            fire.enabled = true;
        }
        else if (fire != null) fire.enabled = false;
    }

    // ================== NÂNG CẤP (gọi từ UpgradeTrigger) ==================

    public void OpenUpgradeUI()
    {
        if (isUpgrading || IsUIOpen) return;
        isUpgrading = true;

        // Gom tất cả lựa chọn có thể có, rồi bốc ngẫu nhiên
        List<Option> pool = new List<Option>();

        // Skill mới (hiện chỉ có Chém và Bắn)
        if (!PlayerData.hasStrike) pool.Add(new Option("SKILL MỚI: CHÉM", () => PlayerData.hasStrike = true));
        if (!PlayerData.hasFire) pool.Add(new Option("SKILL MỚI: BẮN", () => PlayerData.hasFire = true));

        // Nâng cấp skill Chém
        if (PlayerData.hasStrike)
        {
            StrikeStats s = PlayerData.strike;
            pool.Add(new Option("Chém: +5 sát thương\n(" + N(s.damage) + " -> " + N((s.damage + 5)) + ")",
                () => s.damage += 5f));
            if (s.range < PlayerData.MAX_STRIKE_RANGE)
                pool.Add(new Option("Chém: +0.3 tầm đánh\n(" + N(s.range) + " -> " + N((s.range + 0.3f)) + ")",
                    () => s.range = Mathf.Min(s.range + 0.3f, PlayerData.MAX_STRIKE_RANGE)));
            if (s.strikeCooldown > PlayerData.MIN_STRIKE_COOLDOWN)
                pool.Add(new Option("Chém: hồi chiêu nhanh hơn\n(" + N(s.strikeCooldown) + "s -> " + N(Mathf.Max(s.strikeCooldown - 0.1f, PlayerData.MIN_STRIKE_COOLDOWN)) + "s)",
                    () => s.strikeCooldown = Mathf.Max(s.strikeCooldown - 0.1f, PlayerData.MIN_STRIKE_COOLDOWN)));
        }

        // Nâng cấp skill Bắn
        if (PlayerData.hasFire)
        {
            FireStats f = PlayerData.fire;
            pool.Add(new Option("Bắn: +3 sát thương\n(" + N(f.bulletDamage) + " -> " + N((f.bulletDamage + 3)) + ")",
                () => f.bulletDamage += 3f));
            if (f.fireCooldown > PlayerData.MIN_FIRE_COOLDOWN)
                pool.Add(new Option("Bắn: hồi chiêu nhanh hơn\n(" + N(f.fireCooldown) + "s -> " + N(Mathf.Max(f.fireCooldown - 0.15f, PlayerData.MIN_FIRE_COOLDOWN)) + "s)",
                    () => f.fireCooldown = Mathf.Max(f.fireCooldown - 0.15f, PlayerData.MIN_FIRE_COOLDOWN)));
            if (f.bulletPerFire < PlayerData.MAX_BULLET_PER_FIRE)
                pool.Add(new Option("Bắn: +1 viên mỗi lần bắn\n(" + N(f.bulletPerFire) + " -> " + N((f.bulletPerFire + 1)) + ")",
                    () => f.bulletPerFire++));
            if (f.turnPerFire < PlayerData.MAX_TURN_PER_FIRE)
                pool.Add(new Option("Bắn: +1 loạt mỗi lần bắn\n(" + N(f.turnPerFire) + " -> " + N((f.turnPerFire + 1)) + ")",
                    () => f.turnPerFire++));
            pool.Add(new Option("Bắn: +2 tốc độ đạn\n(" + N(f.bulletSpeed) + " -> " + N((f.bulletSpeed + 2)) + ")",
                () => f.bulletSpeed += 2f));
        }

        // Bốc ngẫu nhiên optionCount lựa chọn không trùng nhau
        List<Option> picked = new List<Option>();
        int count = Mathf.Min(optionCount, pool.Count, optionButtons.Length);
        for (int i = 0; i < count; i++)
        {
            int index = Random.Range(0, pool.Count);
            picked.Add(pool[index]);
            pool.RemoveAt(index);
        }

        ShowOptions("Lên Level " + (PlayerData.PLAYER_LEVEL + 1) + " - Chọn nâng cấp", picked, true);
    }

    // ================== THUA ==================

    // Gọi khi người chơi thua: load lại scene, GIỮ NGUYÊN level và skill đã có.
    // Không tăng PLAYER_LEVEL, không sửa PlayerData -> không được chọn lại nâng cấp.
    public void RestartLevel()
    {
        IsUIOpen = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ShowWinScreen()
    {
        if (hasWon) return;

        hasWon = true;
        IsUIOpen = true;
        Time.timeScale = 0f;
        panel.SetActive(true);
        titleText.text = "YOU WIN";

        foreach (Button button in optionButtons)
        {
            if (button != null) button.gameObject.SetActive(false);
        }
    }

    // ================== UI ==================

    // levelUp = true: chọn xong thì tăng level + load lại scene
    // levelUp = false: chọn skill khởi đầu, chọn xong chơi tiếp luôn
    void ShowOptions(string title, List<Option> options, bool levelUp)
    {
        IsUIOpen = true;
        Time.timeScale = 0f; // Dừng game khi đang chọn
        panel.SetActive(true);
        titleText.text = title;

        for (int i = 0; i < optionButtons.Length; i++)
        {
            Button btn = optionButtons[i];
            btn.onClick.RemoveAllListeners();

            if (i >= options.Count)
            {
                btn.gameObject.SetActive(false);
                continue;
            }

            btn.gameObject.SetActive(true);
            Option opt = options[i];
            btn.GetComponentInChildren<Text>().text = opt.label;
            btn.onClick.AddListener(() => OnOptionChosen(opt, levelUp));
        }
    }

    void OnOptionChosen(Option opt, bool levelUp)
    {
        opt.apply(); // Sửa thông số trong PlayerData

        panel.SetActive(false);
        IsUIOpen = false;
        Time.timeScale = 1f;

        if (levelUp)
        {
            // Tăng level rồi load lại scene -> Enemy_Spawner đọc PLAYER_LEVEL mới nên quái mạnh hơn
            PlayerData.PLAYER_LEVEL++;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
        else
        {
            ApplySkillsToPlayer(); // Gắn skill vừa chọn vào Player
        }
    }

    // Tự tạo UI đơn giản nếu chưa kéo UI vào
    void BuildUI()
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // Canvas
        GameObject canvasObj = new GameObject("SkillCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        // Nền tối phủ toàn màn hình
        panel = new GameObject("SkillPanel", typeof(Image));
        panel.transform.SetParent(canvasObj.transform, false);
        panel.GetComponent<Image>().color = new Color(0, 0, 0, 0.75f);
        StretchFull(panel.GetComponent<RectTransform>());

        // Tiêu đề
        GameObject titleObj = new GameObject("Title", typeof(Text));
        titleObj.transform.SetParent(panel.transform, false);
        titleText = titleObj.GetComponent<Text>();
        titleText.font = font;
        titleText.fontSize = 60;
        titleText.alignment = TextAnchor.MiddleCenter;
        titleText.color = Color.white;
        RectTransform titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.anchoredPosition = new Vector2(0, 300);
        titleRect.sizeDelta = new Vector2(1600, 120);

        // 3 nút lựa chọn
        optionButtons = new Button[3];
        for (int i = 0; i < 3; i++)
        {
            GameObject btnObj = new GameObject("Option" + i, typeof(Image), typeof(Button));
            btnObj.transform.SetParent(panel.transform, false);
            btnObj.GetComponent<Image>().color = new Color(0.2f, 0.25f, 0.35f, 1f);
            RectTransform r = btnObj.GetComponent<RectTransform>();
            r.sizeDelta = new Vector2(480, 300);
            r.anchoredPosition = new Vector2((i - 1) * 540, -50);

            GameObject txtObj = new GameObject("Text", typeof(Text));
            txtObj.transform.SetParent(btnObj.transform, false);
            Text t = txtObj.GetComponent<Text>();
            t.font = font;
            t.fontSize = 34;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = Color.white;
            StretchFull(txtObj.GetComponent<RectTransform>());

            optionButtons[i] = btnObj.GetComponent<Button>();
        }

        // Cần EventSystem thì mới bấm được nút
        if (FindFirstObjectByType<EventSystem>() == null)
        {
#if ENABLE_INPUT_SYSTEM
            new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
#else
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
#endif
        }
    }

    // Hiển thị số gọn (1.1000001 -> 1.1)
    string N(float v) { return v.ToString("0.##"); }

    void StretchFull(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero;
        r.offsetMax = Vector2.zero;
    }
}
