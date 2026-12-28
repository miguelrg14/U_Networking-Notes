# 05 · Async I/O

4 threads serve many clients. Model: a little CPU, a long database wait, a little CPU. The costs are simulated.

**Problem.** A blocking call holds its thread while nothing happens. A few slow waits take every thread, and new requests queue. More threads help for a while, but each one reserves stack memory (1 MB by default on Windows).

**Solution.** With await, the thread returns to the pool while the database or socket has not answered. When the answer arrives, any free thread continues the method. A few threads can then look after many clients that mostly wait.

**When not to use it.** Async does not make CPU work faster: for heavy calculation, use parallel threads. For a handful of connections, blocking code is simpler. It is not multithreading: a wait needs no thread. Do not call .Result on a task: it blocks again.

Scene: `05_AsyncIO.unity` · Code: [Core](Core) · Tests: [Tests](Tests)

## Without Async I/O

Each request keeps its thread until it is finished.

![Without Async I/O](../../../../docs/screenshots/05_AsyncIO_without.jpg)

```csharp
// In real .NET, a blocking read:
// int n = stream.Read(buffer, 0, size);

// NaiveThreadPoolServer
protected override bool LeavesThread(
    Request request) => false;

// Server.Step: the thread is still taken
if (request.Phase == RequestPhase.Waiting)
```

```mermaid
classDiagram
    class ClientLoad {
        <<clients>>
    }
    class Server {
        <<threads, queue>>
    }
    class NaiveThreadPoolServer {
        <<blocks>>
    }
    class Request {
        <<ticket>>
    }
    ClientLoad ..> Server : Add
    NaiveThreadPoolServer --|> Server
    Server --> Request : holds
```

## With Async I/O

A request that waits holds no thread.

![With Async I/O](../../../../docs/screenshots/05_AsyncIO_with.jpg)

```csharp
// In real .NET, the thread is given back:
// int n = await stream.ReadAsync(
//     buffer, 0, size);

// Server.Step, when the CPU part ends
if (LeavesThread(request)) // Async: true
{
    away.Add(request);
    threads[i] = null; // free
}
```

```mermaid
classDiagram
    class ClientLoad {
        <<clients>>
    }
    class Server {
        <<threads, queue>>
    }
    class AsyncServer {
        <<gives back>>
    }
    class Request {
        <<ticket>>
    }
    ClientLoad ..> Server : Add
    AsyncServer --|> Server
    Server --> Request : holds
```
