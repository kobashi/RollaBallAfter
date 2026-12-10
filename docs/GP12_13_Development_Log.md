# GP12・GP13 機能拡張 制作プロセス記録（開発の流れと改善履歴）

本資料は、Roll a Ball 発展プロジェクト（RollaBallAfter）において **GP12（プレイヤーのジャンプ改造・Cinemachineカメラ制御）** および **GP13（隠し階段・振り子ギミック・MovingHead照明＆GodRay・レイマーチング無限空間背景）** の機能を段階的に設計・検証・改善した制作過程の教材記録です。

> **利用方法・Roll a Ball への組み込み手順:** [GP12・GP13 発展機能 利用・組み込みマニュアル](./GP12_13_Manual.md) を参照してください。

![GP12・GP13 ショーケース全体](./images/gp12_13/gp12_13_overview.png)
*完成版サンプルシーン（`Assets/Scenes/GP12_13_StageShowcase.unity`）の全体像*

---

## 開発の全体フロー（8フェーズの反復改善）

```mermaid
flowchart TD
    P1["Phase 1: GP12・GP13の仕様把握とパッケージ準備"] --> P2["Phase 2: 5本柱の基本実装とPrefab・シーン自動生成"]
    P2 --> P3["Phase 3: カメラ距離調整・5番FPS視点・GodRay深度フェード実装"]
    P3 --> P4["Phase 4: レイマーチング 7〜0キー切替と空間密度の最適化"]
    P4 --> P5["Phase 5: カメラ密着バグの原因特定（Deoccluder自己衝突）と修正"]
    P5 --> P6["Phase 6: 接写・落下時の震え抑制＆屋根・洞窟テスト構造追加"]
    P6 --> P7["Phase 7: ジャンプ・着地効果音の合成と衝突速度連動の動的変調"]
    P7 --> P8["Phase 8: ジャンプ噴射パーティクル物理干渉・着地リップルVFX・メニュー一本化"]
```

---

## フェーズ別：課題・原因特定・実装の詳細

### Phase 1：GP12・GP13 要件把握とプロジェクト調査
- **確認事項**:
  - GP12（プレイヤーのジャンプ・接地判定・カメラ追随・効果音/BGM演出）と GP13（Light Shaft / Volumetric Spotlight・ライティング演出・Joint振り子・CollisionAnim隠し階段）の講義教材を確認し、既存リポジトリの実装状況（`InputSystem_Actions` の `Jump` 定義、`PlayerController.cs`、`CameraController.cs`）との差分を整理しました。
  - Unity 6（`6000.3.26f1` / URP `17.3.0`）環境において、`com.unity.cinemachine`（`3.1.3`）を `Packages/manifest.json` へ導入し、Cinemachine 3 系の API（`CinemachineBrain`, `CinemachineCamera`, `CinemachineFollow`, `CinemachineDeoccluder`）を利用できる状態を整えました。

---

