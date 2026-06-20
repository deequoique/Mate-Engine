# Mate Engine Module Map and Refactor Discussion

This document is a working map for discussing the Mate Engine refactor. It is based on the current project documents, folder layout, package manifest, and a first pass over the main runtime scripts.

## Current Product Shape

Mate Engine is a Unity desktop pet application. The core product is a transparent desktop avatar that can load VRM or `.me` models, react to user input and desktop state, dance to audio, sit on windows or the taskbar, show menus, load mods, and optionally expose remote control and AI/chat features.

The current README explains the user-facing product and setup flow, but it does not define internal module boundaries. Most runtime code is organized by Unity asset folders rather than by stable architecture layers.

## Top-Level Project Areas

| Area | Main path | Current role |
| --- | --- | --- |
| Core runtime scripts | `Assets/MATE ENGINE - Scripts` | Main gameplay/application logic: avatar control, model loading, settings, UI handlers, platform APIs, utility behaviours. |
| Scenes | `Assets/MATE ENGINE - Scenes` | Main executable scene, animation/test scenes, screenshot/update scenes, and post-processing profiles. |
| Avatar assets | `Assets/MATE ENGINE - Avatar` | Default/current avatar VRM, prefab, meshes, materials, textures, blendshapes. This area currently has many local asset changes. |
| Animations | `Assets/MATE ENGINE - Animations` | Animator controllers, clips, idle/dance/interaction animation data. |
| Custom dance player | `Assets/MATE ENGINE - Custom Dance Player` plus runtime class in `AvatarHandlers/AvatarDancePlayer.cs` | Loads dance clips/audio from StreamingAssets and mod folders, builds dance UI, syncs dances between multiple avatars. |
| Settings and menu UI | `Assets/MATE ENGINE - Scripts/Settings` | Persistent settings, keybinds, settings panels, radial/menu blocking state, allowed apps, FPS, localization UI, audio/menu handling. |
| Remote control | `Assets/PetRemote` | Socket.IO polling bridge for external pet control: commands, voice playback, expression, motion list, relocation. |
| Mod SDK and export tools | `Assets/MATE ENGINE - Mod SDK`, `Assets/Editor`, `Assets/MATE ENGINE - Tools/Editor` | Editor windows and runtime components for exporting/importing avatars, mods, and dance packages. |
| Platform APIs | `Assets/MATE ENGINE - Scripts/APIs`, `Assets/MATE ENGINE - System Tray`, `Assets/Scripts/Steamworks.NET` | Steam, Steam Workshop, Discord Rich Presence, Windows APIs, system tray, topmost/desktop window behavior. |
| AI and LLM | `Assets/LLMUnity`, AI-related scripts under `AvatarHandlers` and `Tools` | Third-party LLMUnity runtime plus Mate Engine binders for prompt/personality, bubbles, markdown, history deletion. |
| Shaders and render dependencies | `Assets/MATE ENGINE - Shaders`, `Assets/MATE ENGINE - Packages`, `Assets/Packages` | Third-party shader packages, VRM/UniGLTF dependencies, NuGet-style DLL dependencies. |
| Streaming assets | `Assets/StreamingAssets` | User-facing runtime content such as custom dances and voice clips. |

## Runtime Modules

### 1. Avatar Loading and Avatar Library

Main files:

- `Assets/MATE ENGINE - Scripts/VRMLoader/VRMLoader.cs`
- `Assets/MATE ENGINE - Scripts/VRMLoader/AvatarLibraryMenu.cs`
- `Assets/MATE ENGINE - Scripts/VRMLoader/LaunchMateEngineInstance.cs`

Responsibilities:

- Load the startup avatar from saved settings, random avatar selection, DLC references, `.vrm`, `.me`, or prefab-style references.
- Import VRM 0.x/1.0 models through VRM and UniVRM/UniGLTF APIs.
- Finalize loaded models by attaching required Mate Engine runtime components.
- Save the selected model path into `SaveLoadHandler`.
- Notify `PetRemoteBootstrap` after avatar changes so remote bindings can refresh.
- Launch multiple Mate Engine instances with separate save files/data directories.

