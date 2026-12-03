# プライバシーと権限

対象はPPPaint v0.2.43です。

## 画像とクリップボード

画像はローカルで編集し、利用者が指定した場所へ保存します。現行画面にAI送信、アカウント、フィードバック送信、更新情報取得の機能はありません。

保存するときや外部へコピーするときは、注釈と情報隠しを画像に合成します。コピーした画像はWindowsのクリップボードに渡すため、OS側のクリップボード履歴と同期の設定が適用されます。

同じプロセス内での貼り付けを再編集できるよう、最後にコピーした画像・図形・背景などの編集情報をメモリに保持します。別のコピーで置き換わり、アプリ終了で失われます。クリップボードが他の操作で変更された場合はこの編集情報を使わず、画像として読み込みます。別プロセスで起動したウィンドウとの受け渡しも画像として扱います。

PNG/JPEGを開き直すと注釈を合成した画像が表示されます。作業ファイル（.pppaint）は元の画像と個別の注釈を保持するため、情報隠しで覆った画素も含む場合があります。共有用PNGと「画像全体をコピー」は合成した画像を使います。編集中の画像は自動保存しません。

## 設定の保存先

色・ツール別の太さや文字サイズ・ぼかし強度・モザイクの粗さ・文字の不透明度・図形の種類と塗りつぶし・パレットを、設定先の `screenshot-preferences.json` に保存します。名前付きの注釈スタイルは同じ設定先の `screenshot-styles.json` に保存します。次の番号は作業ファイルごとに保持します。

| 起動方法 | 設定先 |
|---|---|
| `Start-PPPaint.cmd` | `%LOCALAPPDATA%\PPPaint\profiles\editor` |
| v0.2.43の `Start-PPPaint-Parallel.cmd` | `%LOCALAPPDATA%\PPPaint\profiles\editor-v0.2.43` |
| v0.2.35の `Start-PPPaint-Parallel.cmd` | `%LOCALAPPDATA%\PPPaint\profiles\editor-v0.2.35` |
| v0.2.34の `Start-PPPaint-Parallel.cmd` | `%LOCALAPPDATA%\PPPaint\profiles\editor-v0.2.34` |
| v0.2.33の `Start-PPPaint-Parallel.cmd` | `%LOCALAPPDATA%\PPPaint\profiles\editor-v0.2.33` |
| v0.2.32の `Start-PPPaint-Parallel.cmd` | `%LOCALAPPDATA%\PPPaint\profiles\editor-v0.2.32` |
| v0.2.31の `Start-PPPaint-Parallel.cmd` | `%LOCALAPPDATA%\PPPaint\profiles\editor-v0.2.31` |
| v0.2.30の `Start-PPPaint-Parallel.cmd` | `%LOCALAPPDATA%\PPPaint\profiles\editor-v0.2.30` |
| v0.2.29の `Start-PPPaint-Parallel.cmd` | `%LOCALAPPDATA%\PPPaint\profiles\editor-v0.2.29` |
| `PPPaint.exe` を引数・環境変数なしで直接実行 | `%LOCALAPPDATA%\PPPaint` |
| `--settings-dir <絶対パス>` を指定 | 指定したフォルダー |

`PPPAINT_DATA_DIRECTORY` 環境変数でも設定先を指定できます。`--settings-dir` を併用した場合は起動引数が優先です。旧版の設定・復元ファイル・資格情報は自動で削除しません。

## 保存前のバックアップと診断

既存ファイルに上書きするときは、保存前のファイルを同じフォルダーに `元の名前.pppaint-backup-日時-識別子.拡張子` という名前でバックアップします。バックアップには情報隠しなどの加工前の内容も含まれます。「その他▼」から直前のバックアップを開けます。共有用PNGの書き出しは、新しいファイルを作ります。外部からの変更との競合を確認するためのハッシュは編集中のメモリに保持します。

診断ファイルも設定先へ保存します。起動失敗の `startup-error.log` は例外本文・詳細を含むため、入力に由来するファイルパス等が含まれる場合があります。予期しない例外の `crash-diagnostic.txt` は時刻・例外型・呼出箇所を記録します。

アプリは管理者権限を要求しません。通常起動や通常ビルドではインストール、関連付け、MSIX署名、OS設定変更を実行しません。
