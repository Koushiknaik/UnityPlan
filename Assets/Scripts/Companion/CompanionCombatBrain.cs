using UnityEngine;

// Separate combat policy from movement, skill animations and evolution.
public enum CompanionCombatMode
{
    Normal = 0,
    Aggressive = 1,
    Defensive = 2,
    Stationary = 3
}

[DisallowMultipleComponent]
public class CompanionCombatBrain : MonoBehaviour
{
    [Header("Combat Mode")]
    [SerializeField] private CompanionCombatMode mode = CompanionCombatMode.Normal;

    [Header("Enemy Detection")]
    [Tooltip("Select the wild monster collider layers.")]
    [SerializeField] private LayerMask enemyLayer = -1;
    [SerializeField, Min(0.5f)] private float aggressiveRange = 6f;
    [SerializeField, Min(0.1f)] private float scanInterval = 0.35f;

    private CompanionController owner;
    private Transform player;
    private PlayerStats playerStats;
    private MonsterAttackMotion attackMotion;
    private float combatLeash;
    private CompanionCombatMode observedMode;
    private bool initialized;
    private float nextScan;

    private MonsterHealth selfAttacker;
    private MonsterHealth playerAttacker;
    private MonsterHealth playerAttackTarget;
    private MonsterHealth protectedAttacker;
    private MonsterHealth scannedTarget;

    private readonly Collider2D[] scanResults = new Collider2D[128];

    public CompanionCombatMode Mode => mode;

    public void Initialize(
        CompanionController companion,
        Transform playerTransform,
        float leashDistance)
    {
        owner = companion;
        player = playerTransform;
        playerStats = player != null
            ? player.GetComponentInParent<PlayerStats>()
            : null;

        attackMotion = GetComponent<MonsterAttackMotion>();
        combatLeash = Mathf.Max(0.1f, leashDistance);

        observedMode = mode;
        initialized = true;
        ClearTargets();
    }

    public void SetMode(CompanionCombatMode newMode)
    {
        mode = newMode;
        SyncMode();
    }

    // Also handles changing the serialized mode during Unity Play Mode.
    private void SyncMode()
    {
        if (observedMode == mode)
            return;

        observedMode = mode;
        ClearTargets();
    }

    public void ClearTargets()
    {
        selfAttacker = null;
        playerAttacker = null;
        playerAttackTarget = null;
        protectedAttacker = null;
        scannedTarget = null;
        nextScan = 0f;
    }

    public void RecordSelfAttack(MonsterHealth attacker)
    {
        SyncMode();

        // All modes may fight back against their own attacker.
        if (IsValid(attacker))
            selfAttacker = attacker;
    }

    public void RecordPlayerAttacked(MonsterHealth attacker)
    {
        SyncMode();

        if (mode != CompanionCombatMode.Stationary &&
            IsValid(attacker))
        {
            playerAttacker = attacker;
        }
    }

    public void RecordPlayerAttack(MonsterHealth enemy)
    {
        SyncMode();

        if ((mode == CompanionCombatMode.Normal ||
             mode == CompanionCombatMode.Aggressive) &&
            IsValid(enemy))
        {
            playerAttackTarget = enemy;
        }
    }

    public void RecordCompanionAttacked(
        CompanionController victim,
        MonsterHealth attacker)
    {
        SyncMode();

        if (mode != CompanionCombatMode.Defensive ||
            victim == null || victim == owner ||
            victim.OwnerPlayer != player ||
            victim.CombatMode != CompanionCombatMode.Stationary)
        {
            return;
        }

        if (IsValid(attacker))
            protectedAttacker = attacker;
    }

