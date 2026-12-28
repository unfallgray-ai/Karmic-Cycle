using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public static class VillageBuild
{
    public static void Create()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var camera = new GameObject("Village Camera").AddComponent<Camera>();
        camera.orthographic = true;
        camera.clearFlags = CameraClearFlags.SolidColor;
        var walk = new GameObject("Village Walk").AddComponent<VillageWalk>();
        walk.layout = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Village/Village.json");
        walk.Initialize();
        var plan = JsonUtility.FromJson<VillageWalk.Plan>(walk.layout.text);
        const int grid=20;
        Vector2Int Cell(Vector2 p) => Vector2Int.RoundToInt(p/grid);
        var start=Cell(plan.sites[0].Door);
        var queue=new Queue<Vector2Int>();
        var visited=new HashSet<Vector2Int>();
        var seen=new HashSet<Vector2Int>();
        queue.Enqueue(start);
        var offsets=new[]{Vector2Int.left,Vector2Int.right,Vector2Int.up,Vector2Int.down};
        while(queue.Count>0) {
            var p=queue.Dequeue();
            if (!seen.Add(p) || !walk.Walkable((Vector2)p*grid)) continue;
            visited.Add(p);
            foreach(var offset in offsets) queue.Enqueue(p+offset);
        }
        var blocked=plan.sites.Where(s=>!visited.Contains(Cell(s.Door))).Select(s=>s.id).ToArray();
        if (blocked.Length>0) throw new System.Exception("Blocked sites "+string.Join(", ",blocked));
        Debug.Log("Village reached "+plan.sites.Length+" sites, cells "+visited.Count);
        if (!EditorSceneManager.SaveScene(scene,"Assets/Village/VillageWalk.unity"))
            throw new System.Exception("Scene save failed");
    }
}
