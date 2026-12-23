using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class YSort : MonoBehaviour
{
    [Header("Sorting")]
    [SerializeField] private Transform sortPoint;
    [SerializeField] private int precision = 100;

    private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();

        if (sortPoint == null)
            sortPoint = transform;
    }

    private void LateUpdate()
    {
        int order = -Mathf.RoundToInt(sortPoint.position.y * precision);

        spriteRenderer.sortingOrder = order;
    }
}
