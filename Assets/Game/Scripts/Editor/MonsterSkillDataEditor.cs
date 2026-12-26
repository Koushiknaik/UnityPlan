#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Editor-only authoring UI. Does not execute skills or mutate runtime data on repaint.
[CustomEditor(typeof(MonsterSkillData)), CanEditMultipleObjects]
public sealed class MonsterSkillDataEditor : Editor
{
    enum Page { Skill, Delivery, Effects, Presentation, AI, Legacy }
    Page page;
    bool allProfileFields;
    bool showValidation = true;
    bool validationDirty = true;
    readonly List<Check> checks = new List<Check>();
    readonly Dictionary<UnityEngine.Object, SerializedObject> profileObjects =
        new Dictionary<UnityEngine.Object, SerializedObject>();
    readonly Dictionary<int, bool> effectOpen = new Dictionary<int, bool>();

    struct Check
    {
        public string text;
        public MessageType type;
        public Check(string text, MessageType type) { this.text = text; this.type = type; }
    }

    MonsterSkillData Skill => target as MonsterSkillData;

    static readonly string[] skillFields =
        { "skillID", "skillName", "skillIcon", "description", "skillType", "element",
          "cooldown", "maxSkillLevel", "baseUpgradeCost" };
    static readonly string[] aiFields =
        { "allowAutomaticCast", "autoSkillPriority", "autoOnlyDuringCombat",
          "autoMaxTargetHealthPercent", "autoMinimumTargets", "autoRepeatMultiplier" };

    void OnEnable()
    {
        Undo.undoRedoPerformed += OnUndo;
    }

    void OnDisable()
    {
        Undo.undoRedoPerformed -= OnUndo;
        ClearProfileCache();
    }

    void ClearProfileCache()
    {
        foreach (var entry in profileObjects) entry.Value.Dispose();
        profileObjects.Clear();
    }

    void OnUndo()
    {
        validationDirty = true;
        ClearProfileCache();
        Repaint();
    }

