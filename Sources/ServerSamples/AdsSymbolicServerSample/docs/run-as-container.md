# Run AdsSymbolicServerSample as Docker Container

## Build the container image

Simply build the container image by `cd` into the directory where the `Dockerfile` is located and run the following command:

```sh
docker build -t adssymbolicserver .
```

Afterwards `docker image ls` should list the created image:

```sh
REPOSITORY                         TAG             IMAGE ID       CREATED       SIZE
adssymbolicserver                  latest          fcd7a6f61128   2 hours ago   191MB
...
ads-cli                            latest          82c1cd797d1e   2 hours ago   191MB
ads-router-console                 latest          9ebe17ebd10e   2 hours ago   192MB
```

## Run the container image

The `AdsSymbolicServerSample` requires an ADS router application to route ADS messages between clients and the server.

The [AdsRouterConsoleApp](/Sources/RouterSamples/AdsRouterConsoleApp) can be executed as a container to serve for that purpose:

### Run the AdsRouterConsoleApp as container

As described in [run-as-docker-container.md](/Sources/RouterSamples/AdsRouterConsoleApp/docs/run-as-docker-container.md) the `AdsRouterConsoleApp` can be run either in a bridged or container host network:

Run the `AdsRouterConsoleApp` in the container host network:

```sh
docker run \
    -it \
    --rm \
    --name ads-router-console \
    --env-file 'env.txt' \
    --network host \
    ads-router-console
```

Running the AdsRouterConsoleApp in a bridged network:

```sh
docker run \
    -it \
    --rm \
    --name ads-router-console \
    --env-file 'env.txt' \
    --network ads-network \
    --ip '172.17.0.10' \
    -p 48898:48900 \
    ads-router-console
```

Be aware of a feasible ADS routing configuration which is passed via `--env-file 'env.txt'` in this example.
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
    --ip '172.17.0.20' \
    --env "ENV_AmsConfiguration__LoopbackAddress=172.17.0.10" \
    --env "ENV_AmsConfiguration__LoopbackPort=48900" \
    adssymbolicserver
```

### Test with AdsCliClient

You can utilize the [AdsCliClient sample](/Sources/ClientSamples/AdsCli/README.md) to read symbols from the `AdsSymbolicServer`.
Again be aware in which kind of container network the `AdsRouteConsoleApp`, the `AdsSymbolicServer` and the `AdsCliClient` are running.

In case the `AdsRouteConsoleApp` and the `AdsSymbolicServer` are running in the above used bridged network named `ads-network`, the `AdsCliClient` can be run as follows:

```sh
docker run \
-it \
--rm \
--env "AmsConfiguration:LoopbackAddress=172.17.0.10" \
--env "AmsConfiguration:LoopbackPort=48900" \
--network ads-network \
--ip '172.17.0.30' \
ads-cli 55.123.98.42.1.1:25000 'INT' 'MAIN.int1'
```

If all containers utilize the container host network the `AdsCliClient` invokation may look like this:

```sh
docker run \
-it \
--rm \
--network host \
ads-cli 55.123.98.42.1.1:25000 'INT' 'MAIN.int1'
```

In both cases the AdsCliClient container should return 