using System.Collections.Generic;
using UnityEngine;

// One unlit, vertex-coloured mesh per spell. No physics or per-droplet objects.
public sealed class SlimeWaterFX : MonoBehaviour
{
    enum Shape { Volley, Lance, Echo, Crescent, Burst, Pool, Spring, Ward, Charge, Storm, Briar, Tide, Pearl, Dew, Slam, Wake, Mantle, Breaker, Pop }
    Shape shape;
    Transform target;
    Mesh mesh;
    static Material water;
    static int instances;
    readonly List<Vector3> points = new List<Vector3>(800);
    readonly List<Color32> colors = new List<Color32>(800);
    readonly List<int> triangles = new List<int>(1300);
    float born, duration, radius;
    bool attached;
    Color tint;
    static readonly Color Aqua = new Color(.11f,.84f,1);
    static readonly Color Violet = new Color(.65f,.42f,1);
    static readonly Color Ice = new Color(.83f,1,1);
    static readonly Color Deep = new Color(.05f,.23f,.92f);
    const float Tau = 2 * Mathf.PI;

    static readonly Color Gold = new Color(1,.77f,.16f);
    static readonly Color Mint = new Color(.2f,1,.59f);

    public static void Windup(MonsterSkillData skill, Transform caster)
    {
        if (!skill || string.IsNullOrEmpty(skill.skillID)) return;
        string id = skill.skillID;
        if (!id.StartsWith("slime_",System.StringComparison.Ordinal) && id != "bubble_shot" && id != "healing_droplet") return;
        Color ink = id == "slime_storm_pulse" ? Gold :
            id == "slime_jade_pulse" || id == "healing_droplet" ? Mint :
            id == "slime_echo_bubble" ? Violet : Aqua;
        float hit = Mathf.Max(.1f,skill.RuntimeCastDuration*skill.RuntimeImpactProgress);
        Create(Shape.Charge,caster.position,caster,hit,id=="slime_bodyslam" ? .54f : .84f,ink);
        if (id=="slime_bodyslam") Create(Shape.Ward,caster.position,caster,skill.RuntimeCastDuration,.5f,Ice);
    }

    public static void Flight(MonsterSkillData skill, Transform missile)
    {
        Shape kind;
        switch (skill.skillID)
        {
            case "bubble_shot": kind = Shape.Pearl; break;
            case "healing_droplet": kind = Shape.Dew; break;
            case "slime_bubble_volley": kind = Shape.Volley; break;
            case "slime_torrent_lance": kind = Shape.Lance; break;
            case "slime_echo_bubble": kind = Shape.Echo; break;
            case "slime_tide_crescent": kind = Shape.Crescent; break;
            default: return;
        }
        var fx = Create(kind, missile.position, missile, 0, 1, skill.skillID == "healing_droplet" ? Mint : kind == Shape.Echo ? Violet : Aqua);
        if (!fx) return;
        // Reuse the existing projectile's flight logic, replacing only its visual.
        foreach (var renderer in missile.GetComponentsInChildren<Renderer>(true))
            renderer.enabled = false;
    }

    public static void Splash(MonsterSkillData skill, Vector2 point)
    {
        switch (skill.skillID)
        {
            case "healing_droplet": Create(Shape.Ward,point,null,.5f,.8f,Mint); break;
            case "bubble_shot": Create(Shape.Pop,point,null,.42f,.74f,Aqua); break;
            case "slime_bubble_volley": Create(Shape.Burst,point,null,.32f,.46f,Aqua); break;
            case "slime_torrent_lance": Create(Shape.Burst,point,null,.37f,.75f,Ice); break;
            case "slime_echo_bubble": Create(Shape.Burst,point,null,.45f,.7f,Violet); break;
            case "slime_tide_crescent": Create(Shape.Burst,point,null,.3f,.64f,Aqua); break;
        }
    }

    public static void Zone(MonsterSkillData skill, Transform zone, AreaSkillDeliveryData area)
    {
        if (skill.skillID == "slime_storm_pulse")
            Create(Shape.Storm,zone.position,null,.56f,area.radius,Gold);
        else if (skill.skillID == "slime_jade_pulse")
            Create(Shape.Briar,zone.position,null,1.05f,area.radius,Mint);
        else if (skill.skillID == "slime_aqua_pulse")
            Create(Shape.Tide,zone.position,null,.85f,area.radius,Aqua);
        else if (skill.skillID == "slime_maelstrom")
            Create(Shape.Pool, zone.position, zone, area.duration, area.radius, Aqua);
        else if (skill.skillID == "slime_water_burst")
            Create(Shape.Breaker, zone.position, null, .65f, area.radius, Aqua);
        else if (skill.skillID == "slime_aqua_barrier")
            Create(Shape.Ward, zone.position, null, .6f, .68f, Aqua);
    }

