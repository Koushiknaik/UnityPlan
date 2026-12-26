using System.Collections.Generic;
using UnityEngine;

// One vertex-coloured mesh for a cast, independent of the colliders and hit logic.
public sealed class FoxFireFX : MonoBehaviour
{
    enum Form { Charge, Breath, Snare, Phoenix, Trail, Ash }
    static readonly string[] States = { "FoxEmberFang", "FoxFlareBolt", "FoxCinderVeil",
        "FoxWildfireRing", "FoxFlamethrower", "FoxSunlitVolley", "FoxWispDance",
        "FoxBriarflame", "FoxBlueComet", "FoxPhoenixFall" };
    static readonly int[] Hashes = System.Array.ConvertAll(States, Animator.StringToHash);
    static readonly Color Gold = new Color(1,.65f,.05f);
    static readonly Color Flame = new Color(1,.18f,.025f);
    static readonly Color Hot = new Color(1,1,.76f);
    static Material material;
    static int live;
    readonly List<Vector3> vertices=new List<Vector3>(1800);
    readonly List<Color32> colors=new List<Color32>(1800);
    readonly List<int> triangles=new List<int>(1800);
    Mesh mesh;
    Form form;
    Transform anchor;
    Animator owner;
    Vector2 axis;
    AreaSkillDeliveryData area;
    Color hue;
    float lifetime, born;
    int skill;
    bool attached;

    static Color Tint(int index)
    {
        switch(index)
        {
            case 2: case 5: return Gold;
            case 6: return new Color(.8f,.2f,1);
            case 7: return new Color(1,.1f,.32f);
            case 8: return new Color(.13f,.6f,1);
            default: return Flame;
        }
    }

    public static void Cast(Transform actor,Vector2 dir,int hash,float duration)
    {
        int index=System.Array.IndexOf(Hashes,hash);
        if(index>=0) Create(Form.Charge,actor,dir,duration,index,null,actor);
    }

    public static void Ashes(Transform actor) =>
        Create(Form.Ash,actor,Vector2.up,1,0,null,actor);

    public static void Projectile(MonsterSkillData s,Transform missile)
    {
        int index;
        switch(s.skillID)
        {
            case "cinderkit_flare_bolt": index=1; break;
            case "cinderkit_sunlit_volley": index=5; break;
            case "cinderkit_wisp_dance": index=6; break;
            case "cinderkit_blue_comet": index=8; break;
            default: return;
        }
        var sprite=missile.GetComponent<SpriteRenderer>();
        if(sprite && index!=1) sprite.color=Color.Lerp(Tint(index),Color.white,.35f);
        Create(Form.Trail,missile,Vector2.right,0,index,null,missile);
    }

    public static void Zone(MonsterSkillData s,Transform zone,Vector2 dir,
        AreaSkillDeliveryData profile,Transform caster)
    {
        switch(s.skillID)
        {
            case "cinderkit_flamethrower":
                var fox=caster.GetComponent<CinderkitFacing>();
                if(fox) fox.SetFacing(dir);
                Create(Form.Breath,zone,dir,profile.duration,4,profile,zone);
                break;
            case "cinderkit_briarflame":
                Create(Form.Snare,zone,dir,profile.delay+.55f,7,profile,null);
                break;
            case "cinderkit_phoenix_fall":
                Create(Form.Phoenix,zone,dir,profile.delay+.72f,9,profile,null);
                break;
        }
    }

    static void Create(Form mode,Transform origin,Vector2 dir,float life,int index,
        AreaSkillDeliveryData profile,Transform follow)
    {
        if(live>=64) return;
        if(!material)
        {
            var shader=Resources.Load<Shader>("SlimeWaterRibbon");
            if(!shader || !shader.isSupported) return;
            material=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
        }
        var go=new GameObject("Foxfire "+mode);
        go.transform.position=origin.position;
        var fx=go.AddComponent<FoxFireFX>();
        live++;
        fx.form=mode;
        fx.axis=dir;
        fx.born=Time.time;
        fx.lifetime=life;
        fx.skill=index;
        fx.hue=Tint(index);
        fx.area=profile;
        fx.anchor=follow;
        fx.attached=follow!=null;
        if(mode==Form.Charge || mode==Form.Ash) fx.owner=origin.GetComponent<Animator>();
        fx.mesh=new Mesh{name="Foxfire ribbons"};
        fx.mesh.MarkDynamic();
        go.AddComponent<MeshFilter>().sharedMesh=fx.mesh;
        var renderer=go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=material;
        renderer.sortingLayerName="Actor";
        renderer.sortingOrder=29998;
        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows=false;
    }

