# マーブルマッドネス系ギミック集 制作プロセス記録（指示と修正の履歴）

本資料は、Unity（Roll a Ball 発展プロジェクト）において **Primitive（基本図形）の組み合わせ・物理マテリアル・C# スクリプト・シンセ合成サウンド** を用いたマーブルマッドネス系ギミック集（全11種）を、実機プレイ検証を重ねながら段階的に構築・改善した制作過程の記録です。

![ギミックショーケース全体](./images/gimmicks/gimmick_overview.png)
*最終完成版サンプルシーン（`Assets/Scenes/GimmickShowcase.unity`）の全体像*

---

## 開発の全体フロー（9フェーズの反復改善）

```mermaid
flowchart TD
    P1["Phase 1: 基本ギミック8種・Prefab/シーン生成基盤"] --> P2["Phase 2: 脱出可能吸着ゾーン & ベルト見た目刷新"]
    P2 --> P3["Phase 3: 矢印向き修正・スロープ追加・コンベア分離・物理比較キューブ"]
    P3 --> P4["Phase 4: プレイ検証修正（段差反発解消・ラベル重なり・ブレード整理）"]
    P4 --> P5["Phase 5: 物理吸着移動床の追加・スリップ高台化・コンベア速度調整"]
    P5 --> P6["Phase 6: PhysicsMaterial拡張子バグ特定（.physicMaterial）& 引力調整"]
    P6 --> P7["Phase 7: 吸着移動床のスロープ近接減速対応"]
    P7 --> P8["Phase 8: シンセ音響＋音色変調 & 3Dロールオフ修正"]
    P8 --> P9["Phase 9: 教材マニュアル・スクショ生成・GitHub公開"]
```

---

## フェーズ別：指示内容と修正・実装の詳細

### Phase 1：基本ギミック8種と自動生成基盤の構築
- **指示内容**:
  - マーブルマッドネス系の主要ギミックを 3D モデルを使わず Primitive の組み合わせと必要なスクリプトで用意し、Prefab 化したい。
  - 加速装置、吸着トラップ、スリップゾーン、トランポリンなどの物理マテリアル系と、開閉ドアなどのアニメーション系を含め、サンプルシーンで動作確認できるようにする。
- **実装・対応内容**:
  - ランタイムスクリプト 8種＋落下復帰補助を作成（`Assets/Scripts/Gimmicks/`）：
    - `SpeedBooster.cs`（加速装置）
    - `StickyTrap.cs`（吸着トラップ）
    - `SlipZone.cs`（スリップゾーン：参照カウント付きダンピング管理）
    - `Trampoline.cs`（トランポリン：跳躍＋パッド沈み込みアニメ）
    - `SlidingDoor.cs`（開閉ドア：`TimerCycle` と `TriggerProximity` の2モード）
    - `SpinningSweeper.cs`（回転スイーパー：Kinematic `Rigidbody.MoveRotation`）
    - `MovingPlatform.cs`（昇降・往復プラットフォーム：`Rigidbody.MovePosition`）
    - `ConveyorBelt.cs`（コンベアベルト）
    - `FallRespawn.cs`（コース外落下時のスタート位置復帰）
  - エディタツール `MarbleGimmickBuilder.cs` を作成し、URP Lit マテリアル・PhysicsMaterial・8種 Prefab・サンプルシーン `GimmickShowcase.unity` をワンクリックで生成できるようにしました。

---

### Phase 2：脱出可能な吸着ゾーンとベルトコンベアの見た目刷新
- **指示内容**:
  - 脱出可能な吸着ゾーンと、ベルトコンベアらしい見かけのベルトを追加したい。
- **修正・実装内容**:
  - **脱出可能なバランス調整と新規ゾーン追加**:
    - `StickyTrap.cs` は当初の引き寄せ加速度（`18f`）がプレイヤー推進力（`PlayerController.speed = 10f`）より強く脱出困難だったため、`pullAcceleration = 5.5f`、`dampingStrength = 2.5f` へ調整し自力脱出可能にしました。
    - 平面粘着マット型の `StickyZone.cs` と `StickyZone.prefab`（吸盤模様付き）を新規追加しました。
  - **ベルトコンベア刷新**:
    - `ConveyorBelt.cs` にドラム外周に沿って周回するスラット板アニメーションを追加し、`ConveyorBelt.prefab` を駆動ドラム＋縞模様スラット24枚構成へ刷新しました。

