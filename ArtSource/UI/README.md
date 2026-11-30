# Booster Hero UI assets

Final transparent PNGs: `Assets/_Project/_Graphics/UI/` (15 elements).

Generated with the built-in image_gen tool using the approved concepts in `References/`. Full per-element prompts are preserved in `asset-generation-manifest.json`; raw generated PNGs are in `Generated/`.

User-authorized direct repair rebuilds the full face and bevel surfaces of the start button, menu tile and fuel segment together, rather than covering the damage with an interior rectangle. The start lettering and arrow are recovered from the generated source. Panel interiors are opaque; the exterior remains transparent. `Finalize-UIAssets.ps1` is the production finishing source and recreates the final PNGs from the saved raw images. Pass element names as arguments to update only selected elements.

| Asset | Usage |
|---|---|
| Title_Logo | Main title logo |
| Title_StartButton | Start button with baked Korean label and play arrow |
| Title_CurrencyPlate | Currency plate with cube icon; add runtime currency text |
| Title_BestPlate | Best-record plate; add runtime BEST and score text |
| Common_MenuTile | Shared empty tile for character, ranking and settings menus |
| Icon_Character / Icon_Ranking / Icon_Settings | Menu icons; add runtime labels 캐릭터 / 랭킹 / 설정 |
| InGame_ScorePlate | Empty score plate; add runtime distance text |
| InGame_NewBadge | Small red New badge, anchored to the score plate upper-right corner |
| InGame_PauseButton | Complete pause button |
| InGame_FuelFrame | Empty fuel bar frame |
| InGame_FuelSegment | One opaque green fuel segment; repeat inside the frame |
| InGame_FuelIconTile | Fuel icon tile at the frame left edge |
| InGame_ControlHint | Korean input hint with emphasis marks |

`New` appears when the run highest distance exceeds the best recorded before this run. Keep it attached to the score plate, overlapping its upper-right corner, and size it to about one quarter of the plate width. It is a separate sprite for composition, not a separate HUD tile.

Source dimensions differ; size elements using their intended aspect ratios. Runtime text and UI layout hookup are not included.
