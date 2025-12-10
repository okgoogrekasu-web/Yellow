# Yellow 技術仕様書

## 1. 目的とスコープ
- 建築・土木設計業務で扱う `.dwg` 図面の検索・収集、および Excel ベースの進捗把握を Windows デスクトップで完結させる WPF (.NET 8) アプリケーション「Yellow」の技術的な仕様を整理する。
- 本書は開発者・保守担当者向け。UI 操作手順は別紙「説明書」を参照。

## 2. システム概要
| 区分 | 内容 |
| --- | --- |
| 対象 OS | Windows 10/11（x64） |
| 実行基盤 | .NET 8.0 / WPF |
| UI パターン | MVVM（CommunityToolkit.Mvvm） |
| 想定ユーザー | CAD 図面を扱う設計・製造部門 |
| データ種別 | CAD ファイル（`.dwg`）、Excel 製造予定表、アプリ設定（JSON） |

## 3. 主機能
1. **ファイル検索**：`FileSearchViewModel` + `FileSearchService` が `.dwg` とディレクトリを再帰/直下検索し、履歴移動を提供。
2. **ファイル収集**：`FileCollectionViewModel` + `FileCollectionService` が命名規則 (`\dA\d{4}[KH]\d{1,2}[ACP]\d{1,2}`) に合致する基礎図面を抽出し、日付＋現場コードのフォルダを自動生成して保管先にコピー。
3. **進捗管理**：`ProgressViewModel` が Excel（行139〜400、列A〜AQ）を読み取り、`ProgressService` で JSON 永続化しつつ自動保存する。
4. **シンプル Excel 表示**：`SimpleExcelViewViewModel` が同じ Excel ソースをグリッド表示し、最小表示モードでグループ集計を提供。
5. **設定管理**：`SettingsViewModel` が検索パス・保管先・Excel パスを `%AppData%\Yellow\settings.json` に保存。

## 4. アーキテクチャ
- **構造**：`Views/` (XAML) ↔ `ViewModels/` ↔ `Services/` ↔ `Models/Helpers`.
- **依存関係**：UI レイヤーは ViewModel 経由のみでサービスを利用。サービスはファイルシステムと Excel（ClosedXML）へアクセス。
- **非同期処理**：検索/収集/コピーは `Task.Run` + `CancellationToken` で実装。進捗 UI は `IProgress<int>` で更新。
- **ダイアログ**：フォルダ選択には WinForms、ファイル選択には `Microsoft.Win32.OpenFileDialog` を使用。

## 5. モジュール詳細
### 5.1 View / ViewModel
- `MainViewModel`：メインコンテナ。View 切替・設定/進捗/Excel 各ウィンドウの起動、アプリ終了。
- `FileSearchViewModel`：検索パス読み込み、非同期検索、ディレクトリ履歴（戻る/進む/上へ）管理、進捗表示。
- `FileCollectionViewModel`：収集対象ディレクトリ選択、命名規則フィルタ、コピー進捗表示、日次フォルダ名生成。
- `ProgressViewModel`：Excel から列ヘッダーと行データを取得し、`ProgressStatus` にバインド。プロパティ変更時に 1 秒ディレイで自動保存。
- `SimpleExcelViewViewModel`：Excel 読込、ヘッダー自動生成、通常/最小表示の切替、列再描画イベント発火。
- `SettingsViewModel`：検索/保管/Excel 各パスの選択と保存。

### 5.2 Services
- `FileSearchService`：再帰/直下列挙、`.dwg` フィルタ、履歴のための並び替え。アクセス拒否は握り潰し。
- `FileCollectionService`：正規表現判定、`FileSearchItem` 生成、コピー時の上書き許可。進捗はコピー成功件数比。
- `ProgressService`：`progress.json` 読書き（List ⇔ Dictionary 変換）。
- `SettingsService`：`settings.json` 読書き。エラー時はデフォルト返却。
- `ExcelService`：ClosedXML によるブック操作、ショートカット解決、列番号変換、範囲抽出、構造情報取得。

### 5.3 Models / Helpers
- `AppSettings`、`FileSearchItem`、`ProgressStatus`、`MinimalRowData` などが ViewModel のバインド対象。
- `Helpers/PatternExtractor` や各種 `Converter` が UI 表示を補助。

## 6. データフロー
1. **設定ロード**：起動時に `SettingsService.LoadSettings()` → 各 ViewModel の既定値へ反映。
2. **検索フロー**：ユーザー操作 → `FileSearchViewModel.SearchAsync()` → `FileSearchService.SearchFilesAsync()` → `ObservableCollection<FileSearchItem>` へ反映。
3. **収集フロー**：フォルダ選択 → `CollectFoundationDrawingsAsync()` → 命名規則マッチ → `CopyFilesToSavePathAsync()` で `Vanilla` サブフォルダ作成・コピー。
4. **進捗同期**：Excel 読込 → `ProgressItems` 作成 → ユーザーがステータス更新 → `ProgressItem_PropertyChanged` → 自動保存。
5. **設定保存**：各パス選択 → `SettingsViewModel.Save()` → `settings.json` 更新（フォルダ自動生成含む）。

## 7. 設定・永続化ファイル
| ファイル | 格納場所 | 内容 |
| --- | --- | --- |
| `settings.json` | `%AppData%\Yellow\settings.json` | 検索パス、保管先、Excel パス |
| `progress.json` | `%AppData%\Yellow\progress.json` | 進捗行の状態（`ProgressStatus` 配列） |
| 収集成果 | `設定保管先/MM-dd 1A####K##/Vanilla` | コピー済み `.dwg` |

## 8. 外部依存
- `CommunityToolkit.Mvvm` (v8.3.2) : `[ObservableProperty]`, `[RelayCommand]`.
- `ClosedXML` (v0.104.1) : Excel 読込・書込。
- `Microsoft.Win32`, `System.Windows.Forms`: ダイアログ。

## 9. ビルドとデプロイ
```powershell
dotnet restore
dotnet build
dotnet publish -c Release -r win-x64 --self-contained false
```
- 署名やインストーラは未整備。`bin\Release\net8.0-windows\publish` を配布想定。

## 10. 非機能要件と考慮事項
- **パフォーマンス**：検索/コピーは I/O 依存。大量ディレクトリの場合は検索オプション調整やページングが検討事項。
- **エラーハンドリング**：アクセス拒否/ショートカット解決失敗は MessageBox で通知。ログ出力は未実装。
- **データ整合性**：命名規則に合わないファイルは収集対象外。Excel の列/行構成変更時は ViewModel も更新が必要。
- **セキュリティ**：アプリ内に認証無し。ネットワーク共有を扱う場合は OS 権限に依存。

## 11. 今後の拡張アイデア
- `FileCollectionService` で収集ログを CSV 出力。
- 進捗の履歴バージョン管理（差分保存）。
- Excel からの書き戻し、および検索結果のエクスポート機能。
- 例外発生時の詳細ログ（Serilog 等）追加。



