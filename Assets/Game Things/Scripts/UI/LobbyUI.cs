using UnityEngine;
using UnityEngine.UI;
using Photon.Pun;

public class LobbyUI : MonoBehaviour
{
    [SerializeField] public Button createRoomButton;
    [SerializeField] public Button joinRandomButton;
    [SerializeField] public InputField roomNameInput;
    
    private NetworkManager networkManager;
    
    private void Start()
    {
        networkManager = FindObjectOfType<NetworkManager>();
        
        createRoomButton.onClick.AddListener(OnCreateRoom);
        joinRandomButton.onClick.AddListener(OnJoinRandom);
    }
    
    private void OnCreateRoom()
    {
        string roomName = string.IsNullOrEmpty(roomNameInput.text) 
            ? "Room_" + Random.Range(1000, 9999) 
            : roomNameInput.text;
        
        networkManager.CreateRoom(roomName);
    }
    
    private void OnJoinRandom()
    {
        networkManager.JoinRandomRoom();
    }
}
