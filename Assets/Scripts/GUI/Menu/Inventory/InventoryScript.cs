using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Player.PlayerData;
using UnityEngine;
using UnityEngine.UIElements;
using Game.ScriptableObjects.Shop;
using Game.Weapons;
using System.Text.RegularExpressions;

public class InventoryScript : MonoBehaviour
{
    private static string primaryWeaponTabName = "primary-weapons-tab";
    private static string secondaryWeaponTabName = "secondary-weapons-tab";
    private static string toolsWeaponTab = "tertiary-weapons-tab";

    [Header("References")]
    [SerializeField] private GameManager gameManager;

    [SerializeField] private ShopDatabase weaponDatabase;
    [SerializeField] private ShopData shopScript;
    [Header("GUI References")]
    [SerializeField] private VisualTreeAsset propertyTree;
    [SerializeField] private PanelRenderer document;

    #region UI Variables
    // Equip section
    private VisualElement root;
    private VisualElement equipSection;
    private VisualElement weaponsEquipElement;

    // Inventory section
    private VisualElement inventoryContainer;
    private VisualElement inventoryContentContainer;
    private VisualElement inventoryElement;
    private VisualElement weaponProperties;
    private VisualElement propertiesContainer;

    // Properties Section
    private Label propertyTitle;
    private Image propertyImage;
    private ScrollView propertiesScrollView;
    private Button equipButton;
    private Button closeBtn;
    private Button propertiesCloseBtn;
    private ShopItemData currentItem; // remember to get the tabview and the tab names
    #endregion

    // Weapons Tab
    private TabView weaponTabView;

    private Dictionary<string, List<StatValue>> groups = new();
    private Dictionary<WeaponType, WeaponsInventory> slotDictionary = new();
    private Dictionary<WeaponType, VisualElement> weaponTypeToSlot = new();

    private bool _isPropertyOpen = false;
    public bool IsPropertyOpen
    {
        get => _isPropertyOpen;
        set
        {
            if (_isPropertyOpen == value)
            {
                return;
            }

            _isPropertyOpen = value;

            if (propertiesContainer == null || root == null)
            {
                return;
            }

            propertiesContainer.style.display = DisplayStyle.Flex;

            if (_isPropertyOpen)
            {
                Debug.Log("Opening...");
                Debug.Log(propertiesContainer.style.display);
                propertiesContainer.style.translate = new Translate(Length.Percent(0), 0, 0);
            }
            else
            {
                Debug.Log("Closing...");
                propertiesContainer.style.translate = new Translate(Length.Percent(110), 0, 0);
            }
        }
    }

    private bool _isInventoryOpen = false;
    public bool IsInventoryOpen
    {
        get => _isInventoryOpen;
        set
        {
            if (_isInventoryOpen == value)
            {
                return;
            }

            _isInventoryOpen = value;

            if (root == null) return;

            if (value)
            {
                root.schedule.Execute(() =>
                {
                    if (inventoryContainer == null || equipSection == null) return;
                    inventoryContentContainer.style.translate = new Translate(Length.Percent(0), 0, 0);
                    equipSection.style.translate = new Translate(Length.Percent(0), 0, 0);
                }).StartingIn(100);
            }
            else
            {
                inventoryContentContainer.style.translate = new Translate(Length.Percent(110), 0, 0);
                equipSection.style.translate = new Translate(Length.Percent(-110), 0, 0);
                IsPropertyOpen = false;
            }
        }
    }

    private bool isUIReady;
    public static event Action<WeaponData> OnInventoryItemChanged;
    void OnEnable()
    {
        document.RegisterUIReloadCallback(OnUIReload);
        GeneralPlayerDataManager.OnWeaponEquipChanged += OnEquipWeapon;
        GeneralPlayerDataManager.OnWeaponInventoryChanged += PopulateInventorySlots;
        gameManager.OnMenuStateChanged += OnOpenInventory;
    }

