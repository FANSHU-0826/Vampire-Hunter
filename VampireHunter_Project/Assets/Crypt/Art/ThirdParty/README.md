# 04/05 免费场景素材来源

本目录用于用户明确授权的方案 B 定向换模。模型来源、版本及 SHA-256 保存在 `Evidence/free-assets-20261206/source-downloads/`；未采用需要登录下载的 Sketchfab 原候选，用户已明确选择同类免费 CC0 替代。

## 新增 CC0 模型

| 模型 | 官方来源 | 许可 |
|---|---|---|
| Stone Vault Pillar | https://tevy.dev/models/vault-pillar | CC0-1.0 |
| Dungeon Stone Pillar | https://tevy.dev/models/dungeon-stone-pillar | CC0-1.0 |
| Crypt Altar with Candles | https://tevy.dev/models/crypt-altar-with-candles | CC0-1.0 |
| Weathered Round-Top Gravestone | https://tevy.dev/models/weathered-round-top-gravestone | CC0-1.0 |
| Weathered Pointed-Top Gravestone | https://tevy.dev/models/weathered-pointed-top-gravestone | CC0-1.0 |
| Weathered Stone Cross Gravestone | https://tevy.dev/models/weathered-stone-cross-gravestone | CC0-1.0 |

固定使用 v1 的 LOD0 GLB；下载内容经过官方目录 SHA-256 校验。通过离线转换器解码 Meshopt/Basis 压缩，保留原几何、法线、UV、嵌入贴图和节点变换，转换成 Unity 原生 Mesh、URP 材质和 Prefab。未在游戏运行时请求网络。

## 石地面

- Monastery Stone Floor，作者 Amal Kumar：https://polyhaven.com/a/monastery_stone_floor
- CC0-1.0；来源 API：https://api.polyhaven.com/files/monastery_stone_floor
- 使用官方 2K Diffuse、OpenGL Normal 和 Roughness。下载记录在 Evidence 内。
- 许可说明：https://polyhaven.com/license

CC0 条款：https://creativecommons.org/publicdomain/zero/1.0/

## 仓库已有素材

骷髅、符文石、火把和木柱来自现有 `Assets/Viking Village/Prefabs/Props`。保留原模型、纹理和 Prefab；仅在 Crypt/Art/Prepared 中创建章节专用兼容材质。柱体 `pf_pillar_03–06` 实际为木柱，用于少量边缘支撑装饰，不能作为石柱来源记账。既有 Viking Village 的许可不因本次新增 CC0 素材而改变。

## 火盆与阅读台替换

- Fantasy Brazier Kit（三脚型），CC0-1.0：https://3d.freegameui.net/en/models/fantasy-brazier-kit
- Library Reading Lectern（带展开书本），CC0-1.0：https://tevy.dev/models/library-reading-lectern

公开直链，无登录；原始GLB、来源和SHA-256在 Evidence/brazier-lectern-20261206/source-downloads。离线转换为原生Mesh、URP贴图和Prefab，游戏无需联网。不是此前Sketchfab的A1/B1原款。
