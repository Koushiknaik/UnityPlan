using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Era.Hud
{
    public static class TamerHudEditor
    {
        const string Action = "Style gameplay HUD";
        const string RootName = "Gameplay HUD";
        static readonly Vector2 TL = Vector2.up, TR = Vector2.one, BR = Vector2.right;
        static readonly Color32 Gold = new Color32(255,217,141,255);
        static readonly Color32 Cream = new Color32(255,249,229,255);
        static readonly Color32 Ice = new Color32(153,240,246,255);

        [MenuItem("Tools/Era of Tamers/Apply Gameplay HUD")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
            {
                Debug.LogWarning("Open the gameplay scene outside Play Mode and Prefab Mode.");
                return;
            }
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var candidates = scene.GetRootGameObjects()
                .SelectMany(o => o.GetComponentsInChildren<Canvas>(true))
                .Where(c => c.isRootCanvas && c.transform.Find("MainScreen")).ToArray();
            if (candidates.Length != 1)
            {
                Debug.LogWarning("Open village_sample with one Canvas containing MainScreen.");
                return;
            }
            var canvas = candidates[0].transform;
            var main = Need(canvas, "MainScreen");
            if (main.Find(RootName))
            {
                Selection.activeGameObject = main.Find(RootName).gameObject;
                Debug.Log("Gameplay HUD is already installed. Existing layout kept.");
                return;
            }
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(Action);
            try
            {
                Build(canvas, main);
                Undo.FlushUndoRecordObjects();
                Undo.CollapseUndoOperations(group);
                EditorSceneManager.MarkSceneDirty(scene);
                Selection.activeGameObject = main.Find(RootName).gameObject;
                Debug.Log("Gameplay HUD applied. Preview in Game view, then save or Undo.");
            }
            catch (Exception e)
            {
                Undo.FlushUndoRecordObjects();
                Undo.RevertAllDownToGroup(group);
                Debug.LogError("HUD changes rolled back. " + e);
            }
        }

        static RectTransform Need(Transform parent, string path)
        {
            var rt = parent.Find(path) as RectTransform;
            if (!rt) throw new InvalidOperationException("Missing " + parent.name + "/" + path);
            return rt;
        }

        static RectTransform Group(Transform parent, string name, bool responsive=false)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(obj, Action);
            var rt = (RectTransform)obj.transform;
            Undo.SetTransformParent(rt,parent,Action);
            Undo.RecordObject(rt,Action);
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;
            rt.anchoredPosition3D = Vector3.zero;
            if (responsive) Undo.AddComponent<TamerHudFrame>(obj);
            return rt;
        }

        static void Place(RectTransform rt, Vector2 corner, float x, float y, float w, float h, float scale=1)
        {
            Undo.RecordObject(rt,Action);
            rt.anchorMin = rt.anchorMax = rt.pivot = corner;
            rt.sizeDelta = new Vector2(w,h);
            rt.anchoredPosition3D = new Vector3(x,y,0);
            rt.localScale = new Vector3(scale,scale,1);
            PrefabUtility.RecordPrefabInstancePropertyModifications(rt);
        }

        static RectTransform Move(RectTransform rt, Transform group, Vector2 corner, float x, float y, float scale=1)
        {
            var size = rt.sizeDelta;
            Undo.SetTransformParent(rt,group,Action);
            Place(rt,corner,x,y,size.x,size.y,scale);
            return rt;
        }

        static void Label(RectTransform rt, float x, float y, float w, float h, float font, Color32 ink,
            TextAlignmentOptions alignment=TextAlignmentOptions.Left, bool wrap=false)
        {
            Place(rt,TL,x,-y,w,h);
            var label = rt.GetComponent<TMP_Text>();
            if (!label) throw new InvalidOperationException("Missing TMP label on " + rt.name);
            Undo.RecordObject(label,Action);
            label.margin = Vector4.zero;
            label.alignment = alignment;
            label.color = ink;
            label.enableAutoSizing = true;
            label.fontSizeMin = font * .73f;
            label.fontSizeMax = font;
            label.fontSize = font;
            label.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.raycastTarget = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(label);
        }

        static void Enamel(RectTransform host,bool journal)
        {
            var old = host.GetComponent<Image>();
            if (old)
            {
                Undo.RecordObject(old,Action);
                old.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(old);
            }
            var bg = Group(host,"Enamel");
            bg.SetAsFirstSibling();
            var plate = Undo.AddComponent<TamerHudPlate>(bg.gameObject);
            Undo.RecordObject(plate,Action);
            plate.raycastTarget = false;
            plate.journal = journal;
            plate.SetVerticesDirty();
        }

        static void Journal(RectTransform quest)
        {
            Place(quest,TL,38,-204,494,236);
            var panel = Need(quest,"GameObject");
            Enamel(panel,true);
            var title = Need(panel,"Title");
            Label(Need(title,"Heading"),76,8,390,43,29,Gold);
            var body = Need(panel,"QuestHolder");
            Place(body,TL,24,-70,446,152);
            Label(Need(body,"Quest Title"),0,0,350,38,29,Cream);
            Label(Need(body,"Text (TMP) (1)"),354,0,92,38,27,Ice,TextAlignmentOptions.Right);
            Label(Need(body,"Text (TMP)"),0,40,446,82,23,new Color32(213,234,237,255),TextAlignmentOptions.TopLeft,true);
            Label(Need(body,"Text (TMP) (2)"),0,124,446,26,20,Gold,TextAlignmentOptions.Left);
        }

        static void Build(Transform canvas, RectTransform main)
        {
            // Read the live slots by component. The scene also has a dormant
            // prototype named Monster, which must not become a fourth slot.
            var slots = main.Cast<Transform>().OfType<RectTransform>()
                .Where(t => t.GetComponent("SummonSlotUI") != null)
                .OrderBy(t => new SerializedObject(t.GetComponent("SummonSlotUI"))
                    .FindProperty("slotIndex").intValue).ToArray();
            if (slots.Length != 3) throw new InvalidOperationException("Expected three SummonSlotUI controls.");
            var root = Group(main,RootName,true);
            root.SetAsFirstSibling();
            var stats = Group(root,"01  Player and XP");
            var quests = Group(root,"02  Quest journal");
            var wallet = Group(root,"03  Currency");
            var nav = Group(root,"04  Navigation");
            var movement = Group(root,"05  Movement");
            var combat = Group(root,"06  Combat and interaction");
            var companions = Group(root,"07  Companions");
            var overlays = Group(root,"08  Skill wheel and evolution");

            var player = Move(Need(main,"BG"),stats,TL,40,-32,.94f);
            Enamel(player,false);
            Label(Need(player,"Player Level"),175,0,112,38,30,Gold,TextAlignmentOptions.Center);
            Label(Need(player,"PlayerName"),294,0,240,38,28,Cream);
            var xp = Move(Need(main,"Exp Bar"),stats,new Vector2(.5f,0),0,15,.81f);
            Label(Need(xp,"Text (TMP)"),290,8,290,44,26,Cream,TextAlignmentOptions.Center);
            Journal(Move(Need(main,"Questimage"),quests,TL,38,-204));

            foreach (string name in new[]{"Coin Holder","Gem Holder"})
            {
                var pill = Move(Need(main,name),wallet,new Vector2(.5f,1),name=="Coin Holder"?-108:108,-32);
                Label(Need(pill,"Text (TMP)"),43,6,111,40,25,Cream,TextAlignmentOptions.Center);
            }

            var menu = Move(Need(main,"MenuHolder"),nav,TR,-26,-4);
            var row = menu.GetComponent<HorizontalLayoutGroup>();
            if (row)
            {
                Undo.RecordObject(row,Action);
                row.spacing = 8;
                row.childForceExpandWidth = false;
                row.childAlignment = TextAnchor.MiddleRight;
                menu.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,510);
            }
            Move(Need(main,"MiniMap"),nav,TR,-44,-148,.85f);
            Move(Need(main,"JoystickArea"),movement,Vector2.zero,0,0);
            Move(Need(main,"AttackButton"),combat,BR,-46,40);
            Move(Need(main,"Interactable Button"),combat,BR,-472,130,1.12f);

            Vector2[] pos = { new Vector2(-72,272), new Vector2(-256,231), new Vector2(-304,72) };
            for (int i=0; i<slots.Length; i++)
            {
                var group = Group(companions,"Slot " + (i+1));
                var slot = Move(slots[i],group,BR,pos[i].x,pos[i].y,1.27f);
                Label(Need(slot,"Text (TMP)"),12,47,64,20,15,Cream,TextAlignmentOptions.Center);
            }
            Move(Need(main,"CompanionSkillWheel"),overlays,BR,-410,265,1.08f);
            Move(Need(main,"GameObject (1)"),overlays,TR,-316,-132);
            // Keep dialogue above the controls and preserve its stretch offsets.
            var dialogue = Need(main,"NPC DIlog");
            Undo.SetTransformParent(dialogue,Group(root,"09  Dialogue"),Action);

            // This panel has a separate lifetime from MainScreen.
            var button = canvas.Find("CombotTaticButton") as RectTransform;
            var panel = canvas.Cast<Transform>().OfType<RectTransform>()
                .FirstOrDefault(t => t.name.Trim()=="CombatTacticsPanel");
            if (button && panel)
            {
                var tactics = Group(canvas,"Companion tactics",true);
                tactics.SetSiblingIndex(button.GetSiblingIndex());
                Move(button,tactics,BR,-42,396,.94f);
                Move(panel,tactics,TR,-315,-195);
            }
        }
    }
}
