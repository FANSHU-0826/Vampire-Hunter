# 交给另一个AI：血兽及P12–P18战斗更新的Git提交与GitHub推送

请接手我的现有Vampire Hunter工程，按照之前P11的流程，把已完成的血兽及后续战斗更新整理为本地Git提交，再正常推送到现有GitHub仓库。这条指令明确授权本次commit和push；不要重新实现功能，也不要只给我提交建议。完成所有可执行步骤后再报告；只有真实阻塞才停下，并说明具体错误。

## 1. 仓库与必读

仓库：`/Users/dorimiah/UnityProjects/Vampire-Hunter`。
唯一Unity工程：`VampireHunter_Demo_Independent`，不要复制或新建Unity工程。
目标远端：`https://github.com/JeremiahTaorong/Vampire-Hunter.git`，目标分支现场核对，交接时为main。

先读AGENTS.md、Docs/PROJECT_STATUS.md、Docs/00_Baseline/BASELINE_INDEX.md，运行 `python3 Tools/docs_workflow.py check`。再完整读取：

- `开发记录/2026-12-01_血兽与战斗系统更新.md`，这是本次功能/提交范围总表。
- `VampireHunter_Demo_Independent/Assets/Demo/CombatTest_20261129/README.md`，及此目录运行时与Editor代码。
- 独立工程Evidence下blood-beast-20261130、combo-aim-p13-20261130、attack-move-p15-20261130、held-guard-p16-20261130、roll-speed-p17-20261130、normal-aim-p18-20261130各REPORT和最终原始结果。
- Docs/03_Management/CHANGE_LOG.md、workflow_state.json及本次Git发布授权/交接记录。

本轮已经核对本地和GitHub main均为`947d488f6580e4b73ff9f4f3a819ab1674583dd1`，但执行时以实际HEAD、remote、upstream、暂存区和远端为准。此前会话受.git只读和命令行DNS限制，未commit、未push、未上传LFS；GitHub读取连接器可访问不代表CLI push已成功。

## 2. 本地提交阶段

先检查branch/HEAD/remote/upstream、已有暂存及工作区差异。保留用户全部无关修改；不要reset、clean、自动stash、强制checkout或重写历史。

本次包含：

1. `VampireHunter_Demo_Independent/Assets/Demo/CombatTest_20261129/`中实际运行/Editor代码、场景、BloodBeast派生资源和必要.meta。新增BloodBeastBrain.cs、BloodBeastBuilder/Commands/Verification、AttackMoveVerification、ComboAimVerification、HeldGuardVerification等不能漏。
2. `VampireHunter_Demo_Independent/Assets/Creep Horror Creature/`及`Creep Horror Creature.meta`，核对模型/材质/动画/贴图依赖；原始目录约226MiB，派生法线另约21MiB。所有Unity GUID与.meta保留。HoodedRogueReview等已跟踪人物依赖复用。
3. `Tools/Combat/encode_beast_gif.swift`、本提示词、同日更新总表、授权记录、必要CHANGE_LOG/workflow_state/PROJECT_STATUS。
4. 根README仅更新战斗模块章节，准确介绍血兽和P12–P18，链接最终报告及手机MP4；保留工作区其他未提交章节。可参考`Docs/03_Management/Evidence/BLOOD_BEAST_PUBLISH_20261201/README.publish.txt`，它基于947d488的README只替换战斗模块；不得用它整文件覆盖当前README而丢失用户改动，必要时按hunk暂存。
5. 对应测试报告、最终/失败原始结果、CSV、代码/资源摘要、必要姿势/排错图、成品GIF/MP4。至少包括P12 56项、P16 54项、P18 33项与最新通用100项结果。各测试的首次失败资料需保留，不能冒充最终结果。

不使用git add .或全仓库git add -A。根Assets、其他旧地图/序章资料、AGENTS、Docs/06_Demo_Integration无关改动、Backups、Library/Temp/Logs/UserSettings和构建产物不混入本次。若已有无关暂存，采用不破坏原暂存的隔离提交方式。

按Unity序列化GUID检查本次场景、Prefab、动画、材质及脚本依赖；发现缺失的实际依赖连同.meta补齐。不要为了减小提交而删除必要动画、替换资源或改变正式入口/Build Settings。

Git LFS已安装，.gitattributes已有FBX/PNG/JPG/GIF/MP4等规则。逐项用git check-attr和暂存对象确认二进制确实成为LFS pointer，sha256/size与原文件一致；正常LFS clean及pre-push钩子，禁止skip-smudge交付空素材、禁用钩子、改成裸Git大二进制或全仓库LFS迁移。提交前后检查git lfs fsck；不要联网安装新工具。

日志按既有流程：`.log`不强行提交，报告明确仅本地保存；重复逐帧frames目录不全量提交。必要文本/CSV、少量原始截图和成品视频应完整，引用不能伪造。源素材来源和既有许可说明保留。

最终行为以P18为准：普攻完整正反双刀均1.35倍，32伤害/22体能；普攻与R全程跟随鼠标方向；攻击移动上限.92m/s；右键按住举剑、5体能/s、挡击额外18、推剑回准备、松手/耗尽收招，LegacyTimed旧格挡保留；Roll1.25倍约1.173s；中键/滚轮/白点、收拔剑显示沿用。不要恢复P11固定R方向/旧短格挡为默认，不要将历史P13“仅R转向”误当当前版本。

只整理Git/文档且不改变源码和场景时，不必重跑Unity；准确引用既有证据，不宣称本次新跑。若发现并修改功能，先快照，完成相应真实Unity验证后再提交。文档编辑前按AGENTS快照，修改后sync/check，核对git diff --check与暂存差异；Unity生成的YAML空字段格式警告应辨明，不能趁机无记录重写资源。

可按依赖拆分为“血兽资源/动画/战斗接入”和“P13–P18战斗调整及证据/说明”，也可一次提交当前完整一致版本。建议消息：
`DEMO: integrate blood beast and P12-P18 combat updates`
正文引用用户授权、GDD/SCM范围，以及既有P12 56/56、P16 54/54、P18 33/33、最新通用100/100。不要写正式S01–S13或T01–T16已通过。

完成本地commit后列出真实hash/文件范围，再继续下面推送阶段；用户本条已授权两阶段，无需再次征求普通push许可。

## 3. GitHub推送阶段

重新确认origin实际URL，fetch origin，核对准备推送的全部新增提交与远端差异。若远端分叉或混入未审阅提交，先分析并报告，不自动force、rebase或附带发布。

在已核对的目标分支执行正常push（必要时设置upstream），保留LFS pre-push钩子；禁止force、--all、--mirror或跳过LFS。远端认证、LFS配额、分支保护或网络失败时保留本地提交，报告具体错误，不公开上传到其他站点，也不把仅更新README当完整血兽发布成功。

推送后用git ls-remote重新读取目标远端HEAD，必须和推送commit完全一致；核对LFS上传无失败且资源对象完整。必要时用GitHub连接器再次读取提交/主页确认展示。不要把远端更新成功等同于Windows/独立构建/完整键鼠验收。

最后给我：本地commit hash与链接、GitHub分支链接、远端HEAD、LFS核对结果、文档检查结果、仍留在工作区的无关改动摘要及未测范围。若无法完成，明确停在哪一步，哪些已完成、哪些没执行；不要虚构commit或push成功。
