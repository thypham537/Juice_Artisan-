using UnityEngine;

public class Fruit : MonoBehaviour
{
    [Header("Overcooked Order Info")]
    public string fruitType; // Ví dụ: "Apple", "Orange", "Watermelon", "Ice", "Coconut"
    public Color juiceColor = Color.white;

    [Header("Multi-Hit (1 = Quả thường, 2 = Đá / Dừa)")]
    public int hitsRequired = 1;
    public GameObject crackedModel; // Model vỏ nứt cho nhát chém 1
    public AudioClip customHitClip;   // Tiếng gõ riêng cho nhát 1 (ví dụ: tiếng va đá)
    public AudioClip customBreakClip; // Tiếng vỡ riêng cho nhát cuối (ví dụ: tiếng vỡ đá)
    public GameObject whole;
    public GameObject sliced;

    private Rigidbody fruitRigidbody;
    private Collider fruitCollider;
    private ParticleSystem juiceParticleEffect;

    public int points = 1;
    private bool isSliced = false;
    private int lastHitStrokeId = -1; // Chống 1 đường kiếm tính thành 2 nhát

    private Vector3 fallbackVelocity;
    private bool useFallbackMotion = false;

    private Transform[] sliceTransforms;
    private Vector3[] sliceVelocities;
    private Vector3[] sliceAngularVelocities;

    public void Launch(Vector3 initialVelocity)
    {
        fallbackVelocity = initialVelocity;
        useFallbackMotion = true;
    }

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
        if (!isSliced && useFallbackMotion && (fruitRigidbody == null || fruitRigidbody.linearVelocity.sqrMagnitude < 0.01f))
        {
            fallbackVelocity += Vector3.down * 18f * Time.deltaTime;
            transform.position += fallbackVelocity * Time.deltaTime;
        }

        if (isSliced && sliceTransforms != null)
        {
            for (int i = 0; i < sliceTransforms.Length; i++)
            {
                if (sliceTransforms[i] == null) continue;
                sliceVelocities[i] += Vector3.down * 20f * Time.deltaTime;
                sliceTransforms[i].position += sliceVelocities[i] * Time.deltaTime;
                sliceTransforms[i].Rotate(sliceAngularVelocities[i] * Time.deltaTime, Space.Self);
            }
        }

        if (transform.position.y < -38f)
        {
            Destroy(gameObject);
        }
    }
    private float lastHitTime = -1f;

    public void Slice(Vector3 direction, Vector3 position, float force)
    {
        if (isSliced) return;
        // Phải là đường kiếm mới VÀ cách nhát trước ít nhất 0.25 giây
        if (lastHitStrokeId == Blade.CurrentStrokeId || Time.time - lastHitTime < 0.25f) return;

        lastHitStrokeId = Blade.CurrentStrokeId;
        lastHitTime = Time.time;
        hitsRequired--;

        // NHÁT CHÉM 1 (Nếu là Đá lạnh hoặc Quả vỏ cứng cần 2 nhát)
        if (hitsRequired > 0)
        {
            if (customHitClip != null)
                AudioSource.PlayClipAtPoint(customHitClip, transform.position);
            else
                AudioManager.Instance?.PlaySlice();

            if (crackedModel != null)
            {
                if (whole != null) whole.SetActive(false);
                crackedModel.SetActive(true);
            }
            else
            {
                transform.localScale *= 0.85f;
            }

            if (fruitRigidbody != null)
                fruitRigidbody.AddForce(Vector3.up * 4f, ForceMode.Impulse);

            if (useFallbackMotion)
                fallbackVelocity.y = Mathf.Max(fallbackVelocity.y + 4f, 6f);

            if (juiceParticleEffect != null)
                juiceParticleEffect.Play();

            return; // Dừng lại, chờ nhát chém thứ 2
        }

        // NHÁT CHÉM CUỐI (Vỡ hoàn toàn)
        if (customBreakClip != null)
            AudioSource.PlayClipAtPoint(customBreakClip, transform.position);
        else
            AudioManager.Instance?.PlaySlice();

        isSliced = true;

        // BỔ SUNG LẠI 4 DÒNG NÀY ĐỂ ẨN KHỐI NGUYÊN VÀ TẮT COLLIDER:
        if (whole != null) whole.SetActive(false);
        if (crackedModel != null) crackedModel.SetActive(false);
        if (sliced != null) sliced.SetActive(true);
        if (fruitCollider != null) fruitCollider.enabled = false;
        if (juiceParticleEffect != null) juiceParticleEffect.Play();

        if (sliced != null)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            sliced.transform.rotation = Quaternion.Euler(0f, 0f, angle);

            Rigidbody[] slices = sliced.GetComponentsInChildren<Rigidbody>();
            int count = slices.Length > 0 ? slices.Length : sliced.transform.childCount;

            sliceTransforms = new Transform[count];
            sliceVelocities = new Vector3[count];
            sliceAngularVelocities = new Vector3[count];

            Vector3 dirNorm = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector3.right;

            for (int i = 0; i < count; i++)
            {
                Transform part = slices.Length > 0 ? slices[i].transform : sliced.transform.GetChild(i);
                sliceTransforms[i] = part;

                if (slices.Length > 0)
                {
                    slices[i].isKinematic = true;
                }

                Vector3 splitDir = Vector3.Cross(dirNorm, Vector3.forward);
                if (i % 2 == 1) splitDir = -splitDir;

                sliceVelocities[i] = (fallbackVelocity * 0.4f) + (splitDir * 4.5f) + (Vector3.up * 2f);
                sliceAngularVelocities[i] = new Vector3(0f, 0f, i % 2 == 0 ? 180f : -180f);
            }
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