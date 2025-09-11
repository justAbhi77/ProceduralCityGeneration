using UnityEngine;

[System.Serializable]
public class Tile {
    public GameObject tileObject;
    public Vector3 position;
    public int bitValue;
    public int floorHeight = 1;
    public Tile(GameObject tileObject, Vector3 position, int bitValue) {
        this.tileObject = tileObject;
        this.position = position;
        this.bitValue = bitValue;
    }
}

[System.Serializable]
public struct DirectionInfo {
    public int bit;
    public Vector2Int offset;
    public DirectionInfo(int bit, int x, int y) {
        this.bit = bit;
        offset = new Vector2Int(x, y);
    }
}

[System.Serializable]
public class GenerationOptions {
    public bool fillOpenSpaces;
    public bool connectCrossroads;
    public bool checkAdjacentTiles;
    public bool pruneEdges;
    public bool deadEndRemoval;
    public bool zonedHeights;
}

[System.Serializable]
public class BuildingData {
    public FootprintType footprint;
    public int floorHeight;
    public GameObject[] prefabs;
}