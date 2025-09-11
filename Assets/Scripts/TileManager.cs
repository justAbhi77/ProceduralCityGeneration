using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;


public class TileManager : MonoBehaviour {

    [SerializeField] private int gridSize = 10;
    [SerializeField] private int tileSize = 100;

    [SerializeField] private int maxAttempts = 100;

    [SerializeField] private GameObject[] tilePrefabs;
    [SerializeField] private DirectionInfo[] directions;
    [SerializeField] private GenerationOptions genOptions;

    [SerializeField] private Tile[] grid;

    private Coroutine _deadEndRemovalCoroutine;

    private IEnumerator Start() {
        grid = new Tile[gridSize * gridSize];
        yield return GenerateCity();

        if(genOptions.fillOpenSpaces)
            yield return FillOpenSpaces();

        if(genOptions.connectCrossroads)
            yield return ConnectCrossroads();

        if(genOptions.checkAdjacentTiles)
            yield return CheckAdjacentTiles();

        if(genOptions.pruneEdges)
            yield return PruneEdges();

        if(genOptions.deadEndRemoval)
        {
            _deadEndRemovalCoroutine = StartCoroutine(nameof(DeadEndRemoval));
            yield return _deadEndRemovalCoroutine;
        }

        if (genOptions.zonedHeights)
        {
            yield return ZonedHeight();
        }
    }

