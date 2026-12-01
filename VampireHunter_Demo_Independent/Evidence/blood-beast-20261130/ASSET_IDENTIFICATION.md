# Creep Horror Creature 资源识别

来源：用户通过Unity Asset Store添加并导入的Creep Horror Creature（AC Game Assets），Unity Standard Asset Store EULA。保留原始导入目录和GUID；没有从第三方镜像取资源。

原始目录：Assets/Creep Horror Creature。FBX原比例的头部约5.02m，本轮视觉节点缩放0.4，使站立头部约2.01m。主网格9142导入顶点/15852三角面；低精度网格2107导入顶点。55蒙皮骨骼，非Humanoid。3套4096贴图；本轮tex2用于派生URP材质，OpenGL法线复制到派生目录并按Normal Map重新导入。原始高低网格与材质保留。

| 原始动态条目 | 源时长 | 本轮用途 |
|---|---:|---|
| Idle1_Action | 4.84s | 站立警戒／接敌 |
| Idle2_Action | 4.84s | 低伏呼吸／攻击后喘息 |
| Crouch_Action | 4.84s | 低姿爬行／扑击预警 |
| Walk1_Action | 4.84s | 慢速追踪 |
| Walk2_Action | 4.84s | 快速逼近，仍是快走非奔跑 |
| Punch_Action | 4.80s | 4个重复周期，取首个1.20s双爪周期 |
| Bite_Action | 4.80s | 3个重复周期，取首个1.60s撕咬周期 |
| Roar_Action | 4.84s | 发现目标威胁展示 |
| Sniff_Action | 4.84s | 未接敌时嗅探 |
| Eating_Action | 4.84s | 未接敌／目标死亡后进食 |
| JumpOut_Action | 1.28s | 派生扑击前半，原始完整动画仍可F8检视 |
| JumpIn_Action | 1.28s | 派生扑击后半，原始完整动画仍可F8检视 |
| Death_Action | 2.40s | 死亡并保留终末姿态 |

5个0.04s静态条目：A_Pose、Crouch_Pose、Idle_Pose、Roar_Pose、Slide。以静态姿势登记，不把它们计入动态动作数量。导入器生成的__preview__片段是编辑器预览，不重复计数。

派生资源：Beast_Pounce.anim约1.3824s，取JumpOut[0,.54]和JumpIn[.46,1]连续采样并保持Quaternion连续；Beast_Recoil.anim约.62s，从本骨架站立姿势生成胸、躯干、头的回退与恢复。并非素材原生受击。

F8的血兽库共20条＝13动态＋5姿势＋2派生。无原生奔跑或受击，不自动套用Zombie的人形动画。原始clip列表、骨骼路径、蒙皮与网格信息见asset-audit.txt；源片段头／手／躯干采样见pose-samples.csv。
