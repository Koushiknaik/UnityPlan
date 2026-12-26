using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Optional, in-game world-space debug outlines for modular skills.
/// No physics, targeting, VFX, save or combat state is modified.
/// One enabled manager is sufficient. Calls are no-ops when disabled.
/// </summary>
[DisallowMultipleComponent]
public sealed class SkillRangeDebug : MonoBehaviour
{
    public static SkillRangeDebug Instance { get; private set; }

    [Header("Debug")]
    [SerializeField] bool showRanges = true;
    [Tooltip("Normally disabled outside the Editor and Development Builds.")]
    [SerializeField] bool allowInReleaseBuild = false;
    [SerializeField] bool showAreaOutlines = true;
    [SerializeField] bool showProjectileSweeps = true;
    [SerializeField] bool showTargetingRange = true;
    [SerializeField] bool showLabels = true;

    [Header("Rendering")]
    [Tooltip("Optional unlit material that supports vertex colors. Created at runtime if omitted.")]
    [SerializeField] Material lineMaterial;
    [SerializeField] string sortingLayer = "Default";
    [SerializeField] int sortingOrder = 30000;
    [Min(0.005f)] [SerializeField] float lineWidth = 0.035f;
    [Tooltip("World Z offset only; does not change the XY hit geometry.")]
    [SerializeField] float visualZOffset = -0.02f;
    [Range(12,128)] [SerializeField] int circleSegments = 64;
    [Tooltip("Assign the gameplay camera if it is not tagged MainCamera.")]
    [SerializeField] Camera labelCamera;
    [Range(10,28)] [SerializeField] int labelFontSize = 13;

    [Header("Colors")]
    [SerializeField] Color enemyAreaColor = new Color(1f,0.25f,0.2f,0.95f);
    [SerializeField] Color allyAreaColor = new Color(0.25f,1f,0.45f,0.95f);
    [SerializeField] Color targetingColor = new Color(1f,0.82f,0.15f,0.9f);
    [SerializeField] Color projectileColor = new Color(0.2f,0.85f,1f,0.95f);

    [Header("Lifetime and limits")]
    [Min(0.1f)] [SerializeField] float snapshotSeconds = 1.5f;
    [Min(0.05f)] [SerializeField] float liveRefreshSeconds = 0.15f;
    [Range(16,256)] [SerializeField] int maxOutlines = 128;

    struct Key : IEquatable<Key>
    {
        public int owner, slot;
        public Key(int a,int b) { owner=a; slot=b; }
        public bool Equals(Key other) => owner==other.owner && slot==other.slot;
        public override bool Equals(object obj) => obj is Key other && Equals(other);
        public override int GetHashCode() { unchecked { return owner*397 ^ slot; } }
    }

    sealed class Outline
    {
        public LineRenderer line;
        public float expiresAt;
        public string label;
        public Vector3 labelPosition;
        public Color color;
    }

    readonly Dictionary<Key,Outline> active = new Dictionary<Key,Outline>();
    readonly Stack<Outline> pool = new Stack<Outline>();
    readonly List<Key> expired = new List<Key>();
    Material generatedMaterial;
    GUIStyle labelStyle;
    int snapshotID;
    bool warnedShader;

    public bool ShowingRanges => showRanges;
    public static bool IsDrawing =>
        Instance!=null && Instance.isActiveAndEnabled && Instance.showRanges &&
        (Application.isEditor || Debug.isDebugBuild || Instance.allowInReleaseBuild);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatic() => Instance=null;

    void OnEnable()
    {
        if (Instance!=null && Instance!=this)
        {
            Debug.LogWarning("Only one SkillRangeDebug manager is needed.",this);
            enabled=false;
            return;
        }
        Instance=this;
    }

    void OnDisable()
    {
        if (Instance==this) Instance=null;
        ReleaseAll();
    }

    void OnDestroy()
    {
        ReleaseAll();
        if (generatedMaterial!=null) Destroy(generatedMaterial);
    }

