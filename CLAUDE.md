# Frontia — マスター指示書(全部入り / 個人利用 / UE5.8 + GAS)

このファイル1枚が Frontia の正本。Claude Code に丸ごと渡す前提。プロジェクトルートに `CLAUDE.md` として置くこと。設計思想・データ・運用ルール・実装タスクをすべて含む。

- **プロジェクト名**: Frontia(`Frontia.uproject` / ルートフォルダ `Frontia`)。RakiaGames 内部コードネーム。
- **位置づけ**: World Trigger のトリオン戦闘システムを参考にしたアクション戦闘プロトタイプ。**作者個人の学習・個人利用専用。配布・販売は一切しない。** 既存作品のアセット(モデル/アニメ/エフェクト/音源)は使わない。実装するのはゲームメカニクスのみ。

---

## 1. 基本構成

- **エンジン**: Unreal Engine 5.8(公式 Unreal MCP プラグイン使用)
- **アーキテクチャ**: GAS(Gameplay Ability System)中心。トリガー = GameplayAbility、データは DataAsset 駆動。
- **キャラ**: 当面 UE5 標準マネキン(Manny/Quinn)。独自モデルは後差し替え前提。
- **オーディオ**: BGM なし。効果音も Phase 1 では不要。
- **エフェクト**: Niagara で「似た雰囲気」の自作VFX。

---

## 2. スコープと境界(厳守)

**触っていい範囲**
- このUEプロジェクト(`G:\Frontia`)配下のみ(Source, Content, Config, Plugins)。
- 新規 C++ クラス、DataAsset、Blueprint(薄いグルー/UIのみ)、レベルのブロックアウト。

**触ってはいけない範囲**
- プロジェクトディレクトリ外のファイルシステム。
- `.env` / 認証情報 / `~/.ssh` / `~/.aws` 等のシークレット(読み取りも禁止)。
- main への直接コミット、force push、既存Git履歴の破壊的操作。

疑わしいときは止まって `DEVLOG.md` に理由を書く。境界外には出ない。

---

## 3. 自律運用ルール(全任せ前提の保険)

作者はバイパスモードでの自律実行を承知の上で許可している。以下は速度を落とさないので必ず守ること。

1. **作業ブランチ**: 着手時に専用ブランチで作業(`auto/phase1-combat`)。main へ直接コミットしない。
2. **作業ログ**: `DEVLOG.md` に各タスクの開始/完了/判断/詰まりを逐次追記。後レビュー可能な粒度で。
3. **タスク単位で区切る**: §8 のタスクを1つずつ実装→検証→コミット。一気に全部やらない。
4. **長時間運用**: 文脈が長くなったら `/compact` で圧縮してから次へ。
5. **各機能は必ず PIE で検証**してから「完了」とする(§9 の基準)。
6. 破壊的コマンド(削除・一括置換)は対象を明示しログに記録してから実行。

---

## 4. 環境前提(Windows 11 / G:ドライブ)

- プロジェクトは `G:\Frontia`(OneDrive/Dropbox 同期外の実ディスク)。
- **非昇格(管理者でない)ターミナル**から起動する。昇格は被害範囲を広げるだけ。
- Visual Studio 2022 +「C++によるゲーム開発」ワークロードが必要。
- GameplayAbilities プラグインを有効化。
- 公式 Unreal MCP: Edit → Plugins で "Unreal MCP"(識別子 ModelContextProtocol)を有効化 → 再起動 → コンソールで `ModelContextProtocol.GenerateClientConfig ClaudeCode` を実行。
- **重要**: Scene/Actor/Material/Object 等の Toolset レジストリを有効化しないと、MCPは接続しても無反応になる。最初に疎通確認すること(例: ライトを1個spawnして強度変更)。
- Claude Code は `G:\Frontia` から起動する(MCP設定がそこに生成されるため)。エディタは開いたままにする(MCPサーバーはエディタプロセス内)。

### deny 設定(`~/.claude/settings.json` か プロジェクト settings)
バイパスモードでも deny は有効。自律性を削らずシークレット読み出しだけ塞ぐ。
```json
{
  "permissions": {
    "deny": [
      "Read(./.env)", "Read(**/.env)",
      "Read(**/secrets/**)",
      "Read(~/.ssh/**)", "Read(~/.aws/**)",
      "Bash(curl *)"
    ]
  }
}
```

