# Tidevale World Studio

Use Tools → TidevaleEdit → World Studio in Edit Mode. Keep a copy of your gameplay scene for testing. Save scene edits with Ctrl+S. Press Esc to release the current brush.

## Your first region

1. Choose Regions, set New region to Grass, and click 0,0. Existing regions are green. If you prefer to build an island, start with Water.
2. Click Terrain brush and press Prepare tiles if prompted. Use the Smooth Map Editor to enable live blending on older maps. Paint in Scene view, Shift-drag to erase, and use Ctrl+Z to undo a stroke.
3. For a volcano, paint a broad Basalt ridge, add smaller Ash and Badlands patches, then paint a Lava core. Lava has grid collision. Damage requires a separate gameplay effect. Snow and Marsh are also available.
4. Select the Terrain tilemap and use Tools → TidevaleEdit → Add Editable Cliff. Shape the cliff, then press Esc and switch back to the terrain brush. Paint a continuous band of Water from above the rim to below it. Try a radius of 2 or more. Keep it clear of stair openings.
5. Release the brush. If the waterfall is missing after moving a cliff, use Tools → TidevaleEdit → Refresh waterfalls. The cascade runs from the interior of the closed contour toward its exterior. The full cliff face needs water. A pond stopping at the top will not trigger it. Adjust Cliff Cascade speed on the cliff. Check animation in Play Mode.

## Trees

Use Paint scenery. A radius of zero places individual trees. Increase the radius for groves. Mix combines eight tree types. Disable Mix to pick a species or a bush, rock, crystal or flower. Shift-drag erases nearby Tidevale trees. Move drags a tree by its base. The brush checks tree spacing only. Avoid roads, doors and rivers when scattering.

## Houses

1. In Homes choose Cottage, Inn, Shop, Empty, Research, Library, Clinic, Smithy or Guild. Set the floor finish, dimensions and exterior before placement. Choose Existing doorway for a building that has no entrance trigger. Keep the original village tutorial entrance and its quest objects in place.
2. Click Place house and room and click the base of the building in Scene view. The editor moves to its room. Give it a name. Inside and Outside return to the two sides of the main door.
3. Select furniture and click to add it. Move drags whole items. Erase removes a single object. The floor button changes the whole finish. Keep the entry mats and spawn positions clear. The tool does not prevent furniture overlaps.
4. Add another entrance and click at a second doorway outside. Each home supports three paired entrances total. Use the corresponding mat to return. To move the building, move its Outside group with Unity's Move tool. Keep its triggers and return marker together.
5. Test in a scene with PlayerController, ScreenTransition and the configured fade UI. New regions contain a camera and terrain only. Doors reuse BuildingEntrance and its cooldown. Existing village interiors retain their separate House Interior editor.
6. Save the scene and include generated RoomKit assets and their metadata in version control. Room templates create independent objects. Existing houses are not automatically converted.

## Planning a large map

Region scenes are indexed under Assets/Game/World/Regions. Each starts with a local 128 × 128 area, except Empty which starts blank. Keep outdoor terrain near the origin and within the intended bounds of -64 through 63 on each axis. Rooms are stored off-map to the east starting around x = 224. The brush allows painting beyond region edges, so keep the room area clear.

At one metre per tile, 79 regions in a line cover 10,112 metres. Only create regions as needed. The picker is for editing separate scenes. It does not stitch edges, transfer players or stream regions at runtime. Plan matching road and river exits across neighbours. Keep gameplay systems and scene-loading work separate from the terrain authoring scenes until travel is integrated.


## Random terrain without losing your work

* For a fresh scene, choose World Studio → Regions → New region → Random map. Set a seed, landscape, water level and optional paths or groves. Click an unused coordinate. Green buttons only open existing scenes. Use the same seed and options for neighbouring regions. Generated terrain uses the region coordinates for its noise and roads. Scene borders still need inspection.
* For an existing scene, open Tools → TidevaleEdit → Random Map. Check the Terrain field. Draw a rectangle in Scene view, or use North to move the rectangle up by its height. Fill empty land skips occupied cells. A full grass region has no empty cells.
* Choose Protect this rectangle to keep a favourite area, even its empty cells. Protect a few extra tiles around a landmark if you want to preserve the blended edges. Draw the larger generation area again after protecting the smaller rectangle.
* Shuffle picks a new seed. Also reroll untouched generated cells only replaces tiles the generator owns and that still match its records. Terrain Brush changes, including erasures and smoothing, are remembered. Unlock removes just the rectangle. Existing hand edits remain protected. Ctrl/Cmd+Z undoes the generation. Save the scene to keep the history.
* Generation skips the bases of Tidevale props, doors and cliff bounds. Optional groves plant on newly filled ground. Existing trees, buildings and cliffs are never removed. Plant and erase trees separately in the Trees tab.
* Wind starts in Play Mode for existing Tidevale and World Studio foliage. Motion is independent of flying leaf sprites. Each tree and bush varies in timing and strength. Only the Art child moves.
* Facility layouts use individually painted exteriors and furnishings. The chamber, medical supplies and merchant stock are visual props. Assign gameplay interactions separately. Existing homes keep their original layouts.


## Painted artwork and automatic scenery

1. In World Studio → Regions choose Random map. Try Flower meadow, Palm islands, Cherry valley, Rocky highlands or Volcano caldera. Use the scenery sliders before selecting an unused coordinate. Zero disables a category. Shuffle changes the seed.
2. For an existing generated region, open Random Map, set the rectangle and click Add scenery to generated land. It leaves terrain unchanged and works on unmodified generator cells. Protected areas, existing decorations and unsuitable slopes reduce placement. Use Trees → Paint scenery on hand-painted ground.
3. Select a generated cliff under Elevations to drag the outline or edit its stair openings. Only sufficiently large clear patches receive cliffs. Move and erase individual props from the Trees tab. Flowers have no colliders.
4. On older scenes, press Prepare tiles if shown. Enable painted ground and animated water / lava assigns the Tidevale water material to active smooth terrain. Press Play to see wind, flowers, tree motion and gusts. The volcano is editable lava and basalt terrain with a moving glow and sparks.
5. To update an existing World Studio home, select the house, choose Exterior and Floor finish, then click Update this house with selected exterior, floor and furniture art. For Research choose Research and Research steel. Apply floor finish replaces only the floor. Native village_sample tilemap rooms are separate.
6. Use Update existing trees and rocks for old World Studio props. Check the result and save the scene. Generated .asset sprite sheets under Assets/Game/World/TidevaleEdit/Painted and their .meta files should be committed alongside the scene.
