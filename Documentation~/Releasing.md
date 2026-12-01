# リリース手順

1. `package.json` の `version` と `CHANGELOG.md` を更新してコミットする。
2. `vX.Y.Z` のタグを付けて、`main` とタグを push する。
3. 検証用の空プロジェクトに、対象タグのEditorコード・README・CHANGELOG・LICENSEと元の.metaを同期する。READMEの文書リンクとバージョン、GUID重複を確認する。稼働中のアバタープロジェクトの古いコピーから出力しない。
4. `Assets/Kw4r3n/VRCPlayModeBuildSpeedups/` を `VRCPlayModeBuildSpeedups_vX.Y.Z.unitypackage` として書き出す。
5. 書き出したunitypackageを別ディレクトリに展開し、pathnameごとにソースのバイト・GUID・版を対象タグと照合する。スクリプト欠落や余計な旧ファイルがないことを確認する。
6. GitHub の Release `vX.Y.Z` を作り、unitypackage を添付する。
7. unitypackage を `VRCPlayModeBuildSpeedups_vX.Y.Z.zip` に固めて BOOTH にアップロードし、**すべてのバリエーション**に付けて、古いファイルを外す。
8. BOOTH の配布ファイルが新しい版になったか確かめ、商品ページをバックアップする（非公開の booth-shop で）。

   ```sh
   cd ~/Work/Tools/booth-shop
   uv run booth-shop check            # 全バリエーションが OK になるまで 7 を直す
   uv run booth-shop backup --commit
   ```