Current concerns:

- `VRMLoader` performs file selection, persistence, VRM import, asset bundle loading, model finalization, and remote notification in one MonoBehaviour.
- Many downstream systems locate the active avatar via scene search instead of a shared avatar lifecycle service.
- Avatar load completion is not currently represented as a formal event contract for all systems.

### 2. Avatar Behavior and Interaction

Main files:

- `Assets/MATE ENGINE - Scripts/AvatarHandlers/AvatarAnimatorController.cs`
- `Assets/MATE ENGINE - Scripts/AvatarHandlers/AvatarWindowHandler.cs`
- `Assets/MATE ENGINE - Scripts/AvatarHandlers/AvatarTaskbarController.cs`
- `Assets/MATE ENGINE - Scripts/AvatarHandlers/AvatarMouseTracking.cs`
- `Assets/MATE ENGINE - Scripts/AvatarHandlers/HandHolder.cs`
- `Assets/MATE ENGINE - Scripts/AvatarHandlers/AvatarGravityController.cs`
- `Assets/MATE ENGINE - Scripts/AvatarHandlers/AvatarSleepController.cs`
- `Assets/MATE ENGINE - Scripts/AvatarHandlers/AvatarHideHandler.cs`
- `Assets/MATE ENGINE - Scripts/AvatarHandlers/AvatarSwayController.cs`
- `Assets/MATE ENGINE - Scripts/AvatarHandlers/AvatarLocomotionController.cs`

Responsibilities:

- Drive animator state for idle, drag, dance, gender animation mode, and audio-triggered dancing.
- Track mouse/head/eye/spine/hand behaviors.
- Support desktop-specific interactions such as window sitting, taskbar sitting, topmost mode, occluders, and relocation.
- Apply gravity, sleep, hide/show, sway, locomotion, IK, and other per-avatar behavior.

Current concerns:

- Input, animation state, desktop window probing, and settings checks are distributed across many MonoBehaviours.
- Several systems directly read `SaveLoadHandler.Instance.data` or static menu blockers.
- Windows-specific code is mixed into avatar behaviors via compile guards, making cross-platform behavior harder to reason about.

### 3. Expressions, Blendshapes, and Reactions

Main files:

- `Assets/MATE ENGINE - Scripts/AvatarHandlers/UniversalBlendshapes.cs`
- `Assets/MATE ENGINE - Scripts/BlendshapeManager/BlendshapeManager.cs`
- `Assets/MATE ENGINE - Scripts/BlendshapeManager/BlendshapeUIBlock.cs`
- `Assets/MATE ENGINE - Scripts/AvatarHandlers/PetVoiceReactionHandler.cs`
- `Assets/MATE ENGINE - Scripts/AvatarHandlers/AvatarRandomMessages.cs`
- `Assets/MATE ENGINE - Scripts/AvatarHandlers/AvatarBubbleHandler.cs`

Responsibilities:

- Normalize expression and mouth shape control across avatars.
- Provide UI for blendshape editing.
- React to voice/audio and movement.
- Show random/event-based messages and speech bubbles.

Current concerns:

- Expression control is both user-facing and protocol-facing now that PetRemote calls into it.
- A dedicated expression service/interface would let remote control, AI, voice reaction, and UI share the same entry point.

### 4. Dance and Motion

Main files:

- `Assets/MATE ENGINE - Scripts/AvatarHandlers/AvatarDancePlayer.cs`
- `Assets/MATE ENGINE - Scripts/AvatarHandlers/AvatarDancePlayerTools.cs`
- `Assets/MATE ENGINE - Scripts/AvatarHandlers/AvatarDancePlayerUtils.cs`
- `Assets/MATE ENGINE - Scripts/AvatarHandlers/AvatarDanceSync.cs`
- `Assets/MATE ENGINE - Scripts/AvatarHandlers/AvatarSyncDanceTools.cs`
- `Assets/MATE ENGINE - Scripts/AvatarHandlers/AvatarDanceSafetyZone.cs`
- `Assets/MATE ENGINE - Scripts/AvatarHandlers/AvatarDanceShapeConverter.cs`
- `Assets/MATE ENGINE - Scripts/Tools/MEDanceModCreator.cs`

