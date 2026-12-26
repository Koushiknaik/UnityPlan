using System.Collections.Generic;
using UnityEngine;

// Single dynamic mesh per effect. Positions are in the same XY plane as combat.
public sealed class GolemCrystalFX : MonoBehaviour
{
    enum Phase { Flight, Warning, Impact, Charge, Stars }
    Phase phase;
    string id;
    Transform anchor;
    AreaSkillDeliveryData area;
    Vector2 axis;
    Color gem;
    float born, lifetime;
    static Material material;
    static int active;
    Mesh mesh;
    readonly List<Vector3> points = new List<Vector3>(1024);
    readonly List<Color32> colors = new List<Color32>(1024);
    readonly List<int> indices = new List<int>(1024);
    static readonly Color Slate = new Color(.10f,.15f,.22f);
    static readonly Color Light = new Color(.95f,1,.91f);

    public static void Windup(MonsterSkillData s, Transform caster, Vector2 dir)
    {
        float windup = s.RuntimeCastDuration * s.RuntimeImpactProgress;
        if (windup > 0)
            Spawn(s, Phase.Charge, caster.position, dir.normalized, caster, null, windup);
    }

    public static void Dazed(MonsterSkillData s, Transform actor, float seconds)
    {
        if (s.skillID == "golem_rock_smash")
            Spawn(s, Phase.Stars, actor.position, Vector2.up, actor, null, seconds);
    }

    public static void Launch(MonsterSkillData s, Transform missile, Vector2 dir)
    {
        if (!Spawn(s, Phase.Flight, missile.position, dir, missile, null, 0)) return;
        foreach (var renderer in missile.GetComponentsInChildren<Renderer>(true))
            renderer.enabled = false;
    }

    public static void Shatter(MonsterSkillData s, Vector2 at) =>
        Spawn(s, Phase.Impact, at, Vector2.up, null, null, .36f);

    public static void Mark(MonsterSkillData s, Transform zone, Vector2 dir, AreaSkillDeliveryData a)
    {
        if (a.delay > 0) Spawn(s, Phase.Warning, zone.position, dir, zone, a, a.delay);
    }

    public static void Strike(MonsterSkillData s, Vector2 at, Vector2 dir, AreaSkillDeliveryData a) =>
        Spawn(s, Phase.Impact, at, dir, null, a, a.duration > 0 ? a.tickInterval : .68f);

    static bool Spawn(MonsterSkillData s, Phase stage, Vector2 at, Vector2 dir,
        Transform follow, AreaSkillDeliveryData profile, float life)
    {
        Color tint;
        switch (s.skillID)
        {
            case "golem_ground_throw": case "golem_rock_smash": tint = new Color(.95f,.63f,.34f); break;
            case "golem_stone_armor": case "golem_amber_lance": tint = new Color(1,.71f,.14f); break;
            case "golem_amethyst_relay": tint = new Color(.73f,.43f,1); break;
            case "golem_fault_cleave": tint = new Color(1,.32f,.08f); break;
            case "golem_jade_ridge": tint = new Color(.23f,1,.62f); break;
            case "golem_stone_eruption": case "golem_shard_fan": case "golem_runequake":
                tint = new Color(.12f,.89f,1); break;
            default: return false;
        }
        if (active >= 48) return false;
        if (!material)
        {
            var shader = Resources.Load<Shader>("SlimeWaterRibbon");
            if (!shader || !shader.isSupported) return false;
            material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }
        var go = new GameObject(s.skillName + " " + stage);
        go.transform.position = at;
        var fx = go.AddComponent<GolemCrystalFX>();
        active++;
        fx.id = s.skillID;
        fx.phase = stage;
        fx.anchor = follow;
        fx.area = profile;
        fx.axis = dir;
        fx.gem = tint;
        fx.lifetime = life;
        fx.born = Time.time;
        fx.mesh = new Mesh { name = "Golem facets" };
        fx.mesh.MarkDynamic();
        go.AddComponent<MeshFilter>().sharedMesh = fx.mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.sortingLayerName = "Actor";
        renderer.sortingOrder = stage == Phase.Warning ? -29000 : 23979;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        fx.LateUpdate();
        return true;
    }

    void OnDestroy()
    {
        if (!mesh) return;
        Destroy(mesh);
        if (--active == 0) Destroy(material);
    }

