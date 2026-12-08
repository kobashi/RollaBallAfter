# 自作ゲームへの組み込みガイド（モジュール別レシピ ＆ FAQ）

本ドキュメントは、**Roll a Ball 以外の自作 3D ゲーム（アクション・パズル・プラットフォーマー等）** へ、本リポジトリの **GP12・GP13・VFX モジュール** を必要な機能だけ選んで組み込むための実践ガイドです。

> **関連資料:**
> - 機能仕様と Roll a Ball への標準導入手順：[GP12・GP13 発展機能 利用・組み込みマニュアル](./GP12_13_Manual.md)
> - 設計意図・不具合原因・改善履歴：[GP12・GP13 機能拡張 制作プロセス記録](./GP12_13_Development_Log.md)

---

## 1. 導入前の前提チェックリスト

自作プロジェクトへ組み込む前に、以下 4 点を確認してください。

1. **Unity バージョン・レンダリングパイプライン・入力方式**
   - **Unity 6**（`6000.x`）＋ **URP（Universal Render Pipeline）** を前提としています。
   - 入力は **New Input System**（`UnityEngine.InputSystem`）を使用しています。
2. **Cinemachine 3.x の導入（カメラリグを使う場合）**
   - 本リポジトリは `.gitignore` により `/Packages/` を除外しているため、**GitHub から取得しただけでは `com.unity.cinemachine` は自動インストールされません**。
   - 自作プロジェクトで `Window > Package Manager` → `Unity Registry` から **`Cinemachine`（3.x 系、検証済み `3.1.3`）** をインストールしてください（または `Packages/manifest.json` に `"com.unity.cinemachine": "3.1.3"` を追記）。
3. **URP Depth Texture の有効化（GodRay を使う場合）**
   - `VolumetricGodRay.shader` は床や壁との交差面を滑らかにぼかすため URP の深度テクスチャを参照します。
   - 使用中の URP Asset（`UniversalRenderPipelineAsset`）の Inspector で **`Depth Texture = ON`** にし、`Main Camera` の `Rendering > Depth Texture` も `Use Pipeline Settings` または `On` にしてください。
4. **`.meta` ファイルの同時コピー（Prefab・アセットを使う場合）**
   - Unity の Prefab や Scene はスクリプト・マテリアル・シェーダーの参照を `.meta` 内の **GUID** で管理しています。ファイルやフォルダを自作プロジェクトへコピーする際は、必ず **対応する `.meta` ファイルも一緒に** コピーしてください。

---

## 2. 機能モジュール別の依存ファイル一覧表

全機能を丸ごと導入する必要はありません。自作ゲームで使いたい機能だけを以下の表に従ってコピーできます。

| モジュール | 必須ファイル（`.meta` 同梱） | 任意アセット / 外部依存 | 導入後の初期設定 |
| :--- | :--- | :--- | :--- |
| **1. Player ジャンプ ＆ 速度連動着地SE** | `Assets/Scripts/PlayerController.cs`<br>`Assets/InputSystem_Actions.inputactions` | `Assets/Sounds/player_*.wav`<br>`Assets/Editor/PlayerAudioSynthesizer.cs` | プレイヤーにアタッチし、`Jump` アクションを接続。音を自動生成したい場合はビルダー併用 |
| **2. ジャンプ噴射 ＆ 着地リップル VFX** | `Assets/Scripts/VFX/`<br>`Assets/Shaders/JumpThrusterParticle.shader`<br>`Assets/Shaders/LandingRippleVFX.shader` | `Assets/Prefabs/VFX/`<br>`Assets/Materials/GP12_13/JumpThrusterParticle.mat`<br>`Assets/Materials/GP12_13/LandingRippleVFX.mat` | 自作キャラに `PlayerVFXController` を追加し、スクリプトから `PlayJumpThruster` / `PlayLandingRipple` を呼ぶ |
| **3. Cinemachine 3 カメラリグ** | `Assets/Scripts/Camera/CinemachineCameraRig.cs`<br>`Assets/Prefabs/Camera/CinemachineCameraRig.prefab` | **`com.unity.cinemachine` (3.x)** | `Main Camera` に `CinemachineBrain`（`LateUpdate`）を追加し、リグの `Player Target` を設定 |
| **4. 隠し階段ギミック** | `Assets/Scripts/Gimmicks/HiddenStairs.cs`<br>`Assets/Prefabs/Gimmicks/HiddenStairs.prefab` | `Assets/Materials/GP12_13/HiddenStairStep.mat` | ステージへ配置し、反応させたいプレイヤーの Tag（初期 `"Player"`）を合わせる |
| **5. 振り子ギミック** | `Assets/Scripts/Gimmicks/PendulumGimmick.cs`<br>`Assets/Prefabs/Gimmicks/PendulumGimmick.prefab` | `Assets/Materials/GP12_13/Pendulum*.mat` | ステージへ配置し、安定軌道なら `KinematicSwing`、物理駆動なら `PhysicsHingeJoint` を選択 |
| **6. MovingHead 照明 ＆ GodRay** | `Assets/Scripts/Lighting/StageLightFixture.cs`<br>`Assets/Scripts/Lighting/StageLightGroup.cs`<br>`Assets/Shaders/VolumetricGodRay.shader`<br>`Assets/Meshes/GodRayCone.asset`<br>`Assets/Prefabs/Lighting/` | `Assets/Materials/GP12_13/GodRayBeam.mat`, `Fixture*.mat`<br>URP `Depth Texture = ON` | `MovingHeadLight` または `MovingHeadGroup` を配置し、Inspector で点灯パターン・首振り・GodRay を調整 |
| **7. レイマーチング無限空間背景** | `Assets/Scripts/Lighting/RaymarchingSpaceController.cs`<br>`Assets/Shaders/RaymarchingInfiniteSpace.shader` | `Assets/Materials/GP12_13/RaymarchingInfiniteSpace.mat` | `Main Camera` の `Clear Flags = Skybox` にし、任意オブジェクトの `RaymarchingSpaceController` でパターン制御 |