    void OnUIReload(PanelRenderer renderer, VisualElement _root, int currentVer)
    {
        #region UI Init
        root = _root;

        equipSection = root.Q<VisualElement>("equip-section");
        weaponsEquipElement = equipSection.Q<VisualElement>("weapon-equip-container");

        inventoryContainer = root.Q<VisualElement>("inventory-container");
        inventoryContentContainer = inventoryContainer.Q<VisualElement>("inventory-content-container");
        inventoryElement = inventoryContainer.Q<VisualElement>("inventory");
        closeBtn = inventoryContainer.Q<Button>("close-button");
        propertiesContainer = inventoryContainer.Q<VisualElement>("properties");

        weaponProperties = propertiesContainer.Q<VisualElement>("weapon-properties-container");
        propertyTitle = weaponProperties.Q<Label>();
        propertyImage = weaponProperties.Q<Image>();
        propertiesScrollView = weaponProperties.Q<ScrollView>();
        equipButton = propertiesContainer.Q<Button>("equip-button");
        propertiesCloseBtn = propertiesContainer.Q<Button>("prop-close-button");

        weaponTabView = inventoryContainer.Q<TabView>("weapon-inner-tab-view");
        weaponTypeToSlot = new()
        {
            { WeaponType.Primary, weaponsEquipElement.Q<VisualElement>("primary-slot") },
            { WeaponType.Secondary, weaponsEquipElement.Q<VisualElement>("secondary-slot") },
            { WeaponType.Tools, weaponsEquipElement.Q<VisualElement>("tertiary-slot") }
        };

        #endregion

        equipButton.RegisterCallback<ClickEvent>(OnEquipButtonClick);
        propertiesCloseBtn.RegisterCallback<ClickEvent>(OnPropertyClose);
        closeBtn.RegisterCallback<ClickEvent>(evt =>
        {
            IsInventoryOpen = false;
        }, CallbackOptions.Removable);

        foreach (var children in weaponsEquipElement.Children())
        {
            Button unequipButton = children.Q<Button>("slot-close-button");
            unequipButton?.RegisterCallback<ClickEvent>(OnUnequipButtonClick);
        }
        

        propertiesContainer.RegisterCallback<TransitionEndEvent>(OnTransitionEnd);
        equipSection.RegisterCallback<TransitionEndEvent>(OnTransitionEnd);
        inventoryContentContainer.RegisterCallback<TransitionEndEvent>(OnTransitionEnd);
        #region Weapon Data init
        OnEquipWeapon(GeneralPlayerDataManager.PrimaryWeapon, WeaponType.Primary);
        slotDictionary[WeaponType.Primary] = GeneralPlayerDataManager.PrimaryWeapon;
        OnEquipWeapon(GeneralPlayerDataManager.SecondaryWeapon, WeaponType.Secondary);
        slotDictionary[WeaponType.Secondary] = GeneralPlayerDataManager.SecondaryWeapon;
        OnEquipWeapon(GeneralPlayerDataManager.ToolWeapon, WeaponType.Tools);
        slotDictionary[WeaponType.Tools] = GeneralPlayerDataManager.ToolWeapon;
        #endregion
        
        PopulateInventorySlots();

        shopScript.OnItemPurchased += OnInventoryChange;

        if (isUIReady)
        {
            OpenInventory();
        }
    }

    void OnDisable()
    {
        equipButton?.UnregisterAllRemovableCallbacks();
        propertiesContainer?.UnregisterAllRemovableCallbacks();
        propertiesCloseBtn?.UnregisterAllRemovableCallbacks();
        closeBtn?.UnregisterAllRemovableCallbacks();
        inventoryContainer?.UnregisterAllRemovableCallbacks();
        GeneralPlayerDataManager.OnWeaponEquipChanged -= OnEquipWeapon;
        GeneralPlayerDataManager.OnWeaponInventoryChanged -= PopulateInventorySlots;
        gameManager.OnMenuStateChanged -= OnOpenInventory;

        if (weaponsEquipElement == null) return;

        foreach (var children in weaponsEquipElement.Children())
        {
            Button unequipButton = children.Q<Button>("slot-close-button");
            unequipButton?.UnregisterAllRemovableCallbacks();
        }
        document.UnregisterUIReloadCallback(OnUIReload);
        shopScript.OnItemPurchased -= OnInventoryChange;
    }

    void Start()
    {
        // document.rootVisualElement.style.display = DisplayStyle.None;
        // propertiesContainer.style.display = DisplayStyle.None;

        
    }

