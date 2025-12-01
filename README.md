# Yellow - 業務用マルチ用途アプリケーション

.NET 8.0とWPFを使用したWindows向け業務アプリケーションです。

## 機能

- Excelデータの解析、情報収集、入力、出力
- ファイル検索システム

## 開発環境

- .NET 8.0
- Visual Studio 2026
- WPF (Windows Presentation Foundation)

## 使用ライブラリ

- **ClosedXML**: Excelファイルの操作
- **CommunityToolkit.Mvvm**: MVVMパターンの実装支援

## プロジェクト構造

```
Yellow/
├── Models/          # データモデル
├── ViewModels/      # ビューモデル
├── Views/           # ビュー（XAML）
├── Services/        # ビジネスロジック・サービス層
│   ├── ExcelService.cs        # Excel操作サービス
│   └── FileSearchService.cs   # ファイル検索サービス
├── Helpers/         # ヘルパークラス
└── Resources/       # リソースファイル
```

## セットアップ

1. リポジトリをクローン
```bash
git clone https://github.com/okgoogrekasu-web/Yellow.git
```

2. プロジェクトをビルド
```bash
dotnet build
```

3. アプリケーションを実行
```bash
dotnet run
```

## 開発フロー

1. このリポジトリでコードを作成・プッシュ
2. Visual Studio 2026でフォークして開発を進める

## ライセンス

（ライセンス情報を追加してください）

