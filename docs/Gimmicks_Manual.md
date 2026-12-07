# マーブルマッドネス系ギミック集 利用・実装マニュアル（授業教材）

本ドキュメントは、Primitive（`Cube` / `Cylinder` / `Sphere`）の組み合わせ・物理マテリアル・スクリプト・シンセ合成サウンドで構成された **11種類のマーブルマッドネス系ギミック** について、利用方法・設定値・実装上の技術ポイント、および **GitHub からスクリプトや素材を取得して自作ステージへ組み込む手順** をまとめた教材マニュアルです。

> **関連資料:** 制作過程の指示と修正履歴・不具合原因のまとめは [ギミック集 制作プロセス記録](./Gimmicks_Development_Log.md) を参照してください。

![ギミックショーケース全体](./images/gimmicks/gimmick_overview.png)
*サンプルシーン（`Assets/Scenes/GimmickShowcase.unity`）の全体像*

---

## 目次
1. [ファイル構成](#1-ファイル構成)
2. [GitHub から取得して自作ステージに組み込む手順](#2-github-から取得して自作ステージに組み込む手順)
3. [共通システム解説（物理マテリアル・アダプティブ音響・アニメーション）](#3-共通システム解説物理マテリアルアダプティブ音響アニメーション)
4. [各ギミックの設定値と実装ポイント（全11種）](#4-各ギミックの設定値と実装ポイント全11種)
   - [4.1 加速装置（SpeedBooster）](#41-加速装置speedbooster)
   - [4.2 スリップゾーン（SlipZone）](#42-スリップゾーンslipzone)
   - [4.3 吸着トラップ（StickyTrap）](#43-吸着トラップstickytrap)
   - [4.4 コンベアベルト（ConveyorBelt）](#44-コンベアベルトconveyorbelt)
   - [4.5 ローラーコンベア（RollerConveyor）](#45-ローラーコンベアrollerconveyor)
   - [4.6 トランポリン（Trampoline）](#46-トランポリンtrampoline)
   - [4.7 開閉ドア（SlidingDoor）](#47-開閉ドアslidingdoor)
   - [4.8 脱出可能な吸着ゾーン（StickyZone）](#48-脱出可能な吸着ゾーンstickyzone)
   - [4.9 回転スイーパー（SpinningSweeper）](#49-回転スイーパーspinningsweeper)
   - [4.10 移動プラットフォーム（MovingPlatform）](#410-移動プラットフォームmovingplatform)
   - [4.11 物理吸着移動プラットフォーム（StickyMovingPlatform）](#411-物理吸着移動プラットフォームstickymovingplatform)

---

## 1. ファイル構成

| 種別 | パス | 役割 |
| :--- | :--- | :--- |
| **ランタイムスクリプト** | [`Assets/Scripts/Gimmicks/`](../Assets/Scripts/Gimmicks) | 各ギミック動作・物理制御・3D作用音制御（全11ファイル） |
| **エディタツール** | [`MarbleGimmickBuilder.cs`](../Assets/Editor/MarbleGimmickBuilder.cs) | Prefab・マテリアル・PhysicsMaterial・サンプルシーン・スクショ一括生成 |
| **シンセ音源生成** | [`GimmickAudioSynthesizer.cs`](../Assets/Editor/GimmickAudioSynthesizer.cs) | ギミック作動音・イベント音（18種WAV）の数学的波形合成 |
| **Prefab（11種）** | `Assets/Prefabs/Gimmicks/` | すぐステージに配置できる完成済みギミックPrefab |
| **物理マテリアル** | `Assets/PhysicsMaterials/` | `SlipperyIce`, `BouncyTrampoline`, `BouncyBumper`, `HighFriction` (`.physicMaterial`) |
| **描画マテリアル** | `Assets/Materials/Gimmicks/` | URP Lit ベースのギミック色分けマテリアル |
| **サウンド素材** | `Assets/Sounds/Gimmicks/` | シンセ合成された18種類のWAVファイル |
| **サンプルシーン** | `Assets/Scenes/GimmickShowcase.unity` | 全11ギミック＋スロープ＋物理比較キューブを配置した動作確認用シーン |

---

## 2. GitHub から取得して自作ステージに組み込む手順

他の Unity プロジェクト（自作ステージ）へ本ギミック集を導入するには、以下の2通りの方法があります。

### 2.1 GitHub からのダウンロード方法
1. リポジトリページ（https://github.com/kobashi/RollaBallAfter）を開き、右上の緑色の **`<> Code`** ボタンをクリックして **`Download ZIP`** を選択し、任意のフォルダへ展開します（またはターミナルで `git clone https://github.com/kobashi/RollaBallAfter.git` を実行します）。
2. まずはそのまま動作を試したい場合は、展開したプロジェクトを Unity Hub から開き、Unity メニューの **`Tools > Marble Gimmicks > Open Showcase Scene`**（または `Build All Prefabs & Sample Scene`）を実行して **Play** ボタンを押してください。

### 2.2 自作プロジェクト（自分のステージ）への組み込み手順

> [!IMPORTANT]
> **必ず `.meta` ファイルも一緒にコピーしてください。**
> Unity はアセット間の参照（Prefab にアタッチされたスクリプト、マテリアル、PhysicsMaterial、AudioClip など）をファイルパスではなく `.meta` ファイル内の **GUID** で管理しています。`.meta` を除いてコピーすると Prefab の参照が `Missing` になります。

#### パターン A：完成済み Prefab ごと導入する（推奨・最速）
エクスプローラー（または Finder）上で、ダウンロードしたプロジェクトの `Assets/` から以下のフォルダを **`.meta` ファイルを含めてそのまま** 自作プロジェクトの `Assets/` へコピーします。

1. **`Assets/Scripts/Gimmicks/`**（`Gimmicks.meta` ごとコピー）
2. **`Assets/Prefabs/Gimmicks/`**（`Gimmicks.meta` ごとコピー）
3. **`Assets/Materials/Gimmicks/`**（`Gimmicks.meta` ごとコピー）
4. **`Assets/PhysicsMaterials/`**（`PhysicsMaterials.meta` ごとコピー）
5. **`Assets/Sounds/Gimmicks/`**（`Gimmicks.meta` ごとコピー）

コピー後、Unity エディタに戻ってコンパイルが完了したら、`Assets/Prefabs/Gimmicks/` 内の任意の Prefab を自分のステージシーンへドラッグ＆ドロップするだけで動作します。

> **レンダリングパイプラインについて:** 同梱の `.mat` ファイルは **URP（Universal Render Pipeline）** 用シェーダーで作成されています。自作プロジェクトが Built-in Render Pipeline でピンク色に表示される場合は、マテリアルの Shader を `Standard` に変更するか、次の「パターン B」の手順で自動生成してください（`MarbleGimmickBuilder` は URP が無い場合自動で `Standard` にフォールバックします）。

#### パターン B：スクリプト＋自動生成ビルダーだけ導入して自作環境で再生成する
既存の素材やプロジェクト設定と衝突させずに一から生成したい場合は、以下のスクリプトのみをコピーします。

1. `Assets/Scripts/Gimmicks/` フォルダ（スクリプト群）をコピー
2. `Assets/Editor/GimmickAudioSynthesizer.cs` と `Assets/Editor/MarbleGimmickBuilder.cs` をコピー
3. 自作プロジェクトが **TextMeshPro** を未導入の場合は、メニュー `Window > TextMeshPro > Import TMP Essential Resources` を1回実行します。
4. Unity メニューバーから **`Tools > Marble Gimmicks > Build All Prefabs & Sample Scene`** を実行すると、現在のプロジェクト環境（URP / Built-in）に合った Material・PhysicsMaterial・WAV音源・Prefab一式が自動生成されます。

### 2.3 自作プレイヤー・ステージ側の前提条件
- **プレイヤー（ボール）側の設定**:
  - `Rigidbody`（`Use Gravity = ON`, `Is Kinematic = OFF`）と `Collider`（通常 `SphereCollider`）がアタッチされていること。
  - ギミック側の `Player Only` オプションを ON にする場合は、ボールの Tag を **`Player`** に設定してください。
- **3D 音響の聴取設定**:
  - カメラ（通常 `Main Camera`）に **`AudioListener`** が付いていること。
  - `MainAudioMixer.mixer` が別プロジェクトに無い場合は、各 Prefab の `GimmickAudioController > Output Mixer Group` を `None`（デフォルト出力）のままにしておけば問題なく再生されます。
- **落下リスポーンの活用**:
  - ステージ下に落ちた際の復帰を簡単に実装したい場合は、プレイヤーに [`FallRespawn.cs`](../Assets/Scripts/Gimmicks/FallRespawn.cs) をアタッチし、`Respawn Point` と `Fall Threshold Y` を設定します。

---

## 3. 共通システム解説（物理マテリアル・アダプティブ音響・アニメーション）

### 3.1 物理マテリアル（PhysicsMaterial）と「比較キューブ」の仕組み
Unity の物理エンジン（PhysX）では、2つのオブジェクトが接触した際の摩擦・反発は **双方の `PhysicsMaterial` の組み合わせ（Combine モード）** で決まります。

![物理マテリアル比較キューブ](./images/gimmicks/gimmick_12_physics_cubes.png)
*スタート前方に配置した 3種類の比較用ダイナミックキューブ（左から標準・高摩擦・高反発）*

| アセット名 | Dynamic / Static Friction | Bounciness | Friction Combine | Bounce Combine | 用途 |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `SlipperyIce.physicMaterial` | `0.0` / `0.0` | `0.0` | `Minimum` | `Minimum` | スリップゾーン・氷キューブ・物理吸着プラットフォーム床 |
| `BouncyTrampoline.physicMaterial` | `0.2` / `0.2` | `0.9` | `Average` | `Maximum` | トランポリンの弾性パッド |
| `BouncyBumper.physicMaterial` | `0.0` / `0.0` | `1.0` | `Minimum` | `Maximum` | 回転スイーパー・高反発キューブ |
| `HighFriction.physicMaterial` | `1.0` / `1.0` | `0.0` | `Maximum` | `Minimum` | 高摩擦テスト用キューブ |

> **教材ポイント（ファイル拡張子と Combine ルール）:**
> - Unity の PhysicsMaterial アセットの拡張子は **`PhysicsMaterial`（クラス名）ではなく `.physicMaterial`（`s` なし）** です。拡張子が異なると `DefaultImporter` 扱いとなり値が正しく保存されません。
> - たとえば床に `SlipperyIce`（摩擦 `0`, `Minimum`）を設定しても、上に乗るオブジェクトとの `Average` を避けるために `Minimum` にしておくことで、相手が標準マテリアルでも低摩擦が優先されます。

### 3.2 作用連動シンセサウンドと 3D 空間音響 ([`GimmickAudioController.cs`](../Assets/Scripts/Gimmicks/GimmickAudioController.cs))
各ギミックは 1つの `GimmickAudioController` 内に **3つの独立したオーディオチャンネル（子 GameObject）** を生成し、それぞれに `AudioSource` と **`AudioLowPassFilter`** を持たせています。

1. **`Audio_Operating`（作動音ループ）**: ギミック自体の動作状況（回転速度・移動速度・ドア開閉など）を連続音で表現。
2. **`Audio_Interaction`（作用・摩擦音ループ）**: ボールが滑っている・吸われている・ベルトで運ばれている間の作用量を連続変調。
3. **`Audio_Event`（イベントワンショット）**: 突入・跳躍・脱出・衝突・ロックなどの瞬間的な効果音を、衝撃量に応じた音色で再生。

**なぜ `AudioLowPassFilter` と子チャンネル分離が必要か？**
- `AudioSource.pitch` を変えるだけでは「再生速度と音程」しか変わりません。`AudioLowPassFilter` の `cutoffFrequency`（明るさ）と `lowpassResonanceQ`（シンセのクセ）をボールの速度や負荷と連動させることで、**「強く作用するほど明るく鋭い音色に開く／抑えられるほど低くこもった音色になる」** 演出が可能になります。
- `AudioLowPassFilter` は同一 GameObject 上の全 `AudioSource` に掛かるため、チャンネルごとに子 GameObject を分離することで作動音とイベント音の音色を独立制御しています。

**3D 空間音響の重要パラメータ（`GimmickAudioController` / `DynamicImpactAudio`）:**

| パラメータ | 初期値 | 説明 |
| :--- | :--- | :--- |
| `Spatial Blend` | `1.0` | `1.0` で完全 3D 音響。`1.0` 未満だと距離に関係なく 2D 成分が常に鳴り続けます。 |
| `Rolloff Mode` | `Linear` | `Logarithmic` は `maxDistance` 外でも音量が `min/max` でクランプされ無音になりません。距離外で完全に消すには `Linear` を使用します。 |
| `Min Distance` | `12` | この距離以内では最大音量で再生されます（俯瞰カメラとプレイヤーの距離約 14m を基準に設定）。 |
| `Max Distance` | `28` | この距離を超えると音量が `0` になります。 |

**各ギミックのアダプティブ／ダイナミックオーディオ対応一覧:**

| ギミック | 作動音・状態連動（`Audio_Operating`） | ボールへの作用による音色変化（`Audio_Interaction` / `Audio_Event`） |
| :--- | :--- | :--- |
| **SpeedBooster** | 待機ハムを再生し、加速中はエネルギー音へ遷移 | 通過速度 `activeBoostEnergy` に応じてピッチ（`0.9→1.65`）とカットオフ（`950→9500Hz`）が開放。突入チャープ音も突入速度に応じて高く明るく変化。 |
| **SlipZone** | 氷の環境シマー音を常時再生 | ゾーン内の最大水平速度 `peakFrameSpeed` に比例して氷擦れ音の音量・ピッチ（`0.75→1.75`）・カットオフ（`800→11000Hz`）が変化（停止すると無音）。 |
| **StickyTrap / StickyZone** | 重くこもった低い待機ドローン（`550〜650Hz`） | 吸着中に脱出しようと動いた速度（抵抗）に応じてカットオフと高いレゾナンス Q（最大 `3.6〜3.8`）が開き唸りが強まる。脱出時は脱出速度に応じたポップ音を再生。 |
| **Trampoline** | 待機無音（イベント特化） | 跳躍で与えた速度変化と元の上下速度（`deltaV + |alongUp|`）から衝撃度を算出し、バウンス音のピッチ（`0.85→1.45`）とカットオフ（`2500→15000Hz`）を変調。 |
| **SlidingDoor** | 移動中（`motionSpeed > 0.01f`）のみ駆動モーター音を鳴らし、開度 `openProgress` に応じてピッチ上昇。両端到達時に開閉でピッチを変えたラッチ音を再生 | 閉じたドア等に衝突した際、相対衝突速度に応じた音量・ピッチ・カットオフで金属打撃音を再生。 |
| **SpinningSweeper** | 回転速度 `angularSpeedDeg` に応じて風切り音のピッチ（`0.65→1.6`）とカットオフを変調 | ボールを弾き飛ばした瞬間の相対衝突速度に応じてバンパー打撃音のピッチ・フィルター・音量を変化。 |
| **MovingPlatform** | 1物理ステップ間の変位から現在速度を求め、サーボ音を変調（折り返し減速で静かになる） | 動作速度の変化がそのまま音の高さ・明るさに反映。 |
| **StickyMovingPlatform** | スロープ前の停車・減速時はサーボ音が静まり、加速時に立ち上がる | 乗降時にボール速度に応じたロック／解除音を再生。乗車中はプラットフォームとの相対速度差（吸着負荷 `maxRelSpeed`）に応じて電磁ホールド音のピッチとレゾナンス Q を変調。 |
| **ConveyorBelt / RollerConveyor** | `beltSpeed` に応じた走行音（スラット用／ローラー用で音源を分離） | ベルト速度とボール速度の差 `|beltSpeed - currentAlong|`（搬送摩擦負荷）が大きいほど、噛み合い音の音量・ピッチ・カットオフが上昇。 |
| **比較用キューブ (`DynamicImpactAudio`)** | 単発衝突音 | 微小接触（相対速度 `0.6` 未満）を除外しつつ、衝突相対速度に応じて打撃音の音量・ピッチ（`0.75→1.45`）・カットオフ（`900→11000Hz`）を変調。 |

---

### 3.3 ギミックのアニメーション制御と設定一覧
本ギミック集では、外部の `.anim` / `.controller` アセット（`Animator`）に頼らず、**スクリプトによるリアルタイム補間（`Update`）と物理ステップ移動（`FixedUpdate`）** でアニメーションを制御しています。これにより、Prefab 単体で完結しつつ Inspector 上から速度・距離・イージングを即座に調整できます。

| ギミック | アニメーションの種類 | 設定パラメータ（初期値） | 実装方式・動きの特徴 |
| :--- | :--- | :--- | :--- |
| **Trampoline** | パッドの沈み込み＆バネ復帰 | `padVisual` (`BouncePad`), `compressAmount` (`0.2`), `recoverSpeed` (`8`) | 跳躍時に `currentCompress` をセットし、`Update` で `Mathf.Lerp` により元のローカル高さへ減衰復帰。 |
| **SlidingDoor** | 左右パネルのスライド開閉 | `leftDoor`, `rightDoor`, `slideDistance` (`1.6`), `moveSpeed` (`4`), `openDuration` (`2.5`), `closedDuration` (`2.0`), `phaseOffset` (`0`) | `Mathf.MoveTowards` で進捗（`0〜1`）を進め、`Mathf.SmoothStep` イージングで発進・停止を滑らかに制御。 |
| **ConveyorBelt** | 24枚スラットのキャタピラ周回 | `beltSlats` (24枚), `beltLength` (`6.6`), `beltCenterY` (`0.22`), `beltRadius` (`0.23`), `beltSpeed` (`6`) | `ApplySlatPose` により、上面直線→前方ドラム半円→下面直線→後方ドラム半円の軌道上を周回移動。 |
| **RollerConveyor** | ローラー群の連続回転 | `rollers` (7本), `rollerRadius` (`0.12`), `rollerSpinMultiplier` (`0.5`), `beltSpeed` (`6`) | `beltSpeed` と半径から回転角速度を算出し、`rollerSpinMultiplier` で回転速度を調整（`0.5` で半減）。 |
| **SpinningSweeper** | ハンマーバーの物理連続回転 | `angularSpeedDeg` (`120`), `localAxis` (`(0, 1, 0)`) | `FixedUpdate` で `Rigidbody.MoveRotation` を使い、物理エンジンに回転速度を正しく認識させて衝突反発を生成。 |
| **MovingPlatform** | コサイン波による往復移動 | `moveOffset` (`(0, 3, 0)`), `cycleDuration` (`4`), `phaseOffset` (`0`) | `0.5 - 0.5 * cos(2πt)` により折り返し端で速度が 0 になり、`Rigidbody.MovePosition` で移動。 |
| **StickyMovingPlatform** | スロープ近接減速＋停車待機付き往復 | `moveOffset` (`(4.5, 0, 0)`), `cycleDuration` (`4`), `startDwellDuration` (`1.2`), `startSlowPower` (`2.0`), `phaseOffset` (`0`) | スロープ側で `startDwellDuration` 秒停止し、`Mathf.Pow(baseWave, startSlowPower)` のべき乗イージングで手前をゆっくり通過。 |

---

## 4. 各ギミックの設定値と実装ポイント（全11種）

---

### 4.1 加速装置（SpeedBooster）
進行方向（ローカル `+Z` / `transform.forward`）へボールを急加速させるブースターパネルです。

![加速装置 SpeedBooster](./images/gimmicks/gimmick_01_speed_booster.png)

#### 主な設定値（[`SpeedBooster.cs`](../Assets/Scripts/Gimmicks/SpeedBooster.cs)）
| パラメータ | 初期値 | 説明 |
| :--- | :--- | :--- |
| `boostAcceleration` | `35` | `OnTriggerStay` 中に継続的に加える加速度（`ForceMode.Acceleration`） |
| `entryImpulse` | `6` | 突入時（`OnTriggerEnter`）に一度だけ加える瞬間的な速度加算（`ForceMode.VelocityChange`） |
| `maxBoostSpeed` | `24` | 加速方向に対する最大速度キャップ（`0` 以下で無制限） |
| `playerOnly` | `false` | `true` にすると `Player` タグを持つオブジェクトのみ加速 |

#### 実装上のポイント
- **質量の影響を受けない加速**: `ForceMode.Acceleration` と `ForceMode.VelocityChange` を使うことで、ボールの質量（`mass`）を変えても加速感が一定になります。
- **速度キャップの内積判定**: `Vector3.Dot(rb.linearVelocity, transform.forward)` で「加速方向成分の速度」だけを取り出して上限判定しているため、横方向に動いているボールも進行方向へしっかり加速できます。
- **音色連動**: ボール速度が速いほど突入チャープ音のピッチとフィルターカットオフが高く開きます。

---

### 4.2 スリップゾーン（SlipZone）
低摩擦の氷面によりブレーキが効きにくくなり、上にあるオブジェクトがツルツル滑るゾーンです。

![スリップゾーン SlipZone と比較キューブ](./images/gimmicks/gimmick_02_slip_zone.png)

#### 主な設定値（[`SlipZone.cs`](../Assets/Scripts/Gimmicks/SlipZone.cs)）
| パラメータ | 初期値 | 説明 |
| :--- | :--- | :--- |
| `slipLinearDamping` | `0` | ゾーン内で一時的に上書きする `Rigidbody.linearDamping` |
| `slipAngularDamping` | `0` | ゾーン内で一時的に上書きする `Rigidbody.angularDamping` |
| `slideAssistAcceleration` | `6` | 動いている物体に対して滑走を維持・延長させる加速度 |
| `maxSlideAssistSpeed` | `12` | 補助加速が効く最高水平速度 |

#### 実装上のポイント
- **複数ゾーン連結時の参照カウント管理**: 複数の `SlipZone` を隣接・重複配置したとき、1つ目から出た瞬間に元の `linearDamping` へ戻してしまうと2つ目のゾーンの効果が消えます。`Dictionary<Rigidbody, OriginalDamping>` に `refCount` を持たせ、**完全にすべてのゾーンから抜けたときだけ元の減衰率を復元**しています。
- **見た目・音色の同期**: 物理ステップ（`FixedUpdate`）と描画フレーム（`Update`）の更新頻度差で滑走音が途切れないよう、一定時間内の最大水平速度を保持して氷擦れ音（`ice_scrape_loop`）のピッチとカットオフを滑らかに変調しています。

---

### 4.3 吸着トラップ（StickyTrap）
中心に向かって引き寄せながら速度を減衰させ、動きを鈍らせる円形の磁力トラップです（自力脱出可能なバランス）。

![吸着トラップ StickyTrap](./images/gimmicks/gimmick_03_sticky_trap.png)

#### 主な設定値（[`StickyTrap.cs`](../Assets/Scripts/Gimmicks/StickyTrap.cs)）
| パラメータ | 初期値 | 説明 |
| :--- | :--- | :--- |
| `pullAcceleration` | `5.5` | 中心へ引き寄せる加速度（`PlayerController.speed = 10` より弱いため自力脱出可能） |
| `dampingStrength` | `2.5` | 水平速度に逆向きに掛ける粘着減衰力 |
| `deadZoneRadius` | `0.25` | 中心付近での振動を防ぐ不感帯半径 |
| `playerOnly` | `false` | `Player` タグ限定フラグ |

#### 実装上のポイント
- **脱出可能性の力学設計**: プレイヤーの移動推進力（`10 m/s²`）に対して引き戻し（`5.5 m/s²`）を小さく保つことで、「重くて引き戻されるが入力し続ければ脱出できる」絶妙なゲームバランスになります。
- **段差反発の防止**: トラップのベース円盤（`OuterBase` / `MagnetCore`）はコライダーを外した極薄プレートにしており、ボールが縁に引っかかって跳ね返されることなく内部へ侵入できます。
- **音色連動**: 中心に引かれながら移動入力で抵抗するほど、レゾナンスの効いた唸り音が強まり、脱出時に速度に応じたポップ音が鳴ります。

---

### 4.4 コンベアベルト（ConveyorBelt）
駆動ドラムに沿って 24 枚のスラット板が循環し、上のオブジェクトを指定方向へ搬送します。

![コンベアベルト ConveyorBelt](./images/gimmicks/gimmick_04_conveyor_belt.png)

#### 主な設定値（[`ConveyorBelt.cs`](../Assets/Scripts/Gimmicks/ConveyorBelt.cs)）
| パラメータ | 初期値 | 説明 |
| :--- | :--- | :--- |
| `beltSpeed` | `6` | ベルトの目標搬送速度（負値で逆走） |
| `acceleration` | `25` | 目標速度に追従させる加速度の上限 |
| `beltSlats` | 24要素 | 周回アニメーションするスラット板リスト |
| `beltLength` / `beltCenterY` / `beltRadius` | `6.6` / `0.22` / `0.23` | キャタピラ周回軌道の直線長・中心高さ・折り返し半径 |

#### 実装上のポイント
- **1周軌道のパラメトリック配置（`ApplySlatPose`）**: 上面直線 → 前方ドラム半円 → 下面直線 → 後方ドラム半円 の全周長 $P = 2L + 2\pi R$ に対する位置 $u$ から各スラットの座標と角度を計算することで、テクスチャスクロールを使わず Primitive だけでベルトの循環を表現しています。
- **物理搬送は速度差フィードバック**: 単に一定力を足し続けると無限加速してしまうため、`diff = beltSpeed - currentAlong` の差分に比例した力を加え、ベルト速度に達したら加速が止まるようにしています。
- **音色連動**: `Mathf.Abs(diff)`（ベルトに引きずられている速度差＝摩擦負荷）が大きいほど噛み合い音が強調されます。

---

### 4.5 ローラーコンベア（RollerConveyor）
回転する 7 本のローラー（ブレード）を備えたクラシックタイプのコンベアです。物理制御は `ConveyorBelt.cs` を共通利用しています。

![ローラーコンベア RollerConveyor](./images/gimmicks/gimmick_05_roller_conveyor.png)

#### 主な設定値（[`ConveyorBelt.cs`](../Assets/Scripts/Gimmicks/ConveyorBelt.cs)）
| パラメータ | 初期値 | 説明 |
| :--- | :--- | :--- |
| `beltSpeed` | `6` | 搬送目標速度 |
| `rollers` | 7要素 | 回転アニメーションさせるローラーリスト |
| `rollerRadius` | `0.12` | 回転角速度の算出基準半径 |
| `rollerSpinMultiplier` | `0.5` | ローラー回転速度の倍率（`0.5` で半分の回転速度） |

#### 実装上のポイント
- **見た目の回転と物理判定の分離**: ローラー側の `Collider` は無効化し、平らな `BedSurface` と `Trigger` で物理搬送を行うことで、回転するローラーの隙間にボールが挟まってガタつく現象を防いでいます。
- **スクリプトの共通利用**: スラットベルト版とローラー版で搬送ロジックを重複させず、`rollers` と `beltSlats` のどちらを設定するかで見た目の動作を切り替えています。

---

### 4.6 トランポリン（Trampoline）
接触したボールを上方向へ大きく跳ね上げ、バウンド時にパッドが沈み込んで戻るアニメーションを行います。

![トランポリン Trampoline](./images/gimmicks/gimmick_06_trampoline.png)

#### 主な設定値（[`Trampoline.cs`](../Assets/Scripts/Gimmicks/Trampoline.cs)）
| パラメータ | 初期値 | 説明 |
| :--- | :--- | :--- |
| `bounceSpeed` | `12` | 上方向（`transform.up`）へ保証する最低跳躍速度 |
| `cooldown` | `0.15` | 連続トリガーによる二重跳躍を防ぐクールダウン時間（秒） |
| `padVisual` | `BouncePad` | バウンド時に下へ沈み込む見た目の Transform |
| `compressAmount` / `recoverSpeed` | `0.2` / `8` | パッドの沈み込み量と復帰速度 |

#### 実装上のポイント
- **落下速度に左右されない安定した跳躍**: `AddForce(Impulse)` だと勢いよく落ちたときと転がり入ったときで跳躍高さがバラつきます。現在の `up` 方向速度 `alongUp` との差分 `bounceSpeed - alongUp` を加算することで、常に一定以上の跳躍高さを保証します。
- **PhysicsMaterial + スクリプトのハイブリッド**: `BouncePad` に `BouncyTrampoline.physicMaterial`（反発 `0.9`）を設定しつつスクリプトで最低初速とクールダウン制御を行うことで、確実な跳躍と視覚・音響フィードバックを両立しています。

---

### 4.7 開閉ドア（SlidingDoor）
左右のパネルがスライド開閉するアニメーションドアです。タイマー自動開閉と接近（感圧）開閉の 2 モードを切り替えて使えます。

![開閉ドア SlidingDoor](./images/gimmicks/gimmick_07_sliding_door.png)

#### 主な設定値（[`SlidingDoor.cs`](../Assets/Scripts/Gimmicks/SlidingDoor.cs)）
| パラメータ | 初期値 | 説明 |
| :--- | :--- | :--- |
| `mode` | `TimerCycle` / `TriggerProximity` | `TimerCycle`: 自動開閉、`TriggerProximity`: 接近時のみ開く |
| `slideDistance` | `1.6` | 左右それぞれのドアパネルが開く距離（m） |
| `moveSpeed` | `4` | 開閉補間の進行速度 |
| `openDuration` / `closedDuration` | `2.5` / `2.0` | `TimerCycle` 時の開放時間・閉鎖時間（秒） |
| `phaseOffset` | `0` | 複数ドアをずらして動かす際の位相オフセット（秒） |

#### 実装上のポイント
- **イージングによる滑らかな開閉**: `Mathf.MoveTowards` で直線進捗 `openProgress`（0〜1）を進め、座標適用時に `Mathf.SmoothStep` を通すことで、発進・停止が滑らかなドアアニメーションになります。
- **親の Kinematic `Rigidbody` による複合衝突判定**: `SlidingDoor` ルートに `Rigidbody (isKinematic = true)` を付けることで、子オブジェクトである左右の `DoorPanel` にボールが衝突した際も親の `OnCollisionEnter` が自動的に呼ばれ、衝突速度に応じた打撃音を鳴らせます。

---

### 4.8 脱出可能な吸着ゾーン（StickyZone）
粘着マット上に入るとダンピングが急増して移動速度が抑えられますが、入力を入れ続けることで通り抜けられるゾーンです。

![吸着ゾーン StickyZone](./images/gimmicks/gimmick_08_sticky_zone.png)

#### 主な設定値（[`StickyZone.cs`](../Assets/Scripts/Gimmicks/StickyZone.cs)）
| パラメータ | 初期値 | 説明 |
| :--- | :--- | :--- |
| `stickyLinearDamping` | `4.0` | ゾーン内の線形減衰率（高いほど粘着して重くなる） |
| `stickyAngularDamping` | `3.0` | ゾーン内の回転減衰率 |
| `maxSpeedInZone` | `3.5` | ゾーン内で許可する最大水平速度（m/s） |
| `mildPullAcceleration` | `1.5` | 中心方向への弱い引き戻し力（`0` で減速のみ） |

#### 実装上のポイント
- **速度クランプ時のY軸保持**: `maxSpeedInZone` で水平速度のみを制限し `vel.y`（重力落下成分）はそのまま残すことで、ジャンプ中や斜面でも不自然な空中停止が起きません。
- **侵入時の段差排除**: 床マット `StickySurface` のコライダーを持たせず、`ShowcaseFloor` と面一に近い薄さ（`0.02m`）で配置することで、進入時に縁へ引っかからず滑らかに減速ゾーンへ入れます。

---

### 4.9 回転スイーパー（SpinningSweeper）
回転するハンマーバーと高反発バンパーでボールを弾き飛ばす動的障害ギミックです。

![回転スイーパー SpinningSweeper](./images/gimmicks/gimmick_09_spinning_sweeper.png)

#### 主な設定値（[`SpinningSweeper.cs`](../Assets/Scripts/Gimmicks/SpinningSweeper.cs)）
| パラメータ | 初期値 | 説明 |
| :--- | :--- | :--- |
| `angularSpeedDeg` | `120` | 回転速度（度/秒、負値で逆回転） |
| `localAxis` | `(0, 1, 0)` | 回転軸（ローカル空間） |
| `extraKnockback` | `6` | 衝突時に放射方向へ追加で与える弾き飛ばし速度 |

#### 実装上のポイント
- **`FixedUpdate` + `Rigidbody.MoveRotation`**: 物理障害物を `Update` で `transform.Rotate` すると、物理エンジンが「瞬間移動」とみなして適切な衝突反発を計算できません。`isKinematic = true` な `Rigidbody` に対して `FixedUpdate` で `rb.MoveRotation` を使うことで、回転速度を物理演算が正しく認識してボールを力強く弾きます。
- **高反発マテリアル併用**: バーと先端球に `BouncyBumper.physicMaterial`（`bounciness = 1.0`, `BounceCombine = Maximum`）を設定し、さらに `extraKnockback` を加えることで爽快な弾かれ方を実現しています。

---

### 4.10 移動プラットフォーム（MovingPlatform）
指定した方向・距離をサイン波で往復するエレベーター／シャトル床です。

![移動プラットフォーム MovingPlatform](./images/gimmicks/gimmick_10_moving_platform.png)

#### 主な設定値（[`MovingPlatform.cs`](../Assets/Scripts/Gimmicks/MovingPlatform.cs)）
| パラメータ | 初期値 | 説明 |
| :--- | :--- | :--- |
| `moveOffset` | `(0, 3, 0)` | 初期位置からの移動オフセット（縦なら `(0, 3.5, 0)`、横なら `(4.5, 0, 0)` など） |
| `cycleDuration` | `4` | 1往復にかかる時間（秒） |
| `phaseOffset` | `0` | 複数台のタイミングをずらす位相オフセット（`0〜1`） |

#### 実装上のポイント
- **`Rigidbody.MovePosition` とコサイン補間**: `0.5f - 0.5f * Mathf.Cos(t * 2π)` により折り返し地点で自然に速度が `0` になり、物理演算ステップ内で `rb.MovePosition` することで上に乗ったオブジェクトの押し上げや接地が安定します。
- **作動音連携**: 1物理ステップ間の変位から現在速度を求め、折り返し付近では静かに、加速中はサーボ音が高く明るくなるよう連動させています。

---

### 4.11 物理吸着移動プラットフォーム（StickyMovingPlatform）
ボールを親子階層（`SetParent`）で固定するのではなく、**引力・回転抑制・低摩擦・相対速度ダンピング** の物理法則だけでプラットフォームの動きへボールを吸着連動させるギミックです。

![物理吸着移動プラットフォーム StickyMovingPlatform](./images/gimmicks/gimmick_11_sticky_moving_platform.png)

#### 主な設定値（[`StickyMovingPlatform.cs`](../Assets/Scripts/Gimmicks/StickyMovingPlatform.cs)）
| パラメータ | 初期値 | 説明 |
| :--- | :--- | :--- |
| `moveOffset` | `(4.5, 0, 0)` | 移動オフセット（サンプルでは `(4.5, 1.5, 0)` で斜め移動） |
| `cycleDuration` | `4` | 往復移動にかかる時間（秒） |
| `startDwellDuration` | `1.2` | スロープ側（初期位置）で停止待機する時間（秒） |
| `startSlowPower` | `2.0` | スロープ近接時の減速カーブ指数（大きいほど手前でゆっくり動く） |
| `adhesionGravity` | `10` | プラットフォーム面へ引き付ける追加引力（m/s²） |
| `gripAngularDamping` | `12` | 乗車中のボールに適用する `angularDamping` |
| `angularBrakeRate` | `8` | 乗車中の角速度を毎秒減衰させるブレーキ係数 |
| `relativeFollowDamping` | `6` | プラットフォーム速度との相対水平速度を抑える追従係数 |

#### 実装上のポイント
1. **なぜ階層固定（`SetParent`）を使わないか**:
   - `SetParent` でボールを子にすると、ボールの回転・慣性・重力挙動とプラットフォームのスケール・回転が干渉しやすくなります。
   - 本実装では、デッキ面に `SlipperyIce.physicMaterial`（低摩擦）を設定して「床が動いた瞬間にボールが逆回転して転がり落ちる現象」を防ぎつつ、`angularDamping` と `angularBrakeRate` で転がりを抑え、`-transform.up * adhesionGravity` で急降下時の浮き上がりを防いでいます。
2. **「乗っている間は連動・入力すれば降りられる」物理式**:
   - 相対速度 $\vec{v}_{\text{rel}} = \vec{v}_{\text{ball}} - \vec{v}_{\text{platform}}$ の水平成分に対して $-\vec{v}_{\text{rel}} \cdot k$ の減衰加速度を掛けることで、無操作時はプラットフォーム速度へ自然に一致し、プレイヤーが操作入力（`10 m/s²`）を入れると相対速度が生じて自力で降りることができます。
3. **スロープ近接時の乗りやすさ**:
   - `startDwellDuration` の停止待機と `Mathf.Pow(baseWave, startSlowPower)` のべき乗イージングが速度 0 で滑らか（$C^1$ 連続）に接続するため、物理的なガタつきなしにスロープ前でそっと減速・停止します。
