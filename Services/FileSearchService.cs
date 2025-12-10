using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Yellow.Models;

namespace Yellow.Services
{
    /// <summary>
    /// ファイル検索サービス
    /// </summary>
    public class FileSearchService
    {
        /// <summary>
        /// ファイル検索を実行（.dwgファイルとディレクトリのみ）
        /// </summary>
        /// <param name="searchPath">検索対象パス</param>
        /// <param name="searchWord">検索ワード（空の場合はすべて表示）</param>
        /// <param name="recursive">再帰検索するか（falseの場合は指定ディレクトリのみ）</param>
        /// <param name="progress">進捗報告用のコールバック</param>
        /// <param name="cancellationToken">キャンセルトークン</param>
        /// <returns>検索結果</returns>
        public async Task<List<FileSearchItem>> SearchFilesAsync(
            string searchPath,
            string searchWord = "",
            bool recursive = false,
            IProgress<int>? progress = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(searchPath) || !Directory.Exists(searchPath))
            {
                return new List<FileSearchItem>();
            }

            var results = new List<FileSearchItem>();

            await Task.Run(() =>
            {
                try
                {
                    // ディレクトリを列挙
                    var searchOption = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
                    var directories = Directory.EnumerateDirectories(searchPath, "*", searchOption)
                        .ToList();

                    // .dwgファイルを列挙
                    var dwgFiles = Directory.EnumerateFiles(searchPath, "*.dwg", searchOption)
                        .ToList();

                    int totalItems = directories.Count + dwgFiles.Count;
                    int processedItems = 0;

                    // 検索ワードの正規化（大文字小文字を区別しない）
                    var normalizedSearchWord = string.IsNullOrWhiteSpace(searchWord) 
                        ? string.Empty 
                        : searchWord.Trim().ToLowerInvariant();

                    // ディレクトリを結果に追加
                    foreach (var dirPath in directories)
                    {
                        if (cancellationToken.IsCancellationRequested)
                            break;

                        try
                        {
                            var dirInfo = new DirectoryInfo(dirPath);
                            
                            // 検索ワードが指定されている場合、名前をチェック
                            if (!string.IsNullOrEmpty(normalizedSearchWord))
                            {
                                if (!dirInfo.Name.ToLowerInvariant().Contains(normalizedSearchWord))
                                {
                                    processedItems++;
                                    progress?.Report((processedItems * 100) / totalItems);
                                    continue;
                                }
                            }

                            results.Add(new FileSearchItem
                            {
                                Name = dirInfo.Name,
                                FullPath = dirPath,
                                Size = 0,
                                LastWriteTime = dirInfo.LastWriteTime,
                                IsDirectory = true
                            });
                        }
                        catch (Exception)
                        {
                            // アクセス権限エラーなどは無視
                        }

                        processedItems++;
                        progress?.Report((processedItems * 100) / totalItems);
                    }

                    // .dwgファイルを結果に追加
                    foreach (var filePath in dwgFiles)
                    {
                        if (cancellationToken.IsCancellationRequested)
                            break;

                        try
                        {
                            var fileInfo = new FileInfo(filePath);
                            
                            // 検索ワードが指定されている場合、名前をチェック
                            if (!string.IsNullOrEmpty(normalizedSearchWord))
                            {
                                if (!fileInfo.Name.ToLowerInvariant().Contains(normalizedSearchWord))
                                {
                                    processedItems++;
                                    progress?.Report((processedItems * 100) / totalItems);
                                    continue;
                                }
                            }

                            results.Add(new FileSearchItem
                            {
                                Name = fileInfo.Name,
                                FullPath = filePath,
                                Size = fileInfo.Length,
                                LastWriteTime = fileInfo.LastWriteTime,
                                IsDirectory = false
                            });
                        }
                        catch (Exception)
                        {
                            // アクセス権限エラーなどは無視
                        }

                        processedItems++;
                        progress?.Report((processedItems * 100) / totalItems);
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
        /// 指定ディレクトリの直接の子要素を取得（.dwgファイルとディレクトリのみ）
        /// </summary>
        /// <param name="directoryPath">ディレクトリパス</param>
        /// <param name="searchWord">検索ワード（空の場合はすべて表示）</param>
        /// <returns>検索結果</returns>
        public List<FileSearchItem> GetDirectoryContents(string directoryPath, string searchWord = "")
        {
            var results = new List<FileSearchItem>();

            if (string.IsNullOrWhiteSpace(directoryPath) || !Directory.Exists(directoryPath))
            {
                return results;
            }

            try
            {
                // 検索ワードの正規化（大文字小文字を区別しない）
                var normalizedSearchWord = string.IsNullOrWhiteSpace(searchWord)
                    ? string.Empty
                    : searchWord.Trim().ToLowerInvariant();

                // ディレクトリを列挙（直接の子のみ）
                var directories = Directory.EnumerateDirectories(directoryPath, "*", SearchOption.TopDirectoryOnly);

                foreach (var dirPath in directories)
                {
                    try
                    {
                        var dirInfo = new DirectoryInfo(dirPath);

                        // 検索ワードが指定されている場合、名前をチェック
                        if (!string.IsNullOrEmpty(normalizedSearchWord))
                        {
                            if (!dirInfo.Name.ToLowerInvariant().Contains(normalizedSearchWord))
                            {
                                continue;
                            }
                        }

                        results.Add(new FileSearchItem
                        {
                            Name = dirInfo.Name,
                            FullPath = dirPath,
                            Size = 0,
                            LastWriteTime = dirInfo.LastWriteTime,
                            IsDirectory = true
                        });
                    }
                    catch (Exception)
                    {
                        // アクセス権限エラーなどは無視
                    }
                }

                // .dwgファイルを列挙（直接の子のみ）
                var dwgFiles = Directory.EnumerateFiles(directoryPath, "*.dwg", SearchOption.TopDirectoryOnly);

                foreach (var filePath in dwgFiles)
                {
                    try
                    {
                        var fileInfo = new FileInfo(filePath);

                        // 検索ワードが指定されている場合、名前をチェック
                        if (!string.IsNullOrEmpty(normalizedSearchWord))
                        {
                            if (!fileInfo.Name.ToLowerInvariant().Contains(normalizedSearchWord))
                            {
                                continue;
                            }
                        }

                        results.Add(new FileSearchItem
                        {
                            Name = fileInfo.Name,
                            FullPath = filePath,
                            Size = fileInfo.Length,
                            LastWriteTime = fileInfo.LastWriteTime,
                            IsDirectory = false
                        });
                    }
                    catch (Exception)
                    {
                        // アクセス権限エラーなどは無視
                    }
                }
            }
            catch (Exception)
            {
                // 検索エラーは空のリストを返す
            }

            // 名前でソート
            return results.OrderBy(r => r.Name).ToList();
        }
    }
}
