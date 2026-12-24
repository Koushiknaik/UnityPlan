using UnityEngine;
#if UNITY_EDITOR
using System.Collections.Generic;
#endif

namespace Era.TidevaleEdit {
[DisallowMultipleComponent]
public sealed class TerrainHistory : MonoBehaviour {
#if UNITY_EDITOR
    [System.Serializable] public struct Cell {
        public Vector3Int point;
        public TidevaleTerrain tile;
    }
    [HideInInspector] public List<Cell> generated=new List<Cell>();
    [HideInInspector] public List<Vector3Int> edits=new List<Vector3Int>();
    [HideInInspector] public List<RectInt> locked=new List<RectInt>();
    [HideInInspector] public int seed;
#endif
}
}
