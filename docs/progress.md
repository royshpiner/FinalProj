# System notifications progress log

Update this log when a working session produces evidence, a decision, a blocker, or a commit. A stage passes when its assignment acceptance check succeeds and its working commit is recorded. Use the actual observation and include the command or screen used for verification.

## Current checkpoint

**Stage 3 is ready to begin in `FinalProj`.** Stage 2 passed when Roy verified the Swagger submission in Kafka UI. A direct Kafka read confirmed `Stage 2 Swagger smoke test` with all six fields on `admin-notifications`, partition `0`, offset `1`. The first Stage 3 step is to add the `StackExchange.Redis` client to the API and verify the build. Follow the [Stage 3 walkthrough](assignment.md#3-consumer-and-redis).

The existing DASHOP app is the baseline for this work. Angular 22 is in `client/`, the .NET 11 API is in `server/`, and Git's `origin` is [royshpiner/FinalProj](https://github.com/royshpiner/FinalProj). Before the documentation handoff, the local branch was `main` at `6bf9a42` with a clean Git status. The repository root had no Compose file, and the notifications stages are pending.

| Stage | Status | Evidence or commit |
| --- | --- | --- |
| 1. Docker infrastructure | Complete | Compose validated, three services running, Redis `PONG`, and CLI message visible in Kafka UI on partition `0`, offset `0`. Commit `d4cd426`. |
| 2. API producer | Complete | Swagger notification visible in Kafka UI. Direct Kafka read confirmed all six fields on partition `0`, offset `1`. Commit `Add notification publishing to Kafka`. |
| 3. Consumer and Redis | Pending | POSTed notification returned by GET, then working commit |
| 4. Angular notifications screen | Pending | Send and show from the existing DASHOP app, then working commit |
| 5. Full Compose stack | Pending | Fresh clone runs and passes the flow with `docker compose up --build`, then working commit |
| 6. Restart experiment | Pending | Three CLI messages tested, observations and explanation in README, then working commit |
| Optional SignalR and scaling | Pending | Begin after the six required stages if Roy chooses |

## 2026-12-08

- Roy confirmed page 1 of the assignment was study material. The guide starts at the project requirements on page 2. Checked the message flow, service matrix, six acceptance checks, optional exercises, and submission rubric against pages 2–5.
- `docker compose version` reported v5.8.1. `docker compose ls` could not reach the Docker Engine pipe from the assistant's shell because access was denied. Engine and service health, topic creation, and message delivery still need verification.
- Roy confirmed this assignment continues the existing DASHOP project in the sibling `FinalProj` folder. Verified the Git origin, client and server paths, existing JSON storage, API authentication, and Development OpenAPI wiring by inspecting the repository. Brought the assignment guide and progress log into `FinalProj` and added the current checkpoint to its existing `AGENTS.md`.
- Roy writes implementation files. The assistant maintains documentation and shares one testable step at a time, with explanations and expected results. The local assignment PDF is in `docs/` alongside the [assignment guide](assignment.md).
- Checked the repository again. There is no Compose file at the root and no Stage 1 acceptance result or commit. Roy's first check after writing it is `docker compose config --quiet` followed by `docker compose config --services`.
- Checked the documented Stage 1 configuration through standard input with `docker compose -f - config --quiet` and `docker compose -f - config --services`. Compose accepted the sample and listed `kafka`, `kafka-ui`, and `redis`. The sample check validates configuration only.
- Roy added the root `docker-compose.yml`. `docker compose config --services` exited successfully and listed `kafka`, `kafka-ui`, and `redis`. The file selects the local Apache Kafka image and points Kafka UI to `kafka:29092`. Container startup and message delivery remain pending.
- Roy reported **Could not open compose project** in Docker Desktop. `docker compose ps --all` showed all three containers running, and `docker compose ls` associated `finalproj` with the root Compose file. `docker compose exec -T redis redis-cli ping` returned `PONG`. Kafka UI at `http://localhost:8080/api/clusters` returned HTTP 200 and reported `local` online with one broker. The Kafka CLI could list topics and `admin-notifications` was absent. The cause of the Desktop project-view error remains unverified.
- Roy reported topic creation complete. `kafka-topics.sh --bootstrap-server kafka:29092 --describe --topic admin-notifications` confirmed one partition and replication factor `1`. Kafka UI's topic endpoint returned the same metadata. The CLI message check is next.
- Roy confirmed the CLI-produced message appeared in Kafka UI. `kafka-get-offsets.sh` showed the next offset was `1` for partition `0`. `kafka-console-consumer.sh` read offset `0` from that partition and confirmed the sample title and ID. The Stage 1 acceptance check passed. Git still showed `docker-compose.yml` as untracked.
- Roy committed Stage 1. `git log -- docker-compose.yml` confirmed `d4cd426` (`Initialize docker`). Checked `server/Dashop.Api.csproj` and confirmed that adding `Confluent.Kafka` is still pending.
- Roy added `Confluent.Kafka` 2.16.0 to `server/Dashop.Api.csproj`. `dotnet build` from `server/` restored packages and built successfully with zero warnings and errors after NuGet access was available.
- Roy configured `Kafka:BootstrapServers` as `localhost:9092` in Development and registered a shared `IProducer<Null, string>`. Both appsettings files parsed as JSON, and `dotnet build --no-restore` passed with zero warnings and errors. The editor reported that remote JSON schema downloads were disabled. Kafka delivery from the API remains pending the POST endpoint.
- Roy added the six-field `NotificationEvent` and the registered `NotificationProducer`. The publisher targets `admin-notifications`, serializes the value with web JSON defaults, and awaits Kafka delivery. `dotnet build --no-restore` passed with zero warnings and errors. No HTTP endpoint calls the publisher yet.
- Roy added the request DTO and Admin-only `POST /api/notifications`. The API built with zero warnings and errors. The running API returned an OpenAPI 3.2.0 document at `https://localhost:7043/openapi/v1.json` listing the POST and its `202` response. Swagger submission and Kafka delivery from the API remain unverified.
- Roy added `Swashbuckle.AspNetCore.SwaggerUI` 11.0.1 and mounted Swagger UI in Development. `https://localhost:7043/swagger/index.html` returned HTTP 200, and the OpenAPI document listed `POST /api/notifications`. The document still needs to describe bearer authorization for protected requests.
- Roy added the OpenAPI bearer scheme and operation requirements. The running `/openapi/v1.json` reports a bearer requirement for `POST /api/notifications` and no security requirement for `POST /api/auth/login`. Kafka UI confirmed the `admin-notifications` topic is available for the submission check.
- Roy confirmed the Swagger submission appeared in Kafka UI. `kafka-get-offsets.sh` showed the next offset was `2` for partition `0`. A direct consumer read of offset `1` confirmed the matching sample title, body, and severity, a populated sender, and the six required event fields. The Stage 2 acceptance check passed.
