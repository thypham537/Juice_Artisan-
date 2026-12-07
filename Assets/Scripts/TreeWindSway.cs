using UnityEngine;

public class TreeWindSway : MonoBehaviour
{
    [Header("Thông số gió thổi")]
    public float swayAngle = 2.5f;      // Góc nghiêng tối đa (độ)
    public float swaySpeed = 1.5f;      // Tốc độ đung đưa
    public float scaleBreath = 0.015f;  // Độ phập phồng nhẹ của tán lá

    private float randomOffset;
    private Vector3 initialScale;

    private void Start()
    {
        randomOffset = Random.Range(0f, 10f); // Để nhiều cây lắc lệch nhịp nhau
        initialScale = transform.localScale;
    }

    private void Update()
    {
        float time = Time.time * swaySpeed + randomOffset;

        // Xoay nghiêng nhẹ qua lại theo nhịp gió
        float angle = Mathf.Sin(time) * swayAngle;
        transform.localRotation = Quaternion.Euler(0f, 0f, angle);

        // Phập phồng nhẹ tạo cảm giác lá xào xạc
        float breath = 1f + Mathf.Sin(time * 1.7f) * scaleBreath;
        transform.localScale = new Vector3(initialScale.x * breath, initialScale.y / breath, initialScale.z);
    }
}