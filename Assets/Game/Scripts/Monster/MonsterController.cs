using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class MonsterController : MonoBehaviour
{
    private string evolutionSpawnerID;
    private MonsterSkillData lastUsedSkill;

    private readonly List<MonsterSkillData> availableSkills =
        new List<MonsterSkillData>();
    [Header("Modular Movement Skills")]
    [SerializeField] private Transform leapVisual;

    private readonly ModularMeleeRuntime meleeRuntime =
        new ModularMeleeRuntime();
    private readonly List<float> availableSkillWeights =
        new List<float>();

    private readonly HashSet<Transform> nearbySkillTargets =
        new HashSet<Transform>();
    public string EvolutionSpawnerID =>
        evolutionSpawnerID;
    private float nextModularProjectileCheck;
    [Header("Intelligent Skill AI")]

    [SerializeField, Min(0.1f)]
    private float smartSkillCheckInterval = 0.35f;

    private float nextSmartSkillCheck;

    private readonly MonsterSkillAI smartSkillAI =
        new MonsterSkillAI();
    [Header("Intelligent Movement")]
    [SerializeField] private float chaseReleaseBuffer = 1.5f;

    private MonsterNavigation2D navigation;
    private Vector2 navigationDestination;
    private Transform pursuedTarget;
    private bool hadCombatTarget;
    private bool returningHome;
    private float blockedMovementTime;
    private bool IsValidSavedEnemyValue(float value)
    {
        return !float.IsNaN(value) &&
               !float.IsInfinity(value);
    }
    public void SetEvolutionSpawnerID(string id)
    {
        evolutionSpawnerID = id;
    }
    public Transform CombatThreatTarget
    {
        get
        {
            if (isCastingSkill &&
       skillTarget != null &&
       !MonsterSkillAI.IsSupport(activeSkill))
            {
                return skillTarget;
            }

            if (isAttacking && lockedAttackTarget != null)
                return lockedAttackTarget;

            return hadCombatTarget
                ? pursuedTarget
                : null;
        }
    }
    private Vector2 skillLungeOrigin;
    private Vector2 skillLungeDestination;
    private Vector2 skillLungeImpactPosition;

    private float skillLungeElapsed;
    private bool lungeImpactPending;
    private bool lungeReturnPending;
    [Header("Monster Data")]
    [SerializeField] private MonsterData monsterData;

    [Header("Target")]
    [SerializeField] private Transform player;
    [Header("Automatic Skills")]
    [SerializeField] private bool enableAutoSkills = true;

    [SerializeField] private float minSkillInterval = 3f;

    [SerializeField] private float maxSkillInterval = 5f;

    private MonsterSkillExecutor skillExecutor;

    private float nextSkillTime;

    private bool isCastingSkill;

    private MonsterSkillData activeSkill;

    private Transform skillTarget;

    private float skillCastTimer;

    private bool skillImpactApplied;
    [Header("Animation")]
    [SerializeField] private Animator animator;
    private PlayerStats playerStats;

    private MonsterAttackMotion attackMotion;
    private float attackTimer;
    private bool attackDamageApplied;
    private const float AttackDuration = 0.8f;
    private float currentAttackDuration = 0.8f;
    private Vector2 actualMovementDirection;
    [Header("Combat Targeting")]
    [SerializeField] private float combatLeashDistance = 10f;

    private CompanionHealth companionTarget;
    [Header("Obstacle Avoidance")]
    [SerializeField] private LayerMask obstacleLayer;
    [SerializeField] private float bodyRadius = 0.3f;
    [SerializeField] private float obstaclePadding = 0.05f;
    [SerializeField] private float avoidanceLookAhead = 0.5f;

    private int avoidanceSide = 1;

    private static readonly float[] avoidanceAngles =
    {
    30f, 60f, 90f, 120f
};
    [Header("Wall Navigation")]
    [SerializeField] private float wallFollowDuration = 1f;

    private bool followingWall;
    private float wallFollowUntil;
    private Vector2 wallFollowDirection;
    [Header("Evolution Aura")]
    [SerializeField] private float auraCheckInterval = 0.25f;

    [SerializeField] private bool attractedByAura;

    private EvolutionManager evolutionManager;

    private EvolutionSession auraTarget;

    private float auraCheckTimer;

    private bool attackWasAuraTarget;
    private CompanionHealth attackCompanionTarget;
    private Transform currentTarget;
    private Transform lockedAttackTarget;

    private Rigidbody2D rb;

    private Vector2 movement;
    private Vector2 lastDirection = Vector2.down;

    private Vector2 startPosition;
    private Vector2 patrolDestination;

    private float currentSpeed;
    private float attackCooldownTimer;
    private float patrolWaitTimer;

    private bool isChasing;
    private bool isAttacking;
    private bool isWaitingAtPatrolPoint;

    public bool IsChasing => isChasing;
    public bool IsAttacking => isAttacking;
    public Transform Player => player;
    public MonsterData Data => monsterData;

    private CinderkitFacing cinderkitFacing;
    private void Awake()
    {
        cinderkitFacing = GetComponent<CinderkitFacing>();
        rb = GetComponent<Rigidbody2D>();
        navigation = GetComponent<MonsterNavigation2D>();

        if (navigation == null)
        {
            navigation =
                gameObject.AddComponent<MonsterNavigation2D>();
        }

        navigation.Configure(
            obstacleLayer,
            bodyRadius,
            obstaclePadding
        );
        skillExecutor = GetComponent<MonsterSkillExecutor>();

        if (skillExecutor == null)
        {
            skillExecutor =
                gameObject.AddComponent<MonsterSkillExecutor>();
        }

        nextSkillTime = Time.time + Random.Range(
            minSkillInterval,
            maxSkillInterval
        );
        attackMotion = GetComponent<MonsterAttackMotion>();

        if (attackMotion == null)
            attackMotion = gameObject.AddComponent<MonsterAttackMotion>();

        if (animator == null)
            animator = GetComponent<Animator>();

        if (monsterData == null)
        {
            Debug.LogError("MonsterData is missing!", this);
            enabled = false;
            return;
        }

        startPosition = rb.position;
        patrolDestination = startPosition;
    }

    private void Start()
    {
        if (player == null)
        {
            GameObject playerObject =
                GameObject.FindGameObjectWithTag("Player");

            if (playerObject != null)
                player = playerObject.transform;
        }

        if (player != null)
        {
            playerStats = player.GetComponentInParent<PlayerStats>();
        }
        Debug.Log(
    "[WILD SKILL CHECK] " + monsterData.monsterName +
    " | Level: " + monsterData.monsterLevel +
    " | Skills: " + monsterData.learnableSkills.Length
);

        foreach (var unlock in monsterData.learnableSkills)
        {
            if (unlock == null || unlock.skillData == null)
                continue;

            Debug.Log(
                "Skill: " + unlock.skillData.skillName +
                " | Required Level: " + unlock.requiredMonsterLevel +
                " | Type: " + unlock.skillData.skillType
            );
        }
    }

    private void Update()
    {
        if (CombatStatus.Stunned(this))
        {
            movement = Vector2.zero;
            currentSpeed = 0f;
            return;
        }
        UpdateAuraTarget();
        movement = Vector2.zero;
        currentSpeed = 0f;
        isChasing = false;

        if (attackCooldownTimer > 0f)
            attackCooldownTimer -= Time.deltaTime;
        if (isCastingSkill)
        {
            UpdateSkillCast();
            return;
        }
        // Wait until the actual attack animation finishes.
        if (isAttacking)
        {
            attackTimer -= Time.deltaTime;

            float elapsedTime =
     currentAttackDuration - attackTimer;

            if (!attackDamageApplied &&
                elapsedTime >= currentAttackDuration * 0.5f)
            {
                attackDamageApplied = true;

                ApplyAttackDamage();
            }

            if (attackTimer <= 0f)
            {
                isAttacking = false;
            }

            UpdateAnimation();
            return;
        }
        currentTarget = GetCombatTarget();

        bool canEngage = CanEngage(currentTarget);

        if (!canEngage &&
            TryAutoCastSmartSkill(false))
            return;
        if (canEngage)
        {
            if (!hadCombatTarget ||
                pursuedTarget != currentTarget)
            {
                navigation.ResetPath();
            }

            pursuedTarget = currentTarget;
            hadCombatTarget = true;
            returningHome = false;

            Vector2 directionToTarget =
                (Vector2)currentTarget.position - rb.position;

            float distance = directionToTarget.magnitude;

            if (TryAutoCastSmartSkill(true))
                return;

            if (distance <= monsterData.attackRange &&
                attackMotion.HasClearHit(currentTarget))
            {
                FaceDirection(directionToTarget);

                if (attackCooldownTimer <= 0f)
                    StartAttack();

                UpdateAnimation();
                return;
            }

            isChasing = true;

            SetNavigationGoal(
                currentTarget.position,
                monsterData.runSpeed
            );

            UpdateAnimation();
            return;
        }

        if (hadCombatTarget)
        {
            hadCombatTarget = false;
            pursuedTarget = null;
            returningHome = true;
            isWaitingAtPatrolPoint = false;

            navigation.ResetPath();
        }

        if (returningHome)
            ReturnToSpawn();
        else
            Patrol();

        UpdateAnimation();
    }
    private void FixedUpdate()
    {
        if (isCastingSkill)
        {
            if (activeSkill != null &&
                activeSkill.useModularRuntime &&
                activeSkill.deliveryProfile
                    is MovementSkillDeliveryData)
            {
                bool completed = meleeRuntime.Step(
                    activeSkill,
                    skillExecutor,
                    rb,
                    skillTarget,
                    lastDirection,
                    leapVisual
                );

                if (completed)
                    FinishSkillCast();

                return;
            }

            if (activeSkill != null &&
                activeSkill.RuntimeAttackStyle ==
                MonsterSkillAttackStyle.Lunge)
            {
                UpdateWildLungePhysics();
            }
            else
            {
                rb.linearVelocity = Vector2.zero;
            }

            return;
        }

        if (attackMotion != null &&
            attackMotion.Active)
        {
            actualMovementDirection = Vector2.zero;

            attackMotion.PhysicsStep();

            return;
        }

        if (movement.sqrMagnitude < 0.001f)
        {
            actualMovementDirection = Vector2.zero;
            blockedMovementTime = 0f;

            rb.linearVelocity = Vector2.zero;

            return;
        }

        if (CombatStatus.Immobile(this))
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }
        Vector2 delta = navigation.GetMoveDelta(
            navigationDestination,
            currentSpeed *
CombatStatus.Move(this) *
Time.fixedDeltaTime
        );

        if (delta.sqrMagnitude < 0.000001f)
        {
            actualMovementDirection = Vector2.zero;

            rb.linearVelocity = Vector2.zero;

            blockedMovementTime += Time.fixedDeltaTime;

            if (!isChasing &&
                !returningHome &&
                blockedMovementTime >= 0.8f)
            {
                BeginPatrolWait();
                blockedMovementTime = 0f;
            }

            return;
        }

        blockedMovementTime = 0f;

        actualMovementDirection = delta.normalized;

        rb.MovePosition(rb.position + delta);
    }
    private bool CanEngage(Transform target)
    {
        if (target == null)
            return false;

        if (IsAuraTargetValid())
            return true;

        bool companion = IsCompanionTargetValid();

        if (returningHome && !companion)
            return false;

        float detection = companion
            ? combatLeashDistance
            : Mathf.Max(
                monsterData.detectionRange,
                monsterData.attackRange
            );

        float leash = Mathf.Max(
            combatLeashDistance,
            Mathf.Max(
                monsterData.detectionRange,
                monsterData.attackRange
            )
        );

        if (Vector2.Distance(
                startPosition,
                target.position) > leash ||
            Vector2.Distance(
                startPosition,
                rb.position) >
                leash + chaseReleaseBuffer)
        {
            return false;
        }

        if (hadCombatTarget &&
            pursuedTarget == target)
        {
            detection += chaseReleaseBuffer;
        }

        return Vector2.Distance(
            rb.position,
            target.position
        ) <= detection;
    }

    private void SetNavigationGoal(
        Vector2 destination,
        float speed)
    {
        navigationDestination = destination;

        movement =
            (destination - rb.position).normalized;

        currentSpeed = speed;
    }

    private void ReturnToSpawn()
    {
        if (Vector2.Distance(
                rb.position,
                startPosition) <= 0.18f)
        {
            returningHome = false;

            patrolDestination = startPosition;

            BeginPatrolWait();

            return;
        }

        SetNavigationGoal(
            startPosition,
            monsterData.walkSpeed
        );
    }
    private bool TryAutoCastModularProjectile(
    bool canEngage)
    {
        if (!enableAutoSkills ||
            isAttacking ||
            isCastingSkill ||
            skillExecutor == null ||
            !skillExecutor.IsAlive ||
            monsterData == null ||
            monsterData.learnableSkills == null ||
            Time.time < nextSkillTime ||
            Time.time < nextModularProjectileCheck)
            return false;

        nextModularProjectileCheck = Time.time + 0.35f;

        foreach (MonsterSkillUnlock unlock
            in monsterData.learnableSkills)
        {
            if (unlock == null ||
                unlock.skillData == null ||
                monsterData.monsterLevel <
                    unlock.requiredMonsterLevel)
                continue;

            MonsterSkillData skill = unlock.skillData;

            if (!skill.useModularRuntime)
                continue;

            if (!ModularProjectileRuntime.IsSupport(skill) &&
                !canEngage)
                continue;

            if (!skillExecutor.TryBeginModularProjectile(
                skill,
                canEngage ? currentTarget : null,
                true,
                out Transform target))
                continue;

            StartSkillCast(skill, target);

            return true;
        }

        return false;
    }
    private void BeginPatrolWait()
    {
        isWaitingAtPatrolPoint = true;

        patrolWaitTimer =
            Mathf.Max(
                0.2f,
                monsterData.patrolWaitTime
            ) * Random.Range(0.75f, 1.35f);

        movement = Vector2.zero;

        currentSpeed = 0f;

        navigation.ResetPath();
    }

    private void Patrol()
    {
        if (isWaitingAtPatrolPoint)
        {
            patrolWaitTimer -= Time.deltaTime;

            if (patrolWaitTimer > 0f)
                return;

            ChoosePatrolDestination();

            return;
        }

        if (Vector2.Distance(
                rb.position,
                patrolDestination) <= 0.18f)
        {
            BeginPatrolWait();

            return;
        }

        SetNavigationGoal(
            patrolDestination,
            monsterData.walkSpeed
        );
    }

    private void ChoosePatrolDestination()
    {
        if (!navigation.TryChoosePatrolPoint(
            startPosition,
            monsterData.patrolRadius,
            out patrolDestination))
        {
            BeginPatrolWait();

            return;
        }

        isWaitingAtPatrolPoint = false;

        navigation.ResetPath();
    }

    private void ResetNavigationState()
    {
        navigation?.ResetPath();

        pursuedTarget = null;
        hadCombatTarget = false;
        returningHome = false;
        blockedMovementTime = 0f;

        actualMovementDirection = Vector2.zero;
        movement = Vector2.zero;
        currentSpeed = 0f;
        isChasing = false;
    }
    private bool IsDirectionClear(
    Vector2 direction,
    float distance)
    {
        RaycastHit2D[] hits = Physics2D.CircleCastAll(
            rb.position,
            bodyRadius,
            direction,
            distance + obstaclePadding,
            obstacleLayer
        );

        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null)
                continue;

            if (hit.collider.isTrigger)
                continue;

            if (hit.collider.attachedRigidbody == rb)
                continue;

            if (hit.collider.transform.IsChildOf(transform))
                continue;

            // Allow movement away from a touching surface.
            if (hit.distance <= 0.001f &&
                Vector2.Dot(direction, hit.normal) > 0.01f)
            {
                continue;
            }

            return false;
        }

        return true;
    }
    private Vector2 GetSafeDirection(
     Vector2 desiredDirection,
     float moveDistance)
    {
        float checkDistance = Mathf.Max(
            moveDistance,
            avoidanceLookAhead
        );

        // Return to normal movement once the
        // desired direction becomes clear.
        if ((!followingWall ||
            Time.time >= wallFollowUntil) &&
            IsDirectionClear(
                desiredDirection,
                checkDistance))
        {
            followingWall = false;
            return desiredDirection;
        }

        // Continue following the same direction
        // instead of constantly changing sides.
        if (followingWall)
        {
            if (IsDirectionClear(
                wallFollowDirection,
                checkDistance))
            {
                return wallFollowDirection;
            }

            for (int i = 1; i <= 6; i++)
            {
                Vector2 direction = RotateDirection(
                    wallFollowDirection,
                    i * 30f * avoidanceSide
                );

                if (IsDirectionClear(
                    direction,
                    checkDistance))
                {
                    wallFollowDirection = direction;
                    return direction;
                }
            }

            followingWall = false;
        }

        // Find a direction around the obstacle.
        for (int side = 0; side < 2; side++)
        {
            for (int angle = 30; angle <= 180; angle += 30)
            {
                Vector2 direction = RotateDirection(
                    desiredDirection,
                    angle * avoidanceSide
                );

                if (!IsDirectionClear(
                    direction,
                    checkDistance))
                {
                    continue;
                }

                followingWall = true;

                wallFollowDirection = direction;

                wallFollowUntil =
                    Time.time + wallFollowDuration;

                return direction;
            }

            avoidanceSide *= -1;
        }

        return Vector2.zero;
    }
    private bool TryAutoCastSkill()
    {

        Debug.Log(skillExecutor.name);

        if (!enableAutoSkills ||
            isAttacking ||
            isCastingSkill ||
            skillExecutor == null ||
            !skillExecutor.IsAlive ||
            currentTarget == null ||
            monsterData.learnableSkills == null)
            return false;

        Debug.Log("AutoSkill trying to use");
        if (Time.time < nextSkillTime)
            return false;

        nextSkillTime = Time.time + 0.25f;

        if (!attackMotion.HasClearHit(currentTarget))
            return false;

        availableSkills.Clear();
        availableSkillWeights.Clear();

        float distance = Vector2.Distance(
            rb.position,
            currentTarget.position
        );

        float totalWeight = 0f;

        foreach (MonsterSkillUnlock unlock
            in monsterData.learnableSkills)
        {
            if (unlock == null ||
                unlock.skillData == null)
                continue;

            if (monsterData.monsterLevel <
                unlock.requiredMonsterLevel)
                continue;

            MonsterSkillData skill = unlock.skillData;
            if (skill.useModularRuntime)
                continue;
           
            if (skill.skillType != MonsterSkillType.Active)
                continue;

            // Only damage skills for now.
            if (skill.skillEffect != MonsterSkillEffect.Damage)
                continue;

            if (!skillExecutor.IsSkillReady(skill))
                continue;

            if (availableSkills.Contains(skill))
                continue;

            float weight = 1f;

            switch (skill.RuntimeAttackStyle)
            {
                case MonsterSkillAttackStyle.Stationary:

                    if (!skillExecutor.CanUseSkill(
                        skill, currentTarget))
                        continue;

                    weight = 2f;

                    break;

                case MonsterSkillAttackStyle.Lunge:

                    if (!skillExecutor.CanUseSkill(
                        skill, currentTarget))
                        continue;

                    if (distance >
                        skill.lungeDistance +
                        skill.lungeStopDistance + 0.25f)
                        continue;

                    weight = distance >
                        skill.lungeStopDistance + 0.3f
                        ? 3f
                        : 1f;

                    break;

                case MonsterSkillAttackStyle.Projectile:

                    if (!skillExecutor.CanUseSkill(
                        skill, currentTarget))
                        continue;

                    if (skill.projectilePrefab == null ||
                        skill.projectilePrefab
                            .GetComponent<MonsterProjectile>() == null)
                        continue;

                    if (distance >
                        skill.projectileTravelDistance)
                        continue;

                    // Prefer ranged attacks at longer distances.
                    weight = distance > monsterData.attackRange
                        ? 4f
                        : 1f;

                    break;

                case MonsterSkillAttackStyle.Area:

                    if (skill.targetType !=
                        MonsterSkillTarget.MultipleEnemies)
                        continue;

                    if (distance > skill.areaRadius)
                        continue;

                    int nearbyEnemies =
                        CountWildSkillTargets(skill.areaRadius);

                    if (nearbyEnemies == 0)
                        continue;

                    // Prefer area attacks against groups.
                    weight = 1.5f +
                        Mathf.Max(0, nearbyEnemies - 1) * 2f;

                    break;

                default:

                    continue;
            }

            // Reduce repeated use of the same skill.
            if (skill == lastUsedSkill)
            {
                weight *= 0.25f;
            }

            availableSkills.Add(skill);
            availableSkillWeights.Add(weight);

            totalWeight += weight;
        }
        Debug.Log("avialbe skill count " + availableSkills.Count);
        if (availableSkills.Count == 0)
            return false;

        // Weighted random selection.
        float randomValue = Random.Range(
            0f,
            totalWeight
        );

        int selectedIndex = availableSkills.Count - 1;

        for (int i = 0; i < availableSkills.Count; i++)
        {
            randomValue -= availableSkillWeights[i];

            if (randomValue <= 0f)
            {
                selectedIndex = i;
                break;
            }
        }

        MonsterSkillData selectedSkill =
            availableSkills[selectedIndex];

        lastUsedSkill = selectedSkill;

        Debug.Log(
            "[SMART AI] " +
            monsterData.monsterName +
            " | Selected: " + selectedSkill.skillName +
            " | Available Skills: " + availableSkills.Count +
            " | Target Distance: " + distance.ToString("F2")
        );

        StartSkillCast(
            selectedSkill,
            currentTarget
        );

        return true;
    }
    private float nextWildHealCheck;

    private bool TryAutoCastHealingSkill()
    {
        if (!enableAutoSkills ||
            isAttacking ||
            isCastingSkill ||
            skillExecutor == null ||
            !skillExecutor.IsAlive ||
            monsterData == null ||
            monsterData.learnableSkills == null)
            return false;

        if (Time.time < nextWildHealCheck ||
            Time.time < nextSkillTime)
            return false;

        nextWildHealCheck = Time.time + 0.35f;

        foreach (MonsterSkillUnlock unlock
            in monsterData.learnableSkills)
        {
            if (unlock == null ||
                unlock.skillData == null)
                continue;

            if (monsterData.monsterLevel <
                unlock.requiredMonsterLevel)
                continue;

            MonsterSkillData skill = unlock.skillData;
            if (skill.useModularRuntime)
                continue;
            if (skill.skillEffect != MonsterSkillEffect.Heal)
                continue;

            if (!skillExecutor.TryBeginWildHealing(skill))
                continue;

            StartSkillCast(skill, transform);

            return true;
        }

        return false;
    }
    private int CountWildSkillTargets(float radius)
    {
        nearbySkillTargets.Clear();

        Collider2D[] hits = Physics2D.OverlapCircleAll(
            transform.position,
            radius
        );

        foreach (Collider2D hit in hits)
        {
            Transform target = null;

            CompanionHealth companion =
                hit.GetComponentInParent<CompanionHealth>();

            if (companion != null && !companion.IsDead)
            {
                target = companion.transform;
            }
            else
            {
                PlayerStats player =
                    hit.GetComponentInParent<PlayerStats>();

                if (player != null && !player.IsDead)
                {
                    target = player.transform;
                }
            }

            if (target == null)
                continue;

            if (!attackMotion.HasClearHit(target))
                continue;

            nearbySkillTargets.Add(target);
        }

        return nearbySkillTargets.Count;
    }
    private void PrepareWildSkillLunge(
    MonsterSkillData skill,
    Transform target)
    {
        skillLungeOrigin = rb.position;
        skillLungeDestination = rb.position;
        skillLungeImpactPosition = rb.position;

        skillLungeElapsed = 0f;

        lungeImpactPending = false;
        lungeReturnPending = false;

        if (target == null)
            return;

        Vector2 delta =
            (Vector2)target.position - rb.position;

        float distance = Mathf.Min(
            Mathf.Max(0f, skill.lungeDistance),
            Mathf.Max(
                0f,
                delta.magnitude - skill.lungeStopDistance
            )
        );

        skillLungeDestination =
            skillLungeOrigin +
            delta.normalized * distance;

        Debug.Log(
            "[WILD LUNGE] " +
            skill.skillName +
            " | Distance: " +
            distance.ToString("F2")
        );
    }
    private void StartSkillCast(
    MonsterSkillData skill,
    Transform target)
    {
        isCastingSkill = true;

        activeSkill = skill;
        skillTarget = target;

        skillImpactApplied = false;

        skillCastTimer = Mathf.Max(
            0.1f,
            skill.RuntimeCastDuration
        );

        movement = Vector2.zero;
        actualMovementDirection = Vector2.zero;
        currentSpeed = 0f;

        rb.linearVelocity = Vector2.zero;

        Vector2 direction =
            (Vector2)target.position - rb.position;

        FaceDirection(direction);

        if (animator != null)
        {
            animator.SetBool("IsMoving", false);
            animator.SetBool("IsRunning", false);
            animator.SetBool("IsAttacking", false);

            animator.SetFloat("MoveX", lastDirection.x);
            animator.SetFloat("MoveY", lastDirection.y);

            if (!string.IsNullOrEmpty(skill.RuntimeAnimationName))
            {
                animator.Play(
                    skill.RuntimeAnimationName,
                    0,
                    0f
                );
                GolemCrystalFX.Windup(skill, transform, lastDirection);
                SlimeWaterFX.Windup(skill, transform);
            }
        }
        if (!skill.useModularRuntime &&
      skill.RuntimeAttackStyle ==
      MonsterSkillAttackStyle.Lunge)
        {
            PrepareWildSkillLunge(skill, target);
        }

    }
    private void UpdateWildLungePhysics()
    {
        if (activeSkill == null ||
            skillExecutor == null ||
            !skillExecutor.IsAlive)
        {
            FinishSkillCast();
            return;
        }

        float duration = Mathf.Max(
            0.1f,
            activeSkill.RuntimeCastDuration
        );

        float impactTime = duration * Mathf.Clamp(
            activeSkill.RuntimeImpactProgress,
            0.05f,
            0.95f
        );

        if (lungeReturnPending)
        {
            FinishSkillCast();
            return;
        }

        if (lungeImpactPending)
        {
            lungeImpactPending = false;
            skillImpactApplied = true;

            skillLungeImpactPosition = rb.position;

            bool successful = false;

            if (skillTarget != null &&
      Vector2.Distance(
          rb.position,
          skillTarget.position
      ) <= activeSkill.lungeStopDistance + 0.25f &&
      attackMotion.HasClearHit(skillTarget))
            {
                successful = skillExecutor.TryUseSkill(
                    activeSkill,
                    skillTarget
                );
            }

            if (successful)
            {
                AudioManager.Instance?.PlaySoundAtPosition(
                    SoundType.SkillActivation,
                    transform.position
                );

                if (activeSkill.skillVFX != null)
                {
                    GameObject effect = Instantiate(
                        activeSkill.skillVFX,
                        transform.position,
                        Quaternion.identity
                    );

                    Destroy(
                        effect,
                        Mathf.Max(
                            0.1f,
                            activeSkill.effectDuration
                        )
                    );
                }
            }

            return;
        }

        skillLungeElapsed += Time.fixedDeltaTime;

        if (!skillImpactApplied)
        {
            float progress = Mathf.Clamp01(
                skillLungeElapsed / impactTime
            );

            Vector2 desired = Vector2.Lerp(
                skillLungeOrigin,
                skillLungeDestination,
                Mathf.SmoothStep(0f, 1f, progress)
            );

            attackMotion.MoveSafely(desired);

            if (progress >= 1f)
            {
                skillLungeElapsed = impactTime;
                lungeImpactPending = true;
            }
        }
        else
        {
            float returnDuration =
                duration - impactTime;

            float progress = Mathf.Clamp01(
                (skillLungeElapsed - impactTime) /
                returnDuration
            );

            Vector2 desired = Vector2.Lerp(
                skillLungeImpactPosition,
                skillLungeOrigin,
                Mathf.SmoothStep(0f, 1f, progress)
            );

            attackMotion.MoveSafely(desired);

            if (progress >= 1f)
            {
                lungeReturnPending = true;
            }
        }
    }

    private MonsterData originalMonsterData;
    private MonsterData runtimeMonsterData;

    public void SetSpawnLevel(int level)
    {
        if (originalMonsterData == null)
            originalMonsterData = monsterData;

        if (originalMonsterData == null)
            return;

        if (runtimeMonsterData != null)
            Destroy(runtimeMonsterData);

        monsterData =
            originalMonsterData.CreateWildLevelData(level);

        runtimeMonsterData =
            monsterData != originalMonsterData
                ? monsterData
                : null;
    }

    private void OnDestroy()
    {
        if (runtimeMonsterData != null)
            Destroy(runtimeMonsterData);
    }
    private bool LaunchWildSkillProjectile()
    {
        MonsterSkillData skill = activeSkill;

        if (skill == null ||
            skillTarget == null ||
            skillExecutor == null)
            return false;

        if (!attackMotion.HasClearHit(skillTarget))
            return false;

        if (!skillExecutor.BeginWildProjectileCast(
            skill, skillTarget))
            return false;

        Vector2 direction =
            (Vector2)skillTarget.position - rb.position;

        if (direction.sqrMagnitude < 0.001f)
            direction = lastDirection;

        direction.Normalize();

        FaceDirection(direction);

        MonsterSkillExecutor executor = skillExecutor;

        GameObject projectileObject = Instantiate(
            skill.projectilePrefab,
            transform.position,
            Quaternion.identity
        );

        MonsterProjectile projectile =
            projectileObject.GetComponent<MonsterProjectile>();

        if (projectile == null)
        {
            Destroy(projectileObject);
            return false;
        }

        projectile.InitializeWild(
            transform,
            direction,
            skill.projectileSpeed,
            skill.projectileTravelDistance,

            (target, hitPosition) =>
            {
                SpawnWildProjectileHitEffect(
                    skill,
                    hitPosition
                );

                if (executor != null)
                {
                    executor.ApplyWildProjectileImpact(
                        skill,
                        target
                    );
                }
            },

            hitPosition =>
            {
                SpawnWildProjectileHitEffect(
                    skill,
                    hitPosition
                );
            }
        );

        Debug.Log(
            "[WILD PROJECTILE] " +
            monsterData.monsterName +
            " launched " + skill.skillName
        );

        return true;
    }
    private void UpdateSkillCast()
    {
        if (activeSkill != null &&
            activeSkill.RuntimeAttackStyle ==
            MonsterSkillAttackStyle.Lunge)
        {
            return;
        }
        if (activeSkill == null ||
            skillExecutor == null ||
            !skillExecutor.IsAlive)
        {
            FinishSkillCast();
            return;
        }

        skillCastTimer -= Time.deltaTime;

        float duration = Mathf.Max(
            0.1f,
            activeSkill.RuntimeCastDuration
        );

        float elapsedTime =
            duration - skillCastTimer;

        float impactTime =
            duration * activeSkill.RuntimeImpactProgress;

        if (!skillImpactApplied &&
       elapsedTime >= impactTime)
        {
            skillImpactApplied = true;

            bool successful = false;

            if (activeSkill.useModularRuntime)
            {
                successful = ModularProjectileRuntime.Launch(
                    activeSkill,
                    skillExecutor,
                    skillTarget,
                    lastDirection
                );
            }
            else if (activeSkill.skillEffect ==
                     MonsterSkillEffect.Heal)
            {
                successful =
                    skillExecutor.ApplyHealingSkillImpact(
                        activeSkill
                    );
            }
            else if (activeSkill.RuntimeAttackStyle ==
                     MonsterSkillAttackStyle.Projectile)
            {
                successful = LaunchWildSkillProjectile();
            }
            else if (activeSkill.RuntimeAttackStyle ==
                     MonsterSkillAttackStyle.Area)
            {
                successful =
                    skillExecutor.TryUseWildAreaSkill(
                        activeSkill
                    );
            }
            else if (skillTarget != null &&
                     attackMotion.HasClearHit(skillTarget))
            {
                successful =
                    skillExecutor.TryUseSkill(
                        activeSkill,
                        skillTarget
                    );
            }

            if (successful && !activeSkill.useModularRuntime)
            {
                AudioManager.Instance?.PlaySoundAtPosition(
                    SoundType.SkillActivation,
                    transform.position
                );

                if (activeSkill.skillVFX != null)
                {
                    GameObject effect = Instantiate(
                        activeSkill.skillVFX,
                        transform.position,
                        Quaternion.identity
                    );

                    Destroy(
                        effect,
                        Mathf.Max(
                            0.1f,
                            activeSkill.effectDuration
                        )
                    );
                }
            }
        }

        if (skillCastTimer <= 0f)
        {
            FinishSkillCast();
        }
    }
    private void FinishSkillCast()
    {
        meleeRuntime.Reset();
        isCastingSkill = false;

        activeSkill = null;
        skillTarget = null;

        skillCastTimer = 0f;
        skillImpactApplied = false;

        nextSkillTime = Time.time + Random.Range(
            minSkillInterval,
            maxSkillInterval
        );

        movement = Vector2.zero;
        actualMovementDirection = Vector2.zero;

        currentSpeed = 0f;

        UpdateAnimation();
    }
    private static void SpawnWildProjectileHitEffect(
    MonsterSkillData skill,
    Vector2 hitPosition)
    {
        if (skill == null || skill.hitVFX == null)
            return;

        GameObject effect = Instantiate(
            skill.hitVFX,
            hitPosition,
            Quaternion.identity
        );

        Destroy(
            effect,
            Mathf.Max(0.1f, skill.hitEffectDuration)
        );
    }
    private Vector2 RotateDirection(
    Vector2 direction,
    float angle)
    {
        float radians = angle * Mathf.Deg2Rad;

        float sin = Mathf.Sin(radians);
        float cos = Mathf.Cos(radians);

        return new Vector2(
            direction.x * cos - direction.y * sin,
            direction.x * sin + direction.y * cos
        ).normalized;
    }
    private void OnDisable()
    {
        meleeRuntime.Reset();
        ResetNavigationState();
        if (attackMotion != null)
            attackMotion.Cancel();

        isAttacking = false;

        isCastingSkill = false;

        activeSkill = null;
        skillTarget = null;

        skillCastTimer = 0f;
        skillImpactApplied = false;
    }
    private void ApplyAttackDamage()
    {
        if (attackWasAuraTarget)
        {
            if (!IsAuraTargetValid() ||
                attackCompanionTarget != auraTarget.Health)
            {
                return;
            }
        }
        if (lockedAttackTarget == null ||
            !lockedAttackTarget.gameObject.activeInHierarchy)
            return;

        float distance = Vector2.Distance(
            rb.position,
            lockedAttackTarget.position
        );
        if (distance > monsterData.attackRange + 0.15f)
            return;
        if (!attackMotion.HasClearHit(lockedAttackTarget))
            return;

        // Attack summoned monster.
        if (attackCompanionTarget != null)
        {
            if (!attackCompanionTarget.IsDead)
            {
                        float damage =
               CombatDamageSystem.CalculateDamageAgainstCompanion(
                  monsterData.damage *
CombatStatus.Factor(this, SkillStatusKind.Attack),

CombatStatus.Crit(this, monsterData.criticalChance),
                   monsterData.criticalDamage,
                   monsterData.element,
                   attackCompanionTarget,
                   out bool isCritical
               );

                attackCompanionTarget.TakeDamage(
     damage,
     GetComponent<MonsterHealth>(),
     isCritical
 );
                if (isCritical)
                {
                    Debug.Log(
                        monsterData.monsterName +
                        " CRITICAL HIT!"
                    );
                }
            }

            return;
        }

        // Attack player.
        if (lockedAttackTarget != player ||
            playerStats == null ||
            playerStats.IsDead)
            return;

        float playerDamage =
            CombatDamageSystem.CalculateDamage(
                monsterData.damage,
                monsterData.criticalChance,
                monsterData.criticalDamage,
                monsterData.element,
                MonsterElement.Neutral,
                out bool playerCritical
            );

        playerStats.TakeDamage(
    playerDamage,
    playerCritical
);

        if (playerCritical)
        {
            Debug.Log(
                monsterData.monsterName +
                " CRITICAL HIT!"
            );
        }

        CompanionDefense defense =
            playerStats.GetComponent<CompanionDefense>();

        if (defense != null)
        {
            defense.NotifyAttacker(
                GetComponent<MonsterHealth>()
            );
        }
    }
    private string evolutionEnemyUniqueID;

    public string EvolutionEnemyUniqueID
    {
        get
        {
            if (string.IsNullOrEmpty(evolutionEnemyUniqueID))
            {
                evolutionEnemyUniqueID =
                    System.Guid.NewGuid().ToString("N");
            }

            return evolutionEnemyUniqueID;
        }
    }
    public bool IsAttackingEvolution(
    OwnedMonster monster)
    {
        if (monster == null ||
            !IsAuraTargetValid())
        {
            return false;
        }

        return auraTarget.Monster == monster;
    }
    public EvolutionEnemySaveData CaptureEvolutionEnemySaveData(
    OwnedMonster evolvingMonster)
    {

        if (evolvingMonster == null ||
            monsterData == null ||
            !isActiveAndEnabled)
        {
            return null;
        }

        MonsterHealth health = GetComponent<MonsterHealth>();

        if (health == null ||
            health.IsDead ||
            health.CurrentHealth <= 0f)
        {
            return null;
        }

        if (!IsAttackingEvolution(evolvingMonster))
            return null;

        return new EvolutionEnemySaveData
        {
            enemyUniqueID = EvolutionEnemyUniqueID,
            spawnerID = evolutionSpawnerID,
            monsterID = monsterData.monsterID,
            monsterLevel = monsterData.monsterLevel,

            position = transform.position,
            spawnPosition = startPosition,
            currentHealth = health.CurrentHealth,

            remainingAttackCooldown =
                Mathf.Max(0f, attackCooldownTimer),

            attractedByAura = true,

            targetMonsterUniqueID =
                evolvingMonster.uniqueID
        };
    }

    public EvolutionEnemySaveData CaptureNearbyEnemySaveData()
    {
        if (monsterData == null ||
            !isActiveAndEnabled)
        {
            return null;
        }

        MonsterHealth health =
            GetComponent<MonsterHealth>();

        if (health == null ||
            health.IsDead ||
            health.CurrentHealth <= 0f)
        {
            return null;
        }

        bool hasAuraTarget = IsAuraTargetValid();

        return new EvolutionEnemySaveData
        {
            enemyUniqueID = EvolutionEnemyUniqueID,
            spawnerID = evolutionSpawnerID,
            monsterID = monsterData.monsterID,

            position = transform.position,

            spawnPosition = startPosition,

            currentHealth = health.CurrentHealth,

            remainingAttackCooldown =
                Mathf.Max(0f, attackCooldownTimer),

            attractedByAura = hasAuraTarget,

            targetMonsterUniqueID = hasAuraTarget
                ? auraTarget.Monster.uniqueID
                : string.Empty
        };
    }

    public void SetCompanionTarget(
     CompanionHealth companion)
    {
        if (companion == null || companion.IsDead)
            return;

        companionTarget = companion;
    }

    private bool IsCompanionTargetValid()
    {
        if (companionTarget == null ||
            companionTarget.IsDead ||
            !companionTarget.gameObject.activeInHierarchy)
            return false;

        return Vector2.Distance(
            startPosition,
            companionTarget.transform.position
        ) <= combatLeashDistance;
    }

    private Transform GetCombatTarget()
    {
        // Evolution target has highest priority.
        if (IsAuraTargetValid())
            return auraTarget.Health.transform;

        // Normal companion targeting.
        if (IsCompanionTargetValid())
            return companionTarget.transform;

        companionTarget = null;

        // Normal player targeting.
        if (player != null &&
            playerStats != null &&
            !playerStats.IsDead)
        {
            return player;
        }

        return null;
    }
    
    private void StartAttack()
    {
        lockedAttackTarget = currentTarget;

        attackWasAuraTarget = IsAuraTargetValid();

        if (attackWasAuraTarget)
        {
            attackCompanionTarget = auraTarget.Health;
        }
        else
        {
            attackCompanionTarget =
                IsCompanionTargetValid()
                ? companionTarget
                : null;
        }

        isAttacking = true;
        attackDamageApplied = false;
        // Play monster attack sound.
        AudioManager.Instance?.PlaySoundAtPosition(
            SoundType.MonsterAttack,
            transform.position
        );
        float speedMultiplier =
    AttackSpeedSystem.GetMultiplier(
        monsterData.speed
    );
        speedMultiplier *= CombatStatus.Factor(
    this,
    SkillStatusKind.AttackSpeed
);
        currentAttackDuration =
            AttackDuration / speedMultiplier;

        attackTimer = currentAttackDuration;

        attackCooldownTimer =
            monsterData.attackCooldown / speedMultiplier;

        if (animator != null)
        {
            animator.SetFloat(
                "AttackSpeedMultiplier",
                speedMultiplier
            );
        }

        movement = Vector2.zero;
        currentSpeed = 0f;

        rb.linearVelocity = Vector2.zero;

        UpdateAnimation();
    }

    private bool IsAuraTargetValid()
    {
        return auraTarget != null &&
               evolutionManager != null &&
               auraTarget.Companion != null &&
               auraTarget.Companion.IsEvolving &&
               auraTarget.Companion.isActiveAndEnabled &&
               auraTarget.Health != null &&
               !auraTarget.Health.IsDead &&
               evolutionManager.GetSession(
                   auraTarget.Monster
               ) == auraTarget;
    }
    private void UpdateAuraTarget()
    {
        if (IsAuraTargetValid())
        {
            attractedByAura = true;
            return;
        }

        auraTarget = null;
        attractedByAura = false;

        auraCheckTimer -= Time.deltaTime;

        if (auraCheckTimer > 0f)
            return;

        auraCheckTimer = Mathf.Max(
            0.1f,
            auraCheckInterval
        );

        if (evolutionManager == null)
        {
            evolutionManager =
                FindFirstObjectByType<EvolutionManager>();
        }

        if (evolutionManager == null)
            return;

        auraTarget = evolutionManager.FindNearbyAura(
            transform.position
        );

        if (IsAuraTargetValid())
        {
            attractedByAura = true;

            Debug.Log(
                gameObject.name +
                " attracted by evolution aura!"
            );
        }
    }
    private void FaceDirection(Vector2 direction)
    {
        if (direction.sqrMagnitude < 0.001f)
            return;

        // Preserve the original angle for eight-way sprites and skill aim.
        if (cinderkitFacing != null)
        {
            lastDirection = direction.normalized;
            cinderkitFacing.SetFacing(lastDirection);
            return;
        }

        // Convert direction into one of four cardinal directions.
        if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
        {
            lastDirection = direction.x > 0
                ? Vector2.right
                : Vector2.left;
        }
        else
        {
            lastDirection = direction.y > 0
                ? Vector2.up
                : Vector2.down;
        }
    }

    private void UpdateAnimation()
    {
        if (animator == null)
            return;

        // Attack animation has priority.
        if (isAttacking)
        {
            animator.SetBool("IsAttacking", true);
            animator.SetBool("IsMoving", false);
            animator.SetBool("IsRunning", false);

            animator.SetFloat("MoveX", lastDirection.x);
            animator.SetFloat("MoveY", lastDirection.y);

            return;
        }

        bool isMoving =
            movement.sqrMagnitude > 0.001f &&
            actualMovementDirection.sqrMagnitude > 0.001f;

        // Face the actual navigation direction.
        if (isMoving)
        {
            FaceDirection(actualMovementDirection);
        }

        animator.SetFloat("MoveX", lastDirection.x);
        animator.SetFloat("MoveY", lastDirection.y);

        animator.SetBool("IsAttacking", false);
        animator.SetBool("IsMoving", isMoving);
        animator.SetBool("IsRunning", isChasing && isMoving);
    }
    private bool TryAutoCastSmartSkill(bool canEngage)
    {
        if (!enableAutoSkills ||
            isAttacking ||
            isCastingSkill ||
            skillExecutor == null ||
            !skillExecutor.IsAlive ||
            monsterData == null ||
            monsterData.learnableSkills == null ||
            CombatStatus.BlockSkill(this) ||
            Time.time < nextSkillTime ||
            Time.time < nextSmartSkillCheck)
            return false;

        nextSmartSkillCheck =
            Time.time +
            smartSkillCheckInterval +
            Random.Range(0f, 0.08f);

        smartSkillAI.Begin(
            skillExecutor,
            canEngage ? currentTarget : null,
            canEngage,
            canEngage,
            monsterData.attackRange
        );

        foreach (MonsterSkillUnlock unlock
            in monsterData.learnableSkills)
        {
            if (unlock == null ||
                unlock.skillData == null ||
                monsterData.monsterLevel <
                    unlock.requiredMonsterLevel)
                continue;

            smartSkillAI.Consider(unlock.skillData);
        }

        while (smartSkillAI.TryTakeNext(
            out MonsterSkillData skill,
            out Transform target))
        {
            if (skill.useModularRuntime)
            {
                if (!skillExecutor.TryBeginModularProjectile(
                    skill,
                    target,
                    true,
                    out target))
                    continue;
            }
            else if (skill.skillEffect ==
                     MonsterSkillEffect.Heal)
            {
                if (!skillExecutor.TryBeginWildHealing(skill))
                    continue;
            }

            if (target == null)
                continue;

            StartSkillCast(skill, target);

            smartSkillAI.Remember(skill);

            return true;
        }

        return false;
    }
    public bool RestoreEvolutionEnemy(
    EvolutionEnemySaveData savedData,
    EvolutionManager manager,
    EvolutionSession targetSession)
    {
        if (savedData == null ||
            manager == null ||
            monsterData == null ||
            rb == null)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(
            savedData.enemyUniqueID))
        {
            return false;
        }

        if (savedData.monsterID != monsterData.monsterID)
            return false;

        if (!IsValidSavedEnemyValue(savedData.position.x) ||
            !IsValidSavedEnemyValue(savedData.position.y) ||
            !IsValidSavedEnemyValue(savedData.position.z) ||
            !IsValidSavedEnemyValue(savedData.spawnPosition.x) ||
            !IsValidSavedEnemyValue(savedData.spawnPosition.y) ||
            !IsValidSavedEnemyValue(
                savedData.remainingAttackCooldown))
        {
            return false;
        }

        // Validate saved evolution target.
        if (savedData.attractedByAura)
        {
            if (targetSession == null ||
                targetSession.Monster == null ||
                targetSession.Companion == null ||
                targetSession.Health == null ||
                targetSession.Health.IsDead ||
                !targetSession.Companion.IsEvolving)
            {
                return false;
            }

            if (targetSession.Monster.uniqueID !=
                savedData.targetMonsterUniqueID)
            {
                return false;
            }

            if (manager.GetSession(targetSession.Monster)
                != targetSession)
            {
                return false;
            }
        }

        MonsterHealth health =
            GetComponent<MonsterHealth>();
        SetSpawnLevel(savedData.monsterLevel);
        if (health == null ||
            !health.RestoreHealthFromSave(
                savedData.currentHealth))
        {
            return false;
        }

        // Restore persistent identity.
        ResetNavigationState();
        evolutionEnemyUniqueID =
            savedData.enemyUniqueID;

        SetEvolutionSpawnerID(
            savedData.spawnerID
        );

        // Clear previous attack state.
        if (attackMotion != null)
            attackMotion.Cancel();

        isAttacking = false;
        isChasing = false;

        attackTimer = 0f;
        attackDamageApplied = false;
        attackWasAuraTarget = false;

        companionTarget = null;
        attackCompanionTarget = null;
        currentTarget = null;
        lockedAttackTarget = null;

        movement = Vector2.zero;
        currentSpeed = 0f;

        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;

        // Restore world position.
        transform.position = savedData.position;

        rb.position = savedData.position;

        // Restore original patrol origin.
        startPosition = savedData.spawnPosition;

        patrolDestination = startPosition;

        isWaitingAtPatrolPoint = false;
        patrolWaitTimer = 0f;

        // Restore remaining cooldown.
        attackCooldownTimer = Mathf.Max(
            0f,
            savedData.remainingAttackCooldown
        );

        // Restore aura targeting.
        evolutionManager = manager;

        attractedByAura =
            savedData.attractedByAura;

        auraTarget = attractedByAura
            ? targetSession
            : null;

        auraCheckTimer = 0f;

        Physics2D.SyncTransforms();

        UpdateAnimation();

        Debug.Log(
            "[Enemy Restore] " +
            monsterData.monsterName +
            "\nEnemy ID: " + evolutionEnemyUniqueID +
            "\nHP: " + health.CurrentHealth +
            "\nPosition: " + transform.position +
            "\nAttracted: " + attractedByAura +
            "\nAttack cooldown: " + attackCooldownTimer
        );

        return true;
    }
    private void OnDrawGizmosSelected()
    {
        if (monsterData == null)
            return;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(
            transform.position,
            monsterData.detectionRange
        );

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(
            transform.position,
            monsterData.attackRange
        );

        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(
            Application.isPlaying ? (Vector3)startPosition : transform.position,
            monsterData.patrolRadius
        );
    }
}