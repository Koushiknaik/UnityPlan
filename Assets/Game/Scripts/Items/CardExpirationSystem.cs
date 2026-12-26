using System;
using UnityEngine;

public static class CardExpirationSystem
{
    public static bool IsMonsterCard(ItemData item)
    {
        return item != null &&
               item.itemType == ItemType.MonsterCard &&
               item.monsterData != null;
    }

    public static long CreateExpirationTime(ItemData item)
    {
        if (!IsMonsterCard(item))
            return 0;

        float lifetime = Mathf.Max(
            1f,
            item.monsterData.cardLifetime
        );

        return DateTime.UtcNow
            .AddSeconds(lifetime).Ticks;
    }

    public static bool IsExpired(long expirationTicks)
    {
        return expirationTicks > 0 &&
               DateTime.UtcNow.Ticks >= expirationTicks;
    }

    public static double GetRemainingSeconds(
        long expirationTicks)
    {
        if (expirationTicks <= 0)
            return 0;

        long remainingTicks =
            expirationTicks - DateTime.UtcNow.Ticks;

        return Math.Max(
            0d,
            TimeSpan.FromTicks(remainingTicks).TotalSeconds
        );
    }

    public static string GetFormattedTime(
        long expirationTicks)
    {
        long totalSeconds = (long)Math.Ceiling(
            GetRemainingSeconds(expirationTicks)
        );

        long hours = totalSeconds / 3600;
        long minutes = (totalSeconds % 3600) / 60;
        long seconds = totalSeconds % 60;

        if (hours > 0)
        {
            return $"{hours:00}:{minutes:00}:{seconds:00}";
        }

        return $"{minutes:00}:{seconds:00}";
    }
}