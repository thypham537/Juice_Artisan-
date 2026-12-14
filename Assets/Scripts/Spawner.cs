using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Spawner : MonoBehaviour
{
    private BoxCollider spawnArea;

    [Header("Danh sách Prefab")]
    public GameObject[] fruitPrefabs;
    public GameObject bombPrefabs;
    [Range(0f, 1f)]
    public float bombChance = 0.05f;

    [Header("Tốc độ & Góc tung (Chống dính chùm)")]
    public float minSpawnDelay = 0.55f;
    public float maxSpawnDelay = 1.25f;

    public float minAngle = -15f;
    public float maxAngle = 15f;

    public float minForce = 20f;
    public float maxForce = 24f;
    public float maxLifetime = 5f;
    public float minHorizontalGap = 6f;
    private float lastSpawnX = 0f;

    [Header("Tỷ lệ ưu tiên tung quả theo Bill (0.65 = 65%)")]
    [Range(0f, 1f)]
    public float orderFruitChance = 0.65f;

    [Header("Cân bằng độ khó tự động theo Ngày")]
    public bool scaleDifficultyByDay = true;
    private float activeBombChance;
    private float activeMinDelay;
    private float activeMaxDelay;
    private float activeOrderChance;
    private float activeMinForce;
    private float activeMaxForce;

    private void Awake()
    {
        spawnArea = GetComponent<BoxCollider>();
        Physics.simulationMode = SimulationMode.FixedUpdate;
        if (Time.fixedDeltaTime <= 0f) Time.fixedDeltaTime = 0.02f;
    }

    private void OnEnable()
    {
        ApplyDayDifficulty();
        StartCoroutine(Spawn());
    }

    private void OnDisable()
    {
        StopAllCoroutines();
    }

    // Tự động điều chỉnh thông số tung quả theo ngày hiện tại
    private void ApplyDayDifficulty()
    {
        if (minForce <= 0.1f) minForce = 20f;
        if (maxForce <= 0.1f) maxForce = 24f;

        int day = PlayerData.CurrentDay;
        if (!scaleDifficultyByDay || day <= 1)
        {
            activeBombChance = bombChance;
            activeMinDelay = minSpawnDelay;
            activeMaxDelay = maxSpawnDelay;
            activeOrderChance = orderFruitChance;
            activeMinForce = minForce;
            activeMaxForce = maxForce;
            return;
        }

        int step = day - 1; // Day 2 -> step = 1, Day 3 -> step = 2...

        // 1. Tỷ lệ bom tăng +3.5% mỗi ngày, chạm trần 32%
        activeBombChance = Mathf.Min(0.32f, bombChance + step * 0.035f);

        // 2. Nhịp tung nhanh dần (rút ngắn khoảng nghỉ giữa 2 lần tung)
        activeMinDelay = Mathf.Max(0.28f, minSpawnDelay - step * 0.03f);
        activeMaxDelay = Mathf.Max(0.60f, maxSpawnDelay - step * 0.06f);

        // 3. Giảm dần tỷ lệ ưu tiên quả đúng Bill (từ 65% xuống thấp nhất 42%)
        activeOrderChance = Mathf.Max(0.42f, orderFruitChance - step * 0.025f);

        // 4. Lực ném tăng nhẹ để quả bay nhanh hơn
        float forceBonus = Mathf.Min(3.0f, step * 0.35f);
        activeMinForce = minForce + forceBonus;
        activeMaxForce = maxForce + forceBonus;
    }

    private IEnumerator Spawn()
    {
        yield return new WaitForSeconds(1.5f);

        while (enabled)
        {
            if (fruitPrefabs == null || fruitPrefabs.Length == 0 || spawnArea == null)
                yield break;

            GameObject prefab;

            // 1. Kiểm tra lượt tung bom theo tỷ lệ của ngày hiện tại
            if (Random.value < activeBombChance && bombPrefabs != null)
            {
                prefab = bombPrefabs;
            }
            else
            {
                prefab = fruitPrefabs[Random.Range(0, fruitPrefabs.Length)];

                // Ưu tiên chọn quả mà Bill đang cần theo tỷ lệ activeOrderChance
                if (OrderManager.Instance != null)
                {
                    List<string> needed = OrderManager.Instance.remainingIngredients;
                    if (needed != null && needed.Count > 0 && Random.value < activeOrderChance)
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

            // 2. Tính vùng sinh quả trực tiếp từ Transform & BoxCollider (tránh lỗi bounds = 0,0,0)
            Vector3 worldCenter = transform.TransformPoint(spawnArea.center);
            Vector3 worldSize = Vector3.Scale(spawnArea.size, transform.lossyScale);

            float minX = worldCenter.x - worldSize.x * 0.5f;
            float maxX = worldCenter.x + worldSize.x * 0.5f;
            float minY = worldCenter.y - worldSize.y * 0.5f;
            float maxY = worldCenter.y + worldSize.y * 0.5f;
            float minZ = worldCenter.z - worldSize.z * 0.5f;
            float maxZ = worldCenter.z + worldSize.z * 0.5f;

            float safeGap = Mathf.Min(minHorizontalGap, worldSize.x * 0.45f);
            Vector3 position = Vector3.zero;
            int attempts = 0;
            do
            {
                position.x = Random.Range(minX, maxX);
                attempts++;
            }
            while (Mathf.Abs(position.x - lastSpawnX) < safeGap && attempts < 15);

            lastSpawnX = position.x;
            position.y = Random.Range(minY, maxY);
            position.z = Random.Range(minZ, maxZ);

            // 3. Tính góc bay xòe vào giữa màn hình & giữ nguyên góc xoay 3D gốc của Prefab
            float normalizedX = Mathf.InverseLerp(minX, maxX, position.x);
            float baseAngle = Mathf.Lerp(minAngle, maxAngle, normalizedX);
            float finalAngle = baseAngle + Random.Range(-4f, 4f);

            Quaternion launchDirection = Quaternion.Euler(0f, 0f, finalAngle);
            Quaternion finalRotation = launchDirection * prefab.transform.rotation;

            GameObject fruit = Instantiate(prefab, position, finalRotation);
            Destroy(fruit, maxLifetime);

            float force = Random.Range(activeMinForce, activeMaxForce);
            Vector3 launchVel = (launchDirection * Vector3.up) * force;

            Rigidbody rb = fruit.GetComponent<Rigidbody>();
            if (rb == null) rb = fruit.GetComponentInChildren<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.WakeUp();
                rb.linearVelocity = launchVel;
            }

            Fruit fruitComp = fruit.GetComponentInChildren<Fruit>();
            if (fruitComp != null)
            {
                fruitComp.Launch(launchVel);
            }

            Bomb bombComp = fruit.GetComponentInChildren<Bomb>();
            if (bombComp != null)
            {
                bombComp.Launch(launchVel);
            }
       
            yield return new WaitForSeconds(Random.Range(activeMinDelay, activeMaxDelay));
        }
    }

    private GameObject FindFruitPrefabByName(string fruitName)
    {
        if (string.IsNullOrWhiteSpace(fruitName)) return null;
        string cleanTarget = fruitName.Trim();

        foreach (GameObject p in fruitPrefabs)
        {
            if (p == null) continue;

            Fruit fruitScript = p.GetComponentInChildren<Fruit>();
            if (fruitScript != null && !string.IsNullOrWhiteSpace(fruitScript.fruitType) &&
                fruitScript.fruitType.Trim().Equals(cleanTarget, System.StringComparison.OrdinalIgnoreCase))
            {
                return p;
            }

            if (p.name.Trim().Equals(cleanTarget, System.StringComparison.OrdinalIgnoreCase))
            {
                return p;
            }
        }
        return null;
    }
}