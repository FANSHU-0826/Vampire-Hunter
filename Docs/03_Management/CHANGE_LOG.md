# 文档变更日志

2026-11-07 · DOCS/GITHUB-SYNC：按用户明确要求记录所有变化并推送 GitHub 供 Mac 同步，整理血迹/断臂/徽章/检视 UI、原始测试证据与交接，新增 MAC_SETUP.md，更新 Demo README 与动态状态摘要，修正旧摘要仍称未建仓库的问题。文件清单更新与 Git/LFS/远端核验见 Evidence/GITHUB_SYNC_20261107.md；原清单及相关文件副本见同目录 GITHUB_SYNC_20261107_before。保留现有全部项目变更与素材署名，基准及正式审批不变。本轮不新增玩法改动或重测 Unity，Mac/完整序章/构建/性能仍待验证。

2026-11-06 · DEMO-INSPECTION-20261106：按本聊天用户要求，将 trail 交互中心及紧贴模型的触发范围移到断臂（原血迹视觉保留），提示改为 SEVERED ARM。徽章/断臂新增全屏检视、场景虚化、独立放大模型、拖动旋转、下方英文故事及按钮/Esc 退出，检视期间暂停并阻挡世界输入。故事为 Narrative III/F23/F27 约束内草稿。Unity 2022.3.62f3 Windows Play Mode 两物品选中/寻路/记录、暂停、恢复、重复打开和资源清理通过；实际鼠标旋转/返回按钮/点击断臂及 Esc 关闭通过。证据见独立工程 Evidence/evidence-inspection-20261106/REPORT.md，原文件备份在该目录 before 与 scene-before；管理快照 Backups/DocsSync/20261106T165922971690。未测独立构建、性能和完整序章回归；正式系统批准 0/13 与 T01–T16 不变，未提交推送。

2026-11-06 · DEMO-SEVERED-ARM-20261106：按用户“断肢已经下载好。加入”，导入 joshuagoldenburgh 的免费 CC BY 4.0 断臂，完成 URP 贴图、贴地摆放及 Prefab，保留 12 处血泊和十字徽章。Unity 2022.3.62f3 Windows 实际 Play Mode 直接射线选中断臂位置、寻路、调查记录、提示隐藏与材质检查通过；探针移除并重开已保存场景。报告/原始结果/截图/场景恢复副本位于独立工程 Evidence/severed-arm-20261106；管理快照 Backups/DocsSync/20261106T163728117213。完整序章、物理鼠标、构建和性能未回归；正式审批不变，未提交或推送。

2026-11-06 · DEMO-CLUE-DETAILS-20261106：按本聊天用户要求追加 12 处聚集而散落的血泊/飞溅，复用免费 CC BY 血迹；原创制作 620 三角面的十字猎人徽章及可复用 Prefab，无外部模型费用。接入原 emblem/2.6m 调查点并修正悬空，trail/2.8m 保留。Windows Unity 2022.3.62f3 实际 Play Mode 两线索选中、寻路、调查记录与材质检查通过；清理探针并保存重开。证据见独立工程 Evidence/clue-details-20261106/REPORT.md；编辑前场景和脚本副本在同目录，管理快照见报告。断臂暂缓、完整流程/性能/构建未测；正式审批不变，未提交或推送。

2026-11-06 · DEMO-BLOOD-CLUE-20261106：按本聊天用户指定的免费资源与后续“断臂先不管了”范围，在当前独立 Demo 起伏聚落场景接入两款 dohnjoe 血迹资源，替换圆盾与附近长方体拖痕表现，保留 trail/2.8m 调查流程。修复贴花矩形底色；Windows Unity 2022.3.62f3 真实 Play Mode 选中、寻路、调查记录和提示隐藏通过；保存重开并移除探针。证据见独立工程 Evidence/blood-clue-20261106/REPORT.md；授权边界见 Review_Evidence/DEMO_BLOOD_SCOPE_20261106.md。断臂与徽记未完成，完整序章/性能/独立构建未回归；正式 0/13 批准与 T01–T16 不变。编辑前场景副本在同一 Evidence，管理快照在 Backups/DocsSync/20261106T154215938205 与 20261106T160233223492。未提交或推送。

| 日期 | 记录 | 范围与依据 | 审批/实测 | 恢复位置 |
|---|---|---|---|---|
| 2026-10-28 | DOCS-BOOTSTRAP | 按本轮用户授权建立 AGENTS、状态、13 独立模板、S01 v0.1 初稿、动态覆盖、审阅/测试索引与本地工具 | 文档检查见 Evidence；S01 待审；没有 Unity 实测 | Backups/Bootstrap_2026-10-28；Backups/DocsSync 下的更新前快照 |

未修改冻结 R/F；无设计变更 CR；无用户系统批准；无 Git commit；无外部发布。DOCS-BOOTSTRAP 是文档变更标签，不是提前分配的开发 Task ID。
后续追加：日期、来源/用户决定、文件及版本、需求/契约/任务影响、验证证据、恢复位置。不得用已批准历史行代表未批准新版本。

| 2026-10-28 | DOCS-DEMO-01 | 增加待审 Demo 目标与第一步范围；记录 Unity 空白工程及云仓库未验证；同步项目状态 | 未批准；无玩法测试 | 更新前 DocsSync 快照 |

2026-10-28 · DEMO-MOVEMENT-01：用户确认范围与移动方案，并明确 Demo 独立于最终游戏；创建独立 Unity 项目和移动场景。Play Mode 烟雾测试见独立项目 Evidence；鼠标/WASD 人工测试未执行，云仓库未验证。

2026-10-28 · DEMO-INTERACTION-02：独立 Demo 增加证物靠近与查看；Unity 播放模式检查通过，真实鼠标/WASD 输入仍未验证；改动前文件见独立工程 Evidence/BeforeInteraction_20261028。

2026-10-28 · DEMO-COMBAT-03：独立 Demo 增加训练目标、追击和自动普攻。Unity 播放模式自动检查通过；鼠标/WASD 人工检查未执行；正式美术未确定，测试占位体不代表风格决定。改动前备份见独立工程 Evidence/BeforeCombat_20261028。

2026-10-28 · DEMO-COMBATLOOP-04：独立 Demo 增加敌人接近/攻击、HP、胜败与重试；Unity 播放模式及原功能回归自动检查通过，键鼠和画面体验未测；备份见独立工程 Evidence/BeforeCombatLoop_20261028。

2026-10-28 · DEMO-DODGE-05：用户报告 WASD 和鼠标已验证；独立 Demo 增加 Space 闪避、短暂无敌和冷却。Unity 自动播放与战斗回归检查通过；Space 实际操作未测。原文件备份见独立工程 Evidence/BeforeDodge_20261028。

2026-10-28 · DEMO-INVESTIGATION-06：用户报告上一轮闪避测试通过；独立 Demo 加入证物、证词和可重试推理。Unity 调查自动播放及战斗回归检查通过；界面和鼠标体验未测。原文件备份见独立工程 Evidence/BeforeInvestigation_20261028。

2026-10-28 · DEMO-PROLOGUE-07：在独立场景中串联调查、战斗、导师标记与重试；Unity 自动播放及战斗回归通过，实际完整试玩未执行。修改前备份在独立工程 Evidence/BeforePrologue_20261028。

2026-10-28 · DEMO-PROLOGUE-REVIEW：用户反馈序章整体流程通过，证据见独立工程 Evidence/user-prologue-feedback-20261028.md；不扩大为最终游戏或 T01–T16 测试通过。

2026-10-28 · DEMO-GREYBOX-08：根据用户要求扩大并细化村庄、林地入口与外围空间；加入分散的三线索调查。Unity 自动可达性/流程测试与旧原型回归通过；未人工走图、未验证时长或最终美术。备份见独立工程 Evidence/BeforeGreybox_20261028。

2026-10-28 · DEMO-FOREST-09：按用户要求加入森林战斗引导、检查点重试、导师标记与结尾提示，界面字体统一放大；Unity 脚本编译与场景生成完成，本轮未运行玩法测试。备份见独立工程 Evidence/BeforeForest_20261028。

2026-10-28 · DEMO-ATMOSPHERE-10：用户确认整体方向并要求黑色、灯光和雾、参考 INSIDE；记录方向概念并生成独立氛围场景。仅脚本编译和场景生成，未运行画面或玩法测试；原灰盒保留，备份见 Evidence/BeforeAtmosphere_20261028。

2026-10-28 · DEMO-FOG-SAMPLE-11：用户同意三包素材；从 CC0 公开镜像导入 Kenney 烟雾纹理并生成分层雾样片。Quaternius 下载配额限制，Unity 森林包尚未领取；本轮不做画面或玩法测试。备份见 Evidence/BeforeFogSample_20261028。

2026-10-28 · DEMO-SOFTFOG-12：用户反馈雾团太小且重复；生成独立连续分层地面雾场景并用 Unity 摄像机渲染静态预览，旧场景保留。角色仍偏暗；动态、键鼠和性能未测。备份见 Evidence/BeforeSoftFog_20261028。


- 2026-10-28：独立 Demo 新增 PrologueForestAtmosphereReview 预览，调整植被颗粒与边缘、冷色灯光和分层雾；实际播放截图及遮挡渐隐自动检查见 Demo Evidence。画面仍有树冠块状和地面边缘缺陷，待用户审阅；未验证实际走动或性能。不改变最终游戏设计审批。


