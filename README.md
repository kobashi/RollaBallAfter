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

## 主なスクリプト

- [`Assets/Scripts/WaveAnim.cs`](./Assets/Scripts/WaveAnim.cs) — 単体オブジェクト用リサージュ軌道アニメーション
- [`Assets/Scripts/WaveGroupAnimator.cs`](./Assets/Scripts/WaveGroupAnimator.cs) — 複数オブジェクト配置・グループ化・連鎖アニメーション
- [`Assets/Editor/WaveGroupAnimatorEditor.cs`](./Assets/Editor/WaveGroupAnimatorEditor.cs) — Inspector 簡易ビューア＆プリセット機能
- [`Assets/Editor/GP11SampleBuilder.cs`](./Assets/Editor/GP11SampleBuilder.cs) — サンプルシーン生成＆マニュアル用スクリーンショット撮影ツール
- [`Assets/Scripts/Gimmicks/`](./Assets/Scripts/Gimmicks) — マーブル系ギミック ランタイムスクリプト＆3Dサウンド制御
- [`Assets/Editor/MarbleGimmickBuilder.cs`](./Assets/Editor/MarbleGimmickBuilder.cs) — ギミック Prefab・サンプルシーン生成＆スクショ撮影ツール
- [`Assets/Editor/GimmickAudioSynthesizer.cs`](./Assets/Editor/GimmickAudioSynthesizer.cs) — ギミック用シンセ WAV 音源合成ツール
