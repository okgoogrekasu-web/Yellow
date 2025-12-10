using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Yellow.Models;

namespace Yellow.Services
{
    /// <summary>
    /// 進捗管理サービス
    /// </summary>
    public class ProgressService
    {
        private readonly string _progressFilePath;

        public ProgressService()
        {
            var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var appFolder = Path.Combine(appDataPath, "Yellow");
            Directory.CreateDirectory(appFolder);
            _progressFilePath = Path.Combine(appFolder, "progress.json");
        }

        /// <summary>
        /// 進捗データを読み込む
        /// </summary>
        public Dictionary<string, ProgressStatus> LoadProgress()
        {
            try
            {
                if (File.Exists(_progressFilePath))
                {
                    var json = File.ReadAllText(_progressFilePath);
                    var progressList = JsonSerializer.Deserialize<List<ProgressStatus>>(json);
                    if (progressList != null)
                    {
                        return progressList.ToDictionary(p => p.ProgressKey, p => p);
                    }
                }
            }
            catch (Exception)
            {
                // 読み込みエラー時は空の辞書を返す
            }

            return new Dictionary<string, ProgressStatus>();
        }

        /// <summary>
        /// 進捗データを保存する
        /// </summary>
        public void SaveProgress(Dictionary<string, ProgressStatus> progressData)
        {
            try
            {
                var options = new JsonSerializerOptions
                {
                    WriteIndented = true
                };
                var progressList = progressData.Values.ToList();
                var json = JsonSerializer.Serialize(progressList, options);
                File.WriteAllText(_progressFilePath, json);
            }
            catch (Exception)
            {
                // 保存エラーは無視（ログ出力などは後で追加可能）
            }
        }
    }
}

