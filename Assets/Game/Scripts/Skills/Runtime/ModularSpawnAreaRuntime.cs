using System.Collections.Generic;
using UnityEngine;
using Combat = ModularProjectileRuntime;

/// <summary>
/// A stationary, independent child effect created by a projectile event.
/// Existing direct Area delivery and projectile flight are not replaced.
/// </summary>
[DisallowMultipleComponent]
public sealed class ModularSpawnAreaRuntime : MonoBehaviour
{
    static readonly List<ModularSpawnAreaRuntime> activeAreas =
        new List<ModularSpawnAreaRuntime>();

    MonsterSkillData skill;
    MonsterSkillExecutor source;
    SpawnAreaSkillEffectData profile;
    float expiresAt, nextPulse;
    SlimeWaterFX spring;
    bool finished;
    bool initialized;

    readonly List<Collider2D> colliders = new List<Collider2D>(24);
    readonly List<RaycastHit2D> walls = new List<RaycastHit2D>(8);
    readonly List<Component> targets = new List<Component>(8);
    readonly HashSet<Component> seen = new HashSet<Component>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetRegistry() => activeAreas.Clear();

    public static bool Spawn(MonsterSkillData definition, MonsterSkillExecutor caster,
        SpawnAreaSkillEffectData area, Vector2 eventPosition)
    {
        if (definition == null || caster == null || !caster.IsAlive ||
            !caster.isActiveAndEnabled || area == null || !area.TryValidate(out _)) return false;

        // Limit each caster/profile pair, preventing uncontrolled stacking
        // from piercing, bouncing or multi-projectile attacks.
        for (int i=activeAreas.Count-1;i>=0;i--)
            if (activeAreas[i] == null || activeAreas[i].finished || !activeAreas[i].isActiveAndEnabled)
                activeAreas.RemoveAt(i);

        int count=0;
        foreach (var zone in activeAreas)
            if (zone.source==caster && zone.profile==area) count++;

        while (count >= area.maxActiveAreasPerCaster)
        {
            ModularSpawnAreaRuntime oldest=null;
            foreach (var zone in activeAreas)
                if (zone.source==caster && zone.profile==area) { oldest=zone; break; }
            if (oldest==null) break;
            oldest.Finish(false);
            count--;
        }

        var root = new GameObject("Impact Area - " + definition.skillName);
        root.transform.position = new Vector3(eventPosition.x,eventPosition.y,caster.transform.position.z);
        // If the caster lives in an additive gameplay scene, put the zone there
        // as well so unloading that scene cannot leave a persistent area behind.
        var scene = caster.gameObject.scene;
        if (scene.IsValid() && scene.isLoaded && root.scene != scene)
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,scene);

        var runtime=root.AddComponent<ModularSpawnAreaRuntime>();
        runtime.skill=definition;
        runtime.source=caster;
        runtime.profile=area;
        float now=Time.time;
        runtime.expiresAt=now+area.duration;
        runtime.nextPulse=area.pulseImmediately ? now : now+area.tickInterval;
        runtime.initialized=true;
        activeAreas.Add(runtime);
        runtime.spring = SlimeWaterFX.Spring(definition,root.transform,area);

        if (area.zoneVFX!=null)
        {
            // The zone itself determines gameplay radius. The prefab is visual-only.
            var fx=Instantiate(area.zoneVFX,root.transform);
            fx.transform.localPosition=area.visualOffset;
        }

