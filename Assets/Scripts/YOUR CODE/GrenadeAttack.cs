using UnityEngine;

// Handles throwing grenades over walls onto clustered enemies without hurting allies.
public class GrenadeAttack : MonoBehaviour
{
    private float Range => Attack.AllyGrenadeData.range; // Maximum throwing range of the ally grenade.

    private Movement movement;

    // Gets the Movement component to check if debug lines are enabled.
    private void Awake()
    {
        movement = GetComponent<Movement>();
    }

    // Throws a grenade over a wall if it will kill at least two enemies safely.
    public bool TryAttack(SteeringAgent agent, SteeringAgent targetEnemy, bool hasClearSight)
    {
        if (agent == null || targetEnemy == null || hasClearSight ||
            Time.time < RocketAttack.NextSquadExplosiveTime || GameData.Instance.AllyGrenadesAvailable <= 0)
        {
            return false;
        }

        if (!WillGrenadeKillTwoSafely() || !agent.CanAttack(Attack.AttackType.Grenade))
        {
            return false;
        }

        if (agent.AttackWith(Attack.AttackType.Grenade))
        {
            RocketAttack.NextSquadExplosiveTime = Time.time + (Range / Attack.AllyGrenadeData.speed) + 8.0f;
            return true;
        }

        return false;
    }

    // Verifies that the grenade's landing spot kills two or more enemies and hits zero allies.
    private bool WillGrenadeKillTwoSafely()
    {
        Vector3 detonationPos = transform.position + transform.up * Range;
        float safeSplashRadius = Attack.ExplosionData.radius + SteeringAgent.CollisionRadius + 0.5f;

        // Cancels the throw if any living teammate is too close to the explosion.
        foreach (var ally in GameData.Instance.allies)
        {
            if (ally.Health > 0f && Vector3.Distance(detonationPos, ally.transform.position) <= safeSplashRadius)
            {
                return false;
            }
        }

        // Counts how many living enemies will be killed inside the blast radius.
        int guaranteedKills = 0;
        foreach (var enemy in GameData.Instance.enemies)
        {
            if (enemy.Health > 0f && enemy.Health <= Attack.ExplosionData.damage)
            {
                float distToBlast = Vector3.Distance(detonationPos, enemy.transform.position) - (SteeringAgent.CollisionRadius * 0.5f);
                if (distToBlast <= Attack.ExplosionData.radius)
                {
                    guaranteedKills++;
                }
            }
        }

        return guaranteedKills >= 2;
    }

    // Draws the green grenade range circle while grenades remain in stock.
    private void Update()
    {
        if (movement == null || !movement.ShowDebugLines || GameData.Instance.AllyGrenadesAvailable <= 0)
        {
            return;
        }

        meleeAttack.DrawCircle(transform.position, Range, Color.green);
    }
}