- 2026-10-28：新增 AI_HANDOFF_VampireHunter_20261028.md，汇总独立 Demo、素材来源、已知问题、用户反馈及测试证据；不改变设计审批或开发状态。

- 2026-10-28 · DEMO-FOREST-SHADER-13：用户指出树叶/地面植被与素材商店展示差距大，要求聚焦灯光与柔和雾气。核对原素材确认其无贴图、外观由顶点色 alpha × UV 量化噪声决定；旧 URP 着色器阈值 0.66 与原版 1.5 不符，是树冠块状的直接原因。新增 ForestFoliageURP.shader、SoftMist.shader 与场景 PrologueForestFinalReview.unity（旧场景全部保留）。Unity Test Framework Play Mode 走动测试通过：出货机位遮挡渐隐 49.2% 帧、最小可见度 0.180、0 次突变、相机跟随误差 0.00；走动由脚本移动 Transform 驱动且关闭 NavMeshAgent，不代表导航或键鼠输入通过，性能未测，无虚化。证据见独立工程 Evidence/forest-final-review-20261028.md、forest-asset-inspect.log、forest-walk-playmode.log、forest-walk-results.xml。未获美术批准，不改变最终游戏设计审批。

- 2026-10-28 · DEMO-FOREST-LIGHTS-14：用户要求加强黄色光源并在森林必经目标附近加入暖黄照明。村庄与导师暖灯统一提升到强度 2.8 并放大范围；新增森林检查点、训练敌人、南北入口、古堡远景标记共 5 处暖黄点光，导师标记因已有专用灯未重复添加。工具 ForestObjectiveLights.cs 幂等且可撤销。预览图 Art_Direction/FinalReview/lights_01..06；日志 Evidence/forest-objective-lights.log；坐标表 Evidence/forest-objective-lights-20261028.md。仅有光效无灯体，实际走图引导效果与帧率未验证。

2026-10-29 · DEMO-SETTLEMENT-ATMOSPHERE：用户明确要求实施光雾与渐隐恢复计划，追加村庄灯默认开启。独立 Demo 迁移、局部验证及恢复位置见集中开发记录第三轮；未执行完整玩法测试或性能测试，正式设计审批状态不变。

2026-10-29 · DEMO-SETTLEMENT-STRIPES：按用户两张实机参考图修复植被点阵与体积雾叠加的运动条纹，改为连续透明渐隐。目标 PlayMode 测试修复前后各 1/1 PASS（修复前用于复现），原始证据位于独立工程 Evidence/settlement-stripes-20261029；雾配置及场景本体不变。正式设计批准与基准测试不变。

2026-10-29 · DEMO-GUNSLINGER-IMPORT：用户指定 Sketchfab 本地人物素材，已转换静态网格/URP 材质并生成独立预览与预制体，重载检查通过。源模型缺骨骼和蒙皮，动作尚未接通；用户确认后续配基础动作。未修改聚落玩家或正式审批；详情见集中人物导入记录。

2026-10-29 · DEMO-HUNTER-RIG-ATTEMPT：无 Blender 环境生成 OBJ/贴图 ZIP，Mixamo 完整模型自动绑定未成功，错误为 Unknown error while generating motion。Chrome 登录由用户完成。轻量副本已生成但未上传；用户明确停止，记录过程与未验证项。未取得骨骼 FBX，未验证 Unity Avatar/动作，原模型与场景不变。


- 2026-10-30：独立 Demo 猎人银甲黑袍外观按用户原话批准；新增 Quaternius CC0 动作、独立玩家兼容场景与真实 Play Mode 证据，状态 Testing。正式系统 0/13 批准保持不变。

- 2026-10-30：按用户要求放慢翻滚并接入聚落新场景，实际移动/翻滚验证及截图已记录；原场景保留，正式审批未变。

- 2026-10-30：完成左手肩前探路火把整合，按后续要求攻击时保留持握，实测并保存独立场景/玩家/Markdown，正式审批未变。


### 2026-10-30 — 独立 Demo 火把纠错
用户反馈暗火、旧位置点光、攻击脱握。手持火焰直接复用地面火把 HDR 材质；原主 Light 连同体积光/减雾/MicroAVL 移至火头，强度3.5范围9保留，辅助补光不动。新增 LeftHand 固定掌心挂点，火把同时继承位置与旋转，避免攻击时独立世界朝向脱握。真实 Play Mode 检查三面、移动、0.8秒翻滚、连续攻击与恢复；12次攻击采样挂点位置/旋转误差0，目标HP30→0。保存重开场景与玩家Prefab，测试驱动已移除，Console0错误/2警告。证据见独立工程 Evidence/hunter-torch-correction-20261030；完整键鼠/极限姿态仍待回归。未修改GDD、正式系统审批或原批准外观。

2026-10-30：举火把姿态细化，收回左手并屈肘，手/肘目标随实际步伐同步起伏，通过手腕校正竖直且保持掌心刚性绑定。真实Play Mode16次Run采样手高1.55–1.60m、倾角0度；12次攻击采样挂点误差0，目标HP30→0，0.8秒翻滚与恢复正常。Saved and reopened; probe removed; errors=0 warnings=2。证据 Evidence/hunter-torch-natural-20261030，观感待用户审阅；未改变GDD或正式审批。

2026-10-30：独立Demo任务窄路版已保存至 Assets/Demo/Scenes/PrologueSettlement_HunterTrails.unity，TerrainData独立副本。整理六类任务点的约1米窄土路，隐藏21处低矮植被，零散放18块石头/3段短栅栏，疏开拖拽痕迹视线中的9棵树。沿用玩家火把、灯光、任务状态和移动逻辑。真实PlayMode六处接近段均PathComplete/剩余0，保存游戏视角和细节截图；Saved and reopened  probe removed; errors=0 warnings=2。完整出生点连续键鼠流程与观感待用户试玩审阅，未改变GDD或正式审批。详情 Objective_Trail_Integration.md、Evidence/objective-trails-20261030。

2026-10-30：拖拽线索标识改为斜放圆盾（Viking Village pf_shield_03）+金色菱形及DRAG CLUE字样，位置仍(32,.1,-1.4)，保留clueId=trail和2.8m调查范围。Unity真实PlayMode射线选中通过，原BeginInteraction流程后examined/HasTrail为true，调查后提示隐藏。截图见Evidence/trail-clue-marker-20261030/gameplay.png和detail.png。saved and reopened=Assets/Demo/Scenes/PrologueSettlement_HunterTrails.unity; test probe removed; errors=0 warnings=2。未改变GDD或正式审批。

2026-10-30：新建起伏与室内窗光副本 PrologueSettlement_TerracedInteriors.unity，原HunterTrails及资源保留。村落房屋平台0.5–2.73m，道路增设最高1.05m连续坡顶，独立地形及导航重建。关闭32处室外环境灯、保留玩家火把/月光；11屋室内暖灯+25窗位投光，完整配置体积散射/去雾/窗面发光与Bloom。34环境贴图降一级副本、17材质副本，独立URP renderScale.9/阴影优化。真实PlayMode四线索PathComplete，出生点到村内道路实际步行高度0.637–2.625m，终点剩余0.380m；灯光去雾开关0/1通过。2940x1446编辑器三机位短测FPS12.69/14.27/10.75→17.66/19.20/12.73，不代表独立构建长期帧率。Saved and reopened=Assets/Demo/Scenes/PrologueSettlement_TerracedInteriors.unity; probe removed; errors=0 warnings=3。细节见 Terraced_Village_Integration.md 与Evidence/terraced-village-20261030；观感待审，未改变GDD或正式审批。

2026-10-30：按用户新指示恢复广场篝火（3循环粒子、闪烁灯、体积光及去雾），玩家火把强度3.5→6.5/范围9→13m。使用原Character Constructor模块组装村民证人第一版：灰绿布衣、棕裤、皮靴、露脸男性，独立Prefab和NPCVillagerReview场景。原Humanoid/66骨蒙皮保留，Idle实播，7启用模块无空骨；地图原证人调查流程实测HasWitness=True。Saved world=Assets/Demo/Scenes/PrologueSettlement_TerracedInteriors.unity probe removed Saved review=Assets/Demo/Scenes/NPCVillagerReview.unity probe removed; errors=0 warnings=2 。停在用户候选外观审阅，不继续AI或更多NPC，不改变正式审批。证据Evidence/villager-candidate-20261030，说明NPC_Villager_Candidate.md；本轮未重新测FPS。

2026-10-30：用户同意村民第一版并要求抱拳/交互指路。当前起伏村落证人接入原Humanoid IK与独立手指动作层，待机抱拳面向主角；原调查成功后0.45s放臂，双臂放下再等1.5s，左手指下个目标。原DemoInteractable仅加Activated通知，原记录/任务规则保留。真实PlayMode射线命中及BeginInteraction流程通过，Waiting采样确认，实际等待1.516s、左臂朝目标角差约0.51度，HasWitness=True；保存截图clasp/lowered/point.png。Saved and reopened=Assets/Demo/Scenes/PrologueSettlement_TerracedInteriors.unity; probe removed; errors=0 warnings=2。未回归全部目标分支、极端接近角度或完整序章。详情NPC_Villager_Gesture_Integration.md与Evidence/villager-gesture-20261030；正式审批不变。

- 2026-10-30 · 文档整理：按用户“很好。完善开发记录”，新增独立Demo当前交接记录及证据索引，更新最新试玩入口、NPC初版与当前手势状态、实测/未测边界、过期FPS说明及资源摘要。仅文档更新，无Unity功能变更、无新增功能实测；GDD及正式0/13批准保持不变。

