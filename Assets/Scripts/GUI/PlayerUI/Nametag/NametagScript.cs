using UnityEngine;
using UnityEngine.UIElements;
using System;
using System.Text.RegularExpressions;
using Unity.VisualScripting;
using UnityEngine.Rendering;
using Unity.Multiplayer.PlayMode;
using Player.PlayerData;
using Game.GUI.CoreFeatures;

public class NametagScript : MonoBehaviour
{
    public string _username = "GuestPenguin";
    public string Username
    {
        get
        {
            return _username;
        }
        set
        {
            if (!Regex.IsMatch(value, pattern))
            {
                return;
            }
            _username = value;
            if (nameElement == null) return;
            nameElement.text = _username;
        }
    }
    [SerializeField] private PanelRenderer nameUI;
    private TextElement nameElement;
    [SerializeField] private PanelRenderer UIInputDocument;
    [SerializeField] private NametagInputScript source;

    private VisualElement nameVisualRoot;
    private bool isUIReady = false;
    private int currVersion = -1;
    private readonly string pattern = @"^[a-zA-Z0-9]{3,15}$";
    private event Func<Awaitable<PlayerData>> RequestData;

    void OnEnable()
    {
        // set the username and last username to be the player's preferred username if possible
        RequestData += CurrentPlayerData.RequestData;
        if (source != null)
        {
            source.SendUsername += OnUserNameRecieve;
        }
        nameUI.RegisterUIReloadCallback(OnUIRefresh);
    }

    async void OnUIRefresh(PanelRenderer renderer, VisualElement _root, int version)
    {
        if (currVersion == version)
        {
            return;
        }
        currVersion = version;
        nameVisualRoot = _root;

        nameElement = nameVisualRoot.Q<TextElement>("username-text");
        Debug.Log("Set nametag");
        GeneralPlayerDataManager.OnUsernameChanged += SetUsernameDisplay;
        if (isUIReady)
        {
            SetUsernameDisplay();
        }
    }
    #region UI Display
    private void SetUsernameDisplay()
    {
        if (nameElement == null)
        {
            isUIReady = true;
            return;
        }
        isUIReady = false;
        nameElement.text = GeneralPlayerDataManager.Username;
    }

    private void OnUserNameRecieve(string newUsername)
    {
        Username = newUsername;
        if (nameElement == null)
        {
            isUIReady = true;
            return;
        }

        isUIReady = false;
        nameElement.text = Username;
    }

    #endregion

    void OnDisable()
    {
        GeneralPlayerDataManager.OnUsernameChanged -= SetUsernameDisplay;
        if (source != null)
        {
            source.SendUsername -= OnUserNameRecieve;
        }

        nameUI.UnregisterUIReloadCallback(OnUIRefresh);
    }
}
