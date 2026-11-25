using UnityEngine;

[DefaultExecutionOrder(1000)]
public class StayInPlace : MonoBehaviour
{
    Vector3 anchor;

    void Start()
    {
        anchor = transform.position;
    }

    void LateUpdate()
    {
        Vector3 position = transform.position;
        position.x = anchor.x;
        position.z = anchor.z;
        transform.position = position;
    }
}
