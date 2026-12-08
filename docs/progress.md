# System notifications progress log

Update this log when a working session produces evidence, a decision, a blocker, or a commit. A stage passes when its assignment acceptance check succeeds and its working commit is recorded. Use the actual observation and include the command or screen used for verification.

## Current checkpoint

**Stage 1 acceptance passed in `FinalProj`.** Roy saw the CLI-produced `Stage 1 CLI smoke test` in Kafka UI. A direct Kafka read confirmed the same record on `admin-notifications`, partition `0`, offset `0`. Record the working commit before starting Stage 2. Follow the [Stage 1 walkthrough](assignment.md#1-docker-infrastructure).

The existing DASHOP app is the baseline for this work. Angular 22 is in `client/`, the .NET 11 API is in `server/`, and Git's `origin` is [royshpiner/FinalProj](https://github.com/royshpiner/FinalProj). Before the documentation handoff, the local branch was `main` at `6bf9a42` with a clean Git status. The repository root had no Compose file, and the notifications stages are pending.

| Stage | Status | Evidence or commit |
| --- | --- | --- |
| 1. Docker infrastructure | Acceptance passed | Compose validated, three services running, Redis `PONG`, and CLI message visible in Kafka UI on partition `0`, offset `0`. Working commit pending. |
| 2. API producer | Pending | Swagger POST in Kafka UI, then working commit |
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
