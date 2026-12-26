using System.Collections.Generic;
using UnityEngine;
using Combat = ModularProjectileRuntime;

// One temporary component per active cast. No shared state on skill assets.
public sealed class ModularBeamSummonRuntime : MonoBehaviour
{
    MonsterSkillData skill;
    MonsterSkillExecutor source;
    BeamSkillDeliveryData beam;
    SummonSkillDeliveryData summon;
    LineRenderer line;
    Component focus;
    Vector2 direction;
    float started, interval, lifetime;
    int pulse;
    bool done;
    readonly List<GameObject> units = new List<GameObject>();
    readonly List<Collider2D> nearby = new List<Collider2D>(16);
    readonly List<RaycastHit2D> contacts = new List<RaycastHit2D>(16);
    readonly HashSet<Component> seen = new HashSet<Component>();
    readonly HashSet<Component> firstHits = new HashSet<Component>();

    public static bool Handles(MonsterSkillData s) => Combat.IsEnabled(s) &&
        (s.deliveryProfile is BeamSkillDeliveryData || s.deliveryProfile is SummonSkillDeliveryData);

    public static bool Valid(MonsterSkillData s)
    {
        if (!Handles(s) || s.presentationProfile == null || s.targetingProfile == null ||
            s.effectProfiles == null || s.effectProfiles.Length == 0) return false;
        var t = s.targetingProfile;
        bool ally = t.targetTeam == SkillTargetTeam.Allies;
        if ((!ally && t.targetTeam != SkillTargetTeam.Enemies) || t.aimMode != SkillAimMode.Actor ||
            t.castRange <= 0 || (t.priority != SkillTargetPriority.CurrentTarget &&
            t.priority != SkillTargetPriority.Nearest && t.priority != SkillTargetPriority.LowestHealthPercent &&
            t.priority != SkillTargetPriority.HighestHealthPercent)) return false;
        foreach (var b in s.effectProfiles)
            if (b == null || b.recipient != SkillEffectRecipient.DeliveryTarget ||
                (b.trigger != SkillEffectTrigger.Hit && b.trigger != SkillEffectTrigger.Tick) ||
                !CombatStatus.Matches(b.effect, ally)) return false;
        if (s.deliveryProfile is BeamSkillDeliveryData p)
            return p.linePrefab != null && p.linePrefab.gameObject.activeSelf &&
                p.width > 0 && p.range > 0 && p.duration > 0 && p.tickInterval >= 0.05f &&
                (!(p.stopOnObstacles || t.requiresLineOfSight) || p.obstacleLayers.value != 0);
        var a = (SummonSkillDeliveryData)s.deliveryProfile;
        var v = a.summonedPrefab;
        return v != null && v.activeSelf && a.count >= 1 && a.count <= 8 && a.lifetime > 0 &&
            a.pulseRange > 0 && a.pulseInterval >= 0.05f && a.obstacleLayers.value != 0 &&
            v.GetComponentInChildren<MonsterController>(true) == null &&
            v.GetComponentInChildren<CompanionController>(true) == null &&
            v.GetComponentInChildren<MonsterSkillExecutor>(true) == null &&
            v.GetComponentInChildren<MonsterHealth>(true) == null &&
            v.GetComponentInChildren<CompanionHealth>(true) == null &&
            v.GetComponentInChildren<PlayerStats>(true) == null &&
            v.GetComponentInChildren<Collider2D>(true) == null &&
            v.GetComponentInChildren<Rigidbody2D>(true) == null;
    }

    static float Wall(Vector2 origin, Vector2 dir, float range, float radius, LayerMask mask,
        List<RaycastHit2D> results)
    {
        if (range <= 0f || mask.value == 0) return range;
        var filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(mask);
        results.Clear();
        if (radius > 0f) Physics2D.CircleCast(origin,radius,dir,filter,results,range);
        else Physics2D.Raycast(origin,dir,filter,results,range);
        foreach (var hit in results)
            if (hit.collider != null) range = Mathf.Min(range,hit.distance);
        return range;
    }

    static bool InSight(Vector2 from, Vector2 to, LayerMask mask, List<RaycastHit2D> buffer)
    {
        Vector2 delta = to - from;
        return Wall(from,delta.normalized,delta.magnitude,0f,mask,buffer) >= delta.magnitude;
    }

