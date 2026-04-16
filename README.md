# Bare.Infrastructure.UI

Interactive console UI components — menus, pagers, screen composition, and file/directory pickers for the Bare ecosystem.

## Status

Early-stage library. Public, usable, but the API surface may evolve as new interactive components are added.

## Purpose

Provides ready-to-use interactive components for console applications: numbered selection menus, paginated lists, structured screen rendering (header / body / footer), and an interactive directory/file picker. All components are built on the Primitive UI abstractions and the Infrastructure Controls rendering layer.

## What is inside

### Screen composition

| Type | Kind | Description |
|---|---|---|
| `ITextScreen` | interface | Declares `ShouldClearBeforeRender` and `Build()` → `TextScreenModel`. The contract for any screen that can be rendered. |
| `TextScreenModel` | sealed class | Simple data structure: `Header`, `BodyLines`, `FooterLines`. |
| `ScreenComposer` | static class | Renders an `ITextScreen` to an `IUiOutput` — writes header at row 0, body from row 2, footer after a blank row. |

### Interactive components

| Type | Kind | Description |
|---|---|---|
| `SelectionMenu` | sealed class | Numbered menu: renders options, reads a selection (line input or single key). Returns a zero-based index or `-1` on cancel/invalid input. |
| `MenuDigitParser` | static class | Maps a digit character to a selection index within a given range. Handles escape as a special case. |
| `Pager<T>` | sealed class | Paginates an `IReadOnlyList<T>` with `PageSize`, `Next()`, `Previous()`, `GoTo()`, and `MapSelectionToIndex()` for mapping a page-relative selection to a global index. |

### Path picker

| Type | Kind | Description |
|---|---|---|
| `PathPicker` | static class | Full interactive directory/file browser. Supports arrow-key navigation, drive listing (Windows), directory traversal, file name prompt, and cancellation. Accepts `PathPickerOptions` for configuration. |
| `PathPickerMode` | enum | `Directory` or `File` — controls what the picker allows selecting. |
| `PathPickerOptions` | class | Configuration: title, initial path, mode, default file name, validation callback, cancellation token. |
| `PathPickerResult` | class | Result: `Accepted`, `Canceled`, `Path`, `ErrorMessage`. |
| `PathPickerProgressInfo` | class | Progress reporting for directory listing operations. |
| `PathPickerRefreshThrottle` | class | Throttles progress display updates during long directory listings. |

### Identity

| Type | Kind | Description |
|---|---|---|
| `InfrastructureUiIdentity` | static class | Assembly identity constant (`Name = "Bare.Infrastructure.UI"`) |

No external NuGet dependencies. References `Bare.Primitive.UI` and `Bare.Infrastructure.Controls`. Targets .NET 8+ (or .NET 10 when available).

## Design goals

- **Primitive-based**: every component depends on `IUiInput` / `IUiOutput` / `IUiKeyInput`, never on `System.Console` directly. This allows testing with scripted input and in-memory output.
- **Single-pass render**: interactive components use `TextSurface` from `Bare.Infrastructure.Controls` to compose the screen buffer-first, then flush to output.
- **Graceful degradation**: if the output surface has zero width or height, components return failure codes (`-1`, `Canceled`) rather than throwing.

## Relationship to other Bare repositories

```
Bare.Primitive.Kernel
  └─ Bare.Primitive.UI
       └─ Bare.Infrastructure.Controls
            └─ Bare.Infrastructure.UI   ← you are here
```

`Bare.Infrastructure.UI` is the highest layer in the Bare console UI stack. It depends on both `Bare.Primitive.UI` (I/O contracts and utilities) and `Bare.Infrastructure.Controls` (surface rendering primitives). Application-level code references this library for interactive console flows.

## What it does not try to do

- Define low-level I/O contracts — those belong in `Bare.Primitive.UI`.
- Provide buffer-based surface rendering — that belongs in `Bare.Infrastructure.Controls`.
- Implement application-specific screens or workflows. It provides general-purpose building blocks.
- Handle TUI frameworks, color themes, or window systems beyond simple character-grid layouts.

## Build / development notes

```sh
dotnet build Bare.Infrastructure.UI.slnx
dotnet test Bare.Infrastructure.UI.slnx
```

No special build flags or external tooling required.

## License

AGPL-3.0