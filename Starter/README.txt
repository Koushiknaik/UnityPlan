TIDEVALE EDIT   /   Unity 6, square Grid, 2D Tilemap

Copy Assets/TidevaleEdit into Assets. Do not rename the folder.
Use one of the following options in Edit mode after compilation.

EXISTING TIDEVALECOAST
Keep both asset folders. Save and open the original generated TidevaleCoast
scene by itself. Choose Tools > TidevaleEdit > Convert Coast in a copy.
Choose a NEW scene filename. Continue editing the new scene. The converter
reads the original Ground and Paths and bridges layers, with the upper tile
winning. It disables the original layers, Painted coast, Water collision and
the old post group inside the copy. Objects such as houses and NPCs stay.
Custom changes baked into the overlay images do not transfer. The converter
expects the original hierarchy, tile names, grid and transforms. Older scripts
and prop references still require the old folder. Check scene references in
your menu and build settings before switching to the copy.

NEW ISLAND
Choose Tools > TidevaleEdit > Build Island. This creates a separate scene
and puts Actor immediately after Ground in project-wide sorting layers.
Back up ProjectSettings/TagManager.asset first if other scenes depend on layer
order. The first build creates reusable terrain assets in TidevaleEdit/Tiles.
Open the saved scene to continue editing. Running Build Island again starts
another island from World.json. The sample walker follows mouse drag in Play
mode. Replace the demo player and camera for game integration. Gameplay anchors
are markers for your own systems, not wired quests.

PAINT
Select Grid > Terrain. Use Tools > TidevaleEdit > Paint Terrain. The custom
palette paints in Scene view. Select a terrain button, then left-drag.
Radius 0 is a single square. Shift-drag clears cells to empty space.
Ctrl/Cmd + Z undoes a stroke. Esc stops painting. Save the scene with Ctrl/Cmd + S.
Paint over a road with Grass to remove it. An erased cell has no ground or
collision. There is no hidden base terrain.
To use Unity's standard Tile Palette instead, stop the custom brush with Esc.
Create a rectangular palette and drag the twelve main .asset tiles from
Assets/TidevaleEdit/Tiles into it. Set Terrain as the active tilemap.
Use the main tiles, not the individual sprite variants.

EXTEND THE COAST
1. Zoom out. Paint Deep sea past the edge of the island. The grid expands as
   you paint. Keep water around the outside to prevent walking into empty space.
2. Paint a Grass peninsula into the sea with radius 5. Rim it with Sand,
   then add Water just offshore. Use 2-3 cells for each transition.
3. Drag a Path with radius 1 or 2. Use Plaza at intersections. Terrain uses
   eight neighbours and rounded variants. Diagonal banks still show grid steps.
4. Paint Bridge H across a north-south river, or Bridge V across an east-west
   river. Cover the full width of the water and join the path at both ends.
   Repaint with Water to remove. Deep sea and Water block movement using
   TilemapCollider2D. Other tiles are walkable. Check your layer collision matrix.
5. Stop painting and duplicate prop parents such as oak or inn, including
   their Art child and collider. Duplicate shadows separately. Run Tools >
   TidevaleEdit > Refresh scenery sorting. For new animated trees also add
   their Art transforms to the Wind component's Crowns array.
6. Extend your game's camera limits, minimap and monster spawn areas as needed.
   Standalone terrain changes do not update your gameplay scripts.

Tile art uses a 32 pixels per unit atlas. Keep CoastTiles.png at 1024 x 1024,
Point, uncompressed, no mipmaps. Preserve generated assets and .meta files.
This package was checked offline. Test painting, saving, reloading and bridge
collisions in your Unity version before integrating the scene into a build.
