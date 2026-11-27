# Room 02 — Library Hall（藏书大厅）第一版场景

依据 `03藏书大厅设计资料/Room02_LibraryHall_Implementation_v2.md` 与三张概念图制作。当前是**第一版地图/美术实现**，尚未经过键鼠实机验收。

## 场景

`Assets/Chapters/LibraryHall/Scenes/LibraryHall_Presentation.unity`（已登记 EditorBuildSettings）

- 室内 **42 × 30 m**，地面 `Y=0`，北为 `+Z`；拱顶最高约 20.5 m。
- 中庭尖券拱廊位于 `X=10 / X=32`，两侧为侧廊；东侧上层设跑马廊（`Y=5.35`），西侧为小看台。
- 北端高台（`Y=0.9`）+ 四级踏步 + 尖券墓穴门 + 黄铜日晷锁盘 + 七尊承托像 + 两尊守门像 + 双火盆。

## 关卡锚点（与施工平面图一致）

| 锚点 | 名称 | 位置 (X, Y, Z) |
|---|---|---|
| A | `A_Entrance` | 21, 0, 1.9 |
| B | `B_LayoutMap` | 21, 0, 4.7 |
| C | `C_DiaryI` | 11, 0, 4.0 |
| R1 | `R1_ShelfPivot` / `Shelf_R1_Pivot` | 16.5, 0, 8.5 |
| J | `J_ResetLever` | 10.9, 0, 11.0 |
| R2 | `R2_ShelfPivot` / `Shelf_R2_Pivot` | 27, 0, 16.5 |
| G | `G_ArchiveDrive` | 35, 0, 20.8 |
| R3 | `R3_ShelfPivot` / `Shelf_R3_Pivot` | 22, 0, 24.5 |
| I | `I_CryptDoor` | 22, 0, 28.4 |

## 旋转书架与通行

三个书架都是 **6.2 × 0.95 m 碰撞体**，横跨 6 m 缺口：

- 关闭时（R1 0°、R2 90°、R3 0°）真实封死通道，NavMesh 验证为不可达。
- 旋转 ±90° 后每个缺口两侧各留约 2.5 m。
- 三个书架全部打开后，从出生点到墓穴门的路径在烘焙导航上完整可达（`LibraryHallVerify` 有对应回归）。

交互占位实现：`LibraryShelfClicker`（鼠标点击 5 m 内书架）+ `LibraryShelfPivot`（1.25 s 插值旋转）+ `LibraryHallPuzzle`（三柜全开时墓穴门开启、锁盘增亮）。完整的 B→R1→R2→G→R3→I 谜题、复位手柄 J、日记与门禁存档尚未实现。

## 相机

`LibraryHallCamera`：固定斜俯视跟随（默认偏移 `(0, 15.5, -14)`，约 48°），位置被限制在大厅内；镜头位于南墙外侧时隐藏 `Wall_South`（含南门石作），形成剖面视角。桌面原 `DemoCamera` 已禁用。

## 重新生成

编辑器菜单或批处理：

```
"/Applications/Unity/Unity.app/Contents/MacOS/Unity" -batchmode -quit \
  -projectPath "/Users/dorimiah/UnityProjects/Vampire-Hunter/VampireHunter_Demo_Independent" \
  -executeMethod LibraryHallBuilder.Build -logFile Logs/library_build.log
```

- 材质：`Materials/`（`Hall_*`，URP Lit）
- 程序生成的网格/贴图：`Generated/`（可整目录重建）
- 证据截图：`Evidence/library-hall-v1-20261117/`
- 校验：`-executeMethod LibraryHallVerify.Run`（写出 `verify.txt`）

## 素材复用

- 石材 PBR：`Chapters/Courtyard/ThirdParty/PolyHaven/{broken_wall,mossy_stone_wall,grassy_cobblestone}`
- 木材：`Demo/Environment/TerracedVillage/Texture_wood_tiled_02_*`
- 兜帽雕像：`Chapters/Courtyard/ThirdParty/NewAssets20261111/prefabs/hooded-figure-statue.prefab`
- 藤蔓：`Chapters/Courtyard/ThirdParty/Ivy20261111/low-poly-ivy.prefab`
- 玩家：`Shared/PlayerMotion/Prefabs/Hunter_SharedPlayer.prefab`

