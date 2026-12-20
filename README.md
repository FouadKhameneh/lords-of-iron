# Lords of Iron

A continuous 3D Middle-earth strategy campaign in Unity.

## Exploring the fortresses

Choose Minas Tirith, the Black Gate or a Dwarven settlement in the Atlas to fly to its entrance. Use **Inside halls** to lift the mountain roof and **View gate** to restore it. **View fortress** returns to the walls of Minas Tirith or the Black Gate.

The model dimensions are gameplay estimates in metres. Minas Tirith spans 1,200 m across the outer wall and rises through seven terraces, 43 m apart. The Black Gate spans 960 m between mountain spurs. The halls extend over 600 m into the mountain. The architecture is visual scenery. Armies still use campaign movement and muster outside the gates.

Open this project in **Unity 6000.0.40f1**. Select **Lords of Iron → Open Campaign Scene**, then **Play**. Both the editor and the standalone Windows build open the faction picker. Choose a faction and select **Start campaign**.

The roster has 42 playable starts, including the four principal Elven realms, all seven Dwarf houses, the three Hobbit starts, smaller peoples of the north and forests, and separate Shadow powers. Each faction commands its own army and starts at its own seat with campaign objectives. The map uses scenario outposts for cultures whose homelands lie off-map or whose exact locations are unknown.

## Camera and orders

| Input | Action |
| --- | --- |
| **Home** or **Sky** | Return to the continental view |
| **F** or **Soldier** | Follow a soldier in the selected formation |
| **U** or **Uniform** | Open the selected faction's uniform editor |
| **R** or **Command** | Manage armies, brigades, officers, and recruitment |
| Hold middle mouse and drag | Left or right orbits 360° around the starting terrain point. Up or down tilts from near the horizon to nearly overhead. In Soldier view the camera stays on the soldier |
| Mouse wheel | Zoom without changing the orbit angle after a manual tilt |
| Hover over terrain | Read elevation and slope from the campaign geography |
| WASD or right drag | Pan |
| Shift + right drag | Orbit and tilt |
| Left click | Inspect ground, a settlement, or an army marker |
| Right click | Move the selected army to reachable ground at the clicked coordinates |
| Space or Pause / Resume | Pause or resume time. You can give orders while paused |
| **1/16×, 1×, 2×, 4×** | Change campaign speed. At 1/16×, one campaign day takes 12 real minutes |
| 1, 2, 3 | Terrain, realm control, or weather |
| L | Toggle map labels |
| Atlas | Search the 129 named locations and fly to a settlement |

Gondor must hold Minas Tirith while taking the Black Gate and Barad-dûr. The faction picker and in-game help show the objectives for other starts. Weather and terrain affect marches. Friendly settlements resupply units. Your own settlements also provide reinforcements.

Most campaigns start with time running. Gondor begins paused for its relief operation. One campaign day takes 45 seconds at 1×. Armies march, encounter opponents, and capture places throughout the day. Supplies and income update at midnight. The campaign clock pauses while the faction picker is open or the game window loses focus.

After victory or defeat, the result remains recorded and time continues in free play. You can give orders to your surviving armies.

### Gondor opening

Gondor starts paused with a relief convoy at Minas Tirith. Hold Osgiliath for five days and deliver the convoy to earn eight silver. The **Relief of Osgiliath** panel tracks both objectives and reports when the Ithilien Vanguard commits to its attack.

Use **Escort** with the capital army selected to protect the wagons. **Reinforce** opens recruitment for the Osgiliath Guard. Leaving the road exposed invites a raid. Escorting the wagons can draw the enemy toward the crossing, so prepare the garrison before you resume. **Wagons** locates the shipment and opens its orders. The main campaign continues after the relief operation ends.

## Geographic scale

The **3,000 by 2,000 km** campaign uses a textured 3D heightfield. Zoom from mountain ridges and valleys to metre-scale soldiers, pan across the field, and orbit from near the horizon to almost overhead. Buildings, trees, rocks, and troops are 2D sprites anchored to the ground.

Elevation still informs the map colors, the terrain probe, the weather, and travel costs. Route planning uses the underlying geography when estimating climbs, descents, and river crossings.

