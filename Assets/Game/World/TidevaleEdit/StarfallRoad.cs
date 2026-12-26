using UnityEngine;

namespace Era.TidevaleEdit {
// Only the current section and its immediate neighbours are instantiated.
[DefaultExecutionOrder(-250)]
public sealed class StarfallRoad : MonoBehaviour {
    public const int Width=100, Height=96, Count=100;
    public Transform player;
    readonly GameObject[] active=new GameObject[Count];
    int centre=-2, released;
    int requestIndex;
    ResourceRequest request;
    AsyncOperation cleanup;
    public static string Key(int i)=>"StarfallRoad/Reach_"+i.ToString("D2");

    void FixedUpdate(){Stream();}
    void LateUpdate(){Stream();}
    void Mount(int index,GameObject prefab){
        if(!prefab){
            Debug.LogError("Missing Starfall section "+index+". Resume the road builder.",this);
            enabled=false;return;
        }
        active[index]=Instantiate(prefab,transform.position+Vector3.right*(index*Width),Quaternion.identity,transform);
        foreach(var camp in active[index].GetComponentsInChildren<MonsterSpawner>())
            camp.BindRoadPlayer(player);
    }
    void Stream(){
        if(!player)return;
        var p=player.position-transform.position;
        int next=p.x < -8||p.x>Width*Count+8||p.y < -8||p.y>Height+8 ?
            -1:Mathf.Clamp(Mathf.FloorToInt(p.x/Width),0,Count-1);
        if(centre!=next){
            centre=next;
            for(int i=0;i<Count;i++){
                if(!active[i]||(centre>=0&&Mathf.Abs(i-centre)<=1))continue;
                active[i].SetActive(false);
                Destroy(active[i]);active[i]=null;released++;
            }
            if(centre>=0&&!active[centre])Mount(centre,Resources.Load<GameObject>(Key(centre)));
        }
        if(request!=null){
            if(!request.isDone)return;
            if(centre>=0&&Mathf.Abs(requestIndex-centre)<=1&&!active[requestIndex])
                Mount(requestIndex,request.asset as GameObject);
            request=null;
        }
        if(centre>=0){
            for(int j=-1;j<=1;j+=2){
                int i=centre+j;
                if(i<0||i>=Count||active[i])continue;
                requestIndex=i;request=Resources.LoadAsync<GameObject>(Key(i));return;
            }
        }
        if(released>=5&&(cleanup==null||cleanup.isDone)){
            released=0;cleanup=Resources.UnloadUnusedAssets();
        }
    }
}
}
