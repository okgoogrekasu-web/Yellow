using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Yellow.Models;

namespace Yellow.Services
{
    /// <summary>
    /// ファイル収集サービス
    /// </summary>
    public class FileCollectionService
    {
        /// <summary>
        /// 基礎図面ファイルの命名規則パターン
        /// パターン: #A####K##A##.dwg, #A####K##C##.dwg, #A####K##P##.dwg, #A####H##A##.dwg, #A####H##C##.dwg, #A####H##P##.dwg
        /// # = 数字1桁, #### = 数字4桁, ## = 数字1桁または2桁（可変）
        /// </summary>
        private static readonly string Pattern = @"^\dA\d{4}[KH]\d{1,2}[ACP]\d{1,2}\.dwg$";

        /// <summary>
        /// 指定ディレクトリ内で基礎図面ファイルを収集
        /// </summary>
        /// <param name="directoryPath">検索対象ディレクトリ</param>
        /// <param name="progress">進捗報告用のコールバック</param>
        /// <param name="cancellationToken">キャンセルトークン</param>
        /// <returns>収集されたファイルのリスト</returns>
        public async Task<List<FileSearchItem>> CollectFoundationDrawingsAsync(
            string directoryPath,
            IProgress<int>? progress = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(directoryPath) || !Directory.Exists(directoryPath))
            {
                return new List<FileSearchItem>();
            }

            var results = new List<FileSearchItem>();
            var regex = new Regex(Pattern, RegexOptions.IgnoreCase);

            await Task.Run(() =>
            {
                try
                {
                    // .dwgファイルを再帰的に列挙
                    var allDwgFiles = Directory.EnumerateFiles(
                        directoryPath,
                        "*.dwg",
                        SearchOption.AllDirectories)
                        .ToList();

                    int totalFiles = allDwgFiles.Count;
                    int processedFiles = 0;

                    foreach (var filePath in allDwgFiles)
                    {
                        if (cancellationToken.IsCancellationRequested)
                            break;

                        try
                        {
                            var fileInfo = new FileInfo(filePath);
                            var fileName = fileInfo.Name;

                            // 命名規則に一致するかチェック
                            if (regex.IsMatch(fileName))
                            {
                                results.Add(new FileSearchItem
                                {
                                    Name = fileInfo.Name,
                                    FullPath = filePath,
                                    Size = fileInfo.Length,
                                    LastWriteTime = fileInfo.LastWriteTime,
                                    IsDirectory = false
                                });
                            }
                        }
                        catch (Exception)
                        {
                            // アクセス権限エラーなどは無視
                        }

                        processedFiles++;
                        if (totalFiles > 0)
                        {
                            progress?.Report((processedFiles * 100) / totalFiles);
                        }
                    }
                }
                catch (Exception)
                {
                    // 検索エラーは空のリストを返す
                }
            }, cancellationToken);

            // 名前でソート
            return results.OrderBy(r => r.Name).ToList();
        }

        /// <summary>
        /// 収集したファイルを指定ディレクトリにコピー
        /// </summary>
        /// <param name="files">コピーするファイルのリスト</param>
        /// <param name="destinationPath">コピー先ディレクトリ</param>
        /// <param name="progress">進捗報告用のコールバック</param>
        /// <param name="cancellationToken">キャンセルトークン</param>
        /// <returns>コピーに成功したファイル数</returns>
        public async Task<int> CopyFilesAsync(
            List<FileSearchItem> files,
            string destinationPath,
            IProgress<int>? progress = null,
            CancellationToken cancellationToken = default)
        {
            if (files == null || files.Count == 0)
            {
                return 0;
            }

            if (string.IsNullOrWhiteSpace(destinationPath))
            {
                throw new ArgumentException("コピー先パスが指定されていません", nameof(destinationPath));
            }

            // コピー先ディレクトリが存在しない場合は作成
            if (!Directory.Exists(destinationPath))
            {
                Directory.CreateDirectory(destinationPath);
            }

            int successCount = 0;
            int totalFiles = files.Count;

            await Task.Run(() =>
            {
                foreach (var file in files)
                {
                    if (cancellationToken.IsCancellationRequested)
                        break;

                    if (file.IsDirectory)
                        continue;

                    try
                    {
                        var fileName = Path.GetFileName(file.FullPath);
                        var destinationFilePath = Path.Combine(destinationPath, fileName);

                        // 同名ファイルが存在する場合は上書き
                        File.Copy(file.FullPath, destinationFilePath, overwrite: true);
                        successCount++;
                    }
                    catch (Exception)
                    {
                        // コピーエラーは無視して続行
                    }

                    progress?.Report((successCount * 100) / totalFiles);
                }
            }, cancellationToken);

            return successCount;
        }
    }
}