The 129-place catalogue covers the campaign extent, with villages in the Shire and Bree-land, settlements in Rohan and Gondor, and named strongholds, harbours, and ruins. See the [Tolkien Gateway settlement index](https://tolkiengateway.net/wiki/Category:Cities,_towns_and_villages) and [Shire index](https://tolkiengateway.net/wiki/Category:Cities,_towns_and_villages_of_the_Shire) for name and region references.

Settlements remain visible as simplified 3D silhouettes at map scale, even with place labels hidden. Distant silhouettes keep a minimum screen size and blend into metre-scale buildings and props as the camera approaches.

The map uses shaded ridges, contour lines, coastlines, and patterned biomes. The camera streams terrain and scenery by the visible area and blends across detail levels. Distant woodland uses a sparser set of tree sprites. Representative troops give armies a visible presence at campaign scale, then fade into metre-scale formations as the camera approaches.

## Uniform editor

Press **U** to edit pixel-art gear, including headwear, armour, shields, capes, heraldry, hair, body build and line weapons. Use **Colours** for the faction palette or exact six-digit RGB values for cloth, trim, metal, skin and hair. Save to **This company** for an individual troop type, or **Faction default** for companies without an override. Use **Walk** to preview the three-frame march cycle.

Each formation has stable variations based on the faction, army and soldier slot. The close view renders up to 48 individuals per nearby army, including other armies in the area. The campaign continues to track full army strength.

## Brigades and commanders

61 recruitable types cover humans, elves, dwarves, hobbits, orcs, Uruks, goblins and the Treefolk of Fangorn. Click a brigade, its banner, or its card to select it. Ctrl toggles selection, Shift selects a range, and double-click follows a brigade. Right-click terrain to move the selected brigades. **H** makes them hold. **G** rallies them to a halted army. Press **Esc** to clear the brigade selection and give the army its own march order.

In **Command [R]**, the left side lists your armies, commanders, captain groups, and reserves. Drag selected brigades onto the same group to put them under one captain. Click a commander or captain row to open **Officers**, then choose an available officer and appoint them. Halt both armies and bring them together to transfer brigades between them. **Form army** detaches a captain's group under a different commander, and **Muster reserve** raises another army at a held settlement for 14 silver.

The campaign uses a slower field clock at close camera distances and blends back to campaign time as you zoom out. March pace also depends on the army's mounted share, terrain, weather, and remaining provisions. The 1/16×, 1×, 2×, and 4× controls scale both views.

Troops are drawn in original 64-pixel frames by the body, equipment and mount layers in UnitPixelArt.cs. Sprites use point filtering, distinct pixel palettes and alternate walk poses. The previous painted art is kept outside Resources under Assets/MiddleEarth/Art/PaintedUnitArchive.

## Embedded packages

- **Middle-earth Settlement Kit** at `Packages/com.middleearth.settlements` provides the catalogue and original modular architecture for Hobbit dwellings, timber towns, stone cities, Elven and Dwarven sites, dark strongholds, harbours, and ruins.
- **Middle-earth Fieldcraft Kit** at `Packages/com.middleearth.fieldcraft` provides troop definitions, equipment options, and faction appearance settings shared by the editor and campaign.

## Imported medieval art

The original world textures are in `Assets/StreamingAssets/PixelWorld`. Replace the PNGs there or under the Windows player's `LordsOfIron_Data/StreamingAssets/PixelWorld` directory. The pack's README lists the required cell sizes and order.

Free CC0 scenery options include the free tier of the [Quaternius Stylized Nature MegaKit](https://quaternius.com/packs/stylizednaturemegakit.html) for vegetation and rocks, and [Poly Haven Aerial Grass Rock](https://polyhaven.com/a/aerial_grass_rock) for mossy rock surfaces.

Select **Build Windows x64** in the **Lords of Iron** menu to produce `Builds/Windows/LordsOfIron.exe`. Launch it with `--middle-earth-smoke` to check elevated terrain picking, independent brigade orders, sprite settlements, camera orbit, faction starts, and the campaign clock.
