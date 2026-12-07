using UnityEngine;

public class Bomb : MonoBehaviour
{
    [Header("Hiệu ứng nổ (Tùy chọn)")]
    public GameObject explosionEffectPrefab;

    private bool isExploded = false;

    private void OnTriggerEnter(Collider other)
    {
        if (isExploded) return;

        if (other.CompareTag("Player"))
        {
            AudioManager.Instance?.PlayBomb();
            isExploded = true;
            GetComponent<Collider>().enabled = false;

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
    }
}