    public MonsterHealth ResolveTarget()
    {
        if (!initialized || owner == null ||
            owner.Monster == null || owner.Monster.isDead ||
            owner.IsEvolving || player == null)
        {
            return null;
        }

        SyncMode();

        selfAttacker = ValidOrNull(selfAttacker);
        playerAttacker = ValidOrNull(playerAttacker);
        playerAttackTarget = ValidOrNull(playerAttackTarget);
        protectedAttacker = ValidOrNull(protectedAttacker);
        scannedTarget = ValidOrNull(scannedTarget);

        switch (mode)
        {
            case CompanionCombatMode.Stationary:
                // Never assist the player or another companion.
                // Only return an enemy that actually hit this companion.
                return selfAttacker;

            case CompanionCombatMode.Defensive:
                // Protect party members before taking unrelated fights.
                if (playerAttacker != null)
                    return playerAttacker;

                if (protectedAttacker != null)
                    return protectedAttacker;

                if (scannedTarget != null &&
                    IsThreatToProtectedMember(scannedTarget, true))
                {
                    return scannedTarget;
                }

                scannedTarget = null;

                if (Time.time >= nextScan)
                    scannedTarget = Scan(true);

                return scannedTarget != null
                    ? scannedTarget
                    : selfAttacker;

            case CompanionCombatMode.Aggressive:
                if (selfAttacker != null)
                    return selfAttacker;

                if (playerAttacker != null)
                    return playerAttacker;

                if (playerAttackTarget != null)
                    return playerAttackTarget;

                // Commit to a chosen opponent until it is lost.
                if (scannedTarget == null && Time.time >= nextScan)
                    scannedTarget = Scan(false);

                return scannedTarget;

            default: // Normal: react, never initiate an independent fight.
                if (selfAttacker != null)
                    return selfAttacker;

                if (playerAttacker != null)
                    return playerAttacker;

                return playerAttackTarget;
        }
    }

    private MonsterHealth Scan(bool defensive)
    {
        nextScan = Time.time + scanInterval + Random.Range(0f, 0.08f);

        Vector2 center = defensive
            ? (Vector2)player.position
            : (Vector2)transform.position;

        float radius = defensive
            ? combatLeash
            : Mathf.Min(combatLeash, aggressiveRange);

        ContactFilter2D filter = new ContactFilter2D();
        filter.SetLayerMask(enemyLayer);
        filter.useTriggers = true;

        int count = Physics2D.OverlapCircle(
            center, radius, filter, scanResults);

        MonsterHealth nearest = null;
        float bestDistance = float.PositiveInfinity;

        for (int i = 0; i < count; i++)
        {
            Collider2D hit = scanResults[i];

            if (hit == null)
                continue;

            MonsterHealth enemy = hit.GetComponentInParent<MonsterHealth>();

            if (!IsValid(enemy))
                continue;

            float distance = Vector2.Distance(
                transform.position, enemy.transform.position);

            if (distance >= bestDistance)
                continue;

            if (defensive)
            {
                // Intercept an enemy already pursuing a protected target.
                if (!IsThreatToProtectedMember(enemy, false))
                    continue;
            }
            else
            {
                // Aggressive monsters acquire opponents they can see.
                if (distance > aggressiveRange)
                    continue;

                if (attackMotion != null &&
                    !attackMotion.HasClearHit(enemy.transform))
                {
                    continue;
                }
            }

            nearest = enemy;
            bestDistance = distance;
        }

        return nearest;
    }

    private bool IsThreatToProtectedMember(
        MonsterHealth enemy, bool includeSelf)
    {
        if (!IsValid(enemy))
            return false;

        MonsterController wild =
            enemy.GetComponentInParent<MonsterController>();

        if (wild == null)
            return false;

        Transform threatTarget = wild.CombatThreatTarget;

        if (threatTarget == null)
            return false;

        if (threatTarget == player ||
            (playerStats != null &&
             threatTarget.GetComponentInParent<PlayerStats>() == playerStats))
        {
            return true;
        }

        CompanionController victim =
            threatTarget.GetComponentInParent<CompanionController>();

        if (victim == null || victim.OwnerPlayer != player ||
            victim.Monster == null || victim.Monster.isDead ||
            victim.Monster.currentHealth <= 0f)
        {
            return false;
        }

        // Allow a defender to finish an intercepted enemy that retargets it.
        if (victim == owner)
            return includeSelf;

        return victim.CombatMode == CompanionCombatMode.Stationary;
    }

    private bool IsValid(MonsterHealth enemy)
    {
        return initialized && player != null &&
               enemy != null && !enemy.IsDead &&
               enemy.gameObject.activeInHierarchy &&
               Vector2.Distance(
                   player.position,
                   enemy.transform.position
               ) <= combatLeash;
    }

    private MonsterHealth ValidOrNull(MonsterHealth enemy)
    {
        return IsValid(enemy) ? enemy : null;
    }
}