## 2026-10-31：GitHub私有迁移准备

用户明确授权上传GitHub。已核对JeremiahTaorong登录，初始化本地Git及Git LFS，保留完整Demo/包配置/已导入素材/开发记录/历史工作文件，排除缓存和诊断日志。原始3GB可选地牢安装包未纳入；Windows可按原来源另下，当前Demo不依赖。新增WINDOWS_SETUP、文件校验工具与迁移记录，待推送和远程文件核验；未修改GDD或正式审批。

## 2026-10-31：GitHub工程与原始素材包上传完成

私有仓库：https://github.com/JeremiahTaorong/Vampire-Hunter 。完整Unity工程、已导入素材、Packages配置、原始保留工程、开发记录及旧角色制作文件已入库；忽略缓存、个人设置和诊断日志。1,019去重LFS对象远程全部可取，5个实际下载样本校验通过；独立克隆核验4,660普通文件及1,151 LFS指针与初始清单一致，文档check通过。原约3GB地牢安装包已分两卷上传同一私有Release，服务端三附件SHA-256与本地一致，合并流匹配原包。

根WINDOWS_SETUP.md提供D:\VH克隆、Git LFS拉取、校验和打开独立Demo的步骤；OptionalPackages保存原始分卷摘要，Tools/restore_optional_package.py负责无损合并。未声称Windows实际导入/玩法/FPS已验证，正式0/13批准不变。迁移证据见Docs/03_Management/Evidence/GITHUB_TRANSFER_20261031.md。Mac上保留原始资源与文件。


2026-11-07 · DEMO-ZOMBIE-INTEGRATION：按用户“Windows 更改已 git 下来，读取并把红色敌人换成我们的僵尸”要求，读取 4fc1b8f 并在最新 TerracedInteriors 场景保留原敌人对象/碰撞/任务引用，替换为 FREE Shirtless Zombie 及自制蹒跚、外张扣抓动画。Mac Unity 实播通过追击、检视暂停、命中/退开落空、检查点重试、选中、击杀解锁导师线索与完成状态机；API 驱动，不等于完整键鼠/Windows/构建通过。未提交或推送，不改变正式审批。参数、截图、原始失败与复测、恢复位置见 VampireHunter_Demo_Independent/Evidence/zombie-integration-20261107/REPORT.md。


2026-11-08 · DOCS-FOLDER-ORGANIZATION：按用户要求整理目录。外围工作区分为当前工程入口、项目资料、设计参考、独立验证和历史归档；47,342 个旧预览文件、14,386 个独立验证文件整包移动并逐文件核对 inode/大小/时间。当前 Git/Unity 工程原路径保留，Unity Assets 和 .meta 未移动。8 份零散说明归入 Docs/06_Demo_Integration 的 Characters/World/Lighting，修复链接及工作流地图索引，新增目录导航。移动摘要见 Docs/03_Management/Evidence/FOLDER_ORGANIZATION_20261108.json；整理前备份见 Backups/FolderOrganization_20261108。保留此前全部未提交改动，包括已存在的四个材质尾数差异；本轮不改玩法、不重新运行 Unity、不提交或推送。


2026-11-08 · DOCS/DEMO-GITHUB-SYNC：按用户明确要求将整个项目推送至现有私有 GitHub main。纳入僵尸整合、目录整理、文档/证据，以及独立验证、旧森林源码和参考资料；排除缓存、个人配置和诊断日志。授权、复制校验及推送后核验结果见 Docs/03_Management/Evidence/GITHUB_SYNC_20261108.md。正式审批和玩法验证范围不变。


2026-11-08 · DOCS-GITHUB-VERIFIED：完整项目源码提交 da392b5 已推送至 JeremiahTaorong/Vampire-Hunter 的 main；125 个 LFS 对象/约156MB 上传完成，远程分支 SHA 与本地完全一致。文件完整性和文档检查通过；仅同步交付，不改变正式系统审批与未测范围。实际核验见 Docs/03_Management/Evidence/GITHUB_SYNC_20261108.md。


2026-11-08 · DOCS-GITHUB-VISIBILITY：用户在了解原始素材与完整历史公开范围后明确确认公开当前整个仓库。已将 JeremiahTaorong/Vampire-Hunter 改为 Public，GitHub 返回 isPrivate=false / visibility=PUBLIC；未添加协作者或改变写权限。记录见 Docs/03_Management/Evidence/GITHUB_VISIBILITY_20261108.md。


2026-11-08 · DEMO-SHARED-PLAYER-MOTION：按用户要求单列跨章节人物运动模块。提取最新玩家的共享 Prefab，去掉序章任务/调查及场景相机引用，新增章节相机绑定和 A/B 两个独立示例。真实 Unity 双场景运行 28 项检查通过，涵盖导航、翻滚、攻击、火把、受击和死亡。原场景、玩家 Prefab 与控制脚本摘要不变。GitHub 入口 Modules/PlayerMotion/README.md；依赖和未测边界明确记录，不声明未来全部章节或通用 SDK 通过。证据见 VampireHunter_Demo_Independent/Evidence/player-motion-module-20261108/REPORT.md。


2026-11-09 · DOCS/PROLOGUE-HANDOFF：汇总今日剧情、参考UI修复、Field Notes跨Scene保留与章节片头，新增开发记录当前交接、修复过期入口与待完成列表；更新workflow_state摘要后同步派生状态。只整理记录，未新增玩法测试、正式批准、提交或推送。


2026-11-09 · DEMO/CHAPTER-CAMERA：按用户选择实现片头肩后近景起幅、0.6–4.0秒升起后拉并精确回到游戏机位；播放期间暂停DemoCamera并直接驱动同一相机，结束恢复位姿与跟随。真实窗口Play Mode 29项断言通过，六状态截图自查无可见穿模；前两轮采样失败保留不计通过。未验证实际键鼠、Windows、独立构建与最终观感；未提交推送。证据见VampireHunter_Demo_Independent/Evidence/chapter-reveal-camera-20261109/REPORT.md。


2026-11-09 · DEMO/CHAPTER-AUDIO：用户反馈片头背景音有噪声；将程序化滤噪风声+钟声重制为无宽带噪声的低频持续音+单声钟响，导入改为PCM、关闭归一化。最终Play Mode 30项断言通过（含5.2秒加载与播放）；前后频谱与合成脚本见Evidence/chapter-reveal-audio-20261109。主观听感、Windows、构建未验证；未提交推送。


2026-11-09 · DEMO/CHAPTER-TRANSITION：用户反馈片尾跳到第一个任务点；逐帧探针确认正常流程相机/玩家无位移，原因系残留的LatestStoryUiVerification自动测试把玩家Warp到徽章；已停止该进程，并给测试加入结束恢复玩家位置和120秒超时。证据Evidence/chapter-reveal-transition-20261109；未改玩法代码，未提交推送。


## 2026-11-09 庭院独立Demo

用户授权先完成不需登录部分及本地执行。新增五区灰盒、PBR灯光候选、共享玩家章节接管、血兽扑击、Human圣水原型、调查门控、独立安全存档及区域门联调。阶段文件、真实测试和素材缺口见 [庭院实现报告](../06_Demo_Integration/World/Courtyard_Implementation_20261109.md)。未修改冻结基准或正式系统批准，原序章场景未重写。

2026-11-09 · DEMO-COURTYARD-RIGHTWARD：按用户明确纠正，参照最新序章恢复透视跟随镜头，庭院入口至出口改为向右；同步几何、玩法点、导航及生成器。两场景方向/可达性与43项Mac Play Mode回归通过。证据及恢复路径见庭院实现报告末节；最终美术与物理键鼠/构建未验收，无提交推送。

2026-11-09 · DEMO-COURTYARD-ASSETS：读取用户新加五个资源包，完成 Unity 实际 FBX 导入、URP材质、独立预制体及渲染预览；五个均成功。高面数和归一化尺寸需后续处理，庭院场景未改。详见 World/Courtyard_Assets_Import_20261109.md。

2026-11-09 · DEMO-COURTYARD-REDESIGN-V1：按用户方案和图一重建Presentation，五类模型两档LOD、军营/教堂/喷泉/可走石桥、序章植被岩石与火焰、光雾和导航已落地。七站位可达及最终45项实际Play Mode通过；历史过桥超时保留且根因未确认。视觉未达“几乎完全一样”，保持Testing；详见 World/Courtyard_Redesign_V1_20261109.md。未提交推送，正式审批不变。

2026-11-09 · DEMO/COURTYARD-VISUAL-V2：按用户“按图一精修V1视觉”“地图的凹陷和坡度做出来，拱桥下做出有反射的水体”“可以调用prologue中的更多资产”，在 V1 布局与玩法不变的前提下精修庭院视觉：冷色月光/夜景天空盒/体积雾、去黄材质、边缘聚簇植被与围墙常春藤、桥下沟谷坡度与岸线、平顶石拱桥（桥面齐平、半圆拱券弧形衔接）与自定义反光水体（天空盒环境反射、双层法线、菲涅耳）。最终场景 45 项真实 Play Mode 与七站位导航全部通过；视觉状态仍为 Testing，水面为环境反射非逐帧平面反射，LOD0 约 695 万三角面未做性能验收。未改冻结基准与 0/13 正式批准，未提交推送。详见 Docs/06_Demo_Integration/World/Courtyard_Visual_V2_20261109.md 与 Evidence/courtyard-visual-v2-20261109/REPORT.md。