    // Useful for an ordinary Unity UI Toggle or Button and for APK testing.
    public void SetDebugEnabled(bool value)
    {
        showRanges=value;
        if (!value) ReleaseAll();
    }
    public void ToggleDebug() => SetDebugEnabled(!showRanges);

    void LateUpdate()
    {
        if (!IsDrawing)
        {
            if (active.Count>0) ReleaseAll();
            return;
        }

        float now=Time.time;
        expired.Clear();
        foreach (var pair in active)
            if (pair.Value.line==null || pair.Value.expiresAt<=now)
                expired.Add(pair.Key);
        foreach (Key key in expired) Release(key);
    }

    void Release(Key key)
    {
        if (!active.TryGetValue(key,out Outline shape)) return;
        active.Remove(key);
        if (shape.line!=null)
        {
            shape.line.enabled=false;
            shape.line.gameObject.SetActive(false);
            pool.Push(shape);
        }
    }

    void ReleaseAll()
    {
        foreach (var pair in active)
        {
            Outline shape=pair.Value;
            if (shape.line==null) continue;
            shape.line.enabled=false;
            shape.line.gameObject.SetActive(false);
            pool.Push(shape);
        }
        active.Clear();
        expired.Clear();
    }

    Material GetMaterial()
    {
        if (lineMaterial!=null) return lineMaterial;
        if (generatedMaterial!=null) return generatedMaterial;
        Shader shader=Shader.Find("Sprites/Default");
        if (shader==null) shader=Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (shader==null)
        {
            if (!warnedShader)
            {
                warnedShader=true;
                Debug.LogWarning("SkillRangeDebug: assign an unlit, vertex-color Line Material.",this);
            }
            return null;
        }
        generatedMaterial=new Material(shader) { name="Skill Range Debug (runtime)", hideFlags=HideFlags.DontSave };
        if (generatedMaterial.HasProperty("_MainTex")) generatedMaterial.SetTexture("_MainTex",Texture2D.whiteTexture);
        if (generatedMaterial.HasProperty("_Color")) generatedMaterial.SetColor("_Color",Color.white);
        return generatedMaterial;
    }

    Outline Get(Key key,Color color,float lifetime,Vector3 labelAt,string label)
    {
        if (!IsDrawing) return null;
        if (!active.TryGetValue(key,out Outline entry) || entry.line==null)
        {
            if (active.ContainsKey(key)) active.Remove(key);
            if (active.Count>=maxOutlines) return null;
            Material material=GetMaterial();
            if (material==null) return null;

            entry=null;
            while (pool.Count>0 && entry==null)
            {
                var candidate=pool.Pop();
                if (candidate.line!=null) entry=candidate;
            }
            if (entry==null)
            {
                var go=new GameObject("Skill Debug Outline");
                go.layer=gameObject.layer;
                go.transform.SetParent(transform,false);
                var line=go.AddComponent<LineRenderer>();
                line.useWorldSpace=true;
                line.alignment=LineAlignment.View;
                line.textureMode=LineTextureMode.Stretch;
                line.widthCurve=AnimationCurve.Linear(0f,1f,1f,1f);
                line.numCornerVertices=2;
                line.numCapVertices=2;
                line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows=false;
                entry=new Outline { line=line };
            }
            entry.line.sharedMaterial=material;
            entry.line.gameObject.SetActive(true);
            active[key]=entry;
        }

        var r=entry.line;
        r.gameObject.layer=gameObject.layer;
        r.sortingLayerName=sortingLayer;
        r.sortingOrder=Mathf.Clamp(sortingOrder,-32768,32767);
        r.widthMultiplier=Mathf.Max(0.005f,lineWidth);
        r.startColor=r.endColor=color;
        r.enabled=true;
        entry.color=color;
        entry.label=label;
        entry.labelPosition=labelAt;
        entry.expiresAt=Time.time+Mathf.Max(0.05f,lifetime);
        return entry;
    }