### Phase 2：5本柱の初期実装と一括ビルド基盤構築
- **方針と実装内容**:
  1. **Player ジャンプ拡張（`PlayerController.cs` / `InputSystem_Actions.inputactions`）**:
     - `Jump` アクションへマウス右クリック（`<Mouse>/rightButton`）を追加し、Spaceキーと両方でジャンプ可能にしました。
     - `JumpMode`（`Infinite` / `Cooldown` / `Grounded`）を Inspector から切り替え可能にし、`SphereCast` 接地判定・多段ジャンプ回数（`maxAirJumps`）・ジャンプ/着地 SE を調整できるようにしました。
  2. **Cinemachine カメラリグ（`CinemachineCameraRig.cs`）**:
     - `StandardFollow` / `TopDown` / `SideView` / `CloseChase` の複数仮想カメラを Priority 切り替えで制御し、追随方式（`Instant` / `SmoothDamped` / `LockYAxis` / `StepYAxis`）や障害物回避（`CinemachineDeoccluder`）を Inspector から切り替えて比較できるようにしました。
  3. **追加ギミック（`HiddenStairs.cs` / `PendulumGimmick.cs`）**:
     - スクリプトベースで段数を自動生成し、プレイヤー接触で段階的にせり出す「隠し階段」と、`KinematicSwing` / `PhysicsHingeJoint` を切り替えられる「振り子」を作成し、Prefab 化しました。
  4. **ステージ照明装置（`StageLightFixture.cs` / `StageLightGroup.cs` / `VolumetricGodRay.shader`）**:
     - Base → Yoke（Pan）→ Head（Tilt）→ Lens + SpotLight + GodRayCone の簡易構成で、点灯パターン（`Steady` / `Blink` / `Pulse` / `Strobe` / `RainbowHSV`）・MovingHead 動作・GodRay ON/OFF・グループ位相差制御を実装しました。
  5. **レイマーチング無限空間背景（`RaymarchingInfiniteSpace.shader` / `RaymarchingSpaceController.cs`）**:
     - URP Skybox シェーダーとして 4 種類の無限空間 SDF パターンを実装し、`RaymarchingSpaceController` からアニメーションや色をリアルタイム制御できるようにしました。
  6. **自動ビルドツール（`GP12_13ShowcaseBuilder.cs`）**:
     - 5種の Prefab とサンプルシーン `GP12_13_StageShowcase.unity` をメニューからワンクリック生成できるようにしました。

---

### Phase 3：カメラ距離調整・5番FPSフォロー追加・GodRay床切断面フェード
- **課題（テストプレイからのフィードバック）**:
  1. デフォルトカメラは 2 番（`TopDown`）にしたい。また 1・3・4 番が近すぎるため、ステージ全体を見渡せる距離に離したい。
  2. 操作方法はそのまま（ワールド XZ 移動）で、ボールを Person 的な視点から操作する FPS フォローカメラが欲しい。
  3. GodRay の光の Cone と床の交差面がくっきり切断された線になっており不自然。調整できるようにしたい。
- **修正・工夫した点**:
  - **デフォルト変更＆5番カメラ追加**: `viewMode` の初期値を `TopDown`（2番）へ変更し、各カメラオフセットを Inspector 上に `Camera Offsets` として露出しました。さらに 5 番 `FirstPersonFollow` を追加し、Player の少し後ろ上方から前方を見据える視点（`CinemachineRotationComposer.TargetOffset` で前方注視）を構築しました。
  - **URP Depth Texture による GodRay ソフトフェード**:
    - `VolumetricGodRay.shader` に `DeclareDepthTexture.hlsl` を組み込み、`SampleSceneDepth` とフラグメント自身の視線深度（`eyeDepth`）の差分からアルファを減衰させる `_SoftDepthFade` を実装しました。これにより床や壁との交差線が自然に溶け込みます。
    - `Mobile_RPAsset.asset` の `m_RequireDepthTexture` とカメラの `requiresDepthOption = On` を有効化し、品質設定に関わらず深度フェードが機能するよう担保しました。
    - Inspector から `godRaySoftDepthFade` / `godRayEdgeSoftness` / `godRayLengthFade` を調整可能にしました。

---

### Phase 4：レイマーチングのキー切り替え対応とパターン密度調整
- **課題**:
  - 基本パターンを `7` / `8` / `9` / `0` キーで切り替えたい。
  - テスト確認したところ、7 番は空間が寂しく、8 番は密度が高すぎる（再調整後、さらに 7 を少し疎に・8 を密に・9 を疎に調整）。
- **修正・工夫した点**:
  - `RaymarchingSpaceController.cs` に `7`・`8`・`9`・`0` キーでの切り替え処理を追加（カメラ切替の `1`〜`5` キーと干渉しない設計）。
  - `RaymarchingInfiniteSpace.shader` の各パターンを調整：
    - **7番（`InfiniteCubeLattice`）**: 外枠フレームだけでなく中央で逆回転するインナーコアと X/Z グリッドビームを追加し、格子間隔 `4.2` で見通しと立体感を両立。
    - **8番（`CyberTunnelRings`）**: カメラ高さ（`y = 1.5`）にトンネル中心軸を合わせ、半径 `3.0`・リング間隔 `4.5`・外周レール `2.25` で奥行き感のある程よい密度に調整。
    - **9番（`FractalFoldSpace`）**: 反復周期 `8.5`・折りたたみ回数 `3` 回・ボックスサイズ `0.62` へ調整し、フラクタル構造物の間に抜け感を作りました。