2026-11-10 · DEMO/COURTYARD-RUINS-IMPORT：按用户“重新加入了3个新资产，检测导入Unity，并给我照片”，将 ancient-ruin-c（GLB）、ancient-ruins-pack（RAR 内 FBX 套件）、ruined-elden-ring-church（FBX）导入独立 Demo，生成 URP 材质、预制体与 11 张预览渲染。GLB 因 Unity 2022.3 无原生 glTF 导入器，改由编辑器脚本直接解析并生成网格资产。三个均退出 0；未放入场景、无碰撞/LOD/导航，Alpha 与 AO 未接入，来源与许可待补。详见 World/Courtyard_Ruins_Import_20261110.md 与 Evidence/courtyard-ruins-20261110/。未提交推送，正式审批不变。

2026-11-10 · DEMO/COURTYARD-REBUILD：按用户“用新导入的三个资产和之前的所有资产重新做地图，必须完全和此图一样，灯光和水体下一轮再加，做出高低落差和层次，高起的地方主角也能上去”，在 Courtyard_Presentation 内重建 Environment：中央喷泉广场、西营地与拱廊露台、北侧 2.4m 分层陵墓露台与两组台阶、东侧礼拜堂基座、南侧峡谷石桥、外圈崖壁；新三包与既有五包全部按图归位。11 个位置的 NavMesh 路径全部 PathComplete（含露台 y=2.44、桥面 y=0.57）。光照仅为可读性调整，水体、瀑布和最终美术留待下轮。首次运行备份路径写错，改动前场景未被备份且从未提交，最近恢复点为 Backups/Courtyard_Rebuild_20261110 的 V2 场景。详见 World/Courtyard_Rebuild_20261110.md 与 Evidence/courtyard-rebuild-20261110/。未提交推送，正式审批不变。

2026-11-10 · DEMO/COURTYARD-REBUILD-R2：用户驳回首版（外围围墙、地图缩小、礼拜堂反向、高差不足）。删除外围围合；四向渲染标定礼拜堂正立面后改为 200° 面向广场；重做高差：陵墓露台 4.4m 拱廊挡墙+双段大楼梯、西拱廊露台 2.6m 带下层拱廊与柱廊屋顶、礼拜堂基座 1.0m、石桥 0.5m、南侧峡谷约 12m；全景相机按参考图视角并在交付前渲染自查。11/11 导航路径通过。光照/水体仍按下轮处理，画面观感与细节密度仍与参考图有差距。详见 World/Courtyard_Rebuild_20261110.md 与 Evidence/courtyard-rebuild-20261110/。未提交推送，正式审批不变。

2026-11-10 · DOCS/COURTYARD-HANDOFF：按要求核对本轮全部改动已入库记录，并补充交接材料：参考图存档到 Docs/06_Demo_Integration/World/Reference/courtyard-target-20261110.webp，新增交接 Prompt（Courtyard_Rebuild_20261110_Handoff_Prompt.md），在重建说明中补“本轮文件清单”和参考图链接，World 索引同步。仅文档，无玩法或 Unity 改动；未提交推送。


2026-11-10 · DEMO/COURTYARD-REBUILD-R3：用户再次驳回布局后重做连续7m二层、中央上行楼梯、地面柱亭营地与礼拜堂比例；最终11/11导航通过，三个二层目标采样y=7.08m。已查看全景，仍存在挡墙、桥、营地和背景等明显差距，视觉未通过。详见World/Courtyard_Rebuild_20261110.md第三轮记录与Evidence/courtyard-rebuild-r3-20261110。未提交推送。


2026-11-10 · DEMO/COURTYARD-ARC-SOUTHWEST：持续修正弧形二层、一层比例及喷泉/楼梯重合；用户“现在对了”后按局部图扩建左下石铺步道、断续栏杆、残柱、崖壁及植被，17/17导航通过。结构方向认可不等于最终视觉或正式系统批准。详见World/Courtyard_Rebuild_20261110.md第四轮及Evidence/courtyard-southwest-20261110。未提交推送。


2026-11-10 · DEMO/COURTYARD-HEADLAND-CORRECTION：用户驳回栏杆外侧步道，已替换为桥左突出陆地、陆地外缘栏杆、栏杆下直接悬崖、向内收至桥头。17路径+4处栏杆外无同高导航面共21项通过，桥路径修复绕远后50.9m。最终Evidence/courtyard-headland-20261110，旧southwest方案保留为驳回历史。未提交推送。


2026-11-10 · DEMO/COURTYARD-TOMB-CHAPEL：陵墓放大至18m，后移并与楼梯顶留3.20m平地，按最新要求整体右移6m；修复PrefabFit清除礼拜堂导入旋转导致的倒伏，取消错误Z90叠加，重排右侧建筑组。编辑器内RunLive验证20路径+4外缘检查通过，证据Evidence/courtyard-tomb-chapel-20261110。批处理项目锁退出134已如实保留，未强关用户Unity；未提交推送。


2026-11-10 · DEMO/COURTYARD-FULL-REBUILD：按用户“开始实施、确保全部完成可验收”执行 Phase 0–5 全阶段重建。新增透视参考机位；二层实体墙+藤蔓+纹章旗、左后凉廊下层拱廊/坡屋顶、礼拜堂放大+尖拱发光窗、桥加宽、营地脊帐、瓶式栏杆+石瓮、入口木门/神龛；接入 PolyHaven 2k 材质、暖色光照、喷泉/峡谷水面与细节。批处理退出0，29/29 导航检查通过（25 路径+4 外缘）；英雄件均为 PLACEHOLDER 近似体，瀑布暂缺，键鼠/构建/性能未验收。详见 World/Courtyard_Rebuild_20261110.md 末节与 Evidence/courtyard-full-rebuild-20261110。未提交推送，正式审批0/13。


2026-11-11 · DEMO/COURTYARD-CHAPEL-MOVE：按用户“最右侧应有礼拜堂，原图朝向对但放置地点不对，应放在最右侧中间”将 collapsed-gothic-chapel-ruin 连同基座/台阶/发光窗/墓地整体右移（中心 x=31，基座 x=24..43），圆殿顺延至 (44,12) 并保持原朝向，东出口/墓碑区调整。批处理退出0，29/29 导航检查通过；新增分区标注 map-zones-plan.png / map-zones-perspective.png。占位资产与未验收边界不变，未提交推送。


2026-11-11 · DEMO/COURTYARD-NEW-ASSETS：接入用户新增 hooded-figure-statue（GLB）、medieval-tent（DAE）、medieval-market-tent-02（FBX）。在 ThirdParty/NewAssets20261111 下导入并生成 URP 材质/预制体，替换喷泉与陵墓石像、营地 3 顶程序化帐篷；生成器保留旧占位回退。批处理退出0，29/29 导航通过；导入报告与预览见 Evidence/courtyard-new-assets-20261111，场景渲染见 Evidence/courtyard-full-rebuild-20261110/plaza.png。未提交推送。


2026-11-11 · DEMO/COURTYARD-PROLOGUE-LIGHTING：按要求复制当前场景为 Courtyard_Presentation_PrologueLighting.unity，原场景不动；复制场景移除原庭院 Lighting/Volume，搬入 Prologue 的 Lighting（16灯）、Post processing Volume、Settlement atmosphere 体积雾与 RenderSettings。原样搬入全黑，故将14盏Prologue灯按庭院关键点重定位、Moonlight/环境光适配、体积雾克隆为 CourtyardPrologueAtmosphere.asset（density=.25、主光贡献开启），未改 Prologue 共享 profile。证据 Evidence/courtyard-prologue-lighting-20261111；复制场景未单独重跑导航/Play Mode。未提交推送。


2026-11-11 · DEMO/COURTYARD-FOG-PATCHES：在复制场景 Courtyard_Presentation_PrologueLighting 中加入团雾/浓雾：体积雾克隆 profile density .55、attenuation 20、tint .32、主光贡献开启；新增20个柔边雾片（FogPatch α.48 / FogPatchDense α.72，峡谷横向+交叉竖片，营地/礼拜堂/突出陆地/桥/背景低雾，已移除贴墙白条）。新增 Runtime/FogDrift.cs 做 Play Mode 低频漂移；漂移探针 PASS（4秒0.182m）。原 Courtyard_Presentation 不动；证据 Evidence/courtyard-fog-20261111。键鼠/构建/性能未验收，未提交推送。


2026-11-11 · DEMO/COURTYARD-ROCK-PACKS：导入用户新增 mossy_stone_wall_2k / rock_face_02_1k / rock_moss_set_02_2k（.blend 经 Blender 5.2.3 无头转 FBX），生成 URP 材质/预制体并渲染预览。mossy_stone_wall 实为材质展示球/平面（只取材质），rock_face 为单块岩壁（4.87×4.73×3.47），rock_moss_set 为7块苔藓岩石（单块1.2–2.2m）。本轮未改任何场景；评估见 World/RockPacks_Assessment_20261111.md 与 Evidence/rock-packs-20261111。未提交推送。


2026-11-11 · DEMO/COURTYARD-WALL-PROPS：二层弧形挡墙534块砌块、盲拱拱券与基墩改用 mossy_stone_wall_2k 材质（tiling .5，diffuse+normal）；营地加入 Props20261111 的 Cart/Well/Crate×2/Fence×2/Bench_2/Bags/Cauldron/Package_1（Reuse缩放贴地、无碰撞）。主场景重建29/29导航通过；复制场景从更新主场景重新生成并重加 Prologue 灯光/雾。证据 courtyard-full-rebuild-20261110/reference.png、west.png、plan.png 与 props-20261111。未提交推送。


