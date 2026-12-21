# Rail of Mobius 日本語化プロジェクト

Rail of Mobius（湛藍牢籠）を日本語で遊べるようにする、非公式のファンメイド日本語化プロジェクトです。
Steam で販売されている版に対応しています。
開発元・販売元とは関係ありません。

- サイト（作品の紹介・入れ方）: https://higesho.github.io/railofmobius-ja/
- ダウンロード: [リリース](https://github.com/higesho/railofmobius-ja/releases)

## 作品一覧

| 作品 | 状態 | ダウンロード |
|---|---|---|
| Rail of Mobius（湛藍牢籠） | 公開中 | [RailOfMobius_JP.zip](https://github.com/higesho/railofmobius-ja/releases/tag/railofmobius-v1.0) |

入れ方と外し方は、サイトをご覧ください。
パッチは、ゲームのファイルを書き換えません。配布物には原作のプログラムやデータは入っていません。

## ソース

`src/` は日本語化 DLL（ゲームのフォルダに置く `version.dll`）のソースです。
`src/managed/` は DLL に埋め込む C# の部分で、ゲーム（Unity・Mono）の中に読み込まれ、シナリオの表と画面の文字を日本語に差し替えます。
DLL は Visual Studio 2022 の `build.bat` でビルドします（`build.bat test` は確認用の版）。
フックには [MinHook](https://github.com/TsudaKageyu/minhook) を使うので、`src/minhook/` に置いてからビルドしてください。
C# はゲームの `RailOfMobius_Data\Managed` の DLL を参照してビルドするので、`src` はゲームのフォルダの下の `_jp\src` に置く想定です。

DLL はゲームの中の位置を固定値で持たず、起動時にクラスとメソッドを名前で探します。

`tools/` は訳文の抽出・統合、ボタン画像の生成、確認用の操作に使った Python のスクリプトです。

## ご意見・誤訳の報告

誤訳や不自然な訳に気づいたら、Issues で教えてください。

## クレジット・権利

- Rail of Mobius の権利は原作の権利者（PHOSEPO INC.）にあります。ゲームの画像・文章の権利は原作の権利者にあります。
- 文字の表示には、ゲームに入っている「ほのか丸ゴシック」を使います（配布物には含みません）。
- メニューのボタン画像の文字には Noto Sans JP / Noto Serif JP（SIL Open Font License 1.1）を使っています。
- フックには MinHook（BSD 2-Clause License）を使っています。
