using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private float walkSpeed = 5f;
    [SerializeField] private float turnSpeed = 10f;
    [SerializeField] private float gravity = -20f;
    [SerializeField] private Terrain terrain;
    [SerializeField] private float edgeMargin = 2f;
    [SerializeField] private float fallLimit = 20f;

    private CharacterController controller;
    private float verticalVelocity;
    private Vector3 respawnPosition;
    private Quaternion respawnRotation;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
        if (terrain == null)
            terrain = Terrain.activeTerrain;
    }

    private void OnEnable()
    {
        respawnPosition = transform.position;
        respawnRotation = transform.rotation;
        verticalVelocity = 0f;
    }

    private void Update()
    {
        if (Keyboard.current == null) return;

        Vector2 input = Vector2.zero;
        if (Keyboard.current.wKey.isPressed) input.y += 1f;
        if (Keyboard.current.sKey.isPressed) input.y -= 1f;
        if (Keyboard.current.dKey.isPressed) input.x += 1f;
        if (Keyboard.current.aKey.isPressed) input.x -= 1f;

        Vector3 forward = Vector3.forward;
        Vector3 right = Vector3.right;
        if (cameraTransform != null)
        {
            forward = cameraTransform.forward;
            forward.y = 0f;
            forward.Normalize();

            right = cameraTransform.right;
            right.y = 0f;
            right.Normalize();
        }

        Vector3 move = (forward * input.y + right * input.x).normalized * walkSpeed;
        float deltaTime = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        move = KeepInsideTerrain(move, deltaTime);

        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;
        verticalVelocity += gravity * deltaTime;

        controller.Move((move + Vector3.up * verticalVelocity) * deltaTime);

        if (move.sqrMagnitude > 0.01f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(move);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, turnSpeed * deltaTime);
        }

        if (HasFallenOff()) Respawn();
    }

    private Vector3 KeepInsideTerrain(Vector3 move, float deltaTime)
    {
        if (terrain == null) return move;

        Vector3 min = terrain.transform.position;
        Vector3 max = min + terrain.terrainData.size;
        Vector3 next = transform.position + move * deltaTime;

        if ((next.x < min.x + edgeMargin && move.x < 0f) || (next.x > max.x - edgeMargin && move.x > 0f))
            move.x = 0f;
        if ((next.z < min.z + edgeMargin && move.z < 0f) || (next.z > max.z - edgeMargin && move.z > 0f))
            move.z = 0f;

        return move;
    }

    private bool HasFallenOff()
    {
        float groundLevel = terrain != null ? terrain.transform.position.y : respawnPosition.y;
        return transform.position.y < groundLevel - fallLimit;
    }

    private void Respawn()
    {
        controller.enabled = false;
        transform.SetPositionAndRotation(respawnPosition, respawnRotation);
        controller.enabled = true;
        verticalVelocity = 0f;
    }
}
