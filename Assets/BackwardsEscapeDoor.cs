using UnityEngine;
using Unity.XR.CoreUtils;
using UnityEngine.SceneManagement;

public class BackwardsEscapeDoor : MonoBehaviour
{
    [SerializeField] private float requiredBackwardAngle = 135f;
    [SerializeField] private float minimumBackwardSpeed = 0.5f;
    [SerializeField] private float detectionRange = 3f;

    [Header("Room Switching")]
    [SerializeField] private RoomSwitchType switchType = RoomSwitchType.GameObjectToggle;
    [SerializeField] private string nextSceneName = "NextRoom"; // For scene switching
    [SerializeField] private GameObject nextRoom; // Room to show (currentRoom field removed)
    [SerializeField] private Transform playerTeleportPosition; // Where to move player in new room

    public enum RoomSwitchType
    {
        GameObjectToggle,  // Show/hide room GameObjects
        SceneLoad,         // Load a new scene
        PlayerTeleport     // Move player to new position
    }

    private Transform playerTransform;
    private Vector3 lastPlayerPosition;
    private Collider doorCollider;
    private bool doorOpen = false;

    void Start()
    {
        // For XR Interaction Toolkit, look for XR Origin
        var xrOrigin = FindObjectOfType<Unity.XR.CoreUtils.XROrigin>();
        if (xrOrigin != null)
        {
            playerTransform = xrOrigin.Camera.transform;
        }
        else
        {
            // Fallback methods
            if (Camera.main != null)
                playerTransform = Camera.main.transform;
            else
                playerTransform = FindObjectOfType<Camera>().transform;
        }

        if (playerTransform == null)
        {
            Debug.LogError("Could not find player camera!");
            return;
        }

        doorCollider = GetComponent<Collider>();
        doorCollider.isTrigger = false; // Start as solid wall

        lastPlayerPosition = playerTransform.position;
        Debug.Log("BackwardsEscapeDoor initialized with player: " + playerTransform.name);
    }

    void Update()
    {
        if (playerTransform == null) return;

        float distanceToPlayer = Vector3.Distance(transform.position, playerTransform.position);

        if (distanceToPlayer <= detectionRange)
        {
            bool facingBackwards = IsPlayerFacingBackwards();
            bool movingBackwards = IsPlayerMovingBackwards();

            Debug.Log($"Distance: {distanceToPlayer:F2}, Facing backwards: {facingBackwards}, Moving backwards: {movingBackwards}");

            if (facingBackwards && movingBackwards && !doorOpen)
            {
                OpenDoor();
            }
            else if ((!facingBackwards || !movingBackwards) && doorOpen)
            {
                CloseDoor();
            }
        }
        else if (doorOpen)
        {
            CloseDoor(); // Close door when player moves away
        }

        // Update last position for next frame
        lastPlayerPosition = playerTransform.position;
    }

    bool IsPlayerFacingBackwards()
    {
        // Direction FROM door TO player
        Vector3 doorToPlayer = (playerTransform.position - transform.position).normalized;
        // Direction player is facing
        Vector3 playerForward = playerTransform.forward;

        // If player is facing AWAY from the door, the dot product should be positive
        // (player forward and door-to-player vectors point in similar directions)
        float dot = Vector3.Dot(doorToPlayer, playerForward);

        Debug.Log($"Door-to-Player dot product: {dot:F3} (need > 0.3 for backwards)");

        // Positive dot means facing away from door (backwards)
        return dot > 0.3f; // Adjust this threshold as needed (0.3 = ~70° cone)
    }

    bool IsPlayerMovingBackwards()
    {
        Vector3 currentPosition = playerTransform.position;
        Vector3 movementDirection = (currentPosition - lastPlayerPosition);

        // Only check if player is actually moving
        if (movementDirection.magnitude < 0.01f)
        {
            return false; // Not moving enough
        }

        movementDirection = movementDirection.normalized;
        Vector3 playerForward = playerTransform.forward;

        float dot = Vector3.Dot(movementDirection, playerForward);

        return dot < -0.3f; // Negative means moving backwards relative to facing direction
    }

    void OpenDoor()
    {
        doorOpen = true;
        doorCollider.isTrigger = true; // Allow passage
        Debug.Log("DOOR OPENED - Player can pass through!");

        // Switch rooms when door opens
        SwitchToNextRoom();
    }

    void SwitchToNextRoom()
    {
        Debug.Log("Switching to next room!");

        switch (switchType)
        {
            case RoomSwitchType.GameObjectToggle:
                ToggleRooms();
                break;

            case RoomSwitchType.SceneLoad:
                LoadNextScene();
                break;

            case RoomSwitchType.PlayerTeleport:
                TeleportPlayer();
                break;
        }
    }

    void ToggleRooms()
    {
        // Only activate the next room, don't deactivate current room
        if (nextRoom != null)
        {
            nextRoom.SetActive(true);
            Debug.Log("Next room opened!");
        }
        else
        {
            Debug.LogError("Next room not assigned!");
        }
    }

    void LoadNextScene()
    {
        if (!string.IsNullOrEmpty(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
        }
        else
        {
            Debug.LogError("Next scene name not set!");
        }
    }

    void TeleportPlayer()
    {
        if (playerTeleportPosition != null && playerTransform != null)
        {
            // For XR, we need to move the XR Origin, not just the camera
            var xrOrigin = playerTransform.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>();
            if (xrOrigin != null)
            {
                xrOrigin.transform.position = playerTeleportPosition.position;
                xrOrigin.transform.rotation = playerTeleportPosition.rotation;
            }
            else
            {
                // Fallback for non-XR
                playerTransform.position = playerTeleportPosition.position;
                playerTransform.rotation = playerTeleportPosition.rotation;
            }

            Debug.Log("Player teleported!");
        }
        else
        {
            Debug.LogError("Player teleport position not set!");
        }
    }

    void CloseDoor()
    {
        doorOpen = false;
        doorCollider.isTrigger = false; // Block passage
        Debug.Log("Door closed - Player blocked");
    }

    // Optional: Show detection range in Scene view
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
    }
}