# vgmtoolbox
Git svn clone of https://svn.code.sf.net/p/vgmtoolbox/code

・AWBサブキーが設定されている場合の表示(とフォルダ名)

・HiDPI 対応（Per-Monitor V2）

・UTF-8対応(ACBのキュー名等)

## Windows でのビルド

.NET Framework 4.8 Developer Pack と Visual Studio の「.NET デスクトップ開発」を使用します。
Developer PowerShell でリポジトリのルートから実行してください。

```powershell
.\Restore-X64.ps1
MSBuild.exe VGMToolbox.sln /p:Configuration=Release /p:Platform=x64
```

実行ファイルは `VGMToolbox\bin\x64\Release\VGMToolbox.exe` です。
配布時は lib と x64 を含めて出力ディレクトリの構成を維持してください。
x86 は同梱の DLL を使用するため、復元を省略して `/p:Platform=x86` でビルドできます。

復元スクリプトは NuGet から SQLite と 7-Zip、Un4seen から BASS と BASSMIDI を取得し、
SHA-256 を照合します。配布元の ZIP が更新された場合は、リリースの内容を確認してから
スクリプト内のハッシュを更新してください。再配布前に各ライブラリのライセンスを確認してください。

## 表示設定

起動時に Windows のアプリの色設定を読み取ります。固定する場合は
`VGMToolbox.exe.config` の `Theme` を `System` から `Dark` または `Light` に変更して再起動します。
ハイコントラストが有効な場合は Windows の配色を優先します。
ツールが右ペインに収まらない場合はスクロールして操作できます。