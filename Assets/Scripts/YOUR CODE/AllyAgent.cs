using UnityEngine;

// Controls the soldier's components, combat priority, and facing direction.
public class AllyAgent : SteeringAgent
{
    private meleeAttack meleeAttack;
    private RocketAttack rocketAttack;
    private GrenadeAttack grenadeAttack;
    private GunAttack gunAttack;

    // Attaches all pathfinding, movement, and weapon scripts when the soldier spawns.
    protected override void InitialiseFromAwake()
    {
        gameObject.AddComponent<PathFinding>();
        gameObject.AddComponent<Movement>();

        meleeAttack = gameObject.AddComponent<meleeAttack>();
        rocketAttack = gameObject.AddComponent<RocketAttack>();
        grenadeAttack = gameObject.AddComponent<GrenadeAttack>();
        gunAttack = gameObject.AddComponent<GunAttack>();
    }

    // Chooses and triggers the best available weapon each update.
    protected override void CooperativeArbitration(float deltaTime)
    {
        base.CooperativeArbitration(deltaTime);

        SteeringAgent nearestEnemy = GetNearestAgent(transform.position, GameData.Instance.enemies);
        if (nearestEnemy == null)
        {
            return;
        }

        bool hasClearSight = GunAttack.HasLineOfSight(transform.position, nearestEnemy.transform.position);

        // Checks weapons in priority order: Melee, Rocket, Grenade, then Gun.
        if (meleeAttack != null && meleeAttack.TryAttack(this, nearestEnemy))
        {
            return;
        }

        if (rocketAttack != null && rocketAttack.TryAttack(this, nearestEnemy))
        {
            return;
        }

        if (grenadeAttack != null && grenadeAttack.TryAttack(this, nearestEnemy, hasClearSight))
        {
            return;
        }

        if (gunAttack != null)
        {
            gunAttack.TryAttack(this, nearestEnemy, hasClearSight);
        }
    }

    // Rotates the soldier to face the nearest enemy at all times.
    protected override void UpdateDirection()
    {
        SteeringAgent nearestEnemy = GetNearestAgent(transform.position, GameData.Instance.enemies);
        if (nearestEnemy != null)
        {
            Vector3 directionToEnemy = nearestEnemy.transform.position - transform.position;
            directionToEnemy.z = 0.0f;

            if (directionToEnemy.sqrMagnitude > 0.0001f)
            {
                transform.up = directionToEnemy.normalized;
            }
        }
        else
        {
            base.UpdateDirection();
        }
    }
}