        if (area.pulseImmediately)
        {
            runtime.nextPulse=now+area.tickInterval;
            runtime.Pulse();
        }
        return true;
    }

    bool SourceAlive() =>
        source!=null && source.isActiveAndEnabled && source.gameObject.activeInHierarchy &&
        source.IsAlive;

    void Update()
    {
        if (!initialized || finished) return;
        if (!SourceAlive() || skill==null || profile==null)
        { Finish(false); return; }

        float now=Time.time;
        if (now>=expiresAt)
        { Finish(true); return; }
        SkillRangeDebug.DrawZone(
    this,
    transform.position,
    profile.radius,
    profile.targetTeam == SpawnAreaTargetTeam.Allies
);
        if (now>=nextPulse)
        {
            // Never replay several missed ticks against an actor that entered
            // after a frame hitch. Only current occupancy matters.
            nextPulse=now+Mathf.Max(0.05f,profile.tickInterval);
            Pulse();
        }
    }

    bool ClearPath(Vector2 center, Vector2 position)
    {
        if (!profile.requireClearPath) return true;
        Vector2 delta=position-center;
        float length=delta.magnitude;
        if (length<=0.015f) return true;
        Vector2 direction=delta/length;

        var filter=new ContactFilter2D { useTriggers=false };
        filter.SetLayerMask(profile.obstacleLayers);
        walls.Clear();
        Physics2D.Raycast(center+direction*0.015f,direction,filter,walls,length-0.015f);
        foreach (var hit in walls)
            if (hit.collider!=null && !hit.collider.isTrigger) return false;
        return true;
    }

    void AddTarget(Component actor, Vector2 center, float radiusSquared)
    {
        if (actor==null || !seen.Add(actor) || !Combat.TryHealth(actor,out float hp,out float max)) return;
        if (!profile.includeCaster && actor==Combat.Resolve(source.transform)) return;
        bool ally=profile.targetTeam==SpawnAreaTargetTeam.Allies;
        if (ally ? !Combat.IsAlly(source,actor) : !Combat.IsEnemy(source,actor)) return;
        Vector2 position=actor.transform.position;
        if ((position-center).sqrMagnitude>radiusSquared || !ClearPath(center,position)) return;
        // Healthy allies should not consume a limited pulse slot when this
        // profile contains only healing or regeneration.
        bool useful=false;
        foreach (SkillEffectData effect in profile.pulseEffects)
        {
            if (effect is HealSkillEffectData ||
                (effect is StatusSkillEffectData status && status.kind==SkillStatusKind.Regeneration))
            {
                if (hp<max) useful=true;
            }
            else if (effect!=null) useful=true;
            if (useful) break;
        }
        if (useful) targets.Add(actor);
    }

    void Pulse()
    {
        if (spring) spring.HealPulse();
        if (finished || !SourceAlive() || profile.pulseEffects==null)
        { Finish(false); return; }

        Vector2 center=transform.position;
        float radius=profile.radius;
        float radiusSquared=radius*radius;
        colliders.Clear();
        targets.Clear();
        seen.Clear();

        var filter=new ContactFilter2D { useTriggers=true };
        Physics2D.OverlapCircle(center,radius,filter,colliders);
        foreach (var collider in colliders)
            if (collider!=null) AddTarget(Combat.Resolve(collider.transform),center,radiusSquared);

        // These two allies may lack a collider, so test their positions explicitly.
        if (profile.includeCaster)
            AddTarget(Combat.Resolve(source.transform),center,radiusSquared);
        if (source.IsCompanion)
        {
            var controller=source.GetComponent<CompanionController>();
            if (controller!=null && controller.OwnerPlayer!=null)
                AddTarget(Combat.Resolve(controller.OwnerPlayer),center,radiusSquared);
        }

        if (profile.maxTargetsPerPulse>0 && targets.Count>profile.maxTargetsPerPulse)
            targets.Sort((a,b)=>((Vector2)a.transform.position-center).sqrMagnitude.CompareTo(
                ((Vector2)b.transform.position-center).sqrMagnitude));

        int count=profile.maxTargetsPerPulse>0 ?
            Mathf.Min(profile.maxTargetsPerPulse,targets.Count) : targets.Count;
        for (int i=0;i<count;i++)
        {
            Component actor=targets[i];
            foreach (SkillEffectData effect in profile.pulseEffects)
            {
                if (finished || !SourceAlive()) { Finish(false); return; }
                if (!Combat.TryHealth(actor,out _,out _)) break;
                if (effect==null || !CombatStatus.Matches(effect,profile.targetTeam==SpawnAreaTargetTeam.Allies))
                    continue;
                // Use the same damage, healing, status, skill-level and save
                // pipeline as every other modular skill.
                Combat.Apply(skill,source,effect,actor);
            }
        }
    }

    void Finish(bool playExpireVFX)
    {
        if (finished) return;
        finished=true;
        activeAreas.Remove(this);
        if (playExpireVFX && profile!=null && profile.expireVFX!=null)
            Combat.SpawnVFX(profile.expireVFX,transform.position,profile.expireVFXDuration);
        // Disable immediately so replaced areas cannot tick once more while waiting
        // for Unity's deferred destruction.
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    void OnDisable() => activeAreas.Remove(this);
    void OnDestroy() => activeAreas.Remove(this);
}
