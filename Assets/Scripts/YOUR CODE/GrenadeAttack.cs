using UnityEngine;

public class GrenadeAttack : MonoBehaviour //handles throwing grenades over walls onto grouped enemies safely
{
    private float Range => Attack.AllyGrenadeData.range;//gets the throwing distance of the ally grenade

    public bool TryAttack(SteeringAgent agent, SteeringAgent targetEnemy, bool hasClearSight)//throws a grenade over a wall if cooldown, ammo, and safety checks pass
    {
        if (agent == null || targetEnemy == null || hasClearSight ||//stops if soldier or enemy is missing, enemy is in open sight,
            Time.time < RocketAttack.NextSquadExplosiveTime || GameData.Instance.AllyGrenadesAvailable <= 0)//another squad explosive was just used, or no grenades remain
        {
            return false;
        }

        if (!WillGrenadeKillTwoSafely() || !agent.CanAttack(Attack.AttackType.Grenade))//stops if the throw will not kill 2 enemies safely or weapon is on cooldown
        {
            return false;
        }

        if (agent.AttackWith(Attack.AttackType.Grenade))//throws the grenade and starts the shared squad explosive timer
        {
            RocketAttack.NextSquadExplosiveTime = Time.time + (Range / Attack.AllyGrenadeData.speed) + 2.0f;//locks squad explosives for flight time plus 8 seconds
            return true;
        }
        return false;//returns false if the throw did not trigger
    }

    private bool WillGrenadeKillTwoSafely()//checks that the grenade lands safely away from allies and kills 2 or more enemies
    {
        Vector3 detonationPos = transform.position + transform.up * Range;//calculates the exact spot 10 tiles ahead where the grenade will explode
        float safeSplashRadius = Attack.ExplosionData.radius + SteeringAgent.CollisionRadius + 0.5f;//sets a safe buffer distance around the blast radius

        foreach (var ally in GameData.Instance.allies)//loops through every ally on the team
        {
            if (ally.Health > 0f && Vector3.Distance(detonationPos, ally.transform.position) <= safeSplashRadius)//cancels the throw if any living teammate is too close to the explosion
            {
                return false;
            }
        }

        int guaranteedKills = 0;//counts how many enemies will die from the blast
        foreach (var enemy in GameData.Instance.enemies)//loops through every enemy on the map
        {
            if (enemy.Health > 0f && enemy.Health <= Attack.ExplosionData.damage)//checks if the enemy is alive and has low enough health to die in one blast
            {
                float distToBlast = Vector3.Distance(detonationPos, enemy.transform.position) - (SteeringAgent.CollisionRadius * 0.5f);//measures distance from the explosion to the enemy edge
                if (distToBlast <= Attack.ExplosionData.radius)//adds 1 to guaranteed kills if the enemy is inside the blast radius
                {
                    guaranteedKills++;
                }
            }
        }

        return guaranteedKills >= 2;//returns true only if 2 or more enemies will be killed
    }
}
