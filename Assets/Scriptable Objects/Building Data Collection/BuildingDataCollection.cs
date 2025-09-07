using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Building Data Collection", menuName = "CityGen/Building Data Collection")]
public class BuildingDataCollection : ScriptableObject {

    public List<BuildingData> buildingsList = new List<BuildingData>();

}
