# Assignment and implementation guide

This guide covers the DASHOP project requirements from Nava Hager's December 3, 2026 assignment. The project scope begins with the message-flow diagram on page 2. Pages 3–4 cover the implementation and optional work. Page 5 covers submission and grading. [Assignment PDF](<משימה_ Docker, Kafka ו-Redis – הנחיות (1).pdf>)

The [progress log](progress.md) records decisions, observed results, and commits.

## Existing DASHOP project

Use [royshpiner/FinalProj](https://github.com/royshpiner/FinalProj) as the repository for all six stages.

| Project area | Starting point |
| --- | --- |
| Angular 22 client | `client/` contains the existing dashboard, routing, Stations, Admin Users, and the shared activity Message board. The routes are in `client/src/app/app.routes.ts`. |
| ASP.NET Core API | `server/Dashop.Api.csproj` targets .NET 11. Controllers are in `server/Controllers/`, DTOs in `server/Dtos/`, and startup wiring in `server/Program.cs`. |
| Authentication and permissions | The app supports a browser JWT session cookie and bearer-token API clients. Follow the existing admin policy when adding the send action and derive the event's `sentBy` from the authenticated identity. Confirm the read endpoint's permission when designing Stage 3. |
| Host development | Angular uses relative `/api/` calls. Its development proxy forwards them to `https://localhost:7043`. Follow [the existing local setup](../client/README.md) for login, the development certificate, and demo accounts. |
| Baseline persistence | The API stores users, activity, stations, and release windows in local JSON. Redis adds the notifications list for this assignment. |
| Existing activity board | `GET /api/activity` and the shared Message board show existing station and account events. Preserve that behavior when adding the notifications screen. |


## Required behavior and responsibilities

The feature belongs inside the existing management app. The Angular screen gives administrators a title field, a body field, a severity selector with `Info`, `Warning`, and `Critical`, and a Send button. A separate Show Messages button loads a table with up to 20 recent notifications.

| Component | Responsibility and boundary |
| --- | --- |
| Angular management app | Collects form input, sends it to the API, and displays the GET response in the table. Reuse the existing app's routing, HTTP, and authentication patterns where they fit. |
| C# POST endpoint and Kafka producer | Accepts the request and publishes a JSON event to `admin-notifications` using `Confluent.Kafka`. Kafka delivery and subsequent Redis storage are separate steps, so successful publication can precede visibility in the table. |
| Kafka | Retains records in the topic under its configured retention policy. The broker accepts writes and keeps ordered offsets within each partition. It can continue accepting records while the API consumer is offline. |
| C# background consumer | Runs within the API as an ASP.NET Core `BackgroundService`. It subscribes to the topic with a fixed `GroupId`, handles each Kafka record, stores it in Redis, and logs the result. |
| Redis | Holds a bounded list for the read path. `LPUSH` prepends each message, `LTRIM` with indexes `0` and `19` keeps 20 entries, and `LRANGE 0 19` can read that range. Index 0 is the most recently prepended item. Redis operations use `StackExchange.Redis`. |
| C# GET endpoint | Reads and returns up to 20 recent notifications from the Redis list through `GET /api/notifications`. |
| Kafka UI | Provides a browser view of the broker's topics and records for verification. It is separate from the management app. |

The Kafka event published by `POST /api/notifications` has these required JSON fields.

| Field | Meaning |
| --- | --- |
| `id` | Identifier for the notification |
| `title` | Short heading entered in the form |
| `body` | Message contents entered in the form |
| `severity` | One of `Info`, `Warning`, or `Critical` |
| `createdAt` | Time at which the notification was created |
| `sentBy` | Identity of the sender |

Use the existing API to settle the request DTO, ID and timestamp serialization, sender identity source, and response conventions at Stage 2. Establish the fixed consumer group ID, Redis key, and record failure handling at Stage 3, then record those decisions in the progress log.

## Compose services and addresses

| Service | Image or build | Host port | Role |
| --- | --- | --- | --- |
| `kafka` | `apache/kafka`, with `apache/kafka:3.9.0` in the assignment example | 9092 | A single Kafka broker and controller using KRaft |
| `kafka-ui` | `provectuslabs/kafka-ui` | 8080 | Inspect topics and messages |
| `redis` | `redis:7-alpine` | 6379 | Store the latest 20 notifications |
| `api` | Multi-stage Dockerfile for the existing C# API | 5000 | Expose both endpoints and run the background worker. Depends on Kafka and Redis. |
| `web` | Dockerfile that builds the existing Angular app and serves the output with nginx | 4200 | Serve the management app in the browser |

Compose gives the services a shared network and resolves service names to their containers. A host client uses Kafka's published `localhost:9092` and Redis's published `localhost:6379`. A container uses `kafka:29092` and `redis:6379`. Inside a container, `localhost` refers to that container's network. The host browser reaches Angular, Kafka UI, and the API through published ports or an nginx proxy where configured. Compose supplies the API's Kafka and Redis connection addresses through environment variables. [Docker Compose networking](https://docs.docker.com/compose/how-tos/networking/)

## Implementation stages

Run each stage's acceptance check and commit the working state before moving on. Keep the test command, observed result, and commit reference in the [progress log](progress.md).

### 1. Docker infrastructure

From the `FinalProj` root, create `docker-compose.yml` with one top-level `services` mapping. Define `kafka`, `kafka-ui`, and `redis` under it. Use the assignment's Kafka block from pages 3–4 under `services`. Its port mapping publishes the host-facing listener as `9092:9092`. Continue each wrapped listener value on one YAML line.

| Kafka setting in the assignment | What it controls |
| --- | --- |
| `KAFKA_NODE_ID` and `KAFKA_PROCESS_ROLES` | Give the process node ID `1` and make it serve as both broker and KRaft controller. The broker handles records and client requests. The controller manages cluster metadata. |
| `KAFKA_LISTENERS` | Opens the internal broker listener on `29092`, the controller listener on `9093`, and the host-facing listener on `9092`. |
| `KAFKA_ADVERTISED_LISTENERS` | Returns reachable addresses in broker metadata. Container clients get `kafka:29092` and host clients get `localhost:9092`. |
| `KAFKA_LISTENER_SECURITY_PROTOCOL_MAP` | Maps all three listener aliases in the assignment to the `PLAINTEXT` protocol for local development. |
| `KAFKA_CONTROLLER_LISTENER_NAMES` and `KAFKA_CONTROLLER_QUORUM_VOTERS` | Identify the controller listener and the controller voter endpoint `1@kafka:9093`. |
| `KAFKA_INTER_BROKER_LISTENER_NAME` | Selects the internal listener for broker-to-broker communication. |
| `KAFKA_OFFSETS_TOPIC_REPLICATION_FACTOR` | Lets the internal consumer offsets topic use one replica, which fits this one-broker setup. |

Write the other two service blocks using the [service matrix](#compose-services-and-addresses). Publish `8080:8080` for Kafka UI and `6379:6379` for Redis. In the Kafka UI service's `environment` mapping, `KAFKA_CLUSTERS_0_NAME` gives the cluster a display name such as `local`, and `KAFKA_CLUSTERS_0_BOOTSTRAPSERVERS` points it to `kafka:29092` on the Compose network. [Kafka UI Compose example](https://github.com/provectus/kafka-ui/blob/master/documentation/compose/kafka-ui.yaml)

```powershell
docker compose config --quiet
docker compose config --services
```

The first command validates the resolved file and exits quietly on success. The second should list the three service names. Both commands read the Compose file without starting containers. [Docker Compose config reference](https://docs.docker.com/reference/cli/docker/compose/config/)

From the same directory, start and check the three services after validation succeeds.

```powershell
docker compose up -d kafka kafka-ui redis
docker compose ps
docker compose exec redis redis-cli ping
```

The first command pulls missing images and starts the three services in the background. The second shows container status and published ports. The third runs Redis's client inside the Redis container and should print `PONG`. If a service exits or fails to respond, start with `docker compose ps` and `docker compose logs --tail 100 kafka kafka-ui redis`.

Once the broker accepts requests, create the topic and open the console producer in PowerShell.

```powershell
docker compose exec kafka /opt/kafka/bin/kafka-topics.sh --bootstrap-server kafka:29092 --create --if-not-exists --topic admin-notifications --partitions 1 --replication-factor 1
docker compose exec kafka /opt/kafka/bin/kafka-console-producer.sh --bootstrap-server kafka:29092 --topic admin-notifications
```

Both commands execute inside the Kafka container, so they use the internal broker address. `--bootstrap-server` supplies the initial broker address. The first command creates a topic with one ordered partition and one copy of that partition, matching a single broker. `--if-not-exists` allows the creation command to be rerun. The second command reads one record per input line. Paste a recognizable test value, press Enter, then use Ctrl+C to leave the producer. Use a record that matches this example if you want it to remain readable when the Stage 3 consumer starts.

```json
{"id":"11111111-1111-4111-8111-111111111111","title":"Stage 1 CLI smoke test","body":"Published from the Kafka console producer","severity":"Info","createdAt":"2026-12-08T10:00:00Z","sentBy":"stage1-cli"}
```

The example timestamp and sender are test data. Kafka treats the value as text bytes here. The API will choose its JSON representation in Stage 2.

**Acceptance check.** Open `http://localhost:8080`, select `admin-notifications`, and find that record in the Messages view. Capture its title and the partition and offset you see, then make the Stage 1 commit. A running container and a Redis `PONG` are supporting checks. [Apache Kafka Docker image docs](https://kafka.apache.org/39/getting-started/docker/)

### 2. API producer

In the existing C# API, add `Confluent.Kafka` and implement `POST /api/notifications`. The HTTP handler owns request handling, and the producer owns serialization and publication to Kafka. Trace which values come from the form and how the server obtains `id`, `createdAt`, and `sentBy` using the existing app's conventions. Confirm where broker delivery is awaited and how a broker failure reaches the API caller and logs. A locally running API uses the host-side Kafka address. The current API maps an OpenAPI document in Development through `MapOpenApi()`. Plan the Swagger UI and its authenticated request flow as part of this stage. [Confluent Kafka .NET client](https://docs.confluent.io/kafka-clients/dotnet/current/overview.html)

**Acceptance check.** Submit a uniquely titled message from Swagger. Find it in Kafka UI and verify all six event fields. Record the evidence and make the working commit.

### 3. Consumer and Redis

Add a `BackgroundService` inside the API and subscribe it to `admin-notifications` with a fixed `GroupId`. Deserialize each record, prepend it to the Redis list, trim the list to 20, and log successful handling. Add `GET /api/notifications` to read through the API from Redis. Inspect the Redis client lifetime and the consumer shutdown path as part of the implementation.

An offset identifies a record's position within a partition. A committed offset is the group's saved position for later consumption. Design offset handling around successful Redis writes, and account for what happens if one record fails and a later record from the same partition succeeds. If Redis has the record and the offset is still uncommitted at restart, Kafka may deliver that record again. A starting offset policy only applies when the group lacks a usable committed offset. [Confluent .NET offset handling](https://docs.confluent.io/kafka-clients/dotnet/current/overview.html), [StackExchange.Redis basic usage](https://stackexchange.github.io/StackExchange.Redis/Basics.html)

**Acceptance check.** POST a distinct notification and verify that the same ID or title appears in a subsequent GET. Allow the worker time to process the event and read its logs if GET stays empty. A useful additional check is submitting more than 20 notifications and observing the limit and newest-first list order. Record the evidence and make the working commit.

### 4. Angular notification screen

Add the screen to the existing management app. The form owns title, body, and severity inputs and submits them with Send. The existing app's HTTP service pattern should carry the POST and GET requests. Show Messages loads the current list and the table renders it. Match the app's patterns for navigation, loading, and errors.

**Acceptance check.** Send a uniquely titled notification from the screen, select Show Messages, and verify the notification appears in the table. Record the evidence and make the working commit.

### 5. Full Compose stack

Add a multi-stage Dockerfile for the C# API and an Angular Dockerfile that builds the app and serves the built assets with nginx. A build stage contains the tools needed to compile or publish. The final stage contains the application and its runtime or static file server.

Add `api` and `web` to the same Compose file, with the specified host ports. Supply the Kafka and Redis addresses to the API through environment variables. Verify each in-container port, browser API routing, and any baseline dependency such as a database or login setup needed for a clean start. The API validates a signing key during startup, and its existing demo-user seeding command exits when seeding finishes. Plan how the course demo will start and allow login from a clean clone. Verify the browser cookie and HTTPS behavior through the nginx route. Choose how the required Kafka topic will be available automatically in a fresh clone, where the Stage 1 CLI command has never run. Compose can start a dependency before it is ready for requests. Check health checks or application startup retries where readiness affects the flow. [Docker Compose startup order](https://docs.docker.com/compose/how-tos/startup-order/)

**Acceptance check.** After the stage changes are available on GitHub, clone into a fresh directory and run `docker compose up --build`. Verify the services start and the Angular send-and-show flow works. The clean-clone run must require no manual setup steps. Update the README with the verified instructions, and record the evidence and the working commit. If the clean-clone check leads to changes, repeat it on the revised commit.

### 6. API restart experiment

With the Stage 5 stack running, confirm the worker has processed a baseline event. Run `docker compose stop api`, publish exactly three uniquely titled messages from the Kafka CLI using the event format settled in Stages 2–3, and verify they reach the topic. Run `docker compose start api` to start the existing API container again. Check the API logs, GET response, and Kafka UI. The broker remains running throughout, and the consumer uses the same group ID after restart.

The expected behavior is that records accepted by Kafka while the API is down become available to the returning consumer, which resumes from the group's saved offsets. Record the actual behavior, including missing or duplicate IDs if observed. Relate the result to the committed positions, group ID, and starting offset policy in use. Redis still has a 20-item display limit. [Confluent consumer groups and offsets](https://docs.confluent.io/platform/current/clients/consumer.html)

**Acceptance check.** Explain in your own words in the README what happened to all three messages and why. Record the evidence and make the working commit.

## Optional SignalR and replica scaling

### Assignment requirements

When an Admin sends a notification, people with the main screen open should see a toast automatically. Add an ASP.NET Core SignalR Hub and broadcast from the Kafka worker through `IHubContext` after saving the notification to Redis. In Angular, use `@microsoft/signalr` in a service and render the toast on the main screen. Use a color for each severity, dismiss `Info` after five seconds, and keep `Critical` visible until the user dismisses it. Warning dismissal is open for a decision when building the toast. The acceptance check uses two browsers. Send from one and confirm the toast appears in the other without clicking **Show Messages**. [Assignment PDF, page 4](<משימה_ Docker, Kafka ו-Redis – הנחיות (1).pdf#page=4>)

### Planned DASHOP steps

Use the existing `DashboardShell` for the toast so a signed-in Admin or Viewer can receive it while on Stations or another dashboard screen. Admins send from the existing Notifications form. The hub route is `/api/hubs/notifications`. The planned `NotificationReceived` event contains the ID, title, body, and severity.

| Step | Files or component | Check |
| --- | --- | --- |
| 1. Set up an authenticated hub | `server/Hubs/NotificationsHub.cs` and `server/Program.cs`. | Verified on the local HTTPS API. Bearer-authenticated Viewer negotiation offered WebSockets, Server-Sent Events, and Long Polling. Anonymous negotiation returned `401`. |
| 2. Connect the dashboard | `DashboardShell` owns the Angular SignalR connection. `client/proxy.conf.json` forwards WebSockets during local development and `client/nginx.conf` forwards them in Compose. | Roy reported that the dashboard connection worked through the development proxy on port `4201` and through nginx on port `4200`. |
| 3a. Broadcast the saved notification | `NotificationConsumer` uses `IHubContext` to send `NotificationReceived` with the ID, title, body, and severity after saving to Redis and committing the Kafka offset. | Verified in Compose. After an Admin POST, a Viewer SignalR client received the event through nginx, and the Redis-backed GET returned the same notification ID. |
| 3b. Display the toast | The shared dashboard renders a toast stack with severity colors. Info dismisses after five seconds and Warning and Critical use a dismiss button. Manual dismissal for Warning is a DASHOP choice. | Roy reported the two-browser Compose toast check passed. The bonus commit is pending. |

SignalR makes its own HTTP requests, so the Angular client should pass `X-Dashop-Session: 1` on its HTTP negotiation request to match DASHOP's existing JWT cookie handling. The same-origin WebSocket handshake is a GET and can carry the session cookie. nginx needs to forward the WebSocket upgrade headers to the API. [SignalR client options](https://learn.microsoft.com/en-us/aspnet/core/signalr/configuration?view=aspnetcore-11.0) · [SignalR authentication](https://learn.microsoft.com/en-us/aspnet/core/signalr/authn-and-authz?view=aspnetcore-11.0) · [nginx WebSocket proxying](https://nginx.org/en/docs/http/websocket.html)

Commit Kafka progress after storage succeeds. Treat toast delivery as best-effort and log a broadcast failure so the worker can continue processing saved messages. Verify **Show Messages** retrieves the saved event after a browser reconnects. [Microsoft `IHubContext` guide](https://learn.microsoft.com/en-us/aspnet/core/signalr/hubcontext?view=aspnetcore-11.0)

### Optional two-replica experiment

After verifying the single-replica toast, run the assignment's `docker compose up --scale api=2` experiment, observe message and toast behavior, fix the issue, and record the actual result and explanation in the README. Use the initialized Compose data volume so both API replicas can read the same signing key.

1. Check startup with the current fixed API host binding `127.0.0.1:5000:8080`. Two replicas would need the same host port. A scaling configuration can route browsers through nginx and let each API container listen on its own internal port `8080`.
2. Check the `dashop-notifications` group and Redis. With one Kafka partition, one group member is assigned that partition. Each browser can load notifications from the shared Redis list. Verify which replica holds each browser connection before comparing toast delivery.
3. Check live delivery across the two replicas. SignalR connections belong to their hosting instance. If the broadcast reaches only that instance's clients, test the existing Redis service as a SignalR backplane. Plan for session affinity if using normal SignalR negotiation across replicas. WebSockets-only clients with skipped negotiation are another supported routing option. Retest with browsers on different replicas and record the result. [Microsoft SignalR scaling guidance](https://learn.microsoft.com/en-us/aspnet/core/signalr/scale?view=aspnetcore-11.0) · [Redis backplane setup](https://learn.microsoft.com/en-us/aspnet/core/signalr/redis-backplane?view=aspnetcore-11.0)

## Submission and demo

Submit the repository link with `docker-compose.yml`, both Dockerfiles, and a README containing tested run instructions, a flow sketch in your own words, and the Stage 6 result and explanation.

| Grading area | Weight |
| --- | --- |
| Clean clone starts with one command | 25% |
| End-to-end send, Kafka, Redis, and display | 25% |
| Oral explanation | 30% |
| Environment configuration, error handling, and README | 20% |
| SignalR | Up to 10% extra |

Prepare to explain each Compose line and demonstrate the application in ten minutes. Practice explaining the lifecycle of a Docker image, the writable layer of a running container, and which data survives container removal when stored in a volume. Explain how Compose resolves service names, what topic, partition, offset, and consumer group mean, and how Kafka lets the producer publish while the consuming API worker is unavailable. A direct synchronous HTTP call requires its receiving service to be available at request time. Be ready to make a small code change during the demo. Read service logs before asking AI for diagnosis, and keep code you can explain line by line.
