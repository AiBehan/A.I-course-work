using UnityEngine;

public class RocketAttack : MonoBehaviour //handles firing rockets safely when 2 or more enemies can be killed
{
    public static float NextSquadExplosiveTime = 0f;//shared timer preventing multiple allies from firing explosives at the same time
    private float Range => Attack.AllyRocketData.range;//gets the maximum firing distance of the ally rocket

    private void Awake()//resets the shared explosive timer when the match starts
    {
        NextSquadExplosiveTime = 0f;
    }

    public bool TryAttack(SteeringAgent agent, SteeringAgent targetEnemy)//launches a rocket if cooldown, ammo, multi-kill, and safety checks pass
    {
        if (agent == null || targetEnemy == null || Time.time < NextSquadExplosiveTime || GameData.Instance.AllyRocketsAvailable <= 0)//stops if soldier or enemy is missing, squad explosive timer is active, or no rockets remain
        {
            return false;
        }

        if (!WillRocketKillTwoSafely(agent, targetEnemy) || !agent.CanAttack(Attack.AttackType.AllyRocket))//stops if the shot will not kill 2 enemies safely or rocket is on cooldown
        {
            return false;
        }

        if (agent.AttackWith(Attack.AttackType.AllyRocket))//fires the rocket and sets the shared squad explosive timer
        {
            float dist = Vector3.Distance(transform.position, targetEnemy.transform.position);//measures distance to the target enemy
            NextSquadExplosiveTime = Time.time + (dist / Attack.AllyRocketData.speed) + 8.0f;//locks squad explosives for rocket flight time plus 8 seconds
            return true;
        }

        return false;//returns false if the rocket did not fire
    }

    private bool WillRocketKillTwoSafely(SteeringAgent agent, SteeringAgent targetEnemy)//verifies clear flight path, 2 or more guaranteed kills, and zero friendly fire
    {
        Vector3 forward = transform.up;//gets the direction the soldier is facing
        Vector3 targetPos = targetEnemy.transform.position;//gets the target enemy position
        float distToTarget = Vector3.Distance(transform.position, targetPos);//measures distance to the target enemy

        if (distToTarget > Range || !HasClearCorridor(transform.position, targetPos, Attack.AllyRocketData.radius))//stops if enemy is out of rocket range or a wall blocks the flight path
        {
            return false;
        }

        Vector3 impactPos = targetPos - forward * SteeringAgent.CollisionRadius;//predicts the exact point where the rocket hits the target
        int guaranteedKills = 0;//counts how many enemies will die from the explosion

        foreach (var enemy in GameData.Instance.enemies)//loops through every enemy on the map
        {
            if (enemy.Health > 0f && enemy.Health <= Attack.ExplosionData.damage)//checks if the enemy is alive and has low enough health to die in one blast
            {
                float distToExplosion = Vector3.Distance(impactPos, enemy.transform.position) - (SteeringAgent.CollisionRadius * 0.5f);//measures distance from the blast to the enemy edge
                if (distToExplosion <= Attack.ExplosionData.radius)//adds 1 to guaranteed kills if the enemy is inside the explosion radius
                {
                    guaranteedKills++;
                }
            }
        }

        if (guaranteedKills < 2)//cancels the shot if fewer than 2 enemies will die
        {
            return false;
        }

        float safeSplashRadius = Attack.ExplosionData.radius + SteeringAgent.CollisionRadius + 0.5f;//sets a safe buffer distance around the explosion

        foreach (var ally in GameData.Instance.allies)//loops through every ally on the team
        {
            if (ally != agent && ally.Health > 0f)//checks all other living teammates
            {
                if (Vector3.Distance(impactPos, ally.transform.position) <= safeSplashRadius)//cancels if any teammate is standing too close to the blast
                {
                    return false;
                }

                Vector3 toAlly = ally.transform.position - transform.position;//gets vector from shooter to teammate
                float forwardDist = Vector3.Dot(toAlly, forward);//checks how far ahead of the shooter that teammate is
                if (forwardDist > 0f && forwardDist < distToTarget)//checks teammates standing between the shooter and the target
                {
                    float perpDist = Vector3.Cross(forward, toAlly).magnitude;//measures how close the teammate is to the rocket flight line
                    if (perpDist < (Attack.AllyRocketData.radius + SteeringAgent.CollisionRadius + 0.3f))//cancels if the rocket could clip the teammate mid flight
                    {
                        return false;
                    }
                }
            }
        }

        return true;//returns true when the shot is safe and guaranteed to kill 2 or more enemies
    }

    private bool HasClearCorridor(Vector3 startPos, Vector3 endPos, float corridorRadius)//checks three parallel rays so the wide rocket does not clip wall corners
    {
        Vector3 dir = (endPos - startPos).normalized;//gets the normalized flight direction
        Vector3 side = new Vector3(-dir.y, dir.x, 0f) * corridorRadius;//calculates the left and right edge offset for the rocket width

        return GunAttack.HasLineOfSight(startPos, endPos) &&//checks the center flight line
               GunAttack.HasLineOfSight(startPos + side, endPos + side) &&//checks the left edge flight line
               GunAttack.HasLineOfSight(startPos - side, endPos - side);//checks the right edge flight line
    }
}
