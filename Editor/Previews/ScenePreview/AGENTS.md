# Scene Preview

Scene Preview builds `.ca` content archives (`PreviewSceneArtifactImporter.cs`, `ScenePreviewEngine.cs`, `ScenePreviewSettings.cs`, `PreviewBuildCheck.cs`, `PreviewSceneUsage.cs`, `PreviewBuildProfileSetup.cs`, `PreviewLinkXml.cs`, `PreviewProducer.cs`) against Unity 6 `UnityEditor.Build.Profile.BuildProfile`. Keep all `BuildProfile`-dependent files gated behind `UNITY_6000_0_OR_NEWER`; keep `ScenePreviewSettingsAsset.cs` unguarded so its `ScriptableObject` GUID remains valid across versions.
