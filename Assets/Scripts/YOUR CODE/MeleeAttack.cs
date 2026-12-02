using UnityEngine;

public class meleeAttack : MonoBehaviour //handles close range melee attacks
{
    private const float Range = 1.0f;//maximum reach for a close range melee attack

    public bool TryAttack(SteeringAgent agent, SteeringAgent targetEnemy)//attacks if the enemy is within melee reach and cooldown is ready
    {
        if (agent == null || targetEnemy == null)//stops if the soldier or enemy is missing
        {
            return false;
        }

        float distance = Vector3.Distance(transform.position, targetEnemy.transform.position);//measures distance to the target enemy
        if (distance <= Range && agent.CanAttack(Attack.AttackType.Melee))//checks if enemy is within 1 tile and melee is off cooldown
        {
            return agent.AttackWith(Attack.AttackType.Melee);//performs the melee attack and returns true
        }

        return false;//returns false if out of range or still on cooldown
    }
}
