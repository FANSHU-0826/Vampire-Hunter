# Poly Haven environment assets

The original set was downloaded on 2026-11-16 from the public Poly Haven download service. The castle doors were added on 2026-12-06. All assets below are CC0 1.0. No Sketchfab account or purchase was used.

| Asset | Artist | Source | Imported files |
| --- | --- | --- | --- |
| Medieval Blocks 03 | Rob Tuytel | https://polyhaven.com/a/medieval_blocks_03 | 2K JPG albedo, OpenGL normal, roughness, AO |
| Monastery Stone Floor | Amal Kumar | https://polyhaven.com/a/monastery_stone_floor | 2K JPG albedo, OpenGL normal, roughness, AO |
| Gothic Statue | Benny Weimer | https://polyhaven.com/a/gothic_statue | FBX, 2K JPG albedo, OpenGL normal, roughness, AO |
| Brass Candleholders | See original asset page | https://polyhaven.com/a/brass_candleholders | FBX, 1K JPG albedo, OpenGL normal, roughness, metallic and flame texture |
| Large Castle Door | Tina | https://polyhaven.com/a/large_castle_door | FBX, 2K JPG albedo, OpenGL normal, roughness, metallic and AO |

License: https://polyhaven.com/license
CC0 dedication: https://creativecommons.org/publicdomain/zero/1.0/

`download-manifest.json` records each original file URL and MD5 checksum. Every downloaded file was checked against the checksum supplied by Poly Haven's public file API.

The Unity scene builder loads these assets through `Assets/Editor/BuildThroneRoom.ImportedArt.cs` and `Assets/Editor/BuildThroneRoom.Sanctuary.cs`. Normal maps import as normal textures. Roughness, metallic and AO maps use linear sampling. The Imported Weathered PBR shader converts roughness to smoothness. The photographed paving covers the original collision floor. Two statues occupy the rear-wall niches. Brass candleholder variants 02 and 03 sit on stone plinths beside the throne, with collision disabled on the imported meshes.
