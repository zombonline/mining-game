using UnityEngine;

public class AbilityDemolition : MonoBehaviour
{
    public float damage = 1f;
    public float blastRadius = 1f;
    public float timeBetween = 6f; //TO BE MADE INTO A STAT
    private float lastTime = 0f;
    public float radius = 180;
    public float maxDistance = 8, minDistance = 3;
    public int amountToThrow = 1;





    private void Update()
    {
        if(SceneContext.Player.Stats.GetStat(PlayerStats.StatKey.AbilityDemolitionEnabled).Value < 1f)
            return;
        if (Time.time < lastTime + timeBetween)
            return;
        lastTime = Time.time;
        for(int i = 0; i < amountToThrow; i++)
        {
            float randomAngle = Random.Range(-radius / 2, radius / 2);
            Vector2 randomDirection = Quaternion.Euler(0, 0, randomAngle) * Vector2.up;
            float randomDistance = Random.Range(minDistance, maxDistance);
            Vector2 targetPosition = (Vector2)SceneContext.Player.transform.position + randomDirection.normalized * randomDistance;
            Debug.Log("Demolition: Exploding at " + targetPosition + " with radius " + blastRadius + " and damage " + damage);
            AbilityHelpers.Explode(Vector2Int.FloorToInt(targetPosition), blastRadius, damage);
        }
    }
}
