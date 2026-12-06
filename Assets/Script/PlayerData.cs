using UnityEngine;

// Thông số skill Chém. Muốn chỉnh chỉ số ban đầu thì sửa giá trị mặc định ở đây.
[System.Serializable]
public class StrikeStats
{
    public float range = 0.8f;          // Tầm đánh (bán kính vùng chém)
    public float damage = 8f;           // Sát thương mỗi lần chém
    public float strikeCooldown = 0.8f; // Thời gian chờ giữa 2 lần chém (giây)
}

// Thông số skill Bắn. Muốn chỉnh chỉ số ban đầu thì sửa giá trị mặc định ở đây.
[System.Serializable]
public class FireStats
{
    public float bulletDamage = 5f;     // Sát thương mỗi viên đạn
    public float bulletSpeed = 8f;      // Tốc độ đạn
    public float fireCooldown = 1f;     // Thời gian chờ giữa 2 lần bắn (giây)
    public float bulletLifeTime = 2f;   // Đạn tự hủy sau bao nhiêu giây
    public int bulletPerFire = 1;       // Số viên đạn mỗi lần bắn
    public float spreadAngle = 15f;     // Góc lệch giữa các viên
    public int turnPerFire = 1;         // Số loạt bắn mỗi lần bắn
    public float timeBetweenTurns = 0.1f;
}

// Dữ liệu người chơi được giữ lại khi Load lại scene (static nên không bị mất).
// MỌI thông số skill đều lưu ở đây, PlayerStrike / PlayerFireScript đọc từ đây khi Start.
public static class PlayerData
{
    public static int PLAYER_LEVEL = 1;

    // Người chơi đã có skill nào
    public static bool hasStrike = false;
    public static bool hasFire = false;

    // Thông số hiện tại của từng skill
    public static StrikeStats strike = new StrikeStats();
    public static FireStats fire = new FireStats();

    // Giới hạn nâng cấp (để skill không quá mạnh)
    public const float MAX_STRIKE_RANGE = 3f;
    public const float MIN_STRIKE_COOLDOWN = 0.2f;
    public const float MIN_FIRE_COOLDOWN = 0.15f;
    public const int MAX_BULLET_PER_FIRE = 7;
    public const int MAX_TURN_PER_FIRE = 4;

    public static bool HasAnySkill => hasStrike || hasFire;

    // Gọi khi chơi lại từ đầu (ví dụ người chơi chết)
    public static void ResetData()
    {
        PLAYER_LEVEL = 1;
        hasStrike = false;
        hasFire = false;
        strike = new StrikeStats();
        fire = new FireStats();
    }

    // Static không tự reset khi bấm Play lại trong Editor (nếu tắt Domain Reload),
    // nên reset mỗi lần bắt đầu chạy game.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetOnPlay()
    {
        ResetData();
    }
}