    private void Update() {
        if(Input.GetKeyDown(KeyCode.Space)) {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
        if(Input.GetKeyDown(KeyCode.Backspace))
        {
            _deadEndRemovalCoroutine ??= StartCoroutine(nameof(DeadEndRemoval));
        }
    }

    private IEnumerator GenerateCity() {
        for(var y = 0; y < gridSize; y++) {
            for(var x = 0; x < gridSize; x++) {
                var pos = GetTilePosition(x, y);
                var goTile = Instantiate(tilePrefabs[0], pos, Quaternion.identity, transform);
                grid[GetSingleArrayIndex(x, y, gridSize)] = new Tile(goTile, pos, 0);
                yield return null;
            }
        }
        var totalTiles = gridSize * gridSize;
        var numCrossings = Mathf.Max(1, Mathf.FloorToInt(totalTiles * 0.1f));
        var chosenPositions = new List<Vector2Int>();
        while(chosenPositions.Count < numCrossings) {
            var posX = Random.Range(0, gridSize);
            var posY = Random.Range(0, gridSize);
            var pos = new Vector2Int(posX, posY);
            if(chosenPositions.Contains(pos)) continue;
            chosenPositions.Add(pos);
            ReplaceTile(posX, posY, 15);
            yield return null;
        }
    }

    private IEnumerator FillOpenSpaces() {
        for(var y = 1; y < gridSize - 1; y++) {
            for(var x = 1; x < gridSize - 1; x++)
            {
                if(grid[GetSingleArrayIndex(x, y, gridSize)].bitValue != 0) continue;
                var isLargeArea = true;
                for(var offsetY = -1; isLargeArea && offsetY <= 1; offsetY++) {
                    for(var offsetX = -1; isLargeArea && offsetX <= 1; offsetX++) {
                        if(offsetX == 0 && offsetY == 0) continue;
                        if(grid[GetSingleArrayIndex(x + offsetX, y + offsetY, gridSize)].bitValue != 0) {
                            isLargeArea = false;
                        }
                    }
                }
                if(isLargeArea) {
                    ReplaceTile(x, y, 15);
                }
                yield return null;
            }
        }
    }

    private IEnumerator ConnectCrossroads() {
        var crossroads = new List<Vector2Int>();
        for(var y = 0; y < gridSize; y++) {
            for(var x = 0; x < gridSize; x++) {
                if(grid[GetSingleArrayIndex(x, y, gridSize)].bitValue == 15) {
                    crossroads.Add(new Vector2Int(x, y));
                }
            }
        }
        if(crossroads.Count < 2) yield break;
        for(var i = 0; i < crossroads.Count - 1; i++) {
            var curPos = crossroads[i];
            var targetPos = crossroads[i + 1];
            var prevPos = curPos;
            while(curPos != targetPos) {
                // determine movement direction
                var moveDir = Vector2Int.zero;
                if(curPos.x != targetPos.x) {
                    var x = curPos.x < targetPos.x ? 1 : -1;
                    moveDir = new Vector2Int(x, 0);
                }
                else if(curPos.y != targetPos.y) {
                    var y = curPos.y < targetPos.y ? 1 : -1;
                    moveDir = new Vector2Int(0, y);
                }
                curPos += moveDir;
                // Determine the required bit for the current move
                var requiredBit = 0;
                if(moveDir.y == -1) requiredBit = 1; // Moving down, add North connection
                if(moveDir.x == -1) requiredBit = 2; // Moving left, add East connection
                if(moveDir.y == 1) requiredBit = 4;  // Moving up, add South connection
                if(moveDir.x == 1) requiredBit = 8;  // Moving right, add West connection
                // Get the current tile's bit value
                var curBitVal = grid[GetSingleArrayIndex(curPos.x, curPos.y, gridSize)].bitValue;
                var newBitVal = curBitVal == 0 ? requiredBit : ApplyConnectionBit(curBitVal, requiredBit);
                // ** Fix the previous tile to ensure it connects to the new one **
                var prevBitVal = grid[GetSingleArrayIndex(prevPos.x, prevPos.y, gridSize)].bitValue;
                var oppositeBit = GetOppositeBit(requiredBit);
                if(!HasConnection(prevBitVal, oppositeBit)) {
                    // Ensure previous tile connects to this tile
                    prevBitVal = ApplyConnectionBit(prevBitVal, oppositeBit);
                    ReplaceTile(prevPos.x, prevPos.y, prevBitVal);
                }
                ReplaceTile(curPos.x, curPos.y, newBitVal);
                prevPos = curPos;
                yield return null;
            }
        }
    }

    private IEnumerator CheckAdjacentTiles() {
        var isChanged = true;
        var numAttempts = 0;
        while(isChanged && numAttempts < maxAttempts) {
            isChanged = false;
            numAttempts++;
            // loop through every tile in the grid
            for(var y = 0; y < gridSize; y++) {
                for(var x = 0; x < gridSize; x++) {
                    var currentTile = grid[GetSingleArrayIndex(x, y, gridSize)];
                    if (currentTile.bitValue <= 0) continue;
                    foreach(var dir in directions)
                    {
                        if (!HasConnection(currentTile.bitValue, dir.bit)) continue;
                        // make sure adjacent tile is within bounds
                        var myX = x + dir.offset.x;
                        var myY = y + dir.offset.y;
                        if(myX < 0 || myX >= gridSize || myY < 0 || myY >= gridSize) continue;
                        var adjacentTile = grid[GetSingleArrayIndex(myX, myY, gridSize)];
                        if(adjacentTile.bitValue == 0) {
                            var requiredBit = GetOppositeBit(dir.bit);
                            var availableTilesList = GetAvailableTiles(requiredBit);
                            if(availableTilesList.Count <= 0) continue;
                            var randIndex = Random.Range(0, availableTilesList.Count);
                            var bitVal = availableTilesList[randIndex];
                            ReplaceTile(myX, myY, bitVal);
                        }
                        else {
                            // connect adjacent tile by turning on its corresponding opposite bit
                            var requiredBit = GetOppositeBit(dir.bit);
                            if(HasConnection(adjacentTile.bitValue, requiredBit)) continue;
                            var newBitVal = ApplyConnectionBit(adjacentTile.bitValue, requiredBit);
                            ReplaceTile(myX, myY, newBitVal);
                        }

                        isChanged = true;
                        yield return null;
                    }
                }
            }
        }
    }

    private IEnumerator PruneEdges() {
        for(var y = 0; y < gridSize; y++) {
            for(var x = 0; x < gridSize; x++) {
                var isNorth = y == gridSize - 1;
                var isEast = x == gridSize - 1;
                var isSouth = y == 0;
                var isWest = x == 0;
                if(!isNorth && !isEast && !isSouth && !isWest) continue;
                var tile = grid[GetSingleArrayIndex(x, y, gridSize)];
                var bitVal = tile.bitValue;
                if(isNorth) bitVal = RemoveConnectionBit(bitVal, 1);
                if(isEast) bitVal = RemoveConnectionBit(bitVal, 2);
                if(isSouth) bitVal = RemoveConnectionBit(bitVal, 4);
                if(isWest) bitVal = RemoveConnectionBit(bitVal, 8);

                if(bitVal is 1 or 2 or 4 or 8)
                    bitVal = 0;

                if(bitVal != tile.bitValue)
                    ReplaceTile(x, y, bitVal);
                yield return null;
            }
        }
    }

    private IEnumerator DeadEndRemoval() {
        var isChanged = true;
        while(isChanged) {
            isChanged = false;
            for(var y = 0; y < gridSize; y++) {
                for(var x = 0; x < gridSize; x++) {
                    var tile = grid[GetSingleArrayIndex(x, y, gridSize)];
                    if(tile.bitValue <= 0) continue;
                    var bitVal = tile.bitValue;
                    foreach(var dir in directions) {
                        var myPos = new Vector2Int(x + dir.offset.x, y + dir.offset.y);
                        var isWithinBounds = myPos.x >= 0 && myPos.x < gridSize && myPos.y >= 0 && myPos.y < gridSize;
                        if(!isWithinBounds) continue;
                        var adjacentTile = grid[GetSingleArrayIndex(myPos.x, myPos.y, gridSize)];
                        // If the adjacent tile does NOT have the matching connection, remove this bit
                        if(!HasConnection(adjacentTile.bitValue, GetOppositeBit(dir.bit))) {
                            bitVal = RemoveConnectionBit(bitVal, dir.bit);
                        }
                        yield return null;
                    }
                    // If the tile's bitValue has changed, replace it
                    if(bitVal is 1 or 2 or 4 or 8) {
                        bitVal = 0;
                    }

                    if(bitVal == tile.bitValue) continue;
                    ReplaceTile(x, y, bitVal);
                    isChanged = true;
                }
            }
        }
        _deadEndRemovalCoroutine = null;
    }

    private IEnumerator ZonedHeight()
    {
        var numHotSpots = Random.Range(0, 4);
        var hotspotPositions = new List<Vector2Int>();

        while (hotspotPositions.Count < numHotSpots)
        {
            var x = Random.Range(0, gridSize);
            var y = Random.Range(0, gridSize);

            if (grid[GetSingleArrayIndex(x, y, gridSize)].bitValue > 0)
            {
                var pos = new Vector2Int(x, y);
                if (!hotspotPositions.Contains(pos))
                {
                    hotspotPositions.Add(pos);
                    grid[GetSingleArrayIndex(x, y, gridSize)].floorHeight = 7;
                }
            }
            yield return null;
        }

        foreach (var hotspot in hotspotPositions)
        {
            for (var offsetY = -1; offsetY <= 1 ; offsetY++)
            {
                for (var offsetX = -1; offsetX <= 1; offsetX++)
                {
                    if (offsetX == 0 && offsetY == 0) continue;
                    var myX = hotspot.x + offsetX;
                    var myY = hotspot.y + offsetY;
                    if (myX < 0 || myX >= gridSize || myY < 0 || myY >= gridSize) continue;
                    var tile = grid[GetSingleArrayIndex(myX, myY, gridSize)];
                    if (tile.floorHeight != 7)
                        tile.floorHeight = Random.Range(4, 7);
                    yield return null;
                }
            }
        }

        for (var y = 0; y < gridSize; y++)
        {
            for (var x = 0; x < gridSize; x++)
            {
                var tile = grid[GetSingleArrayIndex(x, y, gridSize)];
                if (tile.bitValue > 0 && tile.floorHeight == 1)
                    tile.floorHeight = Random.Range(1, 4);
            }
        }


        for (var y = 0; y < gridSize; y++)
        {
            for (var x = 0; x < gridSize; x++)
            {
                var tile = grid[GetSingleArrayIndex(x, y, gridSize)];
                if (tile.bitValue <= 0) continue;
                var goTile = tile.tileObject;
                var genBlock = goTile.GetComponentInChildren<GenerateBlock>();
                if (genBlock != null)
                {
                    genBlock.floorHeight = tile.floorHeight;
                }
            }
        }
        yield return null;
    }

    private static int GetOppositeBit(int bit)
    {
        return bit switch
        {
            1 => 4,
            2 => 8,
            4 => 1,
            8 => 2,
            _ => 0
        };
    }

    private List<int> GetAvailableTiles(int requiredBit) {
        var indexList = new List<int>();
        for(var i = 0; i < tilePrefabs.Length; i++) {
            var isAllowed = i != 1 && i != 2 && i != 4 && i != 8;
            var isConnected = (i & requiredBit) == requiredBit;
            if(isAllowed && isConnected) {
                indexList.Add(i);
            }
        }
        return indexList;
    }

    private void ReplaceTile(int x, int y, int index) {
        var tile = grid[GetSingleArrayIndex(x, y, gridSize)];
        Destroy(tile.tileObject);
        var goTile = Instantiate(tilePrefabs[index], tile.position, Quaternion.identity, transform);
        tile.tileObject = goTile;
        tile.bitValue = index;
    }

    private Vector3 GetTilePosition(int x, int y) {
        var offset = gridSize * tileSize / 2f - tileSize / 2f;
        var worldX = x * tileSize - offset;
        var worldZ = y * tileSize - offset;
        return new Vector3(worldX, 0, worldZ);
    }

    // Adds a directional connection (performs a binary OR)
    private static int ApplyConnectionBit(int currentValue, int connectionBit) {
        return currentValue | connectionBit;
    }

    // Checks whether a specific connection exists (performs a binary AND)
    private static bool HasConnection(int currentValue, int connectionBit) {
        return (currentValue & connectionBit) > 0;
    }

    // Removes a directional connection (clears a bit using a binary AND with NOT)
    private static int RemoveConnectionBit(int currentValue, int connectionBit) {
        return currentValue & ~connectionBit;
    }

    private static int GetSingleArrayIndex(int x, int y, int gridSize) {
        return y * gridSize + x;
    }
}
