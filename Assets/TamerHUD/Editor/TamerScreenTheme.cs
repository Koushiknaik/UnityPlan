using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Era.Hud
{
    // Editor only. Paths are relative to the relevant controller, so moving
    // the controller under an organisational parent keeps its bindings intact.
    internal static class TamerScreenTheme
    {
        const string Action = "Apply full game UI";
        const string Folder = "Assets/TamerHUD/Art/";
        static readonly Dictionary<string,string[]> Panels = new Dictionary<string,string[]>
        {
            ["Invotory"] = new[]
            {
                "Cell|Coin Holder (1)",
                "Cell|Gem Holder (1)",
                "Socket|CloseButton",
                "Royal|Frame",
                "Inset|Frame/CharacterStats",
                "Cell|Frame/CharacterStats/Character Heading",
                "Action|Frame/Heading",
                "Inset|Frame/InventrySlotHolder",
                "Inset|Frame/InventrySlotHolder/Down Panel/Image",
                "Inset|Frame/Detils",
                "Action|Frame/Detils/Heading",
                "Inset|Frame/Detils/Description",
                "Accept|Frame/Detils/Button/Use",
                "Danger|Frame/Detils/Button/Discard (1)",
                "Action|Frame/ButtonHolder/Button",
                "Action|Frame/ButtonHolder/Button (1)",
                "Action|Frame/ButtonHolder/Button (3)",
                "Action|Frame/ButtonHolder/Button (2)",
                "Action|Frame/ButtonHolder/Button (5)",
                "Action|Frame/ButtonHolder/Button (4)",
            },
            ["MonsterReconstructionPanel"] = new[]
            {
                "Royal|Frame",
                "Action|Frame/Heading",
                "Socket|Frame/CloseButton",
                "Inset|Frame/MonsterCardsPanel",
                "Inset|Frame/Select CardPanel",
                "Inset|Frame/Select CardPanel/SelectCardHolder",
                "Cell|Frame/Select CardPanel/Tilmer Frame",
                "Danger|Frame/Button",
                "Accept|Frame/Button (1)",
            },
            ["MonsterContener"] = new[]
            {
                "Back|BackButton",
                "Action|Title",
                "Action|Button Holder/Info Button",
                "Action|Button Holder/Skill Button",
                "Action|Button Holder/Bond Button",
                "Action|Button Holder/Lore Button",
                "Inset|All Monsters/Image",
                "Cell|All Monsters/Image/Image",
                "Cell|All Monsters/Image/Image (1)",
                "Cell|All Monsters/Image/Image (2)",
                "Cell|All Monsters/Image/Image (3)",
                "Cell|All Monsters/Image/Image (4)",
                "Cell|All Monsters/Image/Image (5)",
                "Cell|All Monsters/Image/Image (6)",
                "Cell|All Monsters/Image/Image (7)",
                "Cell|All Monsters/Image/Image (8)",
                "Inset|All Monsters/Image (1)",
                "Inset|MonsterDetils (1)/MonsterDetils",
                "Cell|MonsterDetils (1)/GameObject/Level",
                "Cell|MonsterDetils (1)/GameObject (1)/Image",
                "Cell|MonsterDetils (1)/GameObject (1)/Image (1)",
                "Cell|MonsterDetils (1)/GameObject (1)/Image (2)",
                "Cell|MonsterDetils (1)/GameObject (1)/Image (3)",
                "Action|Showcase/Name",
                "Royal|Details",
                "Inset|Details/Title",
                "Action|Details/Title/DetilsButton",
                "Action|Details/Title/Skill Button",
                "Action|Details/Title/Bond Button",
                "Action|Details/Title/Lore Button",
                "Inset|Details/Skill Panel/Detils of skill/Frame",
                "Action|Details/Skill Panel/Detils of skill/Frame/GameObject (1)/Button",
                "Action|Details/Skill Panel/Detils of skill/Frame/GameObject (1)/Button (1)",
                "Inset|Details/Image/Description",
                "Royal|Image",
                "Cell|Image/Showing/Party Slot_1 ",
                "Cell|Image/Showing/Party Slot_2",
                "Cell|Image/Showing/Party Slot_3",
                "Action|Image/RawImage",
                "Royal|Details (2)",
                "Inset|Details (2)/GameObject/All",
                "Royal|Details (2)/GameObject (1)",
                "Cell|Details (2)/Image",
            },
            ["TargetSelection"] = new[]
            {
                "Royal|Image",
                "Inset|Image/Detils",
                "Inset|Image/Detils/Detils",
                "Inset|Image/Users",
                "Choice|Image/Button",
            },
            ["Conformation"] = new[]
            {
                "Royal|Confromation",
                "Accept|Confromation/Button Holder/Yes",
                "Action|Confromation/Button Holder/No",
                "Action|Confromation/Minus",
                "Action|Confromation/Max",
                "Action|Confromation/Min",
                "Action|Confromation/Plus",
            },
            ["DeathPanel"] = new[]
            {
                "Danger|Image (1)",
                "Socket|Image#2",
            },
            ["EvolutionUI"] = new[]
            {
                "Royal|Background/Frame",
                "Action|Background/Frame/Tittle",
                "Inset|Background/Frame/GameObject/Image",
                "Inset|Background/Frame/GameObject/Image#1",
                "Inset|Background/Frame/GameObject (1)/GameObject (2)/OriginalMonsterIcon/Image",
                "Inset|Background/Frame/GameObject (1)/GameObject (2)/EvolvedMonsterIcon/Image (1)",
                "Inset|Background/Frame/GameObject (1)/GameObject (2)/Image",
                "Cell|Background/Frame/GameObject (1)/GameObject (2)/Image/Image",
                "Inset|Background/Frame/GameObject (1)/GameObject (1)/Image",
                "Cell|Background/Frame/GameObject (1)/DownPanle/RequrementHolder",
                "Cell|Background/Frame/GameObject (1)/DownPanle/Image (2)",
                "Cell|Background/Frame/GameObject (1)/DownPanle/Image (1)",
                "Cell|Background/Frame/GameObject (1)/DownPanle/Image (1)/RequrireLevel (2)/Image",
                "Cell|Background/Frame/GameObject (1)/DownPanle/Image (1)/RequrireLevel (3)/Image",
                "Cell|Background/Frame/GameObject (1)/DownPanle/Image (1)/RequrireLevel (4)/Image",
                "Accept|Background/Frame/GameObject (1)/DownPanle/Button",
                "Inset|Background/Frame/GameObject (1)/DownPanle/Image",
                "Socket|Background/Image",
            },
            ["EvolutionResultUI"] = new[]
            {
                "Royal|ResultPanel/Background",
                "Choice|ResultPanel/Button",
            },
            ["Notificationmanager"] = new[]
            {
                "Speech|Image",
            },
            ["CombatTacticsPanel"] = new[]
            {
                "Royal|Image",
                "Socket|Image/Title/Button",
                "Socket|Image/GameObject/MonsterSlot/Button Holer/Button",
                "Socket|Image/GameObject/MonsterSlot/Button Holer/Button (1)",
                "Socket|Image/GameObject/MonsterSlot/Button Holer/Button (2)",
                "Socket|Image/GameObject/MonsterSlot/Button Holer/Button (3)",
                "Socket|Image/GameObject/MonsterSlot (1)/Button Holer/Button",
                "Socket|Image/GameObject/MonsterSlot (1)/Button Holer/Button (1)",
                "Socket|Image/GameObject/MonsterSlot (1)/Button Holer/Button (2)",
                "Socket|Image/GameObject/MonsterSlot (1)/Button Holer/Button (3)",
                "Socket|Image/GameObject/MonsterSlot (2)/Button Holer/Button",
                "Socket|Image/GameObject/MonsterSlot (2)/Button Holer/Button (1)",
                "Socket|Image/GameObject/MonsterSlot (2)/Button Holer/Button (2)",
                "Socket|Image/GameObject/MonsterSlot (2)/Button Holer/Button (3)",
            },
            ["NPC DIlog"] = new[]
            {
                "Speech|GameObject/Panel",
                "Accept|GameObject/Button",
                "Socket|GameObject/Close",
            },
            ["GameObject (1)"] = new[]
            {
                "Action|EvolutionToggleButton",
                "Inset|GameObject/Image",
                "Socket|GameObject/Close",
            },
            ["CompanionSkillWheel"] = new[]
            {
                "Wheel|BG",
                "Rune|sLOT",
                "Rune|sLOT (1)",
                "Rune|sLOT (2)",
                "Rune|sLOT (3)",
            },
        };

        static Transform Child(Transform parent,string path)
        {
            foreach (var segment in path.Split('/'))
            {
                int index = segment.LastIndexOf('#');
                string name = index < 0 ? segment : segment.Substring(0,index);
                int skip = index < 0 ? 0 : int.Parse(segment.Substring(index+1));
                Transform found = null;
                foreach (Transform child in parent)
                    if (child.name == name && skip-- == 0) { found = child; break; }
                if (!found) return null;
                parent = found;
            }
            return parent;
        }

        static void Finish(UnityEngine.Object obj)
        {
            EditorUtility.SetDirty(obj);
            if (PrefabUtility.IsPartOfPrefabInstance(obj))
                PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
        }

        static void Paint(Image target,Sprite sprite)
        {
            Undo.RecordObject(target,Action);
            target.sprite = sprite;
            target.type = sprite.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple;
            target.pixelsPerUnitMultiplier = 1;
            target.preserveAspect = false;
            target.useSpriteMesh = false;
            target.fillCenter = true;
            target.color = Color.white;
            target.SetAllDirty();
            Finish(target);
        }

        static void Typography(Transform root,HashSet<Transform> primary)
        {
            foreach (var label in root.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                var parent = label.transform.parent;
                bool dark = primary.Contains(parent);
                bool heading = label.name.StartsWith("Title") || label.name.StartsWith("Tittle")
                    || parent.name == "Heading" || parent.name == "Tittle"
                    || label.text == "Combat Tactics" || label.text == "Currnet Party"
                    || label.name == "NPC name";
                Undo.RecordObject(label,Action);
                switch (label.text)
                {
                    case "Matrials": label.text = "Materials"; break;
                    case "Wepons": label.text = "Weapons"; break;
                    case "Currnet Party": label.text = "Current Party"; break;
                    case "You Dead": label.text = "Defeated"; break;
                    case "Conformation": label.text = "Confirmation"; break;
                    case "Statinory": label.text = "Stationary"; break;
                    case "UnSummon": label.text = "Unsummon"; break;
                }
                if (root.name == "DeathPanel" && !string.IsNullOrEmpty(label.text) && label.text.StartsWith("Reviveing"))
                    label.text = "Returning to the recovery point…";
                // Preserve meaningful status colours and all runtime label bindings.
                Color old = label.color;
                if (dark || heading || old.maxColorComponent < .53f ||
                    Mathf.Max(old.r,old.g,old.b)-Mathf.Min(old.r,old.g,old.b)<.12f)
                {
                    Color ink = dark ? new Color32(54,31,13,255) :
                        heading ? new Color32(255,218,143,255) : new Color32(242,247,247,255);
                    ink.a = old.a;
                    label.color = ink;
                    label.enableVertexGradient = false;
                }
                if (heading || dark) label.fontStyle |= FontStyles.Bold;
                // Use the existing SDF font, measuring against the original box.
                if (label.fontSize>=14 && !label.enableAutoSizing &&
                    (heading || parent.GetComponent<Button>() || root.name=="NPC DIlog"))
                {
                    float size = label.fontSize;
                    label.fontSizeMin = size*.85f;
                    label.fontSizeMax = Mathf.Max(size,Mathf.Min(heading?36:26,size*1.18f));
                    label.enableAutoSizing = true;
                }
                Finish(label);
            }
        }

        public static void Apply(Transform canvas)
        {
            var art = new Dictionary<string,Sprite>();
            int count = 0, screens = 0, missing = 0;
            foreach (var root in canvas.GetComponentsInChildren<RectTransform>(true))
            {
                string key = root.name.Trim();
                if (!Panels.TryGetValue(key,out var rules)) continue;
                if (key=="GameObject (1)" && !root.GetComponent("EvolutionProgressUI")) continue;
                var primary = new HashSet<Transform>();
                foreach (string rule in rules)
                {
                    var parts = rule.Split('|');
                    string role = parts[0];
                    var node = Child(root,parts[1]);
                    Image image = node ? node.GetComponent<Image>() : null;
                    if (!image || image.type==Image.Type.Filled || image.GetComponent<Mask>())
                    {
                        missing++;
                        Debug.LogWarning("UI skipped " + key + "/" + parts[1],root);
                        continue;
                    }
                    if (!art.TryGetValue(role,out var sprite))
                    {
                        sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Folder+role+".png");
                        if (!sprite) throw new InvalidOperationException("Missing UI sprite " + role);
                        art.Add(role,sprite);
                    }
                    Paint(image,sprite);
                    if (role=="Accept") primary.Add(node);
                    if (role=="Wheel")
                    {
                        var rt = image.rectTransform;
                        Undo.RecordObject(rt,Action);
                        rt.sizeDelta = Vector2.one*416;
                        Finish(rt);
                        var duplicate = root.Find("BG (1)");
                        var rim = duplicate ? duplicate.GetComponent<Image>() : null;
                        if (rim) { Undo.RecordObject(rim,Action); rim.enabled=false; Finish(rim); }
                    }
                    count++;
                }
                Typography(root,primary);
                screens++;
            }
            var scalerCanvas = canvas.GetComponent<Canvas>();
            if (scalerCanvas && scalerCanvas.renderMode != RenderMode.WorldSpace)
            {
                Undo.RecordObject(scalerCanvas,Action);
                scalerCanvas.pixelPerfect = true;
                Finish(scalerCanvas);
            }
            Debug.Log($"Full UI applied to {screens}/{Panels.Count} screen groups and {count} images. Skipped {missing} objects. Save the scene to keep these changes.",canvas);
        }
    }
}
