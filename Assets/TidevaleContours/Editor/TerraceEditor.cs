using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

namespace TidevaleContours {
[CustomEditor(typeof(Terrace))]
public sealed class TerraceEditor : Editor {
    enum ToolMode { Shape, Stairs, Remove }
    static readonly string[] Labels = { "Shape", "Stairs", "Remove" };
    static readonly string[] Hints = {
        "Drag a dot or pull the line. Shift snaps. Esc cancels.",
        "Click the line to add stairs. Click gold to remove.",
        "Click a dot to remove it. Keep at least four."
    };

    ToolMode mode;
    Terrace.Knot[] preview;
    int moving = -1, control;
    Vector2 grab;
    bool edited;
    string warning;
    float extension=16f;
    const float MinSpace = .5f;

    void OnEnable(){ Undo.undoRedoPerformed += ResetView; }
    void OnDisable(){ Undo.undoRedoPerformed -= ResetView; Cancel(); }
    void ResetView(){ Cancel(); warning=null; SceneView.RepaintAll(); Repaint(); }
    void Cancel(){
        if(control!=0 && GUIUtility.hotControl==control)GUIUtility.hotControl=0;
        control=0; moving=-1; preview=null; edited=false;
    }
    void Warn(string message){
        warning=message;
        var view=SceneView.lastActiveSceneView;
        if(view)view.ShowNotification(new GUIContent(message));
        Repaint();
    }
    void Toolbar(){
        var next=(ToolMode)GUILayout.Toolbar((int)mode,Labels);
        if(next!=mode){Cancel();mode=next;warning=null;Repaint();SceneView.RepaintAll();}
    }

    public override void OnInspectorGUI(){
        var t=(Terrace)target;
        if(EditorApplication.isPlayingOrWillChangePlaymode){
            EditorGUILayout.HelpBox("Exit Play Mode to edit cliffs.",MessageType.Info);return;
        }
        if(t.rim==null||t.rim.Length<4){DrawDefaultInspector();return;}
        Toolbar();
        EditorGUILayout.LabelField("High ground",t.lowerInside?"Outside the outline":"Inside the outline");
        if(GUILayout.Button("Rebuild raised plateau")){
            Cancel();
            Apply(t,t.rim,t.palette,t.rise,t.stairWidth,t.lowerInside);
        }
        if(GUILayout.Button("Flip high side")){
            Cancel();
            Apply(t,t.rim,t.palette,t.rise,t.stairWidth,true);
        }
        EditorGUILayout.HelpBox("Rebuild raised plateau keeps the inside high and shortens the far wall. Flip high side switches between a plateau and a pit. Green marks high ground. Orange marks low ground.",MessageType.Info);
        bool waterfalls=EditorGUILayout.Toggle("Auto waterfalls",t.autoWaterfalls);
        if(waterfalls!=t.autoWaterfalls){
            Undo.RecordObject(t,"Change cliff waterfalls");
            t.autoWaterfalls=waterfalls;
            if(PrefabUtility.IsPartOfPrefabInstance(t))PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            CascadeBuilder.RefreshScene(t.gameObject.scene);
            SceneView.RepaintAll();
        }
        EditorGUILayout.HelpBox(Hints[(int)mode]+" Changes apply automatically. Undo with Ctrl/Cmd + Z.",MessageType.Info);
        if(!string.IsNullOrEmpty(warning))EditorGUILayout.HelpBox(warning,MessageType.Warning);
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Extend cliff",EditorStyles.boldLabel);
        extension=Mathf.Clamp(EditorGUILayout.DelayedFloatField("Extra units",extension),.5f,256f);
        EditorGUILayout.BeginHorizontal();
        if(GUILayout.Button("Left"))Extend(t,Vector2.left);
        if(GUILayout.Button("Right"))Extend(t,Vector2.right);
        if(GUILayout.Button("Up"))Extend(t,Vector2.up);
        if(GUILayout.Button("Down"))Extend(t,Vector2.down);
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.HelpBox("The opposite edge stays fixed. Stairs move with the outline. Repeat to extend farther.",MessageType.Info);
        EditorGUI.BeginChangeCheck();
        var palette=(Terrace.Palette)EditorGUILayout.EnumPopup("Surface",t.palette);
        float rise=Mathf.Clamp(EditorGUILayout.DelayedFloatField("Rise",t.rise),1.3f,4);
        float rear=Mathf.Clamp(EditorGUILayout.DelayedFloatField("Rear scale (%)",t.rearScale*100f),20f,100f)/100f;
        float width=Mathf.Clamp(EditorGUILayout.DelayedFloatField("Stair width",t.stairWidth),3,6);
        bool changed=EditorGUI.EndChangeCheck();
        if(GUILayout.Button("Rebuild cliff and collisions")||changed){
            Cancel();
            Apply(t,t.rim,palette,rise,width,false,rear);
        }
    }

