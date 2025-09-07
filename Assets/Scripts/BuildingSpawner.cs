using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BuildingSpawner : MonoBehaviour {

    public int floors;

    [SerializeField] BuildingDataCollection data;
    [SerializeField] FootprintType footprint;

    void Start() {
        floors = Random.Range(1, 8);
        SpawnBuilding();
    }

    void SpawnBuilding() {
        BuildingData buildingData = data.buildingsList.Find(b => b.footprint == footprint && b.floorHeight == floors);
        if(buildingData != null) {
            if(buildingData.prefabs.Length > 0) {
                int index = Random.Range(0, buildingData.prefabs.Length);
                GameObject prefabToSpawn = buildingData.prefabs[index];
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
