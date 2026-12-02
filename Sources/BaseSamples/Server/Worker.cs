using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TwinCAT.Ads.Server;

namespace S60_Server
{

    public class ServerWorker : BackgroundService
    {
        private readonly ILoggerFactory _loggerFactory;

        public ServerWorker(ILoggerFactory loggerFactory)
        {
            _loggerFactory = loggerFactory;
        }

        protected override async Task ExecuteAsync(CancellationToken cancel)
        {
            // Instantiate the server
            AdsSampleServer server = new AdsSampleServer(_loggerFactory);
            // Connect the server and wait for cancel (the host cancels on shutdown, which disconnects the server)
            await server.ConnectServerAndWaitAsync(cancel); 
        }
    }
}
