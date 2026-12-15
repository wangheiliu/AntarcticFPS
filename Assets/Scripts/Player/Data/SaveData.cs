using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Game.ScriptableObjects.Shop;
using Player.PlayerData;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

public static class SaveData
{
    public static string SavePath => Path.Combine(Application.persistentDataPath, "saveData.dat");
    public static string TempSavePath => Path.Combine(Application.persistentDataPath, "saveData.tmp");
    public static string BackupSavePath => Path.Combine(Application.persistentDataPath, "saveData.bak");
    public static async Awaitable Save(PlayerData data) // i can push default data using this method
    {
        if (data == null)
        {
            Debug.LogError("Cannot save null data.");
            return;
        }
        string json = JsonUtility.ToJson(data);

        try
        {
            await File.WriteAllTextAsync(TempSavePath, json);

            if (File.Exists(SavePath))
            {
                if (File.Exists(BackupSavePath))
                {
                    File.Delete(BackupSavePath);
                }
                File.Move(SavePath, BackupSavePath);

                File.Delete(SavePath);

            }

            if (File.Exists(SavePath))
            {
                File.Delete(SavePath);
            }

            File.Move(TempSavePath, SavePath);

        }
        catch (IOException ex)
        {
            throw new IOException($"Failed to save data: {ex.Message}");
        }
        finally
        {
            if (File.Exists(TempSavePath))
            {
                File.Delete(TempSavePath);
            }
        }
    }

    public static async Awaitable<PlayerData> TryLoad(string path)
    {
        if (File.Exists(path))
        {
            try
            {
                string json = await File.ReadAllTextAsync(path); // make await statement here
                if (string.IsNullOrWhiteSpace(json))
                {
                    Debug.LogWarning($"Save file at {path} is empty.");
                    return null;
                }
                return JsonUtility.FromJson<PlayerData>(json);
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to load data from {path}: {ex.Message}");
            }
        }
        return null;
    }

    public static async Awaitable<PlayerData> Load()
    {
        PlayerData data;
        data = await TryLoad(SavePath);
        if (data != null)
        {
            return data;
        }

        data = await TryLoad(BackupSavePath);
        if (data != null)
        {
            Debug.Log("Loaded backup");
            return data;
        }

        data = await TryLoad(TempSavePath);
        if (data != null)
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    File.Delete(SavePath);
                }
                File.Move(TempSavePath, SavePath);
            }
            catch (IOException ex)
            {
                Debug.LogError($"Failed to restore temp save: {ex.Message}");
            }
            return data;
        }

        return null;
    }

    public static async Awaitable<PlayerData> UpdateData(PlayerData data, ShopDatabase database = null)
    {
        var defaultData = new PlayerData();
        FieldInfo[] fields = typeof(PlayerData).GetFields(BindingFlags.Public | BindingFlags.Instance); // this should get the current data model's fields

        foreach (var field in fields)
        {
            object name = field.Name;
            object saveValue = field.GetValue(data);
            object defaultValue = field.GetValue(defaultData);
            RangeAttribute rangeAttribute = field.GetCustomAttribute<RangeAttribute>();

            if (saveValue == null)
            {
                try
                {
                    object converted = Convert.ChangeType(saveValue, defaultValue.GetType());
                    field.SetValue(data, defaultData); // the object PlayerData, NOT saveValue
                    if (rangeAttribute != null && (saveValue is float || saveValue is int))
                    {
                        field.SetValue(data, Mathf.Clamp(Convert.ToSingle(saveValue), rangeAttribute.min, rangeAttribute.max));
                    }
                }
                catch (InvalidCastException)
                {
                    continue;
                }
            }

            if (defaultValue == null)
            {
                continue;
            }

            if (saveValue.GetType() != defaultValue.GetType())
            {
                try
                {
                    object converted = Convert.ChangeType(saveValue, defaultValue.GetType());
                    field.SetValue(data, converted);
                }
                catch (InvalidCastException)
                {
                    continue;
                }
            }

            if ((string)name == "saveVersion")
            {
                field.SetValue(data, defaultValue);
            }
        }

        if (database != null)
        {
            foreach (var weapon in data.weaponsOwned)
            {
                if (string.IsNullOrWhiteSpace(weapon.weaponType))
                {
                    var shopItem = database.itemList.Find(m => m.dataName == weapon.weaponName);
                    if (shopItem == null) continue;
                    var weaponFound = shopItem as WeaponData;
                    if (weaponFound == null) continue;
                    weapon.weaponType = Enum.GetName(typeof(WeaponType), weaponFound.weaponType);
                }
            }

            var primaryWeaponData = database.itemList.Find(m => m.dataName == data.primaryWeaponEquipped.weaponName) as WeaponData;
            if (primaryWeaponData != null)
            {
                data.primaryWeaponEquipped.weaponType = Enum.GetName(typeof(WeaponType), primaryWeaponData.weaponType);
            }

            var secondaryWeaponData = database.itemList.Find(m => m.dataName == data.secondaryWeaponEquipped.weaponName) as WeaponData;
            if (secondaryWeaponData != null)
            {
                data.secondaryWeaponEquipped.weaponType = Enum.GetName(typeof(WeaponType), secondaryWeaponData.weaponType);
            }

            var toolsData = database.itemList.Find(m => m.dataName == data.toolsEquipped.weaponName) as WeaponData;
            if (toolsData != null)
            {
                data.toolsEquipped.weaponType = Enum.GetName(typeof(WeaponType), toolsData.weaponType);
            }
        }

        await Save(data);
        return data;
    }
}

public static class CurrentPlayerData
{
    public static PlayerData Data { get; set; }
    public static async Awaitable<PlayerData> LoadDataAsync()
    {
        try
        {
            Data = await SaveData.Load();
            if (Data == null)
            {
                Debug.LogWarning("Player data is null");
            }
            SetRuntimeValues(Data);
            return Data;
        }
        catch (Exception e)
        {
            throw new Exception($"Player data loading error. Error Message: {e}");
        }

    }

    public static PlayerData GetPlayerData()
    {
        return Data;
    }

    public static async Awaitable Save()
    {
        Debug.Log("Saving data...");
        await SaveData.Save(Data);
        Data = await SaveData.Load();
    }

    public static void SetRuntimeValues(PlayerData data)
    {
        data.progressionData.levelsCompletedSet = data.progressionData.levelsCompleted.ToHashSet(StringComparer.OrdinalIgnoreCase);
        Debug.Log($"Levels Completed Set: {string.Join(", ", data.progressionData.levelsCompletedSet)}");
        data.weaponsOwnedSet = data.weaponsOwned.ToHashSet(new WeaponsInventoryComparer());
        Debug.Log($"Weapons Owned Set: {string.Join(", ", data.weaponsOwnedSet.Select(w => w.weaponName))}");
        foreach (var weapon in data.weaponsOwnedSet)
        {
            weapon.attachmentsSet = weapon.attachments.ToHashSet(StringComparer.OrdinalIgnoreCase);
        }
    }

    public async static Awaitable<PlayerData> RequestData()
    {
        return await LoadDataAsync();
    }
}

public static class SavePlayerKey
{
    private static string KeyPath => Path.Combine(Application.persistentDataPath, "save.key");

    public static byte[] GetKey()
    {
        if (File.Exists(KeyPath))
        {
            return File.ReadAllBytes(KeyPath);
        }

        byte[] key = new byte[32];
        RandomNumberGenerator.Fill(key);
        File.WriteAllBytes(KeyPath, key);
        return key;
    }
}