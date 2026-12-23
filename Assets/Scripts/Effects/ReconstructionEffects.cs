using UnityEngine;
using UnityEngine.UI;

public class ReconstructionEffects : MonoBehaviour
{
    [Header("System Reference")]
    [SerializeField] private ReconstructionChamber chamber;

    [Header("Chamber Animation")]
    [SerializeField] private Image chamberImage;
    [SerializeField] private Sprite[] chamberFrames;
    [SerializeField] private float framesPerSecond = 6f;
    [SerializeField] private int idleFrame = 0;
    [SerializeField] private int completedFrame = 4;

    [Header("Monster Animation")]
    [SerializeField] private Image monsterImage;
    [SerializeField] private float floatSpeed = 2f;
    [SerializeField] private float floatHeight = 5f;

    private Vector2 originalPosition;
    private float animationTimer;

    // ---------- Unity Messages ----------

    private void Awake()
    {
        originalPosition = monsterImage.rectTransform.anchoredPosition;
    }

    private void OnEnable()
    {
        animationTimer = 0f;
    }

    private void LateUpdate()
    {
        if (!chamber.HasActiveJob)
            ShowIdle();
        else if (chamber.IsReady)
            ShowCompleted();
        else
            ShowReconstructing();
    }

    private void OnDisable()
    {
        animationTimer = 0f;

        if (monsterImage != null)
            ResetMonsterPosition();
    }

    // ---------- States ----------

    private void ShowIdle()
    {
        animationTimer = 0f;

        SetChamberFrame(idleFrame);
        SetMonsterAlpha(0f);
        ResetMonsterPosition();
    }

    private void ShowReconstructing()
    {
        AnimateChamber();
        SetMonsterAlpha(chamber.Progress);
        AnimateMonster();
    }

    private void ShowCompleted()
    {
        SetChamberFrame(completedFrame);
        SetMonsterAlpha(1f);
        AnimateMonster();
    }

    // ---------- Chamber ----------

    private void AnimateChamber()
    {
        if (!HasChamberFrames())
            return;

        animationTimer += Time.unscaledDeltaTime;

        int frameIndex = Mathf.FloorToInt(
            animationTimer * Mathf.Max(1f, framesPerSecond))
            % chamberFrames.Length;

        SetChamberFrame(frameIndex);
    }

    private void SetChamberFrame(int index)
    {
        if (!HasChamberFrames())
            return;

        index = Mathf.Clamp(index, 0, chamberFrames.Length - 1);
        chamberImage.sprite = chamberFrames[index];
    }

    private bool HasChamberFrames()
    {
        return chamberFrames != null && chamberFrames.Length > 0;
    }

    // ---------- Monster ----------

    private void AnimateMonster()
    {
        float offset = Mathf.Sin(Time.unscaledTime * floatSpeed) * floatHeight;

        monsterImage.rectTransform.anchoredPosition =
            originalPosition + Vector2.up * offset;
    }

    private void ResetMonsterPosition()
    {
        monsterImage.rectTransform.anchoredPosition = originalPosition;
    }

    private void SetMonsterAlpha(float alpha)
    {
        Color color = monsterImage.color;
        color.a = Mathf.Clamp01(alpha);
        monsterImage.color = color;
    }
}