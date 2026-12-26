
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class CompanionController : MonoBehaviour
{
    private Transform modularProjectileTarget;
    private float nextModularProjectileCheck;
    public enum CompanionState
    {
        Idle,
        Wander,
        Follow,
        Chase,
        Attack
    }
    private CompanionCombatBrain combatBrain;

    private CompanionCombatMode appliedCombatMode;
    [Header("Modular Movement Skills")]
    [SerializeField] private Transform leapVisual;

    private readonly ModularMeleeRuntime meleeRuntime =
        new ModularMeleeRuntime();
    public Transform OwnerPlayer => player;

    public CompanionCombatMode CombatMode =>
        combatBrain != null
            ? combatBrain.Mode
            : CompanionCombatMode.Normal;

    private float attackTimer;
    private bool attackDamageApplied;
    private const float AttackDuration = 0.8f;
    private float currentAttackDuration = 0.8f;
    [Header("Automatic Skills")]
    [SerializeField] private bool enableAutoSkills = false;

    [SerializeField] private float manualSkillDelay = 5f;

    [SerializeField] private float autoSkillInterval = 3f;

    private float nextAutoSkillTime;
    [Header("Intelligent Skill AI")]

    [SerializeField, Min(0.1f)]
    private float smartSkillCheckInterval = 0.35f;

    private float nextSmartSkillCheck;

    private readonly MonsterSkillAI smartSkillAI =
        new MonsterSkillAI();
    public bool AutoSkillsEnabled => enableAutoSkills;
    [Header("Following")]
    [SerializeField] private float followStartDistance = 3.5f;
    [SerializeField] private float followStopDistance = 1.8f;
    [SerializeField] private float runDistance = 5f;
    [SerializeField] private float teleportDistance = 15f;
    [SerializeField] private float followRunSpeed = 6f;

    [Header("Natural Movement")]
    [SerializeField] private float wanderRadius = 2.5f;
    [SerializeField] private float minimumIdleTime = 2f;
    [SerializeField] private float maximumIdleTime = 5f;
    [SerializeField] private float wanderStopDistance = 0.2f;

    [Header("Companion Separation")]
    [SerializeField] private LayerMask companionLayer;
    [SerializeField] private float separationRadius = 0.7f;
    [SerializeField] private float separationStrength = 0.8f;

    [Header("Obstacle Avoidance")]
    [SerializeField] private LayerMask obstacleLayer;
    [SerializeField] private LayerMask characterLayers;

    [SerializeField] private float bodyRadius = 0.3f;
    [SerializeField] private float obstaclePadding = 0.05f;
    [SerializeField] private float playerPersonalSpace = 1f;
    [SerializeField] private float avoidanceLookAhead = 0.6f;

    private int avoidanceSide = 1;

    [Header("Combat")]
    [SerializeField] private float combatLeashDistance = 8f;

    [Header("Animation")]
    [SerializeField] private Animator animator;

    [Header("Debug")]
    [SerializeField] private CompanionState currentState;


    [Header("Manual Skill Casting")]
    [SerializeField] private MonsterSkillData queuedSkill;

    [SerializeField] private MonsterSkillData castingSkill;
    private bool queuedSkillIsManual;
    [Header("Manual Lunge Debug")]
    [SerializeField] private float plannedLungeDistance;
    [SerializeField] private float actualLungeDistance;

    private Vector2 skillLungeOrigin;
    private Vector2 skillLungeDestination;
    private Vector2 skillLungeImpactPosition;
    private MonsterHealth manualSkillTarget;

    private float skillCastTimer;
    private float skillCastDuration;

    private bool skillImpactApplied;
    private bool isCastingSkill;

    private MonsterSkillExecutor manualSkillExecutor;

    public bool IsCastingSkill => isCastingSkill;
    [Header("Evolution Defence")]
    [SerializeField] private float evolutionDefenceRadius = 10f;

    [SerializeField] private float evolutionDefenceCheckInterval = 0.25f;

    [SerializeField] private bool defendingEvolution;

    private EvolutionManager evolutionManager;
    private EvolutionSession defenceSession;
    private float evolutionDefenceCheckTimer;

    public bool IsDefendingEvolution => defendingEvolution;
    [Header("Evolution")]
    [SerializeField] private bool isEvolving;

    private Vector2 evolutionPosition;



    public bool IsEvolving => isEvolving;
    private Rigidbody2D rb;
    private Transform player;
    private PlayerStats playerStats;
    private CompanionDefense companionDefense;

    private MonsterHealth targetEnemy;
    private MonsterHealth attackTarget;
    private MonsterAttackMotion attackMotion;

    private Vector2 movement;
    private Vector2 wanderDestination;
    private Vector2 lastDirection = Vector2.down;

    private float currentSpeed;
    private float idleTimer;
    private float attackCooldownTimer;


    private bool isRunning;

    private int partyIndex;

    public OwnedMonster Monster { get; private set; }

    private MonsterData Data => Monster.monsterData;

    private CinderkitFacing cinderkitFacing;
    private void Awake()
    {
        cinderkitFacing = GetComponent<CinderkitFacing>();
        rb = GetComponent<Rigidbody2D>();

        attackMotion = GetComponent<MonsterAttackMotion>();

        if (attackMotion == null)
            attackMotion = gameObject.AddComponent<MonsterAttackMotion>();

        if (animator == null)
            animator = GetComponent<Animator>();

            manualSkillExecutor =
        GetComponent<MonsterSkillExecutor>();
    }

    public void Initialize(
    OwnedMonster monster,
    Transform playerTransform,
    int index)
    {
        Monster = monster;
        player = playerTransform;
        partyIndex = index;

        playerStats = player.GetComponent<PlayerStats>();

        companionDefense =
            player.GetComponent<CompanionDefense>();

        combatBrain = GetComponent<CompanionCombatBrain>();

        if (combatBrain == null)
        {
            combatBrain =
                gameObject.AddComponent<CompanionCombatBrain>();
        }

        combatBrain.Initialize(
            this,
            player,
            combatLeashDistance
        );
        combatBrain.SetMode(Monster.combatMode);
        appliedCombatMode = combatBrain.Mode;

        BindCombatEvents();

        EnterIdle();
    }
    public void SetPartyIndex(int index)
    {
        partyIndex = index;
    }
    public void SetAutoSkills(bool enabled)
    {
        enableAutoSkills = enabled;

        nextAutoSkillTime =
            Time.time + manualSkillDelay;
    }
    private bool TryAutoCastSmartSkill()
    {
        if (!enableAutoSkills ||
            isEvolving ||
            isCastingSkill ||
            queuedSkill != null ||
            currentState == CompanionState.Attack ||
            Monster == null ||
            Monster.isDead ||
            Monster.currentHealth <= 0f ||
            Monster.skillLoadout == null ||
            manualSkillExecutor == null ||
            player == null ||
            (playerStats != null && playerStats.IsDead) ||
            CombatStatus.BlockSkill(this) ||
            Time.time < nextAutoSkillTime ||
            Time.time < nextSmartSkillCheck)
            return false;

        nextSmartSkillCheck =
            Time.time +
            smartSkillCheckInterval +
            Random.Range(0f, 0.08f);

        bool protectingEvolution =
            defendingEvolution &&
            IsDefenceSessionValid();

        bool validEnemy =
            IsValidTarget(targetEnemy);

        bool withinLeash =
            protectingEvolution ||
            Vector2.Distance(
                transform.position,
                player.position
            ) <= combatLeashDistance;

        bool canAttack =
            validEnemy &&
            withinLeash &&
            CombatMode != CompanionCombatMode.Stationary;

        Transform preferred =
            validEnemy
                ? targetEnemy.transform
                : null;

        Transform protectedAlly =
            protectingEvolution
                ? defenceSession.Companion.transform
                : null;

        smartSkillAI.Begin(
            manualSkillExecutor,
            preferred,
            canAttack,
            validEnemy || protectingEvolution,
            Data.attackRange,
            protectedAlly
        );

        for (int i = 0;
            i < MonsterSkillLoadout.MaxActiveSkills;
            i++)
        {
            OwnedMonsterSkill owned =
                Monster.skillLoadout.GetEquippedSkill(i);

            if (owned == null ||
                owned.skillData == null)
                continue;

            smartSkillAI.Consider(owned.skillData);
        }

        while (smartSkillAI.TryTakeNext(
            out MonsterSkillData skill,
            out Transform target))
        {
            queuedSkill = skill;
            queuedSkillIsManual = false;

            if (TryStartQueuedSkill(target))
            {
                smartSkillAI.Remember(skill);

                nextAutoSkillTime =
                    Time.time + autoSkillInterval;

                return true;
            }
        }

        return false;
    }
    private bool TryAutoCastModularProjectile()
    {
        if (!enableAutoSkills ||
            isEvolving ||
            isCastingSkill ||
            queuedSkill != null ||
            currentState == CompanionState.Attack ||
            Monster == null ||
            Monster.isDead ||
            Monster.currentHealth <= 0f ||
            Monster.skillLoadout == null ||
            manualSkillExecutor == null ||
            (playerStats != null && playerStats.IsDead) ||
            Time.time < nextAutoSkillTime ||
            Time.time < nextModularProjectileCheck)
            return false;

        nextModularProjectileCheck = Time.time + 0.35f;

        for (int i = 0;
             i < MonsterSkillLoadout.MaxActiveSkills;
             i++)
        {
            OwnedMonsterSkill owned =
                Monster.skillLoadout.GetEquippedSkill(i);

            MonsterSkillData skill = owned?.skillData;

            if (skill == null || !skill.useModularRuntime)
                continue;

            bool support =
                ModularProjectileRuntime.IsSupport(skill);

            if (!support &&
           (CombatMode == CompanionCombatMode.Stationary ||
            !IsValidTarget(targetEnemy) ||
            Vector2.Distance(transform.position, player.position)
                > combatLeashDistance))
                continue;
            continue;

            Transform preferred =
                IsValidTarget(targetEnemy)
                    ? targetEnemy.transform
                    : null;

            if (!manualSkillExecutor.CanPrepareModularProjectile(
                skill, preferred, true, out _))
                continue;

            queuedSkill = skill;
            queuedSkillIsManual = false;

            if (TryStartQueuedSkill())
            {
                nextAutoSkillTime =
                    Time.time + autoSkillInterval;

                return true;
            }
        }

        return false;
    }
    private bool TryAutoCastSkill()
    {
        if (!enableAutoSkills ||
    CombatMode == CompanionCombatMode.Stationary ||
            isEvolving ||
            isCastingSkill ||
            queuedSkill != null ||
            currentState == CompanionState.Attack ||
            Monster == null ||
            Monster.isDead ||
            Monster.currentHealth <= 0f ||
            Monster.skillLoadout == null ||
            manualSkillExecutor == null)
            return false;

        if (playerStats != null && playerStats.IsDead)
            return false;

        if (Time.time < nextAutoSkillTime)
            return false;

        if (!IsValidTarget(targetEnemy))
            return false;

        // Avoid checking every frame.
        nextAutoSkillTime = Time.time + 0.25f;

        int startIndex = Random.Range(
            0, MonsterSkillLoadout.MaxActiveSkills
        );

        for (int i = 0;
             i < MonsterSkillLoadout.MaxActiveSkills;
             i++)
        {
            int index = (startIndex + i) %
                MonsterSkillLoadout.MaxActiveSkills;

            OwnedMonsterSkill ownedSkill =
                Monster.skillLoadout.GetEquippedSkill(index);

            if (ownedSkill == null ||
                ownedSkill.skillData == null)
                continue;

            MonsterSkillData skill = ownedSkill.skillData;
            if (skill.useModularRuntime)
                continue;
            if (!manualSkillExecutor.CanCastManualSkill(skill))
                continue;

            // Automatically use offensive skills.
            if (skill.skillEffect != MonsterSkillEffect.Damage)
                continue;
            MonsterHealth enemy = targetEnemy;

            if (!IsValidTarget(enemy))
                continue;

            if (Vector2.Distance(
                    transform.position,
                    enemy.transform.position) > skill.attackRange)
                continue;

            if (!attackMotion.HasClearHit(enemy.transform))
                continue;

            if (skill.RuntimeAttackStyle ==
                MonsterSkillAttackStyle.Area)
            {
                float distance = Vector2.Distance(
                    transform.position,
                    enemy.transform.position
                );

                if (distance > skill.areaRadius)
                    continue;
            }

            queuedSkill = skill;
            queuedSkillIsManual = false;

            if (TryStartQueuedSkill())
            {
                nextAutoSkillTime =
                    Time.time + autoSkillInterval;

                return true;
            }
        }

        return false;
    }
    private void OnEnable()
    {
        BindCombatEvents();
    }

    private void OnDisable()
    {
        if (attackMotion != null)
            attackMotion.Cancel();

        UnbindCombatEvents();

        combatBrain?.ClearTargets();

        CancelManualSkills();

        if (rb != null)
            rb.linearVelocity = Vector2.zero;
    }
    private void Update()
    {

        if (player == null ||
            Monster == null ||
            Monster.monsterData == null)
            return;
        if (CombatStatus.Stunned(this))
        {
            movement = Vector2.zero;
            currentSpeed = 0f;
            return;
        }
        ApplyCombatModeChange();
        // Priority 1: Monster itself is evolving.
        if (isEvolving)
        {
            UpdateEvolution();
            return;
        }

        movement = Vector2.zero;
        currentSpeed = 0f;
        isRunning = false;

        attackCooldownTimer = Mathf.Max(
            0f,
            attackCooldownTimer - Time.deltaTime
        );

        bool playerDead =
            playerStats != null && playerStats.IsDead;

        // Priority 2: Check evolution defence every frame.
        UpdateEvolutionDefence();

        if (defendingEvolution)
        {
            if (playerDead)
            {
                if (isCastingSkill || queuedSkill != null)
                {
                    CancelManualSkills();
                    attackMotion.Cancel();
                    EnterIdle();
                }
            }
            else
            {
                if (isCastingSkill)
                {
                    UpdateManualSkillCast();
                    return;
                }

                if (currentState != CompanionState.Attack &&
                    TryStartQueuedSkill())
                {
                    return;
                }
            }

            UpdateEvolutionDefenceCombat();
            return;
        }

        // Priority 3: Normal player death handling.
        if (playerDead)
        {
            attackMotion.Cancel();
            CancelManualSkills();

            targetEnemy = null;
            attackTarget = null;

            currentState = CompanionState.Idle;

            UpdateAnimation();
            return;
        }

        float playerDistance = Vector2.Distance(
            rb.position,
            player.position
        );

        // Catch up with the player.
        if (playerDistance > teleportDistance)
        {
            TeleportNearPlayer();
            UpdateAnimation();
            return;
        }

        // Finish active manual skill.
        if (isCastingSkill)
        {
            UpdateManualSkillCast();
            return;
        }

        // Finish normal attack.
        if (currentState == CompanionState.Attack)
        {
            UpdateAttack();
            UpdateAnimation();
            return;
        }
        targetEnemy = combatBrain != null
    ? combatBrain.ResolveTarget()
    : null;
        // Execute queued player command.
        if (TryStartQueuedSkill())
        {
            return;
        }
        if (TryAutoCastSmartSkill())
            return;
        // Normal combat.
        if (IsValidTarget(targetEnemy) &&
            playerDistance <= combatLeashDistance)
        {
         

            ChaseEnemy();
            UpdateAnimation();
            return;
        }
        combatBrain?.ClearTargets();
        targetEnemy = null;

        // Normal following.
        if (playerDistance > followStartDistance ||
            currentState == CompanionState.Follow)
        {
            FollowPlayer(playerDistance);
        }
        else
        {
            UpdateIdleBehaviour();
        }

        UpdateAnimation();
    }
    private void FixedUpdate()
    {
        if (isEvolving)
        {
            rb.linearVelocity = Vector2.zero;
            rb.MovePosition(evolutionPosition);
            return;
        }

        if (isCastingSkill)
        {
            if (castingSkill != null &&
                castingSkill.useModularRuntime &&
                castingSkill.deliveryProfile
                    is MovementSkillDeliveryData)
            {
                bool completed = meleeRuntime.Step(
                    castingSkill,
                    manualSkillExecutor,
                    rb,
                    modularProjectileTarget,
                    lastDirection,
                    leapVisual
                );

                if (completed)
                    FinishManualSkill();

                return;
            }

            if (castingSkill != null &&
                castingSkill.RuntimeAttackStyle ==
                MonsterSkillAttackStyle.Lunge)
            {
                UpdateManualLungePhysics();
            }

            return;
        }
        // Body slam movement has priority.
        if (attackMotion != null && attackMotion.Active)
        {
            attackMotion.PhysicsStep();
            return;
        }

        if (player == null)
            return;

        if (movement.sqrMagnitude < 0.001f)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }
        if (CombatStatus.Immobile(this))
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }
        Vector2 direction = movement;

        direction += GetSeparationDirection()
            * separationStrength;

        direction = direction.normalized;

        float moveDistance =
            currentSpeed *
            CombatStatus.Move(this) *
            Time.fixedDeltaTime;

        direction = GetSafeDirection(
            direction,
            moveDistance
        );

        if (direction.sqrMagnitude < 0.001f)
        {
            rb.linearVelocity = Vector2.zero;

            if (currentState == CompanionState.Wander)
                EnterIdle();

            if (animator != null)
            {
                animator.SetBool("IsMoving", false);
                animator.SetBool("IsRunning", false);
            }

            return;
        }

        rb.MovePosition(
            rb.position + direction * moveDistance
        );

        FaceDirection(direction);
        UpdateAnimation();
    }

    //Evolution
    public bool BeginEvolution(Vector2 position)
    {
        if (isEvolving ||
            Monster == null ||
            Monster.isDead ||
            Monster.currentHealth <= 0f)
            return false;

        if (!IsPositionFree(position))
            return false;
        combatBrain?.ClearTargets();
        isEvolving = true;
        evolutionPosition = position;

        CancelManualSkills();

        if (attackMotion != null)
            attackMotion.Cancel();

        targetEnemy = null;
        attackTarget = null;

        movement = Vector2.zero;
        currentSpeed = 0f;
        isRunning = false;

        attackTimer = 0f;
        attackDamageApplied = false;

        currentState = CompanionState.Idle;

        rb.linearVelocity = Vector2.zero;
        rb.position = evolutionPosition;

        Physics2D.SyncTransforms();

        UpdateAnimation();

        return true;
    }
    private void UpdateEvolution()
    {
        movement = Vector2.zero;
        currentSpeed = 0f;
        isRunning = false;

        currentState = CompanionState.Idle;

        rb.linearVelocity = Vector2.zero;

        UpdateAnimation();
    }
    public void EndEvolution()
    {
        isEvolving = false;

        targetEnemy = null;
        attackTarget = null;
        combatBrain?.ClearTargets();
        CancelManualSkills();

        if (attackMotion != null)
            attackMotion.Cancel();

        rb.linearVelocity = Vector2.zero;

        currentSpeed = 0f;
        isRunning = false;

        EnterIdle();

        UpdateAnimation();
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
            obstacleLayer | characterLayers
        );

        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null)
                continue;

            if (hit.collider.attachedRigidbody == rb)
                continue;

            if (hit.collider.transform.IsChildOf(transform))
                continue;

            // Ignore trigger-only environmental objects.
            bool isObstacle =
                (obstacleLayer.value &
                (1 << hit.collider.gameObject.layer)) != 0;

            if (isObstacle && hit.collider.isTrigger)
                continue;

            // Allow movement away from an existing overlap.
            if (hit.distance <= 0.001f)
            {
                Vector2 away = rb.position -
                    (Vector2)hit.collider.bounds.center;

                if (Vector2.Dot(direction, away) > 0f)
                    continue;
            }

            return false;
        }

        return true;
    }
    public bool RestoreEvolutionDefence(
    EvolutionDefenderSaveData savedData,
    EvolutionSession session,
    EvolutionManager manager)
    {
        if (savedData == null ||
            session == null ||
            manager == null ||
            Monster == null ||
            rb == null)
        {
            return false;
        }

        if (Monster.uniqueID != savedData.monsterUniqueID ||
            Monster.isDead ||
            Monster.currentHealth <= 0f ||
            isEvolving)
        {
            return false;
        }

        if (session.Monster == Monster ||
            session.Companion == null ||
            session.Health == null ||
            session.Health.IsDead ||
            !session.Companion.IsEvolving)
        {
            return false;
        }

        if (manager.GetSession(session.Monster) != session)
        {
            return false;
        }

        Vector2 savedPosition = savedData.position;

        if (float.IsNaN(savedPosition.x) ||
            float.IsNaN(savedPosition.y) ||
            float.IsInfinity(savedPosition.x) ||
            float.IsInfinity(savedPosition.y))
        {
            return false;
        }

        // Find a safe restoration position.
        Vector2 restorePosition = savedPosition;

        if (!IsPositionFree(restorePosition))
        {
            bool foundPosition = false;

            for (int ring = 1; ring <= 5; ring++)
            {
                float radius = ring * 0.5f;

                for (int i = 0; i < 8; i++)
                {
                    float angle = i * 45f * Mathf.Deg2Rad;

                    Vector2 offset = new Vector2(
                        Mathf.Cos(angle),
                        Mathf.Sin(angle)
                    ) * radius;

                    Vector2 candidate =
                        savedPosition + offset;

                    if (!IsPositionFree(candidate))
                        continue;

                    restorePosition = candidate;
                    foundPosition = true;
                    break;
                }

                if (foundPosition)
                    break;
            }

            if (!foundPosition)
            {
                Debug.LogWarning(
                    "Unable to restore defender position: " +
                    Monster.nickname
                );

                return false;
            }
        }

        // Clear previous combat behaviour.
        CancelManualSkills();

        if (attackMotion != null)
            attackMotion.Cancel();

        targetEnemy = null;
        attackTarget = null;

        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;

        currentSpeed = 0f;
        isRunning = false;

        EnterIdle();

        // Restore the simulated position.
        transform.position = new Vector3(
            restorePosition.x,
            restorePosition.y,
            savedData.position.z
        );

        rb.position = restorePosition;

        Physics2D.SyncTransforms();

        // Restore attack cooldown.
        attackCooldownTimer = Mathf.Max(
            0f,
            savedData.remainingAttackCooldown
        );

        // Restore defence assignment.
        evolutionManager = manager;
        defenceSession = session;
        defendingEvolution = true;
        evolutionDefenceCheckTimer = 0f;

        UpdateAnimation();

        Debug.Log(
            "[Defender Restore] " + Monster.nickname +
            "\nDefending: " + session.Monster.nickname +
            "\nPosition: " + restorePosition +
            "\nCurrent HP: " + Monster.currentHealth +
            "\nAttack cooldown: " + attackCooldownTimer
        );

        return true;
    }
    public EvolutionDefenderSaveData CaptureDefenderSaveData()
    {
        if (Monster == null ||
            Monster.isDead ||
            Monster.currentHealth <= 0f ||
            !IsDefenceSessionValid())
        {
            return null;
        }

        return new EvolutionDefenderSaveData
        {
            monsterUniqueID = Monster.uniqueID,

            position = transform.position,

            remainingAttackCooldown =
                Mathf.Max(0f, attackCooldownTimer)
        };
    }
    public bool IsDefendingMonster(OwnedMonster monster)
    {
        if (monster == null ||
            Monster == null ||
            Monster.isDead ||
            Monster.currentHealth <= 0f ||
            isEvolving ||
            !isActiveAndEnabled)
        {
            return false;
        }

        return IsDefenceSessionValid() &&
               defenceSession.Monster == monster;
    }
    private Vector2 GetSafeDirection(
        Vector2 desiredDirection,
        float moveDistance)
    {
        float checkDistance = Mathf.Max(
            moveDistance,
            avoidanceLookAhead
        );

        if (IsDirectionClear(
            desiredDirection,
            checkDistance))
        {
            return desiredDirection;
        }

        float[] angles = { 30f, 60f, 90f, 120f };

        foreach (float angle in angles)
        {
            Vector2 firstDirection = RotateDirection(
                desiredDirection,
                angle * avoidanceSide
            );

            if (IsDirectionClear(
                firstDirection,
                checkDistance))
            {
                return firstDirection;
            }

            Vector2 secondDirection = RotateDirection(
                desiredDirection,
                -angle * avoidanceSide
            );

            if (IsDirectionClear(
                secondDirection,
                checkDistance))
            {
                avoidanceSide *= -1;
                return secondDirection;
            }
        }

        return Vector2.zero;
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
    // -------------------------
    // NATURAL IDLE AND WANDER
    // -------------------------

    private void EnterIdle()
    {
        currentState = CompanionState.Idle;

        movement = Vector2.zero;

        idleTimer = Random.Range(
            minimumIdleTime,
            maximumIdleTime
        );
    }

    private void UpdateIdleBehaviour()
    {
        if (currentState == CompanionState.Wander)
        {
            Vector2 direction =
                wanderDestination - rb.position;

            if (direction.magnitude <= wanderStopDistance)
            {
                EnterIdle();
                return;
            }

            MoveTowards(
                wanderDestination,
                Data.walkSpeed,
                false
            );

            return;
        }

        if (currentState != CompanionState.Idle)
            EnterIdle();

        idleTimer -= Time.deltaTime;

        if (idleTimer <= 0f)
            ChooseWanderDestination();
    }

    private void ChooseWanderDestination()
    {
        for (int i = 0; i < 20; i++)
        {
            Vector2 direction =
                Random.insideUnitCircle.normalized;

            float distance = Random.Range(
                playerPersonalSpace,
                Mathf.Max(
                    playerPersonalSpace,
                    wanderRadius
                )
            );

            Vector2 candidate =
                (Vector2)player.position +
                direction * distance;

            if (!IsPositionFree(candidate))
                continue;

            wanderDestination = candidate;

            currentState = CompanionState.Wander;

            return;
        }

        EnterIdle();
    }
    public bool IsPositionFree(Vector2 position)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(
            position,
            bodyRadius + obstaclePadding,
            obstacleLayer | characterLayers
        );

        foreach (Collider2D hit in hits)
        {
            if (hit.attachedRigidbody == rb)
                continue;

            if (hit.transform.IsChildOf(transform))
                continue;

            bool isObstacle =
                (obstacleLayer.value &
                (1 << hit.gameObject.layer)) != 0;

            if (isObstacle && hit.isTrigger)
                continue;

            return false;
        }

        return true;
    }
    private float nextAutoHealCheck;

    private bool TryAutoCastHealingSkill()
    {
        if (!enableAutoSkills ||
            isEvolving ||
            isCastingSkill ||
            queuedSkill != null ||
            currentState == CompanionState.Attack ||
            Monster == null ||
            Monster.isDead ||
            Monster.currentHealth <= 0f ||
            Monster.skillLoadout == null ||
            manualSkillExecutor == null)
            return false;

        if (playerStats != null && playerStats.IsDead)
            return false;

        if (Time.time < nextAutoHealCheck ||
            Time.time < nextAutoSkillTime)
            return false;

        nextAutoHealCheck = Time.time + 0.35f;

        for (int i = 0;
             i < MonsterSkillLoadout.MaxActiveSkills;
             i++)
        {
            OwnedMonsterSkill ownedSkill =
                Monster.skillLoadout.GetEquippedSkill(i);

            if (ownedSkill == null ||
                ownedSkill.skillData == null)
                continue;

            MonsterSkillData skill = ownedSkill.skillData;

            if (skill.skillEffect != MonsterSkillEffect.Heal)
                continue;

            if (!manualSkillExecutor.CanStartHealing(skill, true))
                continue;

            queuedSkill = skill;
            queuedSkillIsManual = false;

            if (TryStartQueuedSkill())
            {
                nextAutoSkillTime = Time.time + autoSkillInterval;
                return true;
            }
        }

        return false;
    }
    public void SetCombatMode(CompanionCombatMode newMode)
    {
        if (combatBrain == null)
            return;

        combatBrain.SetMode(newMode);

        ApplyCombatModeChange();
    }

    private void ApplyCombatModeChange()
    {
        if (combatBrain == null ||
            appliedCombatMode == combatBrain.Mode)
            return;

        appliedCombatMode = combatBrain.Mode;
        if (Monster != null)
            Monster.combatMode = appliedCombatMode;
        combatBrain.SetMode(appliedCombatMode);

        targetEnemy = null;
        attackTarget = null;

        defenceSession = null;
        defendingEvolution = false;
        evolutionDefenceCheckTimer = 0f;

        if (queuedSkill != null && !queuedSkillIsManual)
        {
            queuedSkill = null;
            queuedSkillIsManual = false;
        }

        if (!isCastingSkill)
        {
            attackMotion?.Cancel();

            attackTimer = 0f;
            attackDamageApplied = false;

            currentSpeed = 0f;
            isRunning = false;

            EnterIdle();

            if (rb != null)
                rb.linearVelocity = Vector2.zero;

            UpdateAnimation();
        }

        Debug.Log(
            Monster.nickname +
            " combat mode: " +
            appliedCombatMode
        );
    }
    // -------------------------
    // FOLLOW PLAYER
    // -------------------------

    private void FollowPlayer(float distance)
    {
        if (distance <= followStopDistance)
        {
            EnterIdle();
            return;
        }

        currentState = CompanionState.Follow;

        bool shouldRun = distance > runDistance;

        float speed = shouldRun
            ? Mathf.Max(Data.runSpeed, followRunSpeed)
            : Data.walkSpeed;

        MoveTowards(
            player.position,
            speed,
            shouldRun
        );
    }

    private void TeleportNearPlayer()
    {
        attackMotion.Cancel();

        targetEnemy = null;
        attackTarget = null;

        TryPlaceNearPlayer();

        rb.linearVelocity = Vector2.zero;

        EnterIdle();
    }
    public bool TryPlaceNearPlayer()
    {
        if (isEvolving)
            return false;
        if (player == null)
            return false;

        for (int i = 0; i < 24; i++)
        {
            float angle =
                (partyIndex * 120f + i * 45f)
                * Mathf.Deg2Rad;

            float radius =
                followStopDistance + (i / 8) * 0.6f;

            Vector2 offset = new Vector2(
                Mathf.Cos(angle),
                Mathf.Sin(angle)
            ) * radius;

            Vector2 candidate =
                (Vector2)player.position + offset;

            if (!IsPositionFree(candidate))
                continue;

            rb.position = candidate;
            rb.linearVelocity = Vector2.zero;

            Physics2D.SyncTransforms();

            return true;
        }

        return false;
    }

    // -------------------------
    // DEFEND PLAYER
    // -------------------------
    public void Retaliate(MonsterHealth attacker)
    {
        if (attacker == null ||
            attacker.IsDead ||
            Monster == null ||
            Monster.isDead)
            return;

        companionDefense?.NotifyCompanionAttacked(
            this,
            attacker
        );

        if (isEvolving)
            return;

        combatBrain?.RecordSelfAttack(attacker);
    }

    private void DefendPlayer(MonsterHealth attacker)
    {
        if (isEvolving)
            return;

        if (playerStats != null && playerStats.IsDead)
            return;

        combatBrain?.RecordPlayerAttacked(attacker);
    }
    private void AssistPlayer(MonsterHealth enemy)
    {
        if (isEvolving)
            return;

        combatBrain?.RecordPlayerAttack(enemy);
    }

    private void ProtectCompanion(
        CompanionController victim,
        MonsterHealth attacker)
    {
        if (isEvolving)
            return;

        combatBrain?.RecordCompanionAttacked(
            victim,
            attacker
        );
    }

    private void BindCombatEvents()
    {
        UnbindCombatEvents();

        if (companionDefense == null)
            return;

        companionDefense.OnPlayerAttacked += DefendPlayer;
        companionDefense.OnPlayerAttack += AssistPlayer;
        companionDefense.OnCompanionAttacked += ProtectCompanion;
    }

    private void UnbindCombatEvents()
    {
        if (companionDefense == null)
            return;

        companionDefense.OnPlayerAttacked -= DefendPlayer;
        companionDefense.OnPlayerAttack -= AssistPlayer;
        companionDefense.OnCompanionAttacked -= ProtectCompanion;
    }
    private bool IsValidTarget(MonsterHealth enemy)
    {
        if (enemy == null ||
            enemy.IsDead ||
            !enemy.gameObject.activeInHierarchy)
        {
            return false;
        }

        if (IsDefenceSessionValid())
        {
            return Vector2.Distance(
                defenceSession.Companion.transform.position,
                enemy.transform.position
            ) <= evolutionDefenceRadius;
        }

        if (player == null)
            return false;

        return Vector2.Distance(
            player.position,
            enemy.transform.position
        ) <= combatLeashDistance;
    }

    private void ChaseEnemy()
    {
        currentState = CompanionState.Chase;

        Vector2 direction =
            (Vector2)targetEnemy.transform.position
            - rb.position;

        float distance = direction.magnitude;

        FaceDirection(direction);

        if (distance <= Data.attackRange)
        {
            if (attackCooldownTimer <= 0f)
                StartAttack();

            return;
        }

        MoveTowards(
            targetEnemy.transform.position,
            Data.runSpeed,
            true
        );
    }

    private void StartAttack()
    {
        currentState = CompanionState.Attack;

        attackTarget = targetEnemy;

        attackTimer = 0f;
        attackDamageApplied = false;

        float speedMultiplier =
    AttackSpeedSystem.GetMultiplier(
        Monster.speed
    );
        speedMultiplier *= CombatStatus.Factor(
    this,
    SkillStatusKind.AttackSpeed
);
        currentAttackDuration =
            AttackDuration / speedMultiplier;

        attackCooldownTimer =
            Data.attackCooldown / speedMultiplier;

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

    private void UpdateAttack()
    {
        attackTimer += Time.deltaTime;

        if (!attackDamageApplied &&
            attackTimer >= currentAttackDuration * 0.5f)
        {
            attackDamageApplied = true;

            ApplyAttackDamage();
        }

        if (attackTimer >= currentAttackDuration)
        {
            attackTarget = null;

            if (IsValidTarget(targetEnemy))
            {
                currentState = CompanionState.Chase;
            }
            else
            {
                targetEnemy = null;

                EnterIdle();
            }
        }
    }

    private void ApplyAttackDamage()
    {
        if (!IsValidTarget(attackTarget))
            return;

        float distance = Vector2.Distance(
            rb.position,
            attackTarget.transform.position
        );

        if (distance > Data.attackRange + 0.25f)
            return;

        CompanionHealth myHealth =
            GetComponent<CompanionHealth>();

        MonsterController enemyController =
            attackTarget.GetComponentInParent
                <MonsterController>();

        if (enemyController != null &&
            myHealth != null)
        {
            enemyController.SetCompanionTarget(myHealth);
        }

        MonsterElement targetElement =
            enemyController != null &&
            enemyController.Data != null

            ? enemyController.Data.element

            : MonsterElement.Neutral;

        float damage =
            CombatDamageSystem.CalculateDamage(
               Monster.attack * PlayerInventory.BondFactor(Monster.favorability) *
CombatStatus.Factor(this, SkillStatusKind.Attack),

CombatStatus.Crit(this, Monster.criticalChance),
                Monster.criticalDamage,
                Data.element,
                targetElement,
                out bool isCritical
            );

        attackTarget.TakeDamage(damage, isCritical);

        if (isCritical)
        {
            Debug.Log(
                Monster.nickname +
                " CRITICAL HIT!"
            );
        }
    }
    // -------------------------
    // MOVEMENT
    // -------------------------

    private void MoveTowards(
        Vector2 destination,
        float speed,
        bool running)
    {
        Vector2 direction = destination - rb.position;

        movement = direction.normalized;

        currentSpeed = Mathf.Min(
            speed,
            direction.magnitude /
            Mathf.Max(Time.fixedDeltaTime, 0.001f)
        );

        isRunning = running;

        FaceDirection(movement);
    }

    private Vector2 GetSeparationDirection()
    {
        Vector2 separation = Vector2.zero;

        Collider2D[] nearbyCompanions =
            Physics2D.OverlapCircleAll(
                rb.position,
                separationRadius,
                companionLayer
            );

        foreach (Collider2D other in nearbyCompanions)
        {
            CompanionController companion =
                other.GetComponentInParent<CompanionController>();

            if (companion == null || companion == this)
                continue;

            Vector2 difference =
                rb.position -
                (Vector2)companion.transform.position;

            float distance = difference.magnitude;

            if (distance > 0.001f &&
                distance < separationRadius)
            {
                separation += difference.normalized *
                    (1f - distance / separationRadius);
            }
        }

        return Vector2.ClampMagnitude(separation, 1f);
    }

    // -------------------------
    // ANIMATION
    // -------------------------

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

        if (Mathf.Abs(direction.x) >
            Mathf.Abs(direction.y))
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

        bool attacking =
            currentState == CompanionState.Attack;

        bool moving =
            !attacking &&
            movement.sqrMagnitude > 0.001f;

        animator.SetBool("IsAttacking", attacking);
        animator.SetBool("IsMoving", moving);
        animator.SetBool("IsRunning", moving && isRunning);

        animator.SetFloat("MoveX", lastDirection.x);
        animator.SetFloat("MoveY", lastDirection.y);
    }
    public float PlayDeathAnimation()
    {
        targetEnemy = null;
        attackTarget = null;

        movement = Vector2.zero;
        currentSpeed = 0f;
        isRunning = false;

        currentState = CompanionState.Idle;

        if (attackMotion != null)
            attackMotion.Cancel();

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.simulated = false;
        }

        foreach (Collider2D col in
                 GetComponentsInChildren<Collider2D>())
        {
            col.enabled = false;
        }

        // Stop movement and combat logic.
        enabled = false;

        if (animator == null)
            return 0f;

        animator.SetBool("IsAttacking", false);
        animator.SetBool("IsMoving", false);
        animator.SetBool("IsRunning", false);

        int deathState = Animator.StringToHash(
            "Base Layer.Death"
        );

        if (!animator.HasState(0, deathState))
            return 0f;

        animator.Play(deathState, 0, 0f);
        animator.Update(0f);

        AnimatorStateInfo state =
            animator.GetCurrentAnimatorStateInfo(0);
        CancelManualSkills();
        return state.length /
            Mathf.Max(
                0.01f,
                animator.speed *
                state.speed *
                state.speedMultiplier
            );
    }
    public MonsterSkillExecutor GetSkillExecutor()
    {
        return manualSkillExecutor;
    }
    public MonsterHealth FindSkillTarget(
    MonsterSkillData skill)
    {
        if (isEvolving)
            return null;
        if (skill == null ||
            Monster == null ||
            Monster.isDead ||
            Monster.currentHealth <= 0f)
            return null;

        // Priority 1: Current combat target.
        if (IsValidTarget(targetEnemy))
        {
            float distance = Vector2.Distance(
                transform.position,
                targetEnemy.transform.position
            );

            if (distance <= skill.attackRange)
                return targetEnemy;
        }

        // Priority 2: Nearest enemy in skill range.
        Collider2D[] hits = Physics2D.OverlapCircleAll(
            transform.position,
            skill.attackRange
        );

        MonsterHealth nearestEnemy = null;

        float nearestDistance = float.MaxValue;

        foreach (Collider2D hit in hits)
        {
            MonsterHealth enemy =
                hit.GetComponentInParent<MonsterHealth>();

            if (!IsValidTarget(enemy))
                continue;

            float distance = Vector2.Distance(
                transform.position,
                enemy.transform.position
            );

            if (distance > skill.attackRange)
                continue;

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearestEnemy = enemy;
            }
        }

        return nearestEnemy;
    }
    public bool TryUseManualSkill(MonsterSkillData skill)
    {
        if (isEvolving)
            return false;
  
        if (!isActiveAndEnabled ||
            Monster == null ||
            Monster.isDead ||
            Monster.currentHealth <= 0f ||
            skill == null)
            return false;

        if (playerStats != null && playerStats.IsDead)
            return false;

        if (manualSkillExecutor == null)
            return false;

        if (!manualSkillExecutor.CanCastManualSkill(skill))
            return false;

        // Prevent repeated requests for the same
        // currently casting skill.
        if (castingSkill == skill)
            return false;

        // Store the player's command.
        queuedSkill = skill;
        queuedSkillIsManual = true;

        nextAutoSkillTime = Time.time + manualSkillDelay;
        Debug.Log(
            Monster.nickname +
            " queued skill: " +
            skill.skillName
        );

        return true;
    }
    private bool TryStartQueuedSkill(
      Transform automaticPreferred = null)
    {
        if (queuedSkill == null)
            return false;

        MonsterSkillData skill = queuedSkill;
        bool isManual = queuedSkillIsManual;

        queuedSkill = null;
        queuedSkillIsManual = false;
        bool modular = skill.useModularRuntime;

        modularProjectileTarget = null;

        if (manualSkillExecutor == null)
            return false;

        if (modular)
        {
            if (!isManual &&
                !ModularProjectileRuntime.IsSupport(skill) &&
                (CombatMode == CompanionCombatMode.Stationary ||
                 !IsValidTarget(targetEnemy)))
                return false;

            Transform preferred =
      !isManual && automaticPreferred != null
          ? automaticPreferred
          : IsValidTarget(targetEnemy)
              ? targetEnemy.transform
              : null;

            if (!manualSkillExecutor.TryBeginModularProjectile(
                skill,
                preferred,
                !isManual,
                out modularProjectileTarget))
                return false;
        }
        else
        {
            if (!isManual &&
                skill.skillEffect != MonsterSkillEffect.Heal &&
                (CombatMode == CompanionCombatMode.Stationary ||
                 !IsValidTarget(targetEnemy)))
                return false;

            if (!manualSkillExecutor.BeginManualCast(skill))
                return false;
        }

        castingSkill = skill;

        manualSkillTarget =
            modular || skill.skillEffect == MonsterSkillEffect.Heal
                ? null
                : isManual
                    ? FindSkillTarget(skill)
                    : targetEnemy;

        if (modularProjectileTarget != null)
        {
            FaceDirection(
                (Vector2)modularProjectileTarget.position -
                (Vector2)transform.position
            );
        }

        if (manualSkillTarget != null)
        {
            FaceDirection(
                (Vector2)manualSkillTarget.transform.position -
                (Vector2)transform.position
            );
        }

        isCastingSkill = true;
        skillImpactApplied = false;

        skillCastTimer = 0f;
        skillCastDuration = Mathf.Max(
            0.1f,
            skill.RuntimeCastDuration
        );

        movement = Vector2.zero;
        currentSpeed = 0f;
        isRunning = false;

        rb.linearVelocity = Vector2.zero;

        attackMotion.Cancel();

        currentState = CompanionState.Attack;

        UpdateAnimation();

        PlayManualSkillAnimation(skill);
        if (!skill.useModularRuntime)
        {
            PrepareSkillLunge(skill);
        }
        // Report only successful manual skill casts.
        if (isManual && QuestManager.Instance != null)
        {
            QuestManager.Instance.ReportProgress(
                QuestObjectiveType.UseMonsterSkill,
                skill.skillID,
                1
            );
        }
        Debug.Log(
            Monster.nickname +
            " casting: " +
            skill.skillName
        );

        return true;
    }
    private void PrepareSkillLunge(MonsterSkillData skill)
    {
        skillLungeOrigin = rb.position;
        skillLungeDestination = rb.position;
        skillLungeImpactPosition = rb.position;

        plannedLungeDistance = 0f;
        actualLungeDistance = 0f;

        if (skill.RuntimeAttackStyle != MonsterSkillAttackStyle.Lunge)
            return;

        Vector2 direction = lastDirection;

        float distance = Mathf.Max(
            0f,
            skill.lungeDistance
        );

        if (manualSkillTarget != null)
        {
            Vector2 delta =
                (Vector2)manualSkillTarget.transform.position -
                skillLungeOrigin;

            if (delta.sqrMagnitude > 0.001f)
                direction = delta.normalized;

            distance = Mathf.Min(
                distance,
                Mathf.Max(
                    0f,
                    delta.magnitude - skill.lungeStopDistance
                )
            );
        }

        skillLungeDestination =
            skillLungeOrigin +
            direction.normalized * distance;

        plannedLungeDistance = distance;
        Debug.Log(
    "Skill: " + skill.skillName +
    " | Attack Style: " + skill.RuntimeAttackStyle +
    " | Lunge Distance: " + skill.lungeDistance +
    " | Stop Distance: " + skill.lungeStopDistance +
    " | Has Target: " + (manualSkillTarget != null)
);
        Debug.Log(
            "Planned Lunge Distance: " +
            plannedLungeDistance.ToString("F2")
        );
    }
    private void PlayManualSkillAnimation(
        MonsterSkillData skill)
    {
        if (animator == null)
            return;

        animator.SetFloat(
            "AttackSpeedMultiplier",
            1f
        );

        if (string.IsNullOrWhiteSpace(skill.RuntimeAnimationName))
            return;

        string stateName = skill.RuntimeAnimationName;

        if (!stateName.StartsWith("Base Layer."))
        {
            stateName = "Base Layer." + stateName;
        }

        int stateHash = Animator.StringToHash(stateName);

        if (!animator.HasState(0, stateHash))
        {
            Debug.LogWarning(
                "Skill animation not found: " +
                stateName
            );

            return;
        }

        animator.Play(stateHash, 0, 0f);
        animator.Update(0f);
        GolemCrystalFX.Windup(skill, transform, lastDirection);
        SlimeWaterFX.Windup(skill, transform);

        AnimatorStateInfo state =
            animator.GetCurrentAnimatorStateInfo(0);

        float playbackSpeed = Mathf.Abs(
            animator.speed *
            state.speed *
            state.speedMultiplier
        );

        skillCastDuration = Mathf.Max(
            0.1f,
            state.length /
            Mathf.Max(0.01f, playbackSpeed)
        );
    }

    private void UpdateManualSkillCast()
    {
        if (!isCastingSkill || castingSkill == null)
            return;

        // Lunge movement is handled by FixedUpdate.
        if (castingSkill.RuntimeAttackStyle ==
       MonsterSkillAttackStyle.Lunge)
            return;

        skillCastTimer += Time.deltaTime;

        float impactTime =
            skillCastDuration *
            Mathf.Clamp01(castingSkill.RuntimeImpactProgress);

        if (!skillImpactApplied &&
            skillCastTimer >= impactTime)
        {
            skillImpactApplied = true;

            ExecuteManualSkillImpact();
        }

        if (skillCastTimer >= skillCastDuration)
        {
            FinishManualSkill();
        }
    }
    private void UpdateManualLungePhysics()
    {
        if (!isCastingSkill || castingSkill == null)
            return;

        float impact = Mathf.Clamp(
            castingSkill.RuntimeImpactProgress,
            0.1f,
            0.9f
        );

        float impactTime = skillCastDuration * impact;

        float preparationTime = impactTime * 0.25f;

        actualLungeDistance = Mathf.Max(
            actualLungeDistance,
            Vector2.Distance(
                skillLungeOrigin,
                rb.position
            )
        );

        // Forward movement.
        if (!skillImpactApplied)
        {
            // The previous physics step has completed.
            if (skillCastTimer >= impactTime)
            {
                skillImpactApplied = true;

                skillLungeImpactPosition = rb.position;

                Debug.Log(
                    "Actual Lunge Distance: " +
                    actualLungeDistance.ToString("F2")
                );

                ExecuteManualSkillImpact();

                return;
            }

            skillCastTimer = Mathf.Min(
                impactTime,
                skillCastTimer + Time.fixedDeltaTime
            );

            float progress = Mathf.InverseLerp(
                preparationTime,
                impactTime,
                skillCastTimer
            );

            Vector2 desiredPosition = Vector2.Lerp(
                skillLungeOrigin,
                skillLungeDestination,
                Mathf.SmoothStep(0f, 1f, progress)
            );

            attackMotion.MoveSafely(desiredPosition);

            return;
        }

        // Return movement.
        if (skillCastTimer >= skillCastDuration)
        {
            FinishManualSkill();
            return;
        }

        skillCastTimer = Mathf.Min(
            skillCastDuration,
            skillCastTimer + Time.fixedDeltaTime
        );

        float returnProgress = Mathf.InverseLerp(
            impactTime,
            skillCastDuration,
            skillCastTimer
        );

        Vector2 returnPosition = Vector2.Lerp(
            skillLungeImpactPosition,
            skillLungeOrigin,
            Mathf.SmoothStep(0f, 1f, returnProgress)
        );

        attackMotion.MoveSafely(returnPosition);
    }

    private void ExecuteManualSkillImpact()
    {
        if (castingSkill == null)
            return;
        if (castingSkill.useModularRuntime)
        {
            ModularProjectileRuntime.Launch(
                castingSkill,
                manualSkillExecutor,
                modularProjectileTarget,
                lastDirection
            );

            return;
        }
        if (castingSkill.skillEffect == MonsterSkillEffect.Heal)
        {
            if (manualSkillExecutor != null &&
                manualSkillExecutor.ApplyHealingSkillImpact(castingSkill))
            {
                PlayAreaSkillEffect();

                AudioManager.Instance?.PlaySoundAtPosition(
                    SoundType.SkillActivation,
                    transform.position
                );
            }

            return;
        }
        // Projectile attack.
        if (castingSkill.RuntimeAttackStyle ==
            MonsterSkillAttackStyle.Projectile)
        {
            LaunchSkillProjectile();
            return;
        }

        // Area attack.
        if (castingSkill.RuntimeAttackStyle ==
            MonsterSkillAttackStyle.Area)
        {
            PlayAreaSkillEffect();

            if (manualSkillExecutor != null)
            {
                manualSkillExecutor.ApplyAreaSkillImpact(
                    castingSkill
                );
            }

            return;
        }

        // Stationary and lunge attacks.
        PlayManualSkillEffect();

        if (manualSkillExecutor == null ||
            manualSkillTarget == null ||
            manualSkillTarget.IsDead)
            return;

        Transform target = manualSkillTarget.transform;

        if (castingSkill.RuntimeAttackStyle ==
            MonsterSkillAttackStyle.Lunge)
        {
            float distance = Vector2.Distance(
                rb.position,
                target.position
            );

            float hitDistance =
                castingSkill.lungeStopDistance + 0.25f;

            if (distance > hitDistance)
                return;
        }

        if (!attackMotion.HasClearHit(target))
            return;

        manualSkillExecutor.ApplyManualSkillImpact(
            castingSkill,
            target
        );
    }
    private void PlayAreaSkillEffect()
    {
        if (castingSkill == null ||
            castingSkill.skillVFX == null)
            return;

        GameObject effect = Instantiate(
            castingSkill.skillVFX,
            transform.position,
            Quaternion.identity
        );

        Destroy(
            effect,
            Mathf.Max(
                0.1f,
                castingSkill.effectDuration
            )
        );
    }
    private void LaunchSkillProjectile()
    {
        MonsterSkillData skill = castingSkill;

        if (skill == null ||
            skill.projectilePrefab == null ||
            manualSkillExecutor == null)
            return;

        MonsterSkillExecutor executor =
            manualSkillExecutor;

        Vector2 direction = lastDirection;

        // Aim toward the selected enemy.
        if (IsValidTarget(manualSkillTarget))
        {
            Vector2 targetDirection =
                (Vector2)manualSkillTarget.transform.position -
                rb.position;

            if (targetDirection.sqrMagnitude > 0.001f)
            {
                direction = targetDirection.normalized;
            }
        }

        if (direction.sqrMagnitude < 0.001f)
            direction = Vector2.down;

        direction.Normalize();

        FaceDirection(direction);
        UpdateAnimation();

        // Spawn from the monster's position.
        Vector3 spawnPosition = transform.position;

        GameObject projectileObject = Instantiate(
            skill.projectilePrefab,
            spawnPosition,
            Quaternion.identity
        );

        MonsterProjectile projectile =
            projectileObject.GetComponent<MonsterProjectile>();

        if (projectile == null)
        {
            Destroy(projectileObject);
            return;
        }

        // Optional launch effect.
        PlayManualSkillEffect();

        projectile.Initialize(
            transform,
            direction,
            skill.projectileSpeed,
            skill.projectileTravelDistance,

            // Enemy collision.
            (enemy, hitPosition) =>
            {
                SpawnProjectileHitEffect(
                    skill,
                    hitPosition
                );

                if (executor != null)
                {
                    executor.ApplyProjectileImpact(
                        skill,
                        enemy
                    );
                }
            },

            // Wall collision.
            hitPosition =>
            {
                SpawnProjectileHitEffect(
                    skill,
                    hitPosition
                );
            }
        );

        Debug.Log(
            Monster.nickname +
            " launched " +
            skill.skillName
        );
    }
    private static void SpawnProjectileHitEffect(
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
    private void PlayManualSkillEffect()
    {
        if (castingSkill == null ||
            castingSkill.skillVFX == null)
            return;

        Vector3 effectPosition =
            transform.position +
            (Vector3)(lastDirection * 0.5f);

        GameObject effect = Instantiate(
            castingSkill.skillVFX,
            effectPosition,
            Quaternion.identity
        );

        Destroy(
            effect,
            Mathf.Max(0.1f, castingSkill.effectDuration)
        );
    }

    private void FinishManualSkill()
    {
        meleeRuntime.Reset();
        isCastingSkill = false;
        castingSkill = null;
        manualSkillTarget = null;

        skillCastTimer = 0f;
        skillImpactApplied = false;
        modularProjectileTarget = null;
        if (IsValidTarget(targetEnemy))
        {
            currentState = CompanionState.Chase;
        }
        else
        {
            targetEnemy = null;
            EnterIdle();
        }

        UpdateAnimation();
    }

    private void CancelManualSkills()
    {
        meleeRuntime.Reset();
        queuedSkill = null;
        queuedSkillIsManual = false;
        castingSkill = null;
        manualSkillTarget = null;
        modularProjectileTarget = null;
        isCastingSkill = false;
        skillImpactApplied = false;
        skillCastTimer = 0f;
    }

    private bool IsDefenceSessionValid()
    {
        return CombatMode != CompanionCombatMode.Stationary &&
     defenceSession != null &&
             evolutionManager != null &&
            defenceSession.Monster != null &&
            defenceSession.Companion != null &&
            defenceSession.Companion.IsEvolving &&
            defenceSession.Health != null &&
            !defenceSession.Health.IsDead &&
            evolutionManager.GetSession(
                defenceSession.Monster
            ) == defenceSession;
    }
    private MonsterHealth FindEvolutionThreat()
    {
        if (!IsDefenceSessionValid())
            return null;

        Vector2 centre =
            defenceSession.Companion.transform.position;

        Collider2D[] hits = Physics2D.OverlapCircleAll(
            centre,
            evolutionDefenceRadius
        );

        MonsterHealth nearestEnemy = null;
        float nearestDistance = float.MaxValue;

        foreach (Collider2D hit in hits)
        {
            MonsterHealth enemy =
                hit.GetComponentInParent<MonsterHealth>();

            if (!IsValidTarget(enemy))
                continue;

            MonsterController controller =
                enemy.GetComponentInParent<MonsterController>();

            if (controller == null)
                continue;

            if (!controller.IsAttackingEvolution(
                defenceSession.Monster))
            {
                continue;
            }

            float distance = Vector2.Distance(
                transform.position,
                enemy.transform.position
            );

            if (distance >= nearestDistance)
                continue;

            nearestDistance = distance;
            nearestEnemy = enemy;
        }

        return nearestEnemy;
    }
    private void UpdateEvolutionDefenceCombat()
    {
        if (!IsDefenceSessionValid())
            return;

        // Finish the current attack.
        if (currentState == CompanionState.Attack)
        {
            UpdateAttack();
            UpdateAnimation();
            return;
        }

        // Find an enemy attacking the evolving monster.
        if (!IsValidTarget(targetEnemy))
        {
            targetEnemy = FindEvolutionThreat();
        }
        if (TryAutoCastSmartSkill())
            return;
        if (IsValidTarget(targetEnemy))
        {
            ChaseEnemy();
            UpdateAnimation();
            return;
        }

        // Stay close to the evolving monster.
        Vector2 centre =
            defenceSession.Companion.transform.position;

        float distance = Vector2.Distance(
            rb.position,
            centre
        );

        if (distance > 2.5f)
        {
            currentState = CompanionState.Follow;

            MoveTowards(
                centre,
                Data.runSpeed,
                true
            );
        }
        else
        {
            EnterIdle();
        }

        UpdateAnimation();
    }
    private void UpdateEvolutionDefence()
    {
        if (CombatMode == CompanionCombatMode.Stationary)
        {
            defenceSession = null;
            defendingEvolution = false;
            return;
        }
        if (IsDefenceSessionValid())
        {
            defendingEvolution = true;
            return;
        }

        defenceSession = null;
        defendingEvolution = false;

        evolutionDefenceCheckTimer -= Time.deltaTime;

        if (evolutionDefenceCheckTimer > 0f)
            return;

        evolutionDefenceCheckTimer = Mathf.Max(
            0.1f,
            evolutionDefenceCheckInterval
        );

        if (evolutionManager == null)
        {
            evolutionManager =
                FindFirstObjectByType<EvolutionManager>();
        }

        if (evolutionManager == null)
            return;

        float nearestDistance = evolutionDefenceRadius;

        foreach (EvolutionSession session
            in evolutionManager.ActiveEvolutions)
        {
            if (session.Monster == Monster ||
                session.Companion == null ||
                session.Health == null ||
                session.Health.IsDead ||
                !session.Companion.IsEvolving)
            {
                continue;
            }

            float distance = Vector2.Distance(
                transform.position,
                session.Companion.transform.position
            );

            if (distance > nearestDistance)
                continue;

            nearestDistance = distance;
            defenceSession = session;
        }

        defendingEvolution = IsDefenceSessionValid();
    }
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;

        Gizmos.DrawWireSphere(
            transform.position,
            separationRadius
        );

        if (player == null)
            return;

        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            player.position,
            followStartDistance
        );

        Gizmos.color = Color.cyan;

        Gizmos.DrawWireSphere(
            player.position,
            wanderRadius
        );

        Gizmos.color = Color.red;

        Gizmos.DrawWireSphere(
            player.position,
            combatLeashDistance
        );

        if (castingSkill != null &&
    castingSkill.RuntimeAttackStyle ==
    MonsterSkillAttackStyle.Area)
        {
            Gizmos.color = Color.cyan;

            Gizmos.DrawWireSphere(
                transform.position,
                castingSkill.areaRadius
            );
        }
    }


}
