using System.Collections;
using UnityEngine;

public class MonsterSpawner : MonoBehaviour
{
    [Header("Spawning")]
    public Monster monsterTemplate;
    [Min(0.1f)] public float spawnInterval = 1f;
    [Min(1)] public int maxMonsters = 50;
    [Min(0f)] public float spawnRadius = 4f;
    [Min(0f)] public float minimumSpawnDistance = 1.5f;

    private GameObject spawnTemplate;
    private Vector3 spawnCenter;

    private void Awake()
    {
        if (monsterTemplate == null)
        {
            Debug.LogError("MonsterSpawner requires a Monster template.", this);
            enabled = false;
            return;
        }

        spawnCenter = monsterTemplate.transform.position;

        GameObject templateCopy = Instantiate(monsterTemplate.gameObject);
        templateCopy.name = "Monster Spawn Template";
        templateCopy.transform.SetParent(transform, true);
        templateCopy.hideFlags = HideFlags.HideInHierarchy;
        templateCopy.SetActive(false);
        spawnTemplate = templateCopy;
    }

    private void Start()
    {
        if (enabled)
        {
            StartCoroutine(SpawnRoutine());
        }
    }

    private IEnumerator SpawnRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(spawnInterval);

            if (FindObjectsByType<Monster>(FindObjectsSortMode.None).Length >= maxMonsters)
            {
                continue;
            }

            Vector2 direction = Random.insideUnitCircle.normalized;
            if (direction.sqrMagnitude < 0.0001f)
            {
                direction = Vector2.right;
            }

            float minimumDistance = Mathf.Min(minimumSpawnDistance, spawnRadius);
            float distance = Random.Range(minimumDistance, spawnRadius);
            Vector3 spawnPosition = spawnCenter + (Vector3)(direction * distance);

            GameObject spawnedMonster = Instantiate(
                spawnTemplate,
                spawnPosition,
                monsterTemplate.transform.rotation);
            spawnedMonster.hideFlags = HideFlags.None;
            spawnedMonster.name = monsterTemplate.name + " (Clone)";
            spawnedMonster.SetActive(true);
        }
    }
}
