using System;
using Unity.Properties;
using UnityEngine;
using UnityEngine.UIElements;
using Game.ScriptableObjects.EnemyData;

public class BasicEnemyHealth : HUDScript
{
    [Header("Data")]
    [SerializeField] private PanelRenderer renderer;
    [SerializeField] private BasicEnemyData _basicEnemyData;

    private BasicEnemyData EnemyData
    {
        get => _basicEnemyData;
        set
        {
            if (_basicEnemyData == value) return;
            _basicEnemyData = value;

            if (value == null) return;
            if (root != null)
            {
                root.dataSource = value;
            }
            if (healthBar != null)
            {
                healthBar.highValue = value.maxHP;
            } else
            {
                isHealthBarDelayed = true;
            }
        }
    }

    #region UI Variables
    private int currVer = -1;
    private VisualElement root;
    private ProgressBar healthBar;

    private DataBinding healthBinding = new()
    {
        dataSourcePath = new(nameof(Health)),
        bindingMode = BindingMode.ToTarget
    };
    #endregion
    [CreateProperty]
    public override float Health
    {
        get => health;
        set
        {
            float prevValue = health;
            if (health == value) return;
            health = value;
            healthBinding?.MarkDirty();
            if (healthBar != null)
            {
                health = Mathf.Clamp(value, healthBar.lowValue, healthBar.highValue);
                healthBar.value = value;
            }
        }
    }

    private bool isHealthBarDelayed = false;

    void Start()
    {
        
    }

    void OnEnable()
    {
        renderer.RegisterUIReloadCallback(OnGUIReload);
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    protected override void OnGUIReload(PanelRenderer renderer, VisualElement _root, int version)
    {
        if (currVer == version) return;
        currVer = version;
        root = _root;
        healthBar = root.Q<ProgressBar>(className: "universal-health-bar");

        healthBinding.sourceToUiConverters.AddConverter((ref float value) => $"HP: {value}");
        healthBar.SetBinding(nameof(ProgressBar.title), healthBinding);
        healthBar.SetBinding(nameof(ProgressBar.value), healthBinding);

        root.dataSource = EnemyData;
        healthBar.dataSource = this;

        if (isHealthBarDelayed)
        {
            healthBar.highValue = EnemyData != null ? EnemyData.maxHP : 100f;
        }
    }
}
