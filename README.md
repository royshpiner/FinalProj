# DASHOP

DASHOP is a course project for station operations and user administration. The Angular 22 client in `client/` and the .NET 11 API in `server/` provide the existing authenticated dashboard, station release workflows, user administration, and activity history.

## Run the existing app

Follow the [local development guide](client/README.md) for the .NET development certificate, User Secrets, demo account setup, and commands to run the API and Angular. The development client opens at `http://localhost:4200/login` and proxies API calls to `https://localhost:7043`.

## System notifications assignment

The notification assignment will add a screen within the DASHOP dashboard. An administrator will enter a title, message body, and severity. The API will publish the event through Kafka. A background worker in the API will read it and store it in a Redis list limited to the latest 20. **Show Messages** will load that list through the API.

```text
Send
  DASHOP form -> POST /api/notifications -> Kafka (admin-notifications)
    -> API background worker -> Redis (latest 20)

Show Messages
  DASHOP table <- GET /api/notifications <- Redis (latest 20)
```

A successful POST and display in the table are separate checkpoints. A GET run immediately after POST can finish before the worker saves the notification. Kafka UI provides a view of the records published to the broker.

Stages 1–3 are complete. An Admin notification submitted through Swagger was consumed from `admin-notifications`, saved in Redis, and returned by `GET /api/notifications`. The current work is Stage 4, adding the notifications screen to the Angular dashboard. [Stage 4 walkthrough](docs/assignment.md#4-angular-notification-screen) · [All six stages](docs/assignment.md#implementation-stages) · [Progress log](docs/progress.md)

## Run the Compose stack

The Stage 5 target is to clone [royshpiner/FinalProj](https://github.com/royshpiner/FinalProj) and run this command from its root.

```powershell
docker compose up --build
```

| Service | Planned host address |
| --- | --- |
| Angular | `http://localhost:4200` |
| C# API | `localhost:5000` |
| Kafka UI | `http://localhost:8080` |
| Kafka | `localhost:9092` |
| Redis | `localhost:6379` |

Full-stack startup and login are pending Stage 5 verification. Use the [Stage 1 walkthrough](docs/assignment.md#1-docker-infrastructure) for the current infrastructure exercise.

## Stage 6 restart experiment

Pending. The experiment stops the API container, publishes three notifications through the Kafka CLI while the broker stays running, then starts the API again. This section will record which messages appear in Kafka and GET, the worker's logs, and Roy's explanation of how the consumer group's committed offsets account for the result.
