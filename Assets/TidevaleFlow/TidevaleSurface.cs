using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
#endif
namespace TidevaleFlow {
[ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Tilemap),typeof(TilemapRenderer))]
public sealed class TidevaleSurface : MonoBehaviour {
    [System.Serializable] class Patch {
        public int x,y;
        public byte[] source,png;
        [System.NonSerialized] public MeshRenderer view;
        [System.NonSerialized] public Texture2D texture,mask;
    }
    [SerializeField,HideInInspector] List<Patch> patches=new List<Patch>();
    Mesh quad;
    Texture2D detail;
    MaterialPropertyBlock properties;
    Tilemap terrain;
    TilemapRenderer original;
    void OnEnable(){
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
        StopWatching();
        // A scene reload may discard hidden preview meshes. Reuse the serialized
        // textures, or build a missing cache only on the running editor instance.
        if(draft||(patches.Count==0&&terrain.GetUsedTilesCount()>0)){
            BakeInternal(false,true,true);
            return;
        }
        queued=false;draft=false;
        Display();
    }
#endif
    void OnDisable(){
#if UNITY_EDITOR
        StopWatching();
        EditorApplication.playModeStateChanged-=OnPlayChange;
        draft=false;
#endif
        if(original)original.forceRenderingOff=false;
        foreach(var p in patches)Release(p);
        Dispose(quad);quad=null;
    }
    static void Dispose(Object obj){
        if(!obj)return;
        if(Application.isPlaying)Destroy(obj);else DestroyImmediate(obj);
    }
    static void Release(Patch p){
        if(p.view){
            p.view.enabled=false;
            Dispose(p.view.gameObject);
            p.view=null;
        }
        Dispose(p.texture);p.texture=null;
        Dispose(p.mask);p.mask=null;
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
    void Display(){
        // Never hide the source tilemap if a preview fails to load.
        if(patches.Count==0){original.forceRenderingOff=false;return;}
        var material=original.sharedMaterial;
        foreach(var p in patches){
            if(!material||!Show(p,material)){
                original.forceRenderingOff=false;
                foreach(var item in patches)Release(item);
                Debug.LogWarning("Smooth terrain unavailable at "+p.x+", "+p.y+
                    ". Showing terrain tiles. Use Rebuild smooth terrain on TidevaleSurface.",this);
                return;
            }
        }
        foreach(var patch in patches)if(patch.view)patch.view.enabled=true;
        original.forceRenderingOff=true;
    }
    bool Show(Patch p,Material material){
        if(p.view&&p.texture&&p.view.sharedMaterial==material)return true;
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
    void Queue(){queued=true;next=0;}
    public void RequestPreview(){
        if(!isActiveAndEnabled||!original||Application.IsPlaying(gameObject))return;
        queued=true;
        next=EditorApplication.timeSinceStartup+.45;
        if(draft)return;
        draft=true;
        original.forceRenderingOff=false;
        foreach(var patch in patches)if(patch.view)patch.view.enabled=false;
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
        if(state==PlayModeStateChange.EnteredEditMode){
            draft=false;
            WatchEdits();
        }
    }
    void Tick(){
        if(!queued||!this||!isActiveAndEnabled||EditorApplication.isCompiling||EditorApplication.isUpdating||
           EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.timeSinceStartup<next)return;
        if(draft&&(FastPainting||GUIUtility.hotControl!=0))return;
        Bake(false);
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
    void BakeInternal(bool force,bool preview,bool playPreview=false){
        bool road=edgeSamples!=null&&edgeSamples.Length==768;
        if(!isActiveAndEnabled||!terrain||(!playPreview&&Application.IsPlaying(gameObject)))return;
        queued=false;draft=false;
        // New maps and maps erased down to the last cell have no surface.
        if(terrain.GetUsedTilesCount()==0){
            original.forceRenderingOff=false;
            if(patches.Count>0){
                foreach(var obsolete in patches)Release(obsolete);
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
            foreach(var patch in patches)Release(patch);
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
                if(k<0||k==12||k>21){
                    original.forceRenderingOff=false;
                    foreach(var patch in patches)Release(patch);
                    Debug.LogError("Use only TidevaleEdit terrain tiles here. Move other tiles to a separate tilemap.",this);return;
                }
                palette.Add(t,k);
            }
            grid[i]=(byte)k;
        }
        var old=new Dictionary<Vector2Int,Patch>();
        foreach(var p in patches)old[new Vector2Int(p.x,p.y)]=p;
        var fresh=new List<Patch>();
        var brush=new FlowPaint();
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
                if(force||!Same(p.source,input)||p.png==null||p.png.Length==0){
                    if(!encoder)encoder=new Texture2D(FlowPaint.Size,FlowPaint.Size,TextureFormat.RGBA32,false);
                    var rgba=brush.Render(input,(worldOffset+x+80)*16,(60-y-side)*16);
                    if(road&&x==96){
                        for(int row=0;row<FlowPaint.Size;row++)
                            System.Array.Clear(rgba,(row*FlowPaint.Size+64)*4,(FlowPaint.Size-64)*4);
                    }
                    encoder.LoadRawTextureData(rgba);
                    encoder.Apply(false,false);
                    p.png=encoder.EncodeToPNG();
                    p.source=(byte[])input.Clone();
                    Release(p);
                    changed=true;
                }
                fresh.Add(p);
            }
        }finally{Dispose(encoder);}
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
