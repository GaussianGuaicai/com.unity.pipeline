# Editor Integration

This directory owns commands, startup, settings, and analytics. `EditorPipelineStartup.cs` starts the server; `PipelineAnalytics.cs` reports usage. Keep Unity 6 APIs version-gated and use the legacy analytics adapter on Unity 2022.3. Preserve command names, payload fields, user settings, and guarded lifecycle attributes from upstream syncs. After compilation, verify the live server loaded new assemblies rather than merely responding from its old domain.
