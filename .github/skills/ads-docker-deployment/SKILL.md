---
name: ads-docker-deployment
description: "Build and run ADS router, AdsServer and AdsClient samples as Docker containers: docker compose scenarios (routerconsole, mqtt), docker build/run commands, host vs. bridged vs. user-defined networks, fixed container IPs, env files, LoopbackIP/LoopbackExternalSubnet, Mosquitto broker, TcXaeMgmt pwsh container. Use when creating Dockerfiles or compose files, when containers cannot reach each other, or when moving an own ADS application into a container."
---

# ADS samples in Docker

## Where things are

- [Sources/DockerSamples/](../../../Sources/DockerSamples/) – `ReadMe.md`, `docker-compose.routerconsole.yml` + `config-routerconsole.env`, `docker-compose.mqtt.yml` + `config-mqtt.env` + `simple-mosquitto.conf`, projects `AdsRouterConsole`, `AdsServer`, `AdsClient`, `PwshClient` (TcXaeMgmt, `init.ps1`).
- [Sources/RouterSamples/AdsRouterConsoleApp/docs/run-as-docker-container.md](../../../Sources/RouterSamples/AdsRouterConsoleApp/docs/run-as-docker-container.md) – router image, host and bridged mode.
- [Sources/ServerSamples/AdsSymbolicServerSample/docs/run-as-container.md](../../../Sources/ServerSamples/AdsSymbolicServerSample/docs/run-as-container.md) – router + symbolic server + AdsCli on a user-defined network (most current reference).
- [Sources/ClientSamples/AdsCli/README.md](../../../Sources/ClientSamples/AdsCli/README.md) – client image.

## Compose scenarios (run from `Sources/DockerSamples`)

```bash
docker compose -f docker-compose.routerconsole.yml up   # router .2, server .3, client .4, pwsh .5 on 192.168.20.0/24
docker compose -f docker-compose.mqtt.yml up            # mosquitto .2 instead of router
docker compose -f <file> down
docker exec -it routerconsolesample-pwshclient-1 pwsh   # project name = compose "name:"
```

Router compose env: `AmsRouter__LoopbackIP=192.168.20.2`, `AmsRouter__LoopbackPort=48900`, `AmsRouter__LoopbackExternalSubnet=192.168.20.0/24`, `AmsRouter__NetId=42.42.42.42.1.1`. Every container gets the same env file, so clients and servers find the router through `LoopbackIP`/`LoopbackPort`.

## Network rules

- **Host network** (`--network host`): default loopback `127.0.0.1:48898` works, no loopback settings needed. Linux only.
- **Bridged**: the router needs `LoopbackIP` = its container IP, a `LoopbackPort` (e.g. 48900) and `LoopbackExternalSubnet` = the container subnet. Every server/client needs `AmsRouter__LoopbackIP`/`AmsRouter__LoopbackPort` pointing at the router.
- `--ip` only works on a **user-defined network**: `docker network create --subnet 172.18.0.0/16 ads-network`. Docker rejects `--ip` on the default `bridge`. Don't overlap `172.17.0.0/16`.
- Publish `-p 48898:48900` only if external TwinCAT hosts must reach the router; those hosts need a route to the router NetId with the Docker host IP.

## Env prefix per image

| Image | Variables |
|---|---|
| `RouterSamples/AdsRouterConsoleApp` | `ENV_AmsRouter__...` (sample env files) or `AmsRouter__...`; `ENV_` wins |
| `DockerSamples/*`, `AdsSymbolicServerSample` | `AmsRouter__...` |
| `AdsCli` | `AmsConfiguration:LoopbackAddress`, `AmsConfiguration:LoopbackPort` |

## Build

- DockerSamples: build context = `Sources/DockerSamples`: `docker build -t adsrouter --target=final -f ./AdsRouterConsole/Dockerfile .`
- AdsRouterConsoleApp: context = its project folder: `docker build -t ads-router-console --target=final -f Dockerfile .`
- AdsSymbolicServerSample / AdsCli: `docker build -t <name> .` in the project folder.
- Base images: `mcr.microsoft.com/dotnet/sdk:10.0` / `runtime:10.0`. Keep `TargetFramework` and image tags in sync.
- All packages come from nuget.org (`NuGet.Config` in each build context); no feed credentials or build args are needed. Never add tokens as `ARG`/`ENV` to a Dockerfile — they end up in the build output and the image.

## Manual run (without compose)

```bash
docker network create --subnet 192.168.20.0/24 --gateway 192.168.20.1 twincatads
docker run -d --rm --name router --env-file=config-routerconsole.env --network twincatads --ip 192.168.20.2 adsrouter
docker run -d --rm --name server --env-file=config-routerconsole.env --network twincatads --ip 192.168.20.3 adsserver
```

The IP passed to `--ip` for the router must equal `AmsRouter__LoopbackIP` in the env file.

## Verify

`pwshclient` logs `Test-AdsRoute` results; `client` logs `State of Server 42.42.42.42.1.1:25000 is: Run`. Read them with `docker compose -f <file> logs -f`. Manually: `docker exec -it routerconsolesample-pwshclient-1 pwsh` then `New-TcSession -Port 25000 | Get-AdsState`.

The env files set `Logging__LogLevel__Default=Warning`; raise it to `Information` or `Debug` to see connection details (see `ads-logging-configuration`).

## Files to adapt together

When changing IPs, ports, subnets or env keys, change these together so that all containers still match: `config-*.env`, `docker-compose.*.yml`, `DockerSamples/ReadMe.md`, `AdsRouterConsoleApp/src/*.env`, `env.txt`, `run-as-docker-container.md`, `run-as-container.md`.
