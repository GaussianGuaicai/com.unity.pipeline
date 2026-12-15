# Editor Console

`EditorConsoleEntries.cs` adapts the internal log store; `EditorConsoleGroundTruth.cs` publishes snapshots during compilation. Keep reflection failures nonfatal and logged, with independent entry/count availability and update-driven sampling even without an open Console window. Unity 2022.3 reads counts through LogEntries; ConsoleWindowUtility events and count APIs require Unity 6 guards.