---

### Phase 3：模様向き修正・スロープ追加・コンベア分離・物理比較オブジェクト
- **指示内容**:
  1. 加速ゾーンの模様の向きが加速方向と逆なので修正する。
  2. プラットフォームやトランポリンなどが床から高いため、動作確認用のスロープ（Prefab から独立）を配置する。
  3. ベルトコンベアが旧方式と改修後で混在しているため分離し、旧方式も独立した Prefab として残す。
  4. 物理マテリアルの影響を体感できるよう、ダイナミックオブジェクト（キューブ）を配置し、通常床とスリップゾーンでの挙動差を確認できるようにする。
- **修正・実装内容**:
  - **シェブロン矢印の向き修正**: Unity 左手系の Y軸回転方向により進行方向（`+Z`）と逆の `∨` 向きになっていた `SpeedBooster`（±38°）と `ConveyorBelt`（±35°）の回転符号を反転し、`∧` 向きに修正しました。
  - **進入スロープ配置**: `Trampoline`、`ConveyorBelt`、`RollerConveyor`、`MovingPlatform`（縦・横）の手前に `CreateRamp()` でスロープを設置しました。
  - **コンベア新旧分離**: 旧方式の7本ローラー版を独立 Prefab `RollerConveyor.prefab` として切り出し、サンプルシーン上で新旧両方を確認できるようにしました。
  - **比較用ダイナミックキューブ配置**: `HighFriction` を追加し、スタート前方に3種（標準・高摩擦・高反発）の `Rigidbody` キューブ、さらに `SlipZone` 上と横の通常床に比較キューブ（`Cube_OnSlipZone` / `Cube_OnNormalFloor_Compare`）を配置しました。

---

### Phase 4：実機プレイ確認に基づく4点の改善
- **指示内容**:
  1. 水色の床（スリップゾーン）の上のキューブが衝突によりしばらく滑るようにする。
  2. 各ギミックの説明ラベルがスロープやギミックと重ならないように調整する。
  3. 吸着ゾーンで反発方向に力が働いて内部に侵入できない問題を修正する。
  4. 改修後のベルトコンベアに付いている不要な回転ブレードを取り除く。
- **原因特定と修正内容**:
  - **スリップゾーン滑走改善**: `SlipZone.cs` の `slipLinearDamping` / `slipAngularDamping` を `0.0f` にし、氷床の長さを `10m` へ延長。比較キューブを軽量化（`mass = 0.35f`）し、XZ回転固定（`FreezeRotationX | FreezeRotationZ`）で角の引っかかりを防止しました。
  - **ラベル重なり解消**: ギミック手前固定配置を廃止し、各ギミックの脇（レーン外側・隙間）へ `fontSize = 4.2f` で再配置しました。
  - **吸着ゾーン侵入不可の原因解消**: 力計算（引力）ではなく、床プレート（`StickySurface` / `OuterBase`）の厚み `0.1m` による**物理コライダー段差への衝突反発**が原因でした。プレートを `0.01〜0.02m` へ極薄化して床コライダーを外すことで、段差反発なく侵入できるようにしました。
  - **ブレード突起除去**: スラット上の V字突起（`ChevronL` / `ChevronR`）を削除しました。

---

### Phase 5：コンベア再整理・スリップ高台化・物理吸着移動プラットフォーム追加
- **指示内容**:
  1. 5番ローラーコンベアのブレード回転速度を半分に落とす。
  2. 4番コンベアベルトに組み込まれていた回転ブレードを取り除く。
  3. 2番スリップゾーン上で比較用キューブが滑り落ちるまで進むようにする。
  4. 11・12番に加え、接地したボールをオブジェクト階層（`SetParent`）で固定せず、回転抑制・摩擦低減・引力などで物理的に吸着連動させる移動プラットフォームを追加する。
