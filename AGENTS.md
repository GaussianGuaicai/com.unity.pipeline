# Repository Guidelines

## Package Structure

`Runtime/` contains the player-safe HTTP server, command contracts, and hot-reload runtime. `Editor/` contains Unity Editor automation commands and server startup. `CodeGen/` provides the hot-reload IL post-processor; `Documentation~/` contains UPM documentation. Registry archives omit `Tests/Editor/` and `Tests/Runtime/`; do not report those tests as run when absent.

Key assemblies are `Runtime/Unity.Pipeline.asmdef`, `Editor/Unity.Pipeline.Editor.asmdef`, and `CodeGen/Unity.Pipeline.CodeGen.asmdef`. Keep public command names and JSON response fields backward compatible.

## Compatibility Contracts

The package supports Unity 2022.3 LTS and newer. Keep Unity 6 APIs behind the existing `UNITY_6000_x_OR_NEWER` branches and preserve their 2022.3 fallbacks in `Runtime/Common/PipelineUtils.cs`. Hot reload remains Mono-only; do not represent it as IL2CPP-compatible.

The Input System is optional. Runtime input commands must continue returning a structured unavailable result when `ENABLE_INPUT_SYSTEM` is absent. Input System-specific tests live in `Tests/Editor/InputSystem/` and are activated by the `PIPELINE_INPUT_SYSTEM` version define; do not add unconditional `Unity.InputSystem` references to core assemblies.

After upstream syncs, retain the Unity 2022.3 minimum in `package.json` and serializedVersion 2 platform-list metadata for bundled compiler DLLs. Editor analytics and console APIs need older-version adapters; verify a live `script eval` as well as compilation because missing plugin imports can break both.

## Development and Testing

For a closed project, run a compile-only compatibility check with Unity 2022.3:

```powershell
& 'C:\Program Files\Unity\Hub\Editor\2022.3.62f1\Editor\Unity.exe' -batchmode -nographics -quit -projectPath 'F:\Workspaces\Test Project 2022' -logFile 'F:\Workspaces\Test Project 2022\Logs\pipeline-validation.log'
```

For open projects, use live `script recompile` and `script recompile_status`. A reachable server can run stale assemblies after failed compilation; verify `compilationFailed` is false and execute `script eval`. Before reloads, check queued commands, retained jobs, waits, tests, and dialogs; do not interrupt unconfirmed work. NUnit upgrades can leave stale `net35` import paths; verify assembly loading after refresh/restart.

Use Unity Test Framework 1.3.9+ for `async Task` tests when available. Name tests `Operation_Condition_ExpectedResult`; keep command tests isolated with `PipelineTestServer`. Runtime test assemblies must remain PlayMode/Player-compatible with explicit NUnit and Newtonsoft references.

## Style and Contributions

Follow adjacent C#: four-space indentation, Allman braces, PascalCase types/methods, and `m_`/`s_` field prefixes. No standalone formatter is configured. Match commit history (`fix:`, `chore:`, `docs:`). PRs should describe compatibility impact, link issues, and report the Editor version and validation; include screenshots for UI changes.

## Instruction Maintenance

Maintain an `AGENTS.md` at every actively changed directory level, recording purpose, entry files, and contracts. Keep updates concise and based on observed friction. Upstream syncs must preserve these guides and local compatibility adapters.