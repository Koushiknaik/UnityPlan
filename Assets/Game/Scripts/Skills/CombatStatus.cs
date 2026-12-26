using System.Collections.Generic;
using UnityEngine;
using K = SkillStatusKind;
using Combat = ModularProjectileRuntime;

[DisallowMultipleComponent]
public sealed class CombatStatus : MonoBehaviour
{
    sealed class Entry
    {
        public StatusSkillEffectData data;
        public MonsterSkillExecutor source;
        public float value, end, next, shield;
        public int stacks;
        public GameObject fx;
        public SlimeWaterFX shell;
        public bool friendly;
    }
    readonly List<Entry> entries = new List<Entry>();
    readonly List<Entry> snapshot = new List<Entry>();
    Component actor;

    public static bool Supported(StatusSkillEffectData d)
    {
        if (d == null || d.kind == K.Taunt || d.kind == K.Knockback || d.kind == K.Pull) return false;
        return d.kind == K.Cleanse || d.duration > 0f;
    }

    public static bool Friendly(StatusSkillEffectData d)
    {
        switch (d.kind)
        {
            case K.Stun: case K.Root: case K.Silence: case K.Poison: case K.Burn: return false;
            case K.Invulnerability: case K.Shield: case K.Regeneration: case K.Cleanse: return true;
            default: return d.magnitude >= 0f;
        }
    }

    public static bool Matches(SkillEffectData effect, bool ally)
    {
        if (effect is StatusSkillEffectData d) return Supported(d) && Friendly(d) == ally;
        return ally ? effect is HealSkillEffectData :
            effect is DamageSkillEffectData damage && !damage.ignoreDefense;
    }

    public static bool HasBuff(MonsterSkillData s)
    {
        if (s == null || s.effectProfiles == null) return false;
        foreach (var b in s.effectProfiles)
            if (b != null && b.effect is StatusSkillEffectData d && Friendly(d)) return true;
        return false;
    }

    public static bool CanSupport(MonsterSkillData s, Component who, bool automatic)
    {
        if (!Combat.TryHealth(who,out float hp,out float max)) return false;
        if (SpawnAreaSkillEffectData.CanSupport(
     s, who, automatic))
            return true;
        if (HasBuff(s) && (!automatic || NeedsBuff(s,who))) return true;
        if (hp >= max) return false;
        foreach (var b in s.effectProfiles)
            if (b != null && b.effect is HealSkillEffectData heal &&
                (!automatic || hp/max*100f <= heal.autoHealThresholdPercent)) return true;
        return false;
    }

    static CombatStatus Find(Component who)
    {
        if (who == null) return null;
        return who.GetComponentInParent<CombatStatus>();
    }

    static bool Same(Entry e, StatusSkillEffectData d) =>
        e.data == d || (!string.IsNullOrWhiteSpace(d.statusID) && e.data.statusID == d.statusID);

    public static bool NeedsBuff(MonsterSkillData s, Component who)
    {
        var state = Find(who);
        foreach (var b in s.effectProfiles)
        {
            if (b == null || !(b.effect is StatusSkillEffectData d) || !Friendly(d)) continue;
            if (d.kind == K.Cleanse)
            {
                if (state != null)
                    foreach (var e in state.entries)
                        if (!e.friendly && e.end > Time.time) return true;
                continue;
            }
            if (d.kind == K.Regeneration && Combat.TryHealth(who, out float hp, out float max) && hp >= max)
                continue;
            bool covered = false;
            if (state != null)
                foreach (var e in state.entries)
                    if (Same(e,d) && e.end > Time.time &&
                        (d.stackRule != SkillStatusStackRule.Stack || e.stacks >= Mathf.Max(1,d.maxStacks)))
                        covered = true;
            if (!covered) return true;
        }
        return false;
    }

    public static void Give(Component who, MonsterSkillExecutor from, StatusSkillEffectData d, int level)
    {
        if (!Supported(d) || from == null || !Combat.TryHealth(who, out _, out _)) return;
        bool friendly = Friendly(d);
        if (friendly ? !Combat.IsAlly(from,who) : !Combat.IsEnemy(from,who)) return;
        var state = who.GetComponent<CombatStatus>();
        if (state == null) state = who.gameObject.AddComponent<CombatStatus>();
        state.actor = who;
        state.Add(from,d,level,friendly);
    }