    Key SnapshotKey() { unchecked { return new Key(0,++snapshotID); } }
    float Hold(bool instant) => instant ? snapshotSeconds : liveRefreshSeconds;
    Color Team(bool allies) => allies ? allyAreaColor : enemyAreaColor;
    int Segments => Mathf.Clamp(circleSegments,12,128);

    static bool Finite(float f) => !float.IsNaN(f) && !float.IsInfinity(f);
    static bool ValidPoint(Vector3 p) => Finite(p.x) && Finite(p.y) && Finite(p.z);
    static Vector2 Direction(Vector2 d) => d.sqrMagnitude>0.000001f ? d.normalized : Vector2.down;
    Vector3 V(Vector3 center,Vector2 delta) => new Vector3(center.x+delta.x,center.y+delta.y,center.z+visualZOffset);

    static string Number(float value) => value.ToString("0.##");
    string RadiusLabel(string prefix,float radius) => showLabels ? prefix+"  R "+Number(radius) : null;
    string BoxLabel(float length,float width) => showLabels ? Number(length)+" × "+Number(width) : null;

    void Circle(Key key,Vector3 center,float radius,Color color,float lifetime,string label)
    {
        if (!ValidPoint(center) || !Finite(radius) || radius<=0f) return;
        Outline entry=Get(key,color,lifetime,center,label);
        if (entry==null) return;
        var line=entry.line;
        line.loop=true;
        int n=Segments;
        line.positionCount=n;
        for (int i=0;i<n;i++)
        {
            float a=i*(Mathf.PI*2f/n);
            line.SetPosition(i,V(center,new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius));
        }
    }

    void Rectangle(Key key,Vector3 center,Vector2 direction,float length,float width,
        bool centered,Color color,float lifetime,string label)
    {
        if (!ValidPoint(center) || !Finite(length) || !Finite(width) || length<=0f || width<=0f) return;
        Vector2 dir=Direction(direction), side=new Vector2(-dir.y,dir.x)*width*0.5f;
        Vector2 back=centered ? -dir*length*0.5f : Vector2.zero;
        Vector2 end=back+dir*length;

        Outline entry=Get(key,color,lifetime,V(center,(back+end)*0.5f),label);
        if (entry==null) return;
        var line=entry.line;
        line.loop=true;
        line.positionCount=4;
        line.SetPosition(0,V(center,back+side));
        line.SetPosition(1,V(center,end+side));
        line.SetPosition(2,V(center,end-side));
        line.SetPosition(3,V(center,back-side));
    }

    void Cone(Key key,Vector3 center,Vector2 direction,float radius,float angle,Color color,float lifetime)
    {
        if (!ValidPoint(center) || !Finite(radius) || radius<=0f || !Finite(angle)) return;
        angle=Mathf.Clamp(angle,0f,360f);
        if (angle>=359.999f)
        { Circle(key,center,radius,color,lifetime,RadiusLabel("Cone",radius)); return; }
        Vector2 dir=Direction(direction);
        int arcSegments=Mathf.Max(2,Mathf.CeilToInt(Segments*angle/360f));
        string label=showLabels ? "Cone R "+Number(radius)+"  "+Number(angle)+"°" : null;
        Outline entry=Get(key,color,lifetime,V(center,dir*radius*0.55f),label);
        if (entry==null) return;
        var line=entry.line;
        line.loop=true;
        line.positionCount=arcSegments+2;
        line.SetPosition(0,V(center,Vector2.zero));
        for (int i=0;i<=arcSegments;i++)
        {
            float a=Mathf.Lerp(-angle*0.5f,angle*0.5f,(float)i/arcSegments)*Mathf.Deg2Rad;
            Vector2 ray=new Vector2(dir.x*Mathf.Cos(a)-dir.y*Mathf.Sin(a),
                dir.x*Mathf.Sin(a)+dir.y*Mathf.Cos(a));
            line.SetPosition(i+1,V(center,ray*radius));
        }
    }