    void Update()
    {

    }

    void OnTransitionEnd(TransitionEndEvent evt)
    {
        if (evt.target == propertiesContainer)
        {
            if (!IsPropertyOpen)
            {
                Debug.Log("Property is closed");
                propertiesContainer.style.display = DisplayStyle.None;
            }
            else
            {
                propertiesContainer.style.display = DisplayStyle.Flex;
            }
        }
        else if (evt.target == equipSection || evt.target == inventoryContentContainer)
        {
            if (!IsInventoryOpen)
            {
                equipSection.style.display = DisplayStyle.None;
                inventoryContentContainer.style.display = DisplayStyle.None;
                gameManager.OnEventNotifierChanged(MenuState.MainMenu);
            }
        }
    }

    private void PopulateInventorySlots()
    {
        foreach (VisualElement element in weaponTabView.Children())
        {
            Tab tab = element as Tab;
            if (tab == null)
            {
                continue;
            }

            foreach (VisualElement e in tab.Q<ScrollView>(className: "inventory-scroll-view").Children())
            {
                Button btn = e.Q<Button>(className: "weapon-inventory__btn");
                btn?.UnregisterAllRemovableCallbacks();
            }

            tab.Q<ScrollView>(className: "inventory-scroll-view").Clear();

        }
        var inventory = GeneralPlayerDataManager.WeaponsOwned;
        if (inventory == null)
        {
            return;
        }
        foreach (WeaponsInventory weapon in inventory)
        {
            AddWeapon(weapon);
        }
    }

    private void DisplayProperty(ClickEvent evt, ShopItemData data)
    {
        if (data == null)
        {
            return;
        }
        groups.Clear();
        propertiesScrollView.Clear();

        currentItem = data;

        propertyTitle.text = data.title;

        if (data is WeaponData weaponData)
        {
            equipButton.text = weaponData.weaponType switch
            {
                WeaponType.Primary => "Equip Primary",
                WeaponType.Secondary => "Equip Secondary",
                WeaponType.Tools => "Equip Tool",
                _ => "Equip",
            };
        }
        else
        {
            equipButton.text = "Equip";
        }


        CheckEquipped(GeneralPlayerDataManager.WeaponsOwned.Find(m => m.weaponName == data.dataName));

        //FieldInfo[] fields = data.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy); // use GetType() to include child classes
        List<(StatDisplay, object)> attributes = data.GetItemAttributeDispatcher(data);
        foreach ((StatDisplay attribute, object value) in attributes)
        {
            string group = attribute.Group;

            if (!groups.ContainsKey(group))
            {
                groups[group] = new();
            }

            groups[group].Add(new()
            {
                Name = attribute.DisplayName,
                Unit = attribute.Unit,
                Value = value
            });
        }
        /*foreach (var field in fields)
        {
            var attribute = field.GetCustomAttribute<StatDisplay>();
            if (attribute == null)
            {
                continue;
            }

            string statName = attribute.DisplayName;
            string unit = attribute.Unit;
            object value = field.GetValue(data);
            string group = attribute.Group;

            if (string.IsNullOrWhiteSpace(group))
            {
                continue;
            }

            if (!groups.ContainsKey(group))
            {
                groups[group] = new();
            }

            groups[group].Add(new()
            {
                Name = statName,
                Unit = unit,
                Value = value
            });


        }*/
        foreach (var i_group in groups.OrderBy(pair => pair.Key))
        {
            var infoClone = propertyTree.Instantiate();
            VisualElement cardRoot = infoClone.Q<VisualElement>("info-card");
            Label infoTitleElement = infoClone.Q<Label>("info-subtitle");
            Label infoTextTemplate = infoClone.Q<Label>("information");

            infoTitleElement.text = i_group.Key;

            foreach (var i_value in i_group.Value)
            {
                Label label = new()
                {
                    text = $"{i_value.Name}: {i_value.Display}"
                };
                label.AddToClassList("information");
                cardRoot.Add(label);
            }
            infoTextTemplate.RemoveFromHierarchy();
            propertiesScrollView.Add(infoClone);
        }
    }



