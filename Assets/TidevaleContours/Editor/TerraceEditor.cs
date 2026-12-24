using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
namespace TidevaleContours {
[CustomEditor(typeof(Terrace))]
public sealed class TerraceEditor:Editor {
    int mode;
    public override void OnInspectorGUI(){
        var t=(Terrace)target;
        mode=GUILayout.Toolbar(mode,new[]{"Move","Stairs","Insert","Remove"});
        EditorGUILayout.HelpBox("Drag points in Move mode. In Stairs mode click a point to open or close steps. Gold marks stairs. Keep the loop simple and leave room between stairs. Apply after editing.",MessageType.Info);
        DrawDefaultInspector();
        if(GUILayout.Button("Apply shape and collisions"))TerraceBake.Apply(t);
        SceneView.RepaintAll();
    }
    void OnSceneGUI(){
        var t=(Terrace)target;
        if(t.rim==null||t.rim.Length<4)return;
        var tr=t.transform;
        var line=TerraceBake.Trace(t);
        for(int i=1;i<line.Length;i++){
            var a=line[i-1];var b=line[i];
            Handles.color=a.gap<0?Color.yellow:Color.cyan;
            foreach(var sign in new[]{-1,1})
                Handles.DrawLine(tr.TransformPoint(a.p+sign*a.n*a.half),tr.TransformPoint(b.p+sign*b.n*b.half));
        }
        for(int i=0;i<t.rim.Length;i++){
            Vector2 at=mode==2?TerraceBake.Curve(t,i+.5f):t.rim[i].point;
            Vector3 p=tr.TransformPoint(at);
            float r=HandleUtility.GetHandleSize(p)*.085f;
            Handles.color=mode==2?Color.green:t.rim[i].stairs?Color.yellow:Color.cyan;
            if(mode==0){
                EditorGUI.BeginChangeCheck();
                var q=Handles.Slider2D(p,tr.forward,tr.right,tr.up,r,Handles.DotHandleCap,Vector2.zero);
                if(EditorGUI.EndChangeCheck()){
                    Undo.RecordObject(t,"Move contour");t.rim[i].point=tr.InverseTransformPoint(q);EditorUtility.SetDirty(t);
                }
            }else if(Handles.Button(p,Quaternion.identity,r,r*1.35f,Handles.DotHandleCap)){
                Undo.RecordObject(t,"Edit terrace");
                var v=new List<Terrace.Knot>(t.rim);
                if(mode==1)t.rim[i].stairs=!t.rim[i].stairs;
                if(mode==2){v.Insert(i+1,new Terrace.Knot{point=at});t.rim=v.ToArray();}
                if(mode==3&&v.Count>4){v.RemoveAt(i);t.rim=v.ToArray();}
                EditorUtility.SetDirty(t);Repaint();break;
            }
        }
    }
}
}
