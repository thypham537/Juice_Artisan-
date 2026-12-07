using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Spawner : MonoBehaviour
{
    private Collider spawnArea;
    [Header("Danh sách Prefab")]
    public GameObject[] fruitPrefabs;
    public GameObject bombPrefabs;
    [Range(0f, 1f)]
    public float bombChance = 0.05f;
    [Header("Tốc độ & Góc tung (Đã nới rộng chống dính chùm)")]
    public float minSpawnDelay = 0.25f;
    public float maxSpawnDelay = 1f;

    public float minAngle = -22f;
    public float maxAngle = 22f;

    public float minForce = 18f;
    public float maxForce = 22f;
    public float maxLifetime = 5f;
    public float minHorizontalGap = 2.2f; // Khoảng cách ngang tối thiểu giữa 2 quả liên tiếp
    private float lastSpawnX = 0f;

    [Header("Tỷ lệ ưu tiên tung quả theo Bill (0.6 = 60%)")]
    [Range(0f, 1f)]
    public float orderFruitChance = 0.6f;

    private void Awake()
    {
        spawnArea = GetComponent<Collider>();
    }

    private void OnEnable()
    {
        StartCoroutine(Spawn());
    }

    private void OnDisable()
    {
        StopAllCoroutines();
    }

    private IEnumerator Spawn()
    {
        yield return new WaitForSeconds(2f);

        while (enabled)
        {
            GameObject prefab;

            // 1. Kiểm tra lượt tung bom trước
            if (Random.value < bombChance && bombPrefabs != null)
            {
                prefab = bombPrefabs;
            }
            else
            {
                // Mặc định chọn ngẫu nhiên 1 quả
                prefab = fruitPrefabs[Random.Range(0, fruitPrefabs.Length)];

                // Ưu tiên chọn quả mà Bill đang cần theo tỷ lệ orderFruitChance
                if (OrderManager.Instance != null)
                {
                    List<string> needed = OrderManager.Instance.remainingIngredients;
                    if (needed != null && needed.Count > 0 && Random.value < orderFruitChance)
                    {
                        string targetFruitName = needed[Random.Range(0, needed.Count)];
                        GameObject matchedPrefab = FindFruitPrefabByName(targetFruitName);
                        if (matchedPrefab != null)
                        {
                            prefab = matchedPrefab;
                        }
                    }
                }
            }

            // 2. Chọn vị trí X cách xa quả vừa tung trước đó ít nhất minHorizontalGap
            Vector3 position = new Vector3();
            int attempts = 0;
            do
            {
                position.x = Random.Range(spawnArea.bounds.min.x, spawnArea.bounds.max.x);
                attempts++;
            }
            while (Mathf.Abs(position.x - lastSpawnX) < minHorizontalGap && attempts < 10);

            lastSpawnX = position.x;
            position.y = Random.Range(spawnArea.bounds.min.y, spawnArea.bounds.max.y);
            position.z = Random.Range(spawnArea.bounds.min.z, spawnArea.bounds.max.z);

            // 3. Tính góc bay xòe rộng theo vị trí X (bên trái bay hướng vào trong, bên phải ngược lại)
            float normalizedX = Mathf.InverseLerp(spawnArea.bounds.min.x, spawnArea.bounds.max.x, position.x);
            float baseAngle = Mathf.Lerp(maxAngle, minAngle, normalizedX);
            float finalAngle = baseAngle + Random.Range(-5f, 5f);

            Quaternion rotation = Quaternion.Euler(0f, 0f, finalAngle);

            GameObject fruit = Instantiate(prefab, position, rotation);
            Destroy(fruit, maxLifetime);

            float force = Random.Range(minForce, maxForce);
            fruit.GetComponent<Rigidbody>().AddForce(fruit.transform.up * force, ForceMode.Impulse);

            yield return new WaitForSeconds(Random.Range(minSpawnDelay, maxSpawnDelay));
        }
    }

    private GameObject FindFruitPrefabByName(string fruitName)
    {
        foreach (GameObject p in fruitPrefabs)
        {
            if (p == null) continue;

            Fruit fruitScript = p.GetComponent<Fruit>();
            if (fruitScript != null && fruitScript.fruitType == fruitName)
                return p;

            if (p.name.Equals(fruitName, System.StringComparison.OrdinalIgnoreCase))
                return p;
        }
        return null;
    }
}