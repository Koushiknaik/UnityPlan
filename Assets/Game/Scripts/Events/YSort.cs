using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class YSort : MonoBehaviour
{
    [Header("Sorting")]
    [SerializeField] private Transform sortPoint;
    [SerializeField] private int precision = 100;

    [Tooltip("Sort standalone scenery at the bottom of its sprite when no Sort Point is assigned.")]
    [SerializeField] private bool useSpriteBottom;

    private SpriteRenderer spriteRenderer;

    public void UseBuildingBase(Transform buildingBase)
    {
        // A deliberately placed marker takes precedence over the building default.
        if (sortPoint == null || sortPoint == transform)
            sortPoint = buildingBase;
    }

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void LateUpdate()
    {
        float y = sortPoint != null ? sortPoint.position.y :
            useSpriteBottom && spriteRenderer.sprite != null ? spriteRenderer.bounds.min.y : transform.position.y;
        int order = -Mathf.RoundToInt(y * precision);

        spriteRenderer.sortingOrder = order;
    }
}
