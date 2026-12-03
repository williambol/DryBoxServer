# DryboxServer

ASP.NET (.NET 10) service that receives temperature / humidity / battery readings from filament dry boxes and stores them in a [TimescaleDB](https://www.timescale.com/) hypertable using EF Core.

- `POST /{deviceGuid}` – accepts a JSON array of readings (`age` in seconds, `temperature`, `humidity`, `batteryVoltage`). Returns `404` if the device does not exist.
- EF Core migrations are applied automatically when the container starts.

## Configuration

| Environment variable | Required | Default | Description |
| --- | --- | --- | --- |
| `ConnectionStrings__Timescale` | **Yes** | – | Npgsql connection string for the TimescaleDB database. |
| `Database__MigrateOnStartup` | No | `true` | Set to `false` to skip applying migrations on startup. |
| `ASPNETCORE_HTTP_PORTS` | No | `8080` | Port the app listens on inside the container. |

Example connection string:

```
Host=drybox-db;Port=5432;Database=drybox;Username=drybox;Password=change-me
```

> The double underscore (`__`) in the variable name is how .NET maps environment variables to the `ConnectionStrings:Timescale` configuration key.

### Database requirements

- PostgreSQL with the **TimescaleDB extension** available (the `timescale/timescaledb` image works out of the box).
- The database user needs permission to create tables (migrations run as this user). On a managed Postgres service, run `CREATE EXTENSION IF NOT EXISTS timescaledb;` once as an admin.

## Container image

Every push to `main` builds and publishes a multi-arch (`amd64`/`arm64`) image to the GitHub Container Registry:

```
ghcr.io/<owner>/<repo>:latest
ghcr.io/<owner>/<repo>:sha-<short-commit>
ghcr.io/<owner>/<repo>:<version>      # when a tag like v1.2.3 is pushed
```

(`<owner>/<repo>` is lower-case.) If `docker pull` is denied, open the package on GitHub → *Package settings* and set its visibility to **Public**.

## Development

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) and Docker.

1. Start a local TimescaleDB (matches `appsettings.Development.json`, which uses port `15432` and the `postgres` user with no password):

   ```bash
   docker run -d --name drybox-dev-db \
     -p 15432:5432 \
     -e POSTGRES_DB=drybox \
     -e POSTGRES_HOST_AUTH_METHOD=trust \
     -v drybox-dev-data:/var/lib/postgresql/data \
     timescale/timescaledb:latest-pg17
   ```

   `trust` authentication is for local development only.

2. Run the app (migrations are applied on startup):

   ```bash
   dotnet run --project DryboxServer/DryboxServer.csproj
   ```

3. Add a device so readings are accepted, e.g. with `psql`:

   ```sql
   INSERT INTO "Devices" ("Id", "Name") VALUES (gen_random_uuid(), 'my-drybox');
   ```

### Creating migrations

```bash
dotnet tool update --global dotnet-ef
dotnet ef migrations add <Name> \
  --project DryboxServer/DryboxServer.csproj \
  --output-dir Data/Migrations
```

## Running with Docker

```bash
docker network create drybox

docker run -d --name drybox-db --network drybox \
  -e POSTGRES_DB=drybox \
  -e POSTGRES_USER=drybox \
  -e POSTGRES_PASSWORD=change-me \
  -v drybox-data:/var/lib/postgresql/data \
  timescale/timescaledb:latest-pg17

docker run -d --name drybox-server --network drybox \
  -p 8080:8080 \
  -e "ConnectionStrings__Timescale=Host=drybox-db;Port=5432;Database=drybox;Username=drybox;Password=change-me" \
  ghcr.io/<owner>/<repo>:latest
```

Or with Docker Compose:

```yaml
services:
  db:
    image: timescale/timescaledb:latest-pg17
    environment:
      POSTGRES_DB: drybox
      POSTGRES_USER: drybox
      POSTGRES_PASSWORD: change-me
    volumes:
      - drybox-data:/var/lib/postgresql/data
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U drybox -d drybox"]
      interval: 5s
      retries: 10

  server:
    image: ghcr.io/<owner>/<repo>:latest
    ports:
      - "8080:8080"
    environment:
      ConnectionStrings__Timescale: "Host=db;Port=5432;Database=drybox;Username=drybox;Password=change-me"
    depends_on:
      db:
        condition: service_healthy

volumes:
  drybox-data:
```

## Running on Kubernetes

The manifests below create a namespace, a secret holding the connection string, the app Deployment + Service, and a single-instance TimescaleDB StatefulSet. For production you may prefer a managed Postgres/Timescale service or an operator; in that case drop the StatefulSet and just point the connection string at it.

```yaml
apiVersion: v1
kind: Namespace
metadata:
  name: drybox
---
apiVersion: v1
kind: Secret
metadata:
  name: drybox-db
  namespace: drybox
type: Opaque
stringData:
  POSTGRES_USER: drybox
  POSTGRES_PASSWORD: change-me
  # Consumed by the app as ConnectionStrings__Timescale
  ConnectionStrings__Timescale: "Host=timescaledb;Port=5432;Database=drybox;Username=drybox;Password=change-me"
---
apiVersion: v1
kind: Service
metadata:
  name: timescaledb
  namespace: drybox
spec:
  selector:
    app: timescaledb
  ports:
    - port: 5432
---
apiVersion: apps/v1
kind: StatefulSet
metadata:
  name: timescaledb
  namespace: drybox
spec:
  serviceName: timescaledb
  replicas: 1
  selector:
    matchLabels:
      app: timescaledb
  template:
    metadata:
      labels:
        app: timescaledb
    spec:
      containers:
        - name: timescaledb
          image: timescale/timescaledb:latest-pg17
          ports:
            - containerPort: 5432
          env:
            - name: POSTGRES_DB
              value: drybox
            - name: PGDATA
              value: /var/lib/postgresql/data/pgdata
          envFrom:
            - secretRef:
                name: drybox-db
          readinessProbe:
            exec:
              command: ["pg_isready", "-U", "drybox", "-d", "drybox"]
            periodSeconds: 5
          volumeMounts:
            - name: data
              mountPath: /var/lib/postgresql/data
  volumeClaimTemplates:
    - metadata:
        name: data
      spec:
        accessModes: ["ReadWriteOnce"]
        resources:
          requests:
            storage: 5Gi
---
apiVersion: apps/v1
kind: Deployment
metadata:
  name: drybox-server
  namespace: drybox
spec:
  replicas: 1
  selector:
    matchLabels:
      app: drybox-server
  template:
    metadata:
      labels:
        app: drybox-server
    spec:
      containers:
        - name: drybox-server
          image: ghcr.io/<owner>/<repo>:latest
          ports:
            - containerPort: 8080
          env:
            - name: ConnectionStrings__Timescale
              valueFrom:
                secretKeyRef:
                  name: drybox-db
                  key: ConnectionStrings__Timescale
---
apiVersion: v1
kind: Service
metadata:
  name: drybox-server
  namespace: drybox
spec:
  selector:
    app: drybox-server
  ports:
    - port: 80
      targetPort: 8080
```

Apply with `kubectl apply -f drybox.yaml`. If the app starts before the database is ready it will crash and Kubernetes restarts it until the migration succeeds. Expose the Service with an Ingress or `LoadBalancer` as suits your cluster. When running more than one replica, migrations are safe: EF Core takes a database lock while migrating.

Replace `change-me` with a real password (or create the Secret out-of-band rather than committing it).
