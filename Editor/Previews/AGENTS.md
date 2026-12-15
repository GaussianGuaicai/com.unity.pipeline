# Editor Previews

This directory owns 2D preview rendering (`Preview2DRenderer.cs`, `Preview2DArtifactImporter.cs`) and Scene Preview (`ScenePreview/`). Keep Unity 6 `BuildProfile`-based Scene Preview code gated behind `UNITY_6000_0_OR_NEWER` so Unity 2022.3 compiles cleanly.