    private async Awaitable EquipWeapon(ShopItemData item, string slotName)
    {

        if (slotName == "primary-slot")
        {
            GeneralPlayerDataManager.PrimaryWeapon = GeneralPlayerDataManager.WeaponsOwned.Find(m => m.weaponName == item.dataName);
            OnEquipWeapon(GeneralPlayerDataManager.PrimaryWeapon, WeaponType.Primary);
            slotDictionary[WeaponType.Primary] = GeneralPlayerDataManager.PrimaryWeapon;
        }
        else if (slotName == "secondary-slot")
        {
            GeneralPlayerDataManager.SecondaryWeapon = GeneralPlayerDataManager.WeaponsOwned.Find(m => m.weaponName == item.dataName);
            OnEquipWeapon(GeneralPlayerDataManager.SecondaryWeapon, WeaponType.Secondary);
            slotDictionary[WeaponType.Secondary] = GeneralPlayerDataManager.SecondaryWeapon;
        }
        else if (slotName == "tertiary-slot")
        {
            GeneralPlayerDataManager.ToolWeapon = GeneralPlayerDataManager.WeaponsOwned.Find(m => m.weaponName == item.dataName);
            OnEquipWeapon(GeneralPlayerDataManager.ToolWeapon, WeaponType.Tools);
            slotDictionary[WeaponType.Tools] = GeneralPlayerDataManager.ToolWeapon;
        }

        CheckEquipped(GeneralPlayerDataManager.WeaponsOwned.Find(m => m.weaponName == item.dataName));
        try
        {
            await CurrentPlayerData.Save();
            OnInventoryItemChanged?.Invoke(item as WeaponData);
        } catch (Exception e)
        {
            throw new Exception($"Error saving weapons. Error message: ${e}");
        }
        
    }

    private async void UnequipWeapon(string slotName)
    {
        switch (slotName)
        {
            case "primary-slot":
                GeneralPlayerDataManager.PrimaryWeapon = null;
                break;
            case "secondary-slot":
                GeneralPlayerDataManager.SecondaryWeapon = null;
                break;
            case "tertiary-slot":
                GeneralPlayerDataManager.ToolWeapon = null;
                break;
            default:
                return;
        }
        CheckEquipped(null);
        await CurrentPlayerData.Save();
    }

    private void OnWeaponUnequip(WeaponsInventory inventory, VisualElement slot)
    {
        Debug.Log("Running");
        WeaponType key = slotDictionary.FirstOrDefault(x => x.Value.weaponType == inventory.weaponType).Key;
        Label placeholder = slot.Q<Label>("placeholder-text");
        foreach (var element in slot.Children())
        {
            element.style.display = DisplayStyle.None;
        }
        if (placeholder != null)
        {
            placeholder.style.display = DisplayStyle.Flex;
        }
        slotDictionary[key] = null;
        inventory = null;

        UnequipWeapon(slot.name);
    }

    private void OnEquipWeapon(WeaponsInventory item, WeaponType type)
    {

        if (item == null)
        {
            return;
        }
        VisualElement element = weaponTypeToSlot[type];
        if (element == null) return;
        var data = GetWeaponData(item);
        if (data == null)
        {
            foreach (var child in element.Children())
            {
                child.style.display = DisplayStyle.None;
            }
            Label placeholder = element.Q<Label>("placeholder-text");
            placeholder.style.display = DisplayStyle.Flex;
            return;
        }

        if (data is WeaponData data1)
        {
            foreach (var child in element.Children())
            {
                child.style.display = DisplayStyle.Flex;
            }
            Label label = element.Q<Label>("item-title");
            Label placeholder = element.Q<Label>("placeholder-text");
            placeholder.style.display = DisplayStyle.None;

            label.text = data.title;
        }

    }

    #region Helper Methods
    private string GetWeaponTabName(ShopItemData inventory)
    {
        WeaponData data = inventory as WeaponData;
        if (data == null)
        {
            return null;
        }

        return data.weaponType switch
        {
            WeaponType.Primary => primaryWeaponTabName,
            WeaponType.Secondary => secondaryWeaponTabName,
            WeaponType.Tools => toolsWeaponTab,
            _ => null,
        };
    }

