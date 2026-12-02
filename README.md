# Vampire Hunter — 工程与开发记录

仓库当前为 **Public**，可直接浏览和克隆。向主仓库提交修改仍需 Collaborator 权限；[访问说明与用户确认记录](Docs/03_Management/Evidence/GITHUB_VISIBILITY_20261108.md)。

[按用途浏览项目目录](目录导航.md) · [人物、地图和光雾说明](Docs/06_Demo_Integration/README.md)

Unity 2022.3.62f3 / URP / macOS 开发，迁移至 Windows 时保持同版本。

## 血兽与人物战斗动作模组（P12–P18）

**[动作模组与操作说明](VampireHunter_Demo_Independent/Assets/Demo/CombatTest_20261129/README.md)** · **[血兽与战斗更新总表](开发记录/2026-12-01_血兽与战斗系统更新.md)**

同一战斗测试场景保留四只差异化 Zombie，新增 Creep 血兽。血兽沿用55骨骼Generic模型，提供20条动作/姿势检查库，包含近距离双爪、撕咬、中距离蓄力扑击、喘息、嗅探、咆哮、受击与死亡。玩家刀刃与血兽爪牙通过真实接触产生伤害、打断、格挡、闪避与击杀。

Hooded Rogue 左键交替下劈与反手上挑，两段完整动画均1.35倍速；普攻与R三段连招全程跟随鼠标水平镜头方向平滑转向，并可按WASD减速移动。右键按住举剑防守，可移动且持续耗体力；挡住攻击时推剑、额外扣体力，再回到举剑准备；松开或体力耗尽收剑。原短格挡可切回。翻滚已提高至1.25倍速。

中键锁定最近敌人、滚轮切换、白点提示及阻尼镜头保留，挥砍时可手动调整方向。拔收剑完整播放，收刀后隐藏剑身。唯一工程为 `VampireHunter_Demo_Independent`，菜单 **Vampire Demo → Combat Test → Open Combat Scene** 打开并Play；F8可检查猎人、Zombie和血兽动作库。此处为独立测试模组，正式庭院/跨章节人物替换仍待接入；既有[Player Motion模块](Modules/PlayerMotion/README.md)保留。

既有真实Unity证据：血兽专项 **56/56**、持续格挡 **54/54**、普攻/R转向 **33/33**、最新通用战斗回归 **100/100**。分别见[血兽报告](VampireHunter_Demo_Independent/Evidence/blood-beast-20261130/REPORT.md)、[防守报告](VampireHunter_Demo_Independent/Evidence/held-guard-p16-20261130/REPORT.md)、[转向报告](VampireHunter_Demo_Independent/Evidence/normal-aim-p18-20261130/REPORT.md)。这些检查不是本次上传重新运行的测试；Windows、独立构建及完整实体键鼠试玩待验。

[血兽完整动作MP4](VampireHunter_Demo_Independent/Evidence/blood-beast-20261130/blood-beast-motions.mp4) · [血兽攻击交互MP4](VampireHunter_Demo_Independent/Evidence/blood-beast-20261130/blood-beast-interactions.mp4) · [持续防守MP4](VampireHunter_Demo_Independent/Evidence/held-guard-p16-20261130/held-guard-demo.mp4)

## 打开正确的工程

在 Unity Hub 中添加 **VampireHunter_Demo_Independent** 子文件夹。
通过 Unity 的 **Vampire Demo → Open Prologue for Full Playthrough** 打开正式序章 `Assets/Demo/Scenes/Prologue_CastleVista.unity`。
完成村落调查后，沿山脊林路前往城堡主门，再进入 `Courtyard_LibraryHall.unity`。庭院与藏书大厅共用一个场景，调查后在东桥门口按 E 打开大厅双扇门。旧庭院与旧大厅仍保存在独立 Demo 的 Assets 中。
`VampireHunter` 是原始保留工程，不是最新 Demo 入口。

[Windows 下载与打开步骤](WINDOWS_SETUP.md) · [当前开发交接](开发记录/2026-10-30_独立Demo当前交接.md) · [集中开发记录](开发记录/开发记录.md)

## 仓库内容

保留工程源码、已导入素材、全部Unity `.meta`、Packages依赖配置、场景/Prefab、历史审阅场景、开发文档与有效测试标记。模型、纹理等二进制通过Git LFS保存；源文件禁用Git换行归一化，以保留跨平台字节一致性。

不上传可再生的Library/Temp/Logs/obj/UserSettings、个人编辑器配置、诊断`.log`、签名或环境凭据。Evidence的`.txt`完成标记及截图保留，避免初始化工具重新执行旧制作步骤。原始历史日志在Mac仍保留。

根目录`Assets/DungeonEnvironment_91Assets_202.unitypackage`（约3GB）不放入Git历史，原包以两个分卷保存于[私有Release附件](https://github.com/JeremiahTaorong/Vampire-Hunter/releases/tag/optional-source-packages-20261031)。使用`Tools/restore_optional_package.py`合并并验证SHA-256；当前Demo不依赖重新导入它。其他已导入素材与项目实际资源随工程上传。

## 验证与边界

克隆并拉取LFS后，在仓库根目录运行 `python Tools/verify_checkout.py` 可校验迁移清单的文件大小与SHA-256。具体上传核验见`Docs/03_Management/Evidence/GITHUB_TRANSFER_20261031.md`。

仓库还原不等于Windows实机验收；Windows的首次导入、渲染、键鼠和完整序章仍需验证。现有功能已测/未测范围以开发交接记录为准。GDD和正式系统审批不因上传改变。


## 完整源码与验证工程

当前可玩 Demo 位于 `VampireHunter_Demo_Independent`；独立僵尸验证位于 [Validation/Zombie](Validation/Zombie/README.md)，早期森林源工程与交接归入 [Archive](Archive/README.md)，设计参考与工作区资料位于 [Reference](Reference/README.md)。Unity 缓存和个人配置由本机恢复。完整同步记录见 [2026-11-08 GitHub 同步](Docs/03_Management/Evidence/GITHUB_SYNC_20261108.md)。
