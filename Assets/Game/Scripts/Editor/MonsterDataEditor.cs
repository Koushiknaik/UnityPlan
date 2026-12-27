#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Editor-only authoring interface. MonsterData and all existing assets are unchanged.
// All edits to reference lists and monster fields use Unity's SerializedProperty/Undo.
[CustomEditor(typeof(MonsterData)), CanEditMultipleObjects]
public sealed class MonsterDataEditor : Editor
{
    enum Page { Monster, Stats, Movement, Combat, Assets, Skills, Drops, Evolution, Raw }
    Page page;
    bool validationOpen = true;
    bool validationDirty = true;
    int previewWildLevel;
    int previewCompanions = 1;
    readonly List<Check> checks = new List<Check>();

    struct Check
    {
        public string message;
        public MessageType type;
        public Check(string message, MessageType type) { this.message = message; this.type = type; }
    }

    MonsterData Monster => target as MonsterData;

    static readonly string[] identity = { "monsterID", "monsterName", "description", "rarity", "element", "monsterType", "growthRank" };
    static readonly string[] stats = { "monsterLevel", "maxLevel", "requiredExperience", "maxHealth", "damage", "defense", "speed", "criticalChance", "criticalDamage", "wildStatGrowthPercent" };
    static readonly string[] movement = { "walkSpeed", "runSpeed", "moveSpeed", "detectionRange", "patrolRadius", "patrolWaitTime" };
    static readonly string[] combat = { "attackStyle", "attackRange", "attackCooldown", "attackImpactProgress", "attackPreparationProgress", "lungeDistance", "lungeStopDistance" };
    static readonly string[] assets = { "icon", "displaySprite", "displayBackground", "monsterPrefab", "companionPrefab" };
    static readonly string[] skills = { "skillDescription", "learnableSkills" };
    static readonly string[] drops = { "monsterCardPrefab", "monsterCardItem", "cardLifetime", "materialDropTable" };
    static readonly string[] evolutions = { "evolutionPaths" };

    void OnEnable() => Undo.undoRedoPerformed += OnUndo;
    void OnDisable() => Undo.undoRedoPerformed -= OnUndo;
    void OnUndo() { validationDirty = true; Repaint(); }

    public override bool RequiresConstantRepaint()
    {
        // AssetPreview is asynchronous; repaint while previews are loading.
        return AssetPreview.IsLoadingAssetPreviews();
    }

    public override void OnInspectorGUI()
    {
        if (targets.Length != 1)
        {
            EditorGUILayout.HelpBox("Select one monster to use the creation tabs. Multi-object editing uses Unity's normal Inspector.", MessageType.Info);
            DrawDefaultInspector();
            return;
        }
        serializedObject.Update();
        if (P("monsterID") == null || P("learnableSkills") == null)
        {
            EditorGUILayout.HelpBox("Monster Data schema differs from this editor. The normal Inspector is available below.", MessageType.Warning);
            DrawDefaultInspector();
            return;
        }

        DrawHeader();
        DrawTabs();
        if (EditorApplication.isPlaying)
            EditorGUILayout.HelpBox("Edits to ScriptableObject assets in Play Mode may persist. New linked assets can only be created outside Play Mode.", MessageType.Warning);

        using (new EditorGUI.DisabledScope(!AssetDatabase.IsOpenForEdit(Monster)))
        {
            EditorGUI.BeginChangeCheck();
            switch (page)
            {
                case Page.Monster: DrawIdentity(); break;
                case Page.Stats: DrawStats(); break;
                case Page.Movement: DrawMovement(); break;
                case Page.Combat: DrawCombat(); break;
                case Page.Assets: DrawAssets(); break;
                case Page.Skills: DrawSkills(); break;
                case Page.Drops: DrawDrops(); break;
                case Page.Evolution: DrawEvolution(); break;
                case Page.Raw: DrawRaw(); break;
            }
            bool changed = EditorGUI.EndChangeCheck();
            if (serializedObject.ApplyModifiedProperties() || changed) validationDirty = true;
        }
        DrawValidation();
    }

    SerializedProperty P(string field) => serializedObject.FindProperty(field);

    static string Str(SerializedProperty p, string fallback = "") =>
        p != null && p.propertyType == SerializedPropertyType.String ? p.stringValue : fallback;

    static float Num(SerializedProperty p, float fallback = 0f)
    {
        if (p == null) return fallback;
        if (p.propertyType == SerializedPropertyType.Float) return p.floatValue;
        if (p.propertyType == SerializedPropertyType.Integer) return p.intValue;
        return fallback;
    }
    static Object Ref(SerializedProperty p) =>
        p != null && p.propertyType == SerializedPropertyType.ObjectReference ? p.objectReferenceValue : null;

    static string EnumLabel(SerializedProperty p)
    {
        if (p == null || p.propertyType != SerializedPropertyType.Enum) return "—";
        int i = p.enumValueIndex;
        return i >= 0 && i < p.enumDisplayNames.Length ? p.enumDisplayNames[i] : "Unknown";
    }

    static bool Finite(float x) => !float.IsNaN(x) && !float.IsInfinity(x);

    void Field(string name, string label = null)
    {
        SerializedProperty p = P(name);
        if (p == null) return;
        if (label == null) EditorGUILayout.PropertyField(p, true);
        else EditorGUILayout.PropertyField(p, new GUIContent(label, p.tooltip), true);
    }
    void Fields(params string[] names) { foreach (string field in names) Field(field); }
    static void Heading(string label)
    {
        EditorGUILayout.Space(5);
        EditorGUILayout.LabelField(label, EditorStyles.boldLabel);
    }
    static void Hint(string text) => EditorGUILayout.LabelField(text, EditorStyles.wordWrappedMiniLabel);

