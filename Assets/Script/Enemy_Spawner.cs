using UnityEngine;

public class Enemy_Spawner : MonoBehaviour
{
    public GameObject enemyPrefabs;

    // Số quái cơ bản mỗi đợt ở level 1
    private int spawnNumber = 3;

    // Thời gian giữa các đợt spawn (giây)
    public float spawnInterval = 5f;

    // Bán kính vùng ngẫu nhiên quanh spawner để đặt quái
    public float spawnRadius = 3f;

    // Hệ số nhân độ khó: level 1 = 1, level 2 = 1.5, level 3 = 2.0, ...
    private float difficultyMultiplier = 1f;

    // Người chơi có đang ở trong khu vực spawn không
    private bool isPlayerInside = false;

    // Bộ đếm thời gian đến đợt spawn tiếp theo
    private float spawnTimer = 0f;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        //Dựa trên level của người chơi mà tăng độ khó bằng việc quái sẽ nhiều máu và khỏe hơn.
        //Mỗi level tăng hệ số nhân thêm 0.5
        difficultyMultiplier = 1f + (PlayerData.PLAYER_LEVEL - 1) * 0.5f;

        //Số lượng quái mỗi đợt cũng tăng theo level
        spawnNumber = spawnNumber + (PlayerData.PLAYER_LEVEL - 1);
    }

    // Update is called once per frame
    void Update()
    {
        //Spawn quái theo từng đợt, mỗi lần spawn số lượng quái dựa trên level của người chơi.
        if (!isPlayerInside) return;

        spawnTimer -= Time.deltaTime;
        if (spawnTimer <= 0f)
        {
            SpawnWave();
            spawnTimer = spawnInterval;
        }
    }

    private void SpawnWave()
    {
        for (int i = 0; i < spawnNumber; i++)
        {
            Vector2 randomOffset = Random.insideUnitCircle * spawnRadius;
            Vector3 spawnPosition = transform.position + new Vector3(randomOffset.x, randomOffset.y, 0f);

            GameObject newEnemy = Instantiate(enemyPrefabs, spawnPosition, Quaternion.identity);

            //Tăng máu và damage của quái theo hệ số độ khó
            //Dùng GetComponent<Enemy>() nên áp dụng được cho mọi loại quái kế thừa từ Enemy
            Enemy enemy = newEnemy.GetComponent<Enemy>();
            if (enemy != null)
            {
                enemy.health *= difficultyMultiplier;
                enemy.damage *= difficultyMultiplier;
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        //Check người chơi đi vào khu vực spawn thì mới sinh quái. Nếu người chơi đi ra khỏi khu vực thì dừng sinh quái. Người chơi quay lại thì tiếp tục sinh quái
        if (collision.CompareTag("Player"))
        {
            isPlayerInside = true;
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        //Check người chơi đi vào khu vực spawn thì mới sinh quái. Nếu người chơi đi ra khỏi khu vực thì dừng sinh quái. Người chơi quay lại thì tiếp tục sinh quái
        if (collision.CompareTag("Player"))
        {
            isPlayerInside = false;
        }
    }
}
