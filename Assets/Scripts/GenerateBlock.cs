using UnityEngine;

public class GenerateBlock : MonoBehaviour
{

    [SerializeField] private GameObject blockPrefab;
    [SerializeField] private bool isDebugging;

    private void Start()
    {
        isDebugging = Application.isEditor && isDebugging;
        if(!isDebugging) {
            Instantiate(blockPrefab, transform.position, Quaternion.identity, transform);
        }
    }
}
