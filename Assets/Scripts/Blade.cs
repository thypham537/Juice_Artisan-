using Unity.AppUI.UI;
using UnityEngine;

public class Blade : MonoBehaviour
{
    private Camera mainCamera;
    private Collider bladeCollider;
    private TrailRenderer bladeTrail;
    private bool slicing;
    public static int CurrentStrokeId = 0;

    public Vector3 direction { get; private set; }
    public float sliceForce = 5f;
    public float minSliceVelocity = 0.01f;
    public float sliceRadius = 0.6f;

    private void Awake()
    {
        mainCamera = Camera.main;
        bladeCollider = GetComponent<Collider>();
        bladeTrail = GetComponentInChildren<TrailRenderer>();
    }

    private void OnEnable()
    {
        StopSlicing();
    }

    private void OnDisable()
    {
        StopSlicing();
    }

    private void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            StartSlicing();
        }
        else if (Input.GetMouseButtonUp(0))
        {
            StopSlicing();
        }
        else if (slicing)
        {
            ContinueSlicing();
        }
    }

    private Vector3 GetMouseWorldPosition()
    {
        if (mainCamera == null) mainCamera = Camera.main;
        Vector3 mousePos = Input.mousePosition;
        mousePos.z = Mathf.Abs(mainCamera.transform.position.z);
        Vector3 worldPos = mainCamera.ScreenToWorldPoint(mousePos);
        worldPos.z = 0f;
        return worldPos;
    }

    private void StartSlicing()
    {
        CurrentStrokeId++;
        transform.position = GetMouseWorldPosition();
        slicing = true;

        if (bladeCollider != null) bladeCollider.enabled = true;
        if (bladeTrail != null)
        {
            bladeTrail.enabled = true;
            bladeTrail.Clear();
        }
    }

    private void StopSlicing()
    {
        slicing = false;
        if (bladeCollider != null) bladeCollider.enabled = false;
        if (bladeTrail != null) bladeTrail.enabled = false;
    }

    private void ContinueSlicing()
    {
        Vector3 oldPosition = transform.position;
        Vector3 newPosition = GetMouseWorldPosition();
        direction = newPosition - oldPosition;

        float velocity = Time.deltaTime > 0f ? direction.magnitude / Time.deltaTime : 0f;
        if (bladeCollider != null)
            bladeCollider.enabled = velocity > minSliceVelocity;

        if (velocity > minSliceVelocity)
        {
            CheckSliceHits(oldPosition, newPosition);
        }

        transform.position = newPosition;
    }

    private void CheckSliceHits(Vector3 startPos, Vector3 endPos)
    {
        Vector2 a = new Vector2(startPos.x, startPos.y);
        Vector2 b = new Vector2(endPos.x, endPos.y);

        Fruit[] allFruits = FindObjectsByType<Fruit>(FindObjectsSortMode.None);
        foreach (Fruit fruit in allFruits)
        {
            if (fruit == null) continue;

            Vector2 fruitXY = new Vector2(fruit.transform.position.x, fruit.transform.position.y);
            float dist = DistancePointToSegment(fruitXY, a, b);
            if (dist <= sliceRadius + 0.6f)
            {
                fruit.Slice(direction, endPos, sliceForce);
            }
        }

        Bomb[] allBombs = FindObjectsByType<Bomb>(FindObjectsSortMode.None);
        foreach (Bomb bomb in allBombs)
        {
            if (bomb == null) continue;

            Vector2 bombXY = new Vector2(bomb.transform.position.x, bomb.transform.position.y);
            float dist = DistancePointToSegment(bombXY, a, b);
            if (dist <= sliceRadius + 0.55f)
            {
                bomb.Explode();
            }
        }
        
    }

    private float DistancePointToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float sqrLen = ab.sqrMagnitude;
        if (sqrLen < 0.0001f) return Vector2.Distance(p, a);
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / sqrLen);
        Vector2 projection = a + t * ab;
        return Vector2.Distance(p, projection);
    }
}