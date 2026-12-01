using UnityEngine;
using System.Collections.Generic;

public class AbilityHelpers 
{
    public static readonly Vector2Int[] cardinalDirections =
    {
        Vector2Int.up,
        Vector2Int.down,
        Vector2Int.left,
        Vector2Int.right
    };
    public static void Explode(Vector2Int center, float radius, float damage)
    {
        List<Vector2Int> hitPositions = new List<Vector2Int>();
        int squareRadius = Mathf.FloorToInt(radius / 2);
        int crossRadius = Mathf.CeilToInt(radius / 2);
        foreach (Vector2Int dir in AbilityHelpers.cardinalDirections)
        {
            for (int distance = 1; distance <= crossRadius; distance++)
            {
                Vector2Int targetPos = center + (dir * distance);
                SceneContext.BlockWorld.Hit(targetPos, damage);
                hitPositions.Add(targetPos);
            }
        }
        for(int x = -squareRadius; x <= squareRadius; x++) 
        {
            for(int y = -squareRadius; y <= squareRadius; y++) 
            {
                Vector2Int offset = new Vector2Int(x,y);
                Vector2Int targetPos = center + offset;
                if(hitPositions.Contains(targetPos))
                    continue;
                SceneContext.BlockWorld.Hit(targetPos, damage);
            }
        }
    }
    
}
