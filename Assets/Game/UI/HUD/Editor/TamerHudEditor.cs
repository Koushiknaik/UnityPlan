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
        public static void Apply() => Install(false);

        [MenuItem("Tools/Era of Tamers/Apply Full Game UI")]
        public static void ApplyFull() => Install(true);

        static void Install(bool full)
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
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(Action);
            try
            {
                if (!main.Find(RootName)) Build(canvas, main);
                var hud = Need(main,RootName);
                var journal = hud.Find("02  Quest journal/Questimage/GameObject");
                var existing = journal ? journal.GetComponent<Image>() : null;
                if (!full || !existing || !existing.enabled || !existing.sprite ||
                    AssetDatabase.GetAssetPath(existing.sprite) != Art + "Journal.png")
                    Upgrade(canvas,hud);
                var panel=Need(hud,"02  Quest journal/Questimage/GameObject");
                Label(Need(panel,"Title/Heading"),80,22,348,42,27,Gold,TextAlignmentOptions.Center);
                var body=Need(panel,"QuestHolder");
                Place(body,TL,26,-73,456,154);
                Label(Need(body,"Text (TMP) (2)"),22,120,400,28,20,Gold);
                // Apply the same fit to installations that already have the HUD.
                foreach (var image in hud.GetComponentsInChildren<Image>(true))
                {
                    if (!image.sprite || image.type != Image.Type.Simple || image.preserveAspect) continue;
                    string path = AssetDatabase.GetAssetPath(image.sprite);
                    if (!path.StartsWith(Art,StringComparison.Ordinal) ||
                        path==Art+"Track.png" || path==Art+"Xp.png" || path==Art+"Journey.png") continue;
                    Undo.RecordObject(image,Action);
                    image.preserveAspect = true;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(image);
                }
                TamerScreenTheme.Navigation(canvas);
                if (full) TamerScreenTheme.Apply(canvas);
                Undo.FlushUndoRecordObjects();
                Undo.CollapseUndoOperations(group);
                EditorSceneManager.MarkSceneDirty(scene);
                Selection.activeGameObject = main.Find(RootName).gameObject;
                if (!full) Debug.Log("Winged HUD applied. Preview in Game view, then save or Undo.");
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

        const string Art = "Assets/Game/UI/HUD/Art/";

        static Image Skin(RectTransform rt,string asset,bool filled=false)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art + asset + ".png");
            if (!sprite) throw new InvalidOperationException("Sprite import missing for " + asset);
            var image = rt.GetComponent<Image>();
            if (!image) throw new InvalidOperationException("Missing Image on " + rt.name);
            Undo.RecordObject(image,Action);
            image.enabled = true;
            image.overrideSprite = null;
            image.sprite = sprite;
            image.type = filled ? Image.Type.Filled : Image.Type.Simple;
            if (filled)
            {
                image.fillMethod = Image.FillMethod.Horizontal;
                image.fillOrigin = (int)Image.OriginHorizontal.Left;
            }
            image.useSpriteMesh = false;
            image.preserveAspect = !filled && asset!="Track" && asset!="Xp" && asset!="Journey";
            image.color = Color.white;
            image.SetAllDirty();
            PrefabUtility.RecordPrefabInstancePropertyModifications(image);
            return image;
        }

        static void Hide(RectTransform parent,string name)
        {
            var t = parent.Find(name);
            if (!t || !t.gameObject.activeSelf) return;
            Undo.RecordObject(t.gameObject,Action);
            t.gameObject.SetActive(false);
        }

        static void Bar(RectTransform player,string name,float y,string sprite)
        {
            var holder = Need(player,name);
            Place(holder,TL,170,-y,372,42);
            var bar = Need(holder,"Health Bar");
            Place(bar,TL,0,0,372,42);
            var track = Need(bar,"BGFIller");
            Skin(track,"Track");
            Place(track,TL,0,0,372,42);
            var fill = Need(bar,"Filler");
            Skin(fill,sprite,true);
            Place(fill,TL,8,-7,356,28);
            Place(Need(bar,"Icon"),TL,-14,2,46,46);
            Label(bar.GetComponentInChildren<TMP_Text>(true).rectTransform,38,2,300,38,24,Cream,TextAlignmentOptions.Center);
        }

        static void Upgrade(Transform canvas,RectTransform root)
        {
            var player = Need(root,"01  Player and XP/BG");
            Hide(player,"Enamel");
            Skin(player,"Vitals").raycastTarget = false;
            Place(player,TL,38,-28,554,158);
            Hide(player,"Saprator");
            Hide(player,"Saprator (1)");
            Place(Need(player,"Image"),TL,-13,10,184,178);
            Label(Need(player,"Player Level"),172,4,100,36,27,Gold,TextAlignmentOptions.Center);
            Label(Need(player,"PlayerName"),285,4,245,36,29,Cream);
            Bar(player,"Heath",47,"Life");
            Bar(player,"Stamina",98,"Energy");

            var quest = Need(root,"02  Quest journal/Questimage");
            var panel = Need(quest,"GameObject");
            Hide(panel,"Enamel");
            Skin(panel,"Journal").raycastTarget = false;
            Place(quest,TL,38,-204,508,240);
            Hide(Need(panel,"Title"),"Exptnatinarly mark bg");
            Label(Need(panel,"Title/Heading"),68,10,410,44,29,Gold);
            var body = Need(panel,"QuestHolder");
            Place(body,TL,26,-69,456,156);
            Label(Need(body,"Quest Title"),0,0,354,40,30,Cream);
            Label(Need(body,"Text (TMP) (1)"),359,0,97,40,28,Ice,TextAlignmentOptions.Right);
            Label(Need(body,"Text (TMP)"),0,44,456,82,24,new Color32(222,239,245,255),TextAlignmentOptions.TopLeft,true);
            Label(Need(body,"Text (TMP) (2)"),0,124,456,28,21,Gold);

            var xp = Need(root,"01  Player and XP/Exp Bar");
            Place(xp,new Vector2(.5f,0),0,20,772,44);
            var track = Need(xp,"Frame");
            Skin(track,"Journey");
            Place(track,TL,0,0,772,44);
            Undo.RegisterFullObjectHierarchyUndo(xp.gameObject,Action);
            track.SetAsFirstSibling();
            var mask = Need(xp,"Masking");
            Place(mask,TL,14,-9,744,26);
            Skin(mask,"Xp");
            var clip = mask.GetComponent<Mask>();
            if (clip) { Undo.RecordObject(clip,Action); clip.showMaskGraphic = false; }
            var fill = Need(mask,"Filler");
            Skin(fill,"Xp",true);
            Place(fill,TL,0,0,744,26);
            Label(Need(xp,"Text (TMP)"),236,2,300,40,23,Cream,TextAlignmentOptions.Center);
            Label(Need(xp,"Text (TMP) (1)"),40,1,78,42,21,Cream,TextAlignmentOptions.Center);

            foreach (var name in new[]{"Coin Holder","Gem Holder"})
            {
                var pill = Need(root,"03  Currency/"+name);
                Skin(pill,"Wallet");
                Place(pill,new Vector2(.5f,1),name=="Coin Holder"?-111:111,-24,210,58);
                Label(Need(pill,"Text (TMP)"),49,6,112,46,25,Cream,TextAlignmentOptions.Center);
            }
            var menu = Need(root,"04  Navigation/MenuHolder");
            foreach (RectTransform tile in menu)
            {
                if (!tile.GetComponent<Button>()) continue;
                Skin(tile,"Menu");
                var caption = tile.GetComponentInChildren<TMP_Text>(true);
                if (caption) Label(caption.rectTransform,4,59,87,26,21,Cream,TextAlignmentOptions.Center);
                var icon = tile.Find("Image") as RectTransform;
                if (icon) Place(icon,TL,caption?23:19,caption?-10:-17,caption?49:57,caption?49:57);
            }
            var map = Need(root,"04  Navigation/MiniMap");
            var ring = Need(map,"Srouding");
            Skin(ring,"Compass");
            Place(ring,Vector2.one*.5f,0,0,300,300);
            Place(Need(map,"Plus"),Vector2.zero,13,13,62,62);
            Place(Need(map,"Minus"),BR,-13,13,62,62);

            var stick = Need(root,"05  Movement/JoystickArea/Joystikc");
            Skin(Need(stick,"BG"),"Pad");
            Skin(Need(stick,"Handle"),"Thumb");
            var attack = Need(root,"06  Combat and interaction/AttackButton");
            var plate = Need(attack,"BG ");
            Skin(plate,"Strike").raycastTarget = true;
            Place(plate,TL,0,0,198,198);
            var blade = Need(attack,"Icon");
            Skin(blade,"Blade");
            Place(blade,TL,33,-33,132,132);
            Hide(attack,"Frame");
            for (int i=1;i<=3;i++)
            {
                var slot = (RectTransform)Need(root,"07  Companions/Slot "+i).GetChild(0);
                Skin(Need(slot,"BG "),"Medal");
                Label(Need(slot,"Text (TMP)"),8,47,67,21,16,Cream,TextAlignmentOptions.Center);
            }
            var tactics = canvas.Find("Companion tactics/CombotTaticButton") as RectTransform;
            if (tactics)
            {
                Skin(tactics,"Guard");
                Hide(tactics,"Image");
            }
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
            Label(Need(player,"Player Level"),175,0,112,38,30,Gold,TextAlignmentOptions.Center);
            Label(Need(player,"PlayerName"),294,0,240,38,28,Cream);
            var xp = Move(Need(main,"Exp Bar"),stats,new Vector2(.5f,0),0,15,.81f);
            Label(Need(xp,"Text (TMP)"),290,8,290,44,26,Cream,TextAlignmentOptions.Center);
            Move(Need(main,"Questimage"),quests,TL,38,-204);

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
