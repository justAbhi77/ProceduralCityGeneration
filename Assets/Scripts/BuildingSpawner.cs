using UnityEngine;

public class BuildingSpawner : MonoBehaviour {

    public int floors = 1;

    [SerializeField] private BuildingDataCollection data;
    [SerializeField] private FootprintType footprint;

    private void Start() {
        if (floors == 0) floors = 1;
        SpawnBuilding();
    }

    private void SpawnBuilding() {
        var buildingData = data.buildingsList.Find(b => b.footprint == footprint && b.floorHeight == floors);
        if(buildingData != null) {
            if(buildingData.prefabs.Length > 0) {
                var index = Random.Range(0, buildingData.prefabs.Length);
                var prefabToSpawn = buildingData.prefabs[index];
                Instantiate(prefabToSpawn, transform.position, transform.rotation, transform.parent);
                Destroy(gameObject);
            }
            else {
                Debug.Log("No prefab available for footprint " + footprint.ToString() + " (" + floors + " Floor)");
            }
        }
        else {
            Debug.Log("No building data found for footprint " + footprint.ToString() + " (" + floors + " Floor)");
        }
    }

}