### Git / LFS 初期化(commit前に必須)
`.gitignore`(Binaries/Intermediate/Saved/DerivedDataCache 除外)と `.gitattributes`(.uasset/.umap を LFS)をルートに置く。順番厳守:
```
cd G:\Frontia
git lfs install
git add .gitignore .gitattributes
git commit -m "Add gitignore and LFS config"
git remote add origin https://github.com/Secta1219/Frontia.git
git add .
git commit -m "Initial Frontia project"
git push -u origin main
git switch -c auto/phase1-combat
```
リポジトリは private 推奨。

---

## 5. アーキテクチャ(設計思想)

### 5.1 トリオン基盤
戦闘は「トリオン体(戦闘アバター)」上で完結。HP概念は持たず、すべてトリオン残量に集約。

`UTrionAttributeSet`:
| Attribute | 用途 |
|---|---|
| Trion / MaxTrion | 全行動の燃料 |
| TrionRegen | 自然回復(戦闘中 低 / 退避中 高) |
| TrionBodyIntegrity | トリオン体損傷度。被弾で減少 |
| BailoutThreshold | この値を下回るとベイルアウト発動 |

ダメージは TrionBodyIntegrity に入り、0付近で強制ベイルアウト。大トリオン型は MaxTrion を上げるだけで表現。

### 5.2 トリガー = GAS Ability + ホルダー
- トリガーは1つ1つを `UGameplayAbility` で実装し、ロードアウトでスロット割当。
- メイン手4 + サブ手4 = 計8スロット。左右で同時起動可(弧月+シールド等)。
- 切替に WindupTime(起動ラグ)。
- トリガー定義は `DA_TriggerDefinition`(DataAsset)に外出し → トリガー追加 = データ追加。

```
DA_TriggerDefinition
 ├─ TriggerTag   (例: Trigger.Attacker.Kogetsu)
 ├─ AbilityClass
 ├─ TrionCost
 ├─ WindupTime
 ├─ Category     (Attacker/Shooter/Sniper/Defense/Support/Unique)
 └─ Params       (射程・威力など)
```

### 5.3 攻撃手トリガー(近接)
ベース `UGA_MeleeTrigger`(range/damage/windup/trionCost)。
| トリガー | 機能 |
|---|---|
| 弧月 | 標準ブレード。基準近接 |
| 旋空(オプション) | 弧月の斬撃を扇/直線に延長するモディファイア |
| スコーピオン | 形状可変・軽量・不可視化可 |
| レイガスト | 重量ブレード/シールド/スラスター兼用(Mode切替) |
| 生駒旋空(固有) | 旋空の超ロングレンジ版。Unique Tag でロック |

### 5.4 射手 + 合成弾(核心)
1つの `ATrionProjectile` が `FBulletComposition` を受け、挙動コンポーネントを動的合成する設計。

4基本弾 = 挙動コンポーネント:
| 基本弾 | 性質 | コンポーネント |
|---|---|---|
| アステロイド | 高威力・直進 | 質量/ダメージ |
| メテオラ | 着弾爆発 | 範囲ダメージ |
| ハウンド | 誘導・分裂 | ホーミング |
| バイパー | 軌道自由設定 | スプライン軌道 |

```
FBulletComposition
 ├─ AsteroidWeight  (威力・質量)
 ├─ bMeteora        (爆発有無/半径)
 ├─ HoundWeight     (追尾強度・分裂数)
 └─ ViperPath       (軌道経由点)
```
コンポーネント: `UHomingMovementComponent` / `USplineTrajectoryComponent` / `UExplosionOnImpactComponent`。これで「ハウンド誘導×バイパー軌道」等を1クラスで表現。シューターは配合自由、ガンナーはプリセット寄り。

### 5.5 狙撃手
`UGA_SniperTrigger`。power↔velocity↔charge のトレードオフ。イーグレット(汎用)/ライトニング(速い・低威力)/アイビス(遅い・高威力)。

### 5.6 防御・補助・機動
シールド(範囲↔コスト)/ エスクード(障害物生成)/ バッグワーム(ステルス=索敵除外)/ スパイダー(ワイヤー)/ グラスホッパー(ジャンプ台)/ ベイルアウト(退場・リスポーン)。

