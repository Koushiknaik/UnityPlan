using System;
using UnityEngine;

public class CompanionDefense : MonoBehaviour
{
    public event Action<MonsterHealth> OnPlayerAttacked;

    public event Action<MonsterHealth> OnPlayerAttack;

    public event Action<CompanionController, MonsterHealth>
        OnCompanionAttacked;

    public void NotifyAttacker(MonsterHealth attacker)
    {
        if (attacker == null || attacker.IsDead)
            return;

        OnPlayerAttacked?.Invoke(attacker);
    }

    public void NotifyPlayerAttack(MonsterHealth enemy)
    {
        if (enemy == null || enemy.IsDead)
            return;

        OnPlayerAttack?.Invoke(enemy);
    }

    public void NotifyCompanionAttacked(
        CompanionController victim,
        MonsterHealth attacker)
    {
        if (victim == null ||
            attacker == null ||
            attacker.IsDead)
            return;

        OnCompanionAttacked?.Invoke(victim, attacker);
    }
}