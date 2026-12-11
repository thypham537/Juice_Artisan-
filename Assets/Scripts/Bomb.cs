using UnityEngine;

public class Bomb : MonoBehaviour
{
    [Header("Hiệu ứng nổ (Tùy chọn)")]
    public GameObject explosionEffectPrefab;

    private Vector3 fallbackVelocity;
    private bool useFallbackMotion = false;
    private bool hasExploded = false;

    public void Launch(Vector3 initialVelocity)
    {
        fallbackVelocity = initialVelocity;
        useFallbackMotion = true;
    }

    private void Update()
    {
        if (useFallbackMotion && !hasExploded)
        {
            fallbackVelocity += Vector3.down * 18f * Time.deltaTime;
            transform.position += fallbackVelocity * Time.deltaTime;
        }

        if (transform.position.y < -38f)
        {
            Destroy(gameObject);
        }
    }

    public void Explode()
    {
        if (hasExploded) return;
        hasExploded = true;

        AudioManager.Instance?.PlayBomb();

        Collider col = GetComponent<Collider>();
        if (col != null) col.enabled = false;

        // 1. Rung màn hình mạnh (0.35 giây, biên độ 0.45)
        if (CameraShake.Instance != null)
        {
            CameraShake.Instance.Shake(0.35f, 0.45f);
        }

        // 2. Sinh hiệu ứng khói lửa nổ (nếu có gắn prefab)
        if (explosionEffectPrefab != null)
        {
            Instantiate(explosionEffectPrefab, transform.position, Quaternion.identity);
        }

        // 3. Báo OrderManager hỏng đơn -> hiện "BOOM! -1 LIFE", reset combo & trừ 1 mạng
        if (OrderManager.Instance != null)
        {
            OrderManager.Instance.OnBombSliced();
        }
        else if (GameManager.Instance != null)
        {
            GameManager.Instance.LoseLife();
        }

        Destroy(gameObject);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            Explode();
        }
    }
}