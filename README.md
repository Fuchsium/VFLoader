# VFLoader

A minimalist custom content loader for White Knuckle

## How to use

- Get a White Knuckle decomp, using Rift or otherwise.
- Build an AssetBundle that contains your mod's content as well as a single WKAssetDatabase asset.
- Place this bundle in your mod's plugin folder alongside a `vfloader.json` file.

## Example `vfloader.json`
This file is used to tell VFLoader how to load your mod's content.
```json
{
    "Bundles": [{
    	"FileName": "<Bundle File Name>",
    	"DatabaseAssetName": "<WKAssetDatabase Name>",
        "Fixes": {
            // Various fixes applied to the bundle after it is loaded. All of these are true by default.
            "FixShaders": <Changes all materials to use shaders from the base game if the shader names match. For example, if your bundle contained a shader named "Dark Machine/SHDR_Base", all materials that used that shader would be modified to use the real SHDR_Base from the game files. This is useful if the reference shaders in your project are not 1:1 decompilations.>,
            "FixSpawnTables": <Modifies SpawnTable assets in the bundle to reference prefabs from the base game's database if the names match.>
        }
    }],
    "Gamemodes": [{
    	"Id": "<Gamemode Asset Name>"
    }]
}
```
