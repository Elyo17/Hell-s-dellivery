using UnityEngine;
public class ScalePackage : MonoBehaviour
{
    void Start()
    {
        float xScale = Random.Range(0.7f, 1.5f);
        float yScale = Random.Range(0.7f, 1.75f);
        float zScale = Random.Range(0.7f, 1.5f);
        transform.localScale = new Vector3(xScale, yScale, zScale);
    }
}
