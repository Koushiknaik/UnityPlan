using UnityEditor;
using UnityEngine;

// A non-destructive, editor-only migration. Copies existing values into
// sub-assets of the original MonsterSkillData. Legacy fields remain intact.
public static class ModularSkillProfileMigrator
{
    private const string MenuRoot = "Tools/Era of Tamers/Skills/";

    [MenuItem(MenuRoot + "Create Modular Profiles From Selected Skills")]
    private static void ConvertSelection()
    {
        int converted = 0;
        int skipped = 0;

        foreach (Object selected in Selection.objects)
        {
            MonsterSkillData skill = selected as MonsterSkillData;
            if (skill == null)
                continue;

            if (Convert(skill))
                converted++;
            else
                skipped++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[MODULAR SKILLS] Created profiles for " + converted +
                  " skill(s); skipped " + skipped +
                  ". Existing runtime fields were not changed.");
    }

    [MenuItem(MenuRoot + "Create Modular Profiles From Selected Skills", true)]
    private static bool CanConvertSelection()
    {
        foreach (Object selected in Selection.objects)
            if (selected is MonsterSkillData)
                return true;
        return false;
    }

    private static bool Convert(MonsterSkillData skill)
    {
        string path = AssetDatabase.GetAssetPath(skill);
        if (string.IsNullOrEmpty(path) ||
            !path.StartsWith("Assets/") ||
            !AssetDatabase.IsMainAsset(skill))
        {
            Debug.LogWarning("[MODULAR SKILLS] Select a skill asset in Assets.", skill);
            return false;
        }

        // Never overwrite or duplicate work the developer has already done.
        if (skill.targetingProfile != null || skill.deliveryProfile != null ||
            skill.presentationProfile != null ||
            (skill.effectProfiles != null && skill.effectProfiles.Length > 0))
        {
            Debug.LogWarning("[MODULAR SKILLS] " + skill.name +
                " already has a modular profile. Skipped.", skill);
            return false;
        }

        if (skill.skillType != MonsterSkillType.Active ||
            (skill.skillEffect != MonsterSkillEffect.Damage &&
             skill.skillEffect != MonsterSkillEffect.Heal))
        {
            Debug.LogWarning("[MODULAR SKILLS] " + skill.name +
                " must be migrated manually; its legacy effect isn't supported by the converter.", skill);
            return false;
        }

        SkillDeliveryData delivery = BuildDelivery(skill);
        if (delivery == null)
        {
            Debug.LogWarning("[MODULAR SKILLS] Unsupported legacy delivery.", skill);
            return false;
        }

        SkillTargetingData targeting = BuildTargeting(skill);
        SkillEffectData effect = BuildEffect(skill);
        SkillPresentationData presentation = BuildPresentation(skill);

        AddProfile(skill, targeting, "Targeting");
        AddProfile(skill, delivery, "Delivery");
        AddProfile(skill, effect, "Effect");
        AddProfile(skill, presentation, "Presentation");

        skill.targetingProfile = targeting;
        skill.deliveryProfile = delivery;
        skill.presentationProfile = presentation;
        skill.effectProfiles = new[]
        {
            new SkillEffectBinding
            {
                effect = effect,
                trigger = SkillEffectTrigger.Hit,
                recipient = SkillEffectRecipient.DeliveryTarget,
                includeCaster = targeting.includeCaster
            }
        };

        EditorUtility.SetDirty(skill);
        Debug.Log("[MODULAR SKILLS] Prepared " + skill.skillName +
                  " (" + delivery.Kind + ").", skill);
        return true;
    }

    private static SkillTargetingData BuildTargeting(MonsterSkillData skill)
    {
        SkillTargetingData targeting =
            ScriptableObject.CreateInstance<SkillTargetingData>();

        targeting.castRange = Mathf.Max(0f, skill.attackRange);
        targeting.requiresLineOfSight = true;
        targeting.allowCastWithoutTarget =
            skill.skillEffect == MonsterSkillEffect.Damage;

        switch (skill.targetType)
        {
            case MonsterSkillTarget.Self:
                targeting.aimMode = SkillAimMode.Self;
                targeting.targetTeam = SkillTargetTeam.SelfOnly;
                targeting.includeCaster = true;
                targeting.castRange = 0f;
                targeting.requiresLineOfSight = false;
                break;

            case MonsterSkillTarget.SingleAlly:
            case MonsterSkillTarget.AllAllies:
                targeting.aimMode = SkillAimMode.Actor;
                targeting.targetTeam = SkillTargetTeam.Allies;
                targeting.priority = SkillTargetPriority.LowestHealthPercent;
                targeting.includeCaster = true;
                break;

            case MonsterSkillTarget.SingleEnemy:
            case MonsterSkillTarget.MultipleEnemies:
            default:
                targeting.aimMode = SkillAimMode.Actor;
                targeting.targetTeam = SkillTargetTeam.Enemies;
                targeting.priority = SkillTargetPriority.CurrentTarget;
                break;
        }

        return targeting;
    }

