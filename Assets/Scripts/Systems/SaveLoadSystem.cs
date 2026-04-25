using UnityEngine;
using System.IO;
using System.Collections.Generic;
using CityBuilder.Data;
using CityBuilder.Managers;

namespace CityBuilder.Systems
{
    public class SaveLoadSystem : MonoBehaviour
    {
        private GameManager gameManager;
        private string saveDirectory;

        public string SaveDirectory => saveDirectory;

        private void Awake()
        {
            saveDirectory = Path.Combine(Application.persistentDataPath, "CityBuilderSaves");
            if (!Directory.Exists(saveDirectory))
            {
                Directory.CreateDirectory(saveDirectory);
            }
        }

        private void Start()
        {
            gameManager = GetComponent<GameManager>();
        }

        public bool SaveGame(string fileName)
        {
            if (gameManager == null)
            {
                Debug.LogError("GameManager 未找到，无法保存游戏。");
                return false;
            }

            try
            {
                CityData data = gameManager.GetCurrentCityData();
                string json = JsonUtility.ToJson(data, true);
                string filePath = GetSaveFilePath(fileName);

                File.WriteAllText(filePath, json);
                Debug.Log($"游戏已保存到: {filePath}");
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"保存游戏时出错: {e.Message}");
                return false;
            }
        }

        public bool LoadGame(string fileName)
        {
            if (gameManager == null)
            {
                Debug.LogError("GameManager 未找到，无法加载游戏。");
                return false;
            }

            string filePath = GetSaveFilePath(fileName);

            if (!File.Exists(filePath))
            {
                Debug.LogWarning($"存档文件不存在: {filePath}");
                return false;
            }

            try
            {
                string json = File.ReadAllText(filePath);
                CityData data = JsonUtility.FromJson<CityData>(json);

                gameManager.NewGame();
                gameManager.ApplyCityData(data);

                Debug.Log($"游戏已从 {filePath} 加载");
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"加载游戏时出错: {e.Message}");
                return false;
            }
        }

        public string GetSaveFilePath(string fileName)
        {
            if (!fileName.EndsWith(".json"))
            {
                fileName += ".json";
            }
            return Path.Combine(saveDirectory, fileName);
        }

        public List<string> GetAllSaveFiles()
        {
            List<string> saveFiles = new List<string>();

            if (Directory.Exists(saveDirectory))
            {
                string[] files = Directory.GetFiles(saveDirectory, "*.json");
                foreach (string file in files)
                {
                    saveFiles.Add(Path.GetFileNameWithoutExtension(file));
                }
            }

            return saveFiles;
        }

        public bool DeleteSaveFile(string fileName)
        {
            string filePath = GetSaveFilePath(fileName);

            if (File.Exists(filePath))
            {
                try
                {
                    File.Delete(filePath);
                    Debug.Log($"存档文件已删除: {filePath}");
                    return true;
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"删除存档时出错: {e.Message}");
                    return false;
                }
            }

            Debug.LogWarning($"存档文件不存在: {filePath}");
            return false;
        }

        public bool SaveFileExists(string fileName)
        {
            string filePath = GetSaveFilePath(fileName);
            return File.Exists(filePath);
        }

        public CityData LoadCityData(string fileName)
        {
            string filePath = GetSaveFilePath(fileName);

            if (!File.Exists(filePath))
            {
                return null;
            }

            try
            {
                string json = File.ReadAllText(filePath);
                CityData data = JsonUtility.FromJson<CityData>(json);
                return data;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"加载城市数据时出错: {e.Message}");
                return null;
            }
        }

        public bool ExportCityData(string fileName, string exportPath)
        {
            if (gameManager == null)
            {
                Debug.LogError("GameManager 未找到，无法导出数据。");
                return false;
            }

            try
            {
                CityData data = gameManager.GetCurrentCityData();
                string json = JsonUtility.ToJson(data, true);

                if (!exportPath.EndsWith(".json"))
                {
                    exportPath += ".json";
                }

                string directory = Path.GetDirectoryName(exportPath);
                if (!Directory.Exists(directory) && !string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.WriteAllText(exportPath, json);
                Debug.Log($"数据已导出到: {exportPath}");
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"导出数据时出错: {e.Message}");
                return false;
            }
        }

        public bool ImportCityData(string importPath)
        {
            if (gameManager == null)
            {
                Debug.LogError("GameManager 未找到，无法导入数据。");
                return false;
            }

            if (!File.Exists(importPath))
            {
                Debug.LogWarning($"导入文件不存在: {importPath}");
                return false;
            }

            try
            {
                string json = File.ReadAllText(importPath);
                CityData data = JsonUtility.FromJson<CityData>(json);

                gameManager.NewGame();
                gameManager.ApplyCityData(data);

                Debug.Log($"数据已从 {importPath} 导入");
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"导入数据时出错: {e.Message}");
                return false;
            }
        }
    }
}
