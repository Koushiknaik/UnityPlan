using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object=UnityEngine.Object;

// Creates ordinary editable Unity assets, without editing the template prefabs.
public static class CinderkitBuilder
{
    const string Root="Assets/Game/Prefabs/Cinderkit/";
    const string Res="Assets/Resources/";
    const string FileName=Res+"Monster/Cinderkit.asset";
    static T Read<T>(string path) where T:Object {
        var result=AssetDatabase.LoadAssetAtPath<T>(path);
        if(!result)throw new InvalidOperationException("Missing "+path);
        return result;
    }
    static T Copy<T>(string src,string dest) where T:Object {
        if(!File.Exists(dest)&&!AssetDatabase.CopyAsset(src,dest))
            throw new IOException("Could not copy "+src);
        return Read<T>(dest);
    }
    static Sprite[] Slice(string name,bool icons){
        string path=Root+name+".asset";
        if(File.Exists(path))return ReadFrames(path);
        var tex=new Texture2D(2,2,TextureFormat.RGBA32,false);
        if(!tex.LoadImage(File.ReadAllBytes("Assets/Game/Scripts/Editor/"+name+".png"))||
           tex.width!=1254||tex.height!=1254)throw new InvalidDataException(name);
        tex.name=name;
        tex.wrapMode=TextureWrapMode.Clamp;
        tex.filterMode=FilterMode.Bilinear;
        AssetDatabase.CreateAsset(tex,path);
        // Bottommost paw in top-down source coordinates. Keep paws planted
        // except during the airborne run and pounce frames.
        int[] feet={284,284,284,284,596,594,596,595,889,882,894,889,1215,1210,1212,1221};
        for(int i=0;i<(icons?4:16);i++){
            int n=icons?2:4;
            int x=i%n*1254/n, y=i/n*1254/n;
            int w=(i%n+1)*1254/n-x,h=(i/n+1)*1254/n-y;
            float pivot=icons ? .5f : (y+h-feet[i]+32f)/h;
            AddFrame(tex,new Rect(x,1254-y-h,w,h),new Vector2(.5f,pivot),icons?627:210,i);
        }
        AssetDatabase.SaveAssets();
        return ReadFrames(path);
    }
    static Sprite[] ReadFrames(string path)=>AssetDatabase.LoadAllAssetsAtPath(path)
        .OfType<Sprite>().OrderBy(s=>s.name).ToArray();
    static void AddFrame(Texture2D tex,Rect rect,Vector2 pivot,float ppu,int index){
        var s=Sprite.Create(tex,rect,pivot,ppu,0,SpriteMeshType.FullRect);
        s.name=tex.name+"_"+index.ToString("00");
        AssetDatabase.AddObjectToAsset(s,tex);
    }
    static AnimationClip Clip(string name,Sprite[] sheet,int[] ids,float length,bool loop){
        string path=Root+name+".anim";
        if(File.Exists(path))return Read<AnimationClip>(path);
        var clip=new AnimationClip{name=name,frameRate=60};
        var keys=new ObjectReferenceKeyframe[ids.Length+1];
        for(int i=0;i<=ids.Length;i++)
            keys[i]=new ObjectReferenceKeyframe{time=length*i/ids.Length,
                value=sheet[ids[Mathf.Min(i,ids.Length-1)]]};
        AnimationUtility.SetObjectReferenceCurve(clip,
            EditorCurveBinding.PPtrCurve("",typeof(SpriteRenderer),"m_Sprite"),keys);
        var opts=AnimationUtility.GetAnimationClipSettings(clip);
        opts.loopTime=loop;
        AnimationUtility.SetAnimationClipSettings(clip,opts);
        if(name=="Attack")AnimationUtility.SetAnimationEvents(clip,new[]{
            new AnimationEvent{time=.4f,functionName="CinderBite"}});
        AssetDatabase.CreateAsset(clip,path);
        return clip;
    }
    static void Link(AnimatorState from,AnimatorState to,string key,bool when){
        var link=from.AddTransition(to);
        link.hasExitTime=false;link.duration=0;
        link.AddCondition(when?AnimatorConditionMode.If:AnimatorConditionMode.IfNot,0,key);
    }
    static AnimatorController Controller(Sprite[] sprites){
        string path=Root+"Cinderkit.controller";
        if(File.Exists(path))return Read<AnimatorController>(path);
        var c=AnimatorController.CreateAnimatorControllerAtPath(path);
        foreach(string p in new[]{"IsMoving","IsRunning","IsAttacking"})
            c.AddParameter(p,AnimatorControllerParameterType.Bool);
        foreach(string p in new[]{"MoveX","MoveY"})
            c.AddParameter(p,AnimatorControllerParameterType.Float);
        c.AddParameter(new AnimatorControllerParameter{name="AttackSpeedMultiplier",
            type=AnimatorControllerParameterType.Float,defaultFloat=1});
        var sm=c.layers[0].stateMachine;
        AnimatorState State(string name,int[] seq,float time,bool loop,int x,int y){
            var state=sm.AddState(name,new Vector3(x,y,0));
            state.motion=Clip(name,sprites,seq,time,loop);
            return state;
        }
        var idle=State("Idle",new[]{0,0,1,1,3,0,0,2,0,3,1,0},2.4f,true,300,40);
        var walk=State("Walk",new[]{4,5,6,7},.6f,true,550,40);
        var run=State("Run",new[]{8,9,10,11},.36f,true,800,40);
        var attack=State("Attack",new[]{12,13,14,15},.8f,false,300,200);
        var cast=State("Cast",new[]{12,13,14,15},.8f,false,550,200);
        State("Death",new[]{12,8,2},.45f,false,800,200);
        sm.defaultState=idle;
        attack.speedParameter="AttackSpeedMultiplier";attack.speedParameterActive=true;
        foreach(var state in new[]{idle,walk,run})Link(state,attack,"IsAttacking",true);
        Link(idle,run,"IsRunning",true);Link(idle,walk,"IsMoving",true);
        Link(walk,idle,"IsMoving",false);Link(walk,run,"IsRunning",true);
        Link(run,idle,"IsMoving",false);Link(run,walk,"IsRunning",false);
        Link(attack,idle,"IsAttacking",false);
        var end=cast.AddTransition(idle);end.hasExitTime=true;end.exitTime=1;end.duration=0;
        EditorUtility.SetDirty(c);
        return c;
    }
    // Bake twelve frames per effect in the editor. Each running effect
    // takes one SpriteRenderer and shares its atlas with other instances.
    static GameObject Flame(string name,float size,bool repeat=false){
        string path=Root+name+".prefab";
        if(File.Exists(path))return Read<GameObject>(path);
        string atlas=Root+name+".asset";
        const int n=144;
        if(!File.Exists(atlas)){
            var tex=new Texture2D(n*4,n*3,TextureFormat.RGBA32,false);
            tex.name=name;tex.wrapMode=TextureWrapMode.Clamp;
            float Band(float d,float w)=>Mathf.Exp(-d*d/(w*w));
            for(int i=0;i<12;i++){
                float t=i/12f,phase=t*Mathf.PI*2;
                for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                    float u=(x+.5f)*2/n-1,v=(y+.5f)*2/n-1;
                    float a=Mathf.Atan2(v,u),r=Mathf.Sqrt(u*u+v*v);
                    float curl=.045f*Mathf.Sin(7*a-phase)+.024f*Mathf.Cos(13*a+phase);
                    float fire;
                    if(name=="Ward"){
                        fire=.14f*Mathf.Clamp01((.84f-r)*15)+Band(r-.79f-curl*.38f,.034f)
                            +Band(r-.67f,.015f)*Mathf.Pow(Mathf.Cos(3*a-phase),8);
                    }else if(name=="Bolt"){
                        float tail=Mathf.Max(0,.28f-u);
                        float width=Mathf.Max(.025f,.29f-.21f*tail);
                        fire=Band(v+tail*.07f*Mathf.Sin(11*u-phase),width)
                            *Band(Mathf.Max(0,u-.28f),.29f)*Mathf.Clamp01(u+1)*1.55f;
                    }else if(name=="Bite"){
                        float curve=u+.85f*v*v-.62f*t;
                        fire=(Band(curve,.06f)+Band(curve+.24f,.045f)+Band(curve+.47f,.032f))
                            *Mathf.Clamp01(1.6f-1.8f*Mathf.Abs(v));
                    }else if(name=="Nova"){
                        float edge=r-(.18f+.74f*(1-(1-t)*(1-t)))-curl;
                        fire=Band(edge,.065f)+.4f*Band(edge+.14f,.14f)
                            +.65f*Band(edge+.22f,.025f);
                    }else{
                        fire=Band(r,.42f*(1-t)+.02f)*1.5f+
                            Band(r-.21f-.58f*t,.16f)*Mathf.Pow(Mathf.Abs(Mathf.Sin(6*a+curl)),12);
                    }
                    var color=Color.Lerp(new Color(1,.12f,.012f),new Color(1,.73f,.06f),fire);
                    color=Color.Lerp(color,new Color(1,1,.82f),Mathf.Clamp01((fire-.68f)*3));
                    color.a=Mathf.Clamp01(fire*1.7f)*Mathf.Clamp01((.985f-r)*18)
                        *(repeat?1:Mathf.Clamp01((1-t)*2));
                    tex.SetPixel(i%4*n+x,i/4*n+y,color);
                }
            }
            tex.Apply();
            AssetDatabase.CreateAsset(tex,atlas);
            for(int i=0;i<12;i++)AddFrame(tex,new Rect(i%4*n,i/4*n,n,n),
                new Vector2(.5f,.5f),n/size,i);
            AssetDatabase.SaveAssets();
        }
        var go=new GameObject(name);
        try{
            var view=go.AddComponent<SpriteRenderer>();
            view.sortingLayerName="Actor";view.sortingOrder=30000;
            var fx=go.AddComponent<CinderkitFlame>();
            fx.frames=ReadFrames(atlas);fx.repeat=repeat;
            fx.duration=name=="Nova" ? .55f : name=="Ward"?1.2f:.4f;
            view.sprite=fx.frames[0];
            return PrefabUtility.SaveAsPrefabAsset(go,path);
        }finally{Object.DestroyImmediate(go);}
    }

    static MonsterSkillData Skill(int i,Sprite icon){
        string[] names={"Ember Fang","Flare Bolt","Cinder Veil","Wildfire Ring"};
        string[] ids={"ember_fang","flare_bolt","cinder_veil","wildfire_ring"};
        string[] templates={"Slime/Body Slam","Golem/GroundThrow","Golem/RockArmor","Slime/WaterBurst"};
        string[] descriptions={"Leap in with a fiery bite, then spring back.",
            "Launch a fast fireball at one enemy.","Wrap yourself in a shield of flame for 6 seconds.",
            "Release a ring of flame that strikes nearby enemies."};
        string folder=Res+"Skils/";
        string path=folder+"Cinderkit/"+names[i]+".asset";
        if(File.Exists(path)){
            var previous=Read<MonsterSkillData>(path);
            if(previous.skillID!="cinderkit_"+ids[i])throw new InvalidOperationException("Skill path occupied: "+path);
            return previous;
        }
        var s=Copy<MonsterSkillData>(folder+templates[i]+".asset",path);
        s.name=s.skillName=names[i];s.skillID="cinderkit_"+ids[i];
        s.description=descriptions[i];s.skillIcon=icon;s.element=MonsterElement.Fire;
        s.cooldown=new float[]{4,6,17,10}[i];s.autoMinimumTargets=1;
        s.autoOnlyDuringCombat=true;s.allowAutomaticCast=true;
        if(i==3)s.areaRadius=2.5f;
        s.basePowerPercent=new float[]{115,125,100,140}[i];
        s.castDuration=.8f;s.animationName="Cast";s.impactProgress=.5f;
        s.skillVFX=null;s.hitVFX=null;s.projectilePrefab=null;
        var v=s.presentationProfile;
        v.animationName="Cast";v.castDuration=.8f;v.impactProgress=.5f;
        v.castVFX=null;v.expireVFX=null;v.hitVFXDuration=.6f;
        v.hitVFX=i==3?Flame("Nova",5.4f):i==2?null:Flame("Hit",1.35f);
        if(i==1){
            var bolt=(ProjectileSkillDeliveryData)s.deliveryProfile;
            bolt.projectilePrefab=s.projectilePrefab=Flame("Bolt",1.15f,true);
            bolt.spawnOffset=new Vector2(0,.22f);bolt.speed=s.projectileSpeed=8;
            EditorUtility.SetDirty(bolt);
        }
        foreach(var binding in s.effectProfiles){
            if(binding.effect is DamageSkillEffectData damage){
                damage.element=MonsterElement.Fire;damage.useSkillElement=true;
                damage.baseAmount=s.basePowerPercent;
            }
            if(binding.effect is StatusSkillEffectData shield){
                shield.kind=SkillStatusKind.Shield;
                shield.magnitude=15;shield.magnitudePerLevel=3;
                shield.statusID=s.skillID;shield.statusIcon=icon;shield.duration=6;
                shield.persistentVFX=Flame("Ward",1.8f,true);
            }
            EditorUtility.SetDirty(binding.effect);
        }
        EditorUtility.SetDirty(v);EditorUtility.SetDirty(s);
        return s;
    }
    static GameObject Prefab(string source,string name,Action<GameObject> edit){
        string path=Root+name+".prefab";
        if(File.Exists(path))return Read<GameObject>(path);
        var go=PrefabUtility.LoadPrefabContents("Assets/Game/Prefabs/"+source+".prefab");
        try{
            go.name=name;
            go.transform.position=Vector3.zero;
            edit(go);
            var result=PrefabUtility.SaveAsPrefabAsset(go,path);
            if(!result)throw new IOException(path);
            return result;
        }finally{PrefabUtility.UnloadPrefabContents(go);}
    }
    static void Set(Object target,string key,Object value){
        var so=new SerializedObject(target);
        so.FindProperty(key).objectReferenceValue=value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
    static void Add(Object target,string field,Object value){
        var so=new SerializedObject(target);
        var list=so.FindProperty(field);
        for(int i=0;i<list.arraySize;i++)
            if(list.GetArrayElementAtIndex(i).objectReferenceValue==value)return;
        int next=list.arraySize;
        list.arraySize=next+1;
        list.GetArrayElementAtIndex(next).objectReferenceValue=value;
        so.ApplyModifiedProperties();
    }
    // All coordinates are measured from the top of each source sheet.
    // The north tail extends below the paws, so its pivot uses the hind feet.
    static Sprite[] View(string direction,int[] baseline,int[] centers){
        string name="Cinderkit"+direction;
        string path=Root+name+".asset";
        if(File.Exists(path))return ReadFrames(path);
        var tex=new Texture2D(2,2,TextureFormat.RGBA32,false);
        if(!tex.LoadImage(File.ReadAllBytes("Assets/Game/Scripts/Editor/"+name+".png"))||
           tex.width!=1254||tex.height!=1254)throw new InvalidDataException(name);
        tex.name=name;tex.wrapMode=TextureWrapMode.Clamp;
        tex.filterMode=FilterMode.Bilinear;
        AssetDatabase.CreateAsset(tex,path);
        int[] edges=direction=="North"?new[]{0,310,616,927,1254}:new[]{0,313,627,940,1254};
        for(int i=0;i<16;i++){
            int col=i%4,row=i/4;
            int left=col*1254/4,right=(col+1)*1254/4;
            int bottom=edges[row+1],top=edges[row];
            var pivot=new Vector2((centers[col]-left)/(float)(right-left),
                (bottom-baseline[i]+32f)/(bottom-top));
            AddFrame(tex,new Rect(left,1254-bottom,right-left,bottom-top),pivot,220,i);
        }
        AssetDatabase.SaveAssets();
        return ReadFrames(path);
    }

    static void UpgradeFacing(MonsterData m){
        var views=new[]{
            ReadFrames(Root+"CinderkitFrames.asset"),
            View("NE",new[]{295,295,295,295,602,603,602,598,895,892,882,876,1229,1218,1204,1227},
                new[]{170,481,793,1103}),
            View("North",new[]{261,261,261,261,599,598,598,596,870,915,875,875,1206,1210,1220,1203},
                new[]{167,475,785,1094}),
            View("SE",new[]{293,293,293,293,605,611,611,611,897,906,918,892,1217,1218,1228,1229},
                new[]{157,471,784,1097}),
            View("South",new[]{294,294,294,294,614,611,612,613,922,922,924,921,1226,1220,1224,1231},
                new[]{157,471,784,1097})
        };
        if(views.Any(v=>v.Length!=16))throw new InvalidDataException("Incomplete Cinderkit atlas.");
        var all=views.SelectMany(v=>v).ToArray();
        foreach(var prefab in new[]{m.monsterPrefab,m.companionPrefab}){
            var current=prefab.GetComponent<CinderkitFacing>();
            if(!current)throw new InvalidOperationException("Missing CinderkitFacing on "+prefab.name);
            if(current.angles!=null&&current.angles.SequenceEqual(all))continue;
            string path=AssetDatabase.GetAssetPath(prefab);
            var go=PrefabUtility.LoadPrefabContents(path);
            try{
                go.GetComponent<CinderkitFacing>().angles=all;
                go.GetComponent<SpriteRenderer>().sprite=views[4][0];
                PrefabUtility.SaveAsPrefabAsset(go,path,out bool saved);
                if(!saved)throw new IOException(path);
            }finally{PrefabUtility.UnloadPrefabContents(go);}
        }
    }

    static void Register(MonsterData m){
        if(!m.monsterPrefab||!m.companionPrefab||!m.monsterCardItem||
           !m.monsterCardPrefab||m.monsterCardItem.monsterData!=m||
           m.monsterCardItem.groundPickupPrefab!=m.monsterCardPrefab)
            throw new InvalidOperationException("Missing Cinderkit prefab or card reference.");
        UpgradeFacing(m);
        if(m.learnableSkills==null||m.learnableSkills.Length!=4)
            throw new InvalidOperationException("Expected four Cinderkit skills.");
        foreach(var actor in new[]{m.monsterPrefab,m.companionPrefab}){
            var animator=actor.GetComponent<Animator>();
            var facing=actor.GetComponent<CinderkitFacing>();
            if(!facing||!facing.biteFlash||!animator||!animator.runtimeAnimatorController||
                !actor.GetComponent<MonsterSkillExecutor>())
                throw new InvalidOperationException("Missing actor integration on "+actor.name);
            var clips=animator.runtimeAnimatorController.animationClips;
            foreach(var key in new[]{"Idle","Walk","Run","Attack","Cast","Death"})
                if(!clips.Any(c=>c&&c.name==key&&c.length>0))
                    throw new InvalidOperationException("Missing animation "+key);
        }
        foreach(var u in m.learnableSkills){
            if(u==null||!u.skillData||!u.skillData.skillIcon||!ModularProjectileRuntime.IsConfigurationSupported(u.skillData))
                throw new InvalidOperationException("Unsupported or incomplete Cinderkit skill");
        }
        Object DB(string name)=>Read<ScriptableObject>(Res+"SaveSystem/"+name+"Database.asset");
        Add(DB("Monster"),"allMonsters",m);
        Add(DB("Item"),"allItems",m.monsterCardItem);
        foreach(var u in m.learnableSkills)Add(DB("Skill"),"allSkills",u.skillData);
        AssetDatabase.SaveAssets();
        Debug.Log("Eight-direction Cinderkit registered. Select a MonsterSpawner and use Tools > Cinderkit > Add to selected spawner.",m);
    }
    [MenuItem("Tools/Cinderkit/Install or verify")]
    public static void Install(){
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var data=AssetDatabase.LoadAssetAtPath<MonsterData>(FileName);
        if(data&&data.monsterID!="cinderkit_01")
            throw new InvalidOperationException("Cinderkit asset path already in use.");
        if(data&&data.monsterPrefab&&data.companionPrefab&&data.monsterCardPrefab){
            Register(data);return;
        }
        if(!AssetDatabase.IsValidFolder(Root.TrimEnd('/')))
            AssetDatabase.CreateFolder("Assets/Game/Prefabs","Cinderkit");
        if(!AssetDatabase.IsValidFolder(Res+"Skils/Cinderkit"))
            AssetDatabase.CreateFolder(Res+"Skils","Cinderkit");
        var frames=Slice("CinderkitFrames",false);
        var icons=Slice("CinderkitIcons",true);
        var controller=Controller(frames);
        var flash=Flame("Bite",1.05f);
        var skills=new MonsterSkillUnlock[4];
        for(int i=0;i<4;i++){
            skills[i]=new MonsterSkillUnlock{skillData=Skill(i,icons[i]),requiredMonsterLevel=1+i*2};
        }
        if(!data){
            data=ScriptableObject.CreateInstance<MonsterData>();
            data.monsterID="cinderkit_01";
            AssetDatabase.CreateAsset(data,FileName);
        }
        data.monsterName="Cinderkit";data.element=MonsterElement.Fire;
        data.description="A quick little fox that sleeps beside warm vents. Its tail flares just before it strikes.";
        data.growthRank="C";data.monsterType="Beast";
        data.icon=data.displaySprite=frames[0];
        data.displayBackground=Read<MonsterData>(Res+"Monster/Golem.asset").displayBackground;
        data.maxHealth=44;data.defense=3;data.damage=7;data.speed=12;
        data.walkSpeed=1.25f;data.runSpeed=3.2f;data.moveSpeed=2.5f;
        data.attackCooldown=1.15f;data.attackRange=1.05f;data.criticalChance=8;
        data.requiredExperience=50;data.maxLevel=40;data.cardLifetime=90;
        data.learnableSkills=skills;
        data.skillDescription="Ember Fang, Flare Bolt, Cinder Veil and Wildfire Ring";
        var existingCard=AssetDatabase.LoadAssetAtPath<ItemData>(Res+"Item/Cards/Cinderkit_Card.asset");
        if(existingCard&&existingCard.itemID!="cinderkit_card")
            throw new InvalidOperationException("Cinderkit card path already in use.");
        var card=Copy<ItemData>(Res+"Item/Cards/Golem_Card.asset",Res+"Item/Cards/Cinderkit_Card.asset");
        card.itemID="cinderkit_card";card.itemName="Cinderkit Card";card.icon=frames[0];
        card.description="Reconstruct Cinderkit at the Research Center before this card expires.";
        card.monsterData=data;data.monsterCardItem=card;
        EditorUtility.SetDirty(data);EditorUtility.SetDirty(card);
        AssetDatabase.SaveAssets();

        void Actor(GameObject go){
            go.GetComponent<Animator>().runtimeAnimatorController=controller;
            go.GetComponent<SpriteRenderer>().sprite=frames[0];
            go.AddComponent<CinderkitFacing>().biteFlash=flash;
            foreach(var text in go.GetComponentsInChildren<TMPro.TMP_Text>(true))
                if(text.text=="Golem")text.text="Cinderkit";
        }
        data.monsterCardPrefab=Prefab("Cards/Golem_Card","Cinderkit_Card",go=>{
            Set(go.GetComponent<ItemPickup>(),"itemData",card);
            go.GetComponent<SpriteRenderer>().sprite=frames[0];
            go.transform.localScale=Vector3.one*.45f;
            var box=go.GetComponent<BoxCollider2D>();
            if(box){box.size=new Vector2(1.4f,1.35f);box.offset=new Vector2(0,.42f);}
        });
        card.groundPickupPrefab=data.monsterCardPrefab;
        data.companionPrefab=Prefab("Monster/Golem_Companion","Cinderkit_Companion",Actor);
        data.monsterPrefab=Prefab("Monster/Golem","Cinderkit",go=>{
            Actor(go);
            Set(go.GetComponent<MonsterController>(),"monsterData",data);
        });
        EditorUtility.SetDirty(data);EditorUtility.SetDirty(card);
        AssetDatabase.SaveAssets();
        Register(data);
    }

    [MenuItem("Tools/Cinderkit/Add to selected spawner")]
    public static void Place(){
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var go=Selection.activeGameObject;
        if(!go||!go.scene.IsValid()||!go.TryGetComponent<MonsterSpawner>(out var spawner)){
            Debug.LogWarning("Select a scene object with MonsterSpawner first.");return;
        }
        Install();
        Add(spawner,"monsterTypes",Read<MonsterData>(FileName));
        Debug.Log("Cinderkit is in this spawn pool. Save the scene to keep the change.",spawner);
    }
}
