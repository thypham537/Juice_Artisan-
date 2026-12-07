using UnityEngine;

public class Fruit : MonoBehaviour
{
    [Header("Overcooked Order Info")]
    public string fruitType; // Ví dụ: "Apple", "Orange", "Watermelon", "Ice", "Coconut"
    public Color juiceColor = Color.white;

    [Header("Multi-Hit (1 = Quả thường, 2 = Đá / Dừa)")]
    public int hitsRequired = 1;
    public GameObject crackedModel; // Model vỏ nứt cho nhát chém 1
    public GameObject whole;
    public GameObject sliced;

    private Rigidbody fruitRigidbody;
    private Collider fruitCollider;
    private ParticleSystem juiceParticleEffect;

    public int points = 1;
    private bool isSliced = false;
    private int lastHitStrokeId = -1; // Chống 1 đường kiếm tính thành 2 nhát

    private void Awake()
    {
        fruitRigidbody = GetComponent<Rigidbody>();
        fruitCollider = GetComponent<Collider>();
        juiceParticleEffect = GetComponentInChildren<ParticleSystem>();

        if (crackedModel != null)
            crackedModel.SetActive(false);
    }

    private void Update()
    {
        if (!isSliced && transform.position.y < -14f)
        {
            isSliced = true;
            Destroy(gameObject);
        }
    }

    private void Slice(Vector3 direction, Vector3 position, float force)
    {
        // Chống tính 2 nhát trong cùng 1 lần vuốt chuột/ngón tay
        if (lastHitStrokeId == Blade.CurrentStrokeId) return;
        lastHitStrokeId = Blade.CurrentStrokeId;
        AudioManager.Instance?.PlaySlice();
        hitsRequired--;
        

        // NHÁT CHÉM 1 (Nếu là Đá lạnh hoặc Quả vỏ cứng cần 2 nhát)
        if (hitsRequired > 0)
        {
            if (whole != null) whole.SetActive(false);
            if (crackedModel != null) crackedModel.SetActive(true);

            // Hất nhẹ quả lên một chút tạo cảm giác lực va đập nhát đầu
            if (fruitRigidbody != null)
                fruitRigidbody.AddForce(Vector3.up * 4f, ForceMode.Impulse);

            if (juiceParticleEffect != null)
                juiceParticleEffect.Play();

            return; // Dừng lại, chờ nhát chém thứ 2 mới tách đôi và báo OrderManager
        }

        // NHÁT CHÉM CUỐI (Tách đôi hoàn toàn)
        isSliced = true;
        if (whole != null) whole.SetActive(false);
        if (crackedModel != null) crackedModel.SetActive(false);
        if (sliced != null) sliced.SetActive(true);

        fruitCollider.enabled = false;

        if (juiceParticleEffect != null)
        {
            juiceParticleEffect.Play();
        }

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        sliced.transform.rotation = Quaternion.Euler(0f, 0f, angle);

        Rigidbody[] slices = sliced.GetComponentsInChildren<Rigidbody>();

        for (int i = 0; i < slices.Length; i++)
        {
            slices[i].isKinematic = false;
            slices[i].linearVelocity = fruitRigidbody.linearVelocity * 0.7f;

            Vector3 splitDirection = Vector3.Cross(direction.normalized, Vector3.forward);
            if (i % 2 == 1) splitDirection = -splitDirection;

            Vector3 finalForce = (direction.normalized * 1.2f) + (splitDirection * 1.5f);
            slices[i].AddForce(finalForce, ForceMode.Impulse);
            slices[i].AddTorque(Random.insideUnitSphere * 1.5f, ForceMode.Impulse);
        }

        // Báo cho OrderManager biết nguyên liệu đã hoàn tất sơ chế + mã đường kiếm
        if (OrderManager.Instance != null)
        {
            OrderManager.Instance.OnIngredientCompleted(fruitType, transform.position, Blade.CurrentStrokeId);
        }
        else if (GameManager.Instance != null)
        {
            GameManager.Instance.IncreaseScore(points);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            Blade blade = other.GetComponent<Blade>();
            if (blade != null)
            {
                Slice(blade.direction, blade.transform.position, blade.sliceForce);
            }
        }
    }
}