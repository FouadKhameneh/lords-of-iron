# rings-of-iron

A continuous 3D Middle-earth strategy campaign in Unity.

Open this project in **Unity 6000.0.40f1**. Select **Middle-earth → Open Campaign Scene**, then **Play**. Both the editor and the standalone Windows build open the faction picker. Choose a faction and select **Start campaign**.

The roster has 42 playable starts, including the four principal Elven realms, all seven Dwarf houses, the three Hobbit starts, smaller peoples of the north and forests, and separate Shadow powers. Each faction commands its own army and starts at its own seat with campaign objectives. The map uses scenario outposts for cultures whose homelands lie off-map or whose exact locations are unknown.

## Camera and orders

| Input | Action |
| --- | --- |
| **Home** or **Sky** | Return to the continental view |
| **F** or **Soldier** | Follow a soldier in the selected formation |
| Hold middle mouse and drag | Left or right orbits 360° around the starting terrain point. Up or down tilts from near the horizon to nearly overhead. In Soldier view the camera stays on the soldier |
| Mouse wheel | Zoom without changing the orbit angle after a manual tilt |
| Hover over terrain | Read the elevation in metres and the slope at the visible surface |
| WASD or right drag | Pan |
| Shift + right drag | Orbit and tilt |
| Left click | Inspect ground, a settlement, or an army marker |
| Right click | Move the selected army to reachable ground at the clicked coordinates |
| Space or Pause / Resume | Pause or resume time. You can give orders while paused |
| ¼×, 1×, 2×, 4× | Change the speed of the running campaign clock |
| 1, 2, 3 | Terrain, realm control, or weather |
| L | Toggle map labels |
| Atlas | Search the 129 named locations and fly to a settlement |

Gondor must hold Minas Tirith while taking the Black Gate and Barad-dûr. The faction picker and in-game help show the objectives for other starts. Weather and terrain affect marches. Friendly settlements resupply units. Your own settlements also provide reinforcements.

Time starts running as soon as you start a campaign. One campaign day takes 45 seconds at 1×. Armies march, encounter opponents, and capture places throughout the day. Supplies and income update at midnight. The campaign clock pauses while the faction picker is open or the game window loses focus.

After victory or defeat, the result remains recorded and time continues in free play. You can give orders to your surviving armies.

## Geographic scale

The roughly **3,000 by 2,000 km** campaign uses one physical metre convention from the continental heightfield to the **1.82 m** infantry. The camera rebases around its focus and loads progressively finer terrain, down to **0.86 m** sample spacing around a soldier. Settlement architecture is generated in metres. Travel pace, weather and geography are campaign models. Tolkien's maps anchor the regional layout and documented relationships, while site coordinates and elevations are authored estimates.

Regional and continental views progressively exaggerate the vertical geometry so mountain ranges, river valleys, and passes remain legible at a distance. Close views return to metre scale. The elevation readout, slope percentage, weather, and march calculations use physical heights. Route planning accounts for slopes, and armies spend time on each climb and descent along a leg.

The 129-place catalogue covers the campaign extent, with villages in the Shire and Bree-land, settlements in Rohan and Gondor, and named strongholds, harbours, and ruins. See the [Tolkien Gateway settlement index](https://tolkiengateway.net/wiki/Category:Cities,_towns_and_villages) and [Shire index](https://tolkiengateway.net/wiki/Category:Cities,_towns_and_villages_of_the_Shire) for name and region references.

Settlements remain visible as simplified 3D silhouettes at map scale, even with place labels hidden. Distant silhouettes keep a minimum screen size and blend into metre-scale buildings and props as the camera approaches.

## Embedded packages

- **Middle-earth Settlement Kit** at `Packages/com.middleearth.settlements` provides the catalogue and original modular architecture for Hobbit dwellings, timber towns, stone cities, Elven and Dwarven sites, dark strongholds, harbours, and ruins.
- **Middle-earth Fieldcraft Kit** at `Packages/com.middleearth.fieldcraft` provides metre-scale infantry rigs with armour, shields, weapons, and walking animation.

## Imported medieval art

Models from the [Kenney Fantasy Town Kit](https://kenney.nl/assets/fantasy-town-kit) furnish settlements with carts, market stalls, lanterns, fences, fountains, stonework, rocks and trees. The [Poly Haven Cobblestone Floor 001](https://polyhaven.com/a/cobblestone_floor_001) scan by Rob Tuytel supplies stone paving at its 2.4 m texture scale. Both assets use CC0. See `Assets/MiddleEarth/Resources/Medieval/AssetCredits.txt`.

Select **Middle-earth → Build Windows x64** to produce `Builds/Windows/MiddleEarth.exe`. Launch it with `--middle-earth-smoke` to check terrain relief and collision, slope-aware marching, camera scale and orbit, imported models, water rejection, faction starts, and the continuous campaign clock.