- **原因特定と修正内容**:
  - **4番に残っていた回転ブレードの正体**: `DriveDrum`（Z軸90°傾けた `Cylinder`）が `rollers` リストに登録されており、`ConveyorBelt.Update()` でローカル `Vector3.right` 軸回りに水平プロペラ回転していたことが判明しました。4番からは `rollers` 登録とコライダーを完全に外し、5番 `RollerConveyor` には `rollerSpinMultiplier = 0.5f` を導入して回転速度を半減させました。
  - **スリップゾーンの高台化**: `SlipZone_Sample` を進入スロープ付きの高台（`SlipZone_Pedestal`, 高さ `0.45m`）に設置し、奥端から通常床へ物理的に滑り落ちる構造へ変更しました。
  - **物理吸着移動プラットフォーム追加**: `StickyMovingPlatform.cs` / `StickyMovingPlatform.prefab` を新規作成しました。
    - デッキに `SlipperyIce`（低摩擦）を設定し、床移動がボールに逆回転スピンを与えるのを防止。
    - 乗車中は `-transform.up * adhesionGravity`（引力）＋ `gripAngularDamping` / `angularBrakeRate`（回転抑制）＋ 相対水平速度ダンピング（`relativeFollowDamping`）を適用し、無操作時はプラットフォームと連動・入力すれば自力で降りられる物理連動を実現しました。

---

### Phase 6：物理吸着の引力調整と PhysicsMaterial 拡張子バグの解決
- **指示内容**:
  1. 吸着式移動プラットフォームの引力を少し下げる。
  2. スリップゾーンとキューブの摩擦係数を下げ、ゾーンから落ちるまで滑るようにする。
  3. （再確認後）摩擦係数が低いはずなのにキューブが滑り落ちない原因を調査して対処する。
- **原因特定と修正内容**:
  - **引力軽減**: `StickyMovingPlatform.cs` の `adhesionGravity` を `22f → 10f`（あわせて `gripAngularDamping: 12f`、`angularBrakeRate: 8f`、`relativeFollowDamping: 6f`）へ調整しました。
  - **滑り落ちない根本原因の特定**:
    - 生成済みの PhysicsMaterial ファイルおよび `.meta` ファイルを直接調査したところ、全4ファイルが **`DefaultImporter`** 扱いとなり、YAML 内がデフォルト値（`m_DynamicFriction: 0.6`, `m_StaticFriction: 0.6`, `m_Bounciness: 0`）のまま保存されていたことを発見しました。
    - 原因は拡張子を **`.physicsMaterial`**（`s` あり）で作成していたことにあり、Unity 標準拡張子である **`.physicMaterial`**（`s` なし）へ変更するとともに、`CreateAsset` 前への値設定＋`SerializedObject` 経由のプロパティ確定＋`AssetDatabase.SaveAssetIfDirty` を実装して完全に解消しました。
  - `SlipZone.cs` の滑走アシストも閾値 `speed > 0.02f`・`slideAssistAcceleration = 6.0f` へ調整し、衝突後に端まで滑り落ちる挙動を実現しました。

---

### Phase 7：吸着プラットフォームのスロープ近接減速対応
- **指示内容**:
  - 13番の吸着プラットフォームについて、スロープに近接時は速度を落として乗りやすくする。
- **修正・実装内容**:
  - `StickyMovingPlatform.cs` に `startDwellDuration = 1.2f`（スロープ側での停止待機時間）と `startSlowPower = 2.0f`（べき乗イージング指数）を追加しました。
  - 停止待機と `Mathf.Pow(baseWave, startSlowPower)` を速度 0 で滑らかに接続し、スロープにそっと近づいて停車し、ゆっくり離れる動きを実現しました。

---

### Phase 8：シンセ合成サウンド＋作用音色変調と 3D 音響距離バグの修正
- **指示内容**:
  1. 各ギミックに動作状況を反映した作動音と、衝突・吸着・摩擦などイベント発生時のサウンドをシンセ合成で用意し、ボールが受けた作用に応じて音色が影響を受けるように工夫する。
  2. （再確認後）3D音響の距離設定を `1` や `2` にしてもカメラとの距離が反映されず常に聞こえてくる問題を調査・対処する。
