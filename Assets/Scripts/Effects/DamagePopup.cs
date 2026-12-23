using TMPro;
using UnityEngine;

public class DamagePopup : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TMP_Text damageText;

    [Header("Settings")]
    [SerializeField] private float moveSpeed = 0.8f;
    [SerializeField] private float lifeTime = 0.8f;
    [SerializeField] private float fadeStart = 0.3f;

    private float timer;
    private Color textColor;

    // ---------- Unity Messages ----------

    private void Awake()
    {
        if (damageText == null)
            damageText = GetComponent<TMP_Text>();
    }

    private void Update()
    {
        timer += Time.deltaTime;

        Move();
        Fade();

        if (timer >= lifeTime)
            Destroy(gameObject);
    }

    // ---------- Public Methods ----------

    public void Setup(float damage, Color color, bool isCritical = false)
    {
        if (damageText == null)
            return;

        damageText.text = "-" + Mathf.CeilToInt(damage);

        SetColor(isCritical ? new Color(1f, 0.12f, 0.12f, 1f) : color);

        if (isCritical)
        {
            damageText.fontStyle = FontStyles.Bold;
            damageText.fontSize *= 1.3f;

            lifeTime = 1.2f;
            fadeStart = 0.6f;
        }
    }

    public void SetupLevelUp()
    {
        if (damageText == null)
            return;

        damageText.text = "LEVEL UP!";
        damageText.fontStyle = FontStyles.Bold;

        SetColor(new Color(1f, 0.84f, 0.2f, 1f));

        moveSpeed = 0.6f;
        lifeTime = 1.8f;
        fadeStart = 1.2f;
        timer = 0f;
    }

    // ---------- Private Methods ----------

    private void SetColor(Color color)
    {
        textColor = color;
        damageText.color = textColor;
    }

    private void Move()
    {
        transform.position += Vector3.up * moveSpeed * Time.deltaTime;
    }

    private void Fade()
    {
        if (damageText == null || timer < fadeStart)
            return;

        float fade = Mathf.InverseLerp(fadeStart, lifeTime, timer);

        textColor.a = 1f - fade;
        damageText.color = textColor;
    }
}