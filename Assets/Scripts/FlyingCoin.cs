using System;
using UnityEngine;

public class FlyingCoin : MonoBehaviour
{
    public float flyDuration = 0.65f;
    public float arcHeight = 80f;

    private RectTransform rectTransform;
    private RectTransform targetRect;
    private Vector3 startPos;
    private Action onArrivedCallback;
    private float elapsed = 0f;
    private bool isFlying = false;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
    }

    public void Initialize(RectTransform target, Action onArrived)
    {
        targetRect = target;
        onArrivedCallback = onArrived;
        startPos = rectTransform.position;
        elapsed = 0f;
        isFlying = true;
    }

    private void Update()
    {
        if (!isFlying || targetRect == null) return;

        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / flyDuration);
        float easeT = t * t * (3f - 2f * t); // SmoothStep

        Vector3 currentPos = Vector3.Lerp(startPos, targetRect.position, easeT);
        currentPos.y += Mathf.Sin(t * Mathf.PI) * arcHeight; // Bay vòng cung nhẹ
        rectTransform.position = currentPos;

        if (t >= 1f)
        {
            isFlying = false;
            onArrivedCallback?.Invoke();
            Destroy(gameObject);
        }
    }
}