---

### Phase 5：カメラ 1・3・4 番が Player に密着する原因の特定と修正
- **課題**:
  - カメラオフセットを離したにもかかわらず、実行すると 1・3・4 番が Player に密着した位置になってしまう。
- **原因特定**:
  - `CinemachineDeoccluder` を付与していた 1・3・4・5 番カメラにおいて、`IgnoreTag` が空・`MinimumDistanceFromTarget` が `0.3f` だったため、カメラから追随対象（Player 中心の `FollowTargetProxy`）への判定が **Player 自身の `SphereCollider`（半径 `0.5f`）に衝突** し、Player 自身を障害物と誤認して手前までカメラを引き寄せていました（2 番 `TopDown` にだけ `CinemachineDeoccluder` が無かったため、2 番だけ正常に離れていました）。
- **修正内容**:
  - `CinemachineCameraRig.cs` と `GP12_13ShowcaseBuilder.cs` の `CinemachineDeoccluder` 設定へ `IgnoreTag = "Player"` と `MinimumDistanceFromTarget = 0.9f` を導入し、Player 自身のコライダーを障害物判定から除外しました。
  - あわせて 5 番カメラのオフセットを `(0, 1.15, -2.6)`、注視オフセットを `(0, 0.75, 4.0)` に調整し、ボールが画面下部に適度に映りつつ前方が見やすい距離感に仕上げました。

---

### Phase 6：接写・落下時の描画震え（ジッター）抑制と屋根・洞窟テスト構造追加
- **課題**:
  1. 5 番カメラや障害物回避による接写時、または落下中に Player 球体が震えるように描画される。
  2. カメラの障害物回避を確認するため、屋根の下や洞窟のような視線を遮るオブジェクトを用意したい。
- **原因特定**:
  1. `PlayerSet.prefab` の `Rigidbody` で `m_Interpolate` が `0`（補間なし）になっており、50Hz の物理ステップと描画フレームレートのズレが近接・高速落下時にそのまま震えとして現れていました。
  2. `CinemachineCameraRig.LateUpdate()`（実行順 0）と `CinemachineBrain.LateUpdate()`（実行順 0 / `SmartUpdate`）が競合し、追随プロキシの更新が 1 フレーム遅れるケースがありました。
  3. `CinemachineDeoccluder.AvoidObstacles.SmoothingTime` が `0` で、遮蔽解除時に微振動が起きやすい設定でした。
- **修正・実装内容**:
  - **描画震えの根本対策**:
    - `PlayerController.cs`（`enableSmoothInterpolation = true`）および `PlayerSet.prefab`（`m_Interpolate: 1`）で **`RigidbodyInterpolation.Interpolate`** を有効化。
    - `CinemachineCameraRig` に **`[DefaultExecutionOrder(-200)]`** を付与し、`CinemachineBrain` を **`LateUpdate` 同期** に統一。
    - `deoccluderSmoothingTime = 0.1f` と `DampingWhenOccluded` の下限（`0.15f`）を設定して回避時の揺れを抑制。
  - **屋根・洞窟の視線遮蔽テスト構造**:
    - ステージ幅を広げ、左側に 4 本柱＋屋根の **`CameraTestRoof`**、右側に壁・天井・アーチ梁・内部照明付きの **`CameraTestCave`** を追加。
    - 2 番カメラ（`TopDown`）にも `CinemachineDeoccluder`（`deoccludeTopDown` で ON/OFF 可）を追加し、屋根や洞窟の下にボールが入った際のカメラ回避動作を確認できるようにしました。

---

### Phase 7：ジャンプ・着地効果音の追加と衝突速度連動変調
- **課題**:
  - ジャンプと着地の効果音を追加したい。さらに着地音は固定音ではなく、衝突速度に応じて変化させたい（GP12 ステップBの実装）。
