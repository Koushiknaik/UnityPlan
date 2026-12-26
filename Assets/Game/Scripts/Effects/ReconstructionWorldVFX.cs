using UnityEngine;

public class ReconstructionWorldVFX : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ReconstructionChamber chamber;

    [Header("Scene Effects")]
    [SerializeField] private GameObject reconstructingEffect;
    [SerializeField] private GameObject readyToCollectEffect;

    [Header("Monster Preview")]
    [SerializeField] private SpriteRenderer monsterSpriteRenderer;

    [Header("Floating Animation")]
    [SerializeField, Min(0f)] private float floatHeight = 0.08f;
    [SerializeField, Min(0f)] private float floatSpeed = 0.6f;

    [Header("Materialization")]
    [SerializeField, Range(0f, 1f)] private float startingAlpha = 0.1f;

    private Vector3 previewStartPosition;
    private Color previewStartColor;
    private float floatPhase;
    private bool previewWasVisible;

    private void Awake()
    {
        if (chamber == null)
            chamber = GetComponent<ReconstructionChamber>();

        if (monsterSpriteRenderer != null)
        {
            previewStartPosition =
                monsterSpriteRenderer.transform.localPosition;
            previewStartColor = monsterSpriteRenderer.color;
        }
    }

    private void OnEnable()
    {
        RefreshEffects();
    }

    private void Update()
    {
        if (previewWasVisible)
        {
            floatPhase = Mathf.Repeat(
                floatPhase + Time.unscaledDeltaTime * floatSpeed,
                1f
            );
        }

        RefreshEffects();
    }

    private void OnDisable()
    {
        SetEffect(reconstructingEffect, false);
        SetEffect(readyToCollectEffect, false);
        RefreshMonsterSprite(false);
    }

    private void RefreshEffects()
    {
        bool hasJob = chamber != null && chamber.HasActiveJob;
        bool isReady = hasJob && chamber.IsReady;

        SetEffect(reconstructingEffect, hasJob && !isReady);
        SetEffect(readyToCollectEffect, isReady);
        RefreshMonsterSprite(hasJob);
    }

    private void RefreshMonsterSprite(bool hasJob)
    {
        if (monsterSpriteRenderer == null)
            return;

        Sprite preview = null;

        if (hasJob && chamber.ActiveCard != null)
        {
            MonsterData monster = chamber.ActiveCard.monsterData;

            if (monster != null)
            {
                preview = monster.displaySprite != null
                    ? monster.displaySprite
                    : monster.icon;
            }
        }

        if (monsterSpriteRenderer.sprite != preview)
            monsterSpriteRenderer.sprite = preview;

        bool visible = preview != null;

        if (monsterSpriteRenderer.enabled != visible)
            monsterSpriteRenderer.enabled = visible;

        if (!visible)
        {
            previewWasVisible = false;
            floatPhase = 0f;
            monsterSpriteRenderer.transform.localPosition =
                previewStartPosition;
            monsterSpriteRenderer.color = previewStartColor;
            return;
        }

        if (!previewWasVisible)
            floatPhase = 0f;

        previewWasVisible = true;

        // Gentle floating motion around the Inspector position.
        float offsetY =
            Mathf.Sin(floatPhase * Mathf.PI * 2f) * floatHeight;

        monsterSpriteRenderer.transform.localPosition =
            previewStartPosition + Vector3.up * offsetY;

        // The monster gradually materializes as the timer progresses.
        float opacity = Mathf.Lerp(
            startingAlpha,
            1f,
            chamber.Progress
        );

        Color color = previewStartColor;
        color.a *= opacity;
        monsterSpriteRenderer.color = color;
    }

    private void SetEffect(GameObject effect, bool visible)
    {
        if (effect != null && effect.activeSelf != visible)
            effect.SetActive(visible);
    }
}
