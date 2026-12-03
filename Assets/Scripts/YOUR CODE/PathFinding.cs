using System.Collections.Generic;
using UnityEngine;

public class PathFinding : MonoBehaviour //finds the fastest path between two tiles using A* pathfinding
{
    public Map Grid;//reference to the map grid

    public List<int> FindPath(int startNode, int endNode)//calculates the fastest route from startNode to endNode
    {
        if (Grid == null && GameData.Instance != null)//grabs the map grid if it has not been set yet
        {
            Grid = GameData.Instance.Map;
        }

        if (Grid == null || startNode < 0 || startNode >= Map.MapSize || endNode < 0 || endNode >= Map.MapSize)//returns an empty path if the map or tile indices are invalid
        {
            return new List<int>();
        }

        float[] gCost = new float[Map.MapSize];//stores the travel cost from the start tile to each tile
        float[] fCost = new float[Map.MapSize];//stores the combined travel cost plus estimated remaining distance
        int[] parent = new int[Map.MapSize];//stores the previous tile index used to reach each tile
        bool[] closed = new bool[Map.MapSize];//tracks tiles that have already been checked

        for (int i = 0; i < Map.MapSize; i++)//initialises all tile costs to max and parents to -1
        {
            gCost[i] = float.MaxValue;
            fCost[i] = float.MaxValue;
            parent[i] = -1;
        }

        int endX = Grid.MapIndexToX(endNode);//gets the target tile x coordinate
        int endY = Grid.MapIndexToY(endNode);//gets the target tile y coordinate

        gCost[startNode] = 0f;//sets the starting tile travel cost to zero
        fCost[startNode] = GetHeuristic(Grid.MapIndexToX(startNode), Grid.MapIndexToY(startNode), endX, endY);//estimates total cost from start to end

        List<int> openList = new List<int> { startNode };//stores tiles waiting to be checked starting with startNode

        int[] dx = { 1, -1, 0, 0 };//horizontal offsets for right, left, up, and down neighbors
        int[] dy = { 0, 0, 1, -1 };//vertical offsets for right, left, up, and down neighbors

        while (openList.Count > 0)//loops while there are still open tiles to explore
        {
            int bestIndex = 0;//tracks the index of the lowest cost tile in openList
            for (int i = 1; i < openList.Count; i++)//finds the open tile with the lowest total estimated cost
            {
                if (fCost[openList[i]] < fCost[openList[bestIndex]])
                {
                    bestIndex = i;
                }
            }

            int currentNode = openList[bestIndex];//grabs the best tile to explore next
            openList.RemoveAt(bestIndex);//removes that tile from the open list

            if (currentNode == endNode)//builds and returns the final path once the destination tile is reached
            {
                return GetFoundPath(endNode, parent);
            }

            closed[currentNode] = true;//marks the current tile as already checked

            int x = Grid.MapIndexToX(currentNode);//gets current tile x coordinate
            int y = Grid.MapIndexToY(currentNode);//gets current tile y coordinate

            for (int i = 0; i < 4; i++)//checks all 4 neighboring tiles around the current tile
            {
                int nx = x + dx[i];//gets neighbor x coordinate
                int ny = y + dy[i];//gets neighbor y coordinate

                if (!Grid.IsNavigatable(nx, ny))//skips unwalkable tree walls
                {
                    continue;
                }

                int neighbour = Grid.MapIndex(nx, ny);//converts neighbor coordinates to a map index
                if (closed[neighbour])//skips neighbors that have already been checked
                {
                    continue;
                }

                float tentativeG = gCost[currentNode] + GetTerrainCost(nx, ny);//calculates travel cost to reach this neighbor through currentNode
                if (tentativeG < gCost[neighbour])//updates path and costs if this route to the neighbor is faster
                {
                    parent[neighbour] = currentNode;
                    gCost[neighbour] = tentativeG;
                    fCost[neighbour] = tentativeG + GetHeuristic(nx, ny, endX, endY);

                    if (!openList.Contains(neighbour))//adds the neighbor to the open list if it is not already queued
                    {
                        openList.Add(neighbour);
                    }
                }
            }
        }

        return new List<int>();//returns an empty list if no path to the destination exists
    }

    private float GetTerrainCost(int x, int y)//returns travel time cost based on how fast soldiers move over each terrain
    {
        Map.Terrain terrain = Grid.GetTerrainAt(x, y);//checks the terrain type at this tile
        switch (terrain)
        {
            case Map.Terrain.Water://water slows soldiers to quarter speed so it costs 4x travel time
                return 4.0f;
            case Map.Terrain.Mud://mud slows soldiers to half speed so it costs 2x travel time
                return 2.0f;
            default://normal grass runs at full speed so it costs 1x travel time
                return 1.0f;
        }
    }

    private float GetHeuristic(int x1, int y1, int x2, int y2)//estimates remaining grid distance using Manhattan distance
    {
        return (Mathf.Abs(x1 - x2) + Mathf.Abs(y1 - y2)) * 1.0f;//adds horizontal and vertical tile steps to the target
    }

    private List<int> GetFoundPath(int endNode, int[] parent)//traces backward from the destination to build the final path list
    {
        List<int> path = new List<int>();//stores the list of tile indices along the path
        int current = endNode;//starts tracing from the destination tile

        while (current != -1)//steps backward through each parent tile until reaching the start
        {
            path.Add(current);
            current = parent[current];
        }

        path.Reverse();//reverses the list so the path runs from start to destination
        return path;//returns the completed path
    }
}
