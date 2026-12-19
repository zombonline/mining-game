using System.Collections;
using TMPro;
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
    public float explodeTime;
    [SerializeField] Sprite bombSprite;

    [SerializeField] private bool forceEnabled = false;





    private void Update()
    {
        if (Application.isEditor && forceEnabled)
        {
            TickAbility();
            return;
        }
        if(SceneContext.Player.Stats.GetStat(PlayerStats.StatKey.AbilityDemolitionEnabled).Value < 1f)
            return;
        TickAbility();
    }

    private void TickAbility()
    {
        if (Time.time < lastTime + timeBetween)
            return;
        lastTime = Time.time;
        for (int i = 0; i < amountToThrow; i++)
        {
            float randomAngle = Random.Range(-radius / 2, radius / 2);
            Vector2 randomDirection = Quaternion.Euler(0, 0, randomAngle) * Vector2.up;
            float randomDistance = Random.Range(minDistance, maxDistance);
            Vector2 targetPosition = (Vector2)SceneContext.Player.transform.position + randomDirection.normalized * randomDistance;
            Debug.Log("Demolition: Exploding at " + targetPosition + " with radius " + blastRadius + " and damage " + damage);
            var spriteObject = new GameObject();
            spriteObject.transform.position = targetPosition;
            var sr = spriteObject.AddComponent<SpriteRenderer>();
            sr.sprite = bombSprite;
            StartCoroutine(ExplodeRoutine(spriteObject, targetPosition));

        }
    }

    private IEnumerator ExplodeRoutine(GameObject spriteObject, Vector2 targetPosition)
    {
        float timer = 0f;
        float phase = 0;
        while(timer < explodeTime)
        {
            timer += Time.deltaTime;
            float t = timer / explodeTime;
            t = t * t;
            var freq = Mathf.Lerp(.5f, 6f, t);
            phase += 2 * Mathf.PI * freq * Time.deltaTime;
            float s = Mathf.Sin(phase);
            spriteObject.GetComponent<SpriteRenderer>().enabled = s > 0;
            yield return null;
        }
        GameObject.Destroy(spriteObject);
        AbilityHelpers.Explode(Vector2Int.FloorToInt(targetPosition), blastRadius, damage);

    }
}
