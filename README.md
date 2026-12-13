# DASHOP

DASHOP is a course project for station operations and user administration. The Angular 22 client in `client/` and the .NET 11 API in `server/` provide the existing authenticated dashboard, station release workflows, user administration, and activity history.

## Run the existing app

Use the Compose stack below for the full app. The local development guide also covers running the API and Angular directly on Windows with a separate MySQL database in Docker. [Local development guide](client/README.md)

## System notifications assignment

In the DASHOP dashboard, an administrator can open **Admin → Notifications**, enter a title, message body, and severity, and select **Send**. The API publishes the event through Kafka. A background worker saves it in a Redis list limited to the latest 20. **Show Messages** loads that list through the API and displays the title, message, severity, sender, and creation time.

```text
Send
  DASHOP form -> POST /api/notifications -> Kafka (admin-notifications)
    -> API background worker -> Redis (latest 20)

Show Messages
  DASHOP table <- GET /api/notifications <- Redis (latest 20)
```

A successful POST and display in the table are separate checkpoints. A GET run immediately after POST can finish before the worker saves the notification. Kafka UI provides a view of the records published to the broker.

Stages 1–5 are complete. The Compose stack passed the fresh-clone send-and-show check in commit `95577c9`. [All six stages](docs/assignment.md#implementation-stages) · [Progress log](docs/progress.md)

## Run the Compose stack

With Docker Desktop running, clone [royshpiner/FinalProj](https://github.com/royshpiner/FinalProj). Place the `courseProj` checkout next to `FinalProj`, with its Dockerfile at `../courseProj/Backend/Dockerfile`. Run this command from the `FinalProj` root.

```powershell
docker compose up --build
```

| Service | Host address |
| --- | --- |
| Angular | `http://localhost:4200/login` |
| C# API | `http://localhost:5000` |
| Kafka UI | `http://localhost:8080` |
| Kafka | `localhost:9092` |
| Redis | `localhost:6379` |
| MySQL | `dashop-db:3306` on the Compose network |

Compose waits for MySQL to become healthy, runs the `api-migrate` job, and starts the API after the job succeeds. The job applies EF Core migrations, adds missing station seed rows, and imports any legacy `users.json` and `station-releases.json` from the existing `dashop-data` volume. The import records completion in MySQL in the same transaction as the imported rows, so rerunning it does not duplicate history or restore deleted users.

Stations, releases, accounts, and user activity are stored in the `dashop-mysql-data` volume. The `dashop-data` volume holds the shared JWT signing key and any original JSON files. The API job reads the original files without changing them. Keep both volumes when rebuilding or restarting the stack.

If a fresh volume has no legacy user directory, the migration job creates the accounts below. Existing accounts retain their passwords. For a cutover from a running JSON-backed checkout, stop that checkout's API with `docker compose stop api` before starting the new stack so the import captures all saved changes.

| Role | Email | Password |
| --- | --- | --- |
| Admin | `admin@example.test` | `dashop-admin-demo` |
| Viewer | `viewer@example.test` | `dashop-viewer-demo` |

Sign in as Admin, open **Admin → Notifications**, send a message, and select **Show Messages** to see it. On a fresh broker, Kafka creates `admin-notifications` when the first message is published. The worker may log retries until then.

`docker compose up --build` shows the build output and live service logs. Add `-d` to start in the background. Use `docker compose ps -a` for service status and `docker compose logs api-migrate` to see the migration and import result.

The `courseproj` service runs the Backend console demo once and saves its SQLite outbox in the `courseproj-data` volume. Check `docker compose logs courseproj` for `Sent: True` and `Audit entries: 1`. Docker shows `Exited (0)` when the demo finishes successfully. DASHOP's API and web app keep running.

## Stage 6 restart experiment

In the fresh-clone Compose stack, `docker compose stop api` stopped the API and its consumer. Kafka and Redis were still running. The Kafka console producer published `Stage 6 restart test 1`, `2`, and `3` to partition `0` of `admin-notifications` at offsets `1`, `2`, and `3`.

| When | Group's committed offset | Kafka log-end offset | Lag |
| --- | ---: | ---: | ---: |
| Before stopping the API | 1 | 1 | 0 |
| After publishing with the API stopped | 1 | 4 | 3 |
| After restarting the API | 4 | 4 | 0 |

Kafka stored the records while the API was offline. After `docker compose start api`, the worker rejoined `dashop-notifications` and resumed at the group's saved position, offset `1`. It saved each record in Redis before committing. After processing record `3`, the group's next offset was `4`, which matched the end of the partition. `AutoOffsetReset.Earliest` is the fallback when the group has no usable saved offset. This run resumed from its committed offset.

The API logs showed all three Redis writes. **Show Messages** displayed the new notifications in order `3`, `2`, `1` because the worker prepends each record to the Redis list. `GET /api/notifications` returned each of the three IDs once, along with the original Stage 5 notification.

## Optional bonus

The SignalR bonus shows a live toast on the shared dashboard after the Kafka worker saves the notification to Redis and commits its offset. In the two-browser Compose check, an Admin sent notifications while a Viewer stayed on Stations. The Viewer saw the toasts without clicking **Show Messages**. Info disappears after about five seconds. Warning and Critical stay until dismissed. Dismissed notifications remain available in **Show Messages**.

See the [bonus walkthrough](docs/assignment.md#optional-signalr-and-replica-scaling) for the optional two-replica experiment.

### Two-replica experiment

With the standard Compose configuration, `docker compose up -d --no-deps --no-recreate --scale api=2 api` kept `finalproj-api-1` running. Docker failed to start `finalproj-api-2` because both replicas requested the same host address and port, `127.0.0.1:5000`. Each replica can serve its own internal port `8080` through nginx on the Compose network.

The `docker-compose.scale.yml` override clears the API's published host port. With both Compose files, two API replicas started and nginx remained available on `http://localhost:4200`.

In that two-replica stack, SignalR negotiation returned `200`, followed by `404` on the WebSocket upgrade in three consecutive attempts. That result is consistent with negotiation and upgrade reaching different replicas. A direct, authenticated WebSocket upgrade through nginx returned `101` and completed the SignalR handshake. The Angular connection now uses direct WebSockets with skipped negotiation.

For the delivery check, two Viewer clients connected directly through nginx. The Admin POST returned `202`, one of the two Viewer clients received `NotificationReceived`, and the Redis-backed GET returned the test notification once. Kafka reported two consumer-group members with only partition `0` assigned, to one member. The worker that owns the partition saves to the shared Redis list and broadcasts to its own SignalR connections. A Redis backplane is needed to forward that live event across the replicas.

The API now registers the SignalR Redis backplane on the existing Redis service using the `dashop:signalr:` channel prefix. Both replicas subscribed to the broadcast channel. A repeat test delivered the same event to both Viewer connections while the Redis-backed GET returned the notification once. After rebuilding the web image with the direct WebSocket change, separate Admin and Viewer Chrome sessions both opened WebSockets with `101` and displayed the same Critical toast.

To reproduce the scaled setup after the regular Compose stack has initialized `dashop-data`, run these commands from the repository root:

```powershell
docker compose -f docker-compose.yml -f docker-compose.scale.yml up -d --build --scale api=2
docker compose -f docker-compose.yml -f docker-compose.scale.yml restart web
```