    public static SlimeWaterFX Spring(MonsterSkillData skill, Transform zone, SpawnAreaSkillEffectData area)
    {
        if (skill.skillID == "healing_droplet")
            return Create(Shape.Spring, zone.position, zone, area.duration, area.radius, Mint);
        return null;
    }

    static SlimeWaterFX Create(Shape kind, Vector3 pos, Transform follow, float life, float size, Color ink)
    {
        if (instances >= 32) return null;
        if (!water)
        {
            var shader = Resources.Load<Shader>("SlimeWaterRibbon");
            if (!shader || !shader.isSupported) shader = Shader.Find("Sprites/Default");
            if (!shader || !shader.isSupported) return null;
            water = new Material(shader) { name = "Slime • water", hideFlags = HideFlags.HideAndDontSave };
        }
        var go = new GameObject("Water " + kind);
        go.transform.position = pos;
        var fx = go.AddComponent<SlimeWaterFX>();
        instances++;
        fx.shape = kind;
        fx.target = follow;
        fx.attached = follow != null;
        fx.duration = life;
        fx.radius = size;
        fx.born = Time.time;
        fx.tint = ink;
        fx.mesh = new Mesh { name = "Water ribbons" };
        fx.mesh.MarkDynamic();
        go.AddComponent<MeshFilter>().sharedMesh = fx.mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = water;
        r.sortingLayerName = "Actor";
        r.sortingOrder = kind == Shape.Pool ? -30000 : 23980;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        fx.LateUpdate();
        return fx;
    }