Responsibilities:

- Discover custom dance packages from `StreamingAssets/CustomDances` and persistent mod folders.
- Load dance animation/audio from plain assets or `.me` packages.
- Replace placeholder clips in animator override controllers.
- Manage dance UI and playback state.
- Sync dance playback between multiple avatar instances through a file-based bus.
- Expose remote-friendly motion listing and play-by-name entry points.

Current concerns:

- The dance handler owns discovery, loading, UI, playback, sync, metadata, and remote API surface.
- This is a good candidate for splitting into library/discovery, playback controller, UI adapter, and sync adapter.

### 5. Settings, Persistence, and Menus

Main files:

- `Assets/MATE ENGINE - Scripts/Settings/SaveLoadHandler.cs`
- `Assets/MATE ENGINE - Scripts/Settings/MenuActions.cs`
- `Assets/MATE ENGINE - Scripts/Settings/SettingsMenu/*`
- `Assets/MATE ENGINE - Scripts/Settings/KeyBindHandler.cs`
- `Assets/MATE ENGINE - Scripts/Settings/IgnoredAppsManager.cs`
- `Assets/MATE ENGINE - Scripts/Settings/FPSLimiter.cs`
- `Assets/MATE ENGINE - Scripts/Settings/LanguageDropdownHandler.cs`

Responsibilities:

- Store user settings in JSON under `Application.persistentDataPath`.
- Support separate settings files/data directories for multi-instance launch.
- Bind settings UI controls to persisted values.
- Apply settings to current/all avatars.
- Track whether menus block movement, hand tracking, reactions, or chibi mode.
- Manage keybinds, FPS limits, allowed audio apps, localization dropdowns, and tutorial/menu behavior.

Current concerns:

- `SaveLoadHandler.SettingsData` is a large cross-module state object.
- Many modules depend directly on `SaveLoadHandler.Instance`.
- `MenuActions` provides global static blockers based on active UI, which makes hidden dependencies easy to introduce.
- `AvatarSettingsMenu.cs` appears to contain a large commented legacy implementation while the newer `SettingsHandler*` classes carry active responsibilities.

### 6. Modding, Workshop, and Content Packages

Main files:

- `Assets/MATE ENGINE - Scripts/Settings/MEModLoader.cs`
- `Assets/MATE ENGINE - Scripts/Settings/MEModHandler.cs`
- `Assets/MATE ENGINE - Scripts/APIs/SteamWorkshopHandler.cs`
- `Assets/MATE ENGINE - Scripts/APIs/SteamWorkshopAutoLoader.cs`
- `Assets/MATE ENGINE - Mod SDK/*`
- `Assets/Editor/ModExporterWindow.cs`
- `Assets/Editor/MEModelExporter.cs`
- `Assets/Editor/MESDK.cs`

Responsibilities:

- Load and apply `.me` mods and avatar packages.
- Export models/mods from editor workflows.
- Upload avatars and mods to Steam Workshop.
- Provide runtime SDK components such as clothes handlers, manipulators, receivers, and removers.

Current concerns:

- Runtime mod loading, editor export, and Steam upload share package concepts but appear spread across separate scripts.
- Package metadata should become a shared model rather than being inferred independently by each flow.

### 7. Platform Integration

Main files:

- `Assets/MATE ENGINE - Scripts/APIs/WinApi.cs`
- `Assets/MATE ENGINE - Scripts/APIs/DwmApi.cs`
- `Assets/MATE ENGINE - Scripts/APIs/DiscordPresence.cs`
- `Assets/MATE ENGINE - Scripts/APIs/SteamDRM.cs`
- `Assets/MATE ENGINE - Scripts/APIs/SteamVersionObjects.cs`
- `Assets/MATE ENGINE - System Tray/*`
- `Assets/Scripts/Steamworks.NET/SteamManager.cs`

