# P11：收刀后隐藏剑身

2026-11-30，Asia/Shanghai。独立 Demo / Testing。按用户要求，完整收刀动作结束后隐藏剑模型；未装备待机保持隐藏。收刀过程仍显示，重新拔刀到源进度 .35 的抽出阶段恢复显示。沿用已有动画与原有动作时间、攻击、格挡、体能、锁定白点和镜头。

## 实际验证

真实 Unity 2022.3.62f3 / URP / macOS arm64 / Metal 编辑器 Play Mode，完成时间 2026-11-30T14:13:11.5507600+08:00：[97 PASS / 0 FAIL](play-verification.txt)。其中新增10项覆盖初始未装备隐藏、拔刀抽出时显示、装备显示、收刀全程显示、收刀结束隐藏、未装备待机保持隐藏及再次拔刀恢复；其余87项战斗回归通过。

已核对[收刀后截图](sheathed-hidden.png)，剑身隐藏、体能条保留；[再次拔刀后截图](redrawn-visible.png)中剑身已恢复。后者截图异步写入时已进入后续攻击，不能用来判断拔刀结束的精确帧；显示时点由运行检查验证。验证直接调用F键使用的装备命令入口，未另记物理键盘测试通过。

复现：打开 `Assets/Demo/CombatTest_20261129/CombatTest_20261129.unity`，Play 后按F拔刀，再按F收刀，等待动作结束，再按F拔刀。菜单 **Vampire Demo → Combat Test → Run Play Mode Verification** 执行完整回归。

## 证据与恢复

[完整编辑器日志](unity-editor-session.log)记录编译与此次运行，凭据值已脱敏；GUI进程退出码未采集，测试报告failed=0。工作区HEAD4226d12，修改未提交／推送。[源码清单](source-manifest.json)记录当前文件摘要；[保护核对](protected-files.json)确认发布列表、原预览场景／Controller及正式庭院未改。与P10相比，CombatArena、CombatCameraRig、CombatFighter、CombatMotion和保存场景摘要相同，镜头43项及R朝向32项引用[P10既有结果](../camera-lock-p10/REPORT.md)，此次未重复运行这两组专项。

修改前文件级快照：`Backups/DocsSync/20261130T141032257783`。先导出比对再恢复。用户视觉／按键试玩仍待反馈；Windows、独立构建和长时性能未执行。正式设计批准0/13与T01–T16状态沿用。
