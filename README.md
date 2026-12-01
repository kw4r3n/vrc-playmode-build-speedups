# VRC Play Mode Build Speedups

[日本語](#日本語) | [English](#english)

## 日本語

NDMF・VRCFury・AAOを使ったVRChatアバターで、プレイモード突入時のビルドを短くするエディタ拡張です。アップロードではビルド用の複製に作用します。プレイモードでは、そのセッションのシーン上のアバターに作用することがあります。Prefabや編集モードのシーンに変更を保存する機能はありません。

| ツール | 内容 | 効果の例 |
| --- | --- | --- |
| Skip Optimizers In Play Mode | プレイモードではAAOのTrace and OptimizeとAvatar Compressorを外す | 14.6秒→6.8秒 |
| Skip NDMF Optimizing In Play Mode | プレイモードでNDMFの最適化フェーズを省く | 7.4秒→6.2秒 |
| Clear Root Animator Controller On Build | ビルド時にルートAnimatorのコントローラーを外す | 32.5秒→29.8秒 |
| Log Play Mode Build Time(おまけ) | プレイモード突入時間と、NDMF・VRCFuryなどの内訳をコンソールに出す | — |

効果は、Linuxでstackcacheを有効、Enter Play Mode Optionsを無効にし、VRCFury・GoGoLoco・AAOを使ったアバター1体での実測です。今回のレビュー修正後の速度は実Editorでは未計測です。

### 効果が出る条件

NDMFは、Modular AvatarやAAOなどが使っている基盤です。アバターにNDMFとVRCFuryのどちらが入っているかで、効果が変わります。

| ツール | NDMFだけ | VRCFuryだけ | 両方 |
| --- | --- | --- | --- |
| Skip Optimizers In Play Mode | ○ ※1 | — | ○ ※1 |
| Skip NDMF Optimizing In Play Mode | △ ※2 | — | ○ |
| Clear Root Animator Controller On Build | ○ ※3 | — | ○(効果大) |
| Log Play Mode Build Time | ○ | ○ | ○ |

- ※1 AAOのTrace and OptimizeかAvatar Compressorを使っている場合だけ効きます。
- ※2 主に省けるのは、VRCFuryが作り直したコントローラーの複製です。NDMFだけのアバターでは、効果は小さいと見込んでいます(未計測)。
- ※3 ルートのAnimatorにコントローラーが設定されている場合だけ効きます。VRCFuryがあると、そこにVRCFuryの生成したFXが入るので、効果が大きくなります。

NDMFがない場合、NDMFの省略機能は何もしません。ルートAnimatorのコントローラーを外す機能は、NDMFの有無にかかわらず有効です。

### 導入

VPM導入のVRChat SDK 3.5.0以上が必要です（満たさない場合はエラーを出さずメニューごと無効になります）。検証済みはSDK 3.10.5です。旧方式でPackages配下に導入した場合は、旧コピーを外してからunitypackageを導入し、同じasmdefやGUIDの二重導入を避けてください。設定はEditorPrefsでユーザー単位に保存され、プロジェクト間で共有されます。計測のDomain Reload有効設定にも対応します。

[Releases](https://github.com/kw4r3n/vrc-playmode-build-speedups/releases/latest) から `.unitypackage` をダウンロードし、Unityで開いたプロジェクトにインポートしてください。`Assets/Kw4r3n/VRCPlayModeBuildSpeedups/` に入ります。外すときは、このフォルダを削除してください。

計測ツール以外は、導入した時点で有効になります。`Tools > Kw4r3n > VRC Play Mode Build Speedups` の各項目で個別にオン・オフできます。計測ツールは初期状態でオフです。

### Skip Optimizers In Play Mode

プレイモードでの動作確認に、最終品質の最適化は不要です。プレイモードに入るときだけ、ビルド対象から次のコンポーネントを外します。アップロード時は外しません。

- AAO の Trace and Optimize
- Avatar Compressor の Texture Compressor
Remove Mesh By BlendShapeは省略しません。現在の重みが100でも、境界ポリゴンや後続のアニメーションで見た目が変わり得ます。

これらが外れると、次の Skip NDMF Optimizing In Play Mode も働くようになります。AAOの他のコンポーネント(Merge Skinned Meshなど)が残っている場合は、最適化フェーズを通常どおり実行します。

### Skip NDMF Optimizing In Play Mode

VRCFuryは各レイヤーのアニメーターコントローラーを作り直すため、NDMFは最適化フェーズの前にそれらを全部複製し直します。既知の対象コンポーネントがない場合、最適化フェーズの直前でNDMFのビルドを終え、OptimizingとPlatformFinishを省きます。NDMFの前にコンポーネントを確認し、Transforming中に消えたコンポーネントも遮断に使います。

次の場合は、従来どおり最適化フェーズを実行します。

- アップロード時(プレイモード以外)
- 次のツールのコンポーネントがアバターにある: Avatar Optimizer(AAO)、TexTransTool、lilxyzw系ツール、Avatar Compressor、VRCQuestTools、Prefabulous Universal、Meshia、Aoyon、Unisaki、MantisLODEditor
- NDMF内部の構造が想定と違う場合(警告を出して通常どおり実行)

これは最終ビルドとの完全一致を保証する機能ではありません。未知のプラグインの処理も省略される場合があり、見た目や骨構造に差が出る可能性があります。最終動作の確認ではオフにしてください。登録された未知のNDMFプラグインには初回の省略時に警告を出します。これは後段の処理やアバター上の使用を判定するものではありません。

NDMFの内部APIをリフレクションで呼んでいます。NDMF 1.14.8で確認しました。

### Clear Root Animator Controller On Build

VRChatとGesture ManagerはルートのAnimatorのコントローラーを使いません。それでも設定されていると、VRCFuryがそこに生成したFXを入れ、NDMFがそれを別のコントローラーとしてもう一度複製します。ビルド対象のコントローラーを外し、この複製を省きます。アップロード時も有効です。

### Log Play Mode Build Time(おまけ)

オンにすると、プレイモードに入るたびに次のような1行をコンソールに出します。設定やツールの効果を測るときに使ってください。

```
[PlayModeBuildTimer] Entered play mode in 7.4s (avatar builds 1, total 6.0s: NDMF 0.9s, VRCFury 3.5s, other 1.5s, NDMF optimizing 0.0s, after 0.1s)
```

- NDMF: NDMFの前半(Modular Avatarの統合など)
- VRCFury: VRCFuryのビルド
- other: VRCFuryからNDMF最適化フェーズまでの間に動くツール
- NDMF optimizing: NDMFの最適化フック(AAOなど)
- after: 最適化フック後のコールバック。境界と同じ順位の他のフックによって内訳は多少変わります。複数アバターの内訳とtotalは合算です。

計測を正確にするには、比較する設定を交互に切り替えて(A→B→B→A)複数回測ってください。

### あわせて読むもの

- [Linux版Unityの CreateInstance/Instantiate が遅い問題の回避](https://github.com/kw4r3n/unity-linux-stackcache) — Linuxではこちらの効果が最も大きい(約15秒→約6.3秒)
- [ThiccWaterのビルドを速くする修正手順](https://github.com/kw4r3n/vrc-playmode-build-speedups/blob/main/Documentation~/ThiccWater.md)

### 確認した環境

Unity 2022.3.22f1、VRChat SDK 3.10.5、NDMF 1.14.8、Modular Avatar 1.18.7（VRCFuryの当時の正確な版は未確認）

### AIの利用

原因の調査、コード、このREADMEの作成には AI(Anthropic の Claude Code)を使っています。計測と動作確認は「確認した環境」に書いた環境で、実際に行っています。

## English

Editor tools that shorten the build when entering play mode for VRChat avatars that use NDMF, VRCFury and AAO. Uploads use a build clone. Play-mode callbacks may act on the avatar instance in the play-mode scene. These tools do not save changes to prefabs or edit-mode scenes.

| Tool | What it does | Example effect |
| --- | --- | --- |
| Skip Optimizers In Play Mode | Removes AAO Trace and Optimize and Avatar Compressor in play mode | 14.6 s → 6.8 s |
| Skip NDMF Optimizing In Play Mode | Skips NDMF's optimizing phase in play mode | 7.4 s → 6.2 s |
| Clear Root Animator Controller On Build | Removes the root Animator's controller during the build | 32.5 s → 29.8 s |
| Log Play Mode Build Time (bonus) | Logs the play-mode entry time with a breakdown for NDMF, VRCFury and the rest | — |

Historical measurements used one avatar with VRCFury, GoGoLoco and AAO on Linux with stackcache enabled and Enter Play Mode Options disabled. Performance after these review fixes has not been measured in the Editor.

### When each tool helps

NDMF is the framework under Modular Avatar, AAO and others. The effect depends on whether the avatar uses NDMF, VRCFury, or both.

| Tool | NDMF only | VRCFury only | Both |
| --- | --- | --- | --- |
| Skip Optimizers In Play Mode | Yes *1 | — | Yes *1 |
| Skip NDMF Optimizing In Play Mode | Small *2 | — | Yes |
| Clear Root Animator Controller On Build | Yes *3 | — | Yes (larger) |
| Log Play Mode Build Time | Yes | Yes | Yes |

- *1 Only when the avatar uses AAO Trace and Optimize or Avatar Compressor.
- *2 What it mainly saves is cloning the controllers VRCFury rebuilt again. On an NDMF-only avatar the gain is expected to be small (not measured).
- *3 Only when the root Animator has a controller. With VRCFury, that controller becomes VRCFury's generated FX, so the gain is larger.

Without NDMF, the NDMF skip tool does nothing. Root-controller removal runs independently of NDMF.

### Install

VRChat SDK 3.5.0 or later installed via VPM is required (otherwise the assembly is disabled silently and no menu items appear); SDK 3.10.5 is the tested version. When migrating from the old Packages installation, remove that copy before importing the unitypackage to avoid duplicate assemblies and GUIDs. Toggles use per-user EditorPrefs shared across projects. Timing state survives Domain Reload.

Download the `.unitypackage` from [Releases](https://github.com/kw4r3n/vrc-playmode-build-speedups/releases/latest) and import it into your project in Unity. It goes to `Assets/Kw4r3n/VRCPlayModeBuildSpeedups/`. To remove it, delete that folder.

Everything except the timer is on once installed. Turn each on or off from `Tools > Kw4r3n > VRC Play Mode Build Speedups`. The timer starts off.

### Skip Optimizers In Play Mode

Play-mode testing doesn't need final-quality optimization. When entering play mode, this removes the following from the avatar being built. Uploads keep them.

- AAO Trace and Optimize
- Avatar Compressor's Texture Compressor
Remove Mesh By BlendShape is retained: current weights of 100 do not guarantee equivalent geometry after later animation or at polygon boundaries.

With these gone, Skip NDMF Optimizing In Play Mode below can work too. If other AAO components remain (Merge Skinned Mesh and so on), the optimizing phase runs as usual.

### Skip NDMF Optimizing In Play Mode

VRCFury rebuilds every playable-layer controller, so NDMF clones all of them again before its optimizing phase. When no known blocker components are present, this ends the NDMF build before Optimizing, also skipping PlatformFinish. Blockers are captured before NDMF transforms components and checked again before ending the build.

The optimizing phase still runs:

- on upload (outside play mode)
- when the avatar has components from Avatar Optimizer (AAO), TexTransTool, lilxyzw tools, Avatar Compressor, VRCQuestTools, Prefabulous Universal, Meshia, Aoyon, Unisaki or MantisLODEditor
- when NDMF's internals don't look as expected (it logs a warning and runs normally)

This preview approximation does not guarantee equivalence to the final build. Unknown plugins may be skipped, changing appearance or bone structure. Disable it when checking final behavior. The first skip warns once per unknown exported NDMF plugin. That diagnostic does not identify its late passes or prove the avatar uses it.

It calls NDMF internals through reflection. Tested with NDMF 1.14.8.

### Clear Root Animator Controller On Build

VRChat and Gesture Manager ignore the root Animator's controller. When one is set anyway, VRCFury puts its generated FX there, and NDMF clones it again as a separate controller. Removing the controller from the avatar being built skips that clone. It also applies to uploads.

### Log Play Mode Build Time (bonus)

When on, every play-mode entry logs a line like this. Use it to measure the effect of a setting or tool.

```
[PlayModeBuildTimer] Entered play mode in 7.4s (avatar builds 1, total 6.0s: NDMF 0.9s, VRCFury 3.5s, other 1.5s, NDMF optimizing 0.0s, after 0.1s)
```

- NDMF: NDMF's first half (Modular Avatar merging and so on)
- VRCFury: the VRCFury build
- other: tools that run between VRCFury and NDMF's optimizing phase
- NDMF optimizing: NDMF's optimizing hook (AAO and so on)
- after: callbacks after that hook. Equal-order callbacks can shift the breakdown slightly. Totals and stages are aggregated across avatars.

For a fair comparison, alternate the settings (A, B, B, A) and measure several times.

### See also

- [Fix for slow CreateInstance/Instantiate in the Linux Unity Editor](https://github.com/kw4r3n/unity-linux-stackcache) — on Linux this has by far the largest effect (about 15 s → 6.3 s)
- [How to speed up the ThiccWater build](https://github.com/kw4r3n/vrc-playmode-build-speedups/blob/main/Documentation~/ThiccWater.md)

### Tested with

Unity 2022.3.22f1, VRChat SDK 3.10.5, NDMF 1.14.8, Modular Avatar 1.18.7 (the exact historical VRCFury version has not been confirmed)

### Use of AI

The investigation, the code, and this README were made with AI (Anthropic's Claude Code). Measurements and testing were done for real on the environment listed under "Tested with".