### 5.7 固有・特殊トリガー
「既存ベース + 極端なパラメータ + 専用 GameplayTag ロック」で表現。新クラスを毎回作らない。生駒旋空(旋空の超長距離)/ 風刃級(視線ライン切断・高コスト)/ 大トリオン射撃型(MaxTrion 極大+連射)。

### 5.8 敵AI(Behavior Tree)
索敵(バッグワーム除外)→ 間合い管理 → トリガー選択 → 被弾予測でシールド → トリオン残量で撤退/ベイルアウト。

### 5.9 データ駆動の徹底
すべて DataAsset/DataTable 化。トリガー追加・合成弾追加・キャラ調整はデータ編集のみ。これが "全部カバー" の鍵。

---

## 6. データ表(バランス用パラメータ)

> 数値は原作の転載ではなく、ゲームバランス用の仮値。プレイして調整する前提。

### トリオン容量ティア
| ティア | MaxTrion(仮) | 性格 |
|---|---|---|
| T1 低 | 100 | 燃費勝負・手数 |
| T2 標準 | 160 | バランス |
| T3 高 | 240 | シールド多用 |
| T4 別格 | 400+ | 大トリオン型 |

### 攻撃手トリガー
| 名称 | cost | range | windup | メモ |
|---|---|---|---|---|
| 弧月 | 6 | 1.0 | 0.15 | 基準 |
| 旋空 | +2 | ×3 | - | 弧月モディファイア |
| 生駒旋空 | +4 | ×8〜 | - | Unique.Ikoma.Senku ロック |
| スコーピオン | 3 | 0.8 | 0.10 | 可視フラグ |
| レイガスト | 8 | - | - | Mode(斬/盾/推進) |

### 合成弾マトリクス
| 組合せ | 挙動 | 用途 |
|---|---|---|
| アステロイド単 | 直進高威力 | 牽制 |
| ハウンド+バイパー | 曲射追尾 | 障害物裏 |
| アステロイド+メテオラ | 高威力+爆発 | 範囲制圧 |
| メテオラ+ハウンド | 追尾して爆発 | 回避巧者 |

### 狙撃手
| 名称 | power | velocity | charge |
|---|---|---|---|
| イーグレット | 中 | 中 | 中 |
| ライトニング | 低 | 高 | 短 |
| アイビス | 高 | 低 | 長 |

### 防御・補助
| 名称 | パラメータ |
|---|---|
| シールド | size, dir(前方/全方位), cost∝size |
| エスクード | hp, lifetime |
| バッグワーム | 索敵除外フラグ |
| スパイダー | anchorPoints |
| グラスホッパー | jumpImpulse |
| ベイルアウト | trigger閾値 |

### キャラ・ロードアウトのテンプレ
```
UCharacterLoadout
 ├─ TrionTier        (T1〜T4)
 ├─ MainTriggers[4]
 ├─ SubTriggers[4]
 ├─ UniqueTrigger    (任意)
 └─ BulletPresets[]  (シューター配合)
```

---

## 7. コーディング規約

- コア戦闘ロジックは C++(AttributeSet / GameplayAbility / GameplayEffect)。Blueprint は UI と薄い接続のみ。
- データは DataAsset / DataTable に外出し。
- 命名: GameplayAbility=`GA_`、DataAsset=`DA_`、Blueprint=`BP_`、AttributeSet=`UTrionAttributeSet`、Projectile=`ATrionProjectile`。
- GameplayTag 階層: `Trigger.Attacker.Kogetsu` / `Trigger.Shooter.Asteroid` / `Trigger.Defense.Shield` / `State.Bailout` / `Unique.Ikoma.Senku`。
- 1トリガー=1 GameplayAbility。共通挙動はベースクラスに集約。

---

## 8. やらせること: Phase 1 実装タスク(T1 から順に)

**MVPの目標**: 訓練室アリーナで、プレイヤーが弧月で斬る/アステロイドで撃つ/シールドで防ぐ、ダミー敵を倒すと敵がベイルアウト、自分も被弾でベイルアウト。ここまでを動かす。

各タスクは「実装 → PIE検証 → DEVLOG記録 → コミット」で1単位。

**T1. プロジェクト基盤**
C++プロジェクト確認、GameplayAbilities プラグイン有効化、モジュール依存(GameplayAbilities, GameplayTags, GameplayTasks)設定。フォルダ構成作成(Source: Attributes/ Abilities/ Triggers/ Projectiles/ AI/ 、Content: Characters/ Triggers/ UI/ Maps/)。
DoD: ビルドが通る。

