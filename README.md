ConsolePlus
===========

WPF アプリで 1〜6 のタブにコンソールをまとめたサンプルです。各タブは `cmd.exe` または `PowerShell 7 (pwsh.exe)` を起動し、出力を表示・1行入力できます。

機能
- 6 個のタブ: Alt+1〜6 で切替
- シェル切替: メニューから `cmd.exe` / `pwsh.exe`
- タブ毎に「クリア」「再起動」

制限事項
- 標準入出力のリダイレクトで実装しており、フル機能の端末エミュレーション (ANSI/VT、カーソル制御、対話的 TUIs) は未対応です。
- `vi` のようなフルスクリーンアプリや進捗バー等は正しく表示されない場合があります。
- これらが必要な場合は Windows の ConPTY API を用いた擬似コンソール実装が必要です。

ビルド手順 (Visual Studio 推奨)
1. Visual Studio 2022 以降で `ConsolePlus\ConsolePlus.csproj` を開く
2. ソリューション構成を `Debug`、プラットフォームを `Any CPU` に設定
3. 実行 (F5)

使い方
- 1行入力欄にコマンドを入力し Enter で送信します。
- 既定シェルは `pwsh.exe` が見つかればそれを、無ければ `cmd.exe` を使用します。

今後の拡張アイデア
- ConPTY による本格的な端末レンダリング
- SSH/Telnet/Serial 接続の統合 (Tera Term 風)
- タブの名前変更・保存/復元、配色カスタマイズ

