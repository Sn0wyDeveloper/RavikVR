using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Photon.Pun;
using Photon.Realtime;
using Photon.VR;

public class GorillaTerminal : MonoBehaviourPunCallbacks
{
    public static GorillaTerminal instance;
    [System.Serializable]
    public class stringStuff
    {
    	public Text mainScreenText;
    	public Text tabText;
	public string typedName;
   	public string roomToJoin;
    }
    public stringStuff stringConfig;
    [System.Serializable]
    public class buttStuff
    {
    	public AudioSource keySound;
    	public Material pressed;
    	public Material unpressed;
    }
    public buttStuff buttonConfig;
    //	PRIVATE BULLSHIT
    private float redValue;
    private float greenValue;
    private float blueValue;
    private int colorValue;
    private string redString = "0";
    private string greenString = "0";
    private string blueString = "0";

    public enum ComputerState
    {
        Welcome = 0,
        Room = 1,
        Name = 2,
        Color = 3,
        Credits = 4
    }
    public ComputerState currentState;

    private void Awake()
    {
        instance = this;
        if (string.IsNullOrEmpty(PhotonNetwork.LocalPlayer.NickName))
        {
	int okipullup = Random.Range(1000, 9999);
	string defaultUser = $"Ravling{okipullup}";
	PhotonVRManager.SetUsername(defaultUser);
        }
        redValue = PlayerPrefs.GetFloat("RedValue", redValue);
        greenValue = PlayerPrefs.GetFloat("GreenValue", greenValue);
        blueValue = PlayerPrefs.GetFloat("BlueValue", blueValue);
    }

    private void Start()
    {
        currentState = ComputerState.Welcome;
        UpdateMainScreen();
    }

    public override void OnJoinedRoom() => UpdateMainScreen();

    public void PressedButton(GorillaComputerKey clickedKey)
    {
        switch (currentState)
        {
            case ComputerState.Welcome:
                WelcomeState(clickedKey);
                break;
            case ComputerState.Room:
                RoomState(clickedKey);
                break;
            case ComputerState.Name:
                NameState(clickedKey);
                break;
            case ComputerState.Color:
                ColorState(clickedKey);
                break;
            case ComputerState.Credits:
                CreditsState(clickedKey);
                break;
        }
        UpdateMainScreen();
        if (buttonConfig.keySound != null)
            buttonConfig.keySound.Play();
    }

    private void UpdateMainScreen()
    {
        switch (currentState)
        {
            case ComputerState.Welcome:
                stringConfig.mainScreenText.text = "RAVIK TERMINAL\n----------------------------------\nPRESS ANY KEY TO GET STARTED!";
                break;
            case ComputerState.Room:
                stringConfig.mainScreenText.text = $"USE THE KEYBOARD TO TYPE IN A ROOM TO JOIN\nCURRENT ROOM: {(PhotonNetwork.CurrentRoom != null ? PhotonNetwork.CurrentRoom.Name : "NONE")}\nROOM TO JOIN: {stringConfig.roomToJoin}";
                stringConfig.tabText.text = "ROOM <-\nPLAYER\nCOLOR\nCREDITS";
                break;
            case ComputerState.Name:
                stringConfig.mainScreenText.text = $"USE THE KEYBOARD TO TYPE IN A NAME\nCURRENT NAME: {PhotonNetwork.LocalPlayer.NickName} \nTYPED NAME: {stringConfig.typedName}";
                stringConfig.tabText.text = "ROOM\nPLAYER<-\nCOLOR\nCREDITS";
                break;
            case ComputerState.Color:
                stringConfig.mainScreenText.text = $"USE THE KEYS 1-9 TO CHANGE YOUR COLOR\nRED: {redString}\nGREEN: {greenString}\nBLUE: {blueString}";
                stringConfig.tabText.text = "ROOM\nPLAYER\nCOLOR<-\nCREDITS";
                break;
            case ComputerState.Credits:
                stringConfig.mainScreenText.text = $"NARVIK - GAME IDEA, SN0WYDEV - SETTING PROJECT UP, SIZZLEGT - CONCEPTS, ROASTY- TERMINAL";
                stringConfig.tabText.text = "ROOM\nPLAYER\nCOLOR\nCREDITS<-";
                break;
        }
    }