    void Capsule(Key key,Vector3 start,Vector3 end,float radius,Color color,float lifetime,string label)
    {
        if (!ValidPoint(start) || !ValidPoint(end) || !Finite(radius) || radius<=0f) return;
        Vector2 delta=(Vector2)(end-start);
        if (delta.sqrMagnitude<0.000001f)
        { Circle(key,start,radius,color,lifetime,label); return; }
        Vector2 dir=delta.normalized, side=new Vector2(-dir.y,dir.x);
        int half=Mathf.Max(6,Segments/2);
        Outline entry=Get(key,color,lifetime,(start+end)*0.5f,label);
        if (entry==null) return;
        var line=entry.line;
        line.loop=true;
        line.positionCount=(half+1)*2;
        // Start semicircle goes from +side around the rear to -side.
        // End semicircle goes from -side around the front to +side.
        for(int i=0;i<=half;i++)
        {
            float a=Mathf.PI*i/half;
            line.SetPosition(i,V(start,(side*Mathf.Cos(a)-dir*Mathf.Sin(a))*radius));
            line.SetPosition(half+1+i,V(end,(-side*Mathf.Cos(a)+dir*Mathf.Sin(a))*radius));
        }
    }

    /// <summary>Direct Area delivery; pass the actual animated radius from Advance.</summary>
    public static void DrawArea(Component owner,AreaSkillDeliveryData area,Vector3 center,
        Vector2 forward,float radius,bool allies,bool instant)
    {
        if(!IsDrawing || !Instance.showAreaOutlines || owner==null || area==null)return;
        var d=Instance;
        var key=new Key(owner.GetHashCode(), 0);
        float hold=d.Hold(instant);
        Color color=d.Team(allies);
        switch(area.shape)
        {
            case SkillAreaShape.Line:
                d.Rectangle(key,center,forward,area.length,area.width,false,color,hold,d.BoxLabel(area.length,area.width));
                break;
            case SkillAreaShape.Box:
                d.Rectangle(key,center,forward,area.length,area.width,true,color,hold,d.BoxLabel(area.length,area.width));
                break;
            case SkillAreaShape.Cone:
                d.Cone(key,center,forward,radius,area.coneAngle,color,hold);
                break;
            case SkillAreaShape.Ring:
                if (radius < area.innerRadius)
                { d.Release(key); d.Release(new Key(owner.GetHashCode(), 1)); break; }
                d.Circle(key,center,radius,color,hold,d.showLabels ? "Ring R "+Number(radius)+" / "+Number(area.innerRadius) : null);
                d.Circle(new Key(owner.GetHashCode(), 1),center,area.innerRadius,
                    color,hold,null);
                break;
            default:
                d.Circle(key,center,radius,color,hold,d.RadiusLabel("Area",radius));
                break;
        }
    }

    /// <summary>Stationary projectile-spawned zone or summon pulse.</summary>
    public static void DrawZone(Component owner,Vector3 center,float radius,bool allies)
    {
        if(!IsDrawing || !Instance.showAreaOutlines || owner==null)return;
        var d=Instance;
        d.Circle(new Key(owner.GetHashCode(), 2),center,radius,d.Team(allies),d.liveRefreshSeconds,d.RadiusLabel("Zone",radius));
    }

    /// <summary>One short-lived outline for an instantaneous splash at a projectile impact.</summary>
    public static void DrawImpactCircle(Vector3 center,float radius,bool allies)
    {
        if(!IsDrawing || !Instance.showAreaOutlines)return;
        var d=Instance;
        d.Circle(d.SnapshotKey(),center,radius,d.Team(allies),d.snapshotSeconds,d.RadiusLabel("Impact",radius));
    }