    public override void OnInspectorGUI()
    {
        if (targets.Length != 1)
        {
            EditorGUILayout.HelpBox("Select one skill to edit its embedded profiles. Bulk editing uses the normal Inspector.", MessageType.Info);
            DrawDefaultInspector();
            return;
        }

        serializedObject.Update();
        if (serializedObject.FindProperty("useModularRuntime") == null ||
            serializedObject.FindProperty("targetingProfile") == null ||
            serializedObject.FindProperty("deliveryProfile") == null ||
            serializedObject.FindProperty("effectProfiles") == null ||
            serializedObject.FindProperty("presentationProfile") == null)
        {
            EditorGUILayout.HelpBox("Install the Phase 1 profile fields and Phase 2 runtime switch first.", MessageType.Warning);
            DrawDefaultInspector();
            return;
        }

        bool requestCheck = false;
        DrawHeader();
        if (EditorApplication.isPlaying)
            EditorGUILayout.HelpBox("ScriptableObject edits can persist after leaving Play Mode.", MessageType.Warning);
        DrawNavigation();
        if (page != Page.Legacy && page != Page.AI)
            allProfileFields = EditorGUILayout.ToggleLeft("Show all profile fields", allProfileFields);
        EditorGUI.BeginChangeCheck();
        switch (page)
        {
            case Page.Skill: DrawSkill(); break;
            case Page.Delivery: DrawDelivery(); break;
            case Page.Effects: DrawEffects(); break;
            case Page.Presentation: DrawPresentation(); break;
            case Page.AI: DrawAI(); break;
            case Page.Legacy: DrawLegacy(); break;
        }
        bool changed = EditorGUI.EndChangeCheck();
        if (serializedObject.ApplyModifiedProperties() || changed) validationDirty = true;

        EditorGUILayout.Space(8);
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                showValidation = EditorGUILayout.Foldout(showValidation, "Validation", true);
                if (GUILayout.Button("Run checks", GUILayout.Width(105)))
                {
                    requestCheck = true;
                    showValidation = true;
                }
            }
            if (requestCheck) ValidateSkill();
            if (showValidation)
            {
                if (validationDirty)
                    EditorGUILayout.HelpBox("Run checks to validate the current settings.", MessageType.None);
                else
                    foreach (var c in checks) EditorGUILayout.HelpBox(c.text, c.type);
            }
        }
    }

    void DrawHeader()
    {
        var s = Skill;
        string title = string.IsNullOrWhiteSpace(s.skillName) ? s.name : s.skillName;
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                Texture image = s.skillIcon != null ? AssetPreview.GetAssetPreview(s.skillIcon) : null;
                if (image == null)
                    image = s.skillIcon != null ? AssetPreview.GetMiniThumbnail(s.skillIcon) : EditorGUIUtility.IconContent("ScriptableObject Icon").image;
                Rect preview = GUILayoutUtility.GetRect(52, 52, GUILayout.Width(52), GUILayout.Height(52));
                if (image != null) GUI.DrawTexture(preview, image, ScaleMode.ScaleToFit);
                using (new EditorGUILayout.VerticalScope())
                {
                    EditorGUILayout.LabelField(title, EditorStyles.largeLabel);
                    string delivery = s.deliveryProfile != null ? ObjectNames.NicifyVariableName(s.deliveryProfile.Kind.ToString()) : "Delivery not assigned";
                    int effectCount = s.effectProfiles != null ? s.effectProfiles.Length : 0;
                    EditorGUILayout.LabelField(delivery + "  |  " + effectCount + " effect" + (effectCount == 1 ? "" : "s"), EditorStyles.miniLabel);
                    Field(serializedObject, "useModularRuntime", "Use Modular Runtime");
                    if (serializedObject.ApplyModifiedProperties()) validationDirty = true;
                }
            }
            if (!s.useModularRuntime)
                EditorGUILayout.HelpBox("Legacy runtime active. Editing modular profiles does not activate them.", MessageType.Info);
            else if (s.skillType == MonsterSkillType.Passive)
                EditorGUILayout.HelpBox("Passive execution is not implemented by the modular active-skill runtimes.", MessageType.Warning);
        }
    }

    void DrawNavigation()
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            Navigate(Page.Skill, "Skill");
            Navigate(Page.Delivery, "Delivery");
            Navigate(Page.Effects, "Effects");
        }
        using (new EditorGUILayout.HorizontalScope())
        {
            Navigate(Page.Presentation, "Visuals");
            Navigate(Page.AI, "Auto AI");
            Navigate(Page.Legacy, "Legacy / Raw");
        }
        EditorGUILayout.Space(7);
    }

    void Navigate(Page value, string title)
    {
        bool isCurrent = page == value;
        if (GUILayout.Toggle(isCurrent, title, EditorStyles.miniButton) && !isCurrent)
            page = value;
    }

    static void Heading(string text)
    {
        EditorGUILayout.Space(3);
        EditorGUILayout.LabelField(text, EditorStyles.boldLabel);
    }

    static void Field(SerializedObject so, string name, string label = null)
    {
        SerializedProperty p = so.FindProperty(name);
        if (p == null) return;
        if (label == null) EditorGUILayout.PropertyField(p, true);
        else EditorGUILayout.PropertyField(p, new GUIContent(label, p.tooltip), true);
    }

    static void Fields(SerializedObject so, params string[] names)
    {
        foreach (string name in names) Field(so, name);
    }

    static bool Flag(SerializedObject so, string name)
    {
        var p = so.FindProperty(name);
        return p != null && p.boolValue;
    }

    static T Value<T>(SerializedObject so, string name) where T : struct
    {
        var p = so.FindProperty(name);
        return p == null ? default(T) : (T)Enum.ToObject(typeof(T), p.intValue);
    }

    void DrawSkill()
    {
        Heading("Identity and progression");
        Fields(serializedObject, skillFields);
        EditorGUILayout.Space(8);
        Heading("Targeting");
        DrawReference("targetingProfile", "Targeting Profile",
            typeof(SkillTargetingData), null, DrawTargeting);
        if (Skill.targetingProfile == null && Skill.deliveryProfile == null &&
            Skill.presentationProfile == null &&
            (Skill.effectProfiles == null || Skill.effectProfiles.Length == 0))
            EditorGUILayout.HelpBox("For an existing skill, select its asset and use Tools > Era of Tamers > Skills > Create Modular Profiles From Selected Skills to copy its legacy values.", MessageType.Info);
    }

    void DrawTargeting(SerializedObject so)
    {
        if (allProfileFields) { DrawAll(so); return; }
        Fields(so, "aimMode", "targetTeam", "priority", "castRange",
            "requiresLineOfSight", "includeCaster", "allowCastWithoutTarget");
        var aim = Value<SkillAimMode>(so, "aimMode");
        if (aim == SkillAimMode.GroundPoint || aim == SkillAimMode.Self)
            EditorGUILayout.HelpBox("Ground-point and Self aiming are not implemented by the current modular runtimes. For a self-centred friendly area, use Actor, Allies and Include Caster.", MessageType.Warning);
    }

    void DrawDelivery()
    {
        Heading("Delivery");
        DrawReference("deliveryProfile", "Delivery Profile", null, ShowDeliveryMenu, DrawDeliveryFields);
    }

    void DrawPresentation()
    {
        Heading("Animation, VFX and sound");
        DrawReference("presentationProfile", "Presentation Profile", typeof(SkillPresentationData),
            null, so =>
            {
                if (allProfileFields) { DrawAll(so); return; }
                Fields(so, "animationName", "castDuration", "impactProgress");
                var length = so.FindProperty("castDuration");
                var progress = so.FindProperty("impactProgress");
                if (length != null && progress != null)
                    EditorGUILayout.LabelField("Configured impact time", (length.floatValue * progress.floatValue).ToString("0.00") + " s");
                Fields(so, "castVFX", "castVFXDuration", "hitVFX", "hitVFXDuration", "expireVFX");
                Fields(so, "castSound", "hitSound", "expireSound");
            });
        EditorGUILayout.HelpBox("The companion's existing animation logic may use the actual animation length for its cast timer. Movement skills use the configured duration.", MessageType.None);
    }

    void DrawAI()
    {
        Heading("Automatic skill selection");
        if (serializedObject.FindProperty("allowAutomaticCast") == null)
        {
            EditorGUILayout.HelpBox("Add the Phase 7 automatic skill fields to MonsterSkillData first.", MessageType.Warning);
            return;
        }
        Field(serializedObject, "allowAutomaticCast");
        using (new EditorGUI.DisabledScope(!Flag(serializedObject, "allowAutomaticCast")))
            Fields(serializedObject, "autoSkillPriority", "autoOnlyDuringCombat",
                "autoMaxTargetHealthPercent", "autoMinimumTargets", "autoRepeatMultiplier");
        EditorGUILayout.HelpBox("Priority scales the AI score. Minimum targets is an estimated group size. Max target health is checked for the selected target. Manual skill commands do not use these selection settings.", MessageType.Info);
        if (Skill.targetingProfile != null && Skill.targetingProfile.targetTeam == SkillTargetTeam.Allies)
            EditorGUILayout.HelpBox("For healing or shielding a wounded ally, consider Lowest Health Percent on the targeting profile.", MessageType.None);
    }

    void DrawLegacy()
    {
        Heading("Legacy skill settings");
        EditorGUILayout.HelpBox("All main-asset serialized properties remain editable here, including fields added by your other systems. Modular runtime uses the assigned profiles for supported delivery settings.", MessageType.Info);
        DrawPropertiesExcluding(serializedObject, "m_Script");
    }

    void DrawReference(string path, string title, Type simpleType, Action<string> menu,
        Action<SerializedObject> draw)
    {
        var property = serializedObject.FindProperty(path);
        if (property == null) return;
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.PropertyField(property, new GUIContent(title));
            var profile = property.objectReferenceValue as ScriptableObject;
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(!CanEmbed()))
                {
                    if (GUILayout.Button(profile == null ? "Create" : "New...", GUILayout.MinWidth(45)))
                    {
                        Commit();
                        if (menu != null) menu(path);
                        else if (simpleType != null)
                        {
                            CreateProfile(path, simpleType, null);
                            GUIUtility.ExitGUI();
                        }
                    }
                    using (new EditorGUI.DisabledScope(profile == null))
                        if (GUILayout.Button(new GUIContent("Private copy", "Create an independent copy embedded in this skill.")))
                        {
                            Commit();
                            CreateProfile(path, null, profile);
                            GUIUtility.ExitGUI();
                        }
                }
                using (new EditorGUI.DisabledScope(profile == null))
                    if (GUILayout.Button("Ping", GUILayout.Width(45)))
                        EditorGUIUtility.PingObject(profile);
            }
            if (profile == null)
            {
                EditorGUILayout.LabelField("Assign an existing profile or create one inside this skill.", EditorStyles.wordWrappedMiniLabel);
                return;
            }
            if (AssetDatabase.GetAssetPath(profile) != AssetDatabase.GetAssetPath(Skill))
                EditorGUILayout.HelpBox("External profile: inline edits affect every skill that references it. Make a private copy to edit independently.", MessageType.Warning);
            DrawInline(profile, draw);
        }
    }

    bool CanEmbed()
    {
        string path = AssetDatabase.GetAssetPath(Skill);
        return Skill != null && !EditorApplication.isPlayingOrWillChangePlaymode &&
            !string.IsNullOrEmpty(path) && path.StartsWith("Assets/", StringComparison.Ordinal) &&
            AssetDatabase.IsMainAsset(Skill) &&
            AssetDatabase.IsOpenForEdit(Skill);
    }

    void Commit()
    {
        if (serializedObject.ApplyModifiedProperties()) validationDirty = true;
    }

    void DrawInline(ScriptableObject profile, Action<SerializedObject> draw)
    {
        if (!profileObjects.TryGetValue(profile, out var so))
        {
            so = new SerializedObject(profile);
            profileObjects[profile] = so;
        }
        so.Update();
        using (new EditorGUI.DisabledScope(!AssetDatabase.IsOpenForEdit(profile)))
            draw(so);
        if (so.ApplyModifiedProperties()) validationDirty = true;
    }

    static void DrawAll(SerializedObject so)
    {
        var p = so.GetIterator();
        bool enter = true;
        while (p.NextVisible(enter))
        {
            enter = false;
            if (p.propertyPath != "m_Script") EditorGUILayout.PropertyField(p, true);
        }
    }

    void ShowDeliveryMenu(string path)
    {
        var menu = new GenericMenu();
        AddMenu(menu, "Direct / stationary", path, typeof(DirectSkillDeliveryData));
        AddMenu(menu, "Projectile", path, typeof(ProjectileSkillDeliveryData));
        AddMenu(menu, "Area", path, typeof(AreaSkillDeliveryData));
        AddMenu(menu, "Movement", path, typeof(MovementSkillDeliveryData));
        AddMenu(menu, "Beam", path, typeof(BeamSkillDeliveryData));
        AddMenu(menu, "Summon", path, typeof(SummonSkillDeliveryData));
        menu.ShowAsContext();
    }

    void ShowEffectMenu(string path)
    {
        var menu = new GenericMenu();
        AddMenu(menu, "Damage", path, typeof(DamageSkillEffectData));
        AddMenu(menu, "Heal", path, typeof(HealSkillEffectData));
        AddMenu(menu, "Status", path, typeof(StatusSkillEffectData));
        AddMenu(menu, "Spawn Area", path, typeof(SpawnAreaSkillEffectData));
        menu.ShowAsContext();
    }

    void AddMenu(GenericMenu menu, string title, string propertyPath, Type type)
    {
        menu.AddItem(new GUIContent(title), false, () => CreateProfile(propertyPath, type, null));
    }

    // Add a new subasset; previous references are never destroyed or overwritten.
    // The reference itself is serialized with Undo support. Unreferenced subassets
    // are intentionally retained, including after an undo.
    void CreateProfile(string propertyPath, Type type, ScriptableObject clone)
    {
        if (this == null || !CanEmbed()) return;
        var owner = Skill;
        using (var so = new SerializedObject(owner))
        {
            var slot = so.FindProperty(propertyPath);
            if (slot == null || slot.propertyType != SerializedPropertyType.ObjectReference) return;
            if (clone == null && slot.objectReferenceValue != null &&
                !EditorUtility.DisplayDialog("Create replacement profile",
                    "The old profile will remain saved. The skill will reference the new profile instead.",
                    "Create", "Cancel")) return;
            var asset = clone != null ? Instantiate(clone) : ScriptableObject.CreateInstance(type);
            asset.hideFlags = HideFlags.None;
            asset.name = owner.name + " - " + ObjectNames.NicifyVariableName(asset.GetType().Name.Replace("Skill", "").Replace("Data", ""));
            if (clone == null) SeedDefaults(owner, asset);
            AssetDatabase.AddObjectToAsset(asset, owner);
            EditorUtility.SetDirty(asset);
            slot.objectReferenceValue = asset;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(owner);
            AssetDatabase.SaveAssetIfDirty(owner);
        }
        ClearProfileCache();
        validationDirty = true;
        serializedObject.Update();
        Repaint();
        // Immediate GUI-button callers exit their GUI pass. Menu callbacks just repaint.
    }

    static void SeedDefaults(MonsterSkillData owner, ScriptableObject asset)
    {
        if (asset is SkillTargetingData t)
        {
            t.castRange = Mathf.Max(0.1f, owner.attackRange);
            if (owner.skillEffect == MonsterSkillEffect.Heal || owner.skillEffect == MonsterSkillEffect.Buff ||
                owner.skillEffect == MonsterSkillEffect.Shield)
            {
                t.targetTeam = SkillTargetTeam.Allies;
                t.priority = SkillTargetPriority.LowestHealthPercent;
                t.includeCaster = true;
                t.allowCastWithoutTarget = false;
            }
        }
        else if (asset is SkillPresentationData v)
        {
            v.animationName = owner.animationName;
            v.castDuration = owner.castDuration;
            v.impactProgress = owner.impactProgress;
            v.castVFX = owner.skillVFX;
            v.castVFXDuration = owner.effectDuration;
            v.hitVFX = owner.hitVFX;
            v.hitVFXDuration = owner.hitEffectDuration;
        }
        else if (asset is ProjectileSkillDeliveryData p)
        {
            p.projectilePrefab = owner.projectilePrefab;
            p.speed = Mathf.Max(0.01f, owner.projectileSpeed);
            p.travelDistance = Mathf.Max(0.1f, owner.projectileTravelDistance);
        }
        else if (asset is AreaSkillDeliveryData a)
            a.radius = Mathf.Max(0.1f, owner.areaRadius);
        else if (asset is MovementSkillDeliveryData m)
        {
            m.distance = Mathf.Max(0.1f, owner.lungeDistance);
            m.stopDistance = Mathf.Max(0f, owner.lungeStopDistance);
        }
        else if (asset is DamageSkillEffectData d)
        {
            d.baseAmount = owner.basePowerPercent;
            d.amountPerLevel = owner.powerIncreasePerLevel;
            d.element = owner.element;
        }
        else if (asset is SpawnAreaSkillEffectData zone)
        {
            if (owner.targetingProfile != null)
                zone.targetTeam = owner.targetingProfile.targetTeam == SkillTargetTeam.Allies
                    ? SpawnAreaTargetTeam.Allies : SpawnAreaTargetTeam.Enemies;
            zone.includeCaster = zone.targetTeam == SpawnAreaTargetTeam.Allies;
        }
        else if (asset is HealSkillEffectData h)
        {
            using (var legacy = new SerializedObject(owner))
            {
                h.baseAmount = FloatOr(legacy, "healBasePercent", h.baseAmount);
                h.amountPerLevel = FloatOr(legacy, "healPercentPerLevel", h.amountPerLevel);
                h.autoHealThresholdPercent = FloatOr(legacy, "autoHealThresholdPercent", h.autoHealThresholdPercent);
            }
        }
    }

    static float FloatOr(SerializedObject obj, string name, float fallback)
    {
        var p = obj.FindProperty(name);
        return p != null && p.propertyType == SerializedPropertyType.Float ? p.floatValue : fallback;
    }

    void DrawDeliveryFields(SerializedObject so)
    {
        if (allProfileFields) { DrawAll(so); return; }
        var profile = so.targetObject;
        if (profile is DirectSkillDeliveryData)
            EditorGUILayout.LabelField("Direct hit on the selected target. Set range, effects and visuals in their tabs.", EditorStyles.wordWrappedMiniLabel);
        else if (profile is ProjectileSkillDeliveryData)
        {
            Fields(so, "projectilePrefab", "speed", "travelDistance", "hitRadius", "spawnOffset", "rotateTowardsDirection", "spriteFacesRight");
            if (FloatOr(so, "hitRadius", 0f) == 0f)
                EditorGUILayout.LabelField("Zero uses the modular runtime fallback radius of 0.15 world units.", EditorStyles.wordWrappedMiniLabel);
            Field(so, "trajectory");
            var path = Value<SkillProjectileTrajectory>(so, "trajectory");
            if (path == SkillProjectileTrajectory.Homing) Field(so, "turnSpeed");
            if (path == SkillProjectileTrajectory.Returning) Field(so, "returnSpeedMultiplier");
            if (path == SkillProjectileTrajectory.Arc)
            {
                Field(so, "arcHeight");
                EditorGUILayout.HelpBox("Arc is reserved for future runtime work.", MessageType.Warning);
            }
            Field(so, "projectileCount");
            if (so.FindProperty("projectileCount").intValue > 1) Field(so, "spreadAngle");
            Fields(so, "hitPolicy", "stopOnObstacles", "obstacleLayers");
            var policy = Value<SkillProjectileHitPolicy>(so, "hitPolicy");
            Fields(so, "maxDistinctTargets", "maxHitsPerTarget", "perTargetHitInterval");
            if (policy == SkillProjectileHitPolicy.Ricochet || policy == SkillProjectileHitPolicy.Chain)
                Field(so, "maxRedirects");
            if (policy == SkillProjectileHitPolicy.Chain) Field(so, "redirectRange");
            if (policy != SkillProjectileHitPolicy.StopOnFirstHit &&
                so.FindProperty("maxDistinctTargets").intValue == 1)
                EditorGUILayout.HelpBox("Max Distinct Targets is 1. Increase it, or use 0 for unlimited, to hit additional actors.", MessageType.Info);
        }
        else if (profile is AreaSkillDeliveryData)
        {
            Fields(so, "shape", "origin");
            var shape = Value<SkillAreaShape>(so, "shape");
            bool linear = shape == SkillAreaShape.Line || shape == SkillAreaShape.Box;
            if (linear) Fields(so, "length", "width");
            else
            {
                Field(so, "radius");
                if (shape == SkillAreaShape.Ring) Field(so, "innerRadius");
                if (shape == SkillAreaShape.Cone) Field(so, "coneAngle");
            }
            Fields(so, "activation", "delay");
            var activation = Value<SkillAreaActivation>(so, "activation");
            if (activation != SkillAreaActivation.Instant)
            {
                Field(so, "duration");
                if (activation == SkillAreaActivation.Repeated) Field(so, "tickInterval");
                Field(so, "followOrigin");
                if (!linear)
                {
                    Field(so, "expandOverTime");
                    if (Flag(so, "expandOverTime")) Field(so, "startRadius");
                }
            }
            else if (FloatOr(so, "delay", 0f) > 0f) Field(so, "followOrigin");
            Fields(so, "maxTargets", "requireClearPath", "obstacleLayers");
        }
        else if (profile is MovementSkillDeliveryData)
        {
            Fields(so, "pattern", "distance", "hitRadius");
            var pattern = Value<SkillMovementPattern>(so, "pattern");
            if (pattern != SkillMovementPattern.DashThrough) Field(so, "stopDistance");
            if (pattern == SkillMovementPattern.Leap)
            {
                Field(so, "leapHeight");
                EditorGUILayout.HelpBox("Assign Leap Visual on the monster controller for sprite-only jumping.", MessageType.None);
            }
            Field(so, "stopOnObstacles");
            if (Flag(so, "stopOnObstacles")) Field(so, "obstacleLayers");
        }
        else if (profile is BeamSkillDeliveryData)
            Fields(so, "linePrefab", "range", "width", "duration", "tickInterval",
                "trackTarget", "pierceTargets", "stopOnObstacles", "obstacleLayers");
        else if (profile is SummonSkillDeliveryData)
        {
            Fields(so, "summonedPrefab", "count", "spawnRadius", "lifetime",
                "pulseRange", "pulseInterval", "obstacleLayers");
            EditorGUILayout.HelpBox("Use a visual-only prefab. Temporary summons do not use monster controllers, health or physics components.", MessageType.Info);
        }
        else DrawAll(so);
    }

    void DrawEffects()
    {
        Heading("Effect bindings");
        var list = serializedObject.FindProperty("effectProfiles");
        if (list == null || !list.isArray) return;
        EditorGUILayout.LabelField("Delivery controls when a skill reaches targets. Each effect controls what happens to them.", EditorStyles.wordWrappedMiniLabel);
        if (Skill.deliveryProfile is BeamSkillDeliveryData || Skill.deliveryProfile is SummonSkillDeliveryData)
            EditorGUILayout.HelpBox("Hit runs once per target per cast. Tick runs at each pulse.", MessageType.None);
        for (int i = 0; i < list.arraySize; i++)
        {
            var row = list.GetArrayElementAtIndex(i);
            var effect = row.FindPropertyRelative("effect");
            if (effect == null) continue;
            var assigned = effect.objectReferenceValue as SkillEffectData;
            string label = assigned != null ? ObjectNames.NicifyVariableName(assigned.GetType().Name.Replace("SkillEffectData", "")) : "Unassigned effect";
            if (assigned is StatusSkillEffectData status) label = ObjectNames.NicifyVariableName(status.kind.ToString());
            bool opened = !effectOpen.TryGetValue(i, out bool old) || old;
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    effectOpen[i] = EditorGUILayout.Foldout(opened, (i+1) + ". " + label, true);
                    using (new EditorGUI.DisabledScope(i == 0))
                        if (GUILayout.Button("Up", EditorStyles.miniButton, GUILayout.Width(32)))
                        { MoveEffect(list, i, i-1); return; }
                    using (new EditorGUI.DisabledScope(i == list.arraySize-1))
                        if (GUILayout.Button("Down", EditorStyles.miniButton, GUILayout.Width(44)))
                        { MoveEffect(list, i, i+1); return; }
                    if (GUILayout.Button("Remove", EditorStyles.miniButton, GUILayout.Width(64)))
                    {
                        list.DeleteArrayElementAtIndex(i);
                        Commit();
                        effectOpen.Clear();
                        validationDirty = true;
                        return;
                    }
                }
                if (!effectOpen[i]) continue;
                var trigger = row.FindPropertyRelative("trigger");
                var recipient = row.FindPropertyRelative("recipient");
                EditorGUILayout.PropertyField(trigger);
                EditorGUILayout.PropertyField(recipient);
                var r = (SkillEffectRecipient)recipient.intValue;
                if (r == SkillEffectRecipient.EnemiesAroundEvent || r == SkillEffectRecipient.AlliesAroundEvent ||
                    r == SkillEffectRecipient.EnemiesAroundCaster || r == SkillEffectRecipient.AlliesAroundCaster)
                {
                    EditorGUILayout.PropertyField(row.FindPropertyRelative("radius"));
                    EditorGUILayout.PropertyField(row.FindPropertyRelative("includeCaster"));
                }
                DrawReference(effect.propertyPath, "Effect Asset", null, ShowEffectMenu, DrawEffectFields);
            }
        }

        if (GUILayout.Button("+ Add effect binding", GUILayout.Height(25)))
        {
            int index = list.arraySize;
            list.InsertArrayElementAtIndex(index);
            var row = list.GetArrayElementAtIndex(index);
            row.FindPropertyRelative("effect").objectReferenceValue = null;
            SkillEffectTrigger trigger = SkillEffectTrigger.Hit;
            if (Skill.deliveryProfile is BeamSkillDeliveryData || Skill.deliveryProfile is SummonSkillDeliveryData)
                trigger = SkillEffectTrigger.Tick;
            else if (Skill.deliveryProfile is AreaSkillDeliveryData area)
            {
                if (area.activation == SkillAreaActivation.Repeated) trigger = SkillEffectTrigger.Tick;
                if (area.activation == SkillAreaActivation.OnEnter) trigger = SkillEffectTrigger.Enter;
            }
            row.FindPropertyRelative("trigger").intValue = (int)trigger;
            row.FindPropertyRelative("recipient").intValue = (int)SkillEffectRecipient.DeliveryTarget;
            row.FindPropertyRelative("radius").floatValue = 2f;
            row.FindPropertyRelative("includeCaster").boolValue = true;
            effectOpen[index] = true;
            Commit();
            validationDirty = true;
        }
    }

    void MoveEffect(SerializedProperty list, int from, int to)
    {
        list.MoveArrayElement(from, to);
        Commit();
        effectOpen.Clear();
        validationDirty = true;
    }

    void DrawEffectFields(SerializedObject so)
    {
        if (allProfileFields) { DrawAll(so); return; }
        if (so.targetObject is DamageSkillEffectData)
        {
            Fields(so, "scale", "baseAmount", "amountPerLevel", "canCrit", "useSkillElement");
            if (!Flag(so, "useSkillElement")) Field(so, "element");
            Field(so, "ignoreDefense");
            if (Flag(so, "ignoreDefense"))
                EditorGUILayout.HelpBox("True damage is not implemented by the current damage pipeline.", MessageType.Warning);
        }
        else if (so.targetObject is HealSkillEffectData)
            Fields(so, "scale", "baseAmount", "amountPerLevel", "autoHealThresholdPercent");
        else if (so.targetObject is SpawnAreaSkillEffectData area)
            DrawSpawnAreaFields(so, area);
        else if (so.targetObject is StatusSkillEffectData)
        {
            Fields(so, "statusID", "kind");
            var kind = Value<SkillStatusKind>(so, "kind");
            bool instant = kind == SkillStatusKind.Cleanse;
            bool binary = kind == SkillStatusKind.Stun || kind == SkillStatusKind.Root ||
                kind == SkillStatusKind.Silence || kind == SkillStatusKind.Invulnerability ||
                instant || kind == SkillStatusKind.Taunt;
            if (!binary) Fields(so, "magnitude", "magnitudePerLevel");
            if (!instant)
            {
                Field(so, "duration");
                if (kind == SkillStatusKind.Poison || kind == SkillStatusKind.Burn ||
                    kind == SkillStatusKind.Regeneration) Field(so, "tickInterval");
                Field(so, "stackRule");
                if (Value<SkillStatusStackRule>(so, "stackRule") == SkillStatusStackRule.Stack)
                    Field(so, "maxStacks");
            }
            Fields(so, "statusIcon", "persistentVFX");
            if (kind == SkillStatusKind.Knockback || kind == SkillStatusKind.Pull || kind == SkillStatusKind.Taunt)
                EditorGUILayout.HelpBox("This status is reserved for later implementation.", MessageType.Warning);
            if (kind == SkillStatusKind.Poison || kind == SkillStatusKind.Burn ||
                kind == SkillStatusKind.Regeneration || kind == SkillStatusKind.Shield)
                EditorGUILayout.LabelField("Magnitude is in HP. Use a positive amount.", EditorStyles.wordWrappedMiniLabel);
            else if (!binary)
                EditorGUILayout.LabelField("Positive and negative magnitudes modify the stat as percentages. Critical Chance uses percentage points.", EditorStyles.wordWrappedMiniLabel);
        }
        else DrawAll(so);
    }

    void DrawSpawnAreaFields(SerializedObject so, SpawnAreaSkillEffectData area)
    {
        EditorGUILayout.HelpBox("Spawns a fixed zone at a projectile Hit, Impact or Expire event. Set the outer recipient to Delivery Target; the zone decides which actors receive each pulse.", MessageType.Info);
        Heading("Zone targeting");
        Fields(so,"targetTeam","includeCaster","maxTargetsPerPulse");
        Heading("Area and timing");
        Fields(so,"radius","duration","tickInterval","pulseImmediately","maxActiveAreasPerCaster");
        Field(so,"requireClearPath");
        if (Flag(so,"requireClearPath")) Field(so,"obstacleLayers");
        Heading("Pulse effects");
        // Existing references can be assigned from the project. Fresh payloads
        // can also be embedded in the current skill without affecting other skills.
        var payloads=so.FindProperty("pulseEffects");
        if(payloads!=null)
        {
            EditorGUILayout.PropertyField(payloads,true);
            for(int i=0;i<payloads.arraySize;i++)
            {
                var payload=payloads.GetArrayElementAtIndex(i).objectReferenceValue as SkillEffectData;
                if(payload==null) continue;
                if(!(payload is HealSkillEffectData) && !(payload is DamageSkillEffectData) &&
                    !(payload is StatusSkillEffectData))
                {
                    EditorGUILayout.HelpBox("Nested Spawn Area or unsupported pulse effect.",MessageType.Error);
                    continue;
                }
                using(new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    EditorGUILayout.LabelField("Pulse "+(i+1)+" — "+payload.name,EditorStyles.boldLabel);
                    if(AssetDatabase.GetAssetPath(payload)==AssetDatabase.GetAssetPath(Skill))
                        DrawInline(payload,DrawEffectFields);
                    else
                    {
                        EditorGUILayout.HelpBox("Shared pulse profile. Edit it in its own Inspector or create a private payload below.",MessageType.Info);
                        if(GUILayout.Button("Ping pulse effect",EditorStyles.miniButton)) EditorGUIUtility.PingObject(payload);
                    }
                }
            }
            bool canCreate=CanEmbed() && AssetDatabase.GetAssetPath(area)==AssetDatabase.GetAssetPath(Skill);
            using(new EditorGUI.DisabledScope(!canCreate))
            using(new EditorGUILayout.HorizontalScope())
            {
                if(GUILayout.Button("+ Heal",EditorStyles.miniButton)) { CreateAreaPayload(so,typeof(HealSkillEffectData)); GUIUtility.ExitGUI(); }
                if(GUILayout.Button("+ Damage",EditorStyles.miniButton)) { CreateAreaPayload(so,typeof(DamageSkillEffectData)); GUIUtility.ExitGUI(); }
                if(GUILayout.Button("+ Status",EditorStyles.miniButton)) { CreateAreaPayload(so,typeof(StatusSkillEffectData)); GUIUtility.ExitGUI(); }
            }
            if(!canCreate) EditorGUILayout.LabelField("Make a private area profile to create embedded pulse effects.",EditorStyles.wordWrappedMiniLabel);
        }
        Heading("Persistent visual");
        Fields(so,"zoneVFX","visualOffset","expireVFX","expireVFXDuration");
        EditorGUILayout.LabelField("Use a visual-only prefab sized for the radius. The area is destroyed when it expires or its caster is recalled or dies. Applied statuses retain their own durations.",EditorStyles.wordWrappedMiniLabel);
    }

    void CreateAreaPayload(SerializedObject so, Type type)
    {
        if(!CanEmbed() || !(so.targetObject is SpawnAreaSkillEffectData area) ||
            AssetDatabase.GetAssetPath(area)!=AssetDatabase.GetAssetPath(Skill)) return;
        so.ApplyModifiedProperties();
        Commit();
        var payload=ScriptableObject.CreateInstance(type) as SkillEffectData;
        if(payload==null) return;
        payload.name=Skill.name+" - Area "+ObjectNames.NicifyVariableName(type.Name.Replace("SkillEffectData",""));
        if(payload is HealSkillEffectData heal)
        {
            heal.scale=SkillHealScale.CasterMaxHealthPercent;
            heal.baseAmount=5;
            heal.amountPerLevel=1;
            heal.autoHealThresholdPercent=60;
        }
        else if(payload is DamageSkillEffectData damage)
        {
            damage.scale=SkillDamageScale.CasterAttackPercent;
            damage.baseAmount=25;
            damage.amountPerLevel=5;
            damage.canCrit=false;
        }
        else if(payload is StatusSkillEffectData status)
        {
            status.kind=area.targetTeam==SpawnAreaTargetTeam.Allies ? SkillStatusKind.Defense : SkillStatusKind.MoveSpeed;
            status.magnitude=area.targetTeam==SpawnAreaTargetTeam.Allies ? 15 : -25;
            status.magnitudePerLevel=0;
            status.duration=1.25f;
            status.stackRule=SkillStatusStackRule.RefreshDuration;
        }
        AssetDatabase.AddObjectToAsset(payload,Skill);
        EditorUtility.SetDirty(payload);
        so.Update();
        var values=so.FindProperty("pulseEffects");
        int index=values.arraySize;
        values.arraySize=index+1;
        values.GetArrayElementAtIndex(index).objectReferenceValue=payload;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(area);
        EditorUtility.SetDirty(Skill);
        AssetDatabase.SaveAssetIfDirty(Skill);
        ClearProfileCache();
        validationDirty=true;
        Repaint();
    }

    void Error(string text) => checks.Add(new Check(text, MessageType.Error));
    void Warn(string text) => checks.Add(new Check(text, MessageType.Warning));

    void RequireField(Object profile, string property, string phase)
    {
        using (var so = new SerializedObject(profile))
            if (so.FindProperty(property) == null)
                Error(profile.GetType().Name + ": missing " + property + ". Apply " + phase + " fields.");
    }

    int Mask(Object profile)
    {
        using (var so = new SerializedObject(profile))
            return so.FindProperty("obstacleLayers")?.intValue ?? 0;
    }

    void ValidateSkill()
    {
        checks.Clear();
        validationDirty = false;
        var s = Skill;
        if (string.IsNullOrWhiteSpace(s.skillID)) Error("Skill ID is empty. Use a unique, stable ID.");
        else
        {
            foreach (string guid in AssetDatabase.FindAssets("t:MonsterSkillData", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var other = AssetDatabase.LoadAssetAtPath<MonsterSkillData>(path);
                if (other != null && other != s && other.skillID == s.skillID)
                    Error("Duplicate skill ID in " + path);
            }
        }
        if (string.IsNullOrWhiteSpace(s.skillName)) Warn("Skill name is empty.");
        if (s.skillIcon == null) Warn("No skill icon assigned.");
        if (s.skillType != MonsterSkillType.Active) Error("Modular passive skills do not have an execution runtime yet.");
        if (s.cooldown < 0f || s.maxSkillLevel < 1) Error("Cooldown must be non-negative and max skill level must be at least 1.");
        if (s.targetingProfile == null) Error("Missing targeting profile.");
        if (s.deliveryProfile == null) Error("Missing delivery profile.");
        if (s.presentationProfile == null) Error("Missing presentation profile.");
        if (s.effectProfiles == null || s.effectProfiles.Length == 0) Error("Add at least one effect binding.");
        var targeting = s.targetingProfile;
        var delivery = s.deliveryProfile;
        if (targeting != null)
        {
            if (targeting.aimMode == SkillAimMode.Self || targeting.aimMode == SkillAimMode.GroundPoint ||
                targeting.targetTeam == SkillTargetTeam.SelfOnly)
                Error("This aim mode or target team is not supported by the current modular runtimes.");
            if (!(delivery is ProjectileSkillDeliveryData) && targeting.castRange <= 0f &&
                !(delivery is AreaSkillDeliveryData))
                Error("Set a positive cast range.");
            if (delivery != null && !(delivery is ProjectileSkillDeliveryData) &&
                targeting.aimMode != SkillAimMode.Actor)
                Error("This delivery requires Actor aiming.");
            if (delivery != null && !(delivery is ProjectileSkillDeliveryData) &&
                targeting.priority != SkillTargetPriority.CurrentTarget &&
                targeting.priority != SkillTargetPriority.Nearest &&
                targeting.priority != SkillTargetPriority.LowestHealthPercent &&
                targeting.priority != SkillTargetPriority.HighestHealthPercent)
                Error("This delivery does not support the selected target priority.");
        }
        if (delivery is ProjectileSkillDeliveryData p)
        {
            RequireField(p,"obstacleLayers","Phase 2");
            RequireField(p,"rotateTowardsDirection","Phase 2");
            if (p.projectilePrefab == null) Error("Projectile prefab is missing.");
            if (p.speed <= 0f || p.travelDistance <= 0f || p.projectileCount < 1 || p.projectileCount > 16)
                Error("Projectile speed and distance must be positive. Projectile count must be 1–16.");
            if (p.trajectory == SkillProjectileTrajectory.Arc) Error("Arc projectiles are not implemented.");
            if (p.stopOnObstacles && Mask(p) == 0) Warn("Obstacle layers are empty. Projectile wall collision will not work.");
            if (targeting != null && targeting.castRange > p.travelDistance)
                Warn("Cast range exceeds projectile travel distance. The runtime limits it to travel distance.");
        }
        else if (delivery is AreaSkillDeliveryData a)
        {
            RequireField(a,"obstacleLayers","Phase 3");
            bool linear = a.shape == SkillAreaShape.Line || a.shape == SkillAreaShape.Box;
            if (linear ? a.length <= 0f || a.width <= 0f : a.radius <= 0f)
                Error("Area dimensions must be positive.");
            if (a.origin == SkillAreaOrigin.GroundPoint) Error("Ground-point area origin is not implemented.");
            if (a.shape == SkillAreaShape.Ring && a.innerRadius >= a.radius) Error("Ring inner radius must be smaller than radius.");
            if (a.activation != SkillAreaActivation.Instant && a.duration <= 0f)
                Error("Repeated and On Enter areas require positive duration.");
            if (a.expandOverTime && (linear || a.activation == SkillAreaActivation.Instant || a.startRadius > a.radius))
                Error("Expansion requires a timed, radial area with start radius at most its final radius.");
            if (a.requireClearPath && Mask(a) == 0) Warn("Area obstacle layers are empty.");
        }
        else if (delivery is MovementSkillDeliveryData m)
        {
            RequireField(m,"obstacleLayers","Phase 4");
            if (m.distance <= 0f || m.hitRadius <= 0f) Error("Movement distance and hit radius must be positive.");
            if (m.stopOnObstacles && Mask(m) == 0) Error("Movement obstacle layers are required when obstacle stopping is enabled.");
            if (targeting != null && targeting.targetTeam != SkillTargetTeam.Enemies)
                Error("Movement skills currently target enemies only.");
        }
        else if (delivery is DirectSkillDeliveryData && targeting != null &&
            targeting.targetTeam != SkillTargetTeam.Enemies)
            Error("Direct skills currently target enemies only. Use an ally area or projectile for support.");
        else if (delivery is BeamSkillDeliveryData b)
        {
            RequireField(b,"linePrefab","Phase 6");
            RequireField(b,"obstacleLayers","Phase 6");
            using (var so = new SerializedObject(b))
                if (so.FindProperty("linePrefab")?.objectReferenceValue == null)
                    Error("Assign a LineRenderer prefab.");
            if ((b.stopOnObstacles || (targeting != null && targeting.requiresLineOfSight)) && Mask(b) == 0)
                Error("Beam obstacle layers are required when obstacle or line-of-sight checks are enabled.");
            if (b.range <= 0f || b.width <= 0f || b.duration <= 0f || b.tickInterval < 0.05f)
                Error("Beam dimensions and duration must be positive, and tick interval at least 0.05 s.");
        }
        else if (delivery is SummonSkillDeliveryData summ)
        {
            RequireField(summ,"pulseRange","Phase 6");
            RequireField(summ,"pulseInterval","Phase 6");
            RequireField(summ,"obstacleLayers","Phase 6");
            if (summ.summonedPrefab == null) Error("Assign a visual-only summoned prefab.");
            if (summ.count < 1 || summ.count > 8 || summ.lifetime <= 0f)
                Error("Summon count must be 1–8 and lifetime positive.");
            if (summ.count > 1 && summ.spawnRadius <= 0f)
                Error("Multiple summons require a positive spawn radius.");
            if (Mask(summ) == 0) Error("Summon obstacle layers are required.");
            using (var so = new SerializedObject(summ))
                if (FloatOr(so,"pulseRange",0) <= 0f || FloatOr(so,"pulseInterval",0) < 0.05f)
                    Error("Summon pulse range must be positive and pulse interval at least 0.05 s.");
            if (summ.summonedPrefab != null &&
                (summ.summonedPrefab.GetComponentInChildren<Collider2D>(true) != null ||
                 summ.summonedPrefab.GetComponentInChildren<Rigidbody2D>(true) != null))
                Error("Temporary summon prefab must not contain Collider2D or Rigidbody2D.");
        }
        if (s.effectProfiles != null)
            for (int i=0;i<s.effectProfiles.Length;i++) ValidateEffect(s, i);

        using (var so = new SerializedObject(s))
        {
            foreach (var field in aiFields)
                if (so.FindProperty(field) == null) { Warn("Phase 7 auto skill fields are missing."); break; }
        }

        // Run actual runtime configuration validation on a temporary copy with
        // the opt-in enabled. Never flip the saved asset's runtime switch.
        if (delivery != null && targeting != null && s.presentationProfile != null &&
            s.effectProfiles != null && s.effectProfiles.Length > 0)
        {
            var clone = Instantiate(s);
            clone.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                clone.useModularRuntime = true;
                if (!ModularProjectileRuntime.IsConfigurationSupported(clone))
                    Error("The installed modular runtime rejected this configuration. Check the messages above and confirm Phases 2–7 are integrated.");
            }
            catch (Exception ex) { Error("Runtime validation raised " + ex.GetType().Name + ": " + ex.Message); }
            finally { DestroyImmediate(clone); }
        }

        bool failed = checks.Exists(c => c.type == MessageType.Error);
        if (!failed) checks.Insert(0, new Check("Configuration checks passed. Play-mode testing is still required.", MessageType.Info));
        if (!s.useModularRuntime) Warn("Modular runtime is currently disabled; existing legacy behaviour is preserved.");
    }

    void ValidateEffect(MonsterSkillData s, int index)
    {
        var b = s.effectProfiles[index];
        string prefix = "Effect " + (index+1) + ": ";
        if (b == null || b.effect == null)
        { Error(prefix + "assign an effect asset."); return; }
        if (b.effect is SpawnAreaSkillEffectData zone)
        {
            if(!zone.TryValidate(out string error)) Error(prefix+error);
            if(!SpawnAreaSkillEffectData.IsBindingSupported(s,b))
                Error(prefix+"Spawn Area requires Projectile delivery, Hit / Impact / Expire trigger, and Delivery Target recipient.");
            if(b.trigger==SkillEffectTrigger.Expire)
                Warn(prefix+"Expire runs at maximum projectile range, not on every hit. Use Hit to spawn on a valid actor or Impact to include wall hits.");
            if(s.targetingProfile!=null && s.targetingProfile.targetTeam==SkillTargetTeam.Allies &&
                zone.targetTeam==SpawnAreaTargetTeam.Enemies)
                Warn(prefix+"Ally-aimed projectiles need a useful friendly effect to find a support target.");
            return;
        }
        if (b.effect is DamageSkillEffectData d && d.ignoreDefense) Error(prefix + "ignore defense is not implemented.");
        if (b.effect is StatusSkillEffectData status)
        {
            if (status.kind == SkillStatusKind.Knockback || status.kind == SkillStatusKind.Pull ||
                status.kind == SkillStatusKind.Taunt) Error(prefix + "status kind is not implemented.");
            if (status.kind != SkillStatusKind.Cleanse && status.duration <= 0f)
                Error(prefix + "status duration must be positive.");
            if ((status.kind == SkillStatusKind.Poison || status.kind == SkillStatusKind.Burn ||
                status.kind == SkillStatusKind.Regeneration || status.kind == SkillStatusKind.Shield) &&
                status.magnitude <= 0f) Warn(prefix + "this status expects a positive HP magnitude.");
        }
        if (s.deliveryProfile is ProjectileSkillDeliveryData p)
        {
            if (b.trigger == SkillEffectTrigger.Tick || b.trigger == SkillEffectTrigger.Enter ||
                b.trigger == SkillEffectTrigger.Exit) Error(prefix + "projectiles do not support this trigger.");
            if (b.trigger == SkillEffectTrigger.Return && p.trajectory != SkillProjectileTrajectory.Returning)
                Error(prefix + "Return requires Returning trajectory.");
            bool friendly = b.effect is HealSkillEffectData ||
                (b.effect is StatusSkillEffectData factionStatus && CombatStatus.Friendly(factionStatus));
            bool enemyRecipient = b.recipient == SkillEffectRecipient.EnemiesAroundEvent ||
                b.recipient == SkillEffectRecipient.EnemiesAroundCaster;
            bool allyRecipient = b.recipient == SkillEffectRecipient.AlliesAroundEvent ||
                b.recipient == SkillEffectRecipient.AlliesAroundCaster ||
                b.recipient == SkillEffectRecipient.Caster;
            if (s.targetingProfile != null &&
                (b.recipient == SkillEffectRecipient.DeliveryTarget || b.recipient == SkillEffectRecipient.SelectedTarget))
            {
                enemyRecipient = s.targetingProfile.targetTeam == SkillTargetTeam.Enemies;
                allyRecipient = s.targetingProfile.targetTeam == SkillTargetTeam.Allies;
            }
            if ((friendly && enemyRecipient) || (!friendly && allyRecipient))
                Warn(prefix + "effect and recipient have opposing faction rules. The effect may never apply.");
            if (b.recipient == SkillEffectRecipient.DeliveryTarget &&
                (b.trigger == SkillEffectTrigger.Cast || b.trigger == SkillEffectTrigger.Expire))
                Warn(prefix + "there may be no delivered actor at Cast or Expire. Select another recipient.");
            return;
        }
        if (b.recipient != SkillEffectRecipient.DeliveryTarget)
            Error(prefix + "this delivery currently requires Delivery Target recipient.");
        if (s.deliveryProfile is AreaSkillDeliveryData a)
        {
            if (b.trigger != SkillEffectTrigger.Hit &&
                !(a.activation == SkillAreaActivation.Repeated && b.trigger == SkillEffectTrigger.Tick) &&
                !(a.activation == SkillAreaActivation.OnEnter && b.trigger == SkillEffectTrigger.Enter))
                Error(prefix + "trigger does not match the area activation.");
        }
        else if (s.deliveryProfile is BeamSkillDeliveryData || s.deliveryProfile is SummonSkillDeliveryData)
        {
            if (b.trigger != SkillEffectTrigger.Hit && b.trigger != SkillEffectTrigger.Tick)
                Error(prefix + "beam and summon effects require Hit or Tick.");
        }
        else if (b.trigger != SkillEffectTrigger.Hit)
            Error(prefix + "direct and movement effects require Hit.");
    }
}
#endif