    static Component Pick(MonsterSkillData s, MonsterSkillExecutor caster, Vector2 center,
        float range, Component preferred, bool automatic, bool onlyPreferred,
        List<Collider2D> actors, List<RaycastHit2D> rays)
    {
        var t = s.targetingProfile;
        var p = s.deliveryProfile as BeamSkillDeliveryData;
        LayerMask mask = p != null ? p.obstacleLayers :
            ((SummonSkillDeliveryData)s.deliveryProfile).obstacleLayers;
        bool ally = t.targetTeam == SkillTargetTeam.Allies;
        Component best = null;
        float lowest = float.PositiveInfinity;
        void Consider(Component c)
        {
            if (!Combat.CanHit(s,caster,c) || !Combat.TryHealth(c,out float hp,out float max)) return;
            Vector2 pos = c.transform.position;
            float d = Vector2.Distance(center,pos);
            if (d > range || (ally && !CombatStatus.CanSupport(s,c,automatic))) return;
            if ((t.requiresLineOfSight || (p != null && p.stopOnObstacles)) &&
                !InSight(center,pos,mask,rays)) return;
            float score = d;
            if (t.priority == SkillTargetPriority.LowestHealthPercent) score = hp/max;
            if (t.priority == SkillTargetPriority.HighestHealthPercent) score = -hp/max;
            if (t.priority == SkillTargetPriority.CurrentTarget && c == preferred) score = -1f;
            if (score < lowest) { lowest = score; best = c; }
        }
        Consider(preferred);
        if (!onlyPreferred)
        {
            if (t.includeCaster) Consider(Combat.Resolve(caster.transform));
            actors.Clear();
            Physics2D.OverlapCircle(center,range,new ContactFilter2D { useTriggers=true },actors);
            foreach (var col in actors) if (col != null) Consider(Combat.Resolve(col.transform));
        }
        return best;
    }

    static bool Slot(SummonSkillDeliveryData a, Vector2 center, int index,
        List<RaycastHit2D> rays, out Vector2 position)
    {
        float angle = 2f*Mathf.PI*index/a.count;
        Vector2 dir = new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
        position = center + dir*a.spawnRadius;
        if (a.spawnRadius <= 0f) return a.count == 1 && Wall(center,dir,0.01f,0.12f,a.obstacleLayers,rays) > 0f;
        return Wall(center,dir,a.spawnRadius+0.01f,0.12f,a.obstacleLayers,rays) > a.spawnRadius;
    }

    public static bool TryPrepare(MonsterSkillData s, MonsterSkillExecutor caster,
        Transform preferred, bool automatic, out Transform target)
    {
        target = null;
        if (caster == null || !caster.IsAlive || CombatStatus.BlockSkill(caster) || !Valid(s)) return false;
        foreach (var running in caster.GetComponents<ModularBeamSummonRuntime>())
            if (!running.done && running.skill == s) return false;
        float range = s.targetingProfile.castRange;
        var rays = new List<RaycastHit2D>(8);
        if (s.deliveryProfile is BeamSkillDeliveryData p) range = Mathf.Min(range,p.range);
        else
        {
            var a = (SummonSkillDeliveryData)s.deliveryProfile;
            bool space = false;
            for (int i=0; i<a.count; i++)
                if (Slot(a,caster.transform.position,i,rays,out _)) { space=true; break; }
            if (!space) return false;
            range = Mathf.Min(range,a.spawnRadius+a.pulseRange);
        }
        Component chosen = Pick(s,caster,caster.transform.position,range,Combat.Resolve(preferred),
            automatic,automatic && !Combat.IsSupport(s),new List<Collider2D>(16),rays);
        if (chosen != null) target = chosen.transform;
        return target != null || (!automatic && s.targetingProfile.allowCastWithoutTarget);
    }

    public static bool Launch(MonsterSkillData s, MonsterSkillExecutor caster,
        Transform selected, Vector2 facing)
    {
        if (!Valid(s) || caster == null || !caster.isActiveAndEnabled || !caster.IsAlive ||
            CombatStatus.BlockSkill(caster)) return false;
        var run = caster.gameObject.AddComponent<ModularBeamSummonRuntime>();
        run.source = caster;
        run.skill = s;
        run.focus = Combat.Resolve(selected);
        run.started = Time.time;
        run.beam = s.deliveryProfile as BeamSkillDeliveryData;
        run.summon = s.deliveryProfile as SummonSkillDeliveryData;
        Vector2 center = caster.transform.position;
        if (run.beam != null)
        {
            var p = run.beam;
            Vector2 aim = selected == null ? facing : (Vector2)selected.position-center;
            run.direction = aim.sqrMagnitude > 0.00001f ? aim.normalized :
                (facing.sqrMagnitude > 0.00001f ? facing.normalized : Vector2.down);
            run.line = Instantiate(p.linePrefab,caster.transform.position,Quaternion.identity);
            run.line.useWorldSpace = true;
            run.line.loop = false;
            run.line.positionCount = 2;
            run.line.widthCurve = AnimationCurve.Linear(0,1,1,1);
            run.line.widthMultiplier = p.width;
            run.line.enabled = true;
            run.interval = p.tickInterval;
            run.lifetime = p.duration;
        }
        else
        {
            var a = run.summon;
            for (int i=0; i<a.count; i++)
                if (Slot(a,center,i,run.contacts,out Vector2 pos))
                    run.units.Add(Instantiate(a.summonedPrefab,
                        new Vector3(pos.x,pos.y,caster.transform.position.z),Quaternion.identity));
            if (run.units.Count == 0) { run.End(); return false; }
            run.interval = a.pulseInterval;
            run.lifetime = a.lifetime;
        }
        var fx = s.presentationProfile;
        Combat.SpawnVFX(fx.castVFX,center,fx.castVFXDuration);
        if (fx.castSound != null) AudioSource.PlayClipAtPoint(fx.castSound,center);
        else AudioManager.Instance?.PlaySoundAtPosition(SoundType.SkillActivation,center);
        run.Advance();
        return true;
    }