    private string GetWeaponSlotName(WeaponType type)
    {
        return type switch
        {
            WeaponType.Primary => "primary-slot",
            WeaponType.Secondary => "secondary-slot",
            WeaponType.Tools => "tertiary-slot",
            _ => null,
        };
    }

    private ShopItemData GetWeaponData(WeaponsInventory inventory)
    {
        return weaponDatabase.itemList.Find(m => m.dataName == inventory.weaponName);
    }
    #endregion

    private void CheckEquipped(WeaponsInventory data)
    {
        if (data == null)
        {
            equipButton.SetEnabled(true);
            return;
        }
        WeaponData weaponData = GetWeaponData(data) as WeaponData;
        string slot = GetWeaponSlotName(weaponData.weaponType);
        if (slot == null)
        {
            equipButton.SetEnabled(true);
            return;
        }

        var match = slotDictionary.FirstOrDefault(x => x.Value != null && x.Value.weaponName == weaponData.dataName);
        WeaponType key = match.Key;

        if (key == default)
        {
            equipButton.SetEnabled(true);
            return;
        }

        VisualElement element = equipSection.Q<VisualElement>(slot);
        Label title = element.Q<Label>("item-title");


        if (slotDictionary[key].weaponName == weaponData.dataName)
        {
            equipButton.SetEnabled(false);
        }

    }

    #region Event Callbacks
    private void OnUnequipButtonClick(ClickEvent evt)
    {
        if (evt.target is not VisualElement element)
            return;
        element = element.parent;
        Label title = element.Q<Label>("item-title");

        if (title == null)
        {
            Debug.LogWarning("no title element");
            return;
        }

        var itemRequested = weaponDatabase.itemList.Find(m => title.text == m.title);
        if (itemRequested == null)
        {
            Debug.LogWarning("Item doesn't exist");
            return;
        }
        var item = GeneralPlayerDataManager.WeaponsOwned.Find(m => m.weaponName == itemRequested.dataName);
        if (item == null)
        {
            return;
        }
        OnWeaponUnequip(item, element);
    }

    private async void OnEquipButtonClick(ClickEvent evt)
    {
        WeaponData data = currentItem as WeaponData;
        if (data != null)
        {
            await EquipWeapon(currentItem, GetWeaponSlotName(data.weaponType));
        }
    }

    private void OnPropertyClose(ClickEvent _)
    {
        IsPropertyOpen = false;
    }

    private void OnInventoryChange(WeaponsInventory data)
    {
        AddWeapon(data);
    }
    #endregion
    private void AddWeapon(WeaponsInventory data)
    {
        var weaponData = GetWeaponData(data) as WeaponData;
        if (data == null)
        {
            return;
        }
        string tabName = GetWeaponTabName(weaponData);
        Tab selectedTab = weaponTabView.Q<Tab>(tabName);

        if (selectedTab == null)
        {
            return;
        }

        VisualElement element = new();
        element.AddToClassList("weapon-inventory-card");
        Label title = new()
        {
            text = weaponData.title
        };
        title.AddToClassList("weapon-inventory__title");
        Image image = new();
        image.AddToClassList("weapon-inventory__image");
        Button viewButton = new()
        {
            text = "View"
        };
        viewButton.AddToClassList("weapon-inventory__btn");
        viewButton.AddToClassList("white-button-transition");

        element.Add(title);
        element.Add(image);
        element.Add(viewButton);

        viewButton.RegisterCallback<ClickEvent>(evt =>
        {
            IsPropertyOpen = true;
            DisplayProperty(evt, weaponData);
        }, CallbackOptions.Removable);

        ScrollView container = selectedTab.Q<ScrollView>(className: "inventory-scroll-view");
        container?.Add(element);
    }

    

    private void OpenInventory()
    {
        if (root == null || equipSection == null || inventoryContainer == null)
        {
            isUIReady = true;
            return;
        }
        isUIReady = false;
        equipSection.style.display = DisplayStyle.Flex;
        inventoryContentContainer.style.display = DisplayStyle.Flex;
        IsInventoryOpen = true;
        
    }

    private void OnOpenInventory(MenuState state)
    {
        if (state == MenuState.Inventory)
        {
            OpenInventory();
        }
    }
}