    static Vector2 Polar(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));
    static Color Fade(Color c, float alpha) { c.a = Mathf.Clamp01(alpha); return c; }

    void Pair(Vector2 a, Vector2 b, Color ca, Color cb, bool connect)
    {
        int n = points.Count;
        points.Add(a); points.Add(b);
        colors.Add(ca); colors.Add(cb);
        if (!connect) return;
        triangles.Add(n-2); triangles.Add(n-1); triangles.Add(n);
        triangles.Add(n); triangles.Add(n-1); triangles.Add(n+1);
    }

    // Curved strips with a soft outer edge and optional tapered ends.
    void Arc(Vector2 center, float from, float to, float start, float sweep,
             float width, Color color, int steps, bool taper = true)
    {
        for (int i=0; i<=steps; i++)
        {
            float u = (float)i/steps;
            float w = width * (taper ? Mathf.Sin(Mathf.PI*u) : 1);
            float r = Mathf.Lerp(from,to,u);
            Vector2 axis = Polar(start+sweep*u);
            Pair(center+axis*(r-w), center+axis*r, Fade(color,0), color, i>0);
        }
    }

    void Spark(Vector2 p, float size, Color c)
    {
        Pair(p+Vector2.left*size,p+Vector2.left*size, c,c,false);
        Pair(p+Vector2.up*size*1.5f,p+Vector2.down*size*1.5f, c,c,true);
        Pair(p+Vector2.right*size,p+Vector2.right*size, c,c,true);
    }

    void Bolt(float t)
    {
        float length = shape == Shape.Lance ? 1.55f : .84f;
        for (int k=-1; k<=1; k++)
        {
            for (int i=0;i<=12;i++)
            {
                float u = i/12f;
                float x = k*(.09f + .07f*Mathf.Sin(9*u-15*t))*u;
                float w = (1-u)*(k==0 ? .12f : .065f);
                var p = new Vector2(x,-u*length);
                Pair(p-Vector2.right*w,p+Vector2.right*w,Fade(tint,1-u),Fade(Ice,1-u),i>0);
            }
        }
        if (shape == Shape.Lance)
        {
            Pair(Vector2.up*.52f,Vector2.up*.52f,Ice,Ice,false);
            Pair(new Vector2(-.17f,-.13f),new Vector2(.17f,-.13f),tint,Ice,true);
            Pair(Vector2.down*.54f,Vector2.down*.54f,Deep,Deep,true);
            Spark(Vector2.up*.29f,.085f,Color.white);
        }
        else if (shape == Shape.Crescent)
        {
            Arc(Vector2.down*.28f,.58f,.58f,-.15f,3.44f,.34f,tint,32);
            Arc(Vector2.down*.28f,.59f,.59f,-.15f,3.44f,.095f,Ice,32);
            Spark(Vector2.up*.27f,.078f,Ice);
        }
        else
        {
            float r = shape == Shape.Echo ? .28f : .20f;
            Arc(Vector2.zero,r,r,0,Tau,r,tint,24,false);
            Arc(Vector2.zero,r,r,0,Tau,.035f,Ice,24,false);
            Arc(Vector2.zero,r*.8f,r*.8f,.4f,1.65f,.07f,Ice,12);
            Spark(Polar(t*6)*r,.06f,Ice);
            if (shape == Shape.Echo)
                Arc(Vector2.zero,r*1.25f,r*1.25f,-t*8,4,.065f,Violet,20);
        }
    }

    void Whirlpool(float t, float u)
    {
        float a = Mathf.Min(1,Mathf.Min(u*16,(1-u)*10));
        Arc(Vector2.zero,radius,radius,0,Tau,radius,Fade(Deep,.56f*a),56,false);
        Arc(Vector2.zero,radius,radius,0,Tau,.08f,Fade(Aqua,.9f*a),56,false);
        for (int j=0;j<4;j++)
        {
            float phi = j*Tau/4-t*3.4f;
            Arc(Vector2.zero,.06f,radius,phi,5.1f,.56f,Fade(j%2==0 ? Deep : Aqua,.85f*a),42);
            Arc(Vector2.zero,.12f,radius,phi+.16f,5.1f,.085f,Fade(Ice,.85f*a),42);
            Spark(Polar(phi+4)*radius*.79f,.075f*a,Ice);
        }
    }

    void Pulse(float u)
    {
        float fade = 1-u*u;
        float reach = radius*(1-Mathf.Pow(1-u,7));
        Arc(Vector2.zero,radius,radius,0,Tau,.12f,Fade(tint,fade),64,false);
        Arc(Vector2.zero,reach,reach,0,Tau,.52f,Fade(tint,.48f*fade),64,false);
        for (int i=0;i<9;i++)
        {
            float a = Tau*i/9;
            Vector2 axis = Polar(a);
            if (shape == Shape.Tide)
            {
                Arc(Vector2.zero,reach,.12f,a+u*5,2.4f,.45f,Fade(Deep,fade),28);
                Arc(Vector2.zero,reach,.12f,a+u*5+.07f,2.4f,.14f,Fade(Ice,fade),28);
                Spark(Polar(a+u*5)*reach,.1f*fade,Ice);
                continue;
            }
            bool storm = shape==Shape.Storm;
            Vector2 side = Vector2.Perpendicular(axis);
            for (int j=0;j<=12;j++)
            {
                float f=j/12f;
                float wave=storm ? Mathf.Sin(i*19+j*47+Mathf.Floor(u*12)*13) : Mathf.Sin(f*9-u*3+i);
                Vector2 p=axis*reach*f + side*(wave*.18f*f);
                float w=(storm ? .055f : .105f)*(1-f*.8f)*fade;
                Pair(p-side*w,p+side*w,Fade(storm ? Violet : new Color(.02f,.39f,.28f),fade),Fade(tint,fade),j>0);
                if (!storm && j%3==2)
                {
                    Vector2 tip=p+(axis*.16f+side*(j%2==0?.24f:-.24f))*fade;
                    Pair(tip,tip,tint,Ice,true);
                    Pair(p-side*w,p+side*w,tint,Ice,false);
                }
                if (j==12) Spark(p,fade*.11f,storm ? Ice : new Color(1,.52f,.65f));
            }
        }
    }

    // Track the actual movement, including a short lunge stopped by a wall.
    Vector2 previous;
    float surge;
    float pulseAt = -100;
    public void HealPulse() => pulseAt = Time.time;

    public static void Wake(MonsterSkillData s, Transform body, float seconds)
    {
        if (s.skillID != "slime_bodyslam") return;
        var wake = Create(Shape.Wake,body.position,body,seconds,.5f,Aqua);
        if (wake) wake.previous = body.position;
    }

    public static void Slam(MonsterSkillData s, Vector2 at, Vector2 motion)
    {
        if (s.skillID != "slime_bodyslam") return;
        var hit = Create(Shape.Slam,at+Vector2.up*.23f,null,.48f,1.05f,Aqua);
        if (hit && motion.sqrMagnitude>.001f)
            hit.transform.rotation = Quaternion.Euler(0,0,Mathf.Atan2(motion.y,motion.x)*Mathf.Rad2Deg);
    }

    public static SlimeWaterFX Mantle(Transform actor)
    {
        return Create(Shape.Mantle,actor.position,actor,0,.74f,Aqua);
    }

    void Bubble(Vector2 p, float r, Color ink, float alpha)
    {
        Arc(p,r,r,0,Tau,r,Fade(ink,.45f*alpha),24,false);
        Arc(p,r,r,0,Tau,r*.19f,Fade(Ice,.92f*alpha),24,false);
        Arc(p,r*.83f,r*.83f,1.43f,1.19f,r*.29f,Fade(Color.white,alpha),10);
        Arc(p,r*.81f,r*.81f,4.15f,1.6f,r*.22f,Fade(ink,alpha),10);
    }

    void Pearl(float t)
    {
        bool heal = shape==Shape.Dew;
        float r = (heal ? .255f : .30f) + .018f*Mathf.Sin(t*17);
        for (int k=0;k<2;k++)
        {
            for (int i=0;i<=14;i++)
            {
                float v=i/14f;
                float x=(k==0?1:-1)*(.092f+.061f*Mathf.Sin(v*8-t*16));
                Vector2 p=new Vector2(x,-.17f-v*.97f);
                Vector2 w=Vector2.right*(1-v)*.072f;
                Pair(p-w,p+w,Fade(tint,.79f*(1-v)),Fade(Ice,0),i>0);
            }
        }
        for(int j=0;j<4;j++)
        {
            float q=Mathf.Repeat(t*2.25f+j*.25f,1);
            Vector2 p=new Vector2(.21f*Mathf.Sin(j*4+t*5),-.22f-q);
            Arc(p,.062f,.062f,0,Tau,.034f,Fade(tint,1-q),10,false);
        }
        Bubble(Vector2.zero,r,tint,1);
        Spark(Polar(2.28f+.23f*Mathf.Sin(t*9))*r,.055f,Ice);
        if(heal) Cross(Vector2.zero,.129f,1);
        else Bubble(new Vector2(.09f,-.07f),.071f,Aqua,.85f);
    }

    void Cross(Vector2 p, float size, float alpha)
    {
        Color c=Fade(Ice,alpha);
        for(int j=0;j<2;j++)
        {
            Vector2 v=(j==0?Vector2.up:Vector2.right)*size;
            Vector2 w=new Vector2(-v.y,v.x)*.3f;
            Pair(p-v-w,p-v+w,c,c,false);
            Pair(p+v-w,p+v+w,c,c,true);
        }
    }

    void Sanctuary(float t, float u)
    {
        float a=Mathf.Clamp01((1-u)*8);
        float beat=Mathf.Clamp01((Time.time-pulseAt)/.8f);
        Arc(Vector2.zero,radius,radius,0,Tau,radius,Fade(Mint,.17f*a),48,false);
        Arc(Vector2.zero,radius,radius,0,Tau,.10f,Fade(Mint,.95f*a),48,false);
        float r=radius*(1-(1-beat)*(1-beat));
        Arc(Vector2.zero,r,r,0,Tau,Mathf.Min(r,.24f),Fade(Ice,a*(1-beat)),44,false);
        for(int j=0;j<6;j++)
        {
            float phi=Tau*j/6+t*.63f;
            Arc(Vector2.zero,radius*.87f,radius*.96f,phi,.88f,.095f,Fade(Ice,a*.8f),14);
            float q=Mathf.Repeat(t*.82f+j*.37f,1);
            Vector2 p=Polar(phi)*radius*(.38f+.28f*(j%2))+Vector2.up*(q-.5f)*.68f;
            Cross(p,.095f,a*Mathf.Sin(q*Mathf.PI));
        }
    }

    void Shell(float t)
    {
        float r=radius*(.96f+.035f*Mathf.Sin(4*t));
        Vector2 center=Vector2.up*.22f;
        Bubble(center,r,Aqua,.57f);
        for(int j=0;j<3;j++)
        {
            float phi=t*2.6f+j*Tau/3;
            Arc(center,r*.97f,r*1.09f,phi,1.32f,.09f,Ice,19);
            Spark(center+Polar(phi+.65f)*r,.04f+.02f*Mathf.Sin(t*8+j),Ice);
        }
    }

    void Jet(float u)
    {
        Vector2 pos=transform.position;
        Vector2 delta=pos-previous;
        previous=pos;
        if(delta.sqrMagnitude>.00001f)
        {
            surge=Mathf.Atan2(delta.y,delta.x);
            transform.rotation=Quaternion.Euler(0,0,surge*Mathf.Rad2Deg);
        }
        float a=Mathf.Sin(u*Mathf.PI);
        for(int side=-1;side<=1;side+=2)
        {
            for(int i=0;i<=16;i++)
            {
                float v=i/16f;
                var p=new Vector2(.1f-1.27f*v,side*(.17f+.4f*v*v));
                Pair(p,p+Vector2.up*side*(1-v)*.16f,Fade(Aqua,0),Fade(Ice,a*(1-v)),i>0);
            }
        }
    }

    void Spray(float u)
    {
        bool slam=shape==Shape.Slam;
        bool wave=shape==Shape.Breaker;
        float a=1-u;
        float r=radius*(1-a*a*a);
        Arc(Vector2.zero,r,r,0,Tau,Mathf.Min(r,.32f),Fade(Aqua,a),48,false);
        int n=wave?16:9;
        for (int i=0;i<n;i++)
        {
            float phi=slam?Mathf.Lerp(-1.34f,1.34f,i/(float)(n-1)):Tau*i/n;
            float f=.72f+.24f*Mathf.Sin(i*7.22f);
            Vector2 axis=Polar(phi);
            Vector2 p=axis*r*f+Vector2.up*(u*a*(.9f+f));
            float size=(.044f+.042f*f)*a;
            Arc(p,size,size,0,Tau,size,Fade(Ice,a),9,false);
            if(i%3==0) Spark(p,size*.78f,Ice);
            if(wave || slam)
            {
                float width=wave ? .36f : .27f;
                Arc(Vector2.zero,r*.81f,r,phi+u*.52f,width,Mathf.Min(r*.6f,.32f),Fade(Ice,a),12);
            }
        }
        if(wave)
        {
            float back=radius*Mathf.Clamp01((u-.12f)*1.4f);
            Arc(Vector2.zero,back,back,0,Tau,Mathf.Min(back,.14f),Fade(Ice,.8f*a),54,false);
        }
        if(slam) Spark(Vector2.zero,.23f*a*a,Ice);
    }

    void LateUpdate()
    {
        float t = Time.time-born;
        if ((attached && (!target || !target.gameObject.activeInHierarchy)) ||
            (duration>0 && t>=duration)) { Destroy(gameObject); return; }
        if (target) transform.SetPositionAndRotation(target.position,target.rotation);
        float u = duration>0 ? t/duration : 0;
        points.Clear(); colors.Clear(); triangles.Clear();
        if (shape == Shape.Charge)
        {
            for (int i=0;i<5;i++)
            {
                float angle=i*Tau/5+u*3;
                float r=Mathf.Lerp(radius,.15f,u);
                Arc(Vector2.zero,r+.18f,r,angle-.96f,.96f,.07f,tint,12);
                Spark(Polar(angle)*r,.065f,Ice);
            }
        }
        else if (shape==Shape.Storm || shape==Shape.Briar || shape==Shape.Tide) Pulse(u);
        else if (shape == Shape.Pool) Whirlpool(t,u);
        else if (shape == Shape.Spring) Sanctuary(t,u);
        else if (shape == Shape.Pearl || shape == Shape.Dew) Pearl(t);
        else if (shape == Shape.Mantle) Shell(t);
        else if (shape == Shape.Wake) Jet(u);
        else if (shape == Shape.Breaker || shape == Shape.Slam || shape == Shape.Pop) Spray(u);
        else if (shape == Shape.Burst || shape == Shape.Ward)
        {
            float r = radius*(1-(1-u)*(1-u));
            Arc(Vector2.zero,r,r,0,Tau,.16f,Fade(tint,1-u),36,false);
            for (int i=0;i<9;i++)
            {
                float angle = Tau*i/9 + u*.6f;
                Spark(Polar(angle)*r*(.8f+.2f*Mathf.Cos(i*5)),.095f*(1-u),i%2==0 ? tint : Ice);
                var drop = Polar(angle)*r + Vector2.up*(u*(1-u)*(.8f+i%3*.55f));
                Arc(drop,.065f,.065f,angle,Tau,.04f,Fade(Ice,1-u),10,false);
                if (shape == Shape.Ward && i%3==0)
                    Arc(Vector2.zero,r,r,angle+u*4,1.7f,.25f,Fade(Ice,1-u),16);
            }
        }
        else Bolt(t);
        mesh.Clear();
        mesh.SetVertices(points);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles,0);
    }

    void OnDestroy()
    {
        if (!mesh) return;
        Destroy(mesh);
        if (--instances == 0 && water) { Destroy(water); water = null; }
    }
}
