---
uid: connect-to-unity
---
# Connect to Unity from the command line

Connect the unity CLI to an open Unity Editor or a running development Player, so you can run Pipeline commands against it.

## Prerequisites

- An installed `unity` CLI. For more information, refer to [Unity Pipeline package](https://docs.unity.com/en-us/unity-cli/unity-pipeline/unity-pipeline-package).
- To connect to the Editor: a project open in the Unity Editor, with the Pipeline server running. The server starts with the Editor by default. To start it manually, refer to [Manage the Editor server](#manage-the-editor-server).

## Connect to the Editor

The CLI can find the Editor automatically from your project folder, or you can point it at a specific project.

### Connect from your project folder

To connect to a running Editor, run `unity command` from inside your Unity project folder with no group or command name.

```bash
# Auto-discover a Unity instance from the current directory and list its command groups
unity command
```

The CLI finds the running Editor and lists its command groups.

### Connect to a specific project

If you're not in the project folder, or you have more than one project open, use `--project-path` to specify the project:

```bash
# Connect to a specific project
unity command --project-path /path/to/your/unity/project
```

The CLI finds the running Editor and lists its command groups.

## Connect to a running development Player

The runtime server runs in a development Player build with the Pipeline server enabled. To build one, refer to [Run Pipeline in a development build](run-in-development-build.md).

To connect to a running development Player, add one of these options to `unity command`:

- `--runtime`: connect by the Player's process name, for example, `MyGame.exe`.
- `--runtime-path`: connect by the Player's location. On Windows and Linux, use the folder that contains the executable. On macOS, use the `.app` bundle.

Put the option after `command` and before the group:

```bash
# By Player process
unity command --runtime MyGame.exe runtime status

# By the Player's location
# Windows: the folder that contains the .exe
unity command --runtime-path "C:\Builds\MyGame" runtime status

# macOS: the .app bundle
unity command --runtime-path "/Users/me/Builds/MyGame.app" runtime status

# Linux: the folder that contains the executable
unity command --runtime-path "/home/me/Builds/MyGame" runtime status
```

## Run a command

To run a command, add its group and name to `unity command`:

```bash
unity command editor status
```

Use `unity command <group>` to list the available commands in a group.

## Manage the Editor server

The Editor server starts when the Editor opens, unless you disable **Auto Start**. You can start and stop the server in three ways: from **Project Settings**, from the **Window** menu, or from the **Pipeline Server** toggle on the main toolbar. All three always show the same server state.

To manage the server from Project Settings:

1. Navigate to Unity’s main menu and select, **Edit** > **Project Settings** > **Pipeline** > **Editor**.
1. Do one of the following:
    - Select **Start**, **Stop**, or **Restart**.
    - Enable or disable **Auto Start** to change whether the server starts with the Editor.

To manage the server from the main menu: Navigate to Unity’s main menu and select **Window** > **Pipeline** > **Start Server** or **Window** > **Pipeline** > **Stop Server**.

### Use the Pipeline Server toggle

In Unity 6.3 and later, you can also start or stop the server from the **Pipeline Server** toggle on the main toolbar. If the toggle isn't on the toolbar, add it:

1. Right-click (macOS: **Ctrl**+click) an empty area of the toolbar, or open the **More** (**⋮**) menu.
1. Select **Pipeline/Server**.

To start or stop the server, select the **Pipeline Server** toggle.

A green dot means the server is running and a red dot means the server is stopped. To view the port, hover over the toggle.

## Additional resources

- [Connectivity](connectivity.md)
- [Introduction to the runtime Pipeline](runtime-setup.md)
- [Command reference](command-reference.md)
