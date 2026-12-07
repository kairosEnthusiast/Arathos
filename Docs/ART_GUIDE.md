# Art brief: prototype recommendations

These are starting targets for a PC game, not locked production requirements. Confirm the visual style and test one complete encounter in Unity before commissioning a full set. The current view is a temporary 1200 x 700 logical layout with a 1200 x 470 battlefield; it is not the final UI.

## Art direction

- The chosen direction is classic illustrated art, not pixel art. Agree on whether it leans toward comic-book, painted or another illustrated treatment.
- Agree on sample palette, line weight, lighting, level of detail, camera angle, and a scale reference. Make one background, one enemy and one card test before producing the rest.
- Supply editable layered source files, plus PNG exports. Keep background, foreground effects, characters, UI frames and text separate. Use transparent backgrounds for sprites and icons; use sRGB colour unless we agree otherwise.
- Do not bake text, energy values, health bars or effects into card illustrations or the background; Unity must render those separately and leave room for changes and localization.

## Illustrated art

| Asset | Starting delivery target | Notes |
| --- | --- | --- |
| Encounter background | 2560 x 1440 PNG, with layered source | Landscape 16:9; keep important details away from edges. The present prototype crops this into a wider 1200 x 470 area, so preview the crop before finalizing. |
| Kaiju sprite | Transparent canvas around 1024 x 1024, or a taller canvas if needed | Choose dimensions for the silhouette and expected on-screen size. Keep the same canvas and character alignment across each animation; no need to force a square. |
| Kaiju animation frames | Same canvas as the kaiju, e.g. 1024 x 1024 per frame | Numbered transparent PNGs with stable alignment and padding for the largest pose. |
| Card illustration | 768 x 512 PNG | Illustrative area only, landscape 3:2 as an initial target; final card frame and crop are not yet designed. |
| Item and artifact icons | 256 x 256 per icon | Transparent PNG. Strong, readable silhouette; check at actual in-game display size. |
| Encounter, keyword and legend icons | 256 x 256 per icon | Transparent PNGs with a consistent style; verify readability at actual on-screen size. |
| Player arms | Size not fixed | Separate transparent layered assets. Agree on camera framing and screen position first; leave room for movement beyond the screen edges. |
| City map master | 2560 x 1440 as an initial mockup | Layered source. Keep selectable areas, paths and labels separate. |
| Selectable city sections | Match map master canvas and alignment | Separate transparent PNGs with padding for hover enlargement. |
| Map routes, highlights, fog and markers | Match map master, or 256 x 256 for standalone icons | Separate layers or transparent PNGs so Unity can change them independently. |
| Card frames and other UI | Size not fixed | Separate layered elements; final dimensions depend on the interface design. |

These dimensions are art handoff suggestions, not Unity limits or guaranteed final in-game dimensions. Avoid scaling a small export upward as a substitute for source detail. Do not batch-produce before testing at the intended size.

## Animation handoff

- For an initial test, provide a short looping idle and one attack, hurt and defeat sequence for one enemy. Agree on timing; 8-12 unique drawings per second can be a useful starting point for hand-drawn animation, while the game can render at a higher frame rate. Fast actions may need different timing.
- Export numbered PNG frames with transparent backgrounds, consistent canvas, stable pivot/ground contact and enough padding for the largest pose. Include frame order, timings and loop information. A sprite sheet plus a frame map is also acceptable.
- Keep the eye line and facing direction consistent. Anticipation, a clear action, impact and recovery generally matter more than adding frames. Test loops for visible pops and hit reactions for readable timing.
- Player arms should be separate from the background and enemy so they can animate independently. Attack impacts, particles and camera movement can be separate layers.
- Four images labelled idle, hurt, attack and dead are four distinct poses, not four frames of each animation. They can support simple state changes, movement, scaling and fading; smoother motion needs in-between frames or separately rigged body parts. Keep canvas dimensions and the feet/pivot aligned between the poses.

## City map and icons

- Ask for a layered city-map master with the background and selectable city sections separated. Export each area as a transparent PNG on an aligned shared canvas so it can be positioned over the map; preserve editable source layers. Avoid hardcoded encounter labels and paths in the art.
- A city section can enlarge slightly on hover and return to normal; keep a consistent pivot, enough transparent padding for scaling, and plan for overlaps with neighboring sections. Unity must provide the hover input, animation and overlays; the current prototype does not have them yet.
- Keep encounter markers, route connections, selection/hover highlights and fog or overlays separate. Leave visual space for dynamic encounter details and locked paths. Produce a complete mockup at the target screen resolution before final exports.
- Create separate icons for encounter types, keyword information and the map legend, with matching line weight, contrast and style. A 256 x 256 transparent PNG is a starting export size for each icon; test readability at its actual on-screen size. Do not rely on color alone to distinguish states.
- Keyword explanations, location details and the legend should be drawn as UI text and tooltips, not baked into the image, so they can change and be localized.

## Unity integration and review

- For illustrated sprites, start with bilinear filtering. Check the texture's maximum size and compression in the importer so Unity does not unexpectedly downscale or damage the art. Keep alpha edges clean and inspect for halos.
- Sprite pixels-per-unit controls the relationship between sprite pixels and Unity world units; it is not the same as monitor resolution. Use a consistent convention for assets sharing a world-space scale. UI sprites are sized separately.
- Current prototype artwork slots are Background and Enemy Idle Frames on the encounter component. Card assets have an Artwork field. These use basic rectangular sprite rendering; avoid tight/rotated atlas sprites for now. Player and action-animation slots are not implemented yet.
- Review at 1920 x 1080 and 1280 x 720, plus at least one wider aspect ratio; check readable text, visibility behind cards, cropping, animation alignment and performance on the target hardware. The current prototype uses its own fixed-aspect scaling, not Unity's Canvas Scaler.

References: [Unity Sprite Editor](https://docs.unity3d.com/6000.0/Documentation/Manual/com.unity.2d.sprite.html), [Unity Canvas scaling](https://docs.unity3d.com/2018.3/Documentation/Manual/script-CanvasScaler.html), [Unity Sprite Atlas settings](https://docs.unity3d.com/Manual/class-SpriteAtlas.html).