2026-11-11 · DEMO/COURTYARD-WALL-RELIEF：二层挡墙打破单一贴图重复：砌块尺寸/深度/切向随机，4个材质变体（tiling .28–.62、冷暖tint）轮换，约10%突出面石；新增6道扶壁、檐口+齿饰、束腰线、8个盲拱、4个牛腿石瓮、中段藤蔓、墙脚3组 rock_moss_set 岩石。主场景29/29导航通过；复制场景重建并重加 Prologue灯光/浓雾/漂移。证据 reference.png/west.png/plan.png。未提交推送。


2026-11-11 · DEMO/COURTYARD-IVY：接入 low-poly-ivy（Blender无头转FBX、URP alpha-clip、禁用LOD1/2），生成器新增 PlaceIvy/IvyDressing，约96组藤蔓铺到二层挡墙/墙顶、凉廊、礼拜堂基座、桥外侧、西石门、突出陆地内外崖壁、陵墓台缘、背景崖壁；VineClump改为优先使用该资产。主场景29/29导航通过；复制场景重建并重加 Prologue灯光/浓雾/漂移。证据 Evidence/ivy-20261111 与 courtyard-full-rebuild-20261110/reference.png。未提交推送。


2026-11-11 · DEMO/COURTYARD-STONEWORK-IMPORT：导入用户新加的四包石作资源：gothic-architectural-structures（.blend 经 Blender 5.2.3 无头转 FBX，三联尖拱柱廊 6,912 面）、stone-stairs（zip 内 DAE，295,468 面，双跑带平台）、stone-pillar（FBX，1×1×3.17m）、Balustrade balcony Arch-Stone（OBJ 毫米制→0.001 缩放，2.21×1.02×0.39m，230,808 面/跨）。生成 URP 材质、五个预制体与双视角预览，报告 Evidence/stonework-20261111，脚本 Editor/StoneworkImport20261111.cs，批处理退出 0。并按参考图给出放置判断：哥特单跨→左后凉廊柱廊与两处拱廊面、双跑楼梯→中央大楼梯（需改梯井尺寸）、石柱→广场残柱与桥头端柱、宝瓶栏杆→二层露台/陵墓前场/桥侧/突出陆地外缘（735 件可降到约 40 模块）。两者面数偏高需减面或加 LOD。本轮未改任何场景，无碰撞/LOD/导航/Play Mode 验收；四包均无许可文本。未提交推送，正式审批 0/13。


2026-11-11 · DEMO/COURTYARD-STONEWORK-INSCENE：按用户要求在复制场景 Courtyard_Presentation_PrologueLighting 中全部实施四包石作：哥特尖拱柱廊 7 跨替换左后凉廊柱列；导入的双跑楼梯（拉长梯段至 38°/37° 以进 45° 导航上限、补顶部平台碰撞）替换中央大楼梯；石柱 3 根做突出陆地残柱、4 根做桥端角柱；宝瓶栏杆 78 跨替换全部程序化栏杆（二层露台/陵墓前场/桥两侧/陆地外缘），原 Baluster 五件套与四处栏杆构件全部删除。另修：栏杆减面至 12,694 面、石柱 100× 导入缩放与 −90° 旋转、桥整体由 −12° 改 +3° 使西端落在陆地上、桥端补可见坡道与斜坡护栏、桥面铺装关闭阴影。主场景 29/29 导航通过、批处理退出 0；复制场景灯光/雾重建退出 0。检查图 Evidence/courtyard-stonework-check-20261111（临时关雾，不保存场景）。未做键鼠/构建/性能验收；雾色与参考差距如实记录。未提交推送，正式审批 0/13。


2026-11-11 · DEMO/COURTYARD-STONEWORK-FOLLOWUP：按用户追加反馈修正——广场铺装半径 11m→9m、喷泉整体 0.85 缩径，避免与桥西端重合；桥身由 0.44m 加厚到 1.6m、拱券圆心 −8.5→−10.1，消除拱顶穿出桥面造成的黑斑；桥中段补暖色点光。主场景 29/29 导航通过、批处理退出 0；复制场景灯光/雾重建退出 0，检查图 Evidence/courtyard-stonework-check-20261111 已更新。未做键鼠/构建/性能验收，未提交推送。


2026-11-12 · DEMO/COURTYARD-IVY-ATTACHMENT：修正整套藤蔓样品按包围盒居中导致的悬空。改用单株网格，沿支撑面方向采样，命中砌块、檐口、凉廊、门板、礼拜堂基座、四段栏杆或崖边石基后放置。移除无支撑的旧悬挂组和崖边占位藤蔓。重建使部分随机碎石、植被与墙面细节重新分布。主场景批处理退出 0，附着采样 73/73 命中，导航 29/29 PASS。复制场景重建 Prologue 灯光及 20 个雾片，批处理和关雾出图均退出 0。两场景各核对 73 个藤蔓实例，无临时探测体残留。证据 Evidence/courtyard-ivy-attachment-20261112，修改前快照 Backups/Courtyard_Ivy_Attachment_20261112。未做键鼠、独立构建、Windows 或性能验收。未提交推送。


2026-11-12 · DEMO/COURTYARD-NATURE-DRESSING：按确认用工程内现有资产补植被与岩石，独立随机种子保留原有装饰分布。新增 253 个装饰实例，含 13 棵阔叶／针叶树、独立苔藓岩块、远景岩壁、碎石、蕨类、灌木、草与小花。低处按地表采样，绕开中央铺地、楼梯、桥面和主通道。修正针叶材质发白、前景薄岩片外露和草片透明边缘。主场景 29/29 导航通过，藤蔓附着 73/73。复制场景重建 Prologue 灯光与 20 个雾片并复核截图。证据 Evidence/courtyard-nature-dressing-20261112，场景快照 Backups/Courtyard_Nature_Dressing_20261112。瀑布、灯光风格、键鼠、构建、Windows、性能仍待后续验收。未下载、未提交推送。


2026-11-12 · DEMO/COURTYARD-PAVING-SAMPLE：使用现有资产重做喷泉外五道石环、左前景旧石路与 2.4m 桥西接路。喷泉尺寸及 9m 广场边界沿用，346 块铺石合并为一个三材质槽网格，221 处植被和碎石按地表落位，苔藓与泥土混入地面。三根旧石柱截切封顶为约 1.5m、2.7m、0.4m，另有一段倒柱。桥西旧桥台顶面降到坡面下，保留原坡道碰撞，移下样段内三只悬空石瓮。主场景 29/29 导航通过，藤蔓 73/73，复制场景重建 Prologue 灯光与 20 个雾片。实际 W 键走完喷泉外圈—残柱组—西坡道—桥面，测试辅助仅在起点放置角色、对准视角并暂停战斗。独立鼠标复测收到点击，但游戏视图读取坐标在窗口外，目标寻路未确认。保存同机位前后对照、浓雾图和三个玩家高度近景。证据 Evidence/courtyard-paving-sample-20261112，备份 Backups/Courtyard_Paving_Sample_20261112。未下载、未提交推送。


2026-11-12 · DEMO/COURTYARD-MASONRY-DETAIL：沿用项目内资产。墙根、柱础和崖边新增 21 片群落、228 株草／蕨／小花，地表苔藓与泥土渐变连成斑块，石缝及通行带分开处理。倒柱与三块碎石沿断面下坡方向布置。桥两端共四座石墩加厚压顶与暖色火盆，沿用原桥面及栏杆碰撞。挡墙三处、礼拜堂基座两处新增浅龛、外挑墙脚、砌块和碎石，两处旧扶壁移到龛侧。藤蔓保留在檐口、拱梁和栏杆，凉廊柱身与旗面露出；附着采样 80/80。主场景导航 29/29，复制场景重建 Prologue 灯光与浓雾并完成近景出图。本轮未复做键鼠或性能验收。证据 Evidence/courtyard-masonry-detail-20261112；快照 Backups/Courtyard_Masonry_Detail_20261112。未下载、未提交推送。


2026-11-13 · DEMO/COURTYARD-TOMB-STAIR-CLEARANCE：陵墓主体及其碰撞、前场石棺和雕像向右平移 4.5 m，主体横向边界 x=4..22 m。楼梯轴线 x=2.5 m，新增 NavMesh 直线检测 z=25.2..32.0 m，通过。主场景 30/30 PASS，复制场景灯光、浓雾重建和关雾检查图均退出 0。证据 Evidence/courtyard-tomb-clearance-20261113，快照 Backups/Courtyard_Tomb_Stair_Clearance_20261113。键鼠未复测。


2026-11-13 · DEMO/COURTYARD-EAST-WOODLAND：复用现有岩石和树木，在陵墓右侧至礼拜堂后方加 14 块巨石、31 棵针叶及阔叶树。由地表采样定位，新装饰无碰撞。主场景 30/30 导航通过，复制场景重新应用灯光与浓雾。证据 Evidence/courtyard-east-woodland-20261113，备份 Backups/Courtyard_East_Woodland_20261113。未重跑键鼠。


