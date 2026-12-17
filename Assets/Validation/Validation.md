# Validation — Interior Refresh V3

- PASS: Unity 6000.3.23f1 Runtime and Editor compiled using the installed Unity, URP, TMP, uGUI, Input System assemblies and the existing gallery interaction runtime. Both ENABLE_INPUT_SYSTEM and ENABLE_LEGACY_INPUT_MANAGER, warnings treated as errors.
- PASS: 119 entrance-visibility and visit-persistence assertions using the production visibility policy and VisitLedger.
- PASS: Read-only analysis of the current scene's serialized exhibit anchors: eight distinct themed stations fit the checked display regions, door exclusion zones, and supplemental-frame clearances.
- PASS: Existing source .meta GUIDs match the installed project. New script GUIDs are unique. The archive is read back and every file hash is checked.
- Source review: the new installer opens/saves only Assets/Scene/mungahye.unity; it creates a backup before mutation. It preserves target images/pages and visit records using a before/after guard. Original frames restore only materials and mesh local scale, without changing position/rotation. Existing speed is not multiplied again.
- Source review: the former physical-frame illustration replacement method was removed. The former two-scene menu is hidden. Outside scene geometry, materials and lighting are not touched by the new installer; its visit overlay hides via the shared runtime visibility policy.

Not executed: the installer in the user's Unity editor, Play-mode interaction end-to-end, rendered brightness/composition checks, shader/GPU tests, or performance measurement. This deliverable is a source overlay for the user to install.