    void Extend(Terrace t,Vector2 axis){
        Cancel();
        float low=float.PositiveInfinity,high=float.NegativeInfinity;
        foreach(var node in TerraceBake.Trace(t)){
            float v=Vector2.Dot(axis,node.p);
            low=Mathf.Min(low,v);high=Mathf.Max(high,v);
        }
        if(high-low<MinSpace){Warn("This cliff has no width in that direction.");return;}
        var shape=(Terrace.Knot[])t.rim.Clone();
        for(int i=0;i<shape.Length;i++){
            float fraction=(Vector2.Dot(axis,shape[i].point)-low)/(high-low);
            shape[i].point+=axis*(extension*fraction);
        }
        Apply(t,shape,t.palette,t.rise,t.stairWidth);
    }

    // Keep scene data untouched during a drag. Store the new rim, rendered
    // sprite and collider paths as one undo operation only on release.
    void Apply(Terrace t,Terrace.Knot[] shape,Terrace.Palette palette,float rise,float width,bool flip=false,float rear=-1f){
        for(int i=0;i<shape.Length;i++){
            if(Vector2.Distance(shape[i].point,shape[(i+1)%shape.Length].point)<MinSpace){
                Warn("Leave a little more space between points.");return;
            }
        }
        Undo.IncrementCurrentGroup();
        int group=Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Edit cliff");
        Undo.RegisterCompleteObjectUndo(t,"Edit cliff");
        try{
            if(rear>0)t.rearScale=rear;
            if(flip)t.lowerInside=!t.lowerInside;
            t.rim=shape;t.palette=palette;t.rise=rise;t.stairWidth=width;
            TerraceBake.Apply(t);
            if(PrefabUtility.IsPartOfPrefabInstance(t))PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            Undo.CollapseUndoOperations(group);
            warning=null;
        }catch(System.Exception ex){
            Undo.RevertAllDownToGroup(group);
            Warn(ex.GetBaseException().Message);
            Debug.LogException(ex,t);
        }
        Repaint();SceneView.RepaintAll();
    }

    static Vector2 Gui(Transform tr,Vector2 point){
        return HandleUtility.WorldToGUIPoint(tr.TransformPoint(point));
    }
    static bool Local(Transform tr,Vector2 screen,out Vector2 local){
        var ray=HandleUtility.GUIPointToWorldRay(screen);
        var plane=new Plane(tr.forward,tr.position);
        local=Vector2.zero;
        if(!plane.Raycast(ray,out float distance))return false;
        local=tr.InverseTransformPoint(ray.GetPoint(distance));return true;
    }
    static TerraceBake.Node[] Trace(Terrace t,Terrace.Knot[] shape){
        var saved=t.rim;
        try{t.rim=shape;return TerraceBake.Trace(t);}
        finally{t.rim=saved;}
    }
    static void Dot(Transform tr,Vector2 point,Color color,float size){
        var p=tr.TransformPoint(point);
        float radius=HandleUtility.GetHandleSize(p)*size;
        Handles.color=Color.black;
        Handles.DrawSolidDisc(p,tr.forward,radius*1.24f);
        Handles.color=color;
        Handles.DrawSolidDisc(p,tr.forward,radius);
    }

