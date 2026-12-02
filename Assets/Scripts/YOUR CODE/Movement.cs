using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Movement : SteeringBehaviour //steers allies along paths while avoiding walls and stopping in range
{
    private float weaponRange = Attack.AllyGunData.range - 1.5f;//stops slightly inside max gun range
    private float slowingRadius = Attack.AllyGunData.range + 1.5f;//starts slowing down before reaching gun range
    private int formationSpacing = 2;//spaces formation target tiles 2 units apart

    private PathFinding pathFinding;//reference to the pathfinding script
    private Flocking flocking;//reference to the flocking script
    private TileFinder tileFinder;//reference to the tile finder script
    private List<int> currentPath = new List<int>();//stores the current list of tile indices to follow

    private void Awake()//grabs pathfinding and attaches the flocking and tile finder scripts
    {
        pathFinding = GetComponent<PathFinding>();
        flocking = gameObject.AddComponent<Flocking>();
        tileFinder = gameObject.AddComponent<TileFinder>();
    }

    public override Vector3 UpdateBehaviour(SteeringAgent steeringAgent)//calculates the steering force each frame
    {
        Map grid = GameData.Instance != null ? GameData.Instance.Map : null;//gets the map grid if game data exists
        if (grid == null || pathFinding == null)//stops moving if map or pathfinding is missing
        {
            return Vector3.zero;
        }

        flocking.CalculateFlocking(steeringAgent);//updates separation, alignment, cohesion, and squad center
        Vector3 wallAvoidance = GetWallRepulsion(grid);//calculates push away from nearby walls

        SteeringAgent squadTarget = SteeringAgent.GetNearestAgent(flocking.SquadCenter, GameData.Instance.enemies);//finds the enemy closest to the squad center
        if (squadTarget == null)//clears path and holds spacing if no enemies remain
        {
            currentPath.Clear();
            return (flocking.Separation + wallAvoidance) - steeringAgent.CurrentVelocity;
        }

        Vector3 enemyPos = squadTarget.transform.position;//gets the target enemy position
        float distanceToEnemy = Vector3.Distance(transform.position, enemyPos);//measures distance to the target enemy
        bool canSeeEnemy = GunAttack.HasLineOfSight(transform.position, enemyPos);//checks if a wall blocks sight to the enemy

        List<SteeringAgent> aliveAllies = GameData.Instance.allies.Where(a => a.Health > 0f).ToList();//builds a list of all living allies
        int allyIndex = Mathf.Max(0, aliveAllies.IndexOf(steeringAgent));//gets this soldier index number in the living squad

        if (GameData.Instance.AllyGrenadesAvailable > 0 && tileFinder.IsEnemyClustered(squadTarget))//splits onto opposite walls when grenades and clustered enemies exist
        {
            int flankSign = (allyIndex % 2 == 0) ? 1 : -1;//sends even allies left and odd allies right
            int pincerTile = tileFinder.FindOppositeWallGrenadeTile(grid, flocking.SquadCenter, enemyPos, flankSign);//finds a cover tile behind a wall on that flank

            if (pincerTile != -1)//moves to the cover tile if a valid one was found
            {
                Vector3 pincerPos = new Vector3(grid.MapIndexToX(pincerTile) + 0.5f, grid.MapIndexToY(pincerTile) + 0.5f, 0.0f);//gets the world center of the cover tile
                if (Vector3.Distance(transform.position, pincerPos) <= 0.8f)//stops moving once standing on the cover tile
                {
                    currentPath.Clear();
                    return (flocking.Separation + wallAvoidance) - steeringAgent.CurrentVelocity;
                }

                return SteerAlongPath(grid, pincerTile, flocking.Separation, wallAvoidance, 1.0f, steeringAgent);//steers along path toward the cover tile
            }
        }

        if (canSeeEnemy && distanceToEnemy <= weaponRange)//stops moving once in gun range with clear sight
        {
            currentPath.Clear();
            return (flocking.Separation + wallAvoidance) - steeringAgent.CurrentVelocity;
        }

        float speedScale = (canSeeEnemy && distanceToEnemy < slowingRadius)//slows down smoothly as the soldier approaches weapon range
            ? Mathf.Clamp01((distanceToEnemy - weaponRange) / (slowingRadius - weaponRange))
            : 1.0f;

        int targetX = (int)enemyPos.x + (((allyIndex % 4) - 2) * formationSpacing);//calculates spread out x target around the enemy
        int targetY = (int)enemyPos.y + (((allyIndex / 4) - 2) * formationSpacing);//calculates spread out y target around the enemy

        if (!grid.IsNavigatable(targetX, targetY))//finds the closest open tile if the target lands inside trees
        {
            int fallbackTile = tileFinder.GetNearestWalkableTile(grid, (int)enemyPos.x, (int)enemyPos.y);
            if (fallbackTile == -1)//uses flocking and wall avoidance if no walkable tile is found
            {
                return (flocking.TotalForce + wallAvoidance) - steeringAgent.CurrentVelocity;
            }
            targetX = grid.MapIndexToX(fallbackTile);//updates target x to the open fallback tile
            targetY = grid.MapIndexToY(fallbackTile);//updates target y to the open fallback tile
        }

        return SteerAlongPath(grid, grid.MapIndex(targetX, targetY), flocking.TotalForce, wallAvoidance, speedScale, steeringAgent);//steers along the path to the formation tile
    }

    private Vector3 SteerAlongPath(Map grid, int endNode, Vector3 groupForce, Vector3 wallAvoidance, float speedScale, SteeringAgent steeringAgent)//follows the next path tile while blending flocking and wall avoidance
    {
        int startNode = grid.MapIndex((int)transform.position.x, (int)transform.position.y);//gets the tile index the soldier is currently on
        currentPath = pathFinding.FindPath(startNode, endNode);//finds the shortest path to the destination tile
        if (currentPath.Count < 2)//falls back to group and wall forces if already at destination or no path exists
        {
            return (groupForce + wallAvoidance) - steeringAgent.CurrentVelocity;
        }

        int nextTile = currentPath.Skip(1).First();//gets the next tile to step toward along the path
        Vector3 targetPos = new Vector3(grid.MapIndexToX(nextTile) + 0.5f, grid.MapIndexToY(nextTile) + 0.5f, 0.0f);//gets the world center of that next tile

        float groupScale = (currentPath.Count > 2) ? 0.35f : 1.0f;//reduces group pull during long paths so allies do not push into dead ends
        Vector3 moveDir = Vector3.Normalize(targetPos - transform.position) + (groupForce * groupScale) + wallAvoidance;//combines path direction, scaled group force, and wall avoidance

        desiredVelocity = moveDir.normalized * (SteeringAgent.MaxCurrentSpeed * speedScale);//scales desired velocity by max speed and arrival slowdown
        steeringVelocity = desiredVelocity - steeringAgent.CurrentVelocity;//calculates steering adjustment from current velocity
        return steeringVelocity;//returns the final steering force
    }

    private Vector3 GetWallRepulsion(Map grid)//pushes soldiers away from nearby tree walls so they never get stuck
    {
        Vector3 repulsion = Vector3.zero;//stores total push away from adjacent walls
        int cx = (int)transform.position.x;//gets current grid x coordinate
        int cy = (int)transform.position.y;//gets current grid y coordinate

        for (int dx = -1; dx <= 1; dx++)//loops through left, center, and right neighboring columns
        {
            for (int dy = -1; dy <= 1; dy++)//loops through bottom, center, and top neighboring rows
            {
                if (dx == 0 && dy == 0) continue;//skips the tile the soldier is standing on

                int checkX = cx + dx;//gets neighbor tile x coordinate
                int checkY = cy + dy;//gets neighbor tile y coordinate
                if (!grid.IsNavigatable(checkX, checkY))//checks if that neighboring tile is a solid wall
                {
                    Vector3 wallCenter = new Vector3(checkX + 0.5f, checkY + 0.5f, 0f);//gets the center of the wall tile
                    Vector3 awayFromWall = transform.position - wallCenter;//gets vector pointing away from the wall
                    float dist = awayFromWall.magnitude;//measures distance to the wall center

                    if (dist > 0.001f && dist < 1.15f)//pushes harder the closer the soldier gets to the wall
                    {
                        repulsion += awayFromWall.normalized * ((1.15f - dist) * 2.5f);
                    }
                }
            }
        }

        return repulsion;//returns the total wall avoidance push
    }
}
