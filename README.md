# DASHOP

DASHOP is a course project for station operations and user administration. The Angular 22 client in `client/` and the .NET 11 API in `server/` provide the existing authenticated dashboard, station release workflows, user administration, and activity history.

## Run the existing app

Follow the [local development guide](client/README.md) for the .NET development certificate, User Secrets, demo account setup, and commands to run the API and Angular. The development client opens at `http://localhost:4200/login` and proxies API calls to `https://localhost:7043`.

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

With Docker Desktop running, clone [royshpiner/FinalProj](https://github.com/royshpiner/FinalProj) and run this command from the repository root.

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

On first startup, the API creates the demo accounts and saves them and its generated signing key in the `dashop-data` volume. Use these defaults for the local course demo.

| Role | Email | Password |
| --- | --- | --- |
| Admin | `admin@example.test` | `dashop-admin-demo` |
| Viewer | `viewer@example.test` | `dashop-viewer-demo` |

Sign in as Admin, open **Admin → Notifications**, send a message, and select **Show Messages** to see it. On a fresh broker, Kafka creates `admin-notifications` when the first message is published. The worker may log retries until then.

`docker compose up --build` shows the build output and live logs from all five services. Add `-d` to start the services in the background. Use `docker compose ps` for status and `docker compose logs --tail 50 api kafka` for the most recent API and Kafka logs.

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
