using UnityEngine;
using Photon.Pun;

public class CameraFollow : MonoBehaviour
{
    [Header("Follow Settings")]
    [SerializeField] private Vector3 offset = new Vector3(0, 5, -10);
    [SerializeField] private float smoothSpeed = 5f;
    [SerializeField] private bool lookAtPlayer = true;
    
    [Header("Advanced")]
    [SerializeField] private float retryDelay = 0.5f;
    
    private Transform target;
    private bool targetFound = false;
    
    private void Start()
    {
        // Find the local player
        FindLocalPlayer();
    }
    
    private void FindLocalPlayer()
    {
        PhotonView[] allPhotonViews = FindObjectsOfType<PhotonView>();
        
        foreach (PhotonView pv in allPhotonViews)
        {
            if (pv.IsMine)
            {
                // Check if this PhotonView belongs to a player
                NetworkedPlayerController playerController = pv.GetComponent<NetworkedPlayerController>();
                
                if (playerController != null)
                {
                    target = pv.transform;
                    targetFound = true;
                    Debug.Log($"[CameraFollow] ✅ Found local player: ViewID {pv.ViewID}");
                    return;
                }
            }
        }
        
        // If not found, retry after delay
        if (!targetFound)
        {
            Debug.LogWarning("[CameraFollow] Local player not found yet, retrying...");
            Invoke(nameof(FindLocalPlayer), retryDelay);
        }
    }
    
    private void LateUpdate()
    {
        if (target == null || !targetFound)
            return;
        
        // Calculate desired position
        Vector3 desiredPosition = target.position + offset;
        
        // Smoothly move camera
        Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
        transform.position = smoothedPosition;
        
        // Look at player
        if (lookAtPlayer)
        {
            transform.LookAt(target);
        }
    }
    
    // Call this if player respawns or changes
    public void ResetTarget()
    {
        target = null;
        targetFound = false;
        FindLocalPlayer();
    }
}