2026-11-13 · DEMO/COURTYARD-EAST-FOREST-INFILL：按用户截图加密陵墓右侧至礼拜堂后方的前坡。用 Polyeler 和 Fantasy Forest 共六种树模型增植 21 棵；另落位 24 块苔藓岩与小石、1 株灌木。新装饰按地表落位，无新增碰撞。主场景 30/30 导航通过，藤蔓 80/80，复制场景重建 Prologue 灯光、浓雾并完成同机位和前坡近景。证据 Evidence/courtyard-east-forest-infill-20261113，备份 Backups/Courtyard_East_Forest_Infill_20261113。本轮未复做键鼠或性能验收。


2026-11-13 · DEMO/COURTYARD-LOWER-DETAIL：接入用户提供的 Cobblestone Floor 001、Forest Ground 04、Fern 02 三套 Poly Haven CC0 资产。增加 234 块石板连接西门及营地、楼梯和礼拜堂，新增六件残柱与柱础、180 丛草、48 丛蕨和 24 丛小花。主场景导航 30/30、藤蔓 80/80，浓雾交付场景程序驱动角色走通八个点。实体键鼠、性能、构建与 Windows 待验收。证据 Evidence/courtyard-lower-detail-20261113，快照 Backups/Courtyard_Lower_Detail_20261113。

2026-11-14 · DEMO/COURTYARD-WALKABLE-MAP：以只读批处理对浓雾交付场景做全场景可行区域实测。以 0.40m 网格栅格化已烘焙 NavMesh，得到 63,256 个采样点、约 10,121m2 可行面（出生点连通 8,180m2），16 个连通块含 15 处孤岛。主庭院西门、营地、喷泉、桥面、礼拜堂、楼梯上出口、陵墓露台、凉廊路径均 Complete；西、北、东山体命名探针亦为 Complete，但其多无 groundMask 碰撞体，需实体 WASD 复核能否走出庭院；楼梯轴 41.2% 采样无地面碰撞，点击可能无法落点；51 个低净空点集中在楼梯上段下方。两份场景与交付场景 meta 的 SHA-256 与快照一致。证据 Evidence/courtyard-walkable-map-20261114，快照 Backups/Courtyard_Walkable_Map_20261114。未提交推送。

2026-11-20 · DEMO/COURTYARD-NAV-BOUNDARY：按用户确认把庭院边界限制在庭院内，并修复楼梯与露台护栏。生成器新增 6 个 Not Walkable 的 NavMeshModifierVolume（西侧山体、西南外缘、东侧、北侧高地、陵墓东坡、楼梯顶层下方）；楼梯碰撞坡道加宽到 7.0m、顶层平台加厚填腔；露台护栏碰撞条从 y=0.7 抬到 y=7.7。主场景 30/30 PASS；可行图复测 32,163 采样点、可达 4,070m2，西侧山体、北侧高地、陵墓东坡均不可达，东侧拱门等原路线仍 Complete；低净空 51→7。编辑模式边界探针全 PASS，楼梯中段、东侧与顶层点击射线均 PathComplete。Play Mode 批处理两次卡在场景初始化，未进入播放状态，实体键鼠仍未验证。交付场景 meta 哈希与快照一致。证据 Evidence/courtyard-nav-boundary-20261120 与 Evidence/courtyard-walkable-map-20261120，快照 Backups/Courtyard_Nav_Boundary_20261120。未提交推送。

2026-11-25 · COURTYARD-V3：正式浓雾庭院二楼回廊按现有围栏拟合局部圆弧，七柱六跨，自建尖拱、分段屋盖、束柱、烛台和壁灯，接入正式 CameraRig 的逐件遮挡处理。原护栏、碰撞、导航、楼梯和 Room 01 玩法流程沿用。Unity 2022.3.62f3 macOS Metal 构建通过，回廊七站往返和跟随镜头检查通过，Room 01 程序回归 64 项通过。报告、实机图与原场景快照在 ECE3200 期末项目工作区 01_项目资料/Courtyard_V3_实机验证。人工键鼠、Windows 与最终美术评审待验。正式审批与测试索引沿用。

2026-11-25 · COURTYARD-V3-REAR：按效果图补建二楼回廊后排三段石屋，墙面和屋檐沿半径 104 m 的浅弧，东侧檐口接原回廊屋面，六段盒形碰撞与运行时导航切割贴合弧线。原烘焙数据保留，macOS 构建、墙体碰撞、屋前横贯、七站往返及 64 项 Room 01 程序回归通过。截图和快照在 ECE3200 期末项目工作区 01_项目资料/Courtyard_V3_实机验证/后排房屋。人工键鼠、Windows 待验，正式审批与测试索引沿用。

2026-11-25 · COURTYARD-V3-CONTINUOUS-ROOF：依据用户效果图与重做要求，将分开的后排坡顶与前廊局部屋盖改为同一片沿围栏曲线起弧的低坡石板屋面，串联冠线、拱券和后墙。补做四面红色剑纹旗并提高后墙暖灯亮度。遮挡切分为 24 个屋面区段，拱券检测使用实际网格。macOS 构建、七站往返、局部遮挡和 64 项 Room 01 自动回归通过。原工程 NavMesh 数据、房屋边界、走道与剧情资产保留。截图、日志和重做前快照在 ECE3200 期末项目工作区 01_项目资料/Courtyard_V3_实机验证/一体式回廊。人工键鼠、Windows、正式试玩包更新未执行。

2026-11-25 · COURTYARD-V3-CONCENTRIC：按用户指出的圆心偏差，回廊柱列与房屋内外墙、屋盖改用同一围栏拟合圆心。立面半径 56.50 m，后墙 59.15 m，十二段撞体沿圆弧更新。移开无碰撞的背景断拱以露出屋檐。最终 macOS 构建、三个实测撞体半径、屋前通行及回廊往返七站通过；64 项 Room 01 自动回归在仅移动背景模型前通过。报告、实机截图和前版归档见工作区 01_项目资料/Courtyard_V3_实机验证/同心圆修正。

2026-11-25 · COURTYARD-V3-SMOOTH-OCCLUSION：参考序章分组透明混合，弧形屋盖、檐口、拱券及旗帜改为连续渐隐与恢复。用六跨沿拱形收边的石面替换 18 个盒形填块与雕花背衬。回读确认碰撞、导航和双倍移速配置保留。独立 macOS 测试包及记录见工作区 01_项目资料/Courtyard_V3_实机验证/遮挡渐隐。正式审批及测试索引沿用。

2026-11-25 · COURTYARD-MEMORIAL-SIDE-GARDEN：按效果图在原庭院空地自行建模连续石墙、封砌拱门、墓植带、墓碑、石棺及烛龛。新增匹配碰撞及运行时导航切割，沿用原烘焙数据与陵墓路线。macOS 测试包通过 63 条墙体射线、7/7 墓植带禁行、4/4 侧院站位、11/11 原陵墓横向通路，墙后 28 个采样点无可达路径。验证记录、截图及施工前场景见工作区 01_项目资料/陵墓侧院_实施。

2026-11-25 · COURTYARD-MEMORIAL-DRESSING：强化弧形墓植带透空石栏，使用已有草、蕨、藤蔓及不同石材贴图区分墙、扶壁、压顶、封拱与石棺。macOS 测试包通过侧院 4/4、陵墓 11/11、墙后 28 个取样点不可达。截图和核验记录在工作区 01_项目资料/陵墓侧院_实施/栏杆与材质。

2026-11-25 · COURTYARD-MEMORIAL-PASSAGE：停用伸进左侧可见走道的旧拱廊碰撞并重烘陵墓导航，原卡点三条路线双向 6/6，陵墓原 11/11 横向与侧院 4/4 站点通过，墙后探针无可达路径。墙后新增覆盖原铺地的苔土、巨石与杉松。更新场景、新导航与后景资产；截图和测试记录在工作区 01_项目资料/陵墓侧院_实施/左侧通道与后景。

2026-11-25 · COURTYARD-MEMORIAL-BOULDERS-MIST：以七类现有立体青苔岩替换侧院后方 32 处薄岩壁片，追加 20 组低雾及缓动。碰撞、导航障碍及已烘焙导航沿用。macOS 测试包与同机位有雾／无雾截图见工作区 01_项目资料/陵墓侧院_实施/立体岩石与低雾。

2026-11-25 · COURTYARD-LOWER-FOREST-FLOOR：一层小道以外改为森林泥土与草蕨，缩窄喷泉环道并保留原石板路连接，低植被避开主要战斗面。原碰撞及导航保留，macOS 测试版、备份和截图见工作区 01_项目资料/庭院一层_森林地表。

2026-11-25 · COURTYARD-REFERENCE-MATCH：按用户效果图在**新场景** `Assets/Chapters/Courtyard/Scenes/Courtyard_Presentation_ReferenceMatch.unity` 做参考图还原实验（正式场景 `Courtyard_Presentation_PrologueLighting.unity` 未改动）：新增仅本场景的后期 Volume（ACES、曝光 +1.3、泛光、暗角）、28 盏路灯暖光带、约 12000 株五色花丛（避开石板路与喷泉）、回廊屋顶红藤、礼拜堂发光尖拱窗、喷泉天使雕像、桥下瀑布面、营地/陵墓/桥面补光。编辑器相机渲染对比见 `Evidence/courtyard-reference-match-20261125/`。结构要素已对应，但材质细节与原画级效果仍有明显差距；未构建、未实测键鼠与性能，正式审批与测试索引不变。

