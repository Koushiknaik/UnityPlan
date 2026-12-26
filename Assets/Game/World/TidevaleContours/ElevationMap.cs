using UnityEngine;

namespace TidevaleContours {
    // Attach to the Elevations parent. A nested terrace contributes a second level.
    public sealed class ElevationMap : MonoBehaviour {
        Terrace[] terraces;
        void OnTransformChildrenChanged(){terraces=null;}
        public float LevelAt(Vector2 world){
            if(terraces==null)terraces=GetComponentsInChildren<Terrace>(true);
            float value=0;
            foreach(var t in terraces)if(t && t.isActiveAndEnabled)value+=t.Contribution(world);
            return value;
        }
    }
}