    private void WelcomeState(GorillaComputerKey clickedKey) => SwitchToRoom();

    private void RoomState(GorillaComputerKey clickedKey)
    {
        switch (clickedKey.character)
        {
            case "up":
                SwitchToCredits();
                break;
            case "down":
                SwitchToName();
                break;
            case "backspace":
                if (!string.IsNullOrEmpty(stringConfig.roomToJoin)) stringConfig.roomToJoin = stringConfig.roomToJoin.Substring(0, stringConfig.roomToJoin.Length - 1);
                break;
            case "enter":
                if (!string.IsNullOrEmpty(stringConfig.roomToJoin))
                {
                    if (PhotonNetwork.IsConnectedAndReady) PhotonVRManager.JoinPrivateRoom(stringConfig.roomToJoin);
		    }
                break;
            case "option1":
                if (PhotonNetwork.InRoom) PhotonNetwork.LeaveRoom();
                break;
            default:
                if (stringConfig.roomToJoin != null && stringConfig.roomToJoin.Length < 12 && clickedKey.character.Length == 1) stringConfig.roomToJoin += clickedKey.character;
                break;
        }
    }

    private void NameState(GorillaComputerKey clickedKey)
    {
        switch (clickedKey.character)
        {
            case "up":
                SwitchToRoom();
                break;
            case "down":
                SwitchToColor();
                break;
            case "backspace":
                if (!string.IsNullOrEmpty(stringConfig.typedName))
                    stringConfig.typedName = stringConfig.typedName.Substring(0, stringConfig.typedName.Length - 1);
                break;
            case "enter":
                if (!string.IsNullOrEmpty(stringConfig.typedName))
                {
                    PhotonVRManager.SetUsername(stringConfig.typedName);
                    stringConfig.typedName = "";
                }
                break;
            default:
                if (stringConfig.typedName != null && stringConfig.typedName.Length < 12 && clickedKey.character.Length == 1)
                    stringConfig.typedName += clickedKey.character;
                break;
        }
    }

    private void ColorState(GorillaComputerKey clickedKey)
    {
        if (int.TryParse(clickedKey.character, out var result))
        {
            switch (colorValue)
            {
                case 0:
                    redString = result.ToString();
                    break;
                case 1:
                    greenString = result.ToString();
                    break;
                case 2:
                    blueString = result.ToString();
                    break;
            }
            if (int.TryParse(redString, out var r))
                redValue = (float)r / 9f;
            if (int.TryParse(greenString, out var g))
                greenValue = (float)g / 9f;
            if (int.TryParse(blueString, out var b))
                blueValue = (float)b / 9f;

        Color finalColor = new Color(redValue, greenValue, blueValue, 1);
        PlayerPrefs.SetFloat("RedValue", redValue);
        PlayerPrefs.SetFloat("GreenValue", greenValue);
        PlayerPrefs.SetFloat("BlueValue", blueValue);
        PhotonVRManager.SetColour(finalColor);
        }
        else
        {
            switch (clickedKey.character)
            {
                case "up":
                    SwitchToName();
                    break;
                case "down":
                    SwitchToCredits();
                    break;
                case "option1":
                    colorValue = 0;
                    break;
                case "option2":
                    colorValue = 1;
                    break;
                case "option3":
                    colorValue = 2;
                    break;
            }
        }
    }

    private void CreditsState(GorillaComputerKey clickedKey)
    {
        switch (clickedKey.character)
        {
            case "up":
                SwitchToColor();
                break;
            case "down":
                SwitchToRoom();
                break;
        }
    }

    private void SwitchToRoom()
    {
        currentState = ComputerState.Room;
        UpdateMainScreen();
    }

    private void SwitchToName()
    {
        currentState = ComputerState.Name;
        UpdateMainScreen();
    }

    private void SwitchToColor()
    {
        currentState = ComputerState.Color;
        redString = Mathf.Floor(redValue * 9f).ToString("F0");
        greenString = Mathf.Floor(greenValue * 9f).ToString("F0");
        blueString = Mathf.Floor(blueValue * 9f).ToString("F0");
        UpdateMainScreen();
    }

    private void SwitchToCredits()
    {
        currentState = ComputerState.Credits;
        UpdateMainScreen();
    }
}