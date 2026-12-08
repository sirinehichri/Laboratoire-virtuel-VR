
using UnityEngine;

public class RegarderMicroscope : MonoBehaviour
{
    public Transform microscope;

    void Update()
    {
        if (microscope == null) return;

        Vector3 direction = microscope.position - transform.position;
        direction.y = 0;

        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion rotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                rotation,
                Time.deltaTime * 3f
            );
        }
    }
}
