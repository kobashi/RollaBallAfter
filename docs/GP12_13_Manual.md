# GP12・GP13 発展機能 利用・組み込みマニュアル（授業教材）

本ドキュメントは、Roll a Ball 発展プロジェクト向けに実装した **GP12・GP13 対応機能群**（Player ジャンプ拡張、Cinemachine 3 カメラリグ、隠し階段・振り子ギミック、MovingHead 照明＆GodRay、レイマーチング無限空間背景）について、**各機能の仕組み・工夫した点・Inspector 設定一覧** および **既存の Roll a Ball プロジェクトへの組み込み手順** をまとめた教材マニュアルです。

> **開発プロセスと不具合修正の記録:** [GP12・GP13 機能拡張 制作プロセス記録](./GP12_13_Development_Log.md) をあわせて参照してください。

![GP12・GP13 ショーケース全体](./images/gp12_13/gp12_13_overview.png)
*サンプルシーン（`Assets/Scenes/GP12_13_StageShowcase.unity`）の全体像*

---

## 目次
1. [ファイル構成](#1-ファイル構成)
2. [Roll a Ball プロジェクトへの組み込み手順書](#2-roll-a-ball-プロジェクトへの組み込み手順書)
   - [2.1 前提環境と Cinemachine パッケージ導入](#21-前提環境と-cinemachine-パッケージ導入)
   - [2.2 パターン A：完成済み Prefab・アセットごと導入する](#22-パターン-a完成済み-prefabアセットごと導入する)
   - [2.3 パターン B：スクリプト＋自動生成ビルダーで一括生成する](#23-パターン-bスクリプト自動生成ビルダーで一括生成する)
   - [2.4 機能別の単体組み込みクイックガイド](#24-機能別の単体組み込みクイックガイド)
3. [各機能の詳細解説と工夫した点](#3-各機能の詳細解説と工夫した点)
   - [3.1 Player ジャンプ機能の拡張（`PlayerController.cs`）](#31-player-ジャンプ機能の拡張playercontrollercs)
   - [3.2 Cinemachine 3 カメラリグ（`CinemachineCameraRig.cs`）](#32-cinemachine-3-カメラリグcinemachinecamerarigcs)
   - [3.3 追加ギミック：隠し階段 ＆ 振り子](#33-追加ギミック隠し階段--振り子)
   - [3.4 ステージ照明装置・MovingHead・GodRay](#34-ステージ照明装置movingheadgodray)
   - [3.5 背景空間演出：レイマーチング無限空間](#35-背景空間演出レイマーチング無限空間)
   - [3.6 ジャンプ噴射パーティクル ＆ 着地リップル VFX（VFX 解説）](#36-ジャンプ噴射パーティクル--着地リップル-vfxvfx-解説)
4. [プレイ解説動画（音声付き MP4）](#4-プレイ解説動画音声付き-mp4)
5. [サンプルシーン実行時の操作キー一覧](#5-サンプルシーン実行時の操作キー一覧)

---

## 1. ファイル構成

| 種別 | パス | 内容 |
| :--- | :--- | :--- |
| **Player 制御** | [`Assets/Scripts/PlayerController.cs`](../Assets/Scripts/PlayerController.cs) | 移動・3モードのジャンプ・`SphereCast`接地判定・滑らか補間 |
| **入力設定** | [`Assets/InputSystem_Actions.inputactions`](../Assets/InputSystem_Actions.inputactions) | `Jump` アクションに Space＋マウス右クリックを割り当て |
| **カメラリグ** | [`Assets/Scripts/Camera/CinemachineCameraRig.cs`](../Assets/Scripts/Camera/CinemachineCameraRig.cs) | 5視点切替・4追随方式・Deoccluder障害物回避 |
| **隠し階段** | [`Assets/Scripts/Gimmicks/HiddenStairs.cs`](../Assets/Scripts/Gimmicks/HiddenStairs.cs) | 接触トリガーで段階的にせり出す階段ギミック |
| **振り子** | [`Assets/Scripts/Gimmicks/PendulumGimmick.cs`](../Assets/Scripts/Gimmicks/PendulumGimmick.cs) | `KinematicSwing` / `PhysicsHingeJoint` 両対応振り子 |
| **照明・背景制御** | [`Assets/Scripts/Lighting/`](../Assets/Scripts/Lighting) | `StageLightFixture.cs`, `StageLightGroup.cs`, `RaymarchingSpaceController.cs` |
| **Player VFX 制御** | [`Assets/Scripts/VFX/`](../Assets/Scripts/VFX) | `PlayerVFXController.cs`（噴射パーティクル・着地リップル）, `LandingRippleEffect.cs` |
| **シェーダー** | [`Assets/Shaders/`](../Assets/Shaders) | `VolumetricGodRay.shader`, `RaymarchingInfiniteSpace.shader`, `JumpThrusterParticle.shader`, `LandingRippleVFX.shader` |
| **Prefab** | `Assets/Prefabs/Camera/`・`Gimmicks/`・`Lighting/`・`VFX/` | `CinemachineCameraRig`, `HiddenStairs`, `PendulumGimmick`, `MovingHeadLight`, `MovingHeadGroup`, `JumpThrusterVFX`, `LandingRippleVFX` |
| **自動生成ビルダー** | [`Assets/Editor/GP12_13ShowcaseBuilder.cs`](../Assets/Editor/GP12_13ShowcaseBuilder.cs) | Prefab・マテリアル・メッシュ・サンプルシーン・スクショ一括生成 |
| **自動デモ＆録画** | [`GP12_13DemoDirector.cs`](../Assets/Scripts/Demo/GP12_13DemoDirector.cs) / [`GP12_13AudioTap.cs`](../Assets/Scripts/Demo/GP12_13AudioTap.cs) / [`GP12_13VideoRecorder.cs`](../Assets/Editor/GP12_13VideoRecorder.cs) | 解説テロップ付き自動デモ再生＆Unity Editor 内蔵 `MediaEncoder` による音声付き MP4 録画 |
| **Player 効果音生成** | [`Assets/Editor/PlayerAudioSynthesizer.cs`](../Assets/Editor/PlayerAudioSynthesizer.cs) | ジャンプ音・通常着地音・強着地音（WAV 3種）の合成と自動設定 |
| **Player 効果音素材** | `Assets/Sounds/player_*.wav` | `player_jump_se.wav`, `player_land_se.wav`, `player_land_heavy_se.wav` |
| **サンプルシーン** | `Assets/Scenes/GP12_13_StageShowcase.unity` | 全機能を組み込んだ動作確認用ステージ |

---

## 2. Roll a Ball プロジェクトへの組み込み手順書

既存の Roll a Ball プロジェクト（Unity 6 / URP / Input System 環境）へ本機能一式を組み込む手順を説明します。

> [!TIP]
> **自作 3D ゲーム（独自プレイヤー・独自ステージ）へ特定モジュールだけを組み込む場合** は、コードレシピ・依存関係表・FAQ をまとめた **[自作ゲームへの組み込みガイド](./CustomGame_Integration_Guide.md)** もあわせて参照してください。

### 2.1 前提環境と Cinemachine パッケージ導入
1. 対象プロジェクトが **Unity 6（URP）** かつ **Input System パッケージ** が有効であることを確認します。
2. **`com.unity.cinemachine`（3.x 系）** をインストールします。
   - **方法1（Package Manager）**: メニュー `Window > Package Manager` → 左上を `Unity Registry` に変更 → `Cinemachine` を検索して `Install`（本教材は `3.1.3` で動作確認済み）。
   - **方法2（`Packages/manifest.json` 追記）**: `dependencies` 内に以下を追加して保存し、Unity Editor でパッケージを解決させます。
     ```json
     "com.unity.cinemachine": "3.1.3",
     ```
3. **URP Depth Texture の有効化（GodRay の床ソフトフェードに必須）**:
   - `Project Settings > Graphics` または使用中の URP Asset（例：`PC_RPAsset` / `Mobile_RPAsset`）の Inspector を開き、**`Depth Texture` にチェック（ON）** を入れます。
   - あわせて、`Main Camera` の `Camera` コンポーネント内の **`Rendering > Depth Texture` が `Use Pipeline Settings` または `On`** になっていることを確認します。

---

### 2.2 パターン A：完成済み Prefab・アセットごと導入する

> [!IMPORTANT]
> **コピー時は必ず対応する `.meta` ファイルも一緒にコピーしてください。**
> Unity は Prefab 内のスクリプト参照・マテリアル参照・メッシュ参照を `.meta` の **GUID** で紐付けています。`.meta` を省くと `Missing Script` やピンク表示が発生します。

1. 本リポジトリの `Assets/` から以下を **`.meta` ごと** 自分の Roll a Ball プロジェクトの `Assets/` へコピーします。
   - `Assets/Scripts/Camera/`（`Camera.meta` 同梱）
   - `Assets/Scripts/Lighting/`（`Lighting.meta` 同梱）
   - `Assets/Scripts/VFX/`（`VFX.meta` 同梱）
   - `Assets/Scripts/Gimmicks/HiddenStairs.cs`（`.meta` 同梱）
   - `Assets/Scripts/Gimmicks/PendulumGimmick.cs`（`.meta` 同梱）
   - `Assets/Shaders/`（`Shaders.meta` 同梱：全 4 シェーダー）
   - `Assets/Meshes/`（`Meshes.meta` 同梱）
   - `Assets/Materials/GP12_13/`（`GP12_13.meta` 同梱）
   - `Assets/Sounds/player_jump_se.wav`, `player_land_se.wav`, `player_land_heavy_se.wav`（各 `.meta` 同梱）
   - `Assets/Prefabs/Camera/`、`Assets/Prefabs/Lighting/`、`Assets/Prefabs/VFX/`、および `Assets/Prefabs/Gimmicks/` 内の `HiddenStairs.prefab` / `PendulumGimmick.prefab`（各 `.meta` 同梱）
2. Player のジャンプ・効果音・VFX・滑らか補間を使う場合は、[`PlayerController.cs`](../Assets/Scripts/PlayerController.cs) と [`InputSystem_Actions.inputactions`](../Assets/InputSystem_Actions.inputactions) をコピーし、Player オブジェクトに `PlayerVFXController` を追加します（あるいは `Assets/Editor/PlayerAudioSynthesizer.cs` と `GP12_13ShowcaseBuilder.cs` を入れてメニュー **`Tools > RollaBallAfter > Setup Player Jump & Land Audio & VFX`** を実行すれば一発で自動接続されます）。
3. **自分のステージシーンへの配置・設定手順**:
   1. **Player の設定**:
      - `Player` オブジェクトの **Tag を `Player`** に設定します（`CinemachineDeoccluder` の自己衝突除外と `HiddenStairs` の反応判定に使用）。
      - `Player` の `Rigidbody` で **`Interpolate` を `Interpolate`** に設定します（または `PlayerController.enableSmoothInterpolation = true` を確認）。
   2. **Main Camera の設定**:
      - 旧来の `CameraController` スクリプトが `Main Camera` に付いている場合は **無効化（または削除）** します（Cinemachine と座標制御が競合するため）。
      - `Main Camera` に **`CinemachineBrain`** コンポーネントを追加し、`Update Method` と `Blend Update Method` を **`Late Update`** に設定します。
   3. **Cinemachine リグの配置**:
      - `Assets/Prefabs/Camera/CinemachineCameraRig.prefab` をシーンへドラッグ＆ドロップします。
      - `CinemachineCameraRig` の Inspector で `Player Target` に `Player`、`Brain` に `Main Camera` の `CinemachineBrain` を割り当てます。
   4. **ギミック・照明の配置**:
      - `HiddenStairs.prefab` / `PendulumGimmick.prefab` / `MovingHeadLight.prefab` / `MovingHeadGroup.prefab` をシーンの好きな位置へ配置します。
   5. **レイマーチング背景の適用**:
      - シーンに空の GameObject を作成して `RaymarchingSpaceController` をアタッチし、`Target Material` に `Assets/Materials/GP12_13/RaymarchingInfiniteSpace.mat` を設定します（`Apply To Render Settings Skybox` を ON にすると背景へ自動反映されます）。
      - `Main Camera` の `Background Type`（Clear Flags）が **`Skybox`** になっていることを確認してください。

---

### 2.3 パターン B：スクリプト＋自動生成ビルダーで一括生成する

既存アセットと GUID を競合せずに自分の環境で Prefab やマテリアルを再生成したい場合は、以下の手順で行います。

1. 以下のスクリプト・シェーダーのみを自分のプロジェクトへコピーします：
   - `Assets/Scripts/PlayerController.cs`
   - `Assets/Scripts/Camera/CinemachineCameraRig.cs`
   - `Assets/Scripts/Gimmicks/HiddenStairs.cs` と `PendulumGimmick.cs`
   - `Assets/Scripts/Lighting/` 内の 3 スクリプト
   - `Assets/Scripts/VFX/` 内の 2 スクリプト（`PlayerVFXController.cs`, `LandingRippleEffect.cs`）
   - `Assets/Shaders/` 内の 4 シェーダー
   - `Assets/Editor/PlayerAudioSynthesizer.cs` と `Assets/Editor/GP12_13ShowcaseBuilder.cs`
2. Unity メニューバーから **`Tools > RollaBallAfter > Build GP12-13 Prefabs & Showcase Scene`** を実行します（既存シーンに Player の音と VFX だけ設定したい場合は **`Tools > RollaBallAfter > Setup Player Jump & Land Audio & VFX`** を実行します）。
3. 自動で `Assets/Prefabs/...`・`Assets/Materials/GP12_13/`・`Assets/Meshes/GodRayCone.asset`・`Assets/Sounds/player_*.wav`・`Assets/Scenes/GP12_13_StageShowcase.unity` が生成されます。その後、パターン A の手順 3 以降と同様に自分のステージへ配置して利用できます。

---

### 2.4 機能別の単体組み込みクイックガイド

特定の機能だけ既存の Roll a Ball シーン（`MiniGame.unity` など）へ足したい場合の最短手順です。

| 導入したい機能 | 必要な設定（最短手順） |
| :--- | :--- |
| **ジャンプ機能のみ** | `PlayerController.cs` を差し替え、`InputSystem_Actions` の `Player > Jump` に `Space` / `Mouse Right Button` をバインド。`Player Input` の Behavior が `Send Messages` になっていることを確認。 |
| **ジャンプ・着地 効果音＆VFX のみ** | `PlayerController.cs`、`Scripts/VFX/`、`Shaders/JumpThrusterParticle` & `LandingRippleVFX`、`Editor/PlayerAudioSynthesizer.cs` & `GP12_13ShowcaseBuilder.cs` を導入し、メニュー **`Tools > RollaBallAfter > Setup Player Jump & Land Audio & VFX`** を実行。 |
| **Cinemachine のみ** | `Main Camera` の旧 `CameraController` を外して `CinemachineBrain` を追加し、`CinemachineCameraRig.prefab` を配置して `Player Target` を指定。 |
| **隠し階段／振り子のみ** | `HiddenStairs.cs` / `PendulumGimmick.cs` と該当 Prefab を配置。`HiddenStairs` は `Player` タグのボールがトリガー範囲に入ると発動。 |
| **照明・GodRay のみ** | `MovingHeadLight.prefab` または `MovingHeadGroup.prefab` を配置。URP Asset で `Depth Texture = ON` にしておくと床との境目が自然にぼけます。 |
| **レイマーチング背景のみ** | `Window > Rendering > Lighting > Environment > Skybox Material` に `RaymarchingInfiniteSpace.mat` を設定し、シーン内の任意オブジェクトに `RaymarchingSpaceController` を追加。 |

---

## 3. 各機能の詳細解説と工夫した点

### 3.1 Player ジャンプ機能の拡張（`PlayerController.cs`）
GP12 で扱う 3 段階のジャンプ制御を 1 つのスクリプトに統合し、ステージのコンセプトに合わせて Inspector から切り替えられるようにしています。

* **主な Inspector 設定**:
  * `Jump Enable`: ステージごとのジャンプ許可／禁止フラグ。
  * `Jump Mode`:
    * `Infinite`（無限ジャンプ：デバッグ・空中遊泳向け）
    * `Cooldown`（`Jump Cooldown` 秒ごとに 1 回ジャンプ可能）
    * `Grounded`（接地時のみジャンプ可能＋`Max Air Jumps` で 2 段ジャンプも設定可）
  * `Ground Check Distance` / `Ground Check Radius`: 接地判定の距離と半径。
  * `Enable Smooth Interpolation`: 開始時に `Rigidbody.interpolation = Interpolate` を自動設定。
  * `Audio Settings`: `Jump Clip`（ジャンプ音）・`Land Clip`（通常着地音）・`Heavy Land Clip`（高所落下着地音）、音量（`Jump Volume` / `Land Volume`）、衝突速度閾値（`Land Min Velocity` / `Heavy Land Velocity` / `Land Max Velocity`）、法線判定閾値（`Land Surface Min Normal Y`）、ピッチ／ローパス変化範囲（`Land Min/Max Pitch`, `Land Min/Max Cutoff`）、クールダウン（`Land Sound Cooldown`）。
  * `VFX Settings`（`PlayerVFXController.cs`）:
    * **ジャンプ噴射パーティクル**: `Ground Jump Particle Count` / `Air Jump Particle Count`（地上／空中ジャンプ粒子数）、`Ground Jump Color` / `Air Jump Color`、`Particle Bounce` / `Particle Dampen`（地面との反射・減衰）、`Particle Collision Layers`。
    * **着地リップル VFX**: `Min/Max Ripple Radius`（衝撃波半径）、`Min/Max Ripple Duration`（拡散時間）、`Light Land Color` / `Heavy Land Color`、`Surface Offset`（着地面からの浮き量）。
* **工夫した点**:
  * **点ではなく球（`SphereCast`）による接地判定**: 単なる 1 本の `Raycast` では球体が坂道や階段の角に乗った瞬間に接地を見落としやすいため、半径 `0.35m` の `SphereCast` で安定した接地判定を実現しています（選択時には Scene ビューに Gizmo 球を表示）。
  * **落下中ジャンプ時の縦速度リセット**: 落下中に空中ジャンプした場合、下向きの負の `linearVelocity.y` を一度 `0` にリセットしてから `AddForce(Vector3.up * jumpPower, ForceMode.Impulse)` を加えることで、常に安定した高さへ跳べるようにしています。
  * **衝突速度に応じた着地SEの動的変化（GP12 ステップB対応）**: `OnCollisionEnter` で床面法線（`contact.normal.y >= Land Surface Min Normal Y`）に対する `collision.relativeVelocity` の衝突速度を算出し、壁との衝突を除外しつつ 3 段階（微速：無音 / 中速：`player_land_se.wav` / 高速：`player_land_heavy_se.wav`）で切り替えます。さらに専用チャンネル（`LandAudioChannel`）の `AudioSource` と `AudioLowPassFilter` により、衝突速度に応じて **音量・ピッチ・ローパス遮断周波数（音色の明るさ）** を連続的に変化させます。
  * **地面と物理干渉するジャンプ噴射パーティクル**: `PlayerVFXController` はボールの回転に影響されないようワールド下向き（`-Y`）で `JumpThrusterVFX` を発射し、`ParticleSystem.Collision`（`World` / `Collision3D` / `High` 精度）を有効化しているため、噴射粒子が地面や階段・坂道にぶつかって跳ね返りながら四方へ散ります。
  * **衝突速度連動の着地リップル VFX**: 着地時の衝突点と床法線に合わせて `LandingRippleVFX`（`LandingRippleVFX.shader` による 1〜3 重の同心円衝撃波＋低角度の放射スパーク粒子）を生成し、衝撃速度に応じて **波紋の最大半径・持続時間・波紋の重数（1〜3重）・色（シアン→オレンジ）・火花数** を動的にスケーリングします（`Tools > RollaBallAfter > Setup Player Jump & Land Audio & VFX` で一括設定可能）。
  * **描画震え防止**: 50Hz の物理演算と描画フレームレートの差によるガタつきを防ぐため、`RigidbodyInterpolation.Interpolate` を有効化しています。

---

### 3.2 Cinemachine 3 カメラリグ（`CinemachineCameraRig.cs`）

| 2番：TopDown（デフォルト視点） | 5番：FirstPersonFollow（Person風視点） |
| :---: | :---: |
| ![2番 TopDown 視点](./images/gp12_13/cam_02_topdown.png) | ![5番 FPS フォロー視点](./images/gp12_13/cam_05_fps_follow.png) |

![屋根・壁・洞窟の視線遮蔽テスト構造](./images/gp12_13/cam_roof_cave.png)
*左：`CameraTestRoof`（屋根）／中央：`CameraObstacleWall`（壁）／右：`CameraTestCave`（洞窟）*

1 つのリグ内に 5 つの `CinemachineCamera` を持ち、**視点切り替え**・**追随方式**・**障害物回避** の基本を Inspector や実行中キー操作で実験できます。

* **5 つの視点（`View Mode` / `1`〜`5`・`C` キー）**:
  1. `StandardFollow` (`1` キー): ステージ全体を見渡す斜め後ろ追随 `(0, 12, -16)`
  2. `TopDown` (`2` キー・**デフォルト**): Roll a Ball 標準の見下ろし追随 `(0, 20, -5)`
  3. `SideView` (`3` キー): 横視点 `(22, 9, 0)`
  4. `WideChase` (`4` キー): 低めの後方チェイス `(0, 6, -13)`
  5. `FirstPersonFollow` (`5` キー): ボールのすぐ後ろ `(0, 1.15, -2.6)` から前方 `(0, 0.75, 4.0)` を見据える Person/FPS 風フォロー視点（操作系はワールド XZ のまま直感的に操縦可能）
* **4 つの追随方式（`Follow Style`）**:
  * `Instant`: ダンピング 0 の即時追随
  * `SmoothDamped`: `TrackerSettings.PositionDamping` による滑らか追随
  * `LockYAxis`: `FollowTargetProxy` の Y 座標を初期値に固定し、ジャンプでカメラが上下しない追随
  * `StepYAxis`: 高低差が `Step Height Y`（初期 `3.0m`）を超えたときだけ段差追随
* **障害物回避（`Obstacle Avoidance`）と工夫した点**:
  * `CinemachineDeoccluder` を用いて `None`（回避なし）／`PullCameraForward`（障害物の手前へ寄せる）／`PreserveCameraHeight`（高さを保って回避）を切り替えられます。
  * **自己衝突バグの防止**: `IgnoreTag = "Player"` と `MinimumDistanceFromTarget = 0.9f` を明示設定し、ボール自身のコライダー（半径 `0.5m`）を壁と誤認してカメラが密着しないようにしています。
  * **ジッター完全抑制**: `[DefaultExecutionOrder(-200)]` でプロキシ座標更新を先行させ、`CinemachineBrain` を `LateUpdate` 同期に統一、さらに `Deoccluder` の `SmoothingTime = 0.1f` で接写時の微振動を抑えています。
  * **屋根・洞窟の検証**: `Deocclude Top Down` を ON にすると、2 番カメラのまま `CameraTestRoof` や `CameraTestCave` の中へ入った際も屋根・天井の手前へカメラが自動で潜り込み、ボールを見失いません。

---

### 3.3 追加ギミック：隠し階段 ＆ 振り子

| 隠し階段（`HiddenStairs`） | 振り子（`PendulumGimmick`） |
| :---: | :---: |
| ![隠し階段ギミック](./images/gp12_13/gimmick_hidden_stairs.png) | ![振り子ギミック](./images/gp12_13/gimmick_pendulum.png) |

* **隠し階段（`HiddenStairs.cs` / `HiddenStairs.prefab`）**:
  * `Step Count`（段数）・`Step Size`・`Step Interval` を指定するだけで `StepsContainer` 配下に階段キューブ（`Kinematic Rigidbody` 付き）を自動生成します。
  * `OnPlayerCollision` モードでは手前のトリガーへプレイヤーが入ると `Stagger Delay` ごとに各段が `Hidden Offset` から滑らかにせり出し、`Resetable` を ON にすると一定時間後に再格納されます。
* **振り子（`PendulumGimmick.cs` / `PendulumGimmick.prefab`）**:
  * `Drive Mode` により以下の 2 方式を Inspector から比較・切り替えできます。
    * `KinematicSwing`: `Mathf.Sin` と `Rigidbody.MoveRotation` による安定した往復スイング（ボールに当たっても軌道が乱れにくい）。
    * `PhysicsHingeJoint`: `HingeJoint` の角度制限と `JointMotor` による物理ベースの振り子駆動。

> [!WARNING]
> **既知の課題・要改善事項（振り子アームとカメラ制御の干渉）**:
> 現在の構成では、振り子のアーム（`Rod`）や支柱が `CinemachineDeoccluder` の障害物判定対象に含まれているため、カメラ位置によってはアームがカメラと干渉して手前寄せが発生し、振り子本体が見えにくくなる場合があります。
> **今後の改善方針**: アーム・支柱を専用レイヤーに分離して `CinemachineDeoccluder` の `Collide Against`（衝突レイヤー）から除外する、またはカメラ接近時に半透明フェードさせるなどの対応が必要です。

---

### 3.4 ステージ照明装置・MovingHead・GodRay

![MovingHead 照明グループと GodRay](./images/gp12_13/lighting_movinghead_godray.png)
*奥の台上に並んだ 4 台の `MovingHeadGroup` と、深度フェードで床に自然に溶け込む GodRay ビーム*

* **灯体構造（`StageLightFixture.cs` / `MovingHeadLight.prefab`）**:
  * `Base` → `YokePan`（Y 軸パン回転）→ `HeadTilt`（X 軸チルト回転）→ `Lens` + `SpotLight` + `GodRayCone`（+Z 方向統一）の階層で構成しています。
  * **点灯パターン（`Pattern`）**: `Steady`（常時点灯）／`Blink`（点滅）／`Pulse`（明滅）／`Strobe`（ストロボ）／`RainbowHSV`（HSV 虹色変化）。
  * **MovingHead 制御（`Moving Mode`）**: `Manual`（角度固定）／`SweepPanTilt`（往復スキャン）／`FigureEight`（8 の字）／`TrackTarget`（指定ターゲット自動追尾）。
* **グループ化制御（`StageLightGroup.cs` / `MovingHeadGroup.prefab`）**:
  * 子灯体を自動収集し、全体の点灯・GodRay ON/OFF・色・パターン・首振りを一括上書きします。`Pattern Phase Step` や `Move Phase Step`、`Hue Step Per Fixture` により、チェイス演出やウェーブ演出をノーコードで作れます。
* **GodRay の工夫（`VolumetricGodRay.shader`）**:
  * **3 重のソフトフェード**: 視線角度による側面ぼかし（Fresnel）・コーン先端への距離減衰（`Length Fade`）・レンズ根元のフェード（`Near Fade`）に加え、**URP Depth Texture による深度交差フェード（`_SoftDepthFade`）** を実装し、床に刺さった部分の硬い切断面を完全に解消しました。
  * **`MaterialPropertyBlock` の採用**: `[ExecuteAlways]` 上で色や強度を灯体ごとに変えても、マテリアルインスタンスを複製・リークさせず高速に描画できます。

---

### 3.5 背景空間演出：レイマーチング無限空間

| `7` キー：`InfiniteCubeLattice` | `8` キー：`CyberTunnelRings` |
| :---: | :---: |
| ![InfiniteCubeLattice](./images/gp12_13/bg_07_lattice.png) | ![CyberTunnelRings](./images/gp12_13/bg_08_tunnel.png) |

| `9` キー：`FractalFoldSpace` | `0` キー：`InfiniteOrbGrid` |
| :---: | :---: |
| ![FractalFoldSpace](./images/gp12_13/bg_09_fractal.png) | ![InfiniteOrbGrid](./images/gp12_13/bg_10_orbgrid.png) |

* **仕組み（`RaymarchingInfiniteSpace.shader` / `RaymarchingSpaceController.cs`）**:
  * URP Skybox シェーダーとして実装し、`Repeat3D`（剰余空間反復）と SDF（Signed Distance Function）を用いて無限に続く 3D 構造空間をレイマーチング（最大 44 ステップ）で描画します。
  * `RaymarchingSpaceController` の Inspector（または実行中の `7`〜`0` キー）から、パターン・進行速度（`Travel Speed`）・回転アニメーション速度（`Animation Speed`）・色相シフト（`Hue Shift Speed`）・空間スケール・フォグ密度・発光強度をリアルタイム調整できます。
* **工夫した点**:
  * カメラを妨げる幾何学メッシュではなく **Skybox として描画** しているため、ステージやカメラとのクリッピングや影の干渉が一切起きず、どの Roll a Ball ステージにも背景マテリアルを差し替えるだけで導入できます。
  * 各パターンは 7（開放感のあるキューブ格子＋コア＋ビーム）・8（トンネル型の奥行きあるリング空間）・9（抜け感のある折り畳みフラクタル建築）・0（脈動オーブ＆クロスグリッド）と視覚密度のバランスを調整しています。

---

### 3.6 ジャンプ噴射パーティクル ＆ 着地リップル VFX（VFX 解説）

| ジャンプ噴射パーティクル（地面物理干渉） | 着地衝撃波リップル VFX（速度連動） |
| :---: | :---: |
| ![ジャンプ噴射パーティクル](./images/gp12_13/vfx_jump_thruster.png) | ![着地衝撃波リップル VFX](./images/gp12_13/vfx_landing_ripple.png) |

#### 1. ジャンプ噴射パーティクル（`JumpThrusterVFX.prefab` / `JumpThrusterParticle.shader`）
* **ワールド姿勢固定による噴射方向制御**:
  * Roll a Ball のボールは移動とともにあらゆる方向へ回転するため、ボールの子オブジェクトとしてパーティクルを配置すると噴射方向が回転に巻き込まれてしまいます。
  * そこで `PlayerVFXController.PlayJumpThruster()` では、発射の瞬間にエミッターを `playerWorldPos + Vector3.up * thrusterSpawnOffsetY`（`-0.45m`）へ移動し、姿勢を **`Quaternion.Euler(90f, 0f, 0f)`**（Cone の射出軸 `+Z` をワールド `-Y` 真下へ向けた姿勢）に固定して `SimulationSpace = World` で `Emit()` しています。
* **地面との物理干渉（`ParticleSystem.Collision`）**:
  * `Collision` モジュールを `Type = World`、`Mode = Collision3D`、`Quality = High`、`Enable Dynamic Colliders = true` に設定し、`Bounce = 0.45`・`Dampen = 0.25` で床や坂道・隠し階段と衝突させます。粒子は床面に当たると四方へ跳ね返り、物理的な接地感が生まれます。
* **プロシージャル加算シェーダー（`JumpThrusterParticle.shader`）**:
  * 外部テクスチャを使わず、UV 中心からの距離 `r` に対して外側減衰 `pow(saturate(1 - r), 2.2)` と高輝度コア `pow(saturate(1 - r * 1.45), 3.0)` を加算合成（`Blend SrcAlpha One`）し、`Stretched Billboard` 描画で推進ジェットの光の尾を表現しています。
  * 地上ジャンプ（シアン・`36` 粒）と空中ジャンプ（オレンジゴールド・`48` 粒）で色と密度を切り替えます。

#### 2. 着地衝撃波リップル VFX（`LandingRippleVFX.prefab` / `LandingRippleVFX.shader` / `LandingRippleEffect.cs`）
* **着地面の法線アライメントと Z ファイティング回避**:
  * `PlayerController.OnCollisionEnter` で上向き接触点（`contact.normal.y >= 0.5f`）の平均座標 `avgPoint` と平均法線 `avgNormal` を算出し、`Quaternion.FromToRotation(Vector3.up, avgNormal)` で坂道や階段の傾きにもぴったり沿うように生成します。床とのチラつき（Z ファイティング）を防ぐため `surfaceOffset = 0.03m` だけ法線方向へ浮かせています。
* **シェーダーによる多重リング衝撃波（`LandingRippleVFX.shader`）**:
  * クワッド 1 枚の UV 空間で `1〜3` 重の同心円リング（`ringPos = _Progress - i * 0.18`）を描画し、ガウス分布の先頭波＋内側の残光トレイル＋外周ソフトフェード（`smoothstep(1.0, 0.82, r)`）＋時間減衰（`(1 - _Progress)^1.35`）を組み合わせています。
  * `LandingRippleEffect` がイージング曲線 `1 - (1 - t)^2` に沿って直径と `_Progress` を **`MaterialPropertyBlock`** 経由で更新するため、複数回連続着地してもマテリアル複製が発生しません。
* **衝突速度に応じた動的スケーリング一覧**:

| 衝突強度（`impactSpeed`） | 波紋最大半径 | 拡散時間 | 同心円数 | カラー／HDR輝度 | 放射スパーク数 |
| :--- | :---: | :---: | :---: | :---: | :---: |
| **微速**（`&lt; 1.5`） | —（発生なし） | — | — | — | — |
| **弱〜中着地**（`1.5 〜 7.5` 未満） | `1.6m 〜 3.8m` | `0.42s 〜 0.64s` | `1 〜 2` 重 | シアン系 / `1.2 〜 2.1` | `8 〜 19` 粒 |
| **強着地**（`7.5 〜 16.0` 以上） | `3.8m 〜 6.2m` | `0.64s 〜 0.88s` | `3` 重 | オレンジ系 / `2.1 〜 3.2` | `19 〜 32` 粒 |

#### 3. 衝突速度連動（Audio ＋ VFX）の処理フロー

```mermaid
flowchart LR
    C["OnCollisionEnter(collision)"] --> F{"groundLayer かつ\nnormal.y >= 0.5 ?"}
    F -- No --> Ign["無視（壁衝突など）"]
    F -- Yes --> V["法線射影で impactSpeed 算出"]
    V --> T{"impactSpeed >= 1.5\n& クールダウン経過 ?"}
    T -- No --> Mute["無音・VFXなし"]
    T -- Yes --> A["LandAudioChannel\n音量・Pitch・LPF変調\n(landClip / heavyLandClip)"]
    T -- Yes --> R["PlayerVFXController\n法線合わせリップル生成\n半径・時間・重数・色・火花"]
```

---

## 4. プレイ解説動画（音声付き MP4）

ジャンプ音・衝突速度別の着地音・地面に跳ね返るパーティクル・Cinemachine カメラ切替・照明・レイマーチング背景の動きを、**音声と日本語解説テロップ付きの実機プレイ動画** として確認できます。

* **動画ファイル**: [`docs/videos/gp12_13_demo.mp4`](./videos/gp12_13_demo.mp4)（`1280×720` / 30fps / 音声付き MP4）

### 動画チャプター構成（約 2 分・1 分 58 秒／各機能の間と字幕閲覧時間を確保した丁寧版）
| チャプター | 内容 |
| :--- | :--- |
| **Chapter 1** | ジャンプ噴射パーティクル（地面物理干渉）＆ 衝突速度連動 着地SE・リップルVFX（通常着地 vs 2段ジャンプ強着地） |
| **Chapter 2** | Cinemachine 3 カメラ 5 視点切り替え（2番 TopDown → 1番 Standard → 3番 Side → 4番 WideChase → 5番 FPSフォローを1視点ずつ解説） |
| **Chapter 3** | 障害物回避を 3 パターン個別に実演（3-1 低い屋根 `CameraTestRoof` → 3-2 遮蔽壁 `CameraObstacleWall` → 3-3 洞窟トンネル `CameraTestCave` 通過） |
| **Chapter 4** | 振り子通過・隠し階段のせり出し〜ジャンプ登坂による上段ステージ移動 ＆ 深度ソフトフェード付き GodRay を放つ MovingHead 照明群 |
| **Chapter 5** | レイマーチング無限空間背景 4 パターン切り替え（`7` / `8` / `9` / `0` キーを1つずつ紹介） |

> [!NOTE]
> 動画内 Chapter 4-1 の振り子紹介シーンでは、上記の既知の課題により振り子のアームがカメラ制御（`CinemachineDeoccluder`）と干渉して見えにくくなっている箇所があります（要改善項目として記録済み）。

### Unity Editor から動画を再録画する手順
本リポジトリでは Unity Editor 標準内蔵の **`UnityEditor.Media.MediaEncoder`**（追加パッケージ不要）と音声タップ（`GP12_13AudioTap`）を用いて、自動デモ再生をそのまま音声付き MP4 として収録できます。
1. Unity Editor 上部メニューから **`Tools > RollaBallAfter > Record GP12-13 Audio-Video Demo (MP4)`** をクリックします。
2. 自動で `GP12_13_StageShowcase.unity` が開いて Play モードに入り、`GP12_13DemoDirector` の実演を音声付きで録画します。
3. 再生終了と同時に自動で Play モードが停止し、`docs/videos/gp12_13_demo.mp4` が書き出されます。

---

## 5. サンプルシーン実行時の操作キー一覧

| キー・入力 | 動作 | 備考 |
| :--- | :--- | :--- |
| **`W` / `A` / `S` / `D` または 矢印キー** | ボールの移動 | どのカメラ視点でも共通のワールド XZ 移動 |
| **`Space` キー または マウス右クリック** | ボールのジャンプ | `PlayerController` の `Jump Mode` に従う |
| **`1` 〜 `5` キー** | カメラ視点の直接切り替え | `2` がデフォルト（`TopDown`）、`5` が FPS 風フォロー |
| **`C` キー** | カメラ視点を順番に切り替え | `1 → 2 → 3 → 4 → 5 → 1 ...` |
| **`7` / `8` / `9` / `0` キー** | レイマーチング背景パターン切替 | `7`:格子 / `8`:トンネル / `9`:フラクタル / `0`:オーブ |
