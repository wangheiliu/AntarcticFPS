using UnityEngine;
using System;
using System.Collections.Generic;
using UnityEngine.Serialization;
using Unity.Properties;
using System.Linq;
using Unity.SmartStrings.PersistentVariables;

namespace Player.PlayerData
{
    [Serializable]
    public class PlayerData
    {
        public int saveVersion = 2;
        public string username = $"GuestPenguin";
        public bool hasSetUserName = false;
        public ProgressionData progressionData = new ProgressionData();
        public PlayerStats playerStats = new PlayerStats();
        public WeaponsInventory primaryWeaponEquipped;
        public WeaponsInventory secondaryWeaponEquipped;
        public WeaponsInventory toolsEquipped;

        public List<WeaponsInventory> weaponsOwned = new List<WeaponsInventory>();
        [NonSerialized] public HashSet<WeaponsInventory> weaponsOwnedSet = new HashSet<WeaponsInventory>();
        public PlayerSettings settings = new PlayerSettings();
    }

    [Serializable]
    public class ProgressionData
    {
        public int money = 0;
        public int xp = 0;
        public int level = 1;
        public List<string> levelsCompleted = new List<string>();
        [NonSerialized] public HashSet<string> levelsCompletedSet = new();
    }

    [Serializable]
    public class PlayerStats
    {
        public int killCounts = 0;
        public int deathCount = 0;

        // add more stats when the game expands
    }

    [Serializable, GeneratePropertyBag]
    public partial class PlayerSettings
    {
        [CreateProperty, Range(0, 100)] [SettingsAttribute("Volume")]
        public int volume = 50;
        [CreateProperty, Range(0, 100)][SettingsAttribute("Field of View")]
        public int fov = 90;

        [CreateProperty]
        [SettingsAttribute("V-Sync")]
        public bool vSync = true;

        [CreateProperty]
        [SettingsAttribute("Fullscreen")]
        public bool fullscreen = true;

        [CreateProperty]
        [SettingsAttribute("Shadows")]
        public bool shadowsEnabled = true;

        public List<(string, object)> GetFieldNames<T>(T target) where T : PlayerSettings
        {
            var bag = PropertyBag.GetPropertyBag<T>();
            if (bag == null) return new();
            List<(string, object)> fieldNames = new();
            foreach (var setting in bag.GetProperties(ref target))
            {
                string fieldName = setting.Name;
                fieldNames.Add((fieldName, setting.GetValue(ref target)));
            }
            return fieldNames;
        }

        public void CopyToNewProp<T>(string name, T source, T target) where T : PlayerSettings
        {
            var bag = PropertyBag.GetPropertyBag<T>();
            if (bag == null) return;
            var sourceProps = bag.GetProperties(ref source);
            var cloneProps = bag.GetProperties(ref target);

            var sourceProp = sourceProps.FirstOrDefault(m => m.Name == name);
            var cloneProp = cloneProps.FirstOrDefault(m => m.Name == name);

            if (sourceProp == null || cloneProp == null)
            {
                Debug.LogWarning("No property found");
                return;
            }
            Debug.Log($"Setting {sourceProp.Name} from {source} to {target}");
            cloneProp.SetValue(ref target, sourceProp.GetValue(ref source));
        }

        public void SetNewValue<T>(T target, string propName, object newValue) where T : PlayerSettings
        {
            var bag = PropertyBag.GetPropertyBag<T>();
            if (bag == null) return;
            var props = bag.GetProperties();
            var prop = props.FirstOrDefault(m => m.Name == propName);
            if (prop != null)
            {
                prop.SetValue(ref target, newValue);
            }
        }
    }

    [Serializable]
    public class WeaponsInventory
    {
        public string weaponName = "";
        public string weaponType = "";
        [FormerlySerializedAs("level")] public int weaponLevel = 1;
        public List<string> attachments = new List<string>();
        [NonSerialized] public HashSet<string> attachmentsSet = new HashSet<string>();

        public WeaponsInventory(string weaponName, WeaponType weaponType, List<string> attachments, int level = 1)
        {
            this.weaponName = weaponName;
            this.weaponType = Enum.GetName(typeof(WeaponType), weaponType);
            this.attachments = attachments;
            weaponLevel = level;
        }

        public void AddAttachment(string attachmentName)
        {
            if (!attachmentsSet.Contains(attachmentName))
            {
                attachments.Add(attachmentName);
                attachmentsSet.Add(attachmentName);
            }
        }
    }

    public class WeaponsInventoryComparer : IEqualityComparer<WeaponsInventory>
    {
        public bool Equals(WeaponsInventory x, WeaponsInventory y)
        {
            return x.weaponName == y.weaponName;
        }

        public int GetHashCode(WeaponsInventory obj)
        {
            return obj.weaponName.GetHashCode();
        }
    }
}