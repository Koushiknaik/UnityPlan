using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Era.Hud
{
    // A scene-local overlay. The gameplay scene and the title screen use the
    // same settings, including when the project is started from the editor.
    public sealed class TamerMenus : MonoBehaviour
    {
        enum Page { Closed, Settings, Journal, Profile, Confirm, Workshop }
        Page page;
        TamerMenuArt art;
        bool home, paused, leaving, history;
        float previousScale;
        RectTransform shade, card;
        Rect windowSafe;
        Vector2 windowSize;
        Rect lastSafe;
        GameObject selection;
        Button gear, book;
        Image profileActor;
        PlayerStats player;
        AudioSource clicks, menuMusic;
        QuestManager quests;
        ValleyMenu valley;
        CanvasGroup inputShield;
        bool previousInteractable, previousRaycasts;
        MonsterCollectionUI packs;
        Button packBond, packLore;

        void OnEnable()
        {
            if (gameObject.scene.name != "village_sample") return;
            // Packs starts hidden. Bind its two real controls before it is opened.
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                packs=root.GetComponentInChildren<MonsterCollectionUI>(true);
                if (!packs) continue;
                var holder=packs.transform.Find("Button Holder");
                if (!holder) continue;
                packBond=FindButton(holder,"Bond Button");
                packLore=FindButton(holder,"Lore Button");
                if (packBond) packBond.onClick.AddListener(OpenPackBond);
                if (packLore) packLore.onClick.AddListener(OpenPackLore);
                break;
            }
        }

        void OpenPackBond() => OpenPackTab(1);
        void OpenPackLore() => OpenPackTab(2);

        void OpenPackTab(int tab)
        {
            // The pack itself may already have paused the game.
            if (page!=Page.Closed || leaving || !art || !packs) return;
            var selected=packs.SelectedMonster;
            bag=FindFirstObjectByType<PlayerInventory>();
            collection=FindFirstObjectByType<MonsterCollection>();
            summons=FindFirstObjectByType<MonsterSummoner>();
            beastIndex=0;
            if (collection && selected!=null)
            {
                var beasts=collection.OwnedMonsters;
                for (int i=0;i<beasts.Count;i++)
                    if (beasts[i]==selected) { beastIndex=i; break; }
            }
            Click();
            WorkshopPage(tab);
        }
        int offset;
        TMP_Text error;
        static readonly Color32 Gold = new Color32(255,218,140,255);
        static readonly Color32 White = new Color32(244,248,255,255);
        static readonly Color32 Ice = new Color32(131,237,233,255);
        static readonly Color32 Dim = new Color32(186,204,223,255);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Listen()
        {
            SceneManager.sceneLoaded -= Install;
            SceneManager.sceneLoaded += Install;
        }
        static void Install(Scene scene,LoadSceneMode mode)
        {
            if (scene.name!="village_sample" && scene.name!="MainMenu") return;
            if (scene.name=="village_sample")
                foreach (var root in scene.GetRootGameObjects())
                    if (root.TryGetComponent<Canvas>(out var canvas) && canvas.transform.Find("MonsterContener")
                        && !root.GetComponent<TamerScreenLayout>())
                        root.AddComponent<TamerScreenLayout>();
            foreach (var root in scene.GetRootGameObjects())
                if (root.GetComponent<TamerMenus>()) return;
            var go=new GameObject("Tamer menus",typeof(RectTransform),typeof(Canvas),
                typeof(CanvasScaler),typeof(GraphicRaycaster));
            if (go.scene!=scene) SceneManager.MoveGameObjectToScene(go,scene);
            go.AddComponent<TamerMenus>();
        }
        void Start()
        {
            art=Resources.Load<TamerMenuArt>("TamerMenuArt");
            if (!art) { Debug.LogError("Missing Resources/TamerMenuArt"); enabled=false; return; }
            home=gameObject.scene.name=="MainMenu";
            var canvas=GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder=31000;
            var scaler=GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080);
            scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            clicks=gameObject.AddComponent<AudioSource>();
            clicks.playOnAwake=false;
            if (home)
            {
                valley=UnityEngine.Object.FindFirstObjectByType<ValleyMenu>();
                if (!AudioManager.Instance && art.music)
                {
                    menuMusic=gameObject.AddComponent<AudioSource>();
                    menuMusic.clip=art.music;
                    menuMusic.loop=true;
                    menuMusic.volume=TamerPreferences.Music;
                    menuMusic.Play();
                }
                gear=ButtonAt(transform,"Settings",art.socket,0,0,108,108,OpenSettings);
                gear.GetComponentInChildren<TMP_Text>().enabled=false;
                Picture(gear.transform,"Gear",art.gear,0,0,68,68);
                FitGear();
                if (valley) BindInput(valley.gameObject);
            }
            else
            {
                quests=QuestManager.Instance;
                if (quests) quests.OnQuestUpdated+=QuestChanged;
                foreach(var root in gameObject.scene.GetRootGameObjects())
                {
                    foreach(var cv in root.GetComponentsInChildren<Canvas>(true))
                    {
                        var main=cv.transform.Find("MainScreen");
                        if (!main) continue;
                        var row=main.Find("Gameplay HUD/04  Navigation/MenuHolder");
                        if (!row) row=main.Find("MenuHolder");
                        if (!row) continue;
                        BindInput(cv.gameObject);
                        var portrait=main.Find("Gameplay HUD/01  Player and XP/BG/Image");
                        if (!portrait) portrait=main.Find("BG/Image");
                        if (portrait)
                        {
                            var tap=Picture(portrait,"View character",null,0,0,0,0);
                            tap.color=Color.clear;
                            tap.raycastTarget=true;
                            tap.rectTransform.anchorMin=Vector2.zero;
                            tap.rectTransform.anchorMax=Vector2.one;
                            var tag=Picture(tap.transform,"Stats badge",art.choice,0,0,91,35);
                            tag.rectTransform.anchorMin=tag.rectTransform.anchorMax=new Vector2(.5f,.08f);
                            TextAt(tag.transform,"STATS",0,0,81,28,18,Gold,TextAlignmentOptions.Center);
                            tap.gameObject.AddComponent<Button>().onClick.AddListener(OpenProfile);
                        }
                        gear=FindButton(row,"Menu");
                        book=FindButton(row,"Map"); // Serialized first tile is labelled Quest.
                        if (gear) gear.onClick.AddListener(OpenSettings);
                        if (book) book.onClick.AddListener(OpenJournal);
                        break;
                    }
                    if (gear && book) break;
                }
                if (!gear || !book) Debug.LogWarning("Check MainScreen/MenuHolder quest and settings bindings.");
            }
        }

        void BindInput(GameObject root)
        {
            inputShield=root.GetComponent<CanvasGroup>();
            if (!inputShield) inputShield=root.AddComponent<CanvasGroup>();
        }

        static Button FindButton(Transform row,string name)
        {
            var t=row.Find(name);
            return t ? t.GetComponent<Button>() : null;
        }
        void FitGear()
        {
            lastSafe=Screen.safeArea;
            var rt=(RectTransform)gear.transform;
            rt.anchorMin=rt.anchorMax=new Vector2(lastSafe.xMax/Mathf.Max(1,Screen.width),
                lastSafe.yMax/Mathf.Max(1,Screen.height));
            rt.anchoredPosition=new Vector2(-83,-83);
        }
        void Update()
        {
            if (card && shade && (windowSafe!=Screen.safeArea || windowSize!=shade.rect.size))
            {
                windowSafe=Screen.safeArea;
                windowSize=shade.rect.size;
                TamerScreenLayout.FitWindow(card,new Vector2(0,-22),145);
            }
            if (page==Page.Profile && profileActor)
                art.Animate(profileActor,art.portrait,350,8);
            if (home && gear)
            {
                if (lastSafe!=Screen.safeArea) FitGear();
                bool prompt=valley && valley.prompt && valley.prompt.gameObject.activeInHierarchy;
                if (gear.gameObject.activeSelf==prompt) gear.gameObject.SetActive(!prompt);
            }
            if (leaving) return;
#if ENABLE_INPUT_SYSTEM
            bool back=Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            bool back=Input.GetKeyDown(KeyCode.Escape);
#else
            bool back=false;
#endif
            if (back && page!=Page.Closed)
            {
                if (page==Page.Confirm) Show(Page.Settings);
                else Close();
            }
        }

        void Click()
        {
            if (AudioManager.Instance) AudioManager.Instance.PlaySound(SoundType.UIButton);
            else if (art.preview) clicks.PlayOneShot(art.preview,.31f*TamerPreferences.Effects);
        }
        bool CanOpen()
        {
            return page==Page.Closed && !leaving && (home ||
                (Time.timeScale>0 && (!DialogueUI.Instance || !DialogueUI.Instance.IsOpen) &&
                (!ScreenTransition.Instance || !ScreenTransition.Instance.IsTransitioning)));
        }
        void OpenProfile()
        {
            if(!CanOpen()) return;
            player=UnityEngine.Object.FindFirstObjectByType<PlayerStats>();
            if(!player) return;
            Click();
            Show(Page.Profile);
        }

        int recipeIndex, beastIndex, workshopTab;
        string workshopNote = "";
        PlayerInventory bag;
        MonsterSummoner summons;
        MonsterCollection collection;

        void OpenWorkshop()
        {
            bag=FindFirstObjectByType<PlayerInventory>();
            collection=FindFirstObjectByType<MonsterCollection>();
            summons=FindFirstObjectByType<MonsterSummoner>();
            beastIndex=0;
            if (collection && summons)
                for (int i=0;i<collection.OwnedMonsters.Count;i++)
                    if (summons.GetCompanion(collection.OwnedMonsters[i])) { beastIndex=i; break; }
            WorkshopPage(0);
        }

        void WorkshopPage(int tab,string notice="")
        {
            workshopTab=tab;
            workshopNote=notice;
            Show(Page.Workshop);
        }

        void Workshop()
        {
            string[] tabs={"Craft","Bond","Lore"};
            for(int i=0;i<tabs.Length;i++)
            {
                int j=i;
                ButtonAt(card,tabs[i],workshopTab==i?art.choice:art.action,
                    (i-1)*294,224,275,72,()=>WorkshopPage(j));
            }
            if(!bag) { TextAt(card,"Inventory unavailable",0,0,750,80,32,Gold,TextAlignmentOptions.Center); return; }
            if(workshopTab==0) CraftPage();
            else BeastPage();
            TextAt(card,workshopNote,0,-311,1020,49,26,Ice,TextAlignmentOptions.Center);
        }

        void CraftPage()
        {
            var list=bag.Recipes;
            for(int i=0;i<list.Count;i++)
            {
                int j=i;
                var r=list[i];
                var btn=ButtonAt(card,"",i==recipeIndex?art.choice:art.action,-311,130-i*88,442,84,
                    ()=>{recipeIndex=j; WorkshopPage(0);});
                if(!r.Valid) { btn.interactable=false; continue; }
                Picture(btn.transform,"Product",r.output.icon,-153,0,61,61);
                TextAt(btn.transform,r.output.itemName,23,0,272,55,26,White);
                TextAt(btn.transform,bag.GetItemCount(r.output).ToString(),164,0,55,52,23,Gold,TextAlignmentOptions.Center);
            }
            var selected=list[recipeIndex];
            if(!selected.Valid) { workshopNote="Recipe unavailable"; return; }
            var box=Picture(card,"Recipe",art.inset,228,-52,611,449).transform;
            Picture(box,"Product",selected.output.icon,-214,144,106,106);
            TextAt(box,selected.output.itemName,57,170,390,50,32,Gold);
            TextAt(box,selected.output.description,57,114,390,76,24,White);
            void Ingredient(ItemData item,int amount,int y)
            {
                if(!item) return;
                int have=bag.GetItemCount(item);
                Picture(box,"Ingredient",item.icon,-218,y,54,54);
                TextAt(box,item.itemName,-15,y,312,53,26,White);
                TextAt(box,have+" / "+amount,191,y,126,53,26,
                    have>=amount?Ice:new Color32(255,154,129,255),TextAlignmentOptions.Right);
            }
            Ingredient(selected.first,selected.count,27);
            Ingredient(selected.second,selected.extra,-43);
            ButtonAt(box,"Craft one",art.accept,0,-148,377,81,()=>
                WorkshopPage(0,bag.CraftOne(recipeIndex)));
            if(workshopNote=="") workshopNote="Buy Slime materials at the Lantern Market. Mine minerals around the village.";
        }

        void BeastPage()
        {
            var beasts=collection?collection.OwnedMonsters:null;
            if(beasts==null || beasts.Count==0)
            {
                TextAt(card,"Reconstruct your first beast to open its bond and lore.",0,-25,930,140,34,Gold,TextAlignmentOptions.Center);
                return;
            }
            beastIndex=Mathf.Clamp(beastIndex,0,beasts.Count-1);
            var beast=beasts[beastIndex];
            if(beast==null || !beast.monsterData) return;
            var data=beast.monsterData;
            var ally=summons?summons.GetCompanion(beast):null;
            bool active=ally && ally.isActiveAndEnabled && !beast.isDead && beast.currentHealth>0;
            var left=Picture(card,"Beast",art.inset,-330,-51,407,451).transform;
            TextAt(left,string.IsNullOrEmpty(beast.nickname)?data.monsterName:beast.nickname,
                0,172,352,53,32,Gold,TextAlignmentOptions.Center).richText=false;
            Picture(left,"Glow",art.gleam,0,35,232,232).color=new Color(.23f,.81f,1,.23f);
            Picture(left,"Portrait",data.displaySprite?data.displaySprite:data.icon,0,32,270,216);
            TextAt(left,"Lv. "+beast.level+"   /   "+(active?"Summoned":"In pack"),
                0,-95,350,49,25,active?Ice:Dim,TextAlignmentOptions.Center);
            void Move(int direction)
            {
                beastIndex=(beastIndex+direction+beasts.Count)%beasts.Count;
                WorkshopPage(workshopTab);
            }
            ButtonAt(left,"Prev",art.action,-115,-162,117,58,()=>Move(-1)).interactable=beasts.Count>1;
            TextAt(left,(beastIndex+1)+" / "+beasts.Count,0,-162,99,49,23,Gold,TextAlignmentOptions.Center);
            ButtonAt(left,"Next",art.action,115,-162,117,58,()=>Move(1)).interactable=beasts.Count>1;

            var panel=Picture(card,"Field notes",art.inset,215,-51,645,451).transform;
            if(workshopTab==2)
            {
                TextAt(panel,data.monsterName,0,157,540,58,36,Gold);
                TextAt(panel,data.element+"    /    "+data.rarity,0,102,540,43,26,Ice);
                TextAt(panel,BeastLore(data),0,-48,540,232,28,White);
                if(workshopNote=="") workshopNote="Field notes   /   "+data.monsterName;
                return;
            }
            int points=Mathf.Clamp(beast.favorability,0,100);
            float factor=PlayerInventory.BondFactor(points);
            string mood=points>=100?"Soulmates":points>=80?"Devoted":points>=50?"Happy":points>=20?"Friendly":"Neutral";
            TextAt(panel,mood, -101,177,336,51,32,Gold);
            TextAt(panel,points+" / 100",179,177,185,51,28,Ice,TextAlignmentOptions.Right);
            Picture(panel,"Bond track",null,0,133,538,15).color=new Color(.04f,.08f,.11f,.92f);
            float width=538*points/100f;
            Picture(panel,"Bond progress",null,-269+width*.5f,133,width,15).color=Ice;
            TextAt(panel,$"ATK {beast.attack*factor:0.#}     DEF {beast.defense*factor:0.#}     (+{(factor-1)*100:0.##}%)",
                0,84,546,51,27,White,TextAlignmentOptions.Center);
            for(int i=3;i<bag.Recipes.Count;i++)
            {
                int index=i;
                var recipe=bag.Recipes[i];
                if(!recipe.Valid) continue;
                float y=2-(i-3)*106;
                int have=bag.GetItemCount(recipe.output);
                Picture(panel,"Treat",recipe.output.icon,-226,y,82,82);
                TextAt(panel,recipe.output.itemName,-48,y+18,246,43,26,Gold);
                TextAt(panel,"Owned "+have+"    +"+Mathf.Min(recipe.bond,100-points)+" bond",-48,y-22,246,41,23,Ice);
                ButtonAt(panel,"Feed",art.accept,183,y,171,70,()=>
                {
                    if(!collection || collection.GetMonsterByID(beast.uniqueID)!=beast) return;
                    string result=bag.FeedBeast(index,beast,summons);
                    collection.RefreshCollection();
                    WorkshopPage(1,result);
                }).interactable=active && !ally.IsEvolving && points<100 && have>0;
            }
            if(workshopNote=="") workshopNote=!active?"Summon this beast to feed it.":ally.IsEvolving?"Wait until evolution finishes.":
                points>=100?"Maximum bond reached.":"Craft treats to grow closer. Each point above 20 adds 0.25% to ATK and DEF.";
        }

        static string BeastLore(MonsterData data)
        {
            switch(data.monsterID)
            {
                case "slime": return "After the meteor rains, villagers noticed drops of water rolling uphill. The first tamers learned to tell a curious Slime from a puddle by offering it a crumb of bread.";
                case "Slime_Aqua_Monster": return "An Aqua Slime remembers every current it has crossed. When danger draws near, it sends those currents back through the grass to slow a pursuer.";
                case "Slime_Jade_Monster": return "Seeds sprout in the trail a Jade Slime leaves behind. Village gardeners welcome the little visitor, even when its roots catch their boots.";
                case "Slime_Storm_Monster": return "On clear nights a Storm Slime lights up like a distant summer storm. Its tamer can feel the air crackle a heartbeat before it strikes.";
                case "golem_01": return "Miners once followed a faint blue light through a collapsed tunnel. It belonged to a Golem holding up the roof. The sprout on its head still turns toward daylight.";
                case "cinderkit_01": return "Cinderkit curls up beside warm vents and shelters its nose beneath its tail. A sudden flare at the tip is the only warning before it leaps.";
                default: return string.IsNullOrEmpty(data.description)?"No field notes yet.":data.description;
            }
        }

        void Profile()
        {
            var panel=Picture(card,"Portrait",art.inset,-324,-26,426,574).transform;
            Picture(panel,"Aura",art.gleam,0,54,360,360).color=new Color(.22f,.79f,1,.23f);
            profileActor=Picture(panel,"Tamer",art.portrait[0],0,-124,157,350);
            profileActor.rectTransform.pivot=new Vector2(.5f,0);
            art.Animate(profileActor,art.portrait,350,8);
            TextAt(panel,player.PlayerName,0,-167,379,60,38,Gold,TextAlignmentOptions.Center).richText=false;
            TextAt(panel,"Level "+player.PlayerLevel,0,-229,360,54,31,Ice,TextAlignmentOptions.Center);
            var info=Picture(card,"Attributes",art.inset,222,-26,634,574).transform;
            var stamina=player.GetComponent<PlayerStamina>();
            if(!stamina) stamina=UnityEngine.Object.FindFirstObjectByType<PlayerStamina>();
            void Row(int index,string label,string value,Color32 color)
            {
                float y=225-index*56;
                TextAt(info,label,-134,y,294,49,28,White);
                TextAt(info,value,153,y,249,49,29,color,TextAlignmentOptions.Right);
            }
            Row(0,"Health",$"{player.CurrentHealth:0} / {player.MaxHealth:0}",new Color32(255,147,139,255));
            Row(1,"Stamina",stamina?$"{stamina.CurrentStamina:0} / {stamina.MaxStamina:0}":"—",Ice);
            Row(2,"Experience",$"{player.CurrentExperience} / {player.RequiredExperience}",Gold);
            Row(3,"Attack multiplier",$"{player.GetAttackDamage(1f):0.00}x",White);
            Row(4,"Base defense",$"{player.Defense:0.##}",White);
            Row(5,"Speed",$"{player.Speed:0.##}",White);
            Row(6,"Attack speed",$"{player.AttackSpeedMultiplier:0.00}x",White);
            Row(7,"Critical chance",$"{player.CriticalChance:0.#}%",Gold);
            Row(8,"Critical damage",$"{player.CriticalDamage:0.#}%",Gold);
        }

        void OpenSettings() { if (CanOpen()) Show(Page.Settings); }
        void OpenJournal()
        {
            if (!CanOpen()) return;
            offset=0;
            history=quests && quests.QuestCompleted;
            Show(Page.Journal);
        }
        void QuestChanged()
        {
            if (page!=Page.Journal) return;
            offset=0;
            history=quests && quests.QuestCompleted;
            Show(Page.Journal);
        }
        void Show(Page next)
        {
            if (!home && page==Page.Closed) AudioManager.Instance?.PlaySound(SoundType.PanelOpen);
        if (page==Page.Closed)
            {
                selection=EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
                if (inputShield)
                {
                    previousInteractable=inputShield.interactable;
                    previousRaycasts=inputShield.blocksRaycasts;
                    inputShield.interactable=false;
                    inputShield.blocksRaycasts=false;
                }
                if (!home)
                {
                    previousScale=Time.timeScale;
                    paused=true;
                    Time.timeScale=0;
                }
                shade=Picture(transform,"Modal shade",null,0,0,0,0).rectTransform;
                shade.anchorMin=Vector2.zero; shade.anchorMax=Vector2.one;
                var dim=shade.GetComponent<Image>();
                dim.color=new Color(.01f,.035f,.085f,.82f);
                dim.raycastTarget=true;
            }
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            if (card) { card.gameObject.SetActive(false); Destroy(card.gameObject); }
            page=next;
            bool confirm=next==Page.Confirm;
            float h=confirm?474:780;
            float w=confirm?882:1180;
            card=Picture(shade,next.ToString(),art.royal,0,-22,w,h).rectTransform;
            TamerScreenLayout.FitWindow(card, new Vector2(0,-22), 145);
            var title=(next==Page.Profile || next==Page.Workshop)?art.action:next==Page.Settings?art.settings:confirm?art.leave:art.journalTitle;
            var banner=Picture(card,"Title",title,0,h/2-9,confirm?614:656,139);
            if (next==Page.Profile || next==Page.Workshop)
                TextAt(banner.transform,next==Page.Profile?"CHARACTER":"BEAST WORKSHOP",0,0,500,84,43,Gold,TextAlignmentOptions.Center);
            var glint=banner.gameObject.AddComponent<TamerGlint>();
            glint.enabled=false; glint.star=art.gleam; glint.enabled=true;
            if (confirm) Confirm();
            else
            {
                ButtonAt(card,"Close",art.action,472,316,155,63,Close);
                if (page==Page.Profile || page==Page.Journal)
                    ButtonAt(card,"Craft & Bond",art.choice,-428,313,246,65,OpenWorkshop);
                if (page==Page.Workshop) Workshop();
                else if (page==Page.Settings) Settings();
                else if (page==Page.Profile) Profile();
                else Journal();
            }
        }

        void Resume()
        {
            if (inputShield && page!=Page.Closed)
            {
                inputShield.interactable=previousInteractable;
                inputShield.blocksRaycasts=previousRaycasts;
            }
            if (paused) { Time.timeScale=previousScale; paused=false; }
        }
        void Close()
        {
            if (leaving) return;
            PlayerPrefs.Save();
            if (!home) AudioManager.Instance?.PlaySound(SoundType.PanelClose);
        if (shade) { shade.gameObject.SetActive(false); Destroy(shade.gameObject); }
            shade=null; card=null;
            Resume();
            page=Page.Closed;
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(selection);
        }
        void OnApplicationPause(bool pausedByOS) { if (pausedByOS) PlayerPrefs.Save(); }
        void OnDisable()
        {
            if (quests) quests.OnQuestUpdated-=QuestChanged;
            if (gear) gear.onClick.RemoveListener(OpenSettings);
            if (book) book.onClick.RemoveListener(OpenJournal);
            if (packBond) packBond.onClick.RemoveListener(OpenPackBond);
            if (packLore) packLore.onClick.RemoveListener(OpenPackLore);
            Resume();
        }

        void Settings()
        {
            var sound=Picture(card,"Sound",art.inset,0,117,1090,317).transform;
            TextAt(sound,"Audio",-345,115,300,48,32,Gold);
            ButtonAt(sound,TamerPreferences.Muted?"Unmute":"Mute all",art.action,379,111,231,60,()=>
            {
                TamerPreferences.SetMute(!TamerPreferences.Muted);
                Show(Page.Settings);
            });
            Volume(sound,"Master",46,TamerPreferences.Master,TamerPreferences.SetMaster);
            Volume(sound,"Music",-31,TamerPreferences.Music,v=>
            {
                TamerPreferences.SetMusic(v);
                if (menuMusic) menuMusic.volume=v;
            });
            Volume(sound,"Effects",-108,TamerPreferences.Effects,TamerPreferences.SetEffects);
            var options=Picture(card,"Preferences",art.inset,0,-143,1090,167).transform;
            TextAt(options,"Frame rate",-345,36,300,46,28,White);
            int[] caps={0,30,60,90};
            for(int i=0;i<caps.Length;i++)
            {
                int value=caps[i];
                ButtonAt(options,value==0?"Auto":value.ToString(),TamerPreferences.Frames==value?art.choice:art.action,
                    -83+i*165,36,153,61,()=>{TamerPreferences.SetFrames(value);Show(Page.Settings);});
            }
            TextAt(options,"Quest tracker",-345,-37,300,46,28,White);
            ButtonAt(options,TamerPreferences.Tracker?"Shown":"Hidden",TamerPreferences.Tracker?art.choice:art.action,
                -44,-37,231,58,()=>{ TamerPreferences.SetTracker(!TamerPreferences.Tracker); Show(Page.Settings); });
            ButtonAt(options,"Test sound",art.action,325,-37,264,58,()=>{});
            ButtonAt(card,"Reset settings",art.action,-351,-299,303,78,()=>
            {
                TamerPreferences.SetMaster(1);
                TamerPreferences.SetMusic(.236f);
                TamerPreferences.SetEffects(.8f);
                TamerPreferences.SetMute(false);
                TamerPreferences.SetTracker(true);
                TamerPreferences.SetFrames(0);
                if (menuMusic) menuMusic.volume=TamerPreferences.Music;
                Show(Page.Settings);
            });
            if (!home) ButtonAt(card,"Return to menu",art.danger,0,-299,324,78,()=>Show(Page.Confirm));
            ButtonAt(card,home?"Done":"Resume",art.accept,351,-299,303,78,Close);
        }

        void Volume(Transform parent,string name,float y,float value,Action<float> changed)
        {
            TextAt(parent,name,-345,y,300,48,28,White);
            var number=TextAt(parent,Percent(value),441,y,116,48,26,Ice,TextAlignmentOptions.Center);
            var hit=Picture(parent,name+" slider",null,91,y,536,72);
            hit.color=Color.clear;
            hit.raycastTarget=true;
            Picture(hit.transform,"Rail",art.cell,0,0,484,24);
            var bar=Picture(hit.transform,"Fill",null,0,0,476,10);
            bar.color=new Color32(61,213,219,255);
            bar.rectTransform.pivot=new Vector2(0,.5f);
            bar.rectTransform.anchoredPosition=new Vector2(-238,0);
            var handleArea=CreateRect("Travel",hit.transform,0,0,476,56);
            var thumb=Picture(handleArea,"Thumb",art.thumb,0,0,56,0);
            var slider=hit.gameObject.AddComponent<Slider>();
            slider.targetGraphic=thumb;
            slider.transition=Selectable.Transition.None;
            slider.handleRect=thumb.rectTransform;
            slider.SetValueWithoutNotify(value);
            bar.rectTransform.sizeDelta=new Vector2(476*value,10);
            slider.onValueChanged.AddListener(v=>
            {
                bar.rectTransform.sizeDelta=new Vector2(476*v,10);
                number.text=Percent(v);
                changed(v);
            });
        }
        static string Percent(float v) => Mathf.RoundToInt(v*100)+"%";

        void Confirm()
        {
            TextAt(card,"Save your progress and return to the main menu?",0,80,776,85,33,White,TextAlignmentOptions.Center);
            error=TextAt(card,"Choose Continue Demo to pick up where you left off.",0,-9,758,86,25,Dim,TextAlignmentOptions.Center);
            ButtonAt(card,"Cancel",art.action,-183,-141,318,82,()=>Show(Page.Settings));
            ButtonAt(card,"Save and return",art.accept,183,-141,346,82,ReturnToMenu);
        }
        void ReturnToMenu()
        {
            if (leaving) return;
            if (!Application.CanStreamedLevelBeLoaded("MainMenu"))
            {
                error.text="MainMenu is missing from the build. Your game is still open.";
                return;
            }
            var save=SaveManager.Instance;
            if (!save || !save.TrySaveForMenu())
            {
                error.text="Could not save. Stay in game and try again after loading or a transition finishes.";
                return;
            }
            try
            {
                PlayerPrefs.Save();
                leaving=true;
                var load=SceneManager.LoadSceneAsync("MainMenu",LoadSceneMode.Single);
                if (load==null) throw new InvalidOperationException("MainMenu could not load");
                if (AudioManager.Instance) AudioManager.Instance.StopAllSounds();
                // Keep gameplay frozen while the next scene loads. OnDisable
                // restores the previous time scale as this overlay is unloaded.
            }
            catch(Exception e)
            {
                leaving=false;
                error.text="Your game was saved, but the menu could not open. Please retry.";
                Debug.LogException(e);
            }
        }

        void Journal()
        {
            ButtonAt(card,"Current quest",history?art.action:art.choice,-280,221,492,76,()=>
            { history=false;offset=0;Show(Page.Journal); });
            ButtonAt(card,"Completed",history?art.choice:art.action,280,221,492,76,()=>
            { history=true;offset=0;Show(Page.Journal); });
            if (!quests) { Empty("Quest information is unavailable."); return; }
            if (history)
            {
                var list=new List<QuestData>(quests.CompletedQuests());
                if (list.Count==0) { Empty("You haven’t completed a quest yet."); return; }
                offset=Mathf.Clamp(offset,0,list.Count-1);
                var complete=list[offset];
                QuestCard(complete,"Completed",complete.description,1f,"All objectives complete");
                Pager(list.Count,"Quest");
                return;
            }
            var quest=quests.ActiveQuest;
            var objective=quests.CurrentObjective;
            if (!quest || quests.QuestCompleted || objective==null)
            {
                Empty("No active quest. Check Completed for your past adventures.");
                return;
            }
            int current=quests.CurrentObjectiveIndex;
            offset=Mathf.Clamp(offset,0,current);
            int index=current-offset;
            var step=quest.objectives[index];
            int total=quest.objectives.Count;
            int required=Mathf.Max(1,step.requiredAmount);
            int progress=offset==0?Mathf.Clamp(quests.CurrentProgress,0,required):required;
            string status=offset==0?"Current objective":"Completed objective";
            QuestCard(quest,step.objectiveName,step.tutorialInstruction,
                (current+Mathf.Clamp01((float)quests.CurrentProgress/Mathf.Max(1,objective.requiredAmount)))/total,
                status+"   "+(index+1)+" / "+total+"      •      "+progress+" / "+required);
            ButtonAt(card,"Previous",art.action,-335,-296,270,72,()=>{offset++;Show(Page.Journal);}).interactable=index>0;
            ButtonAt(card,"Current",art.choice,0,-296,270,72,()=>{offset=0;Show(Page.Journal);}).interactable=offset>0;
            ButtonAt(card,"Next",art.action,335,-296,270,72,()=>{offset--;Show(Page.Journal);}).interactable=offset>0;
        }
        void Empty(string message)
        {
            Picture(card,"Scroll",art.scroll,0,29,132,132);
            TextAt(card,message,0,-118,892,135,32,Dim,TextAlignmentOptions.Center);
        }
        void QuestCard(QuestData data,string title,string detail,float fraction,string status)
        {
            Picture(card,"Journal page",art.inset,0,-31,1050,383);
            Picture(card,"Scroll",art.scroll,-422,75,115,115);
            TextAt(card,data.questName,-2,103,688,56,36,Gold);
            TextAt(card,status,-2,48,688,44,25,Ice);
            Picture(card,"Progress track",art.cell,0,-10,922,22);
            var fill=Picture(card,"Quest progress",null,0,-10,910,9);
            fill.color=Ice;
            fill.rectTransform.pivot=new Vector2(0,.5f);
            fill.rectTransform.anchoredPosition=new Vector2(-455,-10);
            fill.rectTransform.sizeDelta=new Vector2(910*Mathf.Clamp01(fraction),9);
            TextAt(card,title,0,-77,910,54,34,White);
            TextAt(card,detail??"",0,-153,910,88,27,Dim);
        }
        void Pager(int count,string name)
        {
            ButtonAt(card,"Previous",art.action,-335,-296,270,72,()=>{offset--;Show(Page.Journal);}).interactable=offset>0;
            TextAt(card,name+" "+(offset+1)+" / "+count,0,-296,290,72,26,Gold,TextAlignmentOptions.Center);
            ButtonAt(card,"Next",art.action,335,-296,270,72,()=>{offset++;Show(Page.Journal);}).interactable=offset<count-1;
        }

        static RectTransform CreateRect(string name,Transform parent,float x,float y,float w,float h)
        {
            var go=new GameObject(name,typeof(RectTransform));
            go.layer=parent.gameObject.layer;
            var rt=(RectTransform)go.transform;
            rt.SetParent(parent,false);
            rt.anchorMin=rt.anchorMax=rt.pivot=Vector2.one*.5f;
            rt.sizeDelta=new Vector2(w,h);
            rt.anchoredPosition=new Vector2(x,y);
            return rt;
        }
        static Image Picture(Transform parent,string name,Sprite sprite,float x,float y,float w,float h)
        {
            var image=CreateRect(name,parent,x,y,w,h).gameObject.AddComponent<Image>();
            image.sprite=sprite;
            image.raycastTarget=false;
            if (sprite && sprite.border.sqrMagnitude>0) image.type=Image.Type.Sliced;
            else image.preserveAspect=sprite!=null;
            return image;
        }
        static TMP_Text TextAt(Transform parent,string content,float x,float y,float width,float height,
            float size,Color32 ink,TextAlignmentOptions align=TextAlignmentOptions.Left)
        {
            var label=CreateRect("Caption",parent,x,y,width,height).gameObject.AddComponent<TextMeshProUGUI>();
            label.raycastTarget=false;
            label.text=content;
            label.alignment=align;
            label.color=ink;
            label.fontSize=size;
            label.enableAutoSizing=true;
            label.fontSizeMin=size*.68f;
            label.fontSizeMax=size;
            label.overflowMode=TextOverflowModes.Ellipsis;
            return label;
        }
        Button ButtonAt(Transform parent,string text,Sprite sprite,float x,float y,float w,float h,
            Action action,bool sound=true)
        {
            var image=Picture(parent,text,sprite,x,y,w,h);
            image.raycastTarget=true;
            var button=image.gameObject.AddComponent<Button>();
            button.targetGraphic=image;
            image.gameObject.AddComponent<TamerPress>();
            var label=TextAt(image.transform,text,0,0,w-26,h-10,27,
                sprite==art.accept?new Color32(59,32,12,255):White,TextAlignmentOptions.Center);
            label.textWrappingMode=TextWrappingModes.NoWrap;
            label.fontStyle=FontStyles.Bold;
            button.onClick.AddListener(()=>
            {
                if (leaving) return;
                if (sound) Click();
                action();
            });
            return button;
        }
    }
}
