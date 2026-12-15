---
uid: testing
---
# Tests architecture

How the package's tests exercise commands. There are two complementary styles — **ViaClient** (over real HTTP, end-to-end) and **CommandDirect** (calling the static command method straight) — backed by a small set of shared test helpers.

## Two test styles

### ViaClient — exercise the full HTTP path

Start an isolated `PipelineTestServer` and call `server.Execute(command, params)`, naming the command through the `CommandNames` constants (`CommandNames.GameobjectSetTransform` names the `gameobject set_transform` command). This goes over HTTP through the same routing, parameter coercion, and threading the real server uses — it tests the command *as a client sees it*.

Share one server between the tests of a fixture by deriving the fixture from `SharedServerFixture`. Its `Server` starts on first use and stops after the fixture's last test:

```csharp
class SetTransformWireTests : SharedServerFixture
{
    [Test]
    public void SetTransform_ViaClient_JsonStringParams_Coerced()
    {
        var go = Track(new GameObject("Xform219_Strings"));

        var response = Server.Execute(CommandNames.GameobjectSetTransform, new
        {
            target   = "/Xform219_Strings",
            position = "[1,2,3]",
            rotation = "[0,90,0]",
            scale    = "[2,2,2]"
        });

        Assert.IsTrue(response.IsSuccess, $"{CommandNames.GameobjectSetTransform} should succeed: {response.Error}");
        Assert.AreEqual(new Vector3(1, 2, 3), go.transform.localPosition);
    }
}
```

The test server is isolated: it uses the **test editor port range `7850`–`7899`** and **writes no descriptor**, so it never disturbs the live editor server (which uses `7800`–`7849`). `Execute` pumps the server's own dispatcher while the HTTP call is in flight, so `MainThreadRequired` commands complete even from a plain `[Test]` that blocks the main thread — no deadlock.

### CommandDirect — call the static method directly

Call the command's static method with typed arguments through `CommandRun`, which passes it a `CommandContext` and keeps what it writes. This is synchronous, with **no server, HTTP, or dispatcher** involved — fast and ideal for unit-testing command logic and parameter handling.

```csharp
[Test]
public void SetTransform_Direct_TypedArrays_Apply()
{
    var go = Track(new GameObject("Xform219_Direct"));

    var run = CommandRun.Of(cmd => GameObjectCommands.SetTransform(cmd, RefTo(go),
        position: new[] { 1f, 2f, 3f },
        rotation: new[] { 0f, 90f, 0f },
        scale:    new[] { 2f, 2f, 2f }));

    Assert.AreEqual(ExitCode.Success, run.Code, run.Log);
    Assert.AreEqual(new Vector3(1, 2, 3), go.transform.localPosition);
    Assert.AreEqual(new Vector3(2, 2, 2), go.transform.localScale);
}
```

A `CommandRun` has the command's `Code`, its single result (`Result<T>()`, or `ResultJson` for an anonymous type), its `Records` (`RecordsAs<T>()`), what it wrote to `Output`, and its `Log`, with the `Errors` and `Warnings` in it. `CommandRun.OfAsync` awaits a command that returns `Task<ExitCode>`.

Use **CommandDirect** to verify a command's behavior with strongly-typed inputs. Use **ViaClient** only for what shows on the wire alone: JSON coercion, required-parameter validation, HTTP status codes, threading, the shape of the reply. One ViaClient test per feature is usually enough; a ViaClient test that repeats a CommandDirect test adds a server request and proves nothing more.

## Shared helpers

