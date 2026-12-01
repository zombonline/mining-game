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
        var originalUnstableHealth = blockData.blockType.health;
        foreach (Vector2Int dir in AbilityHelpers.cardinalDirections)
        {
            var damageToDeal = originalUnstableHealth * 2.5f;
            int distance = 1;
            while(damageToDeal > 0)
            {
                Vector2Int targetPos = blockPos + (dir * distance);
                var block = SceneContext.BlockWorld.GetBlockAt(targetPos);
                var remainingHealth = block.blockType.health - block.damage;
                var damageVal = Mathf.Min(damageToDeal, remainingHealth);
                SceneContext.BlockWorld.Hit(targetPos, damageVal);
                damageToDeal -= damageVal;
                distance++;
            }
        }
    }
}
