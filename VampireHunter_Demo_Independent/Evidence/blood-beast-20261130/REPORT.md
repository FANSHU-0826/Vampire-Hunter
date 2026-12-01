# Blood Beast P12 · Creep 动画与双向战斗

日期：2026-11-30（Asia/Shanghai）。范围：用户授权独立完成的新猎人／Zombie动作测试场景，新增Creep血兽。正式Courtyard与Build Settings沿用；不等于正式S05获批。

## 交付与启动

Unity菜单 **Vampire Demo → Combat Test → Open Combat Scene**，Play。场景：`Assets/Demo/CombatTest_20261129/CombatTest_20261129.unity`。四只Zombie保留，新增Blood Beast；F8可选血兽逐条检查20条库项。现有中键锁定、滚轮切换、左键双向普攻、R连招、右键格挡、Space翻滚、F拔收刀保留。

- [完整血兽动作GIF](blood-beast-motions.gif)：原13动态片段通过有效周期与起跳／落地编排进入展示，另展示派生受击；不把静态姿势算成动态动画。
- [双向攻击交互GIF](blood-beast-interactions.gif)：真实Unity Play Mode刀刃／爪牙接触；双爪中断猎人起手、剑击触发血兽受击、咬击、格挡反制、扑击闪避、R三刀与最终击杀。镜头固定展示角度，顶部/底部英文字幕与HP是后处理的真实逐帧记录，不添加虚构命中。为了在一段短录像内展示全流程，录制夹具初始Hunter HP100／Beast HP136，敌人决策由测试脚本安排，全部伤害经正式接触查询发生，录制中不直接扣血或降低血量。
- [资源识别](ASSET_IDENTIFICATION.md)、[授权与方案](PLAN.md)。

## 技术与参数

原模型55骨骼Generic，主模型15852三角面、9142导入顶点。保留原FBX／材质／3套4K贴图，派生URP Lit材质与0.4缩放视觉节点。CombatMotion按原骨架播放与混合，Humanoid原验证仍保留；血兽接触点明确引用Hand.R、Hand.L和Head，不调用GetBoneTransform(HumanBodyBones)。原骨架死亡已带落地，不套用Humanoid尸体高度修正。

双爪取Punch_Action首个0–.25的完整1.20s周期，左右爪分窗口，每爪14伤害；咬取Bite_Action首个0–1/3的完整1.60s周期，20伤害。Pounce约1.3824s，由JumpOut前54%与JumpIn后54%组成，在顶点使用时间缓动减小速度反转；预警约.68s、26伤害、5.5s冷却、最多4.4m，起手锁定方向且CharacterController阻挡实体墙。每招完成后.7–1.25s喘息。

Beast_Recoil.anim是从原骨架待机姿势补做的.62s胸／头／躯干受击曲线。原包没有原生受击和奔跑，追击使用快走。未接敌嗅探、低伏、进食，首次发现目标咆哮，近距交替双爪与撕咬，中距独立决策扑击。共享事务负责HP、打断、格挡、翻滚无敌、遮挡和每窗口去重；独立BloodBeastBrain负责敌人距离决策。

## 实测证据

专项56/56、原战斗回归99/99、动作录制1/1与交互录制3/3通过。

测试模式：Unity 2022.3.62f3，macOS Metal Editor Play Mode API驱动。运行时间见各result原始记录；退出路径为正常ExitPlaymode（编辑器持续运行，未产生单独Unity进程退出码）。测试自动脚本正常完成，无未捕获异常。

| 证据 | 内容 |
|---|---|
| [verify/result.txt](verify/result.txt) | 专项骨架、20库项、接触伤害、去重、打断、格挡、扑击、闪避、打空、隔墙、暂停、独立AI与死亡 |
| [verify/trace.csv](verify/trace.csv) | 每游戏帧状态、片段进度、双方HP与命中计数 |
| [regression/play-verification.txt](regression/play-verification.txt) | 原猎人／Zombie普攻、连招、体能、拔收刀、防御、死亡、重开与实战回归 |
| [regression/blade-trace.csv](regression/blade-trace.csv) | 原攻击逐帧刀刃位置 |
| [motions/result.txt](motions/result.txt) | 完整动作录像完成检查 |
| [interactions/result.txt](interactions/result.txt) | 交互录像双向命中、格挡、接触击杀检查 |
| [asset-audit.txt](asset-audit.txt) | 导入片段、骨骼路径、蒙皮／网格实读 |
| [pose-samples.csv](pose-samples.csv) | 编排前头、爪、躯干逐相位样本 |

受击位移曾因FBX的100倍单位变换出现蒙皮形变，已改为按父骨骼换算世界位移，补充骨骼／蒙皮范围验证并重录。失败画面和断言单位修正过程保留在[排错记录](failures/README.md)。法线使用派生副本按Normal Map类型重新导入，原包贴图保留。

视觉核对：查看源片段姿势表及最终实际渲染帧，确认材质可见、扑击保留在画面、受击和死亡可读。GIF为15fps，原录制模拟30fps，每两帧取一张；手工物理键鼠完整试玩、Windows、独立构建和长时性能未执行。正式S01–S13批准仍0/13，T01–T16未变。

## 文件与恢复

运行代码：`CombatMotion.cs`、`CombatFighter.cs`、新增`BloodBeastBrain.cs`。编辑器接入／审计／测试／录制在`Editor/BloodBeast*.cs`。派生材质、2动画与可复用预制体在`Assets/Demo/CombatTest_20261129/BloodBeast/`。GIF编码脚本在仓库`Tools/Combat/encode_beast_gif.swift`。

原战斗目录文件级快照：`Backups/BloodBeast_P12_20261130/CombatTest_20261129`；本轮前管理文档快照：`Backups/DocsSync/20261130T184149285125`。旧P11证据保留，新回归写入本目录。工作树存在用户预先导入／修改资源，本轮未提交、推送或清理它们。revision-manifest.json记录本轮关键代码、场景、派生资源及GIF摘要。

下一审阅：本次两段GIF与CombatTest实际手感；正式S01 §9仍待审。不将此Demo证据自动提升为正式设计批准或整章验收。


发布范围说明（2026-12-01）：本次清单收录报告、原始结果/CSV、必要姿势/排错图与成品GIF/MP4；`.log`、重复逐帧图及Backups仅本机保留，不是GitHub检出依赖。上文“未提交/推送”描述各次制作当时；本次实际发布状态以发布记录为准。