**T2. トリオン基盤(AttributeSet + ASC)**
`UTrionAttributeSet`(Trion, MaxTrion, TrionRegen, TrionBodyIntegrity, BailoutThreshold)。キャラに ASC 付与、初期値を GameplayEffect か DataAsset で初期化。
DoD: PIEで属性がログ表示でき、TrionRegen が機能。

**T3. プレイヤーキャラ**
ThirdPerson(Manny)ベース。ASC 接続、Enhanced Input で近接/射撃/シールド/トリガー切替を割当。
DoD: 移動・カメラが動き、入力アクションがトリガーを叩ける。

**T4. トリオンゲージ UI**
UMG 簡易バー。Trion/MaxTrion と TrionBodyIntegrity をバインド。
DoD: 消費・回復がリアルタイム反映。

**T5. トリガー基盤**
`DA_TriggerDefinition`、ロードアウトコンポーネント、スロット切替アビリティ。
DoD: 2スロット切替でき、WindupTime のラグが入る。

**T6. 弧月(近接)**
`GA_Kogetsu`: トレース近接判定、トリオン消費、ヒットで対象 TrionBodyIntegrity 減少。Mixamo の剣戟モーションをリターゲットして AnimMontage 接続(無ければ仮モーション)。
DoD: ダミーを斬ると耐久が減る。

**T7. アステロイド(射撃)**
`ATrionProjectile`(合成弾の土台)、まず直進・高威力のアステロイド成分のみ。`GA_Asteroid` で発射、トリオン消費。将来の合成弾を見据えた拡張可能設計。
DoD: 弾がダミーに当たり耐久が減る。

**T8. シールド(防御)**
`GA_Shield`: 前方バリア展開、被ダメージブロック、展開中トリオン継続消費。
DoD: シールド方向の攻撃が無効化。

**T9. ベイルアウト**
TrionBodyIntegrity < BailoutThreshold で `State.Bailout` 付与 → 退場/リスポーン。
DoD: 耐久0付近で自動退場(プレイヤー・敵とも)。

**T10. ダミー敵 AI**
AIController + 簡易 BehaviorTree: 索敵 → 接近 → 近接or射撃 → 被弾でシールド。最小ループから。
DoD: ダミーが攻撃し、倒すとベイルアウトする。

**T11. 訓練室アリーナ**
基本シェイプでブロックアウトした閉鎖アリーナ1つ。プレイヤー・ダミーのスポーン配置。
DoD: PIEで戦闘が成立する舞台。

**T12. 統合検証**
1レベルで通し、Phase 1 の目標フロー全体が動くか確認。DEVLOG に結果記録。

---

## 9. 検証基準(各タスク共通の DoD)

- C++ がエラー・警告なしでビルドできる。
- PIE で対象機能が意図通り動く(MCPのPIE制御/ビューポートキャプチャで自己確認できるならそれを使う)。
- トリオン消費・クールダウン・耐久減少が数値で確認できる。
- DEVLOG.md に「実装内容/検証結果/残課題」を記録。
- 機能単位でコミット(意味のあるメッセージ)。

---

## 10. Phase 1 でやらないこと

旋空/生駒旋空、合成弾の全種、狙撃、補助トリガー群、固有/黒トリガー、オンライン、BGM、効果音作り込み、独自キャラモデル → Phase 2 以降。既存作品のアセット取り込みは行わない(素材は標準マネキン・Mixamo・自作Niagaraのみ)。

---

## 11. ロードマップ(Phase 2 以降)

- **Phase 2**: 旋空・生駒旋空 / 合成弾システム(4基本弾+配合UI) / トリオンUI拡張
- **Phase 3**: 狙撃3種 / スコーピオン・レイガスト / 補助トリガー(スパイダー/グラスホッパー/バッグワーム/エスクード)
- **Phase 4**: 固有・黒トリガー / 複数キャラ・ロードアウト / オンライン(任意)

---

## 12. 完了後の引き継ぎ

Phase 1 が通ったら、DEVLOG に「Phase 2 着手前の状態(動く機能・既知の課題・次の優先タスク)」をまとめること。次フェーズはそのサマリを起点に進める。
