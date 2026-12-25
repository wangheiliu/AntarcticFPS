using System;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UIElements;
using Player.PlayerData;
using Game.GUI.CoreFeatures;

public class NametagInputScript : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private PanelRenderer renderer;
    #region UI Element Variables
    private VisualElement root;
    private TextField input;
    private VisualElement inputStyles;
    private Button submitButton;
    private Label promptWarning;

    private int currVersion = -1;
    #endregion

    #region Metadata
    private readonly string pattern = @"^[a-zA-Z0-9]{3,15}$";
    #endregion

    private event Func<Awaitable<PlayerData>> RequestData;
    private PlayerData data;
    public event Action<string> SendUsername;
    async Awaitable Start()
    {
        try
        {
            data = await RequestData?.Invoke();
            if (data.hasSetUserName && !string.IsNullOrWhiteSpace(data.username))
            {
                renderer.enabled = false;
                SendUsername?.Invoke(data.username); // use a temporary global variable when registering in NamtagScript and use a bool variable to set the nametag to the Player's head
                Debug.Log($"Sent player username: {data.username}");
                return;
            }
            else
            {
                renderer.enabled = true;
            }
        }
        catch (Exception e)
        {
            throw new Exception($"Error loading Player Data. Error msg: {e}");
        }
    }


    #region Register Events
    void OnEnable()
    {
        RequestData += CurrentPlayerData.RequestData;
        renderer.RegisterUIReloadCallback(OnGUIChanged);
    }

    void OnDisable()
    {
        RequestData -= CurrentPlayerData.RequestData;
        renderer.UnregisterUIReloadCallback(OnGUIChanged);

        input?.UnregisterAllRemovableCallbacks();
        submitButton?.UnregisterAllRemovableCallbacks();
    }
    #endregion

    void OnValidate()
    {

    }

    async void OnGUIChanged(PanelRenderer _renderer, VisualElement _root, int version)
    {
        if (currVersion == version) return;
        currVersion = version;
        root = _root;
        submitButton = root.Q<Button>("submit-button");
        input = root.Q<TextField>();
        inputStyles = input.Q<VisualElement>();
        promptWarning = root.Q<Label>("error-message");

        input.RegisterValueChangedCallback(OnInputfieldChanged);
        submitButton.RegisterCallback<ClickEvent>(OnSubmitUsername);

        try
        {
            data = await RequestData?.Invoke();
            if (data.hasSetUserName && !string.IsNullOrWhiteSpace(data.username))
            {
                renderer.enabled = false;
                SendUsername?.Invoke(data.username); // use a temporary global variable when registering in NamtagScript and use a bool variable to set the nametag to the Player's head
                Debug.Log($"Sent player username: {data.username}");
                return;
            }
            else
            {
                renderer.enabled = true;
            }
        }
        catch (Exception e)
        {
            throw new Exception($"Error loading Player Data. Error msg: {e}");
        }
    }

    #region UI Events
    private void OnInputfieldChanged(ChangeEvent<string> evt)
    {
        bool isValid = Regex.IsMatch(evt.newValue, pattern);
        promptWarning?.SetText(ReturnValidityText(isValid));
        if (!isValid)
        {
            UIUtils.ChangeBorderColors(inputStyles, Color.red);
            promptWarning.style.color = Color.red;
            return;
        }
        else
        {
            UIUtils.ChangeBorderColors(inputStyles, Color.white);
            promptWarning.style.color = Color.white;
            return;
        }
    }

    private async void OnSubmitUsername(ClickEvent evt)
    {
        Debug.Log("Clicked Submit button");
        if (!string.IsNullOrWhiteSpace(input.text) && Regex.IsMatch(input.text, pattern))
        {
            if (data != null)
            {
                data.username = input.text;
                data.hasSetUserName = true;
                CurrentPlayerData.Data = data;
                try
                {
                    await CurrentPlayerData.Save();
                }
                catch (Exception e)
                {
                    throw new Exception($"Failed to save username. Error Message: {e}");
                }
            }
            SendUsername?.Invoke(input.text);
            renderer.enabled = false;

        }
    }
    #endregion


    #region Helper Functions
    private string ReturnValidityText(bool isValid)
    {
        if (isValid)
        {
            return "Welcome! Please enter your username to start playing!";
        }
        else
        {
            return "Username should be 3-25 characters long, should not contain any unique symbols, and no spaces";
        }
    }
    #endregion
}
