# Fast .NET integration tests

A small ASP.NET Core application with 200 integration tests, and the steps which make the tests faster. Every test calls
the application over HTTP and the application uses a real PostgreSQL database - nothing is replaced by an in-memory fake.

A test looks like this and stays the same in all stages, only the infrastructure under it changes:

```csharp
[Test]
public async Task ThereAreNoListsAtTheBeginning()
{
    await using var app = await TestApp.Create();

    Assert.That(await app.Get<ListResponse[]>("/api/lists"), Is.Empty);
}
```

## Stages

Every stage is a branch with one commit on top of the previous stage, so `git diff stage/03-database-pool stage/04-delete`
shows exactly what a stage changes. `main` is the same as the last stage.

| Branch | What it changes |
|---|---|
| `stage/00-baseline` | Tests run one after another. Each creates and migrates its own database, starts its own host (`WebApplicationFactory`) and drops the database at the end. |
| `stage/01-parallel` | Tests run in parallel, also tests of the same class. |
| `stage/02-respawn` | Each test has a database which is never dropped. Respawn clears it before the test. |
| `stage/03-database-pool` | Only as many databases as tests running at once. Each is migrated once per run. Two runs at the same time would use the same databases, so run the tests only once at a time (until `stage/09-database-lock`). |
| `stage/04-delete` | Respawn clears the tables by `DELETE` instead of `TRUNCATE`. |
| `stage/05-database-tweaks` | Npgsql prepares repeated SQL commands automatically. |
| `stage/06-dotnet-tweaks` | Server GC, no dynamic PGO, no watching of configuration files, `DbContextOptions` as a singleton, logs written only for failed tests. |
| `stage/07-minimal-api` | Minimal API with the request delegate generator instead of MVC controllers. |
| `stage/08-shared-host` | A pool of started hosts, each with its own database. A test rents one, its database and memory cache are cleared first. |
| `stage/09-database-lock` | A test run locks the databases it uses, so the tests can run in several git worktrees at once. |

Minimal API does not answer exactly like the controllers did. The routes, status codes and bodies the tests check are the
same, but a query parameter which can not be parsed gets a problem details body without `errors`, names of enum values in
the query are case-sensitive (`?priority=high` is refused) and `charset=utf-8` is missing in the content type of errors.

The infrastructure of the tests is in `tests/TodoApi.Tests/Infrastructure`.

## Running the tests

You need the .NET 11 SDK and PostgreSQL. `docker compose up -d` starts one the tests connect to by default. For another
server set the environment variable `TestConnectionString`, for example
`Host=127.0.0.1;Port=5432;Username=postgres;Password=123456`. The user has to be allowed to create databases.

```bash
dotnet test
```

## Running the tests in several worktrees at once

A test run locks every database it uses by an advisory lock of PostgreSQL (`TestDatabaseLock`) and skips those locked by
another run. A database with a migration of another branch is created again.

```bash
./run-in-worktrees.sh                          # creates 3 worktrees next to the repository and runs the tests in all of them at once
./run-in-worktrees.sh 2 stage/08-shared-host   # the same without the locks, many tests fail
```

A run opens about one connection per core and PostgreSQL allows 100 by default. If tests fail with
`too many clients already`, increase `max_connections`.

## Measuring

```bash
./measure.sh build                            # creates a git worktree of every stage next to the repository and builds it
./measure.sh                                  # measures all stages: a warm-up and 5 runs of one test and of all tests
./measure.sh -n 10 03-database-pool 04-delete # measures 10 runs of the given stages
```

The script measures the wall-clock time of the test executable, without `dotnet` and the build. It stops when a test fails
or when a stage runs a different number of tests. The results are written to `results/`.

Results depend a lot on the machine and on PostgreSQL: how many cores it has, how fast its disk is and whether PostgreSQL
runs in a container. Do not run anything else while measuring.

## Databases left by the tests

All databases have names starting with `todotest_`. Since the stage `02-respawn` they are kept for the next run. This
drops them (do not run it while tests are running):

```bash
psql -h 127.0.0.1 -U postgres -Atc "SELECT format('DROP DATABASE %I WITH (FORCE);', datname) FROM pg_database WHERE datname LIKE 'todotest\_%'" \
    | psql -h 127.0.0.1 -U postgres
```

Drop them also after changing an existing migration, the tests do not notice that a kept database was migrated by its
older version.
