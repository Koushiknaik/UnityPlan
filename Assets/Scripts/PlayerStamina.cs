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