# Settings panel delivery

`Settings-Approved-Concept.png` is the approved visual concept, generated for design review. It is not a Unity screenshot or a ready-to-use panel prefab. The ten individual art components have not been generated or wired to game settings/leave-match behavior.

Use `COMPONENT_EXPORT_PROMPT.txt` with the concept as the visual reference to produce the individual transparent assets. Do not bake text into those images. Add the four labels (`SETTINGS`, `BGM`, `SFX`, `LEAVE MATCH`) using TextMeshPro and the shared Baloo 2 ExtraBold font in `Assets/_TrollArena/Assets/MatchHistoryUI/Baloo2-MatchUI.asset`.

Ten unique image assets: panel, title frame, close button, music icon, speaker icon, slider track, slider fill, slider handle, leave-match background, exit icon. Reuse the same slider track/fill/handle for both volume sliders.

The history/details/result UI changes in this branch are separate from this proposed Settings panel. No Settings or Leave Match behavior is added by this delivery.
