using UnityEngine;

public class TileFinder : MonoBehaviour //finds the best grid tiles for allies to move to
{
    public bool IsEnemyClustered(SteeringAgent targetEnemy) // Check if 2 enemies are close to eachother 
    {
        int count = 0;//number of enemies close to eachother
        foreach (var enemy in GameData.Instance.enemies)//loop through all enemies
        {
            if (enemy.Health > 0f && Vector3.Distance(targetEnemy.transform.position, enemy.transform.position) <= Attack.ExplosionData.radius)//checks if the enemy is alive and in blast radius
            {
                count++; //adds to number of enemies close to eachother
            }
        }
        return count >= 2;//returns true if 2 or more enemies are close to eachother
    }

    public int FindOppositeWallGrenadeTile(Map grid, Vector3 squadOrigin, Vector3 enemyPos, int flankSign)//finds a spot behind a wall to throw a grenade at the enemy
    {
        float grenadeRange = Attack.AllyGrenadeData.range;//gets the range of the grenade
        int searchRadius = Mathf.CeilToInt(grenadeRange + 2f);//adds 2 to the range for grenade explosion radius
        int enemyX = (int)enemyPos.x;//finds x position of the enemy
        int enemyY = (int)enemyPos.y;//finds y position of the enemy
        Vector3 toEnemy = (enemyPos - squadOrigin).normalized;//finds the direction to the enemy
        if (toEnemy.sqrMagnitude < 0.001f) toEnemy = Vector3.up;//if the direction to the enemy is too small, set it to up to prevent errors
        Vector3 sideAxis = new Vector3(-toEnemy.y, toEnemy.x, 0f) * flankSign;//finds the side axis to the enemy

        int bestTile = -1;//stores the index of the best cover tile found
        float bestScore = float.MaxValue;//stores the lowest score so far

        for (int dx = -searchRadius; dx <= searchRadius; dx++)//loops left to right across the search area
        {
            for (int dy = -searchRadius; dy <= searchRadius; dy++)//loops bottom to top across the search area
            {
                int checkX = enemyX + dx;//gets the grid x coordinate of the tile being checked
                int checkY = enemyY + dy;//gets the grid y coordinate of the tile being checked

                if (!grid.IsNavigatable(checkX, checkY))//skips tiles that allies cannot walk on
                {
                    continue;
                }

                Vector3 tileCenter = new Vector3(checkX + 0.5f, checkY + 0.5f, 0f);//gets the world center point of the tile
                float distToEnemy = Vector3.Distance(tileCenter, enemyPos);//measures distance from this tile to the enemy

                if (Mathf.Abs(distToEnemy - grenadeRange) > 1.0f || GunAttack.HasLineOfSight(tileCenter, enemyPos))//skips if not at grenade range or if no wall blocks sight
                {
                    continue;
                }

                Vector3 fromEnemyToTile = (tileCenter - enemyPos).normalized;//gets the direction from the enemy toward this tile
                float sideAlignment = Vector3.Dot(fromEnemyToTile, sideAxis);//checks how well this tile lines up with the assigned flank
                if (sideAlignment <= 0.25f)//skips tiles that are not on the chosen left or right side
                {
                    continue;
                }

                float score = Vector3.Distance(transform.position, tileCenter) - (sideAlignment * 4.0f);//scores the tile based on closeness and flank alignment
                if (score < bestScore)//updates the best tile if this one has a better score
                {
                    bestScore = score;
                    bestTile = grid.MapIndex(checkX, checkY);
                }
            }
        }

        return bestTile;//returns the best cover tile index or -1 if none was found
    }

    public int GetNearestWalkableTile(Map grid, int centerX, int centerY)//finds the closest walkable tile around a blocked target
    {
        for (int radius = 0; radius <= 15; radius++)//expands outward ring by ring up to 15 tiles
        {
            int bestTile = -1;//stores the closest walkable tile found in this ring
            float bestDistSq = float.MaxValue;//stores the shortest squared distance found so far

            for (int dx = -radius; dx <= radius; dx++)//loops horizontally across the current ring
            {
                for (int dy = -radius; dy <= radius; dy++)//loops vertically across the current ring
                {
                    int checkX = centerX + dx;//gets the grid x coordinate being checked
                    int checkY = centerY + dy;//gets the grid y coordinate being checked
                    if (grid.IsNavigatable(checkX, checkY))//checks if an ally can walk on this tile
                    {
                        float distSq = dx * dx + dy * dy;//calculates squared distance from the center tile
                        if (distSq < bestDistSq)//saves this tile if it is closer than previous ones
                        {
                            bestDistSq = distSq;
                            bestTile = grid.MapIndex(checkX, checkY);
                        }
                    }
                }
            }

            if (bestTile != -1)//returns the closest walkable tile as soon as one is found
            {
                return bestTile;
            }
        }
        return -1;//returns -1 if no walkable tile exists within 15 tiles
    }
}
