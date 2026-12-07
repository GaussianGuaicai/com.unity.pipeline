# Editor Testing

`PipelineTestRunner.cs` orchestrates EditMode and PlayMode test runs, domain-reload recovery, and cancellation. Keep `TestRunnerApi.CancelTestRun` and `TestRunnerApi.UnregisterTestCallback` behind reflection fallbacks so Test Framework < 1.4 (including 1.3.9 on Unity 2022.3) compiles and unregisters callbacks via a temporary `TestRunnerApi` instance.
