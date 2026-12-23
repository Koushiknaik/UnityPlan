using System.Collections;
using UnityEngine;

public class HitEffect : MonoBehaviour
{
    [Header("Sprite Flash")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Color flashColor = Color.red;
    [SerializeField] private float flashDuration = 0.12f;

    [Header("Damage Popup")]
    [SerializeField] private DamagePopup damagePopupPrefab;
    [SerializeField] private Transform popupPoint;
    [SerializeField] private Vector3 popupOffset = new Vector3(0f, 1.4f, 0f);
    [SerializeField] private Color damageColor = Color.yellow;

    private Color originalColor;
    private Coroutine flashRoutine;

    // ---------- Unity Messages ----------

    private void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (spriteRenderer != null)
            originalColor = spriteRenderer.color;
    }

    private void OnDisable()
    {
        StopFlash();

        if (spriteRenderer != null)
            spriteRenderer.color = originalColor;
    }

    // ---------- Public Methods ----------

    public void PlayHitEffect(float damage, bool isCritical = false)
    {
        if (damage <= 0)
            return;

        SpawnDamagePopup(damage, isCritical);

        if (spriteRenderer == null)
            return;

        StopFlash();
        flashRoutine = StartCoroutine(Flash());
    }

    // ---------- Private Methods ----------

    private void SpawnDamagePopup(float damage, bool isCritical)
    {
        if (damagePopupPrefab == null)
            return;

        Vector3 spawnPosition = popupPoint != null
            ? popupPoint.position
            : transform.position + popupOffset;

        DamagePopup popup = Instantiate(
            damagePopupPrefab,
            spawnPosition,
            Quaternion.identity);

        popup.Setup(damage, damageColor, isCritical);
    }

    private IEnumerator Flash()
    {
        spriteRenderer.color = flashColor;

        yield return new WaitForSeconds(flashDuration);

        spriteRenderer.color = originalColor;
        flashRoutine = null;
    }

    private void StopFlash()
    {
        if (flashRoutine == null)
            return;

        StopCoroutine(flashRoutine);
        flashRoutine = null;
    }
}