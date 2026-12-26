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
        const string Folder = "Assets/Game/UI/HUD/Art/";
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
            target.preserveAspect = target.type == Image.Type.Simple;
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

        static Sprite Artwork(string key)
        {
            var art=AssetDatabase.LoadAssetAtPath<Sprite>(Folder+key+".png");
            if (!art) throw new InvalidOperationException("Missing artwork: "+key);
            return art;
        }

        static void Accent(Transform node,float size)
        {
            var glow=node.GetComponent<TamerGlint>();
            if (!glow) glow=Undo.AddComponent<TamerGlint>(node.gameObject);
            Undo.RecordObject(glow,Action);
            glow.star=Artwork("Gleam");
            glow.diameter=size;
            Finish(glow);
        }

        static void Place(RectTransform rt,float x,float y,float width,float height)
        {
            Undo.RecordObject(rt,Action);
            rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(.5f,1);
            rt.sizeDelta=new Vector2(width,height);
            rt.anchoredPosition=new Vector2(x,y);
            Finish(rt);
        }

        static Image Decoration(Transform parent,string name)
        {
            var child=parent.Find(name);
            if (child) return child.GetComponent<Image>();
            var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image),typeof(LayoutElement));
            go.layer=parent.gameObject.layer;
            Undo.RegisterCreatedObjectUndo(go,Action);
            Undo.SetTransformParent(go.transform,parent,Action);
            go.transform.localScale=Vector3.one;
            go.transform.localRotation=Quaternion.identity;
            go.GetComponent<LayoutElement>().ignoreLayout=true;
            go.transform.SetAsFirstSibling();
            var image=go.GetComponent<Image>();
            image.raycastTarget=false;
            return image;
        }

        static void Banner(Transform root,string path,string art,float w,float h,float y)
        {
            var host=Child(root,path);
            if (!host) { Debug.LogWarning("Missing title "+path,root); return; }
            var label=host.GetComponentInChildren<TextMeshProUGUI>(true);
            if (!label) return;
            Image image=host.GetComponent<Image>();
            if (!image) image=Decoration(host,"Title artwork");
            Paint(image,Artwork(art));
            var rt=image.rectTransform;
            if (art=="Monsters")
            {
                Undo.RecordObject(rt,Action);
                rt.sizeDelta=new Vector2(w,h);
                Finish(rt);
            }
            else Place(rt,0,y,w,h);
            Undo.RecordObject(label,Action);
            label.enabled=false;
            Finish(label);
            if (art=="Reconstruction" && host.Find("Image") is Transform badge)
            {
                var old=badge.GetComponent<Image>();
                if (old) { Undo.RecordObject(old,Action); old.enabled=false; Finish(old); }
            }
            Accent(rt,h*.39f);
        }

        static void LiveHeading(Transform root,string path,float width,float y)
        {
            var target=Child(root,path);
            if (!target) return;
            var label=target.GetComponent<TextMeshProUGUI>();
            if (!label) return;
            var image=Decoration(target.parent,"Title artwork");
            Paint(image,Artwork("Laurel"));
            float height = 104f;
            float bannerWidth = Mathf.Min(width,height*image.sprite.rect.width/image.sprite.rect.height);
            Place(image.rectTransform,0,y,bannerWidth,height);
            Place(label.rectTransform,0,y-39,bannerWidth*.665f,44);
            Undo.RecordObject(label,Action);
            label.alignment=TextAlignmentOptions.Center;
            label.enableAutoSizing=true;
            label.fontSizeMin=15;
            label.fontSizeMax=31;
            label.margin=Vector4.zero;
            Finish(label);
            Accent(image.transform,34);
        }

        static void Polish(Transform root,string key)
        {
            switch (key)
            {
                case "Invotory": Banner(root,"Frame/Heading","Inventory",526,128,80); break;
                case "MonsterContener": Banner(root,"Title","Monsters",369,91,0); break;
                case "MonsterReconstructionPanel": Banner(root,"Frame/Heading","Reconstruction",806,144,18); break;
                case "EvolutionUI": Banner(root,"Background/Frame/Tittle","Evolution",740,132,73); break;
                case "CombatTacticsPanel": Banner(root,"Image/Title","Tactics",382,73,10); break;
                case "DeathPanel": Banner(root,"Image (1)","Defeat",804,196,-299); break;
                case "Conformation": LiveHeading(root,"Confromation/Text (TMP) (1)",498,39); break;
                case "EvolutionResultUI": LiveHeading(root,"ResultPanel/TittleText",578,42); break;
                case "TargetSelection":
                    var heading=Child(root,"Image/Image");
                    if (heading && heading.TryGetComponent<Image>(out var header))
                    {
                        Paint(header,Artwork("Laurel"));
                        var title=header.GetComponentInChildren<TextMeshProUGUI>(true);
                        if (title)
                        {
                            Undo.RecordObject(title,Action);
                            title.text="Select Target";
                            title.alignment=TextAlignmentOptions.Center;
                            title.fontSizeMax=22;
                            title.fontSizeMin=14;
                            title.enableAutoSizing=true;
                            Place(title.rectTransform,0,-25,216,30);
                            Finish(title);
                        }
                        Accent(header.transform,25);
                    }
                    break;
            }
            if (key=="CompanionSkillWheel") return;
            foreach (var button in root.GetComponentsInChildren<Button>(true))
            {
                if (button.GetComponentInParent<ScrollRect>(true) || button.GetComponent<TamerPress>()) continue;
                Undo.AddComponent<TamerPress>(button.gameObject);
            }
        }

        public static void Navigation(Transform canvas)
        {
            var menu=canvas.Find("MainScreen/Gameplay HUD/04  Navigation/MenuHolder");
            if (!menu) return;
            string[] names={"Map","Map (1)","Map (2)","Map (3)","Menu"};
            string[] assets={"Scroll","Bestiary","Bag","Atlas","Gear"};
            for (int i=0;i<names.Length;i++)
            {
                var obj=menu.Find(names[i]+"/Image");
                if (!obj || !obj.TryGetComponent<Image>(out var img)) continue;
                Paint(img,Artwork(assets[i]));
                float d=i==4?68:56;
                Place(img.rectTransform,0,i==4?-11:-6,d,d);
                if (!obj.parent.GetComponent<TamerPress>() && obj.parent.GetComponent<Button>())
                    Undo.AddComponent<TamerPress>(obj.parent.gameObject);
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
                    if (role=="Accept" || role=="Choice" ||
                        (role=="Action" && image.GetComponent<Button>() && image.GetComponentInChildren<TextMeshProUGUI>(true) && image.rectTransform.sizeDelta.x>=140))
                    {
                        // Reserve a full jewel at both ends. Narrow and icon-bearing
                        // controls use the compact nine-slice at its original proportions.
                        Rect box = image.rectTransform.rect;
                        bool wide = box.height > 0 && box.width >= 4.45f*box.height &&
                            node.childCount==1 && !node.GetComponentInParent<LayoutGroup>(true);
                        if (wide)
                        {
                            Paint(image,Artwork(role=="Accept" ? "Golden" : "Lapis"));
                            // Sprite is 200 PPU. Match the horizontal cap scale to
                            // the rendered height, including the canvas reference PPU.
                            var canvasScaler = canvas.GetComponent<CanvasScaler>();
                            float reference = canvasScaler ? canvasScaler.referencePixelsPerUnit : 100f;
                            image.pixelsPerUnitMultiplier = image.sprite.rect.height * reference /
                                (box.height * image.sprite.pixelsPerUnit);
                            Finish(image);
                        }
                        else Paint(image,sprite);
                        var label=image.GetComponentInChildren<TextMeshProUGUI>(true);
                        if (label && label.transform.parent==node && node.childCount==1)
                        {
                            Undo.RecordObject(label,Action);
                            float inset=wide ? box.height*1.02f : 10f;
                            label.margin=new Vector4(inset,0,inset,0);
                            label.enableAutoSizing=true;
                            label.fontSizeMin=14;
                            label.fontSizeMax=Mathf.Clamp(label.fontSize,20,30);
                            Finish(label);
                        }
                    }
                    else Paint(image,sprite);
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
                Polish(root,key);
                screens++;
            }
            var scalerCanvas = canvas.GetComponent<Canvas>();
            if (scalerCanvas && scalerCanvas.renderMode != RenderMode.WorldSpace)
            {
                Undo.RecordObject(scalerCanvas,Action);
                scalerCanvas.pixelPerfect = true;
                Finish(scalerCanvas);
            }
            Debug.Log($"Winged UI applied to {screens}/{Panels.Count} screen groups and {count} images. Skipped {missing} objects. Save the scene to keep these changes.",canvas);
        }
    }
}