2026-11-25 · COURTYARD-FLOWERS-UPRIGHT：独立制作并验证七种贴地、+Y 朝上的庭院花预制体。原 A/B 花头翻正接茎，散件型花簇及三种湖草重组成株，完整 Geranium 统一底部原点。新版在 Flowers20261125/prefabs/Upright，参考图生成器优先使用；正式场景和 ReferenceMatch 未改。单株和成簇预览在 Evidence/flower-upright-20261125，旧资产及脚本备份于 Backups/Room01_UprightFlowerWorkshop_20261125。

2026-11-25 · COURTYARD-FLOWER-CROWN-POSES：校正前六种花冠主轴，以花冠与茎的连接点为轴派生左／右各 12°，共 18 个姿态。根和茎沿用，Geranium 沿用。铺花生成器同一品种按正／左／右 50/25/25 抽样，两份关卡场景未重存。预览 Evidence/flower-crown-poses-20261125，文件级备份 Backups/Room01_FlowerCrownPoses_20261125。Unity 编译与渲染通过。

2026-11-25 · COURTYARD-FLOWER-PLUMB：前六种以对称花瓣网格重新建立真正竖直的花冠，保留原色、茎叶和花头数量。正立的花冠轴与 +Y 重合，派生左／右各 12°。同一位置正交正面和侧面渲染见 Evidence/flower-crown-plumb-20261125。Geranium 及两份庭院场景沿用。预制体原版在 Backups/Room01_FlowerCrownPlumb_20261125。

2026-11-25 · COURTYARD-REFERENCE-FLOWER-REPLANT：只在 ReferenceMatch 逐株替换 990 株花坛花、72 株散花和 3 朵水面花，19 种批准姿态均有实例，旧 377 个独立茎移除。正式场景 SHA-256 一致。备份 Backups/Room01_ReferenceFlowerReplant_20261125；截图和数量见工作区 01_项目资料/七种花朝向核验/ReferenceMatch重铺。无新构建。

2026-11-25 · COURTYARD-REFERENCE-FLOWER-GLOW：只在 ReferenceMatch 副本将雾密度从 0.0045 调至 0.0060，分配蓝紫花瓣发光材质，并放置各八盏短程点光。Unity 重开场景确认雾、灯及两种发光材质持久化，正式场景哈希一致。备份 Backups/Room01_ReferenceFlowerGlow_20261125。

2026-11-25 · COURTYARD-REFERENCE-STRONG-PETAL-GLOW：ReferenceMatch 雾密度翻倍至 0.0120。蓝紫花瓣发光提高至 3.2、4.8 并提高饱和度。原有局部点灯及紫花遮罩保留，Unity 重开场景验证通过，正式场景哈希一致。

2026-11-26 · COURTYARD-REFERENCE-PROMOTED：按用户审定，将 ReferenceMatch 内容提升为唯一正式庭院，沿用正式场景路径、场景 GUID 和序章／图书馆链接。正式 Play 与 Build Settings 走三个发布场景。旧正式版、重复副本、旧 Presentation 和旧正式／测试包移出活动目录，文件级恢复在 Backups/Room01_CourtyardPromotion_20261126。macOS 正式包 64 项自动回归通过，工作区 01_项目资料/庭院正式版_20261126 保存验证日志。

2026-11-26 · DEMO-CASTLE-VISTA：按用户要求从正式场景复制 Prologue_CastleVista 与 Courtyard_Orbit。副本采用鼠标环绕与直接挥击，序章增加夜间城堡、全向山林和通往庭院副本的山脊出口。Unity 2022.3.62f3 macOS Metal 实播检查及截图见 [验证记录](../../VampireHunter_Demo_Independent/Evidence/orbit-vista-20261126/REPORT.md)。正式设计、原场景及现有 macOS 包沿用。未运行实体键鼠和 Windows 回归。

2026-11-26 · DEMO-CASTLE-SCALE：按用户追加要求放大序章城堡并将上坡路接入密林。Unity 实播测得城堡 76.4 米、主门 2.20 米、猎人碰撞体 1.80 米；19 项回归通过。[验证记录](../../VampireHunter_Demo_Independent/Evidence/orbit-vista-scale-20261126/REPORT.md)。

2026-11-26 · DEMO-FOREST-DENSITY：按用户要求实测村庄和上坡森林。采用村庄西段 544 平方米样本，在同面积上坡实植 301 个地表对象，逐种复测与参考一致。完整山脊通行、城堡视野和庭院往返通过。[实测记录](../../VampireHunter_Demo_Independent/Evidence/orbit-vista-density-20261126/REPORT.md)。

2026-11-26 · DEMO-CASTLE-ROAD：按用户要求将密林从山脊延伸到城堡主门，在同一口径下沿线从每百平方米 55.3 个对象降至 8.2 个。由实体主门进入和返回庭院。[验证记录](../../VampireHunter_Demo_Independent/Evidence/orbit-castle-road-20261126/REPORT.md)。

2026-11-26 · DEMO-MOUSE-LOOK：修复新版试玩场景在 Unity Game 画面的鼠标操作，支持点击或 Tab 激活、直接移动转向以及 Esc 或日志释放。试玩菜单指向城堡序章副本。[编辑器实测](../../VampireHunter_Demo_Independent/Evidence/orbit-mouse-input-20261126/REPORT.md)。

2026-11-26 · DEMO-PAUSE：新版序章与庭院接入 Esc 暂停菜单，支持继续与声音切换；macOS Unity Game 画面实测 Esc 打开，自动实播验证菜单暂停、恢复及两副本联动。[实播记录](../../VampireHunter_Demo_Independent/Evidence/orbit-pause-20261126/REPORT.md)。

2026-11-27 · DEMO-CASTLE-PROMOTED：将城堡序章与环绕视角庭院设为正式入口，与 Library Hall 组成三个发布场景。切换前 Git 备份为 8e7410d（backup/room01-before-castle-20261127），旧 macOS 包归档在 Backups/Room01_BeforeCastleVista_20261127/Room01。Unity 2022.3.62f3 macOS 构建成功（1,838,497,146 字节），核对包内场景顺序及 Metal 短时启动。Metal 日志录得两条 NavMesh 代理警告，无图形设备模式出现 URP 抗锯齿异常。完整启动与构建日志同在归档目录。


2026-11-29 · DEMO/COMBAT-TEST-P2：按用户授权，在唯一独立工程接入战斗源码并生成 CombatTest_20261129 场景，保留体能与已有动画库。真实 Unity 2022.3.62f3 macOS Metal 编辑器扩展回归 54/54；修正求值、普攻切片和接触窗、强力连招取消缝、短格挡裁切、死亡落地与敌人起手距离。正式发布列表、预览场景及庭院内容哈希沿用。证据与恢复位置见 [报告](../../VampireHunter_Demo_Independent/Evidence/combat-test-20261129/REPORT.md)。用户动画与手感审阅、Windows、独立构建及长时性能待验；正式批准 0/13 和 T01–T16 沿用。

2026-11-29 · DEMO/COMBAT-TEST-P3：按用户明确变更，左键普攻替换为原 Q 单次攻击，移除旧普攻连段与独立 Q 重攻击；保留原 Q 伤害 32／体能 22、R 强力连招和体能条。原地迁移场景并同步生成器、输入提示、命令与验证。Unity 编辑器 Play Mode 56/56 通过，[P3 证据与恢复](../../VampireHunter_Demo_Independent/Evidence/combat-test-20261129/normal-attack-p3/REPORT.md)。正式批准与测试索引不变。

2026-11-29 · DEMO/COMBAT-TEST-P4：按用户要求移除格挡片段裁切，完整 Sword Block 按源长度／0.60s 提速；保留动作 .60s、防御 .10–.40s、冷却 .78s 与体能 8。以动画完成约束正常退出，P3 普攻沿用。Unity 编辑器回归 61/61，[P4 证据与恢复](../../VampireHunter_Demo_Independent/Evidence/combat-test-20261129/full-guard-p4/REPORT.md)。正式批准与 T01–T16 不变。

2026-11-30 · DEMO/COMBAT-TEST-P5：完成用户指定的左下至右上反手普攻，复用 Sword Attack 完整反向播放，统一支持降序源时间并重映射命中窗口。保持 32 伤害／22 体能、完整格挡与 R 连招。今日真实 Unity 编辑器回归 67/67，核对模型方向与收招。[P5 证据与恢复](../../VampireHunter_Demo_Independent/Evidence/combat-test-20261129/backhand-p5/REPORT.md)。正式批准、T01–T16 与发布入口沿用。

2026-11-30 · DEMO/COMBAT-TEST-P6：按用户要求保留两个方向，左键交替下劈与反手上挑，以实际源姿势直接续接，最多缓存一刀，每刀分别扣体能／计伤，停顿或中断后重置。修正即时接受新命令时清除旧缓存，防止重复执行；单击下劈仍完整收招。真实 Unity 编辑器回归 84/84，核对模型方向与左下换向过渡。[P6 证据与恢复](../../VampireHunter_Demo_Independent/Evidence/combat-test-20261129/alternating-p6/REPORT.md)。正式批准与 T01–T16 沿用。

2026-11-30 · DEMO/COMBAT-PAIR-PREVIEW：按用户要求导出双向左键普攻的真实 Play Mode 动图，79 帧／2.63 秒，保留逐帧动作和体能数据；新增编辑器录制工具，玩法源码与场景保持 P6 回归版本。[GIF](../../VampireHunter_Demo_Independent/Evidence/combat-test-20261129/alternating-p6/preview/left-click-pair.gif)。