- **実装と修正内容**:
  - **シンセ合成＆リアルタイム音色変調**:
    - `GimmickAudioSynthesizer.cs` で 18 種類の 16bit PCM WAV を波形合成（サイン・三角・ノコギリ・FM変調・ノイズフィルタ・シームレスループクロスフェード）。
    - `GimmickAudioController.cs` で `Audio_Operating` / `Audio_Interaction` / `Audio_Event` の 3チャンネルを子 GameObject に分離し、`AudioSource.pitch` と `AudioLowPassFilter`（`cutoffFrequency` / `lowpassResonanceQ`）を速度・衝撃・抵抗量に応じてリアルタイム変調しました。比較キューブにも `DynamicImpactAudio.cs` を付与しました。
  - **3D 音響の距離設定が効かない原因と修正**:
    1. `spatialBlend = 0.75f` だったため、25% の 2D 音が距離減衰せず鳴り続けていた → **`1.0f`（完全3D）** に変更。
    2. `AudioRolloffMode.Logarithmic` は `maxDistance` 外でも音量が `minDistance / maxDistance` にクランプされ 0 にならない仕様だった（`min=1, max=2` だと 50% の大音量で常時鳴る）→ **`AudioRolloffMode.Linear`** に変更し `maxDistance` 外を完全無音化。
    3. `Awake()` 時のみ距離設定をコピーしていた → `Update()` 内で **`SyncSpatialSettings()`** を呼び出し、Play 中の Inspector 変更も即座に反映。基準値も俯瞰カメラ距離（約 14.1m）に合わせて `minDistance = 12f` / `maxDistance = 28f` へ最適化しました。

---

### Phase 9：教材マニュアル整備・スクリーンショット撮影・GitHub 公開
- **指示内容**:
  - 授業教材用マニュアル（各ギミックのスクショ・設定値・実装ポイント＋GitHub からの組み込み手順）を作成する。
  - Git / GitHub CLI を導入し、`Packages/` と `Assets/TextMesh Pro/` を除外して `https://github.com/kobashi/RollaBallAfter` へ Push する。
- **実装・対応内容**:
  - `MarbleGimmickBuilder.cs` に `CaptureManualScreenshots()` と `OpenShowcaseSceneMenu()` を追加（スラット配置計算は `ConveyorBelt.ApplySlatPose()` へ共通化）し、`docs/images/gimmicks/` に全13枚のスクリーンショットを出力しました。
  - [Gimmicks_Manual.md](./Gimmicks_Manual.md) と [README.md](../README.md) を整備しました。
  - MinGit（`2.56.1.windows.2`）と GitHub CLI（`2.106.0`）をユーザー領域へ導入し、既存履歴（`origin/main`）を維持したまま `.gitignore` を調整して Push を完了しました。

---

## 本開発で得られた主な技術的知見（授業向けまとめ）

1. **Unity の PhysicsMaterial 拡張子は `.physicMaterial`（`s` なし）**: クラス名は Unity 6 で `PhysicsMaterial` に統一されましたが、アセット拡張子は `.physicMaterial` でないとネイティブインポータが機能しません。
2. **コライダーの微細な段差（0.1m）が侵入を阻む**: ボール転がりゲームでは床ギミックの見た目プレートにそのまま BoxCollider を残すと縁で跳ね返るため、極薄化やコライダー分離が有効です。
3. **親子階層に頼らない物理吸着**: `SetParent` を使わずとも、低摩擦化＋回転ブレーキ＋垂直引力＋相対速度ダンピングの組み合わせで「乗ったまま運ばれ、入力で降りられる」挙動を作れます。
4. **3D Audio の `Logarithmic` vs `Linear`**: `Logarithmic` は `maxDistance` 以降で無音にならないため、エリアごとに音を完全に切りたい場合は `Linear`（または `Custom` カーブ）＋ `spatialBlend = 1.0f` を選びます。
5. **作用と音色のリアルタイム連動**: `AudioLowPassFilter` をチャンネル単位で分離してカットオフ周波数・レゾナンスを物理量（速度・負荷）へ結びつけることで、単調な SE 再生を超えたインタラクティブな音響演出が可能になります。