> [!TIP]
> **一括セットアップメニューを使う場合:** `Assets/Editor/PlayerAudioSynthesizer.cs` と `Assets/Editor/GP12_13ShowcaseBuilder.cs` も一緒にコピーしておくと、Unity メニュー **`Tools > RollaBallAfter > Setup Player Jump & Land Audio & VFX`** で必要なマテリアル・WAV・Prefab・`Player` への接続を一括で自動構築できます。

---

## 3. 自作ゲームへの組み込みレシピ（コード例付き）

### レシピ A：自作キャラクターから VFX だけ呼び出す
すでに自前のキャラクター制御スクリプト（例：`MyCharacterController.cs`）がある場合でも、`PlayerController.cs` に置き換えずに **VFX だけ呼び出す** ことができます。

1. 自作キャラクターの GameObject に `PlayerVFXController` をアタッチします。
2. Inspector で `Jump Thruster Prefab` に `JumpThrusterVFX.prefab`、`Landing Ripple Prefab` に `LandingRippleVFX.prefab` を割り当てます（未割り当てでもランタイムフォールバックで生成されます）。
3. 自作スクリプトから以下のように呼び出します。

```csharp
using UnityEngine;
using RollaBallAfter.VFX;

public class MyCharacterVFXHook : MonoBehaviour
{
    public PlayerVFXController vfx;
    public LayerMask groundLayer = ~0;

    void Awake()
    {
        if (vfx == null) vfx = GetComponent<PlayerVFXController>();
    }

    // 自作ジャンプ処理の直後に呼ぶ
    public void OnMyJump(bool isAirJump)
    {
        if (vfx != null)
        {
            vfx.PlayJumpThruster(transform.position, isAirJump);
        }
    }

    // 衝突時に床法線方向の衝突速度を測ってリップルを出す
    void OnCollisionEnter(Collision collision)
    {
        if (vfx == null) return;
        if ((groundLayer.value & (1 << collision.gameObject.layer)) == 0) return;

        Vector3 normalSum = Vector3.zero;
        Vector3 pointSum = Vector3.zero;
        int count = 0;

        for (int i = 0; i < collision.contactCount; i++)
        {
            var cp = collision.GetContact(i);
            if (cp.normal.y >= 0.5f)
            {
                normalSum += cp.normal;
                pointSum += cp.point;
                count++;
            }
        }
        if (count == 0) return;

        Vector3 avgNormal = normalSum.normalized;
        Vector3 avgPoint = pointSum / count;
        float impactSpeed = Mathf.Abs(Vector3.Dot(collision.relativeVelocity, avgNormal));

        if (impactSpeed >= 1.5f)
        {
            vfx.PlayLandingRipple(avgPoint, avgNormal, impactSpeed, 1.5f, 7.5f, 16.0f);
        }
    }
}
```

---

### レシピ B：自作ゲームに Cinemachine 3 カメラリグを導入する
1. `Main Camera` から既存の自前カメラ追随スクリプトを外し、**`CinemachineBrain`** コンポーネントを追加します。
2. `CinemachineBrain` の `Update Method` と `Blend Update Method` を両方 **`Late Update`** に設定します。
3. `CinemachineCameraRig.prefab` をシーンに配置し、Inspector で以下を設定します。
   - **`Player Target`**: 自作プレイヤーの `Transform`
   - **`Brain`**: `Main Camera` の `CinemachineBrain`
   - **`Ignore Tag`**: 自作プレイヤーの Tag（例：`"Player"`）。**空のままだとカメラが自機のコライダーに衝突して密着してしまうため必須です。**
   - **`Minimum Distance From Target`**: 自機コライダー半径より大きい値（例：ボール半径 `0.5m` なら `0.9m` 以上）
   - **`Obstacle Layers`**: 障害物判定したいレイヤー（ピックアップアイテムやトリガー専用レイヤーは除外すると誤作動しません）
4. 自機が `Rigidbody` で動く場合は、描画の震え（ジッター）を防ぐため **`Rigidbody.interpolation = Interpolate`**（`Auto Enable Target Interpolation = true`）を有効にしてください。
5. スクリプトから視点や回避方式をイベントで切り替えたい場合は以下のように呼び出せます。

```csharp
using RollaBallAfter.CameraSystem;

// 例：ボス部屋に入ったら俯瞰カメラに切り替え、普段はFPSフォローにする
cameraRig.SetViewMode(CinemachineCameraRig.CameraViewMode.TopDown);
cameraRig.obstacleAvoidance = CinemachineCameraRig.ObstacleAvoidanceMode.PullCameraForward;
cameraRig.ApplyAllSettings();
```

---

### レシピ C：ステージ演出（MovingHead 照明・GodRay・レイマーチング背景）
1. **MovingHead 照明をステージに配置する**
   - 単独スポット／プレイヤー追尾ライトなら `MovingHeadLight.prefab`、4 台並びのライブ・ゴール演出なら `MovingHeadGroup.prefab` を配置します。
   - `StageLightGroup` の `Group Track Target` に自機やゴールオブジェクトを設定し、`Group Moving Mode = TrackTarget` にすると全灯体がターゲットを自動で追いかけます。
   - 室内ステージ等でビームの床切断面が目立つ場合は、`Group God Ray Soft Depth Fade`（`1.5〜3.0`）を上げるとより柔らかく床に溶け込みます（URP `Depth Texture = ON` 必須）。
2. **レイマーチング無限空間背景を適用する**
   - `Window > Rendering > Lighting > Environment > Skybox Material` に `RaymarchingInfiniteSpace.mat` を設定し、`Main Camera` の `Background Type` を `Skybox` にします。
   - 空のオブジェクトに `RaymarchingSpaceController` を付け、`Apply To Render Settings Skybox = true` と `Target Material` を設定すれば、実行中に **`SetPattern()`** を呼ぶだけでステージ進行やフェーズに合わせて背景空間を切り替えられます。

```csharp
using RollaBallAfter.Lighting;

// 例：ステージクリア時に背景をトンネル空間へ切り替える
spaceController.SetPattern(RaymarchingSpaceController.SpacePattern.CyberTunnelRings);
spaceController.travelSpeed = 6.0f;
```

---

### レシピ D：ギミック（隠し階段・振り子）を自作イベントと連動させる
* **隠し階段（`HiddenStairs`）を自作スイッチ／ボタンで起動する**:
  - `HiddenStairs` の Inspector で `Trigger Mode` を **`Manual`** に変更し、スイッチ押下スクリプトから `TriggerReveal()`（再度戻したい場合は `ResetStairs()`）を呼びます。
  - `Auto Generate Steps = true` にしておけば、`Step Count` / `Step Interval` / `Hidden Offset` を変えるだけで様々な幅・高さの階段を自動構築できます。
* **振り子（`PendulumGimmick`）の使い分け**:
  - **障害物として確実に一定リズムで左右に振りたい場合**: `Drive Mode = KinematicSwing`（ボールの重量に押されず安定した周期で弾き飛ばします）。
  - **物理の衝突リアクション（重さや運動量）を活かしたい場合**: `Drive Mode = PhysicsHingeJoint`（`HingeJoint` モーター駆動でボールの質量と相互干渉します）。

---

## 4. よくあるトラブルと対処法（FAQ）

| 症状 | 原因 | 対処法 |
| :--- | :--- | :--- |
| **`Unity.Cinemachine` のコンパイルエラーが出る** | `com.unity.cinemachine` パッケージが未導入（または 2.x 系が入っている） | Package Manager から **Cinemachine 3.x**（`3.1.3` 等）をインストールする |
| **Prefab を置くと `Missing (Mono Script)` になる** | スクリプトや Prefab コピー時に `.meta` ファイルを抜かして GUID が変わった | 必ず `.meta` ファイルごと再コピーする（またはビルダー `BuildAll` で再生成する） |
| **マテリアルやビームがピンク色になる** | Built-in Render Pipeline のプロジェクトへ URP シェーダーを持ち込んだ | プロジェクトを URP に設定するか、通常オブジェクトは `Standard` シェーダーへ変更する |
| **1・3・4 番カメラが自機に密着して離れない** | `CinemachineDeoccluder` が自機自身のコライダーを障害物と誤認している | `CinemachineCameraRig` の **`Ignore Tag` を自機の Tag（`"Player"`）** にし、`Minimum Distance From Target` をコライダー半径より大きくする |
| **接写（5番カメラ）や落下中に自機が震えて見える** | 物理ステップ（50Hz）と描画フレームの補間・更新順がずれている | 自機の `Rigidbody.interpolation = Interpolate` を ON にし、`CinemachineBrain` の更新を **`LateUpdate`** にする |
| **GodRay のコーンと床の交差線がくっきり硬い** | URP の深度テクスチャが無効で `_SoftDepthFade` が機能していない | URP Asset の **`Depth Texture = ON`** とカメラの `Depth Texture` 設定を有効にする |
| **着地音・着地リップルが全く鳴らない／出ない** | 対象床の Layer が `groundLayer` に含まれていない、または `vfxController` / `AudioClip` 未設定 | `PlayerController` の `Ground Layer` と `Land Min Velocity`（初期 `1.5`）を確認し、メニュー **`Tools > RollaBallAfter > Setup Player Jump & Land Audio & VFX`** を実行する |
