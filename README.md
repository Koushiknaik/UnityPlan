# Era of Tamers

Open the repository root in Unity Hub. For a full playthrough, start with [MainMenu](Assets/Game/Scenes/MainMenu.unity). Open [village_sample](Assets/Game/Scenes/village_sample.unity) to work directly on gameplay.

## Project folders

| Folder | Contents |
| --- | --- |
| [Game](Assets/Game) | Scenes, gameplay, UI, art, audio, prefabs and world tools |
| [Plugins](Assets/Plugins) | Unity plugins with special compilation requirements |
| [Resources](Assets/Resources) | Runtime databases and assets loaded by key |
| [Settings](Assets/Settings) | Build profiles, input actions, rendering and volume profiles |
| [ThirdParty](Assets/ThirdParty) | Environment packs, fonts, UI and visual effects |

World Studio creates regions in `Assets/Game/World/Regions` and also opens existing local scenes from the older WorldRegions folder. AllIn1 exports default to `Assets/Game/Art/AllIn1Exports`. When updating AllIn1, check the export path in GlobalConstants.cs. Package updates can restore the vendor defaults.

## Finding game files

| What you want to change | Where to look |
| --- | --- |
| Player, combat, companions, monster AI, quests and saves | [Game scripts](Assets/Game/Scripts) |
| Skill definitions, delivery types, effects and execution | [Skills](Assets/Game/Scripts/Skills) |
| Inventory, dialogue, quests, evolution and other screens | [UI scripts](Assets/Game/Scripts/UI) |
| Joystick, settings, quest journal and HUD artwork | [HUD](Assets/Game/UI/HUD) |
| Title screen, buttons and backdrop | [Main menu](Assets/Game/UI/MainMenu) |
| Character, monster, item and interface sprites | [Sprites](Assets/Game/Art/Sprites) |
| Clips and animator controllers | [Animation](Assets/Game/Art/Animation) |
| Materials, shaders and render textures | [Art](Assets/Game/Art) |
| Sound clips, recordings and sound packs | [Audio](Assets/Game/Audio) |
| Monster, item, effect and UI prefabs | [Prefabs](Assets/Game/Prefabs) |
| Tile assets | [Tiles](Assets/Game/World/Tiles) |
| Runtime data and databases | [Resources](Assets/Resources) |
| Terrain, cliffs and water tools | [TidevaleEdit](Assets/Game/World/TidevaleEdit), [TidevaleContours](Assets/Game/World/TidevaleContours), [TidevaleFlow](Assets/Game/World/TidevaleFlow) |

## Working in Unity

Close Unity before pulling the folder reorganization. Save local edits first. Let Unity finish the initial asset refresh, then check the Console. Open the main menu and start gameplay. Check the HUD, movement, quest journal and sound settings. Open the world editor to check the terrain tools.

Move assets through the Unity Project window so their metadata follows them. Keep script names paired with their class names. Keep editor tools in Editor folders. The two existing MonsterSkillDataEditor files live in separate assemblies. Keep the conditional copy in Skills/Authoring separate from Scripts/Editor.

Keep existing Resources keys, scene paths and Tidevale directories stable. Some loaders and tools use literal paths. The HUD editor loads sprites from `Assets/Game/UI/HUD/Art`. Imported packages retain their own directory layouts.

## Guides and references

- [World Studio](Docs/World/WORLD_STUDIO.md)
- [Starfall Road and atlas](Docs/World/STARFALL_ROAD.md)
- [Gameplay HUD](Docs/GameplayHUD.jpg), [settings and journal](Docs/GameMenus.jpg), [main menu](Docs/MainMenuPreview.jpg)
- [Folder migration list](Docs/AssetMoves.csv) lists individual moves and whole subfolders. For a file inside a moved folder, replace the old folder prefix with the new one.
- [Backups](Backups) contains older Tidevale files, sprite drafts and an orphaned metadata file. Keep these outside Assets to avoid duplicate imports.
