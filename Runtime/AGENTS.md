# Runtime Infrastructure

`Unity.Pipeline.asmdef` owns the player-safe server and compilation services; `Common/PipelineUtils.cs` centralizes version adapters. Preserve Unity 2022.3 fallbacks, public command contracts, optional Input System availability results, and Mono-only method reload. `Plugins/CodeAnalysis/` supplies renamed compiler dependencies shared with the IL interpreter; validate their import settings as well as C# compilation.
