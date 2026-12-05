using UnityEngine;

public class FollowActiveCamera : MonoBehaviour
{
    [SerializeField] private float height = 15f;
    [SerializeField] private float forwardDistance = 5f;
    [SerializeField] private bool snapToGround;

    private void LateUpdate()
    {
        Camera activeCamera = Camera.main;
        if (activeCamera == null) return;

        Vector3 forward = activeCamera.transform.forward;
        forward.y = 0f;
        forward.Normalize();

        Vector3 position = activeCamera.transform.position + forward * forwardDistance;

        Terrain terrain = Terrain.activeTerrain;
        if (snapToGround && terrain != null)
            position.y = terrain.SampleHeight(position) + terrain.transform.position.y + height;
        else
            position.y += height;

        transform.position = position;
    }
}