- **原因・設計上のポイント**:
  - 当初は `FixedUpdate()` 内の `CheckGrounded()` 変化で着地判定を行っていましたが、物理衝突の瞬間における実際の衝撃速度を正確に得るには `OnCollisionEnter(Collision)` の方が自然で、移動床や坂道への着地も精密に捉えられます。
  - また `jumpAudioSource` 1本だけで着地音用の `AudioSource.pitch` やローパスフィルタを書き換えると、直後のジャンプ音の音色まで影響を受けてしまいます。
- **修正・実装内容**:
  - **`PlayerAudioSynthesizer.cs` による 3 種 WAV 合成**:
    - `player_jump_se.wav`（上昇スイープ）・`player_land_se.wav`（通常着地）・`player_land_heavy_se.wav`（高所落下着地）を 44.1kHz 16bit PCM で生成し、`PlayerSet.prefab` へ自動接続する仕組みを構築。
  - **`OnCollisionEnter` 法線射影による衝突速度算出**:
    - `groundLayer` かつ上向き法線（`contact.normal.y >= landSurfaceMinNormalY`）の接触だけを平均法線 `avgNormal` に集約し、横壁への衝突を除外。`Vector3.Dot(collision.relativeVelocity, avgNormal)` と `relativeVelocity.y` から `impactSpeed` を算出しました。
  - **専用 `LandAudioChannel` による連続変調**:
    - 実行時に子 GameObject `LandAudioChannel`（専用 `AudioSource` ＋ `AudioLowPassFilter`）を生成し、微速（無音）／中速（`landClip`）／高速（`heavyLandClip`）の 3 段階切替に加えて、衝突速度に応じた **音量・ピッチ・ローパス遮断周波数（`900Hz〜16000Hz`）** の連続変調を実装しました。

---

### Phase 8：ジャンプ噴射パーティクル（地面物理干渉）・着地リップル VFX・メニュー一本化
- **課題**:
  1. ジャンプはパーティクルで噴射的に演出し、パーティクルを地面と物理干渉させたい。
  2. 着地時は衝突速度に応じたリップル（衝撃波）VFX を着地面に広げて演出したい。
  3. 効果音のみだったセットアップメニューと音＋VFX統合メニューが重複していたため一本化したい。
- **修正・実装内容**:
  - **ジャンプ噴射パーティクル（`JumpThrusterParticle.shader` / `JumpThrusterVFX.prefab`）**:
    - `PlayerVFXController.PlayJumpThruster()` でボールの回転に影響されないワールド下向き（`Quaternion.Euler(90f, 0f, 0f)`）と `SimulationSpace.World` を採用し、`ParticleSystem.Collision`（`World` / `Collision3D` / `High` 精度 / `Bounce = 0.45` / `Dampen = 0.25`）を有効化して床や段差で粒子が跳ね返り散るようにしました。
    - 地上ジャンプ（シアン・36 粒）と空中ジャンプ（オレンジゴールド・48 粒）で視覚差別化しています。
  - **着地リップル VFX（`LandingRippleVFX.shader` / `LandingRippleEffect.cs` / `LandingRippleVFX.prefab`）**:
    - `OnCollisionEnter` の衝突点平均 `avgPoint` と法線 `avgNormal` に沿って衝撃波クワッド＋放射スパーク粒子を配置し、衝突速度に応じて最大半径（`1.6m〜6.2m`）・持続時間（`0.42s〜0.88s`）・同心円数（`1〜3`重）・色（シアン→オレンジ）・HDR輝度・スパーク数を動的スケーリングしました。
  - **`OnCollisionEnter` での Audio / VFX 独立ディスパッチ**:
    - オーディオクリップ未設定のシーンでも着地 VFX が確実に発動するよう、オーディオ用の早期リターンを外して `impactSpeed` 算出後に Audio と VFX を並列に呼び出す構成に整理しました。
  - **メニュー一本化**:
    - `PlayerAudioSynthesizer.cs` の重複メニュー `Setup Player Jump & Land Audio` を削除し、**`Tools > RollaBallAfter > Setup Player Jump & Land Audio & VFX`** に一本化しました。