    void LateUpdate() { if (!done) Advance(); }
    void Advance()
    {
        if (source == null || !source.isActiveAndEnabled || !source.IsAlive ||
            (beam != null && (line == null || CombatStatus.BlockSkill(source))))
        { End(); return; }
        float elapsed = Time.time-started;
        if (elapsed >= lifetime) { End(); return; }
        bool tick = elapsed >= pulse*interval;
        if (tick) pulse = Mathf.Max(pulse+1,Mathf.FloorToInt(elapsed/interval)+1);
        if (beam != null) Trace(tick);
        else if (tick)
        {
            for (int i=0; i<units.Count && !done; i++)
            {
                if (units[i] == null) continue;
                Component victim = Pick(skill,source,units[i].transform.position,summon.pulseRange,
                    focus,true,false,nearby,contacts);
                if (victim != null) Deliver(victim);
            }
        }
    }

    void Trace(bool tick)
    {
        Vector2 from = transform.position;
        if (beam.trackTarget && Combat.TryHealth(focus,out _,out _))
        {
            Vector2 aim = (Vector2)focus.transform.position-from;
            if (aim.sqrMagnitude > 0.00001f) direction = aim.normalized;
        }
        float length = beam.range;
        float r = beam.width*0.5f;
        bool walls = beam.stopOnObstacles || skill.targetingProfile.requiresLineOfSight;
        if (walls) length = Wall(from,direction,length,r,beam.obstacleLayers,contacts);
        seen.Clear();
        contacts.Clear();
        if (length > 0f && (tick || !beam.pierceTargets))
        {
            Physics2D.CircleCast(from,r,direction,new ContactFilter2D { useTriggers=true },contacts,length);
            contacts.Sort((a,b)=>a.distance.CompareTo(b.distance));
            for (int i=0; i<contacts.Count; i++)
            {
                var hit = contacts[i];
                if (hit.collider == null) continue;
                var c = Combat.Resolve(hit.collider.transform);
                if (!Combat.CanHit(skill,source,c) || !seen.Add(c)) continue;
                if (walls && !InSight(from,c.transform.position,beam.obstacleLayers,nearbyRays)) continue;
                if (!beam.pierceTargets) length = Mathf.Min(length,hit.distance+r);
                if (tick) Deliver(c);
                if (done || !beam.pierceTargets) break;
            }
        }
        if (done || line == null) return;
        Vector2 end = from+direction*length;
        line.SetPosition(0,transform.position);
        line.SetPosition(1,new Vector3(end.x,end.y,transform.position.z));
    }

    readonly List<RaycastHit2D> nearbyRays = new List<RaycastHit2D>(8);
    void Deliver(Component actor)
    {
        bool first = firstHits.Add(actor);
        Vector2 pos = actor.transform.position;
        bool applied = false;
        foreach (var b in skill.effectProfiles)
        {
            if (done || source == null || !source.IsAlive || !Combat.TryHealth(actor,out _,out _)) break;
            if (b.trigger == SkillEffectTrigger.Hit && !first) continue;
            Combat.Apply(skill,source,b.effect,actor);
            applied = true;
        }
        if (applied && first)
        {
            var fx = skill.presentationProfile;
            Combat.SpawnVFX(fx.hitVFX,pos,fx.hitVFXDuration);
            if (fx.hitSound != null) AudioSource.PlayClipAtPoint(fx.hitSound,pos);
        }
    }

    void OnDisable() => End();
    void End()
    {
        if (done) return;
        done = true;
        if (line != null) Destroy(line.gameObject);
        foreach (var unit in units) if (unit != null) Destroy(unit);
        Destroy(this);
    }
}