Responsibilities:

- Integrate Windows window APIs, topmost behavior, DWM, system tray, and taskbar behavior.
- Integrate Steam runtime, DRM/version-gated objects, Steam Workshop, and Discord Rich Presence.

Current concerns:

- Platform APIs are called directly from feature scripts.
- It would be useful to define platform service interfaces so desktop/avatar logic does not need to know implementation details.

### 8. AI, Chat, and Text

Main files:

- `Assets/LLMUnity/*`
- `Assets/MATE ENGINE - Scripts/AvatarHandlers/AISystemPromptBinder.cs`
- `Assets/MATE ENGINE - Scripts/Tools/MarkdownTextAutoConverter.cs`
- `Assets/MATE ENGINE - Scripts/Tools/DeleteAIHistory.cs`

Responsibilities:

- Provide local LLM runtime through LLMUnity.
- Bind avatar/system prompt context.
- Convert markdown into UI text and handle chat/history utility actions.

Current concerns:

- LLMUnity is a third-party dependency and should remain isolated.
- Mate Engine AI integration should be kept behind a narrow adapter so it can be enabled, disabled, or replaced without affecting avatar core.

### 9. Remote Control

Main files:

- `Assets/PetRemote/Scripts/RemoteManager.cs`
- `Assets/PetRemote/Scripts/SocketIoPollingClient.cs`
- `Assets/PetRemote/Scripts/CommandDispatcher.cs`
- `Assets/PetRemote/Scripts/VoicePlayer.cs`
- `Assets/PetRemote/Scripts/VoiceLibrary.cs`
- `Assets/PetRemote/Scripts/MotionLibrary.cs`
- `Assets/PetRemote/Scripts/PetRemoteBootstrap.cs`
- `Assets/PetRemote/Scripts/RemoteCommandModels.cs`

Responsibilities:

- Connect to an external server with Socket.IO polling.
- Join a remote room as the pet.
- Dispatch remote commands for expression, animation, audio/TTS playback, and relocation.
- List available voices and motions.
- Rebind avatar references after model changes.

Current concerns:

- The polling client is intentionally minimal and protocol-specific.
- The upper-level remote module is already relatively well separated; future refactor should preserve that boundary.
- The dispatcher currently has to find Mate Engine components directly. A stable avatar capability interface would reduce this coupling.

### 10. Utilities and UI Helpers

Main files:

- `Assets/MATE ENGINE - Scripts/Tools/*`
- `Assets/MATE ENGINE - Scripts/Tasty Pie Menu/*`
- `Assets/MATE ENGINE - Scripts/ImageSizeFixer.cs`

Responsibilities:

- Theme UI, apply colors, tooltips, scrolling, screenshots, startup registration, memory trimming, GC, buttons, text fixes, value-changing profiles, and pie menu UI.

Current concerns:

- Some scripts are reusable utilities, while others are feature-specific glue.
- Refactor should separate general utilities from product features to reduce the "Tools" catch-all folder.

## Third-Party and Vendor Areas

These should usually be treated as external dependencies and avoided during refactor unless there is a concrete integration bug:

- `Assets/LLMUnity`
- `Assets/MATE ENGINE - Packages`
- `Assets/Packages`
- `Assets/MATE ENGINE - Shaders`
- `Assets/DiscordRPC`
- `Assets/DynamicBone`
- `Assets/uWindowCapture`
- `Assets/UMotionEditor`, `Assets/UMotionExamples`, `UMotionData`

## Main Coupling Points

The current project works largely through Unity scene references, singletons, static methods, and `FindFirstObjectByType` scans.

Important coupling points:

- `SaveLoadHandler.Instance.data` is read by many unrelated modules.
- Active avatar discovery is usually scene-search based.
- Menu state is exposed through static methods on `MenuActions`.
- Platform APIs are called directly from avatar/menu/workshop features.
- Model loading triggers partial rebinding for remote control, but not a broader lifecycle event.
- Dance playback mixes data discovery, UI, playback, sync, and remote API.
- Editor tooling and runtime package concepts are related but not centralized.

## Suggested Refactor Direction

The safest path is not to reorganize folders first. The first step should be to introduce small stable seams around the highest-churn responsibilities, then move code behind those seams gradually.

Recommended target boundaries:

| Boundary | Purpose |
| --- | --- |
| Avatar lifecycle | One place owns current avatar loaded/unloaded/rebound events and active avatar references. |
| Settings service | Wrap `SaveLoadHandler` behind typed access/apply methods before splitting settings by domain. |
| Avatar capabilities | Interfaces for expressions, motion playback, relocation, voice/mouth control, and model stats. |
| Platform services | Abstract Windows, Steam, Discord, tray, and Workshop operations away from gameplay scripts. |
| Content package model | Shared metadata and package IO for `.me` avatars, mods, dance packs, and workshop upload. |
| Dance domain | Split dance library, player, sync, and UI adapter. |
| Remote adapter | Keep PetRemote as a protocol adapter that calls avatar capabilities instead of scene components. |

## Proposed Refactor Phases

### Phase 0: Baseline and Safety

- Decide supported target platforms for the refactor: Windows-only, Windows-first with Linux support, or true cross-platform.
- Add or document a manual smoke test checklist for the main scene.
- Identify which current local asset changes are intentional before moving or renaming assets.
- Avoid third-party package churn.

### Phase 1: Documentation and Ownership Map

- Keep this document updated while reading modules.
- Add a short `docs/runtime-flows.md` for startup, avatar load, settings apply, dance playback, remote command, and mod load flows.
- Add a dependency map for the most central classes: `VRMLoader`, `SaveLoadHandler`, `AvatarAnimatorController`, `AvatarDanceHandler`, `SteamWorkshopHandler`, `RemoteManager`.

### Phase 2: Avatar Lifecycle Service

- Introduce an `AvatarContext` or `AvatarLifecycle` component.
- Emit events for avatar loaded, avatar unloading, and avatar rebound.
- Move repeated active-avatar lookup into this service.
- Update PetRemote, settings apply, blendshape manager, dance player, and menus to use this service gradually.

### Phase 3: Settings Boundary

- Keep `settings.json` compatible.
- Add typed setting accessors/apply methods around `SaveLoadHandler`.
- Split setting application by domain: graphics, audio, avatar, interaction, platform, AI, mods.
- Remove direct writes from UI handlers where possible; UI should call domain setting actions.

### Phase 4: Dance Module Split

- Extract dance discovery/loading into a library class.
- Extract playback state into a controller.
- Keep UI binding in a separate adapter.
- Keep file sync as an optional adapter.
- Preserve existing remote methods during migration.

### Phase 5: Platform and Content Services

- Wrap Win32/window APIs in a desktop window service.
- Wrap Steam Workshop upload/download behind a workshop service.
- Unify `.me` package metadata handling for mod load, dance export, model export, and upload.

### Phase 6: Folder and Assembly Cleanup

- Only after interfaces are stable, reorganize folders and consider Unity assembly definitions.
- Separate first-party runtime, first-party editor, third-party vendor code, samples, and generated/export temp folders.
- Remove or archive dead commented code such as legacy menu implementations after confirming no scene references need it.

## Open Questions for Planning

1. What is the primary refactor goal: maintainability, adding new remote features, Linux support, performance, modding stability, or Steam release readiness?
2. Which platform is the release target right now: Windows only, Linux port, or both?
3. Should PetRemote become a first-class product feature or remain an integration layer?
4. Should `.me` be treated as the central content format for avatars, mods, and dances?
5. Are the current uncommitted avatar asset changes intentional and part of the new baseline?
6. Do we want to preserve scene/prefab references exactly during early phases, or are prefab migrations acceptable?

## Immediate Recommendation

Start with Phase 1 and Phase 2. The biggest structural payoff is to make "the current avatar" and "avatar capabilities" explicit. That gives remote control, settings, dance, blendshapes, and UI a shared integration point without forcing a risky folder-wide rewrite.
