using UnityEngine;
namespace TidevaleContours {
[SelectionBase,DisallowMultipleComponent,RequireComponent(typeof(SpriteRenderer),typeof(PolygonCollider2D))]
public sealed class Terrace:MonoBehaviour {
    [System.Serializable] public struct Knot {
        public Vector2 point;
        public bool stairs;
    }
    public enum Palette { Granite, Pine, Amber, Sandstone, IceWall, Volcanic, MossRuins }
    public Palette palette;
    [Tooltip("Lower the inside of this loop by one level, leaving its surroundings unchanged.")]
    public bool lowerInside;
    [Tooltip("Generate waterfalls only where a water channel crosses this cliff.")]
    public bool autoWaterfalls=true;
    [Range(.2f,1f)] public float rearScale=.45f;
    [Range(1.3f,4)] public float rise=2.6f;
    [Range(3,6)] public float stairWidth=4.25f;
    public Knot[] rim;
    // Local-space outline and approximate half-width of each crossing.
    [SerializeField,HideInInspector] Vector3[] baked;
    [SerializeField,HideInInspector] Rect area;
#if UNITY_EDITOR
    [HideInInspector] public SpriteRenderer[] rimPieces;
    public void SetShape(Vector3[] data){
        baked=data;
        area=new Rect((Vector2)data[0],Vector2.zero);
        foreach(Vector3 v in data){
            area.xMin=Mathf.Min(area.xMin,v.x-4);
            area.yMin=Mathf.Min(area.yMin,v.y-4);
            area.xMax=Mathf.Max(area.xMax,v.x+4);
            area.yMax=Mathf.Max(area.yMax,v.y+4);
        }
    }
#endif
    public float Contribution(Vector2 world){
        Vector2 p=transform.InverseTransformPoint(world);
        if(baked==null||!area.Contains(p))return 0;
        bool inside=false;
        float best=float.MaxValue,span=0;
        for(int i=1;i<baked.Length;i++){
            Vector2 a=baked[i-1],b=baked[i];
            if((a.y>p.y)!=(b.y>p.y)&&p.x<a.x+(p.y-a.y)*(b.x-a.x)/(b.y-a.y))inside=!inside;
            Vector2 edge=b-a;
            float u=Mathf.Clamp01(Vector2.Dot(p-a,edge)/Mathf.Max(1e-8f,edge.sqrMagnitude));
            float sq=(p-a-u*edge).sqrMagnitude;
            if(sq<best){best=sq;span=Mathf.Lerp(baked[i-1].z,baked[i].z,u);}
        }
        float level=span<=0 ? (inside ? 1f : 0f)
            : Mathf.Clamp01(.5f+(inside?1:-1)*Mathf.Sqrt(best)/(2*span));
        return lowerInside ? -level : level;
    }
}
}
