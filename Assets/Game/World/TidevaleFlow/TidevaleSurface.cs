using UnityEngine;
using UnityEngine.Tilemaps;
using Era.TidevaleEdit;
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
using System.Threading.Tasks;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
#endif
namespace TidevaleFlow {
[ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Tilemap),typeof(TilemapRenderer))]
public sealed class TidevaleSurface : MonoBehaviour {
    [System.Serializable] class Patch {
        public int x,y;
        public byte[] source,png;
        public int biomeRevision;
        [System.NonSerialized] public MeshRenderer view;
        [System.NonSerialized] public GameObject decks;
        [System.NonSerialized] public Texture2D texture,mask,climate;
    }
    [SerializeField,HideInInspector] List<Patch> patches=new List<Patch>();
    // Undo can replace the serialized Patch records without destroying the
    // temporary renderers owned by their previous instances.
    readonly HashSet<Patch> displayed=new HashSet<Patch>();
    Mesh quad;
    Texture2D detail;
    MaterialPropertyBlock properties;
    Tilemap terrain;
    TilemapRenderer original;
    [System.NonSerialized] bool sourceDisabledBySurface;
    [System.NonSerialized] bool checkedPlayFrame;
    void RestoreSource(){
        if(original){
            original.forceRenderingOff=false;
            if(sourceDisabledBySurface)original.enabled=true;
        }
        sourceDisabledBySurface=false;
    }
    void HideSource(){
        if(!original)return;
        original.forceRenderingOff=true;
        // Keep the actual Tilemap and its collider active. Only disable
        // the source renderer after the smooth meshes are available.
        if(Application.IsPlaying(gameObject)&&original.enabled){
            sourceDisabledBySurface=true;
            original.enabled=false;
        }
    }
    void LateUpdate(){
        if(!Application.IsPlaying(gameObject)||!original)return;
        if(!checkedPlayFrame){
            checkedPlayFrame=true;
#if UNITY_EDITOR
            RestorePlaySurface();
            Report(false);
#else
            Display();
#endif
        }
        if(displayed.Count>0&&(original.enabled||!original.forceRenderingOff))HideSource();
    }
    void OnEnable(){
        checkedPlayFrame=false;
        detail=Resources.Load<Texture2D>("TidevaleGround");
        terrain=GetComponent<Tilemap>();
        original=GetComponent<TilemapRenderer>();
#if UNITY_EDITOR
        EditorApplication.playModeStateChanged+=OnPlayChange;
        if(!Application.IsPlaying(gameObject)){
            WatchEdits();
            return;
        }
        RestorePlaySurface();
#else
        Display();
#endif
    }
#if UNITY_EDITOR
    void WatchEdits(){
        StopWatching();
        EditorApplication.update+=Tick;
        EditorSceneManager.sceneSaving+=OnSave;
        Tilemap.tilemapTileChanged+=Changed;
        Undo.undoRedoPerformed+=RequestPreview;
        PrefabStage.prefabSaving+=BeforePrefabSave;
        Queue();
    }
    void StopWatching(){
        EditorApplication.update-=Tick;
        EditorSceneManager.sceneSaving-=OnSave;
        Tilemap.tilemapTileChanged-=Changed;
        Undo.undoRedoPerformed-=RequestPreview;
        PrefabStage.prefabSaving-=BeforePrefabSave;
    }
    void RestorePlaySurface(){
        CancelPreview();
        StopWatching();
        // A scene reload may discard hidden preview meshes. Reuse the serialized
        // textures, or build a missing cache only on the running editor instance.
        if(queued||draft||(patches.Count==0&&terrain.GetUsedTilesCount()>0)){
            BakeInternal(false,true,true);
            return;
        }
        queued=false;draft=false;
        Display();
    }
#endif
    void OnDisable(){
#if UNITY_EDITOR
        CancelPreview();
        StopWatching();
        EditorApplication.playModeStateChanged-=OnPlayChange;
        draft=false;
#endif
        ClearViews();
        Dispose(quad);quad=null;
    }
    static void Dispose(Object obj){
        if(!obj)return;
        if(Application.isPlaying)Destroy(obj);else DestroyImmediate(obj);
    }
    static void Release(Patch p){
        if(p.view){
            p.view.enabled=false;
            if(p.decks)p.decks.SetActive(false);
            Dispose(p.view.gameObject);
            p.view=null;
            p.decks=null;
        }
        Dispose(p.texture);p.texture=null;
        Dispose(p.mask);p.mask=null;
        Dispose(p.climate);p.climate=null;
    }
    Mesh PatchMesh(){
        if(quad)return quad;
        quad=new Mesh{name="Flow patch",hideFlags=HideFlags.HideAndDontSave};
        quad.vertices=new[]{Vector3.zero,Vector3.up,new Vector3(1,1,0),Vector3.right};
        quad.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
        quad.colors=new[]{Color.white,Color.white,Color.white,Color.white};
        quad.triangles=new[]{0,1,2,0,2,3};
        quad.RecalculateNormals();
        quad.RecalculateTangents();
        quad.RecalculateBounds();
        return quad;
    }
    void ClearViews(){
        foreach(var item in displayed)Release(item);
        displayed.Clear();
        foreach(var item in patches)Release(item);
        RestoreSource();
    }
    void Display(){
        var current=new HashSet<Patch>(patches);
        foreach(var item in displayed)if(!current.Contains(item))Release(item);
        displayed.Clear();
        // Never hide the source tilemap if a preview fails to load.
        if(patches.Count==0){RestoreSource();return;}
        var material=original.sharedMaterial;
        foreach(var p in patches){
            if(!material||!Show(p,material)){
                ClearViews();
                Debug.LogWarning("Smooth terrain unavailable at "+p.x+", "+p.y+
                    ". Showing terrain tiles. Use Rebuild smooth terrain on TidevaleSurface.",this);
                return;
            }
        }
        foreach(var patch in patches){
            displayed.Add(patch);
            patch.view.enabled=true;
            if(patch.decks)patch.decks.SetActive(true);
        }
        HideSource();
    }
    // Saved previews contain the original low resolution bridge pixels. Read
    // their cell IDs so existing maps upgrade without a rebake or new paint.
    void AddBridges(Patch p,MeshRenderer renderer){
        const int stride=20, side=12, pad=4;
        var cells=p.source;
        if(cells==null||cells.Length!=stride*stride)return;
        for(int y=0;y<side;y++)for(int x=0;x<side;x++){
            // Source is stored north to south with a four-cell border.
            int i=(pad+side-1-y)*stride+pad+x;
            int kind=cells[i];
            if(!CedarBridge.IsDeck(kind))continue;
            // After a quarter turn the lower edge faces east.
            int lower=kind==9?stride:1;
            var face=CedarBridge.Face(!CedarBridge.IsDeck(cells[i+lower]),
                                      !CedarBridge.IsDeck(cells[i-lower]),kind==11);
            if(!face)continue;
            if(!p.decks){
                p.decks=new GameObject("Cedar crossing"){hideFlags=HideFlags.HideAndDontSave};
                p.decks.transform.SetParent(renderer.transform,false);
                var scale=renderer.transform.localScale;
                p.decks.transform.localScale=new Vector3(1f/scale.x,1f/scale.y,1);
            }
            var tile=new GameObject("Deck"){hideFlags=HideFlags.HideAndDontSave,layer=gameObject.layer};
            tile.transform.SetParent(p.decks.transform,false);
            tile.transform.localPosition=new Vector3(x+.5f,y+.5f,0);
            var sr=tile.AddComponent<SpriteRenderer>();
            sr.sprite=face;
            sr.sortingLayerID=renderer.sortingLayerID;
            sr.sortingOrder=renderer.sortingOrder+1;
        }
    }
    bool Show(Patch p,Material material){
        if(p.view&&p.texture&&p.view.sharedMaterial==material&&p.view.HasPropertyBlock()&&
           p.view.gameObject.activeSelf&&p.view.TryGetComponent<MeshFilter>(out var filter)&&filter.sharedMesh)return true;
        Release(p);
        if(p.png==null||p.png.Length==0)return false;
        var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
        texture.hideFlags=HideFlags.HideAndDontSave;
        if(!texture.LoadImage(p.png,true)){Dispose(texture);return false;}
        texture.filterMode=FilterMode.Bilinear;
        texture.wrapMode=TextureWrapMode.Clamp;
        p.texture=texture;
        var go=new GameObject("Flow preview "+p.x+","+p.y);
        go.hideFlags=HideFlags.HideAndDontSave;
        go.layer=gameObject.layer;
        go.transform.SetParent(transform,false);
        go.transform.localPosition=new Vector3(p.x,p.y,0);
        go.transform.localScale=new Vector3(texture.width/16f,texture.height/16f,1);
        go.AddComponent<MeshFilter>().sharedMesh=PatchMesh();
        var renderer=p.view=go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=material;
        renderer.sortingLayerID=original.sortingLayerID;
        renderer.sortingOrder=original.sortingOrder;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows=false;
        renderer.lightProbeUsage=UnityEngine.Rendering.LightProbeUsage.Off;
        renderer.reflectionProbeUsage=UnityEngine.Rendering.ReflectionProbeUsage.Off;
        // Unity copies the block per renderer. Adjacent patches share geometry
        // and material, but can never write into one another's texture binding.
        if(properties==null)properties=new MaterialPropertyBlock();
        properties.Clear();
        properties.SetTexture("_MainTex",texture);
        if(material.HasProperty("_BaseMap"))properties.SetTexture("_BaseMap",texture);
        if(detail&&material.HasProperty("_GroundDetail")&&p.source!=null&&p.source.Length==400){
            // Include the four-cell halo so neighbouring patches blend identically.
            p.mask=new Texture2D(20,20,TextureFormat.RGBA32,false,true);
            p.mask.hideFlags=HideFlags.HideAndDontSave;
            p.mask.filterMode=FilterMode.Bilinear;p.mask.wrapMode=TextureWrapMode.Clamp;
            var pixels=new Color32[400];
            for(int i=0;i<400;i++){
                int k=p.source[i];
                pixels[(19-i/20)*20+i%20]=new Color32(
                    (byte)(k==2||k==3||k==4||k==17||k==19?255:0),
                    (byte)(k==6||k==7||k==20?255:0),
                    (byte)(k==13?255:0),
                    (byte)(k==14||k==15||k==18||k==21?255:0));
            }
            p.mask.SetPixels32(pixels);p.mask.Apply(false,true);
            properties.SetTexture("_GroundDetail",detail);
            properties.SetTexture("_BiomeMasks",p.mask);
            properties.SetFloat("_HasDetail",1);
        }
        if(material.HasProperty("_Climate") && p.source!=null && p.source.Length==400 &&
           System.Array.Exists(p.source,id=>id>=22 && id<=33)){
            p.climate=new Texture2D(20,20,TextureFormat.RGBA32,false,true);
            p.climate.hideFlags=HideFlags.HideAndDontSave;
            p.climate.filterMode=FilterMode.Bilinear;
            p.climate.wrapMode=TextureWrapMode.Clamp;
            var flags=new Color32[400];
            for(int i=0;i<400;i++){
                int id=p.source[i];
                flags[(19-i/20)*20+i%20]=new Color32(
                    (byte)(id>=26&&id<=27?255:0),(byte)(id==28?255:0),
                    (byte)(id>=30?255:0),(byte)(id>=22&&id<=25?255:0));
            }
            p.climate.SetPixels32(flags);p.climate.Apply(false,true);
            properties.SetTexture("_Climate",p.climate);
            properties.SetFloat("_LivingTerrain",1);
        }
        AddBridges(p,renderer);
        renderer.SetPropertyBlock(properties);
        properties.Clear();
        return true;
    }
#if UNITY_EDITOR
    // Neighbour samples inform edge blending without adding colliders to the next section.
    [SerializeField,HideInInspector] byte[] edgeSamples;
    [SerializeField,HideInInspector] int worldOffset;
    public void BakeRoad(int offset,byte[] samples){
        worldOffset=offset;
        edgeSamples=samples;
        BakeInternal(true,false);
    }
    // Editor preference only. Never store draft state on a scene or prefab.
    public static bool FastPainting {
        get => EditorPrefs.GetBool("Tidevale.FastPainting",true);
        set => EditorPrefs.SetBool("Tidevale.FastPainting",value);
    }
    bool queued,draft;
    double next;
    void Queue(){CancelPreview();queued=true;next=0;}
    public void RequestPreview(){
        if(!isActiveAndEnabled||!original||Application.IsPlaying(gameObject))return;
        CancelPreview();
        queued=true;
        next=EditorApplication.timeSinceStartup+(FastPainting ? .35 : .10);
        if(draft)return;
        draft=true;
        original.forceRenderingOff=false;
        foreach(var patch in displayed){
            if(patch.view)patch.view.enabled=false;
            if(patch.decks)patch.decks.SetActive(false);
        }
    }
    void Changed(Tilemap map,Tilemap.SyncTile[] changes){
        if(map==terrain&&changes!=null&&changes.Length>0)RequestPreview();
    }
    void OnSave(Scene scene,string path){
        if(this&&scene==gameObject.scene&&queued)Bake(false);
    }
    void BeforePrefabSave(GameObject root){
        if(this&&root&&queued&&transform.IsChildOf(root.transform))Bake(false);
    }
    void OnPlayChange(PlayModeStateChange state){
        if(!this||!isActiveAndEnabled)return;
        if(state==PlayModeStateChange.ExitingEditMode&&queued)Bake(false);
        if(state==PlayModeStateChange.EnteredPlayMode&&Application.IsPlaying(gameObject))
            RestorePlaySurface();
        if(state==PlayModeStateChange.ExitingPlayMode){
            RestoreSource();
            checkedPlayFrame=false;
        }
        if(state==PlayModeStateChange.EnteredEditMode){
            RestoreSource();
            checkedPlayFrame=false;
            draft=false;
            WatchEdits();
        }
    }
    void Tick(){
        if(!queued||!this||!isActiveAndEnabled||EditorApplication.isCompiling||EditorApplication.isUpdating||
           EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.timeSinceStartup<next)return;
        if(draft&&GUIUtility.hotControl!=0&&EditorApplication.timeSinceStartup<next+1)return;
        if(lastWorker!=null&&!lastWorker.IsCompleted)return;
        lastWorker=null;
        if(pending!=null){AdvancePreview();return;}
        BakeInternal(false,true,false,true);
    }
    // At most one patch per surface is being rendered. Workers use only
    // a private byte snapshot and the pure C# FlowPaint renderer.
    sealed class Preview {
        public List<Patch> result;
        public BiomeSheet sheet;
        public readonly Queue<Patch> jobs=new Queue<Patch>();
        public Task<byte[]> pixels;
        public Texture2D encoder;
    }
    [System.NonSerialized] Preview pending;
    [System.NonSerialized] Task<byte[]> lastWorker;
    void CancelPreview(){
        if(pending==null)return;
        Dispose(pending.encoder);
        pending=null;
    }
    static byte[] Pixels(FlowPaint brush,byte[] input,int offset,int x,int y,bool road){
        var data=brush.Render(input,(offset+x+80)*16,(60-y-FlowPaint.Side)*16);
        if(road&&x==96)
            for(int row=0;row<FlowPaint.Size;row++)
                System.Array.Clear(data,(row*FlowPaint.Size+64)*4,(FlowPaint.Size-64)*4);
        return data;
    }
    static byte[] Encode(ref Texture2D encoder,byte[] data){
        if(!encoder){
            encoder=new Texture2D(FlowPaint.Size,FlowPaint.Size,TextureFormat.RGBA32,false);
            encoder.hideFlags=HideFlags.HideAndDontSave;
        }
        encoder.LoadRawTextureData(data);
        encoder.Apply(false,false);
        return encoder.EncodeToPNG();
    }
    void AdvancePreview(){
        var work=pending;
        try{
            if(work.pixels!=null){
                if(!work.pixels.IsCompleted)return;
                var finished=work.jobs.Dequeue();
                finished.png=Encode(ref work.encoder,work.pixels.GetAwaiter().GetResult());
                work.pixels=null;
            }
            if(work.jobs.Count>0){
                var item=work.jobs.Peek();
                int x=item.x,y=item.y,offset=worldOffset;
                bool road=edgeSamples!=null&&edgeSamples.Length==768;
                byte[] snapshot=item.source;
                lastWorker=work.pixels=Task.Run(()=>Pixels(new FlowPaint(work.sheet),snapshot,offset,x,y,road));
                return;
            }
            CancelPreview();
            queued=false;draft=false;
            patches=work.result;
            Display();
            EditorUtility.SetDirty(this);
            EditorSceneManager.MarkSceneDirty(gameObject.scene);
            SceneView.RepaintAll();
        }catch(System.Exception ex){
            CancelPreview();queued=false;
            Debug.LogException(ex,this);
        }
    }
    public string SurfaceStatus(){
        if(!isActiveAndEnabled)return "Tidevale Surface disabled";
        if(pending!=null)return "Smoothing • "+pending.jobs.Count+" patches left";
        if(queued)return "Waiting for brush release or idle time";
        if(!original||!original.forceRenderingOff)return "Source tiles visible • check Console and terrain layer";
        return "Smooth terrain • "+displayed.Count+" patches";
    }
    [ContextMenu("Diagnose smooth terrain")]
    public void Diagnose(){Report(true);}
    void Report(bool scanOverlaps){
        var map=GetComponent<Tilemap>();
        var renderer=GetComponent<TilemapRenderer>();
        int visible=0;

        foreach(var patch in displayed)if(patch.view&&patch.view.enabled&&patch.view.gameObject.activeInHierarchy)visible++;
        var overlaps=new List<string>();
        if(scanOverlaps&&gameObject.scene.isLoaded)
            foreach(var root in gameObject.scene.GetRootGameObjects())
                foreach(var other in root.GetComponentsInChildren<TilemapRenderer>())
                    if(other!=renderer&&other.enabled&&!other.forceRenderingOff&&
                       other.bounds.Intersects(renderer.bounds))
                        overlaps.Add(other.name+" ("+other.sortingLayerName+" "+other.sortingOrder+")");
        Debug.Log("[Tidevale] "+gameObject.scene.name+" / "+name+" | "+SurfaceStatus()+
            " | Active meshes "+visible+"/"+patches.Count+" | Bounds "+map.cellBounds+
            " | Material "+renderer.sharedMaterial+" | Layer "+renderer.sortingLayerName+
            " | Order "+renderer.sortingOrder+" | Tilemap enabled "+renderer.enabled+" | Source hidden "+renderer.forceRenderingOff+
            (scanOverlaps?" | Overlapping tilemaps "+string.Join(", ",overlaps):""),this);
    }
    static int Floor12(int v)=>Mathf.FloorToInt(v/12f)*12;
    static bool Same(byte[] a,byte[] b){
        if(a==null||a.Length!=b.Length)return false;
        for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;
        return true;
    }
    static int Kind(TileBase t){
        var field=t.GetType().GetField("kind");
        if(field!=null&&field.FieldType==typeof(int))return (int)field.GetValue(t);
        return -1;
    }
    [ContextMenu("Rebuild smooth terrain")]
    public void Rebuild(){Bake(true);}
    public void Bake(bool force){BakeInternal(force,true);}
    void BakeInternal(bool force,bool preview,bool playPreview=false,bool background=false){
        bool road=edgeSamples!=null&&edgeSamples.Length==768;
        if(!isActiveAndEnabled||!terrain||(!playPreview&&Application.IsPlaying(gameObject)))return;
        CancelPreview();
        queued=false;draft=false;
        // New maps and maps erased down to the last cell have no surface.
        if(terrain.GetUsedTilesCount()==0){
            ClearViews();
            if(patches.Count>0){
                patches.Clear();
                if(!playPreview)EditorUtility.SetDirty(this);
                if(!playPreview)EditorSceneManager.MarkSceneDirty(gameObject.scene);
                SceneView.RepaintAll();
            }
            return;
        }
        var bounds=terrain.cellBounds;
        if((long)bounds.size.x*bounds.size.y>1500000||bounds.size.z>1){
            original.forceRenderingOff=false;
            ClearViews();
            Debug.LogError("Flow needs one XY layer with compact bounds. Compress tilemap bounds and rebuild.",this);return;
        }
        var palette=new Dictionary<TileBase,int>();
        var raw=terrain.GetTilesBlock(bounds);
        var grid=new byte[raw.Length];
        for(int i=0;i<raw.Length;i++){
            var t=raw[i];
            if(!t){grid[i]=12;continue;}
            if(!palette.TryGetValue(t,out int k)){
                k=Kind(t);
                if(k<0||k==12||k>33){
                    original.forceRenderingOff=false;
                    ClearViews();
                    Debug.LogError("Use only TidevaleEdit terrain tiles here. Move other tiles to a separate tilemap.",this);return;
                }
                palette.Add(t,k);
            }
            grid[i]=(byte)k;
        }
        var old=new Dictionary<Vector2Int,Patch>();
        foreach(var p in patches)old[new Vector2Int(p.x,p.y)]=p;
        var fresh=new List<Patch>();
        var sheet=System.Array.Exists(grid,k=>k>=22)?BiomeSheet.Read():null;
        var work=background?new Preview{result=fresh,sheet=sheet}:null;
        var brush=background?null:new FlowPaint(sheet);
        bool changed=false;
        const int side=FlowPaint.Side,pad=FlowPaint.Pad,stride=FlowPaint.Stride;
        var input=new byte[stride*stride];
        Texture2D encoder=null;
        try{
            for(int y=Floor12(bounds.yMin);y<bounds.yMax;y+=side)
            for(int x=Floor12(bounds.xMin);x<bounds.xMax;x+=side){
                bool used=false;
                for(int v=0;v<stride;v++)for(int u=0;u<stride;u++){
                    int tx=x+u-pad,ty=y+side-1-v+pad;
                    byte k=12;
                    if(tx>=bounds.xMin&&tx<bounds.xMax&&ty>=bounds.yMin&&ty<bounds.yMax)
                        k=grid[(ty-bounds.yMin)*bounds.size.x+tx-bounds.xMin];
                    else if(road&&ty>=0&&ty<96){
                        if(tx>=-4&&tx<0)k=edgeSamples[ty*8+tx+4];
                        if(tx>=100&&tx<104)k=edgeSamples[ty*8+tx-96];
                    }
                    input[v*stride+u]=k;
                    if(k!=12&&u>=pad&&u<pad+side&&v>=pad&&v<pad+side)used=true;
                }
                if(!used)continue;
                var key=new Vector2Int(x,y);
                if(!old.TryGetValue(key,out Patch p))p=new Patch{x=x,y=y};
                old.Remove(key);
                bool needsGroundUpdate=p.biomeRevision<1 &&
                    System.Array.Exists(input,id=>id>=22 && id<=33);
                if(force||needsGroundUpdate||!Same(p.source,input)||p.png==null||p.png.Length==0){
                    if(background){
                        p=new Patch{x=x,y=y,biomeRevision=1,source=(byte[])input.Clone()};
                        work.jobs.Enqueue(p);
                    }else{
                        p.png=Encode(ref encoder,Pixels(brush,input,worldOffset,x,y,road));
                        p.biomeRevision=1;
                        p.source=(byte[])input.Clone();
                        Release(p);
                    }
                    changed=true;
                }
                fresh.Add(p);
            }
        }finally{Dispose(encoder);}
        if(background&&work.jobs.Count>0){
            pending=work;queued=true;draft=true;
            AdvancePreview();
            return;
        }
        foreach(var p in old.Values){Release(p);changed=true;}
        patches=fresh;
        if(preview)Display();
        if(changed&&!playPreview){
            EditorUtility.SetDirty(this);
            if(!EditorApplication.isPlayingOrWillChangePlaymode)EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }
        SceneView.RepaintAll();
    }
#endif
}
}
