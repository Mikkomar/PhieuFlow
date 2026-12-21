# Deploy the demo

This folder runs the form-builder and the form-filler on one Linux server. Both run
in demo mode: `UseDemoMode=true` replaces the Hub, Keycloak and RabbitMQ with
in-memory stand-ins. Neither app connects to a database.

- Visitors can create, edit, publish, delete and submit. Nothing is saved.
- Each browser session has its own copy of the sample forms. A reload resets it.
- The two apps do not share data. A form published in the form-builder demo does not
  appear in the form-filler.

The sample forms are in [`SampleForms.cs`](../src/PhieuFlow.Demo/SampleForms.cs).

## 1. Build the images

Build on a development machine. A .NET build needs much more memory than the apps
do. The server must have the same CPU architecture as the build machine. If it does
not, set `DOCKER_DEFAULT_PLATFORM`, for example to `linux/arm64`.

```
docker compose -f deploy/compose.yml build
```

## 2. Copy them to the server

```
docker save phieuflow-formbuilder phieuflow-formfiller | gzip | ssh <server> docker load
scp deploy/compose.yml <server>:phieuflow/compose.yml
```

## 3. Start

On the server, in the folder that holds `compose.yml`:

```
docker compose up -d --no-build
docker compose ps
```

Both services must show `healthy`.

## 4. Set up the reverse proxy

| App | Address |
| --- | --- |
| form-builder | `http://127.0.0.1:8081` |
| form-filler | `http://127.0.0.1:8082` |

Give each app its own hostname. The apps do not work under a sub-path. The proxy must
forward WebSockets, and must set `X-Forwarded-Proto` and `X-Forwarded-For`. Example
for nginx:

```nginx
# Once, in the http block:
map $http_upgrade $connection_upgrade {
    default upgrade;
    ''      close;
}

server {
    listen 443 ssl;
    server_name builder.example.com;
    # ssl_certificate and ssl_certificate_key go here.

    location / {
        proxy_pass http://127.0.0.1:8081;
        proxy_http_version 1.1;
        proxy_set_header Upgrade $http_upgrade;
        proxy_set_header Connection $connection_upgrade;
        proxy_set_header Host $host;
        proxy_set_header X-Forwarded-For $remote_addr;
        proxy_set_header X-Forwarded-Proto $scheme;
        proxy_read_timeout 1h;
    }
}
```

Keep the ports on `127.0.0.1`. The apps trust the forwarded headers of every request
that reaches them.

If the proxy runs in a container, it cannot reach `127.0.0.1` on the host. Remove the
`ports` entries, connect the proxy container to the `phieuflow_default` network, and
use `http://formbuilder:8080` and `http://formfiller:8080`.

## Release images

A push to the `release` branch builds both images on GitHub and publishes them to its
container registry. Pushes to other branches publish nothing.

## Update

Repeat steps 1 to 3. To be able to go back, tag the old images on the server first:

```
docker tag phieuflow-formbuilder phieuflow-formbuilder:previous
docker tag phieuflow-formfiller phieuflow-formfiller:previous
```

To go back, tag `:previous` as `:latest` and run `docker compose up -d --no-build`.

## Remove

```
docker compose down --volumes
```

The volumes hold only the keys that protect cookies and tokens.
