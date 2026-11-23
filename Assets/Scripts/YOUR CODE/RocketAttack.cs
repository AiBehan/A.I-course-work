using UnityEngine;

// Handles firing rockets when two or more enemies can be killed without hitting walls or allies.
public class RocketAttack : MonoBehaviour
{
    public static float NextSquadExplosiveTime = 0f; // Shared timer ensuring only one explosive fires at a time.
    private float Range => Attack.AllyRocketData.range; // Maximum firing range of the ally rocket.

    private Movement movement;

    // Gets the Movement component and resets the shared explosive timer.
    private void Awake()
    {
        movement = GetComponent<Movement>();
        NextSquadExplosiveTime = 0f;
    }

    // Launches a rocket when cooldown, ammo, multi-kill, and safety checks all pass.
    public bool TryAttack(SteeringAgent agent, SteeringAgent targetEnemy)
    {
        if (agent == null || targetEnemy == null || Time.time < NextSquadExplosiveTime || GameData.Instance.AllyRocketsAvailable <= 0)
        {
            return false;
        }

        if (!WillRocketKillTwoSafely(agent, targetEnemy) || !agent.CanAttack(Attack.AttackType.AllyRocket))
        {
            return false;
        }

        if (agent.AttackWith(Attack.AttackType.AllyRocket))
        {
            float dist = Vector3.Distance(transform.position, targetEnemy.transform.position);
            NextSquadExplosiveTime = Time.time + (dist / Attack.AllyRocketData.speed) + 8.0f;
            return true;
        }

        return false;
    }

    // Checks clear flight corridor, two or more guaranteed kills, and zero ally splash damage.
    private bool WillRocketKillTwoSafely(SteeringAgent agent, SteeringAgent targetEnemy)
    {
        Vector3 forward = transform.up;
        Vector3 targetPos = targetEnemy.transform.position;
        float distToTarget = Vector3.Distance(transform.position, targetPos);

        if (distToTarget > Range || !HasClearCorridor(transform.position, targetPos, Attack.AllyRocketData.radius))
        {
            return false;
        }

        Vector3 impactPos = targetPos - forward * SteeringAgent.CollisionRadius;
        int guaranteedKills = 0;

        // Counts how many living enemies will die inside the blast radius.
        foreach (var enemy in GameData.Instance.enemies)
        {
            if (enemy.Health > 0f && enemy.Health <= Attack.ExplosionData.damage)
            {
                float distToExplosion = Vector3.Distance(impactPos, enemy.transform.position) - (SteeringAgent.CollisionRadius * 0.5f);
                if (distToExplosion <= Attack.ExplosionData.radius)
                {
                    guaranteedKills++;
                }
            }
        }

        if (guaranteedKills < 2)
        {
            return false;
        }

        float safeSplashRadius = Attack.ExplosionData.radius + SteeringAgent.CollisionRadius + 0.5f;

        // Cancels the shot if any living ally is near the blast or blocking the rocket's flight path.
        foreach (var ally in GameData.Instance.allies)
        {
            if (ally != agent && ally.Health > 0f)
            {
                if (Vector3.Distance(impactPos, ally.transform.position) <= safeSplashRadius)
                {
                    return false;
                }

                Vector3 toAlly = ally.transform.position - transform.position;
                float forwardDist = Vector3.Dot(toAlly, forward);
                if (forwardDist > 0f && forwardDist < distToTarget)
                {
                    float perpDist = Vector3.Cross(forward, toAlly).magnitude;
                    if (perpDist < (Attack.AllyRocketData.radius + SteeringAgent.CollisionRadius + 0.3f))
                    {
                        return false;
                    }
                }
            }
        }

        return true;
    }

    // Checks three parallel rays so the rocket's width does not clip wall corners.
    private bool HasClearCorridor(Vector3 startPos, Vector3 endPos, float corridorRadius)
    {
        Vector3 dir = (endPos - startPos).normalized;
        Vector3 side = new Vector3(-dir.y, dir.x, 0f) * corridorRadius;

        return GunAttack.HasLineOfSight(startPos, endPos) &&
               GunAttack.HasLineOfSight(startPos + side, endPos + side) &&
               GunAttack.HasLineOfSight(startPos - side, endPos - side);
    }

    // Draws the magenta rocket range circle while rockets remain in stock.
    private void Update()
    {
        if (movement == null || !movement.ShowDebugLines || GameData.Instance.AllyRocketsAvailable <= 0)
        {
            return;
        }

        meleeAttack.DrawCircle(transform.position, Range, Color.magenta);
    }
}
