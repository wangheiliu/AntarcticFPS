using System;
using Game.ScriptableObjects.Shop;
using NUnit.Framework;
using Unity.Properties;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

public interface IProximityPromptTriggerable
{
    public void OnProximityPromptTrigger();
    public void OnProximityPromptRelease();
    public void OnProximityPromptHold();
}

[RequireComponent(typeof(PanelRenderer))]
public class ProximityPrompt : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private PanelRenderer document;
    [Header("Players")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private GameObject character;
    [SerializeField] private IProximityPromptTriggerable triggerableScript;
    private int excludeMasks;

    [Header("Prompt Settings")]
    [SerializeField, DontCreateProperty] private string title = "Interact";
    [CreateProperty] public string Title
    {
        get => title;
        set
        {
            if (title == value) return;
            title = value;
            titleBinding?.MarkDirty();
        }
    }
    [SerializeField, DontCreateProperty] private string subtitle = "";

    [CreateProperty] public string Subtitle
    {
        get => subtitle;
        set
        {
            if (subtitle == value) return;
            subtitle = value;
            subtitleBinding?.MarkDirty();
        }
    }
    [SerializeField, DontCreateProperty] private Key key = Key.E;
    [CreateProperty] public Key Key
    {
        get => key;
        set
        {
            if (key == value) return;
            key = value;
            keyBinding?.MarkDirty();
        }
    }
    [SerializeField] private float visibilityDistance = 10f;
    [SerializeField] private float maxHeldTime = 3f;

    private float wasHeldFor = 0f;
    private float WasHeldFor
    {
        get => wasHeldFor;
        set
        {
            if (wasHeldFor == value) return;
            wasHeldFor = value;
            if (promptProgress == null) return;
            float progress = wasHeldFor / maxHeldTime;
            promptProgress.style.height = Length.Percent(progress * 100f);
            CalculateBorderRadius(progress);
        }
    }
    private bool isPromptHeld = false;

    #region UI Variables
    private VisualElement root;
    private Label prompt;
    private VisualElement promptProgress;

    private Label promptTitle;
    private Label promptSubTitle;

    private int currVersion = -1;

    private readonly DataBinding titleBinding = new()
    {
        dataSourcePath = new(nameof(Title)),
        bindingMode = BindingMode.ToTarget
    };

    private readonly DataBinding subtitleBinding = new()
    {
        dataSourcePath = new(nameof(Subtitle)),
        bindingMode = BindingMode.ToTarget
    };

    private readonly DataBinding keyBinding = new()
    {
        dataSourcePath = new(nameof(Key)),
        bindingMode = BindingMode.ToTarget
    };
    #endregion

    #pragma warning disable 0067
    public event Action OnPromptTrigger;
    public event Action OnPromptRelease;
    public event Action OnPromptHold;
    #pragma warning restore 0067
    public event Action<bool> OnPromptEnable;
    public event Action<string, string> OnPromptTextChanged;

    void Awake()
    {
        excludeMasks = LayerMask.GetMask("Player");
    }
    void OnEnable()
    {
        document.RegisterUIReloadCallback(OnUIRefresh);
        OnPromptEnable += PromptVisibility;
        OnPromptTextChanged += ChangePromptText;
    }

    void OnDisable()
    {
        document.UnregisterUIReloadCallback(OnUIRefresh);
        OnPromptEnable -= PromptVisibility;
        OnPromptTextChanged -= ChangePromptText;
    }

    void OnUIRefresh(Renderer renderer, VisualElement _root, int version)
    {
        if (currVersion == version) return;
        currVersion = version;

        root = _root;
        root.dataSource = this;
        prompt = root.Q<Label>(className: "prompt-box");
        promptProgress = prompt.Q<VisualElement>(className: "prompt-progress");

        promptTitle = root.Q<Label>(className: "prompt-title");
        promptTitle.SetBinding(nameof(Label.text), titleBinding);
        //promptTitle.SetText(Title);
        promptSubTitle = root.Q<Label>(className: "prompt-subtitle");
        promptSubTitle.SetBinding(nameof(Label.text), subtitleBinding);

        prompt.SetBinding(nameof(Label.text), keyBinding);
        //promptSubTitle.SetText(subtitle);
    }

    void OnValidate()
    {
        prompt?.SetText(Enum.GetName(typeof(Key), key));
        promptTitle?.SetText(title);
        promptSubTitle?.SetText(subtitle);
    }

    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {
        FacePromptBox();

        if (root != null)
        {
            if (CalculateDistance() && IsCameraFacingPrompt())
            {
                root.style.display = DisplayStyle.Flex;
            }
            else
            {
                root.style.display = DisplayStyle.None;
            }
        }

        if (Keyboard.current != null)
        {
            if (Keyboard.current[key].isPressed && CalculateDistance() && document.enabled == true && IsCameraFacingPrompt())
            {
                if (maxHeldTime == 0f)
                {
                    OnPromptTrigger?.Invoke();
                    return;
                }
                WasHeldFor += Time.deltaTime;
                isPromptHeld = true;
            } else
            {
                isPromptHeld = false;
                WasHeldFor = 0f;
            }

            if (wasHeldFor >= maxHeldTime && maxHeldTime > 0f)
            {
                WasHeldFor = 0f;
                OnPromptTrigger?.Invoke();
                // do logic here
            }

            if (Keyboard.current[key].wasReleasedThisFrame || !CalculateDistance())
            {
                WasHeldFor = 0f;
            }

        }
    }

    private void FacePromptBox()
    {

        if (playerCamera == null) return;
        if (root == null) return;

        transform.rotation = Quaternion.LookRotation(playerCamera.transform.forward);
        root.style.display = DisplayStyle.Flex;
        /* if (Physics.Raycast(origin: transform.position, 
            direction: character.transform.position, 
            maxDistance: visibilityDistance, 
            layerMask: LayerMask.GetMask("Player"),
            hitInfo: out RaycastHit hit))
        {
            root.style.display = DisplayStyle.Flex;   
        } else
        {
            root.style.display = DisplayStyle.None;
        } */
    }

    private void CalculateBorderRadius(float progress)
    {
        if (promptProgress == null) return;
        if (prompt == null) return;
        if (!isPromptHeld) return;
        progress = Mathf.Clamp01(progress);

        float width = prompt.resolvedStyle.width;
        float height = prompt.resolvedStyle.height;

        if (float.IsNaN(width) || float.IsNaN(height)) return;

        float targetRadius = Mathf.Max(0, 10f);
        float progressWidth = Mathf.Max(0f, width * progress);
        float maxFilledHeight = Mathf.Max(0f, height);


        float maxSafeRadius = Mathf.Min(progressWidth, maxFilledHeight) * 0.75f;
        float safeRadius = Mathf.Min(targetRadius, maxSafeRadius);
        
        promptProgress.style.height = Length.Percent(progress * 100f);
        promptProgress.style.borderTopLeftRadius = safeRadius;
        promptProgress.style.borderTopRightRadius = safeRadius;
        promptProgress.style.borderBottomLeftRadius = safeRadius;
        promptProgress.style.borderBottomRightRadius = safeRadius;
    }

    private bool CalculateDistance()
    {
        Vector3 distance = character.transform.position - transform.position;
        float magnitude = distance.sqrMagnitude;

        if (magnitude < (visibilityDistance * visibilityDistance))
        {
            return true;
        }
        else
        {
            return false;
        }
    }

    private bool IsCameraFacingPrompt()
    {
        Vector3 viewPos = playerCamera.WorldToViewportPoint(document.transform.position);

        bool isInBounds = viewPos.x >= 0 && viewPos.x <= 1 && viewPos.y >= 0 && viewPos.y <= 1 && viewPos.z > 0;
        if (!isInBounds) return false;

        if (Physics.Linecast(playerCamera.transform.position, document.bounds.center, out RaycastHit hit))
        {
            if (hit.transform == document.transform)
            {
                return true;
            }
            return false;
        }

        return true;
    }

    private void PromptVisibility(bool setting)
    {
        document.enabled = setting;
    }

    public void EnablePrompt(bool setting)
    {
        OnPromptEnable?.Invoke(setting);
    }

    private void ChangePromptText(string title, string subtitle)
    {
        if (title != null)
        {
            Title = title;
        }

        if (subtitle != null)
        {
            Subtitle = subtitle;
        }
    }

    public void ChangePromptTextEvent(string title, string subtitle)
    {
        OnPromptTextChanged?.Invoke(title, subtitle);
        ChangePromptText(title, subtitle);
    }
}
