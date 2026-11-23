using UnityEngine;

// Handles close-range melee strikes and draws debug range circles.
public class meleeAttack : MonoBehaviour
{
    private const float Range = 1.0f; // Maximum distance for a point-blank melee attack.

    private Movement movement;

    // Gets the Movement component to check if debug lines are enabled.
    private void Awake()
    {
        movement = GetComponent<Movement>();
    }

    // Attacks immediately if the enemy is within point-blank melee range.
    public bool TryAttack(SteeringAgent agent, SteeringAgent targetEnemy)
    {
        if (agent == null || targetEnemy == null)
        {
            return false;
        }

        float distance = Vector3.Distance(transform.position, targetEnemy.transform.position);
        if (distance <= Range && agent.CanAttack(Attack.AttackType.Melee))
        {
            return agent.AttackWith(Attack.AttackType.Melee);
        }

        return false;
    }

    // Draws the red melee range circle when debug mode is turned on.
    private void Update()
    {
        if (movement == null || !movement.ShowDebugLines)
        {
            return;
        }

        DrawCircle(transform.position, Range, Color.red);
    }

    // Draws a 36-segment debug circle for any weapon range.
    public static void DrawCircle(Vector3 center, float radius, Color color)
    {
        int segments = 36;
        for (int i = 0; i < segments; i++)
        {
            float angleA = (i / (float)segments) * Mathf.PI * 2f;
            float angleB = ((i + 1) / (float)segments) * Mathf.PI * 2f;
            Vector3 pA = center + new Vector3(Mathf.Cos(angleA), Mathf.Sin(angleA), 0f) * radius;
            Vector3 pB = center + new Vector3(Mathf.Cos(angleB), Mathf.Sin(angleB), 0f) * radius;
            Debug.DrawLine(pA, pB, color);
        }
    }
}
