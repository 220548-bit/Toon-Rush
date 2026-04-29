using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Realtime;
using TMPro;
using UnityEngine.UI;
public class RoomListItem : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI roomNameText;   // UPDATED
    public RoomInfo roomInfo;

    public void SetUp(RoomInfo _roomInfo)
    {
        roomInfo = _roomInfo;
        roomNameText.text = roomInfo.Name;
    }

    public void OnClick_JoinRoom()
    {
        Launcher.instance.JoinRoom(roomInfo);
    }
}
