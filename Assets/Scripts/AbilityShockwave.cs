using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

public class AbilityShockwave : MonoBehaviour
{
    private float lastTime = 0f;
    public float secondsBetween = 6f; //TO BE MADE INTO A STAT
    public float damage = 1f;
    public float radius = 1f;


    private void Update()
    {
        if(SceneContext.Player.Stats.GetStat(PlayerStats.StatKey.AbilityShockwaveEnabled).Value < 1f)
            return;
        if (Time.time < lastTime + secondsBetween)
            return;
        lastTime = Time.time;
        Vector2Int playerPos = Vector2Int.FloorToInt(SceneContext.Player.transform.position);
        AbilityHelpers.Explode(playerPos, radius, damage);

    }
}
