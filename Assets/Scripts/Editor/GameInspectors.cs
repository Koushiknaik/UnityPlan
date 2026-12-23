using UnityEditor;
using UnityEngine;

// Keep this file inside a folder named "Editor".

public abstract class SectionedEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        using (new EditorGUI.DisabledScope(true))
            EditorGUILayout.PropertyField(serializedObject.FindProperty("m_Script"));

        DrawSections();

        serializedObject.ApplyModifiedProperties();

        if (Application.isPlaying && targets.Length == 1)
            DrawPlayModeTools();
    }

    protected abstract void DrawSections();

    protected virtual void DrawPlayModeTools() { }

    protected void Section(string title, params string[] propertyNames)
    {
        string key = GetType().Name + "." + title;
        bool open = SessionState.GetBool(key, true);

        EditorGUILayout.Space(4f);

        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUI.indentLevel++;

            open = EditorGUILayout.Foldout(open, title, true, EditorStyles.foldoutHeader);
            SessionState.SetBool(key, open);

            if (open)
            {
                foreach (string propertyName in propertyNames)
                {
                    EditorGUILayout.PropertyField(
                        serializedObject.FindProperty(propertyName), true);
                }
            }

            EditorGUI.indentLevel--;
        }
    }

    protected SerializedProperty Property(string name)
    {
        return serializedObject.FindProperty(name);
    }

    protected void Require(string name, string message)
    {
        SerializedProperty property = Property(name);

        if (!property.hasMultipleDifferentValues && property.objectReferenceValue == null)
            EditorGUILayout.HelpBox(message, MessageType.Error);
    }

    protected static void Warn(bool condition, string message)
    {
        if (condition)
            EditorGUILayout.HelpBox(message, MessageType.Warning);
    }
}

[CustomEditor(typeof(DamagePopup)), CanEditMultipleObjects]
public class DamagePopupEditor : SectionedEditor
{
    protected override void DrawSections()
    {
        Section("References", "damageText");

        if (targets.Length == 1 && ((DamagePopup)target).GetComponent<TMPro.TMP_Text>() == null)
            Require("damageText", "Assign a TMP text, or add one to this object.");

        Section("Movement and Fade", "moveSpeed", "lifeTime", "fadeStart");

        Warn(Property("fadeStart").floatValue >= Property("lifeTime").floatValue,
            "Fade Start should be less than Life Time, or the popup will not fade.");

        EditorGUILayout.HelpBox(
            "Critical hits and level-up popups use their own timing set in code.",
            MessageType.Info);
    }
}

[CustomEditor(typeof(HitEffect)), CanEditMultipleObjects]
public class HitEffectEditor : SectionedEditor
{
    protected override void DrawSections()
    {
        Section("Sprite Flash", "spriteRenderer", "flashColor", "flashDuration");

        if (targets.Length == 1 &&
            ((HitEffect)target).GetComponentInChildren<SpriteRenderer>() == null)
        {
            Warn(Property("spriteRenderer").objectReferenceValue == null,
                "No Sprite Renderer found, so there will be no flash.");
        }

        Section("Damage Popup",
            "damagePopupPrefab", "popupPoint", "popupOffset", "damageColor");

        Warn(Property("damagePopupPrefab").objectReferenceValue == null,
            "No popup prefab assigned, so damage numbers will not appear.");
    }

    protected override void DrawPlayModeTools()
    {
        EditorGUILayout.Space();

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Test Hit"))
                ((HitEffect)target).PlayHitEffect(10f);

            if (GUILayout.Button("Test Critical"))
                ((HitEffect)target).PlayHitEffect(25f, true);
        }
    }
}

[CustomEditor(typeof(LevelUpVFX)), CanEditMultipleObjects]
public class LevelUpVFXEditor : SectionedEditor
{
    protected override void DrawSections()
    {
        Section("References", "animator");

        if (targets.Length != 1)
            return;

        Animator animator = Property("animator").objectReferenceValue as Animator;

        if (animator == null)
            animator = ((LevelUpVFX)target).GetComponent<Animator>();

        Warn(animator == null || animator.runtimeAnimatorController == null,
            "Needs an Animator with a controller, or the effect is destroyed immediately.");
    }
}

[CustomEditor(typeof(MonsterProjectile)), CanEditMultipleObjects]
public class MonsterProjectileEditor : SectionedEditor
{
    protected override void DrawSections()
    {
        Section("Collision", "enemyLayers", "obstacleLayers", "collisionRadius");

        Warn(Property("enemyLayers").intValue == 0,
            "Enemy Layers is empty. Non-wild projectiles cannot hit enemies.");
        Warn(Property("obstacleLayers").intValue == 0,
            "Obstacle Layers is empty. Projectiles will pass through walls.");

        Section("Visual Settings", "rotateTowardsDirection");
    }
}

[CustomEditor(typeof(ReconstructionEffects)), CanEditMultipleObjects]
public class ReconstructionEffectsEditor : SectionedEditor
{
    protected override void DrawSections()
    {
        Section("System Reference", "chamber");
        Require("chamber", "Assign the Reconstruction Chamber.");

        Section("Chamber Animation",
            "chamberImage", "chamberFrames", "framesPerSecond",
            "idleFrame", "completedFrame");

        int frameCount = Property("chamberFrames").arraySize;

        if (frameCount > 0)
        {
            Require("chamberImage", "Assign the chamber Image.");

            int idle = Property("idleFrame").intValue;
            int completed = Property("completedFrame").intValue;

            Warn(idle < 0 || idle >= frameCount || completed < 0 || completed >= frameCount,
                "Idle or Completed Frame is outside the frame list and will be clamped.");
        }

        Section("Monster Animation", "monsterImage", "floatSpeed", "floatHeight");
        Require("monsterImage", "Assign the monster Image.");
    }
}

[CustomEditor(typeof(ScreenTransition)), CanEditMultipleObjects]
public class ScreenTransitionEditor : SectionedEditor
{
    public override bool RequiresConstantRepaint()
    {
        return Application.isPlaying;
    }

    protected override void DrawSections()
    {
        Section("Fade Settings", "fadeGroup", "fadeDuration", "blackScreenTime");
        Require("fadeGroup", "Assign the Canvas Group used for fading.");
    }

    protected override void DrawPlayModeTools()
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField(
            "Transitioning",
            ((ScreenTransition)target).IsTransitioning ? "Yes" : "No");
    }
}
