---
title: "2026-11-12 — Rural Kampung Environment"
type: journal
status: living
updated: 2026-11-12
---

# Rural Kampung Environment

## Direction and ownership

The creator requested a rural Indonesian map and explicitly asked for Astra. The root agent operated Unity and authored terrain, paddies, utilities, materials, integration and verification. Two Astra agents separately authored vegetation and building decoration. Building author also reviewed signage and mesh winding. Existing M01, family agenda, checkpoint and HUD changes in the dirty checkout were preserved.

[ADR-0007](../decisions/ADR-0007-rural-kampung-map.md) records the accepted rural direction. The West Java foothill interpretation remains prototype art. Palette: muted rice/leaf greens, terracotta tile, limewashed plaster, weathered timber, teal signs, warm light and hazy green hills. No dependency or player build was added.

## Implementation

- [KampungScenerySetup](../../Assets/Editor/KampungScenerySetup.cs) generates the authored assets under `Assets/Housing/Foothill/Rural`. Menu: **Bapak Simulator → Art → Recreate Rural Kampung**. Both the title and Kampung scenes use one `rural-kampung.prefab`. Regeneration preserves mesh GUIDs and replaces only this prefab's scene instances.
- [KampungMesh](../../Assets/Editor/KampungMesh.cs), [KampungBuildings](../../Assets/Editor/KampungBuildings.cs) and [KampungVegetation](../../Assets/Editor/KampungVegetation.cs) contain Editor-only construction. No runtime generation, service, scene search or gameplay identifier was added.
- Existing building masses now have tile/corrugated roofs, frames, facade panels and awnings. Nine irrigated plots, palms, banana gardens, bamboo, boundary trees, drains, fences, utility wires and a foothill horizon dress the existing layout. The surrounding ground has matching collision. Decorative plants and fences are non-solid.
- [WorldSignText](../../Assets/Housing/Foothill/WorldSignText.shader) fixes world labels drawing through buildings. Shop labels have smaller type and physical signboards. This does not change the uGUI HUD.
- Existing approved house FBXs, gameplay colliders, pickup stops, transport routes and navigation data remain unchanged. The extended farmland is scenery without additional destinations or NPC routing. Building facade doors do not establish new interiors.

## Evidence

Unity target: `C:/Deadbeat-Dad-Simulator`, Editor **6000.6.8f1**. No user Editor was open before the batch operations. Before-scene and navigation backups are in `Logs/kampung-before-rural-2026-11-12`.

- Final authoring/import and [KampungSceneryCheck](../../Assets/Editor/KampungSceneryCheck.cs) passed in `Logs/kampung-rural-verified.log`. Both scenes have exactly one shared prefab with 319,201 authored vertices, valid meshes/materials and farmland collision. The saved navigation connects the central lane to school, warung, factory, pond, shops and the home approach.
- `node tools/check-fbx.mjs` passed both existing FBXs and found zero same-facing mesh overlaps.
- Baseline comparison preserved all **451** original Kampung and **39** title collider/MonoBehaviour records byte-for-byte. The navigation asset SHA256 matches its backup. This compares against the dirty scene immediately before the environment work, not Git HEAD.
- `MilestoneEconomyCheck.Run` passed in Unity Play Mode through the title/startup path: bed save, pause exit, Continue, pickup pause, activity recap, next-day arrears, difficulty recovery, debug controls, save isolation and day-five fixture. Log: `Logs/kampung-rural-gameplay.log`.
- Source/document diff checks passed. Unity scene whitespace checked with end-of-line whitespace ignored.
- One initial native Unity startup crash happened before authoring. The rerun with `-force-d3d11 -job-worker-count 4` succeeded. Licensing handshake and shutdown diagnostics appear in batch logs; they are not an error-free-console claim. Final runs contain no C# or shader compile errors.

## Visual check and limits

Inspected the actual rendered overview, street, rice-field and storefront images in `Logs/kampung-rural/after-*.png`. The first pass exposed intersecting signs and labels drawing through walls. A second pass added depth-tested text, moved the warung sign above its awning, and sized storefront boards. A validation failure also caught duplicate prefab instances on regeneration; replacement now identifies the prefab asset rather than its display name. Regeneration and validation then passed.

Scoped environment scores, before → after:

- Palette discipline: 2/5 → 3/5 — authored earth, foliage, roof and sign colors; no default materials in the new scenery.
- Style uniformity: 1/5 → 3/5 — consistent simple facades, foliage and textured surfaces across the environment.
- Lighting depth: 2/5 → 3/5 — warm sun, readable shadow sides and layered horizon haze.
- Character silhouette, UI intentionality and gameplay feedback: outside this environment pass. Characters retain their existing capsule presentation.

Skills used: Craft Game Floors (art-direction, scene-lighting, placeholder-assets, visual-scorecard) and AI Navigation. Engine references included [render requests](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/rendering/renderpipeline/submitrenderrequest), [fog color](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/rendersettings/fogcolor), and [NavMeshSurface](https://docs.unity3d.com/Packages/com.unity.ai.navigation@2.0/manual/NavMeshSurface.html). The existing project day/night system remains authoritative during play.

Next check belongs to the creator: open the title scene and walk/drive the village, including field edges and the pond bank. Physical input, a continuous moving-camera inspection, Android performance and device acceptance were not verified. Captures are Editor scene renders; the automated Play Mode test verifies gameplay wiring separately. No Windows/Android player was built.
