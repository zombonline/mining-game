using UnityEngine;

public class PlayerAim : MonoBehaviour
{
    [SerializeField] private float angleOffset = 0f;
    [SerializeField] Transform aimTransform;

    void Update()
    {
        if (SceneContext.Player == null || SceneContext.Player.Movement == null) return;

        Vector2 moveDir = SceneContext.Player.Movement.GetMovementDir();

        if (moveDir.sqrMagnitude > 0.01f)
        {
            float angle = Mathf.Atan2(moveDir.y, moveDir.x) * Mathf.Rad2Deg + angleOffset;
            aimTransform.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
