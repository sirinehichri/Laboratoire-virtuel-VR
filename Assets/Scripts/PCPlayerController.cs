using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

/// <summary>
/// Déplacement PC : ZQSD (AZERTY) ou flèches, clic droit maintenu = regarder avec la souris.
/// Note : l'Input System lit les touches par POSITION physique : wKey = Z sur un clavier AZERTY.
/// </summary>
public class PCPlayerController : MonoBehaviour
{
    [SerializeField] private Camera playerCamera;
    [SerializeField] private float moveSpeed = 3.5f;
    [SerializeField] private float lookSpeed = 150f;

    [Header("Sécurité")]
    [Tooltip("Si le joueur passe sous cette hauteur, il est ramené à son point de départ.")]
    [SerializeField] private float fallResetY = -50f;
    [SerializeField] private bool verboseDiagnostics;

    private float yaw;
    private float pitch;
    private bool rightMouseLook;
    private CharacterController characterController;
    private Vector3 startPosition;
    private bool fallWarned;

    private void Reset()
    {
        playerCamera = GetComponentInChildren<Camera>(true);
    }

    private void Awake()
    {
        // Unity appelle Awake même sur un composant DÉSACTIVÉ. En mode VR, ModeJeu désactive ce script : on ne doit alors rien faire
        // (sinon il coupait le suivi du casque, la locomotion, la navigation du Doctor...).
        if (!enabled) return;

        characterController = GetComponent<CharacterController>();
        startPosition = transform.position;

        if (startPosition.y < fallResetY)
            Debug.LogWarning($"[PCPlayer] Le XR Origin DÉMARRE à une hauteur anormale : Y={startPosition.y}. Vérifie la position dans la scène / le Tracking Origin.");

        if (playerCamera == null)
            playerCamera = FindPlayerCamera();

        DisableTrackedPoseDriver();
        DisablePCConflictingLocomotion(!XRSettings.isDeviceActive);

        if (playerCamera != null)
        {
            yaw = transform.eulerAngles.y;
            pitch = playerCamera.transform.localEulerAngles.x;
            if (pitch > 180f) pitch -= 360f;
        }
    }

    private void Update()
    {
        if (Keyboard.current == null || Mouse.current == null) return;

        if (playerCamera == null)
            playerCamera = FindPlayerCamera();

        HandleFall();
        HandleMovement();
        HandleLook();

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
            SetMouseLook(false);
    }

    private void HandleMovement()
    {
        Vector2 move = Vector2.zero;
        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) move.y += 1f;
        if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) move.y -= 1f;
        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) move.x -= 1f;
        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) move.x += 1f;

        if (move.sqrMagnitude <= 0f) return;

        Vector3 worldMove = (transform.right * move.x + transform.forward * move.y) * moveSpeed * Time.deltaTime;
        worldMove.y = 0f;

        if (characterController != null && characterController.enabled)
            characterController.Move(worldMove);
        else
            transform.position += worldMove;

        if (verboseDiagnostics)
            Debug.Log($"[PCPlayer] position={transform.position}");
    }

    private void HandleLook()
    {
        if (Mouse.current.rightButton.wasPressedThisFrame) SetMouseLook(true);
        else if (Mouse.current.rightButton.wasReleasedThisFrame) SetMouseLook(false);

        if (!rightMouseLook || playerCamera == null) return;

        Vector2 delta = Mouse.current.delta.ReadValue();
        yaw += delta.x * lookSpeed * 0.01f;
        pitch -= delta.y * lookSpeed * 0.01f;
        pitch = Mathf.Clamp(pitch, -85f, 85f);

        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        playerCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    private void SetMouseLook(bool active)
    {
        rightMouseLook = active;
        Cursor.lockState = active ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !active;
    }

    private void HandleFall()
    {
        if (startPosition.y < fallResetY) return;
        if (transform.position.y >= fallResetY) return;

        if (!fallWarned)
        {
            Debug.LogWarning($"[PCPlayer] Chute détectée (Y={transform.position.y}) : retour au point de départ {startPosition}. " +
                             "Cause probable : pas de collider au sol, gravité XRI active ou CharacterController mal réglé.");
            fallWarned = true;
        }

        if (characterController != null && characterController.enabled)
        {
            characterController.enabled = false;
            transform.position = startPosition;
            characterController.enabled = true;
        }
        else
        {
            transform.position = startPosition;
        }
    }

    private Camera FindPlayerCamera()
    {
        foreach (var camera in GetComponentsInChildren<Camera>(true))
        {
            if (camera.gameObject.name == "Main Camera" || camera.CompareTag("MainCamera"))
                return camera;
        }

        foreach (var camera in GetComponentsInChildren<Camera>(true))
        {
            if (camera.gameObject.name != "MicroscopeRenderCamera")
                return camera;
        }

        return null;
    }

    private void DisableTrackedPoseDriver()
    {
        foreach (var component in GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (component != null && component.GetType().Name == "TrackedPoseDriver")
                component.enabled = false;
        }
    }

    private void DisablePCConflictingLocomotion(bool pcMode)
    {
        if (!pcMode) return;

        foreach (var component in GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (component == null) continue;

            string typeName = component.GetType().Name;
            if (typeName == "ContinuousMoveProvider" ||
                typeName == "DynamicMoveProvider" ||
                typeName == "GravityProvider" ||
                typeName == "SnapTurnProvider" ||
                typeName == "ContinuousTurnProvider")
            {
                component.enabled = false;
            }
        }
    }

#if UNITY_EDITOR
    public void ConfigureFromEditor(Camera camera)
    {
        playerCamera = camera;
    }
#endif
}