其余几何（拱券、柱础、书架、书脊贴图、彩窗、地毯、锁盘、烛台）均为脚本程序化生成。

## 未完成 / 待验收

- 键鼠实机走查、音量/性能与目标机型帧率。
- 谜题流程脚本、存档字段、Room 01/Room 04 双向转场。
- 相机遮挡淡出（高书架挡人）目前只做了南墙剖面，未做柜体淡出。

---

# 第二版（细节 / 光照 / 体积光）

场景：`Assets/Chapters/LibraryHall/Scenes/LibraryHall_Presentation_Detail.unity`（v1 场景保留不动，已一并登记 Build Settings）。
由 `LibraryHallBuilder.BuildDetailed()` 生成，与 v1 共用同一套空间与锚点，只替换建筑与气氛。

## 本轮接入的新资源（03藏书大厅设计资料/资源）

| 资源 | 处理 | 用途 |
|---|---|---|
| `gothic-architecture-columns-asset-pack` | Blender 5.2 拆分为 3 个 FBX（3.40×3.40×10.91m，各 6.7k 面） | 替换程序化拱廊柱，缩放 0.78（8.51m 高、2.65m 宽），三套混凝土贴图轮换 |
| `monastery_stone_floor_1k` | 直接用 PBR 贴图 | 大厅地面（tiling ≈6.5m），替代 v1 的鹅卵石 |
| `medieval_writing_desk.glb` | Blender → FBX | 东侧档案区写字台 |
| `medieval-open-book-2` | Assimp DAE → 自写 DAE→OBJ 转换（Blender 5.2 无 Collada 导入器） | 布局图桌上的摊开账本、写字台上的第二本 |
| `source/NOCTUA_Astrarium.glb` | Blender → FBX（408 节点合并为 1 个网格，330k 三角面） | 西前厅与东档案区的天象仪，各置于石质基座 |
| `medieval-gothic-style-door.zip` | **压缩包损坏**（首个条目 header offset 为负）；用 Python zipfile 逐条导出仍完好的 12 张纹理 | 墓穴门门扇的雕刻木纹贴图（DirectX 法线已翻转绿通道） |

## 光照与大气

- **真实窗洞**：西墙改为按窗洞分段砌筑（3 个尖券洞，窗台 4.4m、拱脚 10.6m、拱高 3.4m），月光与射灯可真正穿入。
- **体积雾**：`VolumetricFogVolumeComponent`（项目内 `Assets/Demo/ThirdParty/SkyshinVolumeFog`，渲染器已启用 `SettlementFogRendererFeature`）。参数：density 0.18、distance 90、height 0–19、scattering 0.6、additionalLights 贡献开启。
- **丁达尔光柱**：实测该体积雾只做高度/距离衰减，不产生带阴影的光柱；因此另用窗洞处的交叉面片 + 加性柔边材质绘制光柱（颜色 0.8×冷蓝、随距离展开），与真实窗洞和射灯位置对齐。
- **漂尘**：程序化粒子（900 粒、世界空间、噪声扰动），配程序生成软点纹理。
- 暖冷平衡：新增蜡烛反弹平行光（暖 0.40）、雾散射、以及 18 处书架/地面烛群与 6 座落地烛台，共 60 盏灯。

## 建筑细化

- 拱廊补上**真实拱肩填充**（沿券背逐条砌筑到拱顶高度），修复 v1 中拱券像"悬空丝带"的问题。
- 拱券砖材 tiling 与墙体统一（4.6m），避免出现两套砌块尺度。
- 墓穴门门扇改用雕刻木纹贴图；门楣、日晷盘、承托像、火盆保留。

## 已知差距

- 概念图是超广角全景，单机 66° 视野无法同时容纳西墙彩窗与北门；窗+光柱另出 `west-windows.png` 单帧。
- 体积雾仍非阴影感知，光柱为几何近似。
- 拱顶（nave vault）偏暗且缺少肋拱细节。
- 键鼠实机走查、性能与目标帧率未验收。
