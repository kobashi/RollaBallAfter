# RollaBallAfter

Roll a Ball チュートリアル（GP08〜GP10）の発展内容と、**GP11 補助教材（複数オブジェクトのリサージュ軌道・位相ずらしグループアニメーション）** をまとめたリポジトリです。

![サンプルシーン全体](./docs/images/overview_sample_scene.png)

## 解説マニュアル

- **[WaveGroupAnimator 利用マニュアル（GP11 補助教材）](./docs/WaveGroupAnimator_Manual.md)**
  - 複数オブジェクトの自動配置（`Grid` / `Line` / `Circle`）と位相ずらし（`Phase Shift`）
  - Inspector エディタ拡張によるプリセット（波打つ床・動く階段・連鎖回転ブレード・3D螺旋ウェーブ）とリアルタイム簡易ビューア
  - Unity スクリーンショット付きの利用例とパラメータ設定一覧
- **[マーブルマッドネス系ギミック集 利用・実装マニュアル](./docs/Gimmicks_Manual.md)**
  - Primitive 組み合わせによる 11 種のギミック Prefab（加速・スリップ・吸着・トランポリン・開閉ドア・スイーパー・移動床・コンベア）
  - 物理マテリアル設計・3D 作用連動シンセサウンド・各ギミックの設定値と実装ポイント解説
  - GitHub から取得して自作ステージへ組み込む手順
- **[ギミック集 制作プロセス記録（指示と修正の履歴）](./docs/Gimmicks_Development_Log.md)**
  - Phase 1〜9 までの開発指示・課題の原因特定・修正内容のまとめ
  - 制作過程で得られた技術的知見（`.physicMaterial` 拡張子・段差コライダー・物理吸着・3D音響ロールオフ等）
- **[GP12・GP13 発展機能 利用・組み込みマニュアル](./docs/GP12_13_Manual.md)**
  - Player ジャンプ拡張（衝突速度連動SE・地面干渉噴射パーティクル・着地リップルVFX）・Cinemachine 3 カメラリグ（5視点・4追随方式・Deoccluder障害物回避）・隠し階段＆振り子・MovingHead照明（GodRay深度フェード）・レイマーチング無限空間背景
  - 既存の Roll a Ball プロジェクトへの組み込み手順書（Prefab 導入／ビルダー一括生成／単体導入ガイド）
  - 🎬 **[音声付きプレイ解説動画（MP4）](./docs/videos/gp12_13_demo.mp4)**（日本語テロップ＋効果音・実機デモ収録）
- **[GP12・GP13 機能拡張 制作プロセス記録（開発の流れと改善履歴）](./docs/GP12_13_Development_Log.md)**
  - Phase 1〜8 の開発経緯と課題解決記録（`CinemachineDeoccluder` 自己衝突回避・`Rigidbody.Interpolate` による震え抑制・URP 深度ソフトフェード・レイマーチング密度調整・衝突速度連動Audio＆VFX等）
- **[自作ゲームへの組み込みガイド（モジュール別レシピ ＆ FAQ）](./docs/CustomGame_Integration_Guide.md)**
  - Roll a Ball 以外の自作 3D ゲームへ必要な機能（VFX だけ／Cinemachine だけ／照明・背景だけ等）を抜き出して組み込むための依存ファイル一覧・C# コードレシピ・FAQ

## 主なスクリプト

- [`Assets/Scripts/WaveAnim.cs`](./Assets/Scripts/WaveAnim.cs) — 単体オブジェクト用リサージュ軌道アニメーション
- [`Assets/Scripts/WaveGroupAnimator.cs`](./Assets/Scripts/WaveGroupAnimator.cs) — 複数オブジェクト配置・グループ化・連鎖アニメーション
- [`Assets/Editor/WaveGroupAnimatorEditor.cs`](./Assets/Editor/WaveGroupAnimatorEditor.cs) — Inspector 簡易ビューア＆プリセット機能
- [`Assets/Editor/GP11SampleBuilder.cs`](./Assets/Editor/GP11SampleBuilder.cs) — サンプルシーン生成＆マニュアル用スクリーンショット撮影ツール
- [`Assets/Scripts/Gimmicks/`](./Assets/Scripts/Gimmicks) — マーブル系ギミック・隠し階段（`HiddenStairs.cs`）・振り子（`PendulumGimmick.cs`）＆3Dサウンド制御
- [`Assets/Scripts/PlayerController.cs`](./Assets/Scripts/PlayerController.cs) — 移動・Inspector切替対応ジャンプ・`SphereCast`接地判定・衝突速度連動着地音・補間制御
- [`Assets/Scripts/VFX/`](./Assets/Scripts/VFX) — ジャンプ噴射パーティクル（地面物理干渉）＆着地リップル VFX 制御（`PlayerVFXController.cs` / `LandingRippleEffect.cs`）
- [`Assets/Scripts/Camera/CinemachineCameraRig.cs`](./Assets/Scripts/Camera/CinemachineCameraRig.cs) — Cinemachine 3 視点切替・追随制御・`Deoccluder` 障害物回避リグ
- [`Assets/Scripts/Lighting/`](./Assets/Scripts/Lighting) — MovingHead 照明・グループ制御（`StageLightFixture.cs` / `StageLightGroup.cs`）＆レイマーチング背景制御（`RaymarchingSpaceController.cs`）
- [`Assets/Shaders/`](./Assets/Shaders) — GodRay（`VolumetricGodRay.shader`）・無限空間レイマーチング（`RaymarchingInfiniteSpace.shader`）・ジャンプ噴射＆着地リップル VFX（`JumpThrusterParticle.shader` / `LandingRippleVFX.shader`）
- [`Assets/Editor/MarbleGimmickBuilder.cs`](./Assets/Editor/MarbleGimmickBuilder.cs) — ギミック Prefab・サンプルシーン生成＆スクショ撮影ツール
- [`Assets/Editor/GimmickAudioSynthesizer.cs`](./Assets/Editor/GimmickAudioSynthesizer.cs) — ギミック用シンセ WAV 音源合成ツール
- [`Assets/Editor/PlayerAudioSynthesizer.cs`](./Assets/Editor/PlayerAudioSynthesizer.cs) — Player ジャンプ・通常着地・強着地用シンセ WAV 音源合成ツール
- [`Assets/Editor/GP12_13ShowcaseBuilder.cs`](./Assets/Editor/GP12_13ShowcaseBuilder.cs) — GP12・GP13 Prefab・ショーケースシーン生成＆マニュアル用スクショ撮影ツール
- [`Assets/Scripts/Demo/GP12_13DemoDirector.cs`](./Assets/Scripts/Demo/GP12_13DemoDirector.cs) — 解説テロップ付き自動プレイデモ進行ディレクター
- [`Assets/Scripts/Demo/GP12_13AudioTap.cs`](./Assets/Scripts/Demo/GP12_13AudioTap.cs) — 録画用の出力ミキシング音声キャプチャタップ
- [`Assets/Editor/GP12_13VideoRecorder.cs`](./Assets/Editor/GP12_13VideoRecorder.cs) — Unity Editor 内蔵 `MediaEncoder` による音声付きプレイ解説動画（MP4）自動録画ツール
