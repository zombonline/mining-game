using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;


public class SwingPreviewHighlighter : MonoBehaviour
{
    [SerializeField] Tilemap highlightTilemap;
    [SerializeField] TileBase highlightTile;

    readonly HashSet<Vector2Int> shown = new HashSet<Vector2Int>();
    readonly List<Vector2Int> toRemove = new List<Vector2Int>();

    void OnEnable() => SceneContext.Player.Mine.SwingPreviewChanged += OnPreviewChanged;
    void OnDisable()
    {
        SceneContext.Player.Mine.SwingPreviewChanged -= OnPreviewChanged;
        highlightTilemap.ClearAllTiles();
        shown.Clear();
    }

    void OnPreviewChanged(IReadOnlyCollection<Vector2Int> cells)
    {
        var next = (HashSet<Vector2Int>)cells;  

        toRemove.Clear();
        foreach (var c in shown)
            if (!next.Contains(c)) toRemove.Add(c);

        foreach (var c in toRemove)
        {
            highlightTilemap.SetTile((Vector3Int)c, null);
            shown.Remove(c);
        }

        foreach (var c in next)
            if (shown.Add(c))
                highlightTilemap.SetTile((Vector3Int)c, highlightTile);
    }
}