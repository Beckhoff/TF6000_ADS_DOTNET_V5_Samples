# Run AdsSymbolicServerSample as Docker Container

## Build the container image

Build the container image by changing into the directory where the `Dockerfile` is located and running:

```sh
docker build -t adssymbolicserver .
```

Afterwards `docker image ls` should list the created image:

```sh
REPOSITORY                         TAG             IMAGE ID       CREATED       SIZE
adssymbolicserver                  latest          fcd7a6f61128   2 hours ago   191MB
...
ads-cli-client                     latest          82c1cd797d1e   2 hours ago   191MB
ads-router-console                 latest          9ebe17ebd10e   2 hours ago   192MB
```

## Run the container image

The `AdsSymbolicServerSample` requires an ADS router application to route ADS messages between clients and the server.

The [AdsRouterConsoleApp](/Sources/RouterSamples/AdsRouterConsoleApp) can be executed as a container to serve for that purpose.

> The `AmsRouter__LoopbackIP` and `AmsRouter__LoopbackPort` environment variables used below are evaluated by `Beckhoff.TwinCAT.Ads` version 7.0.415 or later.

### Run the AdsRouterConsoleApp as container

As described in [run-as-docker-container.md](/Sources/RouterSamples/AdsRouterConsoleApp/docs/run-as-docker-container.md) the `AdsRouterConsoleApp` can be run either in the container host network or in a bridged network.

Run the `AdsRouterConsoleApp` in the container host network (from within `Sources/RouterSamples/AdsRouterConsoleApp`):

```sh
docker run \
    -it \
    --rm \
    --name ads-router-console \
    --env-file 'src/settings-host-network.env' \
    --network host \
    ads-router-console
```

Run the `AdsRouterConsoleApp` in a bridged network.
Assigning a fixed `--ip` requires a user-defined network. Its subnet must not overlap with the `172.17.0.0/16` subnet of the default bridge:

```sh
docker network create --subnet 172.18.0.0/16 ads-network
```

```sh
docker run \
    -it \
    --rm \
    --name ads-router-console \
    --env-file 'env.txt' \
    --network ads-network \
    --ip '172.18.0.10' \
    -p 48898:48900 \
    ads-router-console
```

The ADS routing configuration is passed via `--env-file 'env.txt'` in this example.
Have a look at [env.txt](/Sources/RouterSamples/AdsRouterConsoleApp/env.txt) for an example.

### Run the AdsSymbolicServerSample

Depending in which container network the `AdsRouterConsoleApp` is running, the `AdsSymbolicServerSample` must be run either:

- in **container host network**:

```sh
docker run \
    -it \
    --rm \
    --name ads-symbolic-server \
    --network host \
    adssymbolicserver
```

- in **bridged container network**:

```sh
docker run \
    -it \
    --rm \
    --name ads-symbolic-server \
    --network ads-network \
    --ip '172.18.0.20' \
    --env "AmsRouter__LoopbackIP=172.18.0.10" \
    --env "AmsRouter__LoopbackPort=48900" \
    adssymbolicserver
```

### Test with AdsCliClient

You can utilize the [AdsCliClient sample](/Sources/ClientSamples/AdsCli/README.md) to read symbols from the `AdsSymbolicServer`.
Again be aware in which kind of container network the `AdsRouterConsoleApp`, the `AdsSymbolicServer` and the `AdsCliClient` are running.

In case the `AdsRouterConsoleApp` and the `AdsSymbolicServer` are running in the above used bridged network named `ads-network`, the `AdsCliClient` can be run as follows:

```sh
docker run \
    -it \
    --rm \
    --env "AmsConfiguration:LoopbackAddress=172.18.0.10" \
    --env "AmsConfiguration:LoopbackPort=48900" \
    --network ads-network \
    --ip '172.18.0.30' \
    ads-cli-client 55.123.98.42.1.1:25000 'INT' 'MAIN.int1'
```

If all containers utilize the container host network the `AdsCliClient` invocation may look like this:

```sh
docker run \
    -it \
    --rm \
    --network host \
    ads-cli-client 55.123.98.42.1.1:25000 'INT' 'MAIN.int1'
```

In both cases the `AdsCliClient` container should return the current value of `MAIN.int1`, which is initially `42`.
