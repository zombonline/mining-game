using UnityEngine;

public class AbilityUnstableBlock : MonoBehaviour
{

    private void OnEnable()
    {
        SceneContext.BlockWorld.blockDestroyed += HandleBlockDestroyed;
    }

    private void OnDisable()
    {
        SceneContext.BlockWorld.blockDestroyed -= HandleBlockDestroyed;
    }

    private void HandleBlockDestroyed(BlockData blockData,Vector2Int blockPos)
    {
        if(SceneContext.Player.Stats.GetStat(PlayerStats.StatKey.AbilityUnstableBlockEnabled).Value < 1f)
            return;
        if (!blockData.unstable)
            return;
        foreach (Vector2Int dir in AbilityHelpers.cardinalDirections)
        {
            for (int distance = 1; distance <= 3; distance++)
            {
                Vector2Int targetPos = blockPos + (dir * distance);
                SceneContext.BlockWorld.Hit(targetPos, 8);
            }
        }
    }
}
