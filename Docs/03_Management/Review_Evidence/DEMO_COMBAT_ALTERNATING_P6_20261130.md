# 左键双向挥砍授权 · P6

日期：2026-11-30，Asia/Shanghai。来源：本轮用户直接消息。

> 我想的是两个挥砍从右上到左下和从左下到右上都保留，然后都是左键攻击，融合起来

在唯一独立工程的 CombatTest_20261129 中，两刀均由左键输入，按下劈→反手上挑交替。复用现有 Sword Attack 正向／反向编排，在左下姿势直接衔接；每次点击只授权一刀，允许单项提前缓存，停顿或中断后重置。保留 R 连招、完整 0.60s 格挡、体能条与此前移除 Q 独立重攻击的状态。

这是独立 Demo 调整，不批准正式 GDD 或 S01–S13。修改前文件级快照：`Backups/DocsSync/20261130T083027242517`。运行结果与视觉资料见 `VampireHunter_Demo_Independent/Evidence/combat-test-20261129/alternating-p6/REPORT.md`。
