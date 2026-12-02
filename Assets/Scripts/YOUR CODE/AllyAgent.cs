using UnityEngine;

public class AllyAgent : SteeringAgent //controls the soldier components, attack priority, and facing direction
{
    private meleeAttack meleeAttack;//reference to the melee attack script
    private RocketAttack rocketAttack;//reference to the rocket attack script
    private GrenadeAttack grenadeAttack;//reference to the grenade attack script
    private GunAttack gunAttack;//reference to the gun attack script

    protected override void InitialiseFromAwake()//attaches pathfinding, movement, and all four weapon scripts on spawn
    {
        gameObject.AddComponent<PathFinding>();//adds pathfinding to the ally
        gameObject.AddComponent<Movement>();//adds steering movement to the ally

        meleeAttack = gameObject.AddComponent<meleeAttack>();//adds and stores the melee script
        rocketAttack = gameObject.AddComponent<RocketAttack>();//adds and stores the rocket script
        grenadeAttack = gameObject.AddComponent<GrenadeAttack>();//adds and stores the grenade script
        gunAttack = gameObject.AddComponent<GunAttack>();//adds and stores the gun script
    }

    protected override void CooperativeArbitration(float deltaTime)//picks and triggers the highest priority weapon each update
    {
        base.CooperativeArbitration(deltaTime);//runs the parent steering update first

        SteeringAgent nearestEnemy = GetNearestAgent(transform.position, GameData.Instance.enemies);//finds the closest enemy to this soldier
        if (nearestEnemy == null)//stops if no enemies exist
        {
            return;
        }

        bool hasClearSight = GunAttack.HasLineOfSight(transform.position, nearestEnemy.transform.position);//checks if a wall blocks view to the nearest enemy

        if (meleeAttack != null && meleeAttack.TryAttack(this, nearestEnemy))//tries a close range melee attack first
        {
            return;
        }

        if (rocketAttack != null && rocketAttack.TryAttack(this, nearestEnemy))//tries firing a rocket second if melee was out of range
        {
            return;
        }

        if (grenadeAttack != null && grenadeAttack.TryAttack(this, nearestEnemy, hasClearSight))//tries throwing a grenade over a wall third
        {
            return;
        }

        if (gunAttack != null)//falls back to firing the gun if no other weapon fired
        {
            gunAttack.TryAttack(this, nearestEnemy, hasClearSight);
        }
    }

    protected override void UpdateDirection()//rotates the soldier to face the nearest enemy
    {
        SteeringAgent nearestEnemy = GetNearestAgent(transform.position, GameData.Instance.enemies);//finds the closest enemy
        if (nearestEnemy != null)//faces the enemy if one exists
        {
            Vector3 directionToEnemy = nearestEnemy.transform.position - transform.position;//gets vector pointing toward the enemy
            directionToEnemy.z = 0.0f;//keeps rotation flat on the 2D plane

            if (directionToEnemy.sqrMagnitude > 0.0001f)//rotates the soldier to look at the enemy
            {
                transform.up = directionToEnemy.normalized;
            }
        }
        else//uses default movement facing direction when no enemies remain
        {
            base.UpdateDirection();
        }
    }
}