2026-11-30 · DEMO/COMBAT-TEST-P7：用户否定 P6 的反手视觉。第二刀改用已有 Light Slash A 反向区间 1→.58、速度 .28，核对刀刃在身前向人物右上挥出，混合 .10s；续刀记忆延至完整下劈收招后 .65s，增加一秒及收招后点击回归。修正旧轻斩额外收招分支，真实 Unity Play Mode 88/88，补录双视角动图。视觉待用户审阅。[P7 证据与恢复](../../VampireHunter_Demo_Independent/Evidence/combat-test-20261129/rising-cut-p7/REPORT.md)。

2026-11-30 · DEMO/P5-ISOLATED-PREVIEW：按用户截图指示单独复现历史 P5 完整 Sword Attack 1→0，原速约 1.53s，真实 Unity 录制一次，正反视角各79帧。此次仅导出预览，当前 P7 玩法源码与保存场景哈希沿用。[单动作资料与 GIF](../../VampireHunter_Demo_Independent/Evidence/combat-test-20261129/backhand-p5/isolated-preview/README.md)。

2026-11-30 · DEMO/COMBAT-TEST-P8：按用户明确选择，左键配对原完整Sword Attack 0→1与截图对应完整P5 1→0，均原速约1.53s；取消短区间与动态重映射，提前点击缓存至普通攻击完整结束，以相同源姿势衔接。Unity真实回归87/87，补录124帧双视角动图。[P8证据与恢复](../../VampireHunter_Demo_Independent/Evidence/combat-test-20261129/full-pair-p8/REPORT.md)。完整组合视觉待审，正式批准与T01–T16沿用。

2026-11-30 · DEMO/COMBAT-FACING-P9：按用户要求设置R角度探针，复现附近未锁定／锁定目标造成根朝向+34.5085°，无目标0°。R改为保持起手根方向，保留原自然扭身和收招，无结尾强制回正；验证不同起始角度与翻滚取消。真实Unity角度32/32、战斗87/87。[P9证据与恢复](../../VampireHunter_Demo_Independent/Evidence/combat-test-20261129/combo-facing-p9/REPORT.md)。正式设计批准与T01–T16沿用。

2026-11-30 · DEMO/COMBAT-CAMERA-P10：按用户要求改为中键最近可见敌人锁定／解锁、滚轮上下切换，追加锁定目标白点；统一阻尼轨道和视线，调整灵敏度、切换限速、微动缓冲、解锁角度保留、墙边恢复、暂停与捕获跳变。真实Unity镜头／标记43/43、战斗87/87、R朝向32/32，白点截图已核对。原生坐标输入尝试未确认，不记作通过；舒适度待试玩。[P10证据与恢复](../../VampireHunter_Demo_Independent/Evidence/combat-test-20261129/camera-lock-p10/REPORT.md)。

2026-11-30 · DEMO/COMBAT-SHEATH-P11：按用户要求在完整收刀结束后隐藏剑身，未装备待机保持隐藏，再拔刀至源进度.35恢复；收刀过程保留可见。真实Unity战斗97/97，含新增10项装备显示／状态检查，截图已核对。既有动画、体能、P8普攻、P9朝向与P10锁定／镜头沿用。[P11证据与恢复](../../VampireHunter_Demo_Independent/Evidence/combat-test-20261129/sheathed-sword-p11/REPORT.md)。正式批准与T01–T16沿用。

2026-11-30 · DOCS/CHARACTER-COMBAT-HANDOFF：按用户要求汇总新人物、剑／握剑网格与动作库、独立战斗场景及P2–P11最终行为，记录97项战斗与既有43项镜头／32项朝向证据、未测边界、资源依赖和Git LFS核对。新增[改动总表](../../开发记录/2026-11-30_新人物与战斗系统改动.md)、[本地提交提示词](../../开发记录/2026-11-30_AI_Git提交提示词.md)与[单独推送提示词](../../开发记录/2026-11-30_AI_GitHub推送提示词.md)，更新开发记录当前入口。本轮只整理文档，未执行commit／push或新Unity验证。正式状态沿用。

2026-11-30 · DOCS/README-P11：按用户要求将GitHub主页“跨章节共享人物运动”替换为新人物与战斗动作模组P11，链接操作、改动总表与验证报告，说明独立战斗接入和跨章节尚未替换。保留原Player Motion入口。仅文档更新，无新增Unity验证。

2026-11-30 · DEMO/BLOOD-BEAST-P12：按用户授权独立完成Creep资源识别、55骨骼Generic接入、13动态片段／5姿势／2派生动作检查库、有限扑击与原创受击；同一CombatTest保留四只Zombie并新增血兽。真实Unity Play Mode专项56项、既有战斗回归99项通过，导出完整动作与双向接触交互GIF；独立AI与共享伤害事务支持打断、格挡、闪避、遮挡、死亡。原始资源及正式庭院沿用；Windows／独立包／长时性能未验。详见[报告](../../VampireHunter_Demo_Independent/Evidence/blood-beast-20261130/REPORT.md)，恢复于Backups/BloodBeast_P12_20261130；正式批准与T01–T16沿用。

2026-11-30 · DEMO/COMBO-AIM-P13：按用户“combo的都挥砍方向对着鼠标移动方向”要求，R起手以当前镜头水平角为目标，三刀全程接受鼠标水平转向，最大480°/s；保留动画扭身与最终朝向。锁定时保留目标／白点，R期间允许手动水平镜头。Unity实播13项专项通过，逐帧角度、命中与暂停证据见[报告](../../VampireHunter_Demo_Independent/Evidence/combo-aim-p13-20261130/REPORT.md)。本指令替代Demo P9固定方向；正式批准与T01–T16不变。

2026-11-30 · DEMO/NORMAL-SPEED-P14：按用户“然后加速单挥砍的两段”要求，现有CombatTest两段完整Sword Attack统一1.35倍，每刀约1.136秒；更新生成器与已保存场景，不裁片、不改32伤害／22体能／独立命中窗口。与P13共享[本轮报告](../../VampireHunter_Demo_Independent/Evidence/combo-aim-p13-20261130/REPORT.md)。

2026-11-30 · DEMO/P13-P14-REGRESSION：最终Unity Play Mode转向13/13、加速后通用战斗100/100通过；保留首次97/2的编辑器墙钟等待失败记录，改用游戏unscaledTime后验证连点状态与实际逐刀接触。未修改正式系统批准。

2026-11-30 · DEMO/ATTACK-MOVE-P15：按用户要求在走／跑出招时加入减速移动，普攻两段及R共用.92m/s目标上限；从实际速度平滑制动，松键停下，结束平滑恢复走跑。沿用P13转向与P14攻速，受击／防御／翻滚／死亡清理速度，CharacterController处理实体阻挡。Unity专项18/18，见[报告](../../VampireHunter_Demo_Independent/Evidence/attack-move-p15-20261130/REPORT.md)。正式GDD/F07沿用，不自动批准正式S01。

2026-11-30 · DEMO/P15-REGRESSION：移动攻击专项18/18与原战斗回归100/100均通过，记录位移、速度、体能与刀刃轨迹，代码／场景摘要revision.json。实体键鼠手感、Windows、独立构建未测。

2026-11-30 · DEMO/HELD-GUARD-P16：按用户本轮指令先保留原短格挡（LegacyTimed模式及文件快照），默认改为右键按住举剑、WASD减速移动、持续5体能/s；正面可格挡接触支付额外18，推剑后回举剑准备，松开／耗尽收招。复用原源动作.36准备／.62推剑，腿部单独行走；保留旧动作取消与共享伤害事务。真实Unity新版54/54、旧模式通用100/100，含Zombie／血兽真实接触，手机H.264视频与原始失败／最终结果见[报告](../../VampireHunter_Demo_Independent/Evidence/held-guard-p16-20261130/REPORT.md)。正式系统仍0/13，T01–T16与正式庭院沿用；无提交或推送。

2026-11-30 · DEMO/ROLL-SPEED-P17：按用户要求将完整翻滚提至1.25倍，时长由约1.467s缩至1.173s；原位移／无敌进度同步加快，20体能与.85s冷却沿用。真实Unity通用回归100/100通过，[证据与恢复](../../VampireHunter_Demo_Independent/Evidence/roll-speed-p17-20261130/REPORT.md)。正式批准、T01–T16与庭院沿用；未提交推送。

2026-11-30 · DEMO/NORMAL-AIM-P18：按用户要求把R的鼠标方向适配两段完整普攻，起手朝可见水平镜头、全程480°/s平滑转向，连续两刀沿用瞄准；锁定时保留目标白点，普通挥砍期间也允许手动水平镜头。攻速／费用／伤害／减速移动沿用，真实Unity转向专项33/33（含原R回归）、通用战斗100/100，[原始结果及恢复](../../VampireHunter_Demo_Independent/Evidence/normal-aim-p18-20261130/REPORT.md)。正式批准与T01–T16沿用，未提交或推送。

2026-12-01 · DOCS/BLOOD-BEAST-GIT-HANDOFF：按用户最终指令仅准备交给另一个AI的本地commit/单独正常push操作提示词、P12–P18更新总表和README战斗模块候选；核对本地/GitHub main同为947d488。当前会话.git只读且CLI DNS失败，未commit、push或上传LFS。用户明确接受提示词交接，见[授权记录](Review_Evidence/DEMO_BLOOD_BEAST_GIT_HANDOFF_20261201.md)、[操作提示词](../../开发记录/2026-12-01_AI_血兽更新Git与GitHub操作提示词.md)。未重跑Unity，既有实测按历史引用；正式批准/T01–T16沿用。
