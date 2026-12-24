# Starfall Road

Travel east for 10,000 Unity units through ten landscapes. The route is 96 units deep. Each row of the atlas continues on the next row. Cyan pins mark 103 Slime clearings and orange pins mark 97 Golem quarries. Monster levels rise from 1 to 20.

![Starfall Road and encounter locations](StarfallAtlas.png)

## First run

1. Save your scene and let Unity finish importing the branch.
2. Choose **Tools → TidevaleEdit → Build Starfall Road (10 km)** outside Play Mode. The first build creates 100 prefabs and opens a copy of village_sample called StarfallVillage. Cancel between sections and run again to resume. Existing sections and the existing copy are preserved.
3. Press Play and walk into the blue crystal near the player. If Unity warns about a blocked entrance, move **Village Gate** onto clear ground before playing. Leave two units clear below it for the return point.
4. Look for return crystals on the north side of the road at each kilometre and at the summit.

## Editing

Open **Tools → TidevaleEdit → Starfall Atlas** and select a built section. Edit the prefab and save it. Keep the road aligned at both edges. Select a MonsterSpawner to adjust levels, population and respawn timing. The atlas shows the original layout and does not track manual edits.

The scene loads the current section and its neighbours. Wild encounters reset when their section unloads. StarfallVillage uses separate save filenames. The main menu and build scene list are unchanged. Commit the generated scene and prefabs with their Unity metadata if sharing your local edits.

## Checks

A grid connectivity test reached all 200 encounter centres and the eastern end while blocking cliff footprints, trees and rocks. Test the village entrance, section crossings, spawning, return travel and saves in Play Mode before packaging for Android. The grid test cannot check Unity physics, camera limits or device performance.
