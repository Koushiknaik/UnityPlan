using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Tilemaps;
using System.Collections.Generic;
using System.Linq;
using System.IO;

namespace Era.TidevaleEdit {
public static class TidevaleEditBuilder {
 const string Root="Assets/Game/World/TidevaleEdit/";
 [System.Serializable] class Prop { public string n; public int x,y; public float w,b,h; }
 [System.Serializable] class World { public int W,H; public string[] names; public int[] ids,wet,paths; public Prop[] props,anchors; }
 static GameObject Node(string n,Transform parent,Vector3 at){
  var g=new GameObject(n); g.transform.SetParent(parent,false); g.transform.localPosition=at; return g;
 }
 static void Layers(){
  var settings=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
  var a=settings.FindProperty("m_SortingLayers");
  if(a==null)throw new System.Exception("Add Ground and Actor sorting layers in Project Settings first.");
  int Find(string name){
   for(int i=0;i<a.arraySize;i++)if(a.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue==name)return i;
   return -1;
  }
  foreach(string name in new[]{"Ground","Actor"}){
   if(Find(name)>=0)continue;
   int k=a.arraySize;a.arraySize++;
   var e=a.GetArrayElementAtIndex(k);
   e.FindPropertyRelative("name").stringValue=name;
   int id;
   do{id=UnityEngine.Random.Range(1,int.MaxValue);}
   while(Enumerable.Range(0,k).Any(i=>a.GetArrayElementAtIndex(i).FindPropertyRelative("uniqueID").intValue==id));
   e.FindPropertyRelative("uniqueID").intValue=id;
   var locked=e.FindPropertyRelative("locked"); if(locked!=null)locked.boolValue=false;
  }
  int actor=Find("Actor"),ground=Find("Ground");
  if(actor<ground)a.MoveArrayElement(actor,ground);
  else if(actor!=ground+1)a.MoveArrayElement(actor,ground+1);
  settings.ApplyModifiedProperties();AssetDatabase.SaveAssets();
  if(!SortingLayer.layers.Any(l=>l.name=="Actor")||!SortingLayer.layers.Any(l=>l.name=="Ground"))
   throw new System.Exception("Sorting layers added. Reopen Unity and run Build Island again.");
 }
 internal static Sprite Load(string path,int ppu=32){
  var imp=(TextureImporter)AssetImporter.GetAtPath(path);
  if(imp==null)throw new System.Exception("Missing "+path);
  if(imp.textureType!=TextureImporterType.Sprite||imp.spriteImportMode!=SpriteImportMode.Single||imp.spritePixelsPerUnit!=ppu||imp.mipmapEnabled||imp.filterMode!=FilterMode.Point||imp.textureCompression!=TextureImporterCompression.Uncompressed){
   imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Single;
   imp.spritePixelsPerUnit=ppu;imp.mipmapEnabled=false;imp.alphaIsTransparency=true;
   imp.wrapMode=TextureWrapMode.Clamp;imp.filterMode=FilterMode.Point;imp.textureCompression=TextureImporterCompression.Uncompressed;
   var settings=new TextureImporterSettings();imp.ReadTextureSettings(settings);
   settings.spriteMeshType=SpriteMeshType.FullRect;settings.spriteAlignment=(int)SpriteAlignment.Center;imp.SetTextureSettings(settings);
   imp.SaveAndReimport();
  }
  return AssetDatabase.LoadAssetAtPath<Sprite>(path);
 }
 internal static Tilemap NewMap(Transform grid){
  var obj=Node("Terrain",grid,Vector3.zero);
  int obstacle=LayerMask.NameToLayer("Obstacle");obj.layer=obstacle<0?0:obstacle;
  var map=obj.AddComponent<Tilemap>();
  obj.AddComponent<TilemapRenderer>().sortingLayerName="Ground";
  obj.AddComponent<TilemapCollider2D>();
  return map;
 }
 [MenuItem("Tools/TidevaleEdit/Build Island")]
 public static void Build(){
  if(EditorApplication.isPlayingOrWillChangePlaymode)return;
  if(!EditorUtility.DisplayDialog("Build TidevaleEdit","Create a new scene and put Actor immediately after Ground in the project sorting layers? This affects sorting across scenes. Existing scenes and layer IDs are preserved.","Build","Cancel"))return;
  if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
  var data=JsonUtility.FromJson<World>(File.ReadAllText(Root+"World.json"));
  Layers();
  var tiles=TidevaleTiles.Prepare();
  var sprites=new Dictionary<string,Sprite>();
  foreach(string n in data.props.Select(p=>p.n).Distinct().Concat(new[]{"tester"}))
   sprites[n]=Load(Root+"Art/"+n+".png");
  var frames=Enumerable.Range(0,12).Select(i=>Load(Root+"Art/wind"+i+".png")).ToArray();
  var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
  Transform root=Node("TidevaleEdit",null,Vector3.zero).transform;
  Transform grid=Node("Grid",root,Vector3.zero).transform;grid.gameObject.AddComponent<Grid>().cellSize=new Vector3(1,1,0);
  Vector3 Pos(int x,int y)=>new Vector3(x-data.W/2+.5f,data.H/2-y-.5f,0);
  var map=NewMap(grid);
  var bounds=new BoundsInt(-data.W/2,-data.H/2,0,data.W,data.H,1);
  TileBase[] buf=new TileBase[data.ids.Length];
  var lookup=data.names.Select(n=>tiles[System.Array.IndexOf(TidevaleTiles.Keys,n.Split('_')[0])]).ToArray();
  for(int i=0;i<buf.Length;i++)
   buf[(data.H-1-i/data.W)*data.W+i%data.W]=lookup[data.ids[i]];
  map.SetTilesBlock(bounds,buf);
  map.RefreshAllTiles();
  var crowns=new List<Transform>();
  int obstacle=LayerMask.NameToLayer("Obstacle");if(obstacle<0)obstacle=0;
  void Box(GameObject g,Vector2 center,float w,float h){var col=g.AddComponent<BoxCollider2D>();col.size=new Vector2(w,h);col.offset=center;g.layer=obstacle;}
  var groups=new Dictionary<string,Transform>();
  foreach(var p in data.props){
   if(p.n=="post")continue;
   if(!groups.ContainsKey(p.n))groups[p.n]=Node(p.n,root,Vector3.zero).transform;
   var at=Pos(p.x,p.y);at.y-=.5f;
   bool flat=p.n=="shadow"||p.n=="platform";
   var g=Node(p.n,groups[p.n],at);
   var art=Node("Art",g.transform,Vector3.zero);
   if(p.n=="pine"||p.n=="oak"||p.n=="pink"||p.n=="maple")crowns.Add(art.transform);
   var sr=art.AddComponent<SpriteRenderer>();sr.sprite=sprites[p.n];
   float scale=p.w/sr.sprite.bounds.size.x;art.transform.localScale=Vector3.one*scale;
   art.transform.localPosition=Vector3.up*(sr.sprite.bounds.size.y*scale*(p.n=="shadow"?.08f:.5f));
   sr.sortingLayerName=flat?"Ground":"Actor";sr.sortingOrder=flat?(p.n=="shadow"?4:3):-Mathf.RoundToInt(at.y*100f);
   sr.spriteSortPoint=SpriteSortPoint.Pivot;
   if(p.b>0)Box(g,new Vector2(0,p.h*.5f),p.b,p.h);
   if(p.n=="arch")foreach(int dx in new[]{-2,2})Box(g,new Vector2(dx,.45f),.82f,.9f);
  }
  var markers=Node("Gameplay anchors",root,Vector3.zero);
  foreach(var p in data.anchors)Node(p.n,markers.transform,Pos(p.x,p.y));
  var startPoint=markers.transform.Find("Player Start").position;
  var cam=Node("Main Camera",null,startPoint+Vector3.back*10);cam.tag="MainCamera";
  var camera=cam.AddComponent<Camera>();camera.orthographic=true;camera.orthographicSize=7;
  camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color32(35,123,170,255);
  var wind=root.gameObject.AddComponent<TidevaleEditWind>();
  wind.view=camera;wind.frames=frames;wind.crowns=crowns.ToArray();
  var test=Node("Walk test - remove when integrating player",null,startPoint);
  var body=test.AddComponent<Rigidbody2D>();body.gravityScale=0;body.freezeRotation=true;
  test.AddComponent<CircleCollider2D>().radius=.28f;
  var dot=Node("Walker",test.transform,Vector3.up*.35f).AddComponent<SpriteRenderer>();
  dot.sprite=sprites["tester"];dot.sortingLayerName="Actor";
  var sortType=TypeCache.GetTypesDerivedFrom<MonoBehaviour>().FirstOrDefault(t=>t.FullName=="YSort" && !t.IsAbstract);
  if(sortType!=null){
   var sorter=new SerializedObject(dot.gameObject.AddComponent(sortType));
   var foot=sorter.FindProperty("sortPoint");var precision=sorter.FindProperty("precision");
   if(foot!=null)foot.objectReferenceValue=test.transform;
   if(precision!=null)precision.intValue=100;
   sorter.ApplyModifiedPropertiesWithoutUndo();
  }
  var walker=test.AddComponent<TidevaleEditWalker>();walker.view=camera;walker.art=dot;
  AssetDatabase.SaveAssets();
  string scenePath=AssetDatabase.GenerateUniqueAssetPath(Root+"TidevaleEdit.unity");
  if(!EditorSceneManager.SaveScene(scene,scenePath))throw new System.Exception("Could not save scene");
  Selection.activeGameObject=map.gameObject;TidevaleBrush.OpenFor(map);Debug.Log("Built "+scenePath);
 }
 [MenuItem("Tools/TidevaleEdit/Refresh scenery sorting")]
 static void Refresh(){
  var root=GameObject.Find("TidevaleEdit");if(!root)root=GameObject.Find("TidevaleCoast");if(!root)return;
  foreach(var r in root.GetComponentsInChildren<SpriteRenderer>(true))if(r.sortingLayerName=="Actor"){
   Undo.RecordObject(r,"Refresh sorting");r.sortingOrder=-Mathf.RoundToInt(r.transform.parent.position.y*100);
  }
 }
}
}
