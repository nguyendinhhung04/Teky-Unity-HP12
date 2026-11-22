using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[ExecuteAlways]
public class DungeonMapBuilder : MonoBehaviour
{
    [SerializeField] private TileBase floorTile;
    [SerializeField] private TileBase centerFloorTile;
    [SerializeField] private TileBase wallTile;
    [SerializeField] private Vector2 mapCenter = new Vector2(-40f, 0f);

    private const string FloorMapName = "Dungeon Floor";
    private const string CollisionRootName = "Dungeon Collision";

    private void OnEnable()
    {
        RebuildDungeon();
    }

    [ContextMenu("Rebuild Dungeon")]
    private void RebuildDungeon()
    {
        if (floorTile == null || wallTile == null)
        {
            Debug.LogError("DungeonMapBuilder requires floor and wall tiles.", this);
            return;
        }

        Transform gridTransform = transform.parent;
        if (gridTransform == null)
        {
            Debug.LogError("DungeonMapBuilder must be attached to a Tilemap under a Grid.", this);
            return;
        }

        Tilemap wallMap = GetComponent<Tilemap>();
        if (wallMap == null)
        {
            Debug.LogError("DungeonMapBuilder must be attached to the wall Tilemap.", this);
            return;
        }

        Tilemap floorMap = GetOrCreateFloorMap(gridTransform, wallMap);
        if (floorMap == null)
        {
            Debug.LogError("DungeonMapBuilder could not create the floor Tilemap.", this);
            return;
        }

        Player1 player = FindAnyObjectByType<Player1>();
        Vector3 centerPosition = player != null ? player.transform.position : mapCenter;
        Vector3Int centerCell = wallMap.WorldToCell(centerPosition);

        floorMap.ClearAllTiles();
        wallMap.ClearAllTiles();

        HashSet<Vector3Int> wallCells = new HashSet<Vector3Int>();
        for (int y = -18; y <= 18; y++)
        {
            for (int x = -20; x <= 20; x++)
            {
                if (!IsWalkable(x, y))
                {
                    continue;
                }

                Vector3Int cell = centerCell + new Vector3Int(x, y, 0);
                TileBase tile = IsCenterFloor(x, y) && centerFloorTile != null
                    ? centerFloorTile
                    : floorTile;
                floorMap.SetTile(cell, tile);

                for (int offsetY = -1; offsetY <= 1; offsetY++)
                {
                    for (int offsetX = -1; offsetX <= 1; offsetX++)
                    {
                        int neighborX = x + offsetX;
                        int neighborY = y + offsetY;
                        if (!IsWalkable(neighborX, neighborY) ||
                            IsPillar(neighborX, neighborY))
                        {
                            wallCells.Add(centerCell + new Vector3Int(neighborX, neighborY, 0));
                        }
                    }
                }
            }
        }

        foreach (Vector3Int cell in wallCells)
        {
            wallMap.SetTile(cell, wallTile);
        }

        Transform collisionRoot = GetOrCreateCollisionRoot(gridTransform, wallMap);
        RebuildWallColliders(collisionRoot, wallMap, wallCells, centerCell);

        floorMap.RefreshAllTiles();
        wallMap.RefreshAllTiles();
        floorMap.CompressBounds();
        wallMap.CompressBounds();

        TilemapCollider2D wallCollider = wallMap.GetComponent<TilemapCollider2D>();
        if (wallCollider != null)
        {
            wallCollider.enabled = false;
        }

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            UnityEditor.EditorUtility.SetDirty(floorMap);
            UnityEditor.EditorUtility.SetDirty(wallMap);
            UnityEditor.EditorUtility.SetDirty(collisionRoot.gameObject);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }
#endif
    }

    private static Tilemap GetOrCreateFloorMap(Transform gridTransform, Tilemap wallMap)
    {
        Transform floorTransform = gridTransform.Find(FloorMapName);
        Tilemap floorMap = floorTransform != null ? floorTransform.GetComponent<Tilemap>() : null;
        if (floorMap == null)
        {
            GameObject floorObject = new GameObject(FloorMapName);
            floorObject.transform.SetParent(gridTransform, false);
            floorMap = floorObject.AddComponent<Tilemap>();
            TilemapRenderer floorRenderer = floorObject.AddComponent<TilemapRenderer>();
            TilemapRenderer wallRenderer = wallMap.GetComponent<TilemapRenderer>();
            if (wallRenderer != null)
            {
                floorRenderer.sharedMaterial = wallRenderer.sharedMaterial;
                floorRenderer.sortingLayerID = wallRenderer.sortingLayerID;
                floorRenderer.sortingOrder = wallRenderer.sortingOrder - 1;
            }
        }

        floorMap.transform.localPosition = wallMap.transform.localPosition;
        return floorMap;
    }

    private static Transform GetOrCreateCollisionRoot(Transform gridTransform, Tilemap wallMap)
    {
        Transform collisionRoot = gridTransform.Find(CollisionRootName);
        if (collisionRoot == null)
        {
            GameObject collisionObject = new GameObject(CollisionRootName);
            collisionObject.layer = wallMap.gameObject.layer;
            collisionObject.transform.SetParent(gridTransform, false);
            collisionRoot = collisionObject.transform;
        }

        collisionRoot.localPosition = wallMap.transform.localPosition;
        return collisionRoot;
    }

    private static void RebuildWallColliders(
        Transform collisionRoot,
        Tilemap wallMap,
        HashSet<Vector3Int> wallCells,
        Vector3Int centerCell)
    {
        BoxCollider2D[] previousColliders = collisionRoot.GetComponents<BoxCollider2D>();
        foreach (BoxCollider2D previousCollider in previousColliders)
        {
            if (Application.isPlaying)
            {
                Destroy(previousCollider);
            }
            else
            {
                DestroyImmediate(previousCollider);
            }
        }

        Grid grid = collisionRoot.parent != null
            ? collisionRoot.parent.GetComponent<Grid>()
            : null;
        Vector3 cellSize = grid != null ? grid.cellSize : Vector3.one;
        for (int y = -19; y <= 19; y++)
        {
            int runStart = 0;
            bool inRun = false;
            for (int x = -21; x <= 21; x++)
            {
                Vector3Int cell = centerCell + new Vector3Int(x, y, 0);
                bool isWall = wallCells.Contains(cell);
                if (isWall && !inRun)
                {
                    runStart = x;
                    inRun = true;
                }

                if (!isWall && inRun)
                {
                    AddWallCollider(collisionRoot, wallMap, centerCell, runStart, x - 1, y, cellSize);
                    inRun = false;
                }
            }

            if (inRun)
            {
                AddWallCollider(collisionRoot, wallMap, centerCell, runStart, 21, y, cellSize);
            }
        }
    }

    private static void AddWallCollider(
        Transform collisionRoot,
        Tilemap wallMap,
        Vector3Int centerCell,
        int startX,
        int endX,
        int y,
        Vector3 cellSize)
    {
        Vector3Int firstCell = centerCell + new Vector3Int(startX, y, 0);
        Vector3Int lastCell = centerCell + new Vector3Int(endX, y, 0);
        Vector3 center = (wallMap.GetCellCenterWorld(firstCell) +
                          wallMap.GetCellCenterWorld(lastCell)) * 0.5f;

        BoxCollider2D collider = collisionRoot.gameObject.AddComponent<BoxCollider2D>();
        collider.offset = collisionRoot.InverseTransformPoint(center);
        collider.size = new Vector2((endX - startX + 1) * cellSize.x, cellSize.y);
    }

    private static bool IsCenterFloor(int x, int y)
    {
        return x >= -2 && x <= 2 && y >= -2 && y <= 2;
    }

    private static bool IsPillar(int x, int y)
    {
        return IsInside(x, y, -4, -3, -4, -3) ||
               IsInside(x, y, 3, 4, -4, -3) ||
               IsInside(x, y, -4, -3, 3, 4) ||
               IsInside(x, y, 3, 4, 3, 4);
    }

    private static bool IsWalkable(int x, int y)
    {
        return IsInside(x, y, -18, -10, -5, 5) ||
               IsInside(x, y, -10, -6, -1, 1) ||
               IsInside(x, y, -6, 6, -7, 7) ||
               IsInside(x, y, 6, 10, -1, 1) ||
               IsInside(x, y, 10, 20, -5, 5) ||
               IsInside(x, y, -1, 1, 7, 10) ||
               IsInside(x, y, -5, 5, 10, 18) ||
               IsInside(x, y, -1, 1, -10, -7) ||
               IsInside(x, y, -6, 6, -18, -10);
    }

    private static bool IsInside(int x, int y, int minX, int maxX, int minY, int maxY)
    {
        return x >= minX && x <= maxX && y >= minY && y <= maxY;
    }
}