    static void Preview(Object asset, float size)
    {
        Rect r = GUILayoutUtility.GetRect(size, size, GUILayout.Width(size), GUILayout.Height(size));
        if (Event.current.type != EventType.Repaint) return;
        EditorGUI.DrawRect(r, EditorGUIUtility.isProSkin ? new Color(.15f,.16f,.18f) : new Color(.82f,.83f,.85f));
        if (asset == null) { GUI.Label(r, "—", EditorStyles.centeredGreyMiniLabel); return; }
        Texture texture = AssetPreview.GetAssetPreview(asset) ?? AssetPreview.GetMiniThumbnail(asset);
        if (texture != null) GUI.DrawTexture(r, texture, ScaleMode.ScaleToFit, true);
    }

    void DrawHeader()
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                Preview(Ref(P("displaySprite")) ?? Ref(P("icon")), 66);
                using (new EditorGUILayout.VerticalScope())
                {
                    string title = Str(P("monsterName"));
                    EditorGUILayout.LabelField(string.IsNullOrWhiteSpace(title) ? Monster.name : title, EditorStyles.largeLabel);
                    EditorGUILayout.LabelField(EnumLabel(P("rarity")) + "  •  " + EnumLabel(P("element")), EditorStyles.miniLabel);
                    EditorGUILayout.LabelField("Level " + Num(P("monsterLevel"),1) + " / " + Num(P("maxLevel"),1), EditorStyles.miniLabel);
                    string id = Str(P("monsterID"));
                    EditorGUILayout.LabelField(string.IsNullOrEmpty(id) ? "ID not assigned" : id, EditorStyles.miniLabel);
                }
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                StatTile("HP", Num(P("maxHealth")));
                StatTile("ATK", Num(P("damage")));
                StatTile("DEF", Num(P("defense")));
            }
        }
    }

    static void StatTile(string label, float value)
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField(label, EditorStyles.centeredGreyMiniLabel);
            EditorGUILayout.LabelField(value.ToString("0.##"), new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter });
        }
    }

    void DrawTabs()
    {
        using (new EditorGUILayout.HorizontalScope()) { Tab(Page.Monster,"Monster"); Tab(Page.Stats,"Stats"); Tab(Page.Assets,"Assets"); }
        using (new EditorGUILayout.HorizontalScope()) { Tab(Page.Movement,"Movement"); Tab(Page.Combat,"Combat"); Tab(Page.Skills,"Skills"); }
        using (new EditorGUILayout.HorizontalScope()) { Tab(Page.Drops,"Drops"); Tab(Page.Evolution,"Evolution"); Tab(Page.Raw,"Raw / All"); }
        EditorGUILayout.Space(6);
    }
    void Tab(Page tab, string label)
    {
        if (GUILayout.Toggle(page == tab, label, EditorStyles.miniButton)) page = tab;
    }

    void DrawIdentity()
    {
        Heading("Identity");
        Field("monsterID", "Monster ID");
        Field("monsterName");
        Field("description");
        Heading("Classification");
        Fields("rarity", "element", "monsterType", "growthRank");
        Hint("Keep the ID stable after the monster is used in saves, quests or databases. IDs are checked for duplicates.");
    }
    void DrawStats()
    {
        Heading("Level and experience");
        Fields("monsterLevel","maxLevel","requiredExperience");
        Hint("Monster required EXP is the configured base field. Companion leveling is implemented by OwnedMonster; the preview below shows wild stats and battle EXP rewards.");
        Heading("Base combat stats");
        Fields("maxHealth","damage","defense","speed");
        Heading("Critical hits");
        Fields("criticalChance","criticalDamage");

        if (P("wildStatGrowthPercent") != null)
        {
            Heading("Wild monster stat scaling");
            Field("wildStatGrowthPercent", "Growth per level (%)");
            DrawWildLevelPreview();
        }
    }

    void DrawWildLevelPreview()
    {
        // Use the current serialized values so the preview reflects edits immediately,
        // without instantiating runtime data, changing levels, or touching a save.
        int baseLevel = P("monsterLevel")?.intValue ?? 1;
        int maxLevel = Mathf.Max(1, P("maxLevel")?.intValue ?? 1);
        float growth = Num(P("wildStatGrowthPercent"));
        if (baseLevel < 1 || baseLevel > maxLevel || !Finite(growth) || growth < 0)
        {
            EditorGUILayout.HelpBox("Set valid level and growth values to preview wild stats.", MessageType.Warning);
            return;
        }
        if (previewWildLevel < 1) previewWildLevel = baseLevel;
        previewWildLevel = Mathf.Clamp(previewWildLevel, 1, maxLevel);
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("Wild level preview", EditorStyles.boldLabel);
            if (maxLevel > 1)
                previewWildLevel = EditorGUILayout.IntSlider("Preview level",previewWildLevel,1,maxLevel);
            else
                EditorGUILayout.LabelField("Preview level", "1");

            // Matches MonsterData.CreateWildLevelData: original base stats at the
            // configured level; exponential growth and health floor at other levels.
            bool sameLevel = previewWildLevel == baseLevel;
            float factor = sameLevel ? 1f :
                Mathf.Pow(1f + growth / 100f, previewWildLevel - Mathf.Max(1,baseLevel));
            float hp = sameLevel ? Num(P("maxHealth")) : Mathf.Max(1f,Num(P("maxHealth"))*factor);
            float attack = Num(P("damage"))*factor;
            float defense = Num(P("defense"))*factor;
            if (!Finite(factor) || !Finite(hp) || !Finite(attack) || !Finite(defense))
                EditorGUILayout.HelpBox("Growth and level produce values outside the supported float range.",MessageType.Warning);
            else
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    StatTile("HP",hp);
                    StatTile("ATK",attack);
                    StatTile("DEF",defense);
                }
                Hint("Multiplier: "+factor.ToString("0.###")+"× vs configured level "+baseLevel+".");
            }

            EditorGUILayout.Space(3);
            EditorGUILayout.LabelField("EXP reward from defeating this monster",EditorStyles.boldLabel);
            previewCompanions = EditorGUILayout.IntSlider("Active companions",previewCompanions,0,3);
            // CalculateReward's current integer multiplication is 40 per level.
            // Avoid previewing a level that could overflow that runtime formula.
            if (previewWildLevel > int.MaxValue / 40)
            {
                EditorGUILayout.HelpBox("Level is too high for the current integer EXP reward.",MessageType.Warning);
            }
            else
            {
                int total=ExperienceSystem.CalculateReward(previewWildLevel);
                int members=1+previewCompanions;
                int perMember=total/members;
                int player=perMember+total%members;
                EditorGUILayout.LabelField("Total reward",total.ToString());
                EditorGUILayout.LabelField("Player receives",player.ToString());
                EditorGUILayout.LabelField("Each companion receives",previewCompanions>0 ? perMember.ToString() : "—");
                Hint("Uses ExperienceSystem.CalculateReward and its current integer sharing rule. The player receives any remainder.");
            }
        }
    }
    void DrawMovement()
    {
        Heading("Movement speeds");
        Fields("walkSpeed","runSpeed","moveSpeed");
        Heading("Detection and patrol");
        Fields("detectionRange","patrolRadius","patrolWaitTime");
    }
    void DrawCombat()
    {
        Heading("Normal attacks");
        Fields("attackStyle","attackRange","attackCooldown");
        Heading("Attack timing");
        Fields("attackPreparationProgress","attackImpactProgress");

        float prep = Mathf.Clamp01(Num(P("attackPreparationProgress"),.2f));
        float impact = Mathf.Clamp01(Num(P("attackImpactProgress"),.5f));
        Rect bar = GUILayoutUtility.GetRect(1, 10, GUILayout.ExpandWidth(true));
        if (Event.current.type == EventType.Repaint)
        {
            EditorGUI.DrawRect(bar, new Color(.33f,.34f,.36f));
            EditorGUI.DrawRect(new Rect(bar.x,bar.y,bar.width*prep,bar.height), new Color(.35f,.61f,.76f));
            EditorGUI.DrawRect(new Rect(bar.x+bar.width*prep,bar.y,bar.width*Mathf.Max(0,impact-prep),bar.height), new Color(.77f,.59f,.28f));
            EditorGUI.DrawRect(new Rect(bar.x+bar.width*impact,bar.y,2,bar.height), Color.white);
        }
        Hint("Preparation: " + Mathf.RoundToInt(prep*100) + "%   •   Impact: " + Mathf.RoundToInt(impact*100) + "% of the animation");
        Heading("Normal attack movement");
        Fields("lungeDistance","lungeStopDistance");
        Hint("These are normal-attack settings. Individual skills use their own delivery and presentation profiles.");
    }
    void DrawAssets()
    {
        Heading("Monster artwork");
        AssetField("icon");
        AssetField("displaySprite");
        AssetField("displayBackground");
        Heading("World prefabs");
        AssetField("monsterPrefab");
        AssetField("companionPrefab");
        Hint("Wild monster and summoned companion prefabs may use different controllers. The editor does not alter either prefab.");
    }
    void AssetField(string field)
    {
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                Object value = Ref(P(field));
                Preview(value, 48);
                using (new EditorGUILayout.VerticalScope())
                {
                    Field(field);
                    using (new EditorGUI.DisabledScope(value == null))
                        if (GUILayout.Button("Ping asset", EditorStyles.miniButton)) EditorGUIUtility.PingObject(value);
                }
            }
        }
    }

    bool EditableAsset()
    {
        return !EditorApplication.isPlayingOrWillChangePlaymode &&
            !string.IsNullOrEmpty(AssetDatabase.GetAssetPath(Monster)) &&
            AssetDatabase.IsMainAsset(Monster) && AssetDatabase.IsOpenForEdit(Monster);
    }

    static SerializedProperty FindRelative(SerializedProperty row, params string[] fields)
    {
        if (row == null) return null;
        foreach (string field in fields)
        {
            SerializedProperty p = row.FindPropertyRelative(field);
            if (p != null) return p;
        }
        return null;
    }

    void Commit()
    {
        if (serializedObject.ApplyModifiedProperties()) validationDirty = true;
    }

    // DeleteArrayElementAtIndex initially nulls an object reference on some Unity versions.
    // Only call a second time if the first call did not shrink this array.
    void Remove(SerializedProperty array, int index)
    {
        int oldSize = array.arraySize;
        array.DeleteArrayElementAtIndex(index);
        if (array.arraySize == oldSize) array.DeleteArrayElementAtIndex(index);
        Commit();
    }

    void Move(SerializedProperty array, int index, int newIndex)
    {
        array.MoveArrayElement(index, newIndex);
        Commit();
    }

    bool RowButtons(SerializedProperty array, int index)
    {
        using (new EditorGUI.DisabledScope(index == 0))
            if (GUILayout.Button("↑", EditorStyles.miniButton, GUILayout.Width(26))) { Move(array,index,index-1); return true; }
        using (new EditorGUI.DisabledScope(index >= array.arraySize-1))
            if (GUILayout.Button("↓", EditorStyles.miniButton, GUILayout.Width(26))) { Move(array,index,index+1); return true; }
        if (GUILayout.Button("Remove", EditorStyles.miniButton, GUILayout.Width(58)))
        {
            Remove(array,index); return true;
        }
        return false;
    }

    void AddSkill(SerializedProperty list)
    {
        int index = list.arraySize;
        list.arraySize = index+1;
        SerializedProperty row = list.GetArrayElementAtIndex(index);
        // Unity can copy the preceding array element; explicitly clear the asset and set level.
        SerializedProperty skill = FindRelative(row, "skillData");
        SerializedProperty level = FindRelative(row, "requiredMonsterLevel");
        if (skill != null && skill.propertyType == SerializedPropertyType.ObjectReference) skill.objectReferenceValue = null;
        if (level != null && level.propertyType == SerializedPropertyType.Integer) level.intValue = 1;
        Commit();
    }

    void SortUnlocks(SerializedProperty list)
    {
        for (int i=1; i<list.arraySize; i++)
        {
            int j=i;
            while (j>0 && Num(FindRelative(list.GetArrayElementAtIndex(j),"requiredMonsterLevel"),1) <
                Num(FindRelative(list.GetArrayElementAtIndex(j-1),"requiredMonsterLevel"),1))
            {
                list.MoveArrayElement(j,j-1);
                j--;
            }
        }
        Commit();
    }

    void DrawSkills()
    {
        Heading("Learnable skills");
        Field("skillDescription");
        SerializedProperty array = P("learnableSkills");
        if (array == null || !array.isArray) return;
        if (array.arraySize > 0 && (FindRelative(array.GetArrayElementAtIndex(0),"skillData") == null ||
            FindRelative(array.GetArrayElementAtIndex(0),"requiredMonsterLevel") == null))
        {
            EditorGUILayout.HelpBox("The unlock structure differs from the known schema. Using the native array editor.", MessageType.Info);
            Field("learnableSkills"); return;
        }

        int active=0, passive=0, ready=0;
        for (int i=0;i<array.arraySize;i++)
        {
            SerializedProperty row=array.GetArrayElementAtIndex(i);
            var skill=Ref(FindRelative(row,"skillData")) as MonsterSkillData;
            if (skill == null) continue;
            if (skill.skillType == MonsterSkillType.Active) active++; else passive++;
            if (Num(FindRelative(row,"requiredMonsterLevel"),1) <= Num(P("monsterLevel"),1)) ready++;
        }
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField(active+" active   •   "+passive+" passive   •   "+ready+" at configured level", EditorStyles.miniLabel);
            if (active>4) EditorGUILayout.HelpBox("The current skill wheel has four slots. Confirm skill-equipping support before exposing more than four learned active skills.", MessageType.Info);
        }

        for (int i=0;i<array.arraySize;i++)
        {
            SerializedProperty row=array.GetArrayElementAtIndex(i);
            SerializedProperty skillProp=FindRelative(row,"skillData");
            SerializedProperty levelProp=FindRelative(row,"requiredMonsterLevel");
            var skill=Ref(skillProp) as MonsterSkillData;
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField("Lv. "+Num(levelProp,1)+"  •  "+(skill == null ? "Unassigned skill" :
                        (string.IsNullOrWhiteSpace(skill.skillName) ? skill.name : skill.skillName)), EditorStyles.boldLabel);
                    if (RowButtons(array,i)) return;
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    Preview(skill != null ? skill.skillIcon : null, 44);
                    using (new EditorGUILayout.VerticalScope())
                    {
                        EditorGUILayout.PropertyField(skillProp, new GUIContent("Skill"));
                        EditorGUILayout.PropertyField(levelProp, new GUIContent("Required level"));
                        if (skill != null)
                            Hint(skill.skillType+"  •  "+skill.element+"  •  "+skill.cooldown.ToString("0.##")+" s cooldown");
                    }
                }
                // Preserve any additional fields on the user's unlock type.
                DrawOtherChildren(row, "skillData", "requiredMonsterLevel");
                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUI.DisabledScope(skill == null))
                        if (GUILayout.Button("Open skill", EditorStyles.miniButton))
                        { Commit(); Selection.activeObject=skill; EditorGUIUtility.PingObject(skill); GUIUtility.ExitGUI(); }
                    using (new EditorGUI.DisabledScope(skill == null))
                        if (GUILayout.Button("Ping", EditorStyles.miniButton)) EditorGUIUtility.PingObject(skill);
                    using (new EditorGUI.DisabledScope(skill != null || !EditableAsset()))
                        if (GUILayout.Button("Create skill…", EditorStyles.miniButton))
                        { CreateSkill(i); GUIUtility.ExitGUI(); }
                }
                if (skill == null) Hint("Assign an existing skill or create a new asset, then configure it in the skill Inspector.");
            }
        }
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("+ Add skill unlock", GUILayout.Height(25))) { AddSkill(array); return; }
            using (new EditorGUI.DisabledScope(array.arraySize<2))
                if (GUILayout.Button("Sort by level", GUILayout.Height(25))) { SortUnlocks(array); return; }
        }
    }

    static void DrawOtherChildren(SerializedProperty row, params string[] exclude)
    {
        if (row == null || !row.hasVisibleChildren) return;
        var child=row.Copy();
        var end=row.GetEndProperty();
        if (!child.NextVisible(true)) return;
        do
        {
            if (SerializedProperty.EqualContents(child,end) || child.depth<=row.depth) break;
            if (child.depth == row.depth+1 && Array.IndexOf(exclude, child.name)<0)
                EditorGUILayout.PropertyField(child,true);
        } while(child.NextVisible(false));
    }

    string NewAssetPath(string title, string name)
    {
        if (!EditableAsset()) return null;
        string folder=Path.GetDirectoryName(AssetDatabase.GetAssetPath(Monster))?.Replace('\\','/') ?? "Assets";
        string path=EditorUtility.SaveFilePanelInProject(title,name,"asset",
            "Choose a new asset name and folder.",folder);
        if (string.IsNullOrEmpty(path)) return null;
        if (!string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(path)) || File.Exists(path))
        {
            EditorUtility.DisplayDialog("Asset already exists","Choose a new filename. Existing assets are never overwritten by this tool.","OK");
            return null;
        }
        return path;
    }

    void CreateSkill(int index)
    {
        Commit();
        string path=NewAssetPath("Create skill", "New Skill");
        if (string.IsNullOrEmpty(path)) return;
        var asset=CreateInstance<MonsterSkillData>();
        asset.skillName=Path.GetFileNameWithoutExtension(path);
        // IDs must be explicitly entered in the skill Inspector to avoid accidental save/quest collisions.
        AssetDatabase.CreateAsset(asset,path);
        serializedObject.Update();
        var array=P("learnableSkills");
        var field=array != null && index<array.arraySize ?
            FindRelative(array.GetArrayElementAtIndex(index),"skillData") : null;
        if (field != null && Ref(field)==null) { field.objectReferenceValue=asset; Commit(); }
        AssetDatabase.SaveAssetIfDirty(asset);
        AssetDatabase.SaveAssetIfDirty(Monster);
        Selection.activeObject=asset;
        EditorGUIUtility.PingObject(asset);
    }

    void DrawDrops()
    {
        Heading("Monster card");
        AssetField("monsterCardPrefab");
        AssetField("monsterCardItem");
        Field("cardLifetime", "Card lifetime (seconds)");
        float duration=Num(P("cardLifetime"));
        if (Finite(duration) && duration>=0)
            Hint("Configured lifetime: "+(duration/60f).ToString("0.##")+" minutes. Ground-drop timers and tutorial overrides are controlled elsewhere.");
        Heading("Material drop table");
        DrawMaterialDrops();
    }

    static bool HasDropSchema(SerializedProperty row)
    {
        return FindRelative(row,"materialItem")?.propertyType == SerializedPropertyType.ObjectReference &&
            FindRelative(row,"dropChance")?.propertyType == SerializedPropertyType.Float &&
            FindRelative(row,"minQuantity")?.propertyType == SerializedPropertyType.Integer &&
            FindRelative(row,"maxQuantity")?.propertyType == SerializedPropertyType.Integer;
    }

    void DrawMaterialDrops()
    {
        var array=P("materialDropTable");
        if (array==null || !array.isArray) return;
        if (array.arraySize>0 && !HasDropSchema(array.GetArrayElementAtIndex(0)))
        {
            // A later schema revision can still be edited with native Unity fields.
            EditorGUILayout.HelpBox("Drop type differs from the current schema. Using Unity's normal array editor.",MessageType.Info);
            Field("materialDropTable"); return;
        }
        if (array.arraySize==0) Hint("No material drops configured.");
        for (int i=0;i<array.arraySize;i++)
        {
            var row=array.GetArrayElementAtIndex(i);
            if (!HasDropSchema(row)) { Field("materialDropTable"); return; }
            var itemProp=FindRelative(row,"materialItem");
            var chance=FindRelative(row,"dropChance");
            var min=FindRelative(row,"minQuantity");
            var max=FindRelative(row,"maxQuantity");
            var item=Ref(itemProp) as ItemData;
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    string name=item==null ? "Unassigned material" :
                        (string.IsNullOrWhiteSpace(item.itemName) ? item.name : item.itemName);
                    EditorGUILayout.LabelField(name,EditorStyles.boldLabel);
                    if (RowButtons(array,i)) return;
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    Preview(item!=null ? item.icon : null,44);
                    using (new EditorGUILayout.VerticalScope())
                    {
                        EditorGUILayout.PropertyField(itemProp,new GUIContent("Material item"));
                        EditorGUILayout.PropertyField(chance,new GUIContent("Drop chance (%)"));
                    }
                }
                Rect bar=GUILayoutUtility.GetRect(1,9,GUILayout.ExpandWidth(true));
                if (Event.current.type==EventType.Repaint)
                {
                    EditorGUI.DrawRect(bar,new Color(.30f,.32f,.34f));
                    float fill=Finite(chance.floatValue) ? Mathf.Clamp01(chance.floatValue/100f) : 0;
                    EditorGUI.DrawRect(new Rect(bar.x,bar.y,bar.width*fill,bar.height),new Color(.26f,.64f,.55f));
                }
                EditorGUILayout.PropertyField(min,new GUIContent("Minimum quantity"));
                EditorGUILayout.PropertyField(max,new GUIContent("Maximum quantity"));
                DrawOtherChildren(row,"materialItem","dropChance","minQuantity","maxQuantity");
                if (item!=null && item.itemType!=ItemType.Material)
                    EditorGUILayout.HelpBox("Assigned item is not classified as Material.",MessageType.Warning);
                if (min.intValue<1 || max.intValue<min.intValue)
                    EditorGUILayout.HelpBox("Quantity must be at least 1, with maximum not below minimum.",MessageType.Error);
                using (new EditorGUI.DisabledScope(item==null))
                    if (GUILayout.Button("Ping material",EditorStyles.miniButton)) EditorGUIUtility.PingObject(item);
            }
        }
        if (GUILayout.Button("+ Add material drop",GUILayout.Height(25)))
        {
            int index=array.arraySize;
            array.arraySize=index+1;
            var row=array.GetArrayElementAtIndex(index);
            if (HasDropSchema(row))
            {
                // Do not copy the preceding item's reference or chance settings.
                FindRelative(row,"materialItem").objectReferenceValue=null;
                FindRelative(row,"dropChance").floatValue=100f;
                FindRelative(row,"minQuantity").intValue=1;
                FindRelative(row,"maxQuantity").intValue=1;
            }
            Commit();
        }
        Hint("Chance is a percentage from 0 to 100. Entries keep their original order and runtime drop behavior.");
    }

    void DrawEvolution()
    {
        Heading("Evolution paths");
        SerializedProperty array=P("evolutionPaths");
        if (array==null || !array.isArray) return;
        if (array.arraySize==0)
            Hint("No evolution paths assigned. Add a reference or create an evolution asset.");
        for (int i=0;i<array.arraySize;i++)
        {
            var row=array.GetArrayElementAtIndex(i);
            if (row.propertyType != SerializedPropertyType.ObjectReference)
            { Field("evolutionPaths"); return; }
            var path=Ref(row) as MonsterEvolutionData;
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField(path!=null && !string.IsNullOrEmpty(path.evolutionName) ?
                        path.evolutionName : "Evolution "+(i+1),EditorStyles.boldLabel);
                    if (RowButtons(array,i)) return;
                }
                EditorGUILayout.PropertyField(row,new GUIContent("Evolution asset"));
                if (path!=null)
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        Preview(path.originalMonster!=null ? path.originalMonster.icon : null,44);
                        GUILayout.Label("→",GUILayout.Width(22));
                        Preview(path.evolvedMonster!=null ? path.evolvedMonster.icon : null,44);
                        using (new EditorGUILayout.VerticalScope())
                        {
                            Hint((path.evolvedMonster!=null ? path.evolvedMonster.monsterName : "Target not assigned")+
                                "\nLevel "+path.requiredLevel+"  •  "+path.evolutionDuration.ToString("0.##")+" s");
                            Hint("Location: "+(string.IsNullOrWhiteSpace(path.requiredLocationID) ? "Not set" : path.requiredLocationID));
                            Hint((path.requiredMaterials != null ? path.requiredMaterials.Length : 0)+" material requirements");
                        }
                    }
                    if (path.originalMonster!=Monster)
                        EditorGUILayout.HelpBox("The evolution's Original Monster does not reference this asset.",MessageType.Error);
                    if (GUILayout.Button("Open evolution asset",EditorStyles.miniButton))
                    { Commit(); Selection.activeObject=path; EditorGUIUtility.PingObject(path); GUIUtility.ExitGUI(); }
                }
                else
                {
                    using (new EditorGUI.DisabledScope(!EditableAsset()))
                        if (GUILayout.Button("Create evolution…",EditorStyles.miniButton))
                        { CreateEvolution(i); GUIUtility.ExitGUI(); }
                }
            }
        }
        if (GUILayout.Button("+ Add evolution path",GUILayout.Height(25)))
        {
            int index=array.arraySize; array.arraySize=index+1;
            SerializedProperty row=array.GetArrayElementAtIndex(index);
            if (row.propertyType == SerializedPropertyType.ObjectReference) row.objectReferenceValue=null;
            Commit(); return;
        }
        Hint("Register new evolution assets in your Evolution Database and configure their location/materials. This editor does not change the database automatically.");
    }

    void CreateEvolution(int index)
    {
        Commit();
        string path=NewAssetPath("Create evolution","New Evolution");
        if (string.IsNullOrEmpty(path)) return;
        var asset=CreateInstance<MonsterEvolutionData>();
        asset.evolutionName=Path.GetFileNameWithoutExtension(path);
        asset.originalMonster=Monster;
        AssetDatabase.CreateAsset(asset,path);
        serializedObject.Update();
        var array=P("evolutionPaths");
        var field=array!=null && index<array.arraySize ? array.GetArrayElementAtIndex(index) : null;
        if (field!=null && field.propertyType==SerializedPropertyType.ObjectReference && Ref(field)==null)
        { field.objectReferenceValue=asset; Commit(); }
        AssetDatabase.SaveAssetIfDirty(asset);
        AssetDatabase.SaveAssetIfDirty(Monster);
        Selection.activeObject=asset;
        EditorGUIUtility.PingObject(asset);
    }

    void DrawRaw()
    {
        EditorGUILayout.HelpBox("All serialized fields, including fields added in future versions of MonsterData.",MessageType.Info);
        var known=new HashSet<string>();
        foreach(var section in new[] {identity,stats,movement,combat,assets,skills,drops,evolutions})
            foreach(string field in section) known.Add(field);
        var p=serializedObject.GetIterator();
        var extra=new List<string>();
        bool enter=true;
        while(p.NextVisible(enter))
        {
            enter=false;
            if (p.propertyPath=="m_Script") continue;
            if (!known.Contains(p.propertyPath)) extra.Add(p.propertyPath);
            EditorGUILayout.PropertyField(p,true);
        }
        if (extra.Count>0) Hint("Additional fields available here: "+string.Join(", ",extra));
    }

    void DrawValidation()
    {
        EditorGUILayout.Space(7);
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            bool run;
            using (new EditorGUILayout.HorizontalScope())
            {
                validationOpen=EditorGUILayout.Foldout(validationOpen,"Validation",true);
                run=GUILayout.Button("Run checks",GUILayout.Width(100));
            }
            if (run)
            {
                Commit();
                serializedObject.Update();
                ValidateMonster();
                validationOpen=true;
            }
            if (!validationOpen) return;
            if (validationDirty)
            {
                Hint("Run checks to validate this monster asset.");
                return;
            }
            foreach(var check in checks) EditorGUILayout.HelpBox(check.message,check.type);
        }
    }

    void Error(string message) => checks.Add(new Check(message,MessageType.Error));
    void Warn(string message) => checks.Add(new Check(message,MessageType.Warning));
    void Positive(string field, string label, bool zeroAllowed=false)
    {
        var p=P(field);
        if (p==null) return;
        float x=Num(p);
        if (!Finite(x) || (zeroAllowed ? x<0 : x<=0)) Error(label+" must be "+(zeroAllowed ? "non-negative." : "positive."));
    }
    void Range(string field, string label,float min,float max)
    {
        var p=P(field); if(p==null) return;
        float x=Num(p);
        if(!Finite(x) || x<min || x>max) Error(label+" must be between "+min+" and "+max+".");
    }
    void RequiredAsset(string field, string label, bool error=false)
    {
        if(P(field)==null || Ref(P(field))!=null) return;
        if(error) Error(label+" is not assigned."); else Warn(label+" is not assigned.");
    }

    void ValidateMonster()
    {
        checks.Clear(); validationDirty=false;
        string id=Str(P("monsterID"));
        if(string.IsNullOrWhiteSpace(id)) Error("Monster ID is empty.");
        else
        {
            if(id!=id.Trim()) Warn("Monster ID has leading or trailing whitespace.");
            foreach(string guid in AssetDatabase.FindAssets("t:MonsterData",new[]{"Assets"}))
            {
                string path=AssetDatabase.GUIDToAssetPath(guid);
                var other=AssetDatabase.LoadAssetAtPath<MonsterData>(path);
                if(other!=null && other!=Monster && other.monsterID==id) Error("Duplicate monster ID: "+path);
            }
        }
        if(string.IsNullOrWhiteSpace(Str(P("monsterName")))) Error("Monster name is empty.");
        RequiredAsset("icon","Monster icon");
        RequiredAsset("displaySprite","Display sprite");
        RequiredAsset("monsterPrefab","Wild monster prefab",true);
        RequiredAsset("companionPrefab","Companion prefab");
        RequiredAsset("monsterCardPrefab","Card drop prefab");
        RequiredAsset("monsterCardItem","Card item");
        ValidateLinkedAssets();
        Positive("cardLifetime","Card lifetime");
        Positive("monsterLevel","Configured monster level");
        Positive("maxLevel","Maximum level");
        if(Num(P("monsterLevel"),1)>Num(P("maxLevel"),1)) Error("Configured monster level exceeds max level.");
        Positive("requiredExperience","Required experience");
        Positive("wildStatGrowthPercent","Wild stat growth",true);
        Positive("maxHealth","Maximum health");
        Positive("damage","Attack damage",true); Positive("defense","Defense",true);
        Positive("speed","Speed stat",true);
        Range("criticalChance","Critical chance",0f,100f);
        if(P("criticalDamage")!=null && (!Finite(Num(P("criticalDamage"))) || Num(P("criticalDamage"))<100f)) Error("Critical damage must be at least 100%.");
        Positive("walkSpeed","Walk speed",true); Positive("runSpeed","Run speed",true);
        Positive("moveSpeed","Move speed",true); Positive("detectionRange","Detection range",true);
        Positive("attackRange","Attack range"); Positive("patrolRadius","Patrol radius",true);
        Positive("patrolWaitTime","Patrol wait time",true); Positive("attackCooldown","Attack cooldown",true);
        Positive("lungeDistance","Lunge distance",true); Positive("lungeStopDistance","Lunge stop distance",true);
        Range("attackPreparationProgress","Preparation progress",0f,.4f);
        Range("attackImpactProgress","Impact progress",.05f,.95f);
        if(Num(P("attackPreparationProgress"))>Num(P("attackImpactProgress"))) Warn("Normal attack preparation happens after the impact point.");
        if(Num(P("runSpeed"))<Num(P("walkSpeed"))) Warn("Run speed is below walk speed.");

        ValidateSkills();
        ValidateDrops();
        ValidateEvolutions();
        bool failed=checks.Exists(c=>c.type==MessageType.Error);
        if(!failed) checks.Insert(0,new Check("Monster configuration checks passed. Play-mode testing and database registration are still required.",MessageType.Info));
    }

    void ValidateLinkedAssets()
    {
        var wild=Ref(P("monsterPrefab")) as GameObject;
        var companion=Ref(P("companionPrefab")) as GameObject;
        if(wild!=null && wild.GetComponent<MonsterController>()==null)
            Error("Wild prefab root is missing MonsterController; the spawner expects it there.");
        if(wild!=null && wild.GetComponent<MonsterHealth>()==null)
            Warn("Wild prefab root is missing MonsterHealth.");
        if(companion!=null && companion.GetComponent<CompanionController>()==null)
            Warn("Companion prefab root is missing CompanionController.");
        if(companion!=null && companion.GetComponent<CompanionHealth>()==null)
            Warn("Companion prefab root is missing CompanionHealth.");
        if(P("learnableSkills")!=null && P("learnableSkills").isArray && P("learnableSkills").arraySize>0)
        {
            if(wild!=null && wild.GetComponent<MonsterSkillExecutor>()==null)
                Warn("Wild prefab root is missing MonsterSkillExecutor.");
            if(companion!=null && companion.GetComponent<MonsterSkillExecutor>()==null)
                Warn("Companion prefab root is missing MonsterSkillExecutor.");
        }
        if(Ref(P("monsterCardItem")) is ItemData card)
        {
            if(card.itemType!=ItemType.MonsterCard) Error("Card item must have Monster Card item type.");
            if(!Monster.CanReturnCard(card)) Error("Use this monster's card or the card of a base form that evolves into it.");
            if(string.IsNullOrWhiteSpace(card.itemID)) Error("Card item ID is empty.");
        }
    }

    void ValidateSkills()
    {
        var array=P("learnableSkills"); if(array==null || !array.isArray)return;
        var seen=new HashSet<MonsterSkillData>();
        var ids=new HashSet<string>(StringComparer.Ordinal);
        int active=0;
        for(int i=0;i<array.arraySize;i++)
        {
            var row=array.GetArrayElementAtIndex(i);
            var skill=Ref(FindRelative(row,"skillData")) as MonsterSkillData;
            string prefix="Skill unlock "+(i+1)+": ";
            if(skill==null) { Error(prefix+"skill not assigned."); continue; }
            if(!seen.Add(skill)) Error(prefix+"duplicate skill asset.");
            if(string.IsNullOrWhiteSpace(skill.skillID)) Error(prefix+"skill ID is empty.");
            else if(!ids.Add(skill.skillID)) Error(prefix+"duplicate skill ID.");
            float level=Num(FindRelative(row,"requiredMonsterLevel"),1);
            if(level<1 || level>Num(P("maxLevel"),1)) Error(prefix+"required level is outside the monster's level range.");
            if(skill.skillIcon==null) Warn(prefix+"no skill icon.");
            if(skill.skillType==MonsterSkillType.Active) active++;
            // Validate the real configuration without requiring direct references to newer runtime classes.
            using(var so=new SerializedObject(skill))
            {
                var enabled=so.FindProperty("useModularRuntime");
                if(enabled!=null && enabled.propertyType==SerializedPropertyType.Boolean && enabled.boolValue)
                {
                    if(Ref(so.FindProperty("targetingProfile"))==null ||
                        Ref(so.FindProperty("deliveryProfile"))==null ||
                        Ref(so.FindProperty("presentationProfile"))==null)
                        Error(prefix+"modular skill profile missing. Open the skill Inspector and run its validation.");
                    var effects=so.FindProperty("effectProfiles");
                    if(effects==null || !effects.isArray || effects.arraySize==0)
                        Error(prefix+"modular skill has no effects.");
                }
            }
        }
        if(active>4) Warn("More than four active skills are available. Confirm your skill wheel/equipping system can handle this.");
    }

    void ValidateDrops()
    {
        var array=P("materialDropTable"); if(array==null || !array.isArray)return;
        var visited=new HashSet<ItemData>();
        for(int i=0;i<array.arraySize;i++)
        {
            var row=array.GetArrayElementAtIndex(i);
            if (!HasDropSchema(row))
            {
                Warn("Material drop "+(i+1)+": unknown drop structure; check it in Raw / All.");
                continue;
            }
            string prefix="Material drop "+(i+1)+": ";
            var item=Ref(FindRelative(row,"materialItem")) as ItemData;
            float chance=FindRelative(row,"dropChance").floatValue;
            int min=FindRelative(row,"minQuantity").intValue;
            int max=FindRelative(row,"maxQuantity").intValue;
            if (item==null) Error(prefix+"item not assigned.");
            else
            {
                if (item.itemType!=ItemType.Material) Warn(prefix+"item is not classified as Material.");
                if (!visited.Add(item)) Warn(prefix+"same material appears in multiple entries; verify this is intentional.");
                if (string.IsNullOrWhiteSpace(item.itemID)) Error(prefix+"item ID is empty.");
            }
            if (!Finite(chance) || chance<0 || chance>100) Error(prefix+"drop chance must be between 0 and 100.");
            if (min<1 || max<min) Error(prefix+"invalid quantity range.");
        }
    }

    void ValidateEvolutions()
    {
        var array=P("evolutionPaths"); if(array==null || !array.isArray)return;
        var seen=new HashSet<MonsterEvolutionData>(); var ids=new HashSet<string>(StringComparer.Ordinal);
        for(int i=0;i<array.arraySize;i++)
        {
            var e=Ref(array.GetArrayElementAtIndex(i)) as MonsterEvolutionData;
            string prefix="Evolution "+(i+1)+": ";
            if(e==null){ Error(prefix+"asset not assigned.");continue; }
            if(!seen.Add(e)) Error(prefix+"duplicate evolution asset.");
            if(string.IsNullOrWhiteSpace(e.evolutionID)) Error(prefix+"ID is empty.");
            else if(!ids.Add(e.evolutionID)) Error(prefix+"duplicate evolution ID.");
            if(e.originalMonster!=Monster) Error(prefix+"Original Monster must reference this asset.");
            if(e.evolvedMonster==null || e.evolvedMonster==Monster) Error(prefix+"assign a different evolved form.");
            if(e.requiredLevel<1 || e.requiredLevel>Num(P("maxLevel"),1)) Error(prefix+"invalid required monster level.");
            if(string.IsNullOrWhiteSpace(e.requiredLocationID)) Error(prefix+"location ID is empty.");
            if(!Finite(e.evolutionDuration) || e.evolutionDuration<=0 ||
                !Finite(e.auraInterval) || e.auraInterval<=0 ||
                !Finite(e.auraDuration) || e.auraDuration<=0 ||
                !Finite(e.auraRadius) || e.auraRadius<=0 ||
                !Finite(e.incomingCriticalMultiplier) || e.incomingCriticalMultiplier<1 ||
                e.failureLevelLoss<1 || !Finite(e.failureHealthPercent) ||
                e.failureHealthPercent<=0 || e.failureHealthPercent>100)
                Error(prefix+"invalid process, aura or failure settings.");
            if(e.requiredMaterials==null || e.requiredMaterials.Length==0)
                Error(prefix+"material requirements are missing.");
            else
            {
                var items=new HashSet<ItemData>();
                foreach(var req in e.requiredMaterials)
                {
                    if(req==null || req.item==null || req.quantity<1) Error(prefix+"invalid required material.");
                    else
                    {
                        if(req.item.itemType!=ItemType.Material) Error(prefix+"required item must be a Material.");
                        if(!items.Add(req.item)) Error(prefix+"duplicate required material.");
                    }
                }
            }
        }
    }
}
#endif