    void OnDestroy()
    {
        if(!mesh) return;
        Destroy(mesh);
        if(--live==0) Destroy(material);
    }

    static Vector2 Ray(float a) => new Vector2(Mathf.Cos(a),Mathf.Sin(a));
    static Color Fade(Color c,float alpha){c.a=Mathf.Clamp01(alpha);return c;}
    void Point(Vector2 p,Color c)
    {
        triangles.Add(vertices.Count);
        vertices.Add(p);
        colors.Add(c);
    }
    void Stroke(Vector2 a,Vector2 b,float w,float end,Color c,Color d)
    {
        Vector2 side=Vector2.Perpendicular((b-a).normalized);
        Point(a-side*w,c); Point(a+side*w,c); Point(b+side*end,d);
        Point(a-side*w,c); Point(b+side*end,d); Point(b-side*end,d);
    }
    void Spark(Vector2 p,Vector2 dir,float size,Color c)
    {
        Stroke(p-dir*size,p,0,size*.4f,Fade(c,0),c);
        Stroke(p,p+dir*size,size*.4f,0,c,Fade(Hot,c.a));
    }

    void LateUpdate()
    {
        float age=Time.time-born;
        if((attached && (!anchor || !anchor.gameObject.activeInHierarchy)) ||
            (lifetime>0 && age>=lifetime) ||
            (owner && form==Form.Charge && owner.GetCurrentAnimatorStateInfo(0).shortNameHash!=Hashes[skill]))
        {Destroy(gameObject);return;}
        if(anchor) transform.position=anchor.position;
        vertices.Clear(); colors.Clear(); triangles.Clear();
        float t=lifetime>0 ? age/lifetime : age;
        switch(form)
        {
            case Form.Charge: Charge(t); break;
            case Form.Ash: Ash(t); break;
            case Form.Breath: Breath(t); break;
            case Form.Trail: axis=anchor.right; Trail(t); break;
            default: Field(age); break;
        }
        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles,0);
    }

    void Charge(float t)
    {
        float strength=Mathf.Sin(Mathf.PI*Mathf.Clamp01(t*1.55f));
        Vector2 core=Vector2.up*.48f;
        Vector2 mouth=core+axis*.57f;
        for(int i=0;i<10;i++)
        {
            float a=i*Mathf.PI*.2f;
            Vector2 ray=Ray(a+t*5);
            Vector2 p;
            switch(skill)
            {
                case 0: p=mouth-axis*(i*.09f)+Vector2.up*((i%2-.5f)*.27f); break;
                case 2: p=core+ray*.75f; break;
                case 3: p=ray*(.4f+t); break;
                case 4: p=mouth+ray*.16f; strength=1-t; break;
                case 5: p=mouth+Vector2.Perpendicular(axis)*((i%3-1)*.27f)-axis*(i*.04f); break;
                case 6: p=core+ray*.54f+Vector2.up*t; break;
                case 7: p=ray*.67f+Vector2.up*(.6f*t); break;
                case 8: p=mouth+ray*(.7f-strength*.63f); break;
                case 9: p=core+new Vector2((i%2==0?1:-1)*(.3f+.09f*i),.1f*i+t*.4f); break;
                default: p=mouth+ray*(.42f*(1-strength)); break;
            }
            Spark(p,ray,.13f*strength,i%3==0?Hot:hue);
        }
    }

    void Trail(float age)
    {
        Vector2 normal=Vector2.Perpendicular(axis);
        float length=skill==8?1.55f:skill==5?.64f:.92f;
        for(int i=-1;i<=1;i++)
        {
            Vector2 p=axis*.1f;
            for(int j=1;j<=10;j++)
            {
                float u=j*.1f;
                Vector2 q=-axis*(length*u)+normal*(i*.086f+.11f*u*Mathf.Sin(age*21+u*6+i));
                Stroke(p,q,.083f*(1.1f-u),.083f*(1-u),Fade(hue,1.1f-u),Fade(hue,1-u));
                p=q;
            }
        }
        for(int i=0;i<6;i++)
        {
            float u=Mathf.Repeat(i*.17f+age*1.7f,1);
            Spark(-axis*u*length+normal*Mathf.Sin(i*7+age*9)*.22f,axis,.09f*(1-u),hue);
        }
    }

    void Breath(float t)
    {
        Vector2 mouth=axis*.59f+Vector2.up*.31f;
        float half=area.coneAngle*.5f*Mathf.Deg2Rad;
        float angle=Mathf.Atan2(axis.y,axis.x);
        float fade=Mathf.Clamp01((1-t)*8);
        // Draw the outside tongues first so the bright core stays visible.
        for(int k=12;k>=0;k--)
        {
            int i=(k%2==0 ? 1 : -1)*((k+1)/2);
            float lane=i/6f;
            Vector2 dir=Ray(angle+lane*half*.91f);
            Vector2 side=Vector2.Perpendicular(dir);
            float reach=area.radius*(.93f+.07f*Mathf.Sin(33*t+i*2));
            Vector2 p=mouth;
            float previous=.025f;
            Color last=Fade(Hot,fade);
            for(int j=1;j<=20;j++)
            {
                float u=j/20f;
                float curl=.11f*u*Mathf.Sin(13*u-36*t+i);
                Vector2 q=Vector2.Lerp(mouth,dir*reach,u)+side*curl;
                float ripple=.8f+.2f*Mathf.Sin(21*u-42*t+i);
                float width=(.025f+.32f*u)*ripple*Mathf.Clamp01((1-u)*4);
                Color c=Color.Lerp(Hot,Gold,u*1.4f+Mathf.Abs(lane)*.8f);
                c=Color.Lerp(c,Flame,u*u+Mathf.Abs(lane)*.56f);
                c.a=fade*(1-u*.42f);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    Vector2 a=p+side*(previous*sign), b=q+side*(width*sign);
                    Point(p,last);Point(a,Fade(last,0));Point(b,Fade(c,0));
                    Point(p,last);Point(b,Fade(c,0));Point(q,c);
                }
                p=q;
                last=c;
                previous=width;
            }
            float f=Mathf.Repeat(t*2.8f+i*.618f,1);
            Spark(Vector2.Lerp(mouth,dir*area.radius,f),dir,.18f*fade,Hot);
        }
    }

    void Field(float age)
    {
        bool phoenix=form==Form.Phoenix;
        float charge=Mathf.Clamp01(age/area.delay);
        float t=Mathf.Clamp01((age-area.delay)/(lifetime-area.delay));
        float radius=area.radius;
        float fade=1-t*t;
        for(int i=0;i<48;i++)
        {
            Vector2 a=Ray(i*Mathf.PI/24), b=Ray((i+1)*Mathf.PI/24);
            Stroke(a*radius,b*radius,.035f,.035f,Fade(hue,fade),Fade(Gold,fade));
            float ring=radius*(t>0 ? 1-Mathf.Pow(1-t,4) : 1-charge);
            Stroke(a*ring,b*ring,.063f,.063f,Fade(Hot,.7f*fade),Fade(hue,fade));
            if(i%3!=0) continue;
            Vector2 basePoint=a*radius*.81f;
            Vector2 tip=basePoint+Vector2.up*(fade*(.38f+.35f*Mathf.Sin(i+age*12)));
            if(!phoenix) tip-=a*radius*.57f;
            if(t>0) Stroke(basePoint,tip,.15f*fade,0,Fade(hue,fade),Fade(Hot,fade));
            Spark(basePoint+Vector2.up*(t*1.4f),a,.13f*fade,Gold);
        }
        if(!phoenix) return;
        Vector2 center=Vector2.up*(3.7f*(1-charge*charge)+t*.6f);
        for(int side=-1;side<=1;side+=2)
            for(int feather=0;feather<9;feather++)
            {
                float u=feather/8f;
                Vector2 tip=center+new Vector2(side*(.46f+u*1.65f),-.55f+u*1.92f-t*1.7f);
                Vector2 basePoint=center+new Vector2(side*u*.66f,u*.48f);
                Stroke(basePoint,tip,.16f*fade,0,Fade(Gold,fade),Fade(hue,fade));
                Spark(tip,Vector2.up,.12f*fade,Hot);
            }
        Spark(center,Vector2.down,.63f*fade,Hot);
    }

    void Ash(float t)
    {
        for(int i=0;i<32;i++)
        {
            float seed=Mathf.Repeat(i*.618f,1);
            float u=Mathf.Clamp01((t-.28f-seed*.27f)*2.3f);
            Vector2 p=new Vector2(Mathf.Sin(18*i)*(.47f+.26f*u)+.14f*Mathf.Sin(7*u+i),
                .12f+u*(.55f+Mathf.Repeat(i*.317f,1)*1.5f));
            Spark(p,Vector2.up,.105f*Mathf.Sin(u*Mathf.PI),Color.Lerp(Gold,Flame,u));
        }
    }
}