    void Add(MonsterSkillExecutor from, StatusSkillEffectData d, int level, bool friendly)
    {
        if (d.kind == K.Cleanse)
        {
            for (int i=entries.Count-1; i>=0; --i)
                if (!entries[i].friendly) Remove(entries[i]);
            return;
        }
        float now = Time.time;
        float amount = d.magnitude + Mathf.Max(0,level-1)*d.magnitudePerLevel;
        if (d.magnitude < 0f) amount = Mathf.Min(0f,amount);
        else amount = Mathf.Max(0f,amount);
        for (int i=entries.Count-1; i>=0; --i)
        {
            var old = entries[i];
            if (!Same(old,d)) continue;
            if (old.end <= now || old.data.kind != d.kind || old.friendly != friendly ||
                d.stackRule == SkillStatusStackRule.Replace) { Remove(old); break; }
            if (d.stackRule == SkillStatusStackRule.IgnoreIfActive) return;
            old.end = now + d.duration;
            if (d.stackRule == SkillStatusStackRule.Stack && old.stacks < Mathf.Max(1,d.maxStacks))
            {
                old.stacks++;
                if (d.kind == K.Shield) old.shield += old.value;
            }
            return;
        }
        var e = new Entry { data=d, source=from, value=amount, end=now+d.duration,
            next=now+Mathf.Max(0.05f,d.tickInterval), shield=amount, stacks=1, friendly=friendly };
        entries.Add(e);
        if (d.kind == K.Shield && d.statusID == "aqua_barrier_shield")
            e.shell = SlimeWaterFX.Mantle(transform);
        if (d.persistentVFX != null)
            e.fx = Instantiate(d.persistentVFX,transform.position,Quaternion.identity,transform);
    }

    void Remove(Entry e)
    {
        if (!entries.Remove(e)) return;
        if (e.fx) Destroy(e.fx);
        if (e.shell) Destroy(e.shell.gameObject);
    }

    void Clear()
    {
        while (entries.Count > 0) Remove(entries[entries.Count-1]);
    }
    void OnDisable() => Clear();
    public static void ClearAll(Component who)
    {
        var state = Find(who);
        if (state != null) state.Clear();
    }

    public static bool Has(Component who, K kind)
    {
        var state = Find(who);
        if (state != null)
            foreach (var e in state.entries)
                if (e.data.kind == kind && Time.time < e.end) return true;
        return false;
    }
    public static bool Stunned(Component who) => Has(who,K.Stun);
    public static bool BlockSkill(Component who) => Stunned(who) || Has(who,K.Silence);
    public static bool Immobile(Component who) => Stunned(who) || Has(who,K.Root);
    public static float Move(Component who) => Immobile(who) ? 0f : Factor(who,K.MoveSpeed);

    static float Sum(Component who,K kind)
    {
        var state = Find(who);
        float total=0f;
        if (state != null)
            foreach (var e in state.entries)
                if (e.data.kind == kind && Time.time < e.end) total += e.value*e.stacks;
        return total;
    }
    public static float Factor(Component who,K kind) =>
        Mathf.Max(kind == K.AttackSpeed ? 0.1f : 0f, 1f+Sum(who,kind)*0.01f);
    public static float Crit(Component who,float chance) =>
        Mathf.Clamp(chance + Sum(who,K.CriticalChance),0f,100f);

    // Called after ordinary defence, before HP is removed.
    public static float Absorb(Component who,float amount)
    {
        var state = Find(who);
        if (state == null) return amount;
        if (Has(who,K.Invulnerability)) return 0f;
        amount *= Mathf.Max(0f,1f-Sum(who,K.DamageReduction)*0.01f);
        for (int i=state.entries.Count-1; i>=0 && amount>0; --i)
        {
            var e = state.entries[i];
            if (e.data.kind != K.Shield || e.end <= Time.time) continue;
            float used = Mathf.Min(amount,e.shield);
            amount -= used;
            e.shield -= used;
            if (e.shield <= 0f) state.Remove(e);
        }
        return amount;
    }

    void Update()
    {
        if (entries.Count == 0) return;
        if (!Combat.TryHealth(actor,out _,out _)) { Clear(); return; }
        float now = Time.time;
        snapshot.Clear();
        snapshot.AddRange(entries);
        foreach (var e in snapshot)
        {
            if (!entries.Contains(e)) continue;
            K kind=e.data.kind;
            if (kind == K.Poison || kind == K.Burn || kind == K.Regeneration)
            {
                float interval = Mathf.Max(0.05f,e.data.tickInterval);
                int budget = 8;
                while (e.next <= now && e.next <= e.end+0.0001f && budget-- > 0)
                {
                    e.next += interval;
                    Tick(e);
                    if (!Combat.TryHealth(actor,out _,out _)) { Clear(); snapshot.Clear(); return; }
                    if (!entries.Contains(e)) break;
                }
            }
            if (now >= e.end) Remove(e);
        }
        snapshot.Clear();
    }

    void Tick(Entry e)
    {
        float amount=e.value*e.stacks;
        if (amount <= 0f) return;
        bool heal=e.data.kind == K.Regeneration;
        if (actor is CompanionHealth c)
        {
            if (heal) c.Heal(amount);
            else c.TakeDamage(amount,e.source != null && e.source.isActiveAndEnabled && e.source.IsAlive ?
                e.source.GetComponent<MonsterHealth>() : null,false);
        }
        else if (actor is MonsterHealth m)
        {
            if (heal) m.Heal(amount);
            else m.TakeDamage(amount,false);
        }
        else if (actor is PlayerStats p)
        {
            if (heal) p.Heal(amount);
            else p.TakeDamage(amount,false);
        }
        if (!(actor is MonsterHealth)) SaveManager.Instance?.RequestSave();
    }
}
