using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class MonsterSkillExecutor : MonoBehaviour
{
    private MonsterController wildController;
    private CompanionController companionController;

    private MonsterHealth wildHealth;
    private CompanionHealth companionHealth;

    private readonly Dictionary<MonsterSkillData, float>
        skillCooldowns =
        new Dictionary<MonsterSkillData, float>();

    public bool IsCompanion =>
        companionController != null;

    public bool IsAlive
    {
        get
        {
            if (IsCompanion)
            {
                return companionHealth != null &&
                       !companionHealth.IsDead;
            }

            return wildHealth != null &&
                   !wildHealth.IsDead &&
                   wildHealth.CurrentHealth > 0f;
        }
    }

    private MonsterData Data
    {
        get
        {
            if (IsCompanion)
            {
                return companionController.Monster != null
                    ? companionController.Monster.monsterData
                    : null;
            }

            return wildController != null
                ? wildController.Data
                : null;
        }
    }

    private float Attack
    {
        get
        {
            float value = IsCompanion
                ? companionController.Monster.attack * PlayerInventory.BondFactor(companionController.Monster.favorability)
                : Data.damage;

            return value * CombatStatus.Factor(
                this,
                SkillStatusKind.Attack
            );
        }
    }
    private float CriticalChance
    {
        get
        {
            float value = IsCompanion
                ? companionController.Monster.criticalChance
                : Data.criticalChance;

            return CombatStatus.Crit(this, value);
        }
    }
    private float CriticalDamage
    {
        get
        {
            if (IsCompanion)
                return companionController.Monster.criticalDamage;

            return Data.criticalDamage;
        }
    }

    private void Awake()
    {
        wildController =
            GetComponent<MonsterController>();

        companionController =
            GetComponent<CompanionController>();

        wildHealth =
            GetComponent<MonsterHealth>();

        companionHealth =
            GetComponent<CompanionHealth>();
    }

    // -------------------------
    // SKILL COOLDOWN
    // -------------------------

    public float GetRemainingCooldown(
        MonsterSkillData skill)
    {
        if (skill == null)
            return 0f;

        // Companion cooldowns belong to the owned monster.
        if (IsCompanion)
        {
            OwnedMonster monster =
                companionController.Monster;

            if (monster == null)
                return 0f;

            return monster.GetSkillRemainingCooldown(skill);
        }

        // Wild monsters keep their own runtime cooldowns.
        if (!skillCooldowns.TryGetValue(
            skill, out float finishTime))
            return 0f;

        return Mathf.Max(
            0f,
            finishTime - Time.time
        );
    }
    public bool IsSkillReady(MonsterSkillData skill)
    {
        if (CombatStatus.BlockSkill(this))
            return false;
        return skill != null &&
               GetRemainingCooldown(skill) <= 0f;
    }

    public float GetCooldownProgress(
        MonsterSkillData skill)
    {
        if (skill == null || skill.cooldown <= 0f)
            return 0f;

        return Mathf.Clamp01(
            GetRemainingCooldown(skill) /
            skill.cooldown
        );
    }

    private void StartCooldown(MonsterSkillData skill)
    {
        if (skill == null)
            return;

        var cue = skill.skillEffect == MonsterSkillEffect.Heal ? SoundType.Healing :
            (wildController && wildController.Data && wildController.Data.monsterName == "Golem")
                ? SoundType.AreaAttack : SoundType.SkillActivation;
        AudioManager.Instance?.PlaySoundAtPosition(cue, transform.position);
        // Store companion cooldown in OwnedMonster.
        if (IsCompanion)
        {
            OwnedMonster monster =
                companionController.Monster;

            if (monster != null)
            {
                monster.StartSkillCooldown(skill);
            }

            return;
        }

        // Wild monster cooldown.
        skillCooldowns[skill] =
            Time.time + Mathf.Max(0f, skill.cooldown);
    }
    // -------------------------
    // SKILL VALIDATION
    // -------------------------

    public bool CanUseSkill(
        MonsterSkillData skill,
        Transform target)
    {
        if (!isActiveAndEnabled ||
            !IsAlive ||
            Data == null ||
            skill == null)
            return false;

        if (skill.skillType != MonsterSkillType.Active)
            return false;

        if (!IsSkillReady(skill))
            return false;

        // Only single-target damage skills
        // are supported in this phase.
        if (skill.skillEffect != MonsterSkillEffect.Damage ||
            skill.targetType != MonsterSkillTarget.SingleEnemy)
            return false;

        if (!HasAccessToSkill(skill))
            return false;

        if (!IsValidEnemy(target))
            return false;

        if (!IsTargetInRange(skill, target))
            return false;

        return true;
    }
    public void ApplyProjectileImpact(
    MonsterSkillData skill,
    MonsterHealth enemy)
    {
        if (!isActiveAndEnabled ||
            !IsAlive ||
            Data == null ||
            skill == null ||
            enemy == null)
            return;

        if (!IsCompanion)
            return;

        if (skill.attackStyle !=
            MonsterSkillAttackStyle.Projectile)
            return;

        if (skill.skillEffect !=
            MonsterSkillEffect.Damage)
            return;

        if (skill.targetType !=
            MonsterSkillTarget.SingleEnemy)
            return;

        if (!IsValidEnemy(enemy.transform))
            return;

        float damage = CalculateSkillDamage(
            skill,
            enemy.transform,
            out bool isCritical
        );

        if (damage <= 0f)
            return;

        ApplyDamage(
            enemy.transform,
            damage,
            isCritical
        );

        Debug.Log(
            skill.skillName +
            " projectile hit " + enemy.name +
            " | Damage Before Defense: " +
            damage.ToString("F1") +
            " | Critical: " + isCritical
        );
    }
    private bool HasAccessToSkill(MonsterSkillData skill)
    {
        // Companions can only use equipped skills.
        if (IsCompanion)
        {
            OwnedMonster monster =
                companionController.Monster;

            return monster != null &&
                   monster.skillLoadout != null &&
                   monster.skillLoadout.IsSkillEquipped(skill);
        }

        // Wild monsters can use unlocked active skills.
        if (Data == null || Data.learnableSkills == null)
            return false;

        foreach (MonsterSkillUnlock unlock
            in Data.learnableSkills)
        {
            if (unlock == null ||
                unlock.skillData != skill)
                continue;

            if (Data.monsterLevel >=
                unlock.requiredMonsterLevel)
                return true;
        }

        return false;
    }
    public float ModularAttack =>
    Data != null ? Attack : 0f;

    public bool CanPrepareModularProjectile(
        MonsterSkillData skill,
        Transform preferred,
        bool automatic,
        out Transform target)
    {
        target = null;
        if (CombatStatus.BlockSkill(this))
            return false;

        if (skill != null &&
            skill.deliveryProfile is MovementSkillDeliveryData &&
            CombatStatus.Immobile(this))
            return false;
        return isActiveAndEnabled &&
               IsAlive &&
               Data != null &&
               skill != null &&
               skill.skillType == MonsterSkillType.Active &&
               HasAccessToSkill(skill) &&
               IsSkillReady(skill) &&
               ModularProjectileRuntime.TryPrepare(
                   skill,
                   this,
                   preferred,
                   automatic,
                   out target
               );
    }
    public void ApplyModularProjectileDamage(
    MonsterSkillData skill,
    DamageSkillEffectData effect,
    Transform target,
    float targetMaxHealth,
    int level)
    {
        if (!isActiveAndEnabled ||
            !IsAlive ||
            Data == null ||
            skill == null ||
            effect == null ||
            !IsValidEnemy(target))
            return;

        float power = Mathf.Max(
            0f,
            effect.baseAmount +
            Mathf.Max(0, level - 1) *
            effect.amountPerLevel
        );

        float baseDamage = power;

        switch (effect.scale)
        {
            case SkillDamageScale.CasterAttackPercent:

                baseDamage = Attack * power / 100f;
                break;

            case SkillDamageScale.TargetMaxHealthPercent:

                baseDamage =
                    targetMaxHealth * power / 100f;
                break;
        }

        if (baseDamage <= 0f)
            return;

        float criticalChance =
            effect.canCrit ? CriticalChance : 0f;

        MonsterElement element =
            effect.useSkillElement
                ? skill.element
                : effect.element;

        bool critical;
        float damage;

        CompanionHealth victim =
            target.GetComponentInParent<CompanionHealth>();

        if (!IsCompanion && victim != null)
        {
            damage = CombatDamageSystem
                .CalculateDamageAgainstCompanion(
                    baseDamage,
                    criticalChance,
                    CriticalDamage,
                    element,
                    victim,
                    out critical
                );
        }
        else
        {
            damage = CombatDamageSystem.CalculateDamage(
                baseDamage,
                criticalChance,
                CriticalDamage,
                element,
                GetTargetElement(target),
                out critical
            );
        }

        if (damage > 0f)
            ApplyDamage(target, damage, critical);
    }
    public bool TryBeginModularProjectile(
        MonsterSkillData skill,
        Transform preferred,
        bool automatic,
        out Transform target)
    {
        if (!CanPrepareModularProjectile(
            skill,
            preferred,
            automatic,
            out target))
            return false;

        StartCooldown(skill);
        SkillRangeDebug.DrawCastRange(skill, this);
        return true;
    }
    public bool IsTargetInRange(
        MonsterSkillData skill,
        Transform target)
    {
        if (skill == null || target == null)
            return false;

        float distance = Vector2.Distance(
            transform.position,
            target.position
        );

        return distance <= skill.attackRange;
    }

    private bool IsValidEnemy(Transform target)
    {
        if (target == null ||
            !target.gameObject.activeInHierarchy)
            return false;

        if (IsCompanion)
        {
            MonsterHealth enemy =
                target.GetComponentInParent<MonsterHealth>();

            return enemy != null &&
                   !enemy.IsDead &&
                   enemy.CurrentHealth > 0f;
        }

        CompanionHealth companion =
            target.GetComponentInParent<CompanionHealth>();

        if (companion != null)
            return !companion.IsDead;

        PlayerStats player =
            target.GetComponentInParent<PlayerStats>();

        return player != null &&
               !player.IsDead;
    }

    // -------------------------
    // SKILL LEVEL
    // -------------------------

    public int GetSkillLevel(MonsterSkillData skill)
    {
        if (!IsCompanion)
            return 1;

        OwnedMonster monster =
            companionController.Monster;

        if (monster == null ||
            monster.skillLoadout == null)
            return 1;

        OwnedMonsterSkill learnedSkill =
            monster.skillLoadout.GetLearnedSkill(skill);

        return learnedSkill != null
            ? learnedSkill.skillLevel
            : 1;
    }

    // -------------------------
    // DAMAGE CALCULATION
    // -------------------------

    private MonsterElement GetTargetElement(
        Transform target)
    {
        MonsterController enemy =
            target.GetComponentInParent<MonsterController>();

        if (enemy != null && enemy.Data != null)
            return enemy.Data.element;

        CompanionHealth companion =
            target.GetComponentInParent<CompanionHealth>();

        if (companion != null &&
            companion.Monster != null &&
            companion.Monster.monsterData != null)
        {
            return companion.Monster.monsterData.element;
        }

        return MonsterElement.Neutral;
    }

    private float CalculateSkillDamage(
        MonsterSkillData skill,
        Transform target,
        out bool isCritical)
    {
        int skillLevel = GetSkillLevel(skill);

        float power = skill.GetSkillPower(skillLevel);

        float baseDamage =
            Attack * (power / 100f);
        if (!IsCompanion && target != null)
        {
            CompanionHealth companion =
                target.GetComponentInParent<CompanionHealth>();

            if (companion != null)
            {
                return CombatDamageSystem
                    .CalculateDamageAgainstCompanion(
                        baseDamage,
                        CriticalChance,
                        CriticalDamage,
                        skill.element,
                        companion,
                        out isCritical
                    );
            }
        }
        return CombatDamageSystem.CalculateDamage(
            baseDamage,
            CriticalChance,
            CriticalDamage,
            skill.element,
            GetTargetElement(target),
            out isCritical
        );
    }
    public bool TryUseWildAreaSkill(MonsterSkillData skill)
    {
        if (!isActiveAndEnabled ||
            IsCompanion ||
            !IsAlive ||
            Data == null ||
            skill == null)
            return false;

        if (skill.skillType != MonsterSkillType.Active ||
            skill.skillEffect != MonsterSkillEffect.Damage ||
            skill.attackStyle != MonsterSkillAttackStyle.Area ||
            skill.targetType != MonsterSkillTarget.MultipleEnemies)
            return false;

        if (!HasAccessToSkill(skill) ||
            !IsSkillReady(skill))
            return false;

        StartCooldown(skill);

        Collider2D[] hits = Physics2D.OverlapCircleAll(
            transform.position,
            skill.areaRadius
        );

        HashSet<Transform> damagedTargets =
            new HashSet<Transform>();

        MonsterAttackMotion motion =
            GetComponent<MonsterAttackMotion>();

        foreach (Collider2D hit in hits)
        {
            Transform target = null;

            CompanionHealth companion =
                hit.GetComponentInParent<CompanionHealth>();

            if (companion != null)
            {
                target = companion.transform;
            }
            else
            {
                PlayerStats player =
                    hit.GetComponentInParent<PlayerStats>();

                if (player != null)
                    target = player.transform;
            }

            if (!IsValidEnemy(target))
                continue;

            if (!damagedTargets.Add(target))
                continue;

            if (motion != null &&
                !motion.HasClearHit(target))
                continue;

            float damage = CalculateSkillDamage(
                skill,
                target,
                out bool isCritical
            );

            if (damage <= 0f)
                continue;

            ApplyDamage(
                target,
                damage,
                isCritical
            );
        }

        Debug.Log(
            "[WILD AREA SKILL] " +
            gameObject.name +
            " used " + skill.skillName
        );

        return true;
    }
    public bool BeginWildProjectileCast(
    MonsterSkillData skill,
    Transform target)
    {
        if (IsCompanion ||
            skill == null ||
            skill.attackStyle !=
                MonsterSkillAttackStyle.Projectile)
            return false;

        if (!CanUseSkill(skill, target))
            return false;

        if (skill.projectilePrefab == null ||
            skill.projectilePrefab
                .GetComponent<MonsterProjectile>() == null)
            return false;

        StartCooldown(skill);

        return true;
    }

    public void ApplyWildProjectileImpact(
        MonsterSkillData skill,
        Transform target)
    {
        if (!isActiveAndEnabled ||
            !IsAlive ||
            IsCompanion ||
            skill == null)
            return;

        if (skill.attackStyle !=
            MonsterSkillAttackStyle.Projectile ||
            skill.skillEffect !=
            MonsterSkillEffect.Damage ||
            skill.targetType !=
            MonsterSkillTarget.SingleEnemy)
            return;

        if (!IsValidEnemy(target))
            return;

        float damage = CalculateSkillDamage(
            skill,
            target,
            out bool isCritical
        );

        if (damage <= 0f)
            return;

        ApplyDamage(
            target,
            damage,
            isCritical
        );

        Debug.Log(
            "[WILD PROJECTILE HIT] " +
            skill.skillName +
            " | Target: " + target.name
        );
    }
    // -------------------------
    // EXECUTE SKILL
    // -------------------------
    private readonly MonsterHealingSkill healingSkill =
    new MonsterHealingSkill();

    public bool CanStartHealing(
        MonsterSkillData skill,
        bool automatic)
    {
        if (skill != null && skill.useModularRuntime)
            return false;
        if (!isActiveAndEnabled ||
            !IsAlive ||
            Data == null ||
            skill == null)
            return false;

        if (skill.skillType != MonsterSkillType.Active ||
            skill.skillEffect != MonsterSkillEffect.Heal)
            return false;

        if (skill.attackStyle != MonsterSkillAttackStyle.Stationary &&
            skill.attackStyle != MonsterSkillAttackStyle.Area)
            return false;

        if (!HasAccessToSkill(skill) ||
            !IsSkillReady(skill))
            return false;

        return healingSkill.HasTarget(
            skill,
            transform,
            companionController,
            automatic
        );
    }

    public bool TryBeginWildHealing(MonsterSkillData skill)
    {
        if (IsCompanion || !CanStartHealing(skill, true))
            return false;

        StartCooldown(skill);

        return true;
    }

    public bool ApplyHealingSkillImpact(MonsterSkillData skill)
    {
        if (!isActiveAndEnabled ||
            !IsAlive ||
            skill == null ||
            skill.skillEffect != MonsterSkillEffect.Heal)
            return false;

        bool healed = healingSkill.Apply(
            skill,
            transform,
            companionController,
            GetSkillLevel(skill)
        );

        if (healed && IsCompanion)
            SaveManager.Instance?.RequestSave();

        return healed;
    }
    public bool TryUseSkill(
        MonsterSkillData skill,
        Transform target)
    {
        if (!CanUseSkill(skill, target))
            return false;

        float damage = CalculateSkillDamage(
            skill,
            target,
            out bool isCritical
        );

        if (damage <= 0f)
            return false;

        // Start cooldown before damage callbacks.
        StartCooldown(skill);

        ApplyDamage(target, damage, isCritical);

        Debug.Log(
            gameObject.name +
            " used " + skill.skillName +
            " | Skill Level: " + GetSkillLevel(skill) +
            " | Damage Before Defense: " +
            damage.ToString("F1") +
            " | Critical: " + isCritical
        );

        return true;
    }

    private void ApplyDamage(
        Transform target,
        float damage,
        bool isCritical)
    {
        // Companion attacking a wild monster.
        if (IsCompanion)
        {
            MonsterHealth enemy =
                target.GetComponentInParent<MonsterHealth>();

            if (enemy == null)
                return;

            MonsterController enemyController =
                enemy.GetComponent<MonsterController>();

            if (enemyController != null &&
                companionHealth != null)
            {
                enemyController.SetCompanionTarget(
                    companionHealth
                );
            }

            enemy.TakeDamage(damage, isCritical);
            return;
        }

        // Wild monster attacking a companion.
        CompanionHealth companion =
            target.GetComponentInParent<CompanionHealth>();

        if (companion != null)
        {
            companion.TakeDamage(
                damage,
                wildHealth,
                isCritical
            );

            return;
        }

        // Wild monster attacking the player.
        PlayerStats player =
            target.GetComponentInParent<PlayerStats>();

        if (player == null)
            return;

        player.TakeDamage(damage, isCritical);

        CompanionDefense defense =
            player.GetComponent<CompanionDefense>();

        if (defense != null)
        {
            defense.NotifyAttacker(wildHealth);
        }
    }

    public bool CanCastManualSkill(MonsterSkillData skill)
    {
        if (!isActiveAndEnabled ||
            !IsCompanion ||
            !IsAlive ||
            Data == null ||
            skill == null)
            return false;

        if (skill.skillType != MonsterSkillType.Active)
            return false;

        if (!HasAccessToSkill(skill))
            return false;
        if (skill.useModularRuntime)
        {
            return CanPrepareModularProjectile(
                skill,
                null,
                false,
                out _
            );
        }
        if (skill.skillEffect == MonsterSkillEffect.Heal)
        {
            return CanStartHealing(skill, false);
        }
        if (skill.attackStyle ==
            MonsterSkillAttackStyle.Projectile)
        {
            if (skill.projectilePrefab == null ||
                skill.projectilePrefab
                    .GetComponent<MonsterProjectile>() == null)
            {
                Debug.LogWarning(
                    skill.skillName +
                    " has an invalid projectile prefab."
                );

                return false;
            }
        }

        return IsSkillReady(skill);
    }
    public void ApplyManualSkillImpact(
    MonsterSkillData skill,
    Transform target)
    {
        if (!isActiveAndEnabled ||
            !IsAlive ||
            skill == null)
            return;

        if (skill.skillEffect != MonsterSkillEffect.Damage ||
            skill.targetType != MonsterSkillTarget.SingleEnemy)
            return;

        if (!IsValidEnemy(target) ||
            !IsTargetInRange(skill, target))
            return;

        float damage = CalculateSkillDamage(
            skill,
            target,
            out bool isCritical
        );

        if (damage > 0f)
        {
            ApplyDamage(target, damage, isCritical);
        }
    }
    public bool BeginManualCast(MonsterSkillData skill)
    {
        if (!CanCastManualSkill(skill))
            return false;

        StartCooldown(skill);

        return true;
    }

    public void ApplyAreaSkillImpact(
    MonsterSkillData skill)
    {
        Debug.Log("AREA SKILL IMPACT CALLED");
        if (!isActiveAndEnabled ||
            !IsAlive ||
            Data == null ||
            skill == null ||
            !IsCompanion)
            return;

        if (skill.attackStyle !=
            MonsterSkillAttackStyle.Area)
            return;

        if (skill.skillEffect !=
            MonsterSkillEffect.Damage)
            return;

        if (skill.targetType !=
            MonsterSkillTarget.MultipleEnemies)
            return;

        Collider2D[] hits = Physics2D.OverlapCircleAll(
            transform.position,
            skill.areaRadius
        );
        Debug.Log("Colliders detected: " + hits.Length);

        HashSet<MonsterHealth> damagedEnemies =
            new HashSet<MonsterHealth>();

        MonsterAttackMotion attackMotion =
            GetComponent<MonsterAttackMotion>();

        foreach (Collider2D hit in hits)
        {
            MonsterHealth enemy =
                hit.GetComponentInParent<MonsterHealth>();

            Debug.Log("Detected collider: " + hit.name);

            if (enemy != null)
            {
                Debug.Log("Enemy detected: " + enemy.name);
            }
            if (enemy == null ||
                enemy.IsDead ||
                enemy.CurrentHealth <= 0f)
                continue;

            if (!IsValidEnemy(enemy.transform))
                continue;

            // Prevent hitting the same enemy twice.
            if (!damagedEnemies.Add(enemy))
                continue;

            // Prevent damage through walls.
            if (attackMotion != null &&
                !attackMotion.HasClearHit(enemy.transform))
                continue;

            float damage = CalculateSkillDamage(
                skill,
                enemy.transform,
                out bool isCritical
            );

            if (damage <= 0f)
                continue;

            ApplyDamage(
                enemy.transform,
                damage,
                isCritical
            );

            Debug.Log(
                skill.skillName +
                " hit " + enemy.name +
                " | Damage: " + damage.ToString("F1") +
                " | Critical: " + isCritical
            );
        }
    }
}