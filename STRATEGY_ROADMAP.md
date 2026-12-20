# Lords of Iron — the road to a flagship strategy game

**Creative and production roadmap · December 2026**

Build the first campaign theatre around armies that fight for roads, towns, and crossings. An army on the continental map should be the same army the player meets on the road, with the same captain, missing soldiers, orders, and promises to its allies. If we can make the fate of one bridge matter at both scales, we have a reason to build the rest of the world.

This is a proposed PC-first, single-player plan. Month ranges start when a funded team begins work. Team capacity, budget, commercial setting, and target hardware are open decisions. The milestone tests below determine when production expands.

## The game we have

The Unity prototype already lets a player choose among 42 faction starts, customize layered pixel soldiers, command brigades independently, group them under captains, and field multiple armies. A perspective camera moves from a 3D continental heightfield to 2D soldiers, trees, and settlements. Campaign time, travel, supply, territorial ownership, and victory conditions run in the Windows player. The current build supports bilateral diplomatic standing and shows strength counters for both sides at continental zoom.

Three limitations shape this plan. A new faction start is much cheaper than a distinctive campaign. An army's recorded strength can exceed the number of figures drawn. Brigade combat tracks facing, morale, and casualties. Army encounters on the strategic map still resolve through aggregate strength. Our first production money should buy better decisions in a battle, expressive animation, and dependable saves before it buys more roster entries.

## Campaign battlefield checkpoint, 8 December 2026

Osgiliath is a single campaign settlement with ruined wards on both banks of the Anduin. A 330-metre deck on 31 boats links the gatehouses. Water and the navigable deck use the same local geography. The standalone scenario was retired so work on combat can serve the campaign directly.

Select brigades and right-click a nearby hostile unit to attack. Archers and skirmishers fight from range, pikes deal more damage to mounted units, and a brigade that loses its morale falls back. Losses carry through to the army roster. F5 saves the current campaign and F9 restores it paused. The regression check compares a resumed encounter with one played straight through.

Brigades can hold a facing and switch between a tight line and a wide line. Front-facing tight ranks withstand melee better, while wide ranks trade that protection for stronger missile fire and fewer incoming hits. Terrain relief can stop a shot, woods soften missile fire, and rear attacks cost more morale. Bow releases and melee strikes have separate movement and sound cues. Fallen soldiers stagger and drop at the time of impact. Their positions stay on the battlefield across camera changes and save reloads. At Osgiliath, broken arcades, ivy-covered walls, worn bridge planks, and damp quays distinguish the riverfront from the open field.

Select a captain group to set its stance and mark a fallback position. Guard turns toward targets in range, Hold keeps its facing, and Pursue advances against nearby threats. Marching and combat build fatigue. Rest restores effectiveness, with slower recovery when supplies run low. A brigade that breaks retreats along a safe route to the marked ground when it can reach it. It regains morale after the enemy is clear. Campaign saves preserve the route, fatigue, and stance during retreat.

The **Supply** panel dispatches a convoy from an owned depot to a selected army. Each shipment costs four silver and carries ten provisions. Wagons and campaign counters show the same shipment, with a route, an estimated arrival, and a delivery or loss record. An escort marches to the wagons and travels with them. A hostile army can intercept and take the cargo. A convincing escort can drive off raiders at a cost in troops. If the receiver moves, the convoy waits at the rendezvous until the player redirects it. Armies on unsupported marches consume more provisions, and supplies affect marching pace and recovery. Routes, escorts, and cargo survive save and reload.

Gondor now opens with a relief operation inside the main campaign. The player has time to escort the wagons and reinforce Osgiliath before the Ithilien Vanguard chooses between raiding the road and assaulting the crossing. Delivering the shipment and holding the crossing for five days earns silver. The outcome and enemy orders persist in the save. The next step is to carry this operation into a tactical engagement with a held line, a retreat route, and a report that explains the outcome.

## Campaign systems worth building

| System | First production version | Ambitious payoff |
| --- | --- | --- |
| Battlefield command | Drag to set a line and facing. Queue a waypoint. Show a short reason when a formation cannot fit. Captains preserve spacing and react within a player-set stance. | Give a captain the ford and a fallback hill. They can yield the bank to save their brigade. Their report tells the player when and why they withdrew. |
| Battles with survivors | Simulate frontage, fatigue, cohesion, morale, and an avenue of retreat. Add missile volleys and friendly lanes of fire. Write casualties back to the brigade roster. | A battered veteran unit can decide a later battle because it holds long enough for another unit to escape. Its banner remembers both engagements. |
| Roads, supplies, and settlements | Put food and replacement troops in visible wagons. Let armies escort, delay, or intercept them. Give a bridge a travel cost, capacity, and repair time. | A player can win a winter campaign by opening a pass or persuading a river town to feed an army. City streets, fords, and mountain trails become playable objectives. |
| Diplomacy with obligations | Start with bilateral peace, friendship, alliance, and war. Add one dated commitment such as escorting a named convoy. Display what each ruler values before an offer. | An ally remembers which captain reached the crossing. In a later council, that recorded event can earn a safe road or sink a coalition vote. |
| Distinct peoples | Give three cultures different answers to the same crossing. Humans coordinate reserves by banner. Dwarves prepare defensible engineering works. Elves trade staying power for scouting and mobility. | Orc captains can spend cohesion on a short, dangerous forced march. Hobbit guides can carry messages or lead an evacuation through paths heavy troops cannot use. Each choice changes how a player reads the map. |
| Adversaries and information | Give the AI the same legal orders and supply constraints. Record its objective and observed reasons for retreat. Keep an all-armies visibility mode with readable friendly and enemy counters at maximum zoom. | Offer optional scouting rules. A dated last-seen counter can split into two plausible routes until scouts report. Players who prefer complete map visibility can keep it. |
| World, art, and sound | Author a river valley with a recognizable skyline, settlement silhouette, and seasonal ground tiles. Give infantry distinct idle, march, brace, volley, and retreat poses. | Follow an actual army standard from a moving map counter to a torn pixel banner beside the bridge. Hear distant horns give way to a captain's call as the camera descends. Captions and visible signals carry the same information. |
| Army and scenario editor | Let a designer assemble companies, tune doctrine, repaint a banner, preview every zoom band, and run a seeded encounter from the editor. | Ship a player-facing workshop for armies, terrain packs, and scenarios, with versioned imports, previews, validation, and shareable battle seeds. |

## Production sequence

| Window | Playable deliverable | Gate for the next investment |
| --- | --- | --- |
| Weeks 1–6 · Foundations | A campaign encounter with two armies, stable IDs for units and officers, a versioned save, order recording, and a camera flight from sky to soldier. | Reload an in-flight brigade order and treaty. Replay the same recorded inputs at two render rates. Compare ownership, casualties, destinations, and supplies. Capture a baseline frame-time trace. |
| Months 2–6 · Vertical slice | One hand-authored valley, three brigade roles, one treaty obligation, one convoy, tactical retreat, battle audio, and all three crossing outcomes. | In observed tests, at least eight of ten new players can issue an independent brigade order, identify why the line broke, and explain what the convoy delivered. A designer can change the bridge or force mix and rerun the encounter in one working day. |
| Months 7–15 · Regional campaign | Three asymmetric factions contest a connected region for a season. Add reinforcement, supply routes, AI planning, fog-of-war as an option, and campaign recovery after defeat. | Run 100 seeded campaigns. Investigate every deadlock, unreachable objective, illegal treaty attack, or lost army. Play through one winter by conquest and one by negotiated access. |
| Months 16–27 · Production | Build additional theaters with the validated tools. Add a siege, relief column, and mountain campaign. Commission faction-specific city art, command voices, music, and accessibility passes. | Every theater passes the same save, camera, battle, and usability suite. Content leads demonstrate that the second theater is faster to author than the first. Approve launch factions individually. |
| Months 28–36 · Release candidate | Finish campaign endings, tutorial, settings, localization, save migration, input remapping, and hardware coverage. Run outside playtests on real Windows machines. | No known save corruption or progression blockers. Meet performance and readability targets on the published hardware list. Two full campaigns survive patch and save migration. |
| After release · Expansion | Ship one new theater with its own strategic problem. Consider co-op after deterministic replay, shared pause, reconnect, and version compatibility have independent prototypes. | Review player evidence and ongoing support capacity before committing to multiplayer or another continent. |

The schedule assumes a dedicated multidisciplinary team can grow after the slice. With a solo or small part-time team, keep the same gates and ship the regional campaign as the first product. The 42 prototype starts remain useful test fixtures. Three thoroughly authored campaigns are a credible first release.

## Engineering and art contracts

- **One simulation clock.** Separate the authoritative step from camera distance and rendering. Offer explicit campaign and field speeds, including pause and 1/16×. A replay with a different camera path must produce the same outcome. Migrate the current zoom-dependent time behavior early, while save compatibility is cheap.
- **One ground surface.** Terrain meshes, order picking, roads, sprite feet, and preview lines must sample the same heightfield. Keep permanent mountain relief. Stream detail by projected footprint and camera velocity. Cache shared terrain jobs and crossfade representation only after its replacement is ready.
- **One identity per formation.** Retain brigade, officer, and appearance IDs through grouping, reinforcement, save/load, and strategic aggregation. Every distant counter must account for its troops exactly once. Several banners can share a screen area while remaining individually inspectable.
- **A measured simulation budget.** Update tactical contacts locally and march distant formations as aggregates. Benchmark a proposed stress scene with 20,000 recorded troops, 200 brigades, and 2,000 visible sprite figures. Publish all three counts beside the timings. Approve scale increases only after the scene runs within budget.
- **A visual language the player can read.** Reserve outlines for selection, distinct colors and symbols for diplomatic standing, and silhouette for troop role. Test in grayscale. Draw roads against the terrain depth buffer and keep order lines readable near the camera. Review sprites at their actual gameplay size before approving full sheets.
- **Content that can ship.** Keep source art, import settings, palette, origin, and usage terms in a per-pack manifest. Decide at the slice funding gate whether to pursue a licensed Middle-earth release or develop an original setting. Keep geography, faction names, dialogue, and heraldry in replaceable data so either production path is feasible.

## Quality targets and evidence

These are proposed acceptance targets. Record actuals beside them at each milestone. Choose one reference PC and one lower-spec PC in week one and freeze their specifications for comparisons.

| Question | Proposed target | How to measure |
| --- | --- | --- |
| Can I read the war from the sky? | Every in-view own and hostile force has a selectable counter or is represented in an inspectable stack. No double-counted detached brigades. | Compare projected forces and displayed totals at five zoom bands, four headings, and two aspect ratios. Repeat while armies cross and a treaty changes. |
| Does zoom preserve the world? | Stable unit kit and mountain profile at every zoom. No visible terrain flashes or empty near-field patches on the reference flight. | Record a fixed fly-through cold and warm. Compare crest heights, sprite identities, and streamed coverage frame by frame. |
| Is the game responsive? | Target 60 fps at 1080p on the reference PC, 95th-percentile frame time at or below 20 ms, and input-to-visible-order feedback below 100 ms. | Capture CPU, GPU, texture uploads, memory, and click-to-marker latency during the stress battle. Track rare stalls separately. |
| Do saves preserve the campaign? | No differences in tracked state after saving during a siege, retreat, ongoing treaty, or transfer. An interrupted write leaves a usable prior save. | Run round-trip, interrupted-write, and previous-version save fixtures on every release candidate. |
| Is the command UI simple? | Eight of ten first-time players can select a brigade, form a captain group, order a march, and find the enemy from the sky without coaching. | Observe sessions and record the first wrong click, recovery time, and misunderstood symbol. Change the UI before adding another tutorial step. |

## People, scope, and funding decisions

For the slice, propose a core of six to eight spanning game direction and systems design, simulation and AI, rendering and tools, UI engineering, pixel environment art, unit animation, and production/QA. Bring in audio and accessibility specialists for the first external build. One person can cover multiple roles. Before staffing up, measure time to author one brigade, animate its states, dress a square kilometer of distinctive terrain, and certify one scenario.

Protect direct unit command, readable high-altitude forces, save integrity, and the crossing scenario first. If simulation scale misses budget, reduce simultaneously detailed formations while retaining campaign strength and counter accuracy. If content throughput misses budget, reduce launch theaters. If treaty AI is opaque in testing, ship explicit bilateral bargains before coalition councils. Defer naval warfare, competitive multiplayer, and a public mod marketplace until the regional campaign can stand on its own.

At the regional campaign gate, production should bring two costed options to review. Price a three-faction release and a larger theater-by-theater release using measured person-weeks per finished asset and scenario. Include localization, compatibility testing, external playtests, and post-launch patch support. Reserve a full milestone for integration and defects. Fund additional factions only when their art, AI, campaign design, and test coverage fit the same estimate.

Use the crossing as the first public demo once the setting and distribution path are settled. Give each tester a replay seed and an end-of-battle timeline. Compare the decisions made by players who held the bridge with those who saved the convoy. If almost everyone solves it the same way, revisit terrain, timing, or incentives before advertising replayability.

## First 90 days

| When | Lead | Deliverable |
| --- | --- | --- |
| Days 1–14 | Design + QA | Establish the baseline build and hardware. Define three outcomes for the campaign encounter, run five observed sessions on today's controls, and catalogue failures with reproducible saves or seeds. |
| Days 15–30 | Simulation + tools | Add stable IDs, save schema v1, a fixed-step scenario runner, and state comparisons. Build a debug view for orders, treaties, supplies, and aggregate troop counts. |
| Days 31–45 | Rendering + art | Dress the bridge, riverbank, approach road, and ridge. Produce three clear unit silhouettes and a fixed camera benchmark. Profile cold streaming on both PCs. |
| Days 46–60 | Battle design + AI | Implement frontage, cohesion, and withdrawal for the three opening units. Teach one opposing captain to contest the bridge and preserve a route out. |
| Days 61–75 | Campaign + UI | Connect one convoy and one ally commitment to campaign state. Show the promise on the map, resolve arrival or failure, and carry the outcome through a save. |
| Days 76–90 | Whole team | Run the first external campaign battle playtest. Deliver a playable build, replay seeds, accessibility notes, and measured costs. Decide whether the next six weeks should deepen battles, improve legibility, or expand the theater. |

**First funding decision**

Would players replay this one valley to change what happened to the column, even with no new factions or unlocks? Use observed replay choices and player explanations to answer. That is stronger evidence for growing the game than a longer feature list.
