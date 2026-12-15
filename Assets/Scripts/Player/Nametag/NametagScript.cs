using UnityEngine;
using UnityEngine.UIElements;
using System;
using System.Text.RegularExpressions;
using Unity.VisualScripting;
using UnityEngine.Rendering;
using Unity.Multiplayer.PlayMode;
using Player.PlayerData;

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

    private VisualElement nameVisualRoot;
    private VisualElement nameInputRoot;
    private Button submitButton;
    private TextField usernameInputField;
    private Label errorMessageText;
    private bool isValidUsername;
    private bool isUIReady = false;
    private int currVersion = -1;
    private readonly string pattern = @"^[a-zA-Z0-9]{3,15}$";
    private event Func<Awaitable<PlayerData>> RequestData;

    void OnEnable()
    {
        // set the username and last username to be the player's preferred username if possible
        RequestData += CurrentPlayerData.RequestData;
        nameUI.RegisterUIReloadCallback(OnUIRefresh);
        UIInputDocument.RegisterUIReloadCallback(OnUIRefresh);
    }

    async void OnUIRefresh(PanelRenderer renderer, VisualElement _root, int version)
    {
        if (currVersion == version)
        {
            return;
        }
        currVersion = version;
        nameInputRoot = _root;
        nameVisualRoot = _root;

        nameElement = nameVisualRoot.Q<TextElement>("username-text");
        submitButton = nameInputRoot.Q<Button>("submit-button");
        usernameInputField = nameInputRoot.Q<TextField>("username-input");
        errorMessageText = nameInputRoot.Q<Label>("error-message");
        submitButton?.RegisterCallback<ClickEvent>(OnSubmit);
        usernameInputField?.RegisterValueChangedCallback(CheckUsername);

        GeneralPlayerDataManager.OnUsernameChanged += SetUsernameDisplay;

        try
        {
            PlayerData tmp = await RequestData?.Invoke();
            if (tmp != null)
            {
                if (!tmp.hasSetUserName)
                {
                    if (nameInputRoot == null) return;
                    if (nameElement == null) return;
                    nameInputRoot.style.display = DisplayStyle.Flex;
                }
            } else
            {
                Debug.LogWarning("Failed to load player data");
            }
        } catch (Exception e)
        {
            Debug.LogException(e);
        }



        if (isUIReady)
        {
            SetUsernameDisplay();
        }
    }

    async void Start()
    {
        PlayerData tmp = await CurrentPlayerData.LoadDataAsync();
        if (tmp != null)
        {
            if (string.IsNullOrWhiteSpace(tmp.username))
            {
                Debug.LogWarning("User's username is empty");
                UIInputDocument.enabled = true;
                CurrentPlayerData.Data.hasSetUserName = false;
                await CurrentPlayerData.Save();
                return;
            }
            if (tmp.hasSetUserName)
            {
                Debug.Log("Player has set username");
                if (nameInputRoot != null)
                {
                    UIInputDocument.enabled = false;
                }

                if (nameElement != null)
                {
                    nameElement.text = CurrentPlayerData.Data.username;
                }

            }
            else
            {
                Debug.LogWarning("Username not found. Prompting user");
                UIInputDocument.enabled = true;
            }
        }
        else
        {
            Debug.LogWarning("Data not found nor loaded in yet");
        }
    }

    void OnValidate()
    {
        if (nameElement == null)
        {
            return;
        }

        if (!Regex.IsMatch(_username, pattern))
        {
            return;
        }
        nameElement.text = _username;
    }

    private async void OnSubmit(ClickEvent evt)
    {
        if (!isValidUsername)
        {
            return;
        }
        Username = usernameInputField.text;

        if (GeneralPlayerDataManager.Username != null)
        {
            GeneralPlayerDataManager.Username = Username;
            CurrentPlayerData.Data.hasSetUserName = true;
            await CurrentPlayerData.Save();
            UIInputDocument.enabled = false;
        }
    }

    private void CheckUsername(ChangeEvent<string> evt)
    {
        if (!Regex.IsMatch(evt.newValue, pattern))
        {
            isValidUsername = false;
            ChangeBorderColors(usernameInputField.Q<VisualElement>("unity-text-input"), Color.red);
            errorMessageText.style.color = Color.red;
            errorMessageText.text = "Username should be 3-25 characters long, should not contain any unique symbols, and no spaces";
        }
        else
        {
            isValidUsername = true;
            ChangeBorderColors(usernameInputField.Q<VisualElement>("unity-text-input"), Color.white);
            errorMessageText.style.color = Color.white;
            errorMessageText.text = "Welcome! Please enter your username to start playing!";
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

    private void ChangeBorderColors(VisualElement element, Color color)
    {
        element.style.borderBottomColor = color;
        element.style.borderTopColor = color;
        element.style.borderLeftColor = color;
        element.style.borderRightColor = color;
    }

    #endregion

    void OnDisable()
    {
        GeneralPlayerDataManager.OnUsernameChanged -= SetUsernameDisplay;
        submitButton?.UnregisterCallback<ClickEvent>(OnSubmit);
        usernameInputField?.UnregisterValueChangedCallback(CheckUsername);

        nameUI.UnregisterUIReloadCallback(OnUIRefresh);
        UIInputDocument.UnregisterUIReloadCallback(OnUIRefresh);
    }
}