    private static SkillDeliveryData BuildDelivery(MonsterSkillData skill)
    {
        // Legacy AllAllies healing uses an area around the caster even
        // when its attackStyle is Stationary.
        if (skill.skillEffect == MonsterSkillEffect.Heal &&
            skill.targetType == MonsterSkillTarget.AllAllies)
        {
            AreaSkillDeliveryData healingArea =
                ScriptableObject.CreateInstance<AreaSkillDeliveryData>();
            healingArea.radius = skill.areaRadius;
            return healingArea;
        }

        switch (skill.attackStyle)
        {
            case MonsterSkillAttackStyle.Stationary:
                return ScriptableObject.CreateInstance<DirectSkillDeliveryData>();

            case MonsterSkillAttackStyle.Projectile:
                ProjectileSkillDeliveryData projectile =
                    ScriptableObject.CreateInstance<ProjectileSkillDeliveryData>();
                projectile.projectilePrefab = skill.projectilePrefab;
                projectile.speed = Mathf.Max(0.01f, skill.projectileSpeed);
                projectile.travelDistance = skill.projectileTravelDistance;
                return projectile;

            case MonsterSkillAttackStyle.Area:
                AreaSkillDeliveryData area =
                    ScriptableObject.CreateInstance<AreaSkillDeliveryData>();
                area.radius = skill.areaRadius;
                return area;

            case MonsterSkillAttackStyle.Lunge:
                MovementSkillDeliveryData movement =
                    ScriptableObject.CreateInstance<MovementSkillDeliveryData>();
                movement.pattern = SkillMovementPattern.LungeReturn;
                movement.distance = skill.lungeDistance;
                movement.stopDistance = skill.lungeStopDistance;
                return movement;

            default:
                return null;
        }
    }

    private static SkillEffectData BuildEffect(MonsterSkillData skill)
    {
        if (skill.skillEffect == MonsterSkillEffect.Heal)
        {
            HealSkillEffectData heal =
                ScriptableObject.CreateInstance<HealSkillEffectData>();

            // Support projects with or without the optional earlier healing patch.
            SerializedObject legacy = new SerializedObject(skill);
            heal.baseAmount = ReadFloat(legacy, "healBasePercent", 20f);
            heal.amountPerLevel = ReadFloat(legacy, "healPercentPerLevel", 5f);
            heal.autoHealThresholdPercent =
                ReadFloat(legacy, "autoHealThresholdPercent", 50f);
            return heal;
        }

        DamageSkillEffectData damage =
            ScriptableObject.CreateInstance<DamageSkillEffectData>();
        damage.baseAmount = skill.basePowerPercent;
        damage.amountPerLevel = skill.powerIncreasePerLevel;
        damage.element = skill.element;
        return damage;
    }

    private static SkillPresentationData BuildPresentation(MonsterSkillData skill)
    {
        SkillPresentationData presentation =
            ScriptableObject.CreateInstance<SkillPresentationData>();
        presentation.animationName = skill.animationName;
        presentation.castDuration = skill.castDuration;
        presentation.impactProgress = skill.impactProgress;
        presentation.castVFX = skill.skillVFX;
        presentation.castVFXDuration = skill.effectDuration;
        presentation.hitVFX = skill.hitVFX;
        presentation.hitVFXDuration = skill.hitEffectDuration;
        return presentation;
    }

    private static float ReadFloat(SerializedObject asset, string property, float fallback)
    {
        SerializedProperty value = asset.FindProperty(property);
        return value != null && value.propertyType == SerializedPropertyType.Float
            ? value.floatValue
            : fallback;
    }

    private static void AddProfile(MonsterSkillData skill, ScriptableObject profile, string label)
    {
        profile.name = skill.name + " - " + label;
        AssetDatabase.AddObjectToAsset(profile, skill);
        EditorUtility.SetDirty(profile);
    }

    [MenuItem(MenuRoot + "Validate Selected Modular Profiles")]
    private static void ValidateSelection()
    {
        foreach (Object selected in Selection.objects)
        {
            MonsterSkillData skill = selected as MonsterSkillData;
            if (skill == null)
                continue;

            bool valid = skill.targetingProfile != null &&
                         skill.deliveryProfile != null &&
                         skill.presentationProfile != null &&
                         skill.effectProfiles != null &&
                         skill.effectProfiles.Length > 0;

            if (skill.effectProfiles != null)
            {
                foreach (SkillEffectBinding binding in skill.effectProfiles)
                {
                    if (binding == null || binding.effect == null)
                        valid = false;
                }
            }

            if (skill.deliveryProfile is ProjectileSkillDeliveryData projectile &&
                projectile.projectilePrefab == null)
            {
                Debug.LogWarning("[MODULAR SKILLS] Missing projectile prefab.", skill);
                valid = false;
            }

            if (valid)
                Debug.Log("[MODULAR SKILLS] " + skill.name +
                          " has all required authoring profiles. Runtime compatibility is not yet tested.", skill);
            else
                Debug.LogWarning("[MODULAR SKILLS] " + skill.name +
                                 " has missing profile references.", skill);
        }
    }
}
