using UnityEngine;
namespace Era.TidevaleEdit {
public sealed class WorldHome : MonoBehaviour {
    public Transform exterior,room,furniture;
    public int width,depth;
    public int doors;

    void Awake(){
        // Older scenes may have a centred sprite and no explicit sort point.
        if(!exterior)return;
        var art=exterior.Find("Art");
        if(!art||!art.GetComponent<SpriteRenderer>())return;
        if(!art.TryGetComponent<YSort>(out var sorting))
            sorting=art.gameObject.AddComponent<YSort>();
        sorting.UseBuildingBase(exterior);
    }
}
}