    void OnSceneGUI(){
        var t=(Terrace)target;
        if(!t||t.rim==null||t.rim.Length<4||EditorApplication.isPlayingOrWillChangePlaymode)return;
        var tr=t.transform;
        var e=Event.current;
        int id=GUIUtility.GetControlID("TidevaleCliff".GetHashCode(),FocusType.Passive);
        var view=SceneView.currentDrawingSceneView;
        float panelWidth=view?Mathf.Min(370,view.position.width-24):370;
        var panel=new Rect(12,12,Mathf.Max(210,panelWidth),62);
        Handles.BeginGUI();
        GUILayout.BeginArea(panel,EditorStyles.helpBox);
        Toolbar();
        bool waterfalls=EditorGUILayout.Toggle("Auto waterfalls",t.autoWaterfalls);
        if(waterfalls!=t.autoWaterfalls){
            Undo.RecordObject(t,"Change cliff waterfalls");
            t.autoWaterfalls=waterfalls;
            if(PrefabUtility.IsPartOfPrefabInstance(t))PrefabUtility.RecordPrefabInstancePropertyModifications(t);
            CascadeBuilder.RefreshScene(t.gameObject.scene);
            SceneView.RepaintAll();
        }
        GUILayout.Label(Hints[(int)mode],EditorStyles.miniLabel);
        GUILayout.EndArea();
        Handles.EndGUI();

        if(preview!=null){
            if(e.type==EventType.KeyDown&&e.keyCode==KeyCode.Escape){
                Cancel();e.Use();SceneView.RepaintAll();return;
            }
            if(e.rawType==EventType.MouseUp&&e.button==0){
                var result=preview;bool commit=edited;
                Cancel();e.Use();
                if(commit)Apply(t,result,t.palette,t.rise,t.stairWidth);
                SceneView.RepaintAll();return;
            }
            if(e.type==EventType.Ignore||GUIUtility.hotControl!=control){Cancel();return;}
            if(e.type==EventType.MouseDrag&&Local(tr,e.mousePosition,out var cursor)){
                Vector2 p=cursor+grab;
                if(e.shift)p=new Vector2(Mathf.Round(p.x),Mathf.Round(p.y));
                preview[moving].point=p;
                edited=true;e.Use();SceneView.RepaintAll();return;
            }
        }
        if(e.type==EventType.MouseMove&&view)view.Repaint();
        if(e.type!=EventType.Layout&&e.type!=EventType.MouseDown&&e.type!=EventType.Repaint)return;
        var shape=preview??t.rim;
        var line=Trace(t,shape);
        var starts=new int[shape.Length];
        for(int j=1;j<line.Length-1;j++)
            if(line[j].segment!=line[j-1].segment)starts[line[j].segment]=j;
        int point=-1,segment=-1;
        float dotDist=14,edgeDist=12;
        Vector2 hit=Vector2.zero;
        for(int i=0;i<shape.Length;i++){
            float d=Vector2.Distance(e.mousePosition,Gui(tr,shape[i].point));
            if(d<dotDist){dotDist=d;point=i;}
        }
        var prev=Gui(tr,line[0].p);
        for(int j=1;j<line.Length;j++){
            var next=Gui(tr,line[j].p);
            var delta=next-prev;
            float f=Mathf.Clamp01(Vector2.Dot(e.mousePosition-prev,delta)/Mathf.Max(.00001f,delta.sqrMagnitude));
            float d=Vector2.Distance(e.mousePosition,prev+f*delta);
            if(d<edgeDist){
                edgeDist=d;segment=line[j-1].segment;
                hit=Vector2.Lerp(line[j-1].p,line[j].p,f);
            }
            prev=next;
        }
        if(point<0&&segment>=0){
            int other=(segment+1)%shape.Length;
            if(Vector2.Distance(hit,shape[segment].point)<MinSpace)point=segment;
            else if(Vector2.Distance(hit,shape[other].point)<MinSpace)point=other;
        }
        bool hover=!e.alt&&!panel.Contains(e.mousePosition)&&
            (point>=0||(segment>=0&&mode!=ToolMode.Remove));
        if(e.type==EventType.Layout&&hover)HandleUtility.AddControl(id,0);
        if(e.type==EventType.Repaint){
            Color old=Handles.color;
            var mid=new Vector3[line.Length];
            var inside=new Vector3[line.Length];
            var outside=new Vector3[line.Length];
            for(int j=0;j<line.Length;j++){
                var n=line[j];
                mid[j]=tr.TransformPoint(n.p);
                inside[j]=tr.TransformPoint(n.p-n.n*n.half);
                outside[j]=tr.TransformPoint(n.p+n.n*n.half);
            }
            Handles.color=new Color(.45f,1f,.18f,.95f);
            Handles.DrawAAPolyLine(3,inside);
            Handles.color=new Color(1f,.52f,.15f,.95f);
            Handles.DrawAAPolyLine(3,outside);
            Handles.color=new Color(0,0,0,.65f);Handles.DrawAAPolyLine(5,mid);
            Handles.color=Color.cyan;Handles.DrawAAPolyLine(2,mid);
            for(int i=0;i<shape.Length;i++){
                bool active=(hover&&i==point)||moving==i;
                Color color=shape[i].stairs?Color.yellow:Color.cyan;
                if(active)color=mode==ToolMode.Remove?Color.red:Color.white;
                Dot(tr,shape[i].point,color,active ? .115f : .083f);
                if(shape[i].stairs){
                    var n=line[starts[i]];
                    Handles.color=Color.yellow;
                    Handles.DrawAAPolyLine(4,tr.TransformPoint(n.p-n.n*n.half),tr.TransformPoint(n.p+n.n*n.half));
                }
            }
            if(hover&&point<0&&preview==null)Dot(tr,hit,mode==ToolMode.Stairs?Color.yellow:Color.green,.09f);
            Handles.color=old;
        }
        if(e.type!=EventType.MouseDown||e.button!=0||!hover||preview!=null||
           HandleUtility.nearestControl!=id||!Local(tr,e.mousePosition,out var mouse))return;
        e.Use();
        var list=new List<Terrace.Knot>(shape);
        bool inserted=point<0;
        if(inserted){
            point=segment+1;
            list.Insert(point,new Terrace.Knot{point=hit});
        }
        if(mode==ToolMode.Shape){
            preview=list.ToArray();moving=point;grab=preview[point].point-mouse;
            edited=inserted;control=id;GUIUtility.hotControl=id;
        }else{
            if(mode==ToolMode.Remove){
                if(list.Count<=4){Warn("A cliff needs at least four points.");return;}
                list.RemoveAt(point);
            }else{
                var item=list[point];item.stairs=!item.stairs;list[point]=item;
            }
            Apply(t,list.ToArray(),t.palette,t.rise,t.stairWidth);
        }
        SceneView.RepaintAll();
    }
}
}
