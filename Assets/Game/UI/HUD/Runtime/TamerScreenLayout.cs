using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Era.Hud
{
    // The existing serialized controls keep their events, references and sibling order.
    [DisallowMultipleComponent]
    public sealed class TamerScreenLayout : MonoBehaviour
    {
        RectTransform canvas;
        Rect safe;
        Vector2 size, pixels;
        static readonly Vector2 Center = Vector2.one * .5f;
        readonly System.Collections.Generic.List<CanvasGroup> gameplay = new();
        RectTransform conversation, wheel, commands;
        CanvasGroup tacticsGroup, evolutionGroup;
        int visibleState=-1;

        void Awake()
        {
            canvas = (RectTransform)transform;
            var scaler = GetComponent<CanvasScaler>();
            if (scaler)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1000);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            }
            Arrange(canvas);
            var hud=R(canvas,"MainScreen/Gameplay HUD");
            conversation=R(hud,"09  Dialogue/NPC DIlog/GameObject");
            wheel=R(hud,"08  Skill wheel and evolution/CompanionSkillWheel");
            commands=R(canvas,"MainScreen/Companion tactics/ CombatTacticsPanel/Image");
            if (hud) foreach(RectTransform section in hud)
                if (!section.name.StartsWith("09 ")) gameplay.Add(section.gameObject.AddComponent<CanvasGroup>());
            var tactics=R(canvas,"MainScreen/Companion tactics");
            var evolution=R(hud,"08  Skill wheel and evolution/GameObject (1)");
            if(tactics) tacticsGroup=tactics.gameObject.AddComponent<CanvasGroup>();
            if(evolution) evolutionGroup=evolution.gameObject.AddComponent<CanvasGroup>();
            LateUpdate();
        }

        static void Show(CanvasGroup group,bool show)
        {
            if(!group) return;
            group.alpha=show?1:0;
            group.interactable=group.blocksRaycasts=show;
        }

        // Keep ongoing cooldowns and evolution timers running behind the front panel.
        void RefreshLayers()
        {
            bool talking=conversation && conversation.gameObject.activeInHierarchy;
            bool choosing=wheel && wheel.gameObject.activeInHierarchy;
            bool givingOrders=commands && commands.gameObject.activeInHierarchy;
            int state=(talking?1:0)|(choosing?2:0)|(givingOrders?4:0);
            if(state==visibleState) return;
            visibleState=state;
            foreach(var group in gameplay) Show(group,!talking);
            Show(tacticsGroup,!talking && !choosing);
            Show(evolutionGroup,!talking && !choosing && !givingOrders);
        }

        void LateUpdate()
        {
            RefreshLayers();
            Vector2 screen = new Vector2(Screen.width, Screen.height);
            if (size == canvas.rect.size && pixels == screen && safe == Screen.safeArea) return;
            size = canvas.rect.size;
            pixels = screen;
            safe = Screen.safeArea;
            if (screen.x <= 0 || screen.y <= 0 || size.x <= 0 || size.y <= 0) return;
            var units = size / screen;
            Fit(canvas, new Rect(safe.position * units, safe.size * units));
        }

        // Use one coordinate system for full-screen menus. Their backgrounds still
        // extend to the physical edges, including around cutouts and on tablets.
        public static void Fit(RectTransform root, Rect available)
        {
            Vector2 view = root.rect.size;
            if (available.width <= 0 || available.height <= 0) available = new Rect(Vector2.zero, view);
            Vector2 offset = available.center - view * .5f;
            float scale = Mathf.Min(available.width / 1920, available.height / 1000);
            foreach (string key in new[]{"Invotory","MonsterContener","MonsterReconstructionPanel","EvolutionUI"})
            {
                var panel = R(root,key);
                if (!panel) continue;
                Box(panel,offset.x,offset.y,1920,1000);
                panel.localScale = new Vector3(scale,scale,1);
                var bg = R(panel,key=="Invotory" || key=="MonsterContener" ? "BG" : "Background");
                if (!bg) continue;
                Vector2 cover = view / scale;
                var art = bg.GetComponent<Image>();
                if (art && art.sprite && art.type == Image.Type.Simple)
                {
                    var original = art.sprite.rect.size;
                    cover = original * Mathf.Max(cover.x/original.x,cover.y/original.y);
                }
                Box(bg,-offset.x/scale,-offset.y/scale,cover.x,cover.y);
                // Evolution nests its controls inside the backdrop.
                if (key=="EvolutionUI")
                {
                    var center = offset/scale;
                    Box(R(bg,"Frame"),center.x,center.y-26,1604,788);
                    Box(R(bg,"Image"),center.x+767,center.y+342,72,72);
                }
            }
            foreach (string path in new[]{"TargetSelection/Image","Conformation/Confromation","EvolutionResultUI"})
            {
                var dialog = R(root,path);
                if (!dialog) continue;
                dialog.anchoredPosition = offset;
                dialog.localScale = Vector3.one * Mathf.Min(1,available.width/1020,available.height/730);
            }
            var tactics = R(root,"MainScreen/Companion tactics");
            if (tactics)
            {
                float k = Mathf.Min(1,available.width/1800,available.height/900);
                Box(tactics,offset.x,offset.y,available.width/k,available.height/k);
                tactics.localScale = new Vector3(k,k,1);
            }
            var death = R(root,"DeathPanel");
            if (death)
            {
                for(int i=0;i<death.childCount;i++)
                {
                    var item = (RectTransform)death.GetChild(i);
                    float y = i switch { 0=>325, 1=>261, 2=>-39, 3=>92, 4=>-309,
                        5=>-184, 6=>-184, 7=>-184, _=>-403 };
                    item.anchorMin=item.anchorMax=item.pivot=Center;
                    item.anchoredPosition = offset + Vector2.up*y*scale;
                    item.localScale = Vector3.one*scale;
                }
            }
        }

        static RectTransform R(Transform root,string path) => root ? root.Find(path) as RectTransform : null;

        public static void FitWindow(RectTransform card,Vector2 shift,float padding)
        {
            if (!card || !(card.parent is RectTransform parent) || Screen.width<=0 || Screen.height<=0) return;
            Vector2 units=parent.rect.size/new Vector2(Screen.width,Screen.height);
            var safe=Screen.safeArea;
            var available=safe.size*units;
            if (available.x<=0 || available.y<=0) return;
            float k=Mathf.Min(1,available.x/(card.rect.width+padding),available.y/(card.rect.height+padding));
            card.anchoredPosition=safe.center*units-parent.rect.size*.5f+shift*k;
            card.localScale=Vector3.one*k;
        }

        public static void Box(RectTransform rt,float x,float y,float w,float h)
        {
            if (!rt) return;
            rt.anchorMin=rt.anchorMax=rt.pivot=Center;
            rt.sizeDelta=new Vector2(w,h);
            rt.anchoredPosition=new Vector2(x,y);
        }

        public static void Caption(TMP_Text label,float max,float min=15,bool wrap=false)
        {
            if (!label) return;
            label.margin=Vector4.zero;
            label.enableAutoSizing=true;
            label.fontSizeMin=Mathf.Min(max,min);
            label.fontSizeMax=max;
            label.textWrappingMode=wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            label.overflowMode=TextOverflowModes.Ellipsis;
            label.raycastTarget=false;
        }

        static void Label(Transform root,string path,float x,float y,float w,float h,float font,
            bool wrap=false,TextAlignmentOptions align=TextAlignmentOptions.Center)
        {
            var rt=R(root,path);
            if (!rt || !rt.TryGetComponent<TMP_Text>(out var text)) return;
            Box(rt,x,y,w,h);
            Caption(text,font,Mathf.Max(14,font*.65f),wrap);
            text.alignment=align;
        }

        static void Action(Transform root,string path,float x,float y,float w,float h,float font=25)
        {
            var button=R(root,path);
            Box(button,x,y,w,h);
            Label(button,"Text (TMP)",0,1,w-34,h-14,font);
        }

        public static void Arrange(RectTransform root)
        {
            foreach(var b in root.GetComponentsInChildren<Button>(true))
            {
                if (b.image && b.image.sprite)
                {
                    if (b.image.sprite.border.sqrMagnitude>0) b.image.type=Image.Type.Sliced;
                    else if (b.image.type==Image.Type.Simple) b.image.preserveAspect=true;
                }
                foreach (var text in b.GetComponentsInChildren<TMP_Text>(true))
                    if (text.transform.parent==b.transform)
                        Caption(text,Mathf.Clamp(text.fontSizeMax,18,30),13);
            }
            var transition=R(root,"ScreenTransation");
            if(transition) transition.offsetMin=transition.offsetMax=Vector2.zero;
            Inventory(R(root,"Invotory"));
            Collection(R(root,"MonsterContener"));
            Dialogs(root);
            Hud(R(root,"MainScreen"));
        }

        static void Inventory(RectTransform page)
        {
            if(!page) return;
            var frame=R(page,"Frame");
            Box(frame,0,-30,1540,792);
            Box(R(page,"Coin Holder (1)"),-610,419,206,58);
            Box(R(page,"Gem Holder (1)"),-386,419,206,58);
            Box(R(page,"CloseButton"),729,413,76,76);
            var categories=R(frame,"ButtonHolder");
            Box(categories,-617,-7,236,624);
            if(categories && categories.TryGetComponent<VerticalLayoutGroup>(out var layout))
            {
                layout.spacing=14;
                layout.childForceExpandHeight=false;
                layout.childAlignment=TextAnchor.MiddleCenter;
                foreach(RectTransform tab in categories)
                {
                    tab.sizeDelta=new Vector2(236,84);
                    Box(R(tab,"Image"),-78,0,42,42);
                    Label(tab,"Text (TMP)",27,1,150,48,23,false,TextAlignmentOptions.Left);
                }
            }
            Box(R(frame,"InventrySlotHolder"),-152,-7,644,624);
            var info=R(frame,"Detils");
            Box(info,454,-7,520,624);
            Box(R(info,"Heading"),0,300,356,78);
            Label(info,"Heading/Text (TMP)",0,0,304,50,30);
            Box(R(info,"Image"),-139,150,166,166);
            var icon=R(info,"Image");
            if (icon && icon.TryGetComponent<Image>(out var art)) art.preserveAspect=true;
            var stats=R(info,"ItemDetils");
            Box(stats,89,150,264,154);
            if(stats) foreach(RectTransform row in stats)
            {
                if (!row.name.StartsWith("GameObject"))
                {
                    row.sizeDelta=new Vector2(260,10);
                    continue;
                }
                row.sizeDelta=new Vector2(264,34);
                Label(row,"Text (TMP)",-78,0,102,32,22,false,TextAlignmentOptions.Left);
                Label(row,"Text (TMP) (1)",55,0,144,32,22,false,TextAlignmentOptions.Right);
                Box(R(row,"Image"),55,0,144,32);
                Label(row,"Image/Text (TMP) (1)",0,0,113,27,19);
            }
            Box(R(info,"Description"),0,-89,454,204);
            Label(info,"Description/Text (TMP) (1)",0,4,404,113,22,true);
            Label(info,"Description/Text (TMP) (2)",0,-75,400,32,20);
            Box(R(info,"Button"),0,-248,450,78);
            var buttons=R(info,"Button");
            if(buttons) foreach(RectTransform b in buttons)
            {
                b.sizeDelta=new Vector2(202,76);
                Label(b,"Text (TMP)",0,0,172,48,24);
            }
        }

        static void Collection(RectTransform page)
        {
            if(!page) return;
            // Old mockup sits behind the live, scrollable collection and party lists.
            var mockup=R(page,"All Monsters");
            if(mockup) mockup.gameObject.SetActive(false);
            Box(R(page,"BackButton"),-887,431,78,78);
            Box(R(page,"Title"),-628,431,376,90);
            Box(R(page,"Showcase"),-410,172,756,444);
            var nameplate=R(page,"Showcase/Name");
            Box(R(nameplate,"Type"),-238,0,76,76);
            Label(nameplate,"Text (TMP)",-89,0,204,62,34);
            Box(R(nameplate,"RankImage"),58,0,60,60);
            Box(R(nameplate,"Starts"),178,0,152,48);
            Box(R(page,"Details"),495,208,854,476);
            var rack=R(page,"Details (2)");
            Box(rack,-315,-280,1210,366);
            Box(R(rack,"GameObject"),-195,131,762,66);
            Box(R(rack,"GameObject (1)"),0,-40,1170,256);
            Box(R(rack,"Image"),473,131,194,60);
            Label(rack,"Image/Text (TMP)",0,0,160,44,26);
            var party=R(page,"Image");
            Box(party,620,-280,600,366);
            Label(party,"Text (TMP)",0,142,534,46,30);
            Box(R(party,"Showing"),0,43,528,144);
            var row=R(party,"Showing");
            if(row) foreach(RectTransform slot in row)
            {
                Box(R(slot,"SlotFrame"),0,0,116,134);
                Box(R(slot,"SlotFrame/MonsterIcon"),0,11,92,92);
                Box(R(slot,"Heiglight"),0,0,128,145);
                var remove=R(slot,"RemoveButton");
                if(!remove) continue;
                remove.SetAsLastSibling();
                Box(remove,0,-93,116,42);
                Label(remove,"Text (TMP)",0,0,96,30,19);
            }
            Action(party,"RawImage",0,-121,414,74,28);
            var frame=R(page,"Details/Skill Panel/Detils of skill/Frame");
            var top=R(frame,"GameObject");
            Box(R(top,"GameObject"),-320,0,114,114);
            Label(top,"Text (TMP)",-163,44,186,42,26);
            Label(top,"Text (TMP) (1)",-163,-45,170,34,21);
            var detail=R(top,"GameObject (1)");
            Box(detail,0,0,788,148);
            if(detail) foreach(RectTransform child in detail)
            {
                if(child.name!="Image") continue;
                if(child.rect.width<40) Box(child,-54,0,16,122);
                else
                {
                    Box(child,-163,0,175,44);
                    Label(child,"Text (TMP)",0,0,156,34,18);
                }
            }
            Box(R(detail,"Scroll View"),169,0,414,134);
            var desc=R(detail,"Scroll View/Viewport/Content/Text (TMP)");
            if(desc && desc.TryGetComponent<TMP_Text>(out var text))
            {
                Caption(text,20,16,true);
                text.alignment=TextAlignmentOptions.MidlineLeft;
                text.overflowMode=TextOverflowModes.Overflow;
            }
            var footer=R(frame,"GameObject (1)");
            var change=R(footer,"Button");
            Box(change,-244,-19,226,70);
            Box(R(change,"Image"),-86,0,28,28);
            Label(change,"Text (TMP)",17,1,170,42,22);
            var status=R(change,"Text (TMP) (1)");
            if(status)
            {
                status.SetParent(footer,false);
                status.name="Replacement hint";
                status.GetComponent<TMP_Text>().text="";
            }
            Label(footer,"Replacement hint",0,-19,228,66,19,true);
            var upgrade=R(footer,"Button (1)");
            Box(upgrade,244,-19,226,70);
            Label(upgrade,"Text (TMP)",0,15,192,28,21);
            Box(R(upgrade,"Image"),-48,-13,21,21);
            Label(upgrade,"Upgrade",13,-13,92,27,19);
        }

        static void Dialogs(RectTransform root)
        {
            var panel=R(root,"Conformation/Confromation");
            Box(panel,0,0,728,484);
            Action(panel,"Min",-240,-72,96,56,20);
            Action(panel,"Minus",-136,-72,72,56,28);
            Action(panel,"Plus",136,-72,72,56,28);
            Action(panel,"Max",240,-72,96,56,20);
            Box(R(panel,"Slider"),0,-16,476,32);
            Box(R(panel,"Button Holder"),0,-166,486,78);
            var holder=R(panel,"Button Holder");
            if(holder) foreach(RectTransform b in holder)
            {
                b.sizeDelta=new Vector2(212,72);
                Label(b,"Text (TMP)",0,0,178,44,24);
            }
            var target=R(root,"TargetSelection/Image");
            Box(target,0,0,926,604);
            Box(R(target,"Detils"),-285,30,278,390);
            Box(R(target,"Users"),145,30,540,390);
            Action(target,"Button",0,-229,224,76);
            Label(target,"Detils/ItemName Text",0,8,238,38,24);
            Label(target,"Detils/Owned",0,-161,222,32,19);
            Label(target,"Detils/Detils/Text (TMP) (1)",0,0,181,84,19,true);
            var item=R(target,"Detils/Icon/Icon");
            if(item && item.TryGetComponent<Image>(out var art)) art.preserveAspect=true;
            var result=R(root,"EvolutionResultUI/ResultPanel");
            R(result,"Background")?.SetAsFirstSibling();
            Box(R(result,"Title artwork"),0,176,512,106);
            Label(result,"TittleText",0,176,352,48,30);
            Label(result,"Text (TMP) (1)",0,-71,600,45,21,true);
            Action(result,"Button",0,-131,254,62,23);
            var chamber=R(root,"MonsterReconstructionPanel/Frame");
            Box(R(chamber,"CloseButton"),815,350,75,75);
            Action(chamber,"Button",-174,-327,310,80);
            Action(chamber,"Button (1)",174,-327,310,80);
            Label(root,"DeathPanel/Text (TMP) (1)",0,-39,1100,80,39);
            Label(root,"DeathPanel/Text (TMP)",0,-184,130,116,80);
            var timer=R(root,"DeathPanel/Text (TMP)");
            if(timer) timer.GetComponent<TMP_Text>().color=new Color32(255,225,163,255);
        }

        static void Hud(RectTransform screen)
        {
            var hud=R(screen,"Gameplay HUD");
            var menu=R(hud,"04  Navigation/MenuHolder");
            if(menu && menu.TryGetComponent<HorizontalLayoutGroup>(out var row))
            {
                menu.sizeDelta=new Vector2(546,116);
                row.padding=new RectOffset(0,0,0,0);
                row.childAlignment=TextAnchor.MiddleCenter;
                row.childForceExpandWidth=false;
                row.spacing=12;
                foreach(RectTransform b in menu)
                {
                    b.sizeDelta=Vector2.one*98;
                    bool gear=b.name=="Menu";
                    Box(R(b,"Image"),0,gear?0:11,gear?66:52,gear?66:52);
                    Label(b,"Text (TMP)",0,-26,78,25,19);
                }
            }
            var evolution=R(hud,"08  Skill wheel and evolution/GameObject (1)");
            var wheel=R(hud,"08  Skill wheel and evolution/CompanionSkillWheel");
            Label(wheel,"Text (TMP)",0,51,96,26,19);
            Box(R(wheel,"Autoimage"),30,-26,36,36);
            Box(R(wheel,"BG (1)"),0,0,440,440);
            var toggle=R(evolution,"EvolutionToggleButton");
            var close=R(evolution,"GameObject/Close");
            if(toggle && close)
            {
                toggle.anchoredPosition=new Vector2(0,0);
                close.anchoredPosition=new Vector2(0,54);
                close.GetComponent<Image>().sprite=toggle.GetComponent<Image>().sprite;
                close.GetComponent<Image>().type=Image.Type.Sliced;
                toggle.sizeDelta=close.sizeDelta=new Vector2(210,54);
                Label(toggle,"Text (TMP)",17,0,140,36,22);
                Label(close,"Text (TMP)",17,0,140,36,22);
            }
            var dialogue=R(hud,"09  Dialogue/NPC DIlog/GameObject");
            var portrait=R(dialogue,"NPC Portait");
            if(portrait && portrait.TryGetComponent<Image>(out var npc)) npc.preserveAspect=true;
            Label(dialogue,"Panel/NPC name",-526,59,416,46,32,false,TextAlignmentOptions.Left);
            Label(dialogue,"Panel/NPC name (1)",-107,-23,1254,108,29,true,TextAlignmentOptions.Left);
            Action(dialogue,"Button",666,-45,190,66,23);
            Box(R(dialogue,"Close"),756,68,58,58);
            var rows=R(screen,"Companion tactics/ CombatTacticsPanel/Image/GameObject");
            if(rows) foreach(RectTransform line in rows)
            {
                Label(line,"MonsterName",-88,12,176,23,18,false,TextAlignmentOptions.Left);
                Label(line,"MonsterName (1)",-144,-12,64,22,16,false,TextAlignmentOptions.Left);
                Label(line,"State",-53,-12,106,22,16);
                var buttons=R(line,"Button Holer");
                if(!buttons) continue;
                foreach(RectTransform b in buttons)
                {
                    b.sizeDelta=Vector2.one*48;
                    Box(R(b,"Image (1)"),0,0,25,25);
                }
            }
        }
    }
}
