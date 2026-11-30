# Vampire Hunter — 项目状态

> 自动生成；源：workflow_state.json + requirements.json + 原始 SCM。不要手工改此派生文件。


更新日期：2026-11-30（Asia/Shanghai）。当前阶段：Phase2_S01_Review。

系统明确批准：**0/13**；开发状态为 NotStarted 的系统：**13/13**；基准测试通过：**0/16**。

带城堡的 Prologue_CastleVista 与 Courtyard_Orbit 已成为 Room 01 的正式序章与庭院，图书馆沿用 LibraryHall_Presentation_Detail。序章包含夜间城堡、山脊林路与城堡主门，使用第三人称环绕视角。切换前的入口与 Unity 源文件保存在本地 Git 分支 backup/room01-before-castle-20261127。 独立CombatTest_20261129的P11在完整收刀后隐藏剑身，拔刀抽出阶段恢复；真实Unity战斗97/97。P8完整普攻、P9的R朝向与P10锁定白点／镜头沿用，既有专项镜头43项、朝向32项通过，用户试玩待反馈。

## 当前行动

在CombatTest_20261129试玩F拔刀／完整收刀后隐藏／再次拔刀恢复，以及P10中键、滚轮、白点与镜头舒适度；正式S01 §9 Q1–Q6仍待审。

- [Demo 目标与第一步草案](02_Systems/DEMO_GOAL_DRAFT.md)：独立 Demo 授权边界；最新实现及证据见当前行动。
- [S01 v0.1 待审正文](02_Systems/S01_Player_Control.md)：重点看 §9 的 Q1–Q6。
- [基准与文件名差异](00_Baseline/BASELINE_INDEX.md)；[目录/Git/Unity 检查](03_Management/INITIAL_INSPECTION.md)。
- [13 系统目录与状态](02_Systems/SYSTEM_INDEX.md)；[动态需求覆盖](01_Coverage/System_Coverage_Tracking.md)。
- [审阅记录](03_Management/REVIEW_REGISTER.md)；[变更日志](03_Management/CHANGE_LOG.md)；[测试索引](05_Testing/TEST_INDEX.md)。
- [同步与恢复用法](03_Management/RECOVERY_AND_SYNC.md)；[本次文档校验记录](03_Management/Evidence/BOOTSTRAP_VALIDATION.md)。

## 阶段门与限制

S02–S13 尚未起草；模板不是初稿。全部 13 份明确确认后才生成 Project_Plan.md / Task_Registry.md；当前没有开发任务 ID 或技术方案批准。

独立工程 Unity 2022.3.62f3 / URP / macOS Metal。新版 macOS 构建成功，已核对包内三个场景的顺序并完成 Metal 启动检查。启动日志有两条 NavMesh 代理警告。Windows、完整键鼠流程和长时性能待验。

R/F 123 条都有主责映射，其中 3 条 ENG、2 条 PM。映射率不是细化率、批准率、实现率或测试通过率。T01–T16 的当前状态见测试索引；独立 Demo 的自动播放模式证据见独立工程 Evidence。

## 继续工作

先读根目录 AGENTS.md，按基准索引读取来源。更新前快照，修改后运行 sync 与 check。脚本不自动批准，不执行外部操作，不监视后台变化。初始副本在 Backups/Bootstrap_2026-10-28；导出恢复不覆盖当前文件。
