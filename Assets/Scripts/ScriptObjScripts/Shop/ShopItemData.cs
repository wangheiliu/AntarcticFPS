using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Reflection;
using Unity.Properties;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Game.ScriptableObjects.Shop
{
    [GeneratePropertyBag]
    public partial class ShopItemData : ScriptableObject
    {
        [Header("Basic Information")]
        public string title;
        [CreateProperty] public string Title
        {
            get => title;
            set => title = value;
        }

        [CreateProperty]
        [StatDisplay(displayName: "Type", group: "Basic Information")]
        public ShopItemCatagory type;

        [CreateProperty]
        [StatDisplay(displayName: "Cost", prefix: "$", group: "Basic Information")]
        public int cost;
        [CreateProperty] 
        public string shortDescription;

        [TextArea(1, 10)]
        [StatDisplay(displayName: "Description", group: "Description")]
        [CreateProperty] public string description;
        [CreateProperty] public Image icon;
        public string dataName;

        [Header("Proximity Prompt")]
        public string promptSubtitle = "";


        public virtual List<(StatDisplay, object)> GetItemAttributeDispatcher(ShopItemData data)
        {
            return GetItemAttributes(this);
        }
        public List<(StatDisplay, object)> GetItemAttributes<T>(T target) where T : ShopItemData
        {
            var bag = PropertyBag.GetPropertyBag<T>();
            if (bag == null) return null;

            List<(StatDisplay, object)> attributes = new();
            foreach (var prop in bag.GetProperties(ref target))
            {
                StatDisplay attribute = prop.GetAttribute<StatDisplay>();
                if (attribute != null)
                {
                    attributes.Add((attribute, prop.GetValue(ref target)));
                }
            }

            return attributes;
        }
    }
}

