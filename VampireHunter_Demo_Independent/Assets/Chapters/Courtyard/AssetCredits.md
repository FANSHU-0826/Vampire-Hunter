# Courtyard Asset Credits — 2026-11-09

This file distinguishes installed source files from requested but unavailable downloads. No Sketchfab model is installed by this work.

| Title | Creator | Source | License | Local status / modifications |
|---|---|---|---|---|
| Mossy Stone Wall | Amal Kumar | https://polyhaven.com/a/mossy_stone_wall | CC0; checked https://polyhaven.com/license | Four verified 2K JPG maps in ThirdParty/PolyHaven/mossy_stone_wall. URP normal import; roughness converted to metallic=0 / smoothness=1-roughness RGBA map; shared material and tiling. |
| Grassy Cobblestone | Charlotte Baglioni (photography), Dario Barresi (processing) | https://polyhaven.com/a/grassy_cobblestone | CC0; same license | Four verified 2K JPG maps in ThirdParty/PolyHaven/grassy_cobblestone. Same URP conversions. |
| Broken Wall | Rob Tuytel | https://polyhaven.com/a/broken_wall | CC0; same license | Four verified 2K JPG maps in ThirdParty/PolyHaven/broken_wall. Same URP conversions. |
| Gothic Building for Aria Pack | Pending source-page verification | https://sketchfab.com/3d-models/gothic-building-for-aria-pack-10-4c00c5e9a9a14388bd58ab9f87f0637b | User-proposed CC BY; not independently accepted/verified | NOT DOWNLOADED. Account download/source files and applicable attribution must be checked before integration. No modifications. |
| Gothic Architectural Structures | Pending source-page verification | https://sketchfab.com/3d-models/gothic-architectural-structures-affc5b590531447788aafc23a011154c | User-proposed CC BY; pending verification | INSTALLED 2026-11-11 in ThirdParty/Stonework20261111/gothic-architectural-structures. User supplied .blend + 6 textures with no author/license file inside; converted to FBX with Blender 5.2.3, URP materials and prefabs generated. Not placed in any scene. |
| StonePillar_low | No author text in package | User-supplied; source page unknown | Unknown; no license file supplied | INSTALLED 2026-11-11 in ThirdParty/Stonework20261111/stone-pillar. FBX + BaseColor/Normal/Metallic/Roughness; metallic/smoothness packed. Not placed in any scene. |
| Stone stairs (standardSurface1) | No author text in package | User-supplied; source page unknown | Unknown; no license file supplied | INSTALLED 2026-11-11 in ThirdParty/Stonework20261111/stone-stairs (DAE from model.zip, 295,468 triangles). AO map unused. Used in the courtyard as `stone-stairs-fit`: both flights stretched along the stair axis (risers unchanged) so they sit at 38.4°/37.4° instead of 45–49°, which the 45° navmesh agent could not bake. |
| Balustrade balcony (Balustrada 3) | No author text; 3ds Max export | User-supplied; source page unknown | Unknown; no license file supplied | INSTALLED 2026-11-11 in ThirdParty/Stonework20261111/balustrade-arch-stone. OBJ in millimetres; decimated 230,808 → 12,694 triangles and merged to one material slot for the 78 in-scene bays; wire-colour MTL replaced with mossy_stone_wall_2k material; AC-1/AC-2 promo images kept in reference/. |
| Gothic Mausoleum | Pending source-page verification | https://sketchfab.com/3d-models/gothic-mausoleum-39a3f62b9aba475db6d78c51983f2f72 | User-proposed CC BY; pending verification | NOT DOWNLOADED. Same dependency. |
| Paving Stones 149 (optional alternative) | Pending | https://ambientcg.com/view?id=PavingStones149 | User-proposed CC0; pending verification | NOT DOWNLOADED / NOT USED; selected Poly Haven paving already installed. |
| Courtyard temporary architecture, fountain, enemy shapes | Project-generated in CourtyardBuilder.cs | Local Editor utility | Project source | Explicit graybox placeholders. Not imported Gothic models. |
| Hunter Shared Player | Existing project asset chain | Assets/Shared/PlayerMotion/dependencies.txt | Existing asset-specific licenses retained; no new license asserted | Prefab referenced, not copied or replaced. Chapter instances disable inherited preview camera/listener and bind scene camera. |

Author metadata and original API file listings are saved beside each texture. download-manifest.json records URLs, source MD5 and downloaded SHA256; License-source.html captures the license page. Source maps remain separate from generated Materials and chapter scene instances. No 4K maps downloaded.

## Lower courtyard additions — 2026-11-13

Source packages remain in the repository's top-level `Assets/`. Unity imports the scene-ready files from `ThirdParty/LowerCourtyard20261113/`. The ground shader uses diffuse and normal maps, and the fern material uses alpha clipping. Roughness source maps were supplied with the packages.

| Title | Creator | Source | License | Local status / modifications |
|---|---|---|---|---|
| Cobblestone Floor 001 | Rob Tuytel | https://polyhaven.com/a/cobblestone_floor_001 | [CC0](https://polyhaven.com/license) | User-supplied 2K diffuse and GL normal mapped along the lower courtyard paths. |
| Forest Ground 04 | Rob Tuytel (photography and processing), Rico Cilliers (minor adjustment) | https://polyhaven.com/a/forest_ground_04 | [CC0](https://polyhaven.com/license) | User-supplied 2K diffuse and GL normal blended into planting pockets. |
| Fern 02 | Rico Cilliers (modeling), Rob Tuytel (scanning) | https://polyhaven.com/a/fern_02 | [CC0](https://polyhaven.com/license) | Four variants exported from the supplied .blend as FBX. The 1K diffuse and opacity maps are packed into one RGBA texture for URP alpha clipping, with a separate normal map. Sixteen instances placed in the lower courtyard. |
