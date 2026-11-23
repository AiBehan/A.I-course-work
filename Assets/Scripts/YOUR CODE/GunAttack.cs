using UnityEngine;

// Handles automatic rifle firing and line-of-sight checks through walls.
public class GunAttack : MonoBehaviour
{
    private float Range => Attack.AllyGunData.range; // Maximum firing range of the ally gun.

    private Movement movement;

    // Gets the Movement component to check if debug lines are enabled.
    private void Awake()
    {
        movement = GetComponent<Movement>();
    }

    // Fires the gun when the enemy is in range and no wall blocks the shot.
    public bool TryAttack(SteeringAgent agent, SteeringAgent targetEnemy, bool hasClearSight)
    {
        if (agent == null || targetEnemy == null || !hasClearSight)
        {
            return false;
        }

        float distance = Vector3.Distance(transform.position, targetEnemy.transform.position);
        if (distance <= Range && agent.CanAttack(Attack.AttackType.AllyGun))
        {
            return agent.AttackWith(Attack.AttackType.AllyGun);
        }

        return false;
    }

    // Steps along a straight line between two points to check if any tree wall blocks view.
    public static bool HasLineOfSight(Vector3 startPos, Vector3 endPos)
    {
        Map grid = GameData.Instance != null ? GameData.Instance.Map : null;
        if (grid == null)
        {
            return true;
        }

        float distance = Vector3.Distance(startPos, endPos);
        int steps = Mathf.CeilToInt(distance * 4f);

        for (int i = 1; i < steps; i++)
        {
            float t = (float)i / steps;
            Vector3 samplePoint = Vector3.Lerp(startPos, endPos, t);
            if (!grid.IsNavigatable((int)samplePoint.x, (int)samplePoint.y))
            {
                return false;
            }
        }
        return true;
    }

    // Draws the yellow gun range circle when debug mode is turned on.
    private void Update()
    {
        if (movement == null || !movement.ShowDebugLines)
        {
            return;
        }

        meleeAttack.DrawCircle(transform.position, Range, Color.yellow);
    }
}
