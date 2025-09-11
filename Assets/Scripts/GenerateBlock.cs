using UnityEngine;

public class GenerateBlock : MonoBehaviour
{

    [SerializeField] private GameObject blockPrefab;
    [SerializeField] private bool isDebugging;

    public int floorHeight = 1;

    private void Start()
    {
        isDebugging = Application.isEditor && isDebugging;
        if (isDebugging) return;
        var goBlock = Instantiate(blockPrefab, transform.position, Quaternion.identity, transform);
        var spawners = goBlock.GetComponentsInChildren<BuildingSpawner>();
        foreach (var spawner in spawners)
        {
            spawner.floors = floorHeight;
        }
    }
}
