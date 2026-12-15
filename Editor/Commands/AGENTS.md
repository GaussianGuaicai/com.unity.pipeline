# Editor Commands

Subdirectories implement grouped authoring and inspection commands; `RecompileCommand.cs` refreshes sources and publishes compile status across reloads. Preserve command names, JSON fields, authoring-root checks, confirmation, dry-run behavior, and Undo where supported. Keep newer Unity API calls behind version defines. Check pending work before triggering compilation.