| **Helper** | **Role** |
| :--- | :--- |
| `PipelineTestServer` | Disposable wrapper that starts an isolated `TestEditorPipelineServer`, wires up a `PipelineClient`, and exposes `Execute(command, parameters, timeout = null, requestTimeout = null)` (both `TimeSpan?`; `timeout` defaults to 30 s); `requestTimeout` is sent as the request's `timeout`. Pumps the server dispatcher during each call to avoid main-thread deadlock. `Reported` and `ReportedOnMainThread` hold what the server reported for each command; `ClearReported()` empties them. |
| `SharedServerFixture` | Base class for a fixture whose tests share one `PipelineTestServer`, started on first use and stopped after the fixture's last test. |
| `TestEditorPipelineServer` | `EditorPipelineServer` subclass for tests. Overrides `AdvertisesEndpoint => false`, `GetPortRange() => (7850, 7899)`, and `GetToken()` (from `SecurityTokenManager`) so it is fully isolated from the live server. |
| `PipelineClient` | Test-side HTTP client. Constructed from a URL+token or a server/manager instance. Key methods: `ExecuteCommandAsync` (`/api/exec`), `GetStatusAsync` (`/api/status`), `PostJsonAsync`. Returns a `PipelineResponse` (`IsSuccess`, `StatusCode`, `Error`, `JsonResponse`, `IsCommandSuccess`). |
| `CommandRun` | Calls a command method with a `CommandContext` and keeps its exit code, result or records, output and log. `Of` for a command that returns `ExitCode`, `OfAsync` for `Task<ExitCode>`. |
| `EditorTestUtilities` | Async helpers for editor state, for example, `WaitFor(Func<bool> condition, TimeSpan? timeout = null)` to poll a condition without busy-waiting. |
| `LiveServerGuard` | Assembly-level `ITestAction` that asserts the **live editor server survives the test run**. |

### `PipelineTestServer` setup

```csharp
public PipelineTestServer(bool allowSandboxedBrowserClients = false)
{
    m_Server = new TestEditorPipelineServer { AllowSandboxedBrowserClients = allowSandboxedBrowserClients };
    m_Server.Start(); // auto-assigns a port in 7850-7899; writes no descriptor
    m_Client = new PipelineClient(BasePipelineServer.BaseUrlFor(m_Server.Port), SecurityTokenManager.GetOrCreateToken());
}
```

A fixture shares one through `SharedServerFixture` (above), so it starts one server instead of one per test; `SharedServer(allowSandboxedBrowserClients: true)` gives it a second server in that configuration. If tests read `Reported` or `ReportedOnMainThread`, call `ClearSharedServerReports()` in `[SetUp]` so each test sees only its own reports.

Give a test its own server, in a `using` block, only when it stops the server, blocks the main thread past its request timeout, or changes server-wide state it cannot put back.

### `LiveServerGuard`

Applied once at assembly scope (`[assembly: LiveServerGuard]`), it runs before and after **every** test in the editor suite, but only where the Test Framework runs assembly-level test actions for each test. That came with a fix in Test Framework 1.9.0. Earlier versions do not, among them the ones Unity 6000.0, 6000.3 and 6000.5 ship, so the guard does nothing there.

Before a test, the guard records what the editor process itself knows about the live editor server: the server object, whether it is running, its port, and whether its descriptor file exists. If the live server was not running on a port with its descriptor file in place then, there is nothing to protect. After the test:

- If none of that changed, and the test is neither `[Explicit]` nor in the `ServerLifecycle` category, the guard stops there. It reads no file and sends no request.
- Otherwise, the guard reads the descriptor and asks the server for its status:

```csharp
Assert.IsNotNull(after, $"'{test.Name}' deleted the live pipeline server descriptor");
Assert.AreEqual(m_Before.Port, after.Port, $"'{test.Name}' changed the port");
Assert.IsTrue(IsListening(after.Port, after.EvalToken), $"'{test.Name}' left the server not responding");
```

An `[Explicit]` test may hand back a server on another port, so for it the guard checks the descriptor and the status only.

The first check is in-process, so for a regular test the guard does not see what leaves that state untouched: a descriptor rewritten with another port, a token that was rotated, or a listener that reports itself listening but no longer answers.

The guard is what makes it safe to "dogfood" — run the test suite against the very editor you are driving — without a test clobbering the live server. Tests that intentionally start/stop the live server are marked `[Explicit]` and must hand it back intact.

## Additional resources

- [Custom commands](creating-commands.md)
- [Connectivity](connectivity.md)
- [Command reference](command-reference.md)
