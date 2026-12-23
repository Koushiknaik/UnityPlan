ERA OF TAMERS - MODULAR SKILLS, PHASE 1
=====================================

This folder contains NEW scripts only, with an Editor subfolder. Copy it
under Assets/Scripts. Keep all existing scripts and assets.

Add these fields to the EXISTING MonsterSkillData class:
    [Header("Modular Skill Definition (Authoring Preview)")]
    public SkillTargetingData targetingProfile;
    public SkillDeliveryData deliveryProfile;
    public SkillEffectBinding[] effectProfiles = new SkillEffectBinding[0];
    public SkillPresentationData presentationProfile;

Existing runtime code still reads the legacy skill settings. Do not delete
them. These new assets are authoring data; the runtime for new behaviours
(piercing, homing, status timers, etc.) will be attached in later phases.

Optional legacy migration (after Unity compiles):
1. Back up the Unity project.
2. Select existing active Damage/Heal MonsterSkillData assets in Project.
3. Tools > Era of Tamers > Skills > Create Modular Profiles From Selected Skills.
4. Expand the original asset in the Project view to inspect its four new
   profile sub-assets. The tool copies existing settings and links them
   without replacing the root asset, IDs, or legacy fields.
5. Tools > Era of Tamers > Skills > Validate Selected Modular Profiles.
   This checks required references, not runtime implementation.
   The converter skips existing modular definitions to avoid overwriting them.

For new standalone/reusable profiles, use Assets > Create > Game > Skills.
Delivery: Direct, Projectile, Area, Movement, Beam, Summon.
Effects: Damage, Heal, Status. Multiple effect bindings per root skill.

Effect event contract for later runtime:
- Cast: a cast starts; once per successful cast.
- Hit: a delivered effect has a valid target; per target hit.
- Impact: a delivery contacts a surface/target; once per impact event.
- Tick: a persistent effect interval, per valid delivered target.
- Expire: a delivery finishes its lifetime or travels its maximum distance.
- Return: a returning projectile reaches the caster.
- Enter/Exit: a valid actor crosses a persistent area boundary.
AroundEvent recipients use the event's world position, not the caster.
Explosions will be made using Impact/Expire with around-event recipients:
radius is defined by the effect binding so direct and blast effects may differ.

Phase 1 does not change damage, cooldown, AI, skill wheel or save behavior.
Delivery, effect, target-selection and status strategies will be connected
to a shared runtime in subsequent phases.