    /// <summary>Current circular collision sweep of a projectile (not guaranteed damage).</summary>
    public static void DrawProjectileSweep(Component owner,Vector3 from,Vector2 direction,float step,float radius)
    {
        if(!IsDrawing || !Instance.showProjectileSweeps || owner==null || !Finite(step) || step<0f)return;
        var d=Instance;
        Vector2 delta=Direction(direction)*step;
        Vector3 end=from+new Vector3(delta.x,delta.y,0);
        d.Capsule(new Key(owner.GetHashCode(),3),from,end,radius,
            d.projectileColor,d.liveRefreshSeconds,d.RadiusLabel("Sweep",radius));
    }

    /// <summary>Optional beam or dash outline using the actual trace endpoints.</summary>
    public static void DrawSweep(Component owner,Vector3 from,Vector3 to,float radius,bool allies)
    {
        if(!IsDrawing || !Instance.showAreaOutlines || owner==null)return;
        var d=Instance;
        d.Capsule(new Key(owner.GetHashCode(), 4),from,to,radius,d.Team(allies),d.liveRefreshSeconds,d.RadiusLabel("Sweep",radius));
    }

    /// <summary>Acquisition envelope of a committed cast, not the damage radius.</summary>
    public static void DrawCastRange(MonsterSkillData skill,Component caster)
    {
        if(!IsDrawing || !Instance.showTargetingRange || skill==null || caster==null ||
            skill.targetingProfile==null)return;
        var d=Instance;
        float range=skill.targetingProfile.castRange;
        if(skill.deliveryProfile is ProjectileSkillDeliveryData p)
            range=Mathf.Min(range,p.travelDistance);
        else if(skill.deliveryProfile is AreaSkillDeliveryData a && a.origin==SkillAreaOrigin.Caster)
            range=(a.shape==SkillAreaShape.Box || a.shape==SkillAreaShape.Line)
                ? new Vector2(a.length,a.width*0.5f).magnitude : a.radius;
        else if(skill.deliveryProfile is MovementSkillDeliveryData m)
            range=Mathf.Min(range,m.distance+(m.pattern==SkillMovementPattern.DashThrough ? 0f : m.stopDistance)+m.hitRadius);
        else if(skill.deliveryProfile is BeamSkillDeliveryData b)
            range=Mathf.Min(range,b.range);
        else if(skill.deliveryProfile is SummonSkillDeliveryData s)
            range=Mathf.Min(range,s.spawnRadius+s.pulseRange);

        d.Circle(new Key(caster.GetHashCode(), 5),caster.transform.position,range,d.targetingColor,
            d.snapshotSeconds,d.RadiusLabel("Target",range));
    }

    void OnGUI()
    {
        if (!IsDrawing || !showLabels || Event.current.type!=EventType.Repaint) return;
        var cameraToUse=labelCamera!=null ? labelCamera : Camera.main;
        if (cameraToUse==null) return;

        if (labelStyle==null) labelStyle=new GUIStyle(GUI.skin.label)
        { alignment=TextAnchor.MiddleCenter, fontStyle=FontStyle.Bold };
        labelStyle.fontSize=labelFontSize;

        foreach (var pair in active)
        {
            Outline entry=pair.Value;
            if (entry.line==null || string.IsNullOrEmpty(entry.label)) continue;
            Vector3 screen=cameraToUse.WorldToScreenPoint(entry.labelPosition);
            if(screen.z<=0f || screen.x<0 || screen.x>Screen.width ||
                screen.y<0 || screen.y>Screen.height)continue;
            Rect rect=new Rect(screen.x-100,Screen.height-screen.y-20,200,20);
            labelStyle.normal.textColor=new Color(0,0,0,0.95f);
            GUI.Label(new Rect(rect.x+1,rect.y+1,rect.width,rect.height),entry.label,labelStyle);
            labelStyle.normal.textColor=entry.color;
            GUI.Label(rect,entry.label,labelStyle);
        }
    }
}
