using System;
using UnityEngine;

public static class OfflineEvolutionClock
{
    public static double GetElapsedSeconds(
        long savedUtcTicks,
        long currentUtcTicks)
    {
        if (savedUtcTicks <= 0 ||
            currentUtcTicks <= savedUtcTicks)
        {
            return 0d;
        }

        return (currentUtcTicks - savedUtcTicks)
            / (double)TimeSpan.TicksPerSecond;
    }

    public static bool IsAuraActive(
        EvolutionSessionSaveData session)
    {
        return session.remainingAuraDuration > 0f;
    }

    public static void AdvanceAura(
        EvolutionSessionSaveData session,
        MonsterEvolutionData evolution,
        float elapsed)
    {
        if (elapsed <= 0f ||
            evolution.auraInterval <= 0f ||
            evolution.auraDuration <= 0f)
        {
            return;
        }

        while (elapsed > 0f &&
               session.remainingEvolutionTime > 0f)
        {
            if (session.remainingAuraDuration > 0f)
            {
                float used = Mathf.Min(
                    elapsed,
                    session.remainingAuraDuration
                );

                session.remainingAuraDuration -= used;
                elapsed -= used;

                if (session.remainingAuraDuration <= 0f)
                {
                    session.remainingAuraDuration = 0f;

                    session.remainingAuraTime =
                        evolution.auraInterval;
                }
            }
            else
            {
                float used = Mathf.Min(
                    elapsed,
                    Mathf.Max(
                        0f,
                        session.remainingAuraTime
                    )
                );

                session.remainingAuraTime -= used;
                elapsed -= used;

                if (session.remainingAuraTime <= 0f)
                {
                    session.remainingAuraTime = 0f;

                    session.remainingAuraDuration =
                        Mathf.Min(
                            evolution.auraDuration,
                            session.remainingEvolutionTime
                        );

                    session.auraReleaseCount++;
                }
            }
        }
    }
}