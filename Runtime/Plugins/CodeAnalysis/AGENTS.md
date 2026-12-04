# Bundled Compiler Dependencies

`UnityPipeline.Microsoft.CodeAnalysis*.dll` and renamed metadata/Unsafe DLLs support compilation and the IL interpreter. Preserve DLL GUIDs and runtime define constraints. Keep PluginImporter metadata in serializedVersion 2 platform-list format so Unity 2022.3 imports them; newer Editors also accept it. Verify all five imports and live `script eval` after upstream syncs.
