using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;
using Era.TidevaleEdit;
using Era.Hud;

// A local presentation layer. The painted cells remain the collision source.
[DisallowMultipleComponent]
public sealed class TamerWorldDetails : MonoBehaviour
{
    Tilemap[] maps;
    Tilemap map;
    TilemapRenderer ground;
    Camera view;
    AudioSource stream;
    TamerMenuArt art;
    Vector2 last;
    Vector3Int center, foot;
    float stride, check, nearest=100, nextStep;
    float lastZoom,lastAspect;
    int surface=-1, used, count;
    bool dirty=true;
    Transform pool;
    readonly List<SpriteRenderer> boards=new List<SpriteRenderer>();
    readonly SpriteRenderer[] motes=new SpriteRenderer[44];
    readonly Vector3[] origin=new Vector3[44];
    readonly int[] kinds=new int[44];
    readonly TileBase[] tiles=new TileBase[65*65];
    Sprite ripple,rail,leaf;
    Vector2 unit;

    void Start()
    {
        art=Resources.Load<TamerMenuArt>("TamerMenuArt");
        if(!art){ enabled=false;return; }
        maps=FindObjectsByType<Tilemap>(FindObjectsInactive.Include,FindObjectsSortMode.None);
        view=Camera.main;
        last=transform.position;
        pool=new GameObject("Nearby terrain details").transform;
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(pool.gameObject,gameObject.scene);
        stream=gameObject.AddComponent<AudioSource>();
        stream.playOnAwake=false;
        stream.spatialBlend=0;
        stream.volume=0;
        stream.loop=true;
        stream.clip=art.river;
        ripple=Shape(0); rail=Shape(1); leaf=Shape(2);
    }

    // Shared small masks. Rail edges have a dark contact shadow and brass studs.
    Sprite Shape(int mode)
    {
        const int n=64;
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,false);
        tex.wrapMode=TextureWrapMode.Clamp;
        var pixels=new Color32[n*n];
        for(int y=0;y<n;y++)for(int x=0;x<n;x++)
        {
            float u=(x-31.5f)/32f,v=(y-31.5f)/32f;
            float d=Mathf.Sqrt(u*u+v*v);
            Color32 c=new Color32(255,255,255,0);
            if(mode==0) c.a=(byte)(230*Mathf.Clamp01(1-Mathf.Abs(d-.89f)*14));
            if(mode==1)
            {
                c=new Color32(56,30,28,255);
                if(y>9&&y<54)c=new Color32(129,64,36,255);
                if(y>37&&y<52)c=new Color32(234,161,78,255);
                if(y>18&&y<25)c=new Color32(168,86,40,255);
                if(x<6||x>57)c=new Color32(42,36,49,255);
                if((x-6)*(x-6)+(y-32)*(y-32)<22)c=new Color32(255,208,110,255);
            }
            if(mode==2 && Mathf.Abs(v)<(1-u*u)*.68f)
                c=v>0?new Color32(255,255,220,255):new Color32(193,160,119,255);
            pixels[y*n+x]=c;
        }
        tex.SetPixels32(pixels);tex.Apply(false,true);
        return Sprite.Create(tex,new Rect(0,0,n,n),Vector2.one*.5f,n,0,SpriteMeshType.FullRect);
    }

    static int Kind(TileBase tile)=>tile is TidevaleTerrain t?t.kind:-1;
    static bool Bridge(int k)=>k==9||k==11;
    static bool Water(int k)=>k==0||k==1;

    void Locate()
    {
        Tilemap found=null;
        foreach(var m in maps)
        {
            if(!m||!m.gameObject.activeInHierarchy)continue;
            var cell=m.WorldToCell(transform.position);
            cell.z=m.cellBounds.zMin;
            if(!m.cellBounds.Contains(cell))continue;
            int k=Kind(m.GetTile(cell));
            if(k<0)continue;
            found=m;surface=k;
            if(Mathf.Abs(foot.x-cell.x)+Mathf.Abs(foot.y-cell.y)>4)dirty=true;
            foot=cell;break;
        }
        if(found==map && found)return;
        map=found;
        dirty=true;
        if(!map){surface=-1;nearest=100;pool.gameObject.SetActive(false);return;}
        ground=map.GetComponent<TilemapRenderer>();
        unit=new Vector2(map.CellToWorld(Vector3Int.right).x-map.CellToWorld(Vector3Int.zero).x,
            map.CellToWorld(Vector3Int.up).y-map.CellToWorld(Vector3Int.zero).y);
        unit=new Vector2(Mathf.Max(.01f,Mathf.Abs(unit.x)),Mathf.Max(.01f,Mathf.Abs(unit.y)));
        pool.gameObject.SetActive(true);
    }

    SpriteRenderer NewSprite(string label)
    {
        var go=new GameObject(label);
        go.transform.SetParent(pool,false);
        return go.AddComponent<SpriteRenderer>();
    }
    void Set(SpriteRenderer r,Sprite s,Vector3 p,float w,float h,float angle,int order)
    {
        r.gameObject.layer=map.gameObject.layer;
        r.sortingLayerID=ground.sortingLayerID;
        r.sortingOrder=ground.sortingOrder+order;
        r.sprite=s;
        r.transform.position=p;
        r.transform.rotation=Quaternion.Euler(0,0,angle);
        r.transform.localScale=new Vector3(w/s.bounds.size.x,h/s.bounds.size.y,1);
        r.enabled=true;
    }
    void Board(Sprite sprite,Vector3 pos,float w,float h,float angle,int order)
    {
        if(used==boards.Count)boards.Add(NewSprite("Cedar"));
        Set(boards[used++],sprite,pos,w,h,angle,order);
    }
    void Deck(Vector3Int cell,Vector3 pos,int k)
    {
        bool across=k==9;
        float length=across?unit.x:unit.y, width=across?unit.y:unit.x;
        float rot=across?0:90;
        Board(art.cedar,pos,length*1.001f,width*1.001f,rot,1);
        for(int side=-1;side<=1;side+=2)
        {
            var normal=across?Vector3Int.up:Vector3Int.right;
            if(Bridge(Kind(map.GetTile(cell+normal*side))))continue;
            var edge=pos+(Vector3)normal*(side*width*.445f);
            Board(rail,edge,length,width*.11f,rot,2);
        }
    }

    void Rebuild()
    {
        dirty=false;
        used=count=0;
        nearest=100;
        int ry=Mathf.Clamp(Mathf.CeilToInt(view.orthographicSize/unit.y)+4,9,32);
        int rx=Mathf.Clamp(Mathf.CeilToInt(view.orthographicSize*view.aspect/unit.x)+4,9,32);
        int w=rx*2+1,h=ry*2+1;
        var start=center-new Vector3Int(rx,ry,0);
        map.GetTilesBlockNonAlloc(new BoundsInt(start,new Vector3Int(w,h,1)),tiles);
        int candidates=0;
        for(int i=0;i<w*h;i++)
        {
            int k=Kind(tiles[i]);
            if(k<0)continue;
            var cell=start+new Vector3Int(i%w,i/w,0);
            var pos=map.GetCellCenterWorld(cell);
            if(Water(k))nearest=Mathf.Min(nearest,Vector2.Distance(pos,transform.position));
            if(Bridge(k)){if(art.cedar)Deck(cell,pos,k);continue;}
            int seed=unchecked((cell.x*73856093)^(cell.y*19349663))&0x7fffffff;
            if(seed%(Water(k)||k==13?6:18)!=0)continue;
            int slot=candidates++;
            if(slot>=motes.Length)slot=seed%candidates;
            if(slot>=motes.Length)continue;
            count=Mathf.Max(count,slot+1);
            if(!motes[slot])motes[slot]=NewSprite("Weather");
            origin[slot]=pos;
            kinds[slot]=k;
            bool drift=k==3||k==4||k==19;
            Set(motes[slot],Water(k)&&slot%2==0?ripple:drift?leaf:art.gleam,pos,1,1,0,3);
        }
        for(int i=used;i<boards.Count;i++)boards[i].enabled=false;
        for(int i=count;i<motes.Length;i++)if(motes[i])motes[i].enabled=false;
    }

    void LateUpdate()
    {
        if(!pool || Time.timeScale<=0)return;
        if(!view)view=Camera.main;
        if(!view)return;
        if(Time.time>=check){Locate();check=Time.time+.15f;}
        Vector2 here=transform.position;
        float dist=Vector2.Distance(here,last);last=here;
        if(dist>2)stride=0;
        else if(dist>.0001f)
        {
            stride+=dist;
            if(stride>.72f&&Time.time>=nextStep)
            {
                stride=0;nextStep=Time.time+.14f;
                AudioManager.Instance?.PlaySound(Bridge(surface)?SoundType.WoodStep:
                    Water(surface)||surface==17?SoundType.WaterStep:SoundType.Footstep);
            }
        }
        if(map&&ground)
        {
            var c=map.WorldToCell(view.transform.position);c.z=foot.z;
            if(view.orthographicSize!=lastZoom||view.aspect!=lastAspect)
            {dirty=true;lastZoom=view.orthographicSize;lastAspect=view.aspect;}
            if(dirty||Mathf.Abs(c.x-center.x)>1||Mathf.Abs(c.y-center.y)>1)
            {center=c;Rebuild();}
            Animate();
        }
        float gain=Mathf.Clamp01(1-nearest/8f)*.48f*TamerPreferences.Effects;
        stream.volume=Mathf.MoveTowards(stream.volume,gain,Time.deltaTime*.4f);
        if(stream.volume>0 && !stream.isPlaying && stream.clip)stream.Play();
        if(stream.volume==0 && stream.isPlaying)stream.Stop();
    }

    void Animate()
    {
        for(int i=0;i<count;i++)
        {
            var r=motes[i];int k=kinds[i];
            bool water=Water(k),fire=k==13||k==15,snow=k==16;
            float t=Mathf.Repeat(Time.time*(water? .45f:fire? .68f:.23f)+i*.618f,1);
            float alpha=Mathf.Sin(t*Mathf.PI);
            var pos=origin[i];
            float size=.14f;
            Color color;
            if(water)
            {
                pos.x+=(t-.5f)*unit.x*.4f;
                size=(i%2==0? .13f+t*.68f:.18f*alpha)*unit.x;
                color=new Color(.67f,1,1,.78f*alpha);
            }
            else
            {
                pos.x+=.36f*Mathf.Sin(i+5*t)+(fire?0:t-.5f);
                pos.y+=(snow?-1:1)*(t-.5f)*1.6f;
                r.transform.rotation=Quaternion.Euler(0,0,i*31+t*240);
                size=fire? .15f:snow? .12f:.2f;
                color=fire?new Color(1,.36f,.05f):snow?Color.white:
                    k==3?new Color(.75f,1,.42f):new Color(1,.8f,.32f);
                color.a=alpha*.86f;
            }
            r.transform.position=pos;
            r.transform.localScale=new Vector3(size,water&&i%2==0?size*.41f:size,1);
            r.color=color;
        }
    }

    void OnDisable(){if(pool)pool.gameObject.SetActive(false);if(stream)stream.Stop();map=null;}
    void OnDestroy()
    {
        foreach(var s in new[]{ripple,rail,leaf})if(s){Destroy(s.texture);Destroy(s);}
        if(pool)Destroy(pool.gameObject);
        if(stream)Destroy(stream);
    }
}
