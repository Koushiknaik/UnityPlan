using UnityEngine;
using System;

public class PlayerStamina : MonoBehaviour
{
    [Header("Stamina Settings")]
    [SerializeField] private float maxStamina = 100f;
    [SerializeField] private float regenerationRate = 15f;
    [SerializeField] private float regenerationDelay = 1f;

    public float CurrentStamina { get; private set; }
    public float MaxStamina => maxStamina;

    public event Action<float, float> OnStaminaChanged;

    private float lastConsumptionTime;

    private void Awake()
    {
        CurrentStamina = maxStamina;
    }

    private void Update()
    {
        RegenerateStamina();
    }
    public void IncreaseMaxStamina(float multiplier)
    {
        float previousMax = maxStamina;

        maxStamina = Mathf.Ceil(
            maxStamina * multiplier
        );

        float increase = maxStamina - previousMax;

        CurrentStamina = Mathf.Min(
            maxStamina,
            CurrentStamina + increase
        );

        OnStaminaChanged?.Invoke(
            CurrentStamina,
            maxStamina
        );
    }
    public void LoadSaveData(PlayerSaveData data)
    {
        if (data == null)
            return;

        maxStamina = Mathf.Max(
            1f,
            data.maxStamina
        );

        CurrentStamina = Mathf.Clamp(
            data.currentStamina,
            0f,
            maxStamina
        );

        lastConsumptionTime = Time.time;

        OnStaminaChanged?.Invoke(
            CurrentStamina,
            maxStamina
        );
    }
    public bool UseStamina(float amount)
    {
        if (CurrentStamina < amount)
            return false;

        CurrentStamina -= amount;
        lastConsumptionTime = Time.time;

        OnStaminaChanged?.Invoke(CurrentStamina, maxStamina);

        return true;
    }

    public void RestoreStamina(float amount)
    {
        CurrentStamina = Mathf.Min(
            CurrentStamina + amount,
            maxStamina
        );

        OnStaminaChanged?.Invoke(CurrentStamina, maxStamina);
    }

    private void RegenerateStamina()
    {
        if (CurrentStamina >= maxStamina)
            return;

        if (Time.time < lastConsumptionTime + regenerationDelay)
            return;

        CurrentStamina = Mathf.MoveTowards(
            CurrentStamina,
            maxStamina,
            regenerationRate * Time.deltaTime
        );

        OnStaminaChanged?.Invoke(CurrentStamina, maxStamina);
    }
}