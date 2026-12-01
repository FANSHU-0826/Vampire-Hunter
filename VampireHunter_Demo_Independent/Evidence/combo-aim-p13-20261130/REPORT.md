# R鼠标转向连招 P13

2026-11-30（Asia/Shanghai），独立CombatTest_20261129。本轮用户明确要求R连招全部挥砍跟随鼠标移动方向，以解决身体未朝向镜头中的敌人而打空的问题。此指令替代Demo P9固定起手朝向；不改正式GDD/F或系统批准。

实现：R起手把瞄准角初始化为当前实际镜头水平角；三段攻击及收招过程持续跟踪鼠标改变的水平角，角色以最大480°/s转向。上下观察仅改变镜头俯仰。连招结束保留已转到的方向，无结尾回正。锁定时保留选中目标／白点，R期间允许鼠标水平手动转向，暂时暂停镜头自动追向目标，连招结束恢复原阻尼锁定镜头。原攻击动画、三次命中窗口、伤害、体能和取消规则沿用。

范围关联：SCM S01/S02的输入与攻击瞄准协作、F08输入分离；本Demo的R三刀不是正式Skill A/B设计变更。正式批准0/13与T01–T16沿用。

测试入口：Vampire Demo > Combat Test > Verify Mouse Steering Combo。日志result.txt及逐帧trace.csv在本目录。第一次直接启动Unity遇到授权IPC失败，随后通过Unity Hub打开唯一工程；新测试脚本的AppendLine类型错误在编译时发现并已修正。

恢复：Backups/ComboAim_P13_20261130，管理文件快照Backups/DocsSync/20261130T223542662121。未提交或推送。Windows、实体鼠标手感与独立构建未测。

专项：Unity 2022.3.62f3 macOS Metal真实Play Mode API驱动，13/13通过，覆盖背向镜头的起手校正、首／二／三刀中转向、三刀实际72伤害、结束不回弹、锁定中手动调整、暂停冻结与结束状态。trace.csv记录每帧角度，最大帧转角为8.001541度（60fps下上限8度）。静态文档检查不作为实播证据。

## P14追加：完整两段普攻1.35倍

本轮继续授权原话：“然后加速单挥砍的两段”。NormalPair生成器与现有场景一起更新为speed=1.35；源区间、伤害32、体能22与缓存沿用。原完整1.533秒变为1.136秒，同姿势交接依旧。

先前通用回归出现97通过／2失败（快双击／第三击瞬间状态），但最终3次输入3次动作等事务通过。原测试按编辑器墙钟等待，编辑器非焦点时早于实际游戏动画推进；现改为游戏的unscaledTime等待，暂停测试仍可继续。旧结果保留regression-before-normal-speed.txt。最终结果以regression/play-verification.txt为准。原P9固定朝向测试不再作为此版本验收。

最终回归：P13方向13/13通过；P14加速后的通用战斗100/100通过，见regression/play-verification.txt及regression/blade-trace.csv。实际环境Unity 2022.3.62f3 / macOS Metal / API驱动Play Mode；正常退出Play Mode，编辑器继续运行，非独立进程退出码。完整日志unity-editor-final.log；代码／场景工作树摘要revision.json。未做实体鼠标舒适度、Windows与独立构建测试。


发布范围说明（2026-12-01）：本次清单收录报告、原始结果/CSV、必要姿势/排错图与成品GIF/MP4；`.log`、重复逐帧图及Backups仅本机保留，不是GitHub检出依赖。上文“未提交/推送”描述各次制作当时；本次实际发布状态以发布记录为准。