### Phase 9：音声付きプレイ解説動画（MP4）の自動収録・改善と残課題
* **音声付き解説動画の実装（Unity Editor 内蔵 `MediaEncoder`）**:
  - ネットワーク制約により `com.unity.recorder` が導入できない環境でも収録できるよう、Unity 標準の `UnityEditor.Media.MediaEncoder` と `GP12_13AudioTap`（`OnAudioFilterRead`）を組み合わせた音声付き MP4 自動収録ツール（`GP12_13VideoRecorder.cs`）を構築しました。
  - 初回録画で発生した「進行が早すぎる」「途中で落下する」課題に対し、`GP12_13DemoDirector.cs` を `WaitForFixedUpdate` ベースの PD 速度制御・速度クランプ・実時間フレーム同期・バックグラウンド 30fps 固定に対応させ、屋根・遮蔽壁・洞窟トンネルの個別回避実演、隠し階段のジャンプ登坂（`UpperPlatform` 到達）、字幕閲覧時間と機能間の「間」を確保した **約 1 分 58 秒（落下 0 回）** の解説動画（`docs/videos/gp12_13_demo.mp4`）として改善・確定しました。
* **要改善事項（既知の課題）**:
  - **振り子アームとカメラ制御の干渉**: 振り子ギミック（`PendulumGimmick`）のアーム（`Rod`）および支柱が `CinemachineDeoccluder` の衝突判定に引っかかり、カメラが寄ったり視界が遮られて振り子本体が見えにくくなる現象が確認されました。アーム・支柱のレイヤー分離（`Collide Against` 除外設定）や近接時フェード処理による改善が今後の課題です。

---

## 本開発で得られた技術的知見まとめ

| 項目 | ハマりどころ・原因 | 解決策・教材としてのポイント |
| :--- | :--- | :--- |
| **`CinemachineDeoccluder` の自己衝突** | `IgnoreTag` 未設定＋`MinimumDistanceFromTarget (0.3)` &lt; ボール半径 `(0.5)` で自身のコライダーを壁と誤認 | **`IgnoreTag = "Player"`** とターゲット半径より大きい最小距離（`0.9m`）を設定する |
| **接写・落下時の震え（ジッター）** | 50Hz 物理座標の未補間（`Interpolate = None`）＋ `LateUpdate` 実行順の競合 | **`RigidbodyInterpolation.Interpolate`** ＋ **`[DefaultExecutionOrder(-200)]`** ＋ `Brain` の `LateUpdate` 統一 |
| **半透明ビームの床切断面** | 深度テストのみでは不透明床との交差面に硬い線が出る | URP **`DeclareDepthTexture.hlsl`** でシーン深度との差分を取りソフトフェードさせる |
| **照明の色・強度の個別変更** | `renderer.material` を書き換えるとマテリアル複製・メモリリークの原因になる | **`MaterialPropertyBlock`** を用い、共有マテリアルのまま灯体ごとに色・発光・GodRay強度を反映 |
| **Skybox レイマーチングの空間設計** | 空間周期が広すぎると空虚になり、狭すぎると画面が埋まる | `Repeat3D` 周期と構造サイズ（フレーム＋コア＋ビーム等）のバランスを取り、距離フォグで奥行きを演出 |
| **着地音の衝突速度連動** | 接地判定ベースでは衝撃の強さが取れず、単一 `AudioSource` ではジャンプ音と干渉 | **`OnCollisionEnter` 法線射影** で速度取得し、専用 **`LandAudioChannel`**（`AudioLowPassFilter`付）で動的変調 |
| **回転球体からの噴射＆地面物理干渉** | ボールの子オブジェクトのまま回転すると噴射方向が転がりで狂う | 発射時にワールド下向き姿勢（`Euler(90,0,0)`）固定＋**`SimulationSpace.World`**＋**`ParticleSystem.Collision`** |
| **衝突速度連動リップル VFX** | 毎回マテリアル複製すると負荷・リークが増え、床平行配置でないと浮きや埋まりが起きる | **加算プロシージャルシェーダー**＋**`MaterialPropertyBlock`**＋接触法線 `FromToRotation` と微小オフセット |