    static Vector2 Polar(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));
    static Color Fade(Color c, float a) { c.a = Mathf.Clamp01(a); return c; }
    void Vertex(Vector2 p, Color c)
    {
        indices.Add(points.Count);
        points.Add(p);
        colors.Add(c);
    }
    void Tri(Vector2 a, Vector2 b, Vector2 c, Color color)
    {
        Vertex(a,color); Vertex(b,color); Vertex(c,color);
    }
    void Stroke(Vector2 a, Vector2 b, float width, Color c)
    {
        Vector2 n = Vector2.Perpendicular((b-a).normalized)*width*.5f;
        Tri(a-n,a+n,b+n,c);
        Tri(a-n,b+n,b-n,c);
    }
    void Jewel(Vector2 p, Vector2 up, float h, float w, Color c)
    {
        Vector2 side = Vector2.Perpendicular(up)*w;
        Vector2 tip = p+up*h, foot = p-up*h*.58f;
        Tri(tip,p+side,foot,Fade(Color.Lerp(c,Slate,.58f),c.a));
        Tri(tip,p-side,foot,c);
        Tri(tip,p-side,p,Fade(Color.Lerp(c,Light,.65f),c.a));
        Tri(tip,p+side*.18f,foot,Fade(Light,c.a));
    }

    void LateUpdate()
    {
        float age = Time.time-born;
        if ((phase != Phase.Impact && (!anchor || !anchor.gameObject.activeInHierarchy)) ||
            (lifetime > 0 && age >= lifetime))
        { Destroy(gameObject); return; }
        points.Clear(); colors.Clear(); indices.Clear();
        if (anchor)
        {
            Vector2 delta = anchor.position-transform.position;
            if (phase == Phase.Flight && delta.sqrMagnitude > .000001f) axis = delta.normalized;
            transform.position = anchor.position;
        }
        if (phase == Phase.Flight) Missile(age);
        else if (phase == Phase.Charge) Charge(age/lifetime);
        else if (phase == Phase.Stars) Stars(age/lifetime);
        else Field(age/lifetime);
        mesh.Clear();
        mesh.SetVertices(points);
        mesh.SetColors(colors);
        mesh.SetTriangles(indices,0);
    }

    void Stars(float t)
    {
        for (int i=0;i<3;i++)
        {
            Vector2 orbit = Polar(t*8+i*2.094f);
            Vector2 p = new Vector2(orbit.x*.36f,1.6f+orbit.y*.12f);
            float h = .13f*Mathf.Clamp01((1-t)*6);
            Jewel(p,Vector2.up,h,h*.36f,Color.yellow);
            Jewel(p,Vector2.right,h*.81f,h*.33f,Light);
        }
    }

    void Charge(float t)
    {
        Vector2 core = Vector2.up*.78f;
        Vector2 side = Vector2.Perpendicular(axis);
        Vector2 hand = core + axis*(.36f+.42f*t*t*t);
        float size = .05f+.16f*t;
        switch (id)
        {
            case "golem_ground_throw":
                Vector2 rock = Vector2.Lerp(-axis*.48f,hand,t)+Vector2.up*(3*t*(1-t));
                Jewel(rock,Polar(t*6),size*1.5f,size,Slate);
                Jewel(rock,Polar(t*6),size*.8f,size*.5f,gem);
                break;
            case "golem_shard_fan":
                for (int i=-1;i<=1;i++)
                    Jewel(hand+side*i*(.52f-.29f*t),axis+side*i*.3f,size,.08f,gem);
                break;
            case "golem_amber_lance":
                Stroke(hand-axis*t,hand+axis*.64f*t,.04f,Light);
                Jewel(hand,axis,size*3,.1f,gem);
                break;
            case "golem_amethyst_relay":
                for (int i=0;i<3;i++)
                    Jewel(hand+Polar(i*2.094f+7*t)*(.65f-.5f*t),axis,size*.7f,.07f,gem);
                break;
            case "golem_fault_cleave":
                for (int i=0;i<14;i++)
                {
                    float a = Mathf.Atan2(axis.y,axis.x)+t*2.7f-1.35f;
                    Stroke(core+Polar(a-i*.07f)*.88f,core+Polar(a-(i+1)*.07f)*.88f,
                        .11f-i*.007f,Fade(gem,1-i/14f));
                }
                break;
            case "golem_jade_ridge":
                for (int i=1;i<=4;i++)
                    Jewel(axis*i*.34f,Vector2.up,size*i*.5f,.075f,gem);
                break;
            case "golem_rock_smash":
                for (int i=-1;i<=1;i+=2)
                    Jewel(new Vector2(i*(.75f-.25f*t),.28f+3.8f*t*(1-t)),Vector2.up,size,size,gem);
                break;
            case "golem_stone_eruption":
                for (int i=-2;i<=2;i++)
                    Jewel(new Vector2(i*.31f,t*t*(1.6f-.2f*Mathf.Abs(i))),Vector2.up,size,.06f,gem);
                break;
            case "golem_stone_armor":
                for (int i=0;i<6;i++)
                    Jewel(core+Polar(i*1.047f+t)*(.98f-.34f*t),Vector2.up,size*1.5f,size,gem);
                break;
            case "golem_runequake":
                for (int i=0;i<6;i++)
                {
                    float angle = i*1.047f+3*t;
                    Vector2 p = core+Polar(angle)*(.36f+.64f*t);
                    Stroke(p,core+Polar(angle+2.094f)*(.36f+.64f*t),.026f,Fade(gem,.75f));
                    Jewel(p,Polar(angle),size,.075f,gem);
                }
                break;
        }
    }

    void Missile(float age)
    {
        bool lance = id == "golem_amber_lance", rock = id == "golem_ground_throw";
        float size = lance ? .44f : rock ? .28f : .19f;
        Vector2 side = Vector2.Perpendicular(axis);
        for (int i=-1;i<=1;i++)
        {
            Vector2 offset = side*(i*.09f);
            Vertex(offset+side*.075f,Fade(gem,.7f));
            Vertex(offset-side*.075f,Fade(gem,.7f));
            Vertex(offset-axis*size*(i==0 ? 5 : 3),Fade(gem,0));
        }
        Jewel(Vector2.zero,rock ? Polar(age*10) : axis,size,rock ? size : .115f,rock ? Slate : gem);
        if (rock) Jewel(Vector2.zero,Polar(age*10),.12f,.09f,new Color(.2f,1,1));
        if (id == "golem_amethyst_relay")
            for (int i=0;i<3;i++)
                Jewel(Polar(age*12+i*2.094f)*.23f,axis,.1f,.055f,gem);
    }

    void Field(float t)
    {
        bool mark = phase == Phase.Warning, armor = id == "golem_stone_armor";
        bool line = area && area.shape == SkillAreaShape.Line;
        bool cone = area && area.shape == SkillAreaShape.Cone;
        float r = armor ? .76f : area ? area.radius : .56f;
        float fade = mark ? .5f+.5f*t : 1-t*t;
        float wave = mark ? 1 : 1-Mathf.Pow(1-t,4);
        float span = cone ? area.coneAngle*Mathf.Deg2Rad : Mathf.PI*2;
        float start = Mathf.Atan2(axis.y,axis.x)-span*.5f;
        Vector2 side = Vector2.Perpendicular(axis);
        if (line)
        {
            Vector2 edge = side*area.width*.5f;
            Vector2 end = axis*area.length*wave;
            Stroke(Vector2.zero,end,area.width,Fade(gem,.16f*fade));
            Stroke(edge,end+edge,.035f,Fade(gem,fade));
            Stroke(-edge,end-edge,.035f,Fade(gem,fade));
            Stroke(end-edge,end+edge,.06f,Fade(Light,fade));
        }
        else
        {
            for (int i=0;i<48;i++)
            {
                Vector2 a = Polar(start+span*i/48)*r*wave;
                Vector2 b = Polar(start+span*(i+1)/48)*r*wave;
                if (mark) Tri(Vector2.zero,a,b,Fade(gem,.16f));
                Stroke(a,b,.15f,Fade(gem,.29f*fade));
                Stroke(a,b,.035f,Fade(Light,fade));
                if (i%4!=0) Stroke(a*.89f,b*.89f,.04f,Fade(gem,fade));
                if (cone && (i==0 || i==47)) Stroke(Vector2.zero,i==0?a:b,.04f,Fade(gem,fade));
            }
        }
        if (id == "golem_runequake" && !mark)
        {
            for (int i=0;i<6;i++)
            {
                float angle = (i+t)*Mathf.PI/3;
                Vector2 ray = Polar(angle);
                Vector2 a = ray*r*.82f;
                Vector2 b = Polar(angle+2*Mathf.PI/3)*r*.82f;
                Stroke(a,b,.13f,Fade(gem,.32f*fade));
                Stroke(a,b,.035f,Fade(Light,fade));
                Jewel(a,ray,.38f*fade,.2f*fade,Fade(gem,fade));
                Vector2 inner = Polar(-angle)*r*.32f;
                Stroke(inner,Polar(-angle+Mathf.PI/3)*r*.32f,.06f,Fade(gem,fade));
                Jewel(ray*r*wave,ray,.22f*fade,.06f*fade,Fade(Light,fade));
            }
            return;
        }
        int count = line ? 9 : cone ? 7 : armor ? 6 : 12;
        for (int i=0;i<count;i++)
        {
            float u = (i+.5f)/count;
            Vector2 ray = Polar(start+span*u+(armor ? t*1.4f : 0));
            Vector2 p = line ? axis*(area.length*u) : ray*r*(armor ? 1 : .78f);
            if (mark)
            {
                Jewel(p,line ? axis : ray,.15f*t,.075f,Fade(gem,fade));
                continue;
            }
            float seed = Mathf.Repeat(i*.618f,1);
            float rise = Mathf.Clamp01((t-(line ? u*.4f : seed*.14f))*8)*fade;
            if (area && !armor)
            {
                Vector2 root = line ? p-axis*.45f : p*.28f;
                Vector2 bend = (p+root)*.5f+Vector2.Perpendicular(ray)*.14f;
                Stroke(root,bend,.07f,Fade(Slate,fade));
                Stroke(bend,p,.07f,Fade(Slate,fade));
                Stroke(bend,p,.028f,Fade(gem,fade));
            }
            float h = (armor ? .32f : !area ? .13f : id=="golem_rock_smash" ? .24f : .76f)*rise;
            Vector2 up = armor ? Vector2.up : (Vector2.up+ray*.36f).normalized;
            Jewel(p+up*h*.35f,up,h,.32f*h,Fade(gem,fade));
            Vector2 chip = (line ? p : p*wave)+ray*.36f*t+Vector2.up*(seed*2.8f*t*(1-t));
            Jewel(chip,Polar(i+9*t),.12f*fade,.085f*fade,Fade(Slate,fade));
            Jewel(chip+ray*.17f,Vector2.up,.1f*fade,.035f*fade,Fade(Light,fade));
        }
    }
}
