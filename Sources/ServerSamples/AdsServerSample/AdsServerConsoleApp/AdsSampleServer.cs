using System;
using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using TwinCAT.Ads;
using TwinCAT.Ads.Server;

namespace TestServer
{
    /*
     * Extend the AdsServer class to implement your own ADS server.
     */
    public class AdsSampleServer : AdsServer
    {
        /// <summary>
        /// IndexGroup of the 4 byte data buffer (Read, Write, ReadWrite, Notifications)
        /// </summary>
        public const uint IG_DATA = 0x10000;

        /// <summary>
        /// IndexGroup that only accepts a 4 byte write (used by the PLC sample)
        /// </summary>
        public const uint IG_PLC_COUNTER = 0x20000;

        private readonly byte[] _dataBuffer = { 1, 2, 3, 4 };
        private readonly object _sync = new object();

        private AdsState _localAdsState = AdsState.Run;
        private ushort _localDeviceState = 0;

        private readonly ConcurrentDictionary<uint, NotificationRequestEntry> _notificationTable = new ConcurrentDictionary<uint, NotificationRequestEntry>();
        private int _lastNotificationHandle = 0;

        private readonly ILogger _logger;

        /* Instantiate an ADS server with a fix ADS port.
         * The logger factory is passed to the base class, so that the AdsServer itself logs too.
         * The port name is returned by ReadDeviceInfo, which transports at most 15 characters.
         */
        public AdsSampleServer(ushort port, string portName, ILoggerFactory loggerFactory) : base(port, portName, loggerFactory)
        {
            serverVersion = new Version(1, 0, 0);
            _logger = loggerFactory.CreateLogger(portName);
        }

        /*
         * Instantiate an ADS server with an unfixed ADS port assigned by the ADS router.
         */
        public AdsSampleServer(string portName, ILoggerFactory loggerFactory) : base(portName, loggerFactory)
        {
            serverVersion = new Version(1, 0, 0);
            _logger = loggerFactory.CreateLogger(portName);
        }

        protected override void OnConnected()
        {
            base.OnConnected();
            _logger.LogInformation("Server '{Server}', Address: {Address} connected!", ServerName, ServerAddress);
        }

        /* Overwrite the indication handlers of the AdsServer class for the services your ADS server
         * provides. They are called upon incoming requests. All handlers that are not overwritten in
         * this class return the ADS DeviceServiceNotSupported error code to the requester.
         * This server replies on: ReadDeviceInfo (base class), Read, Write, ReadWrite, ReadState, WriteControl
         * and Add/DeleteDeviceNotification requests.
         */

        protected override async Task<ResultWrite> OnWriteAsync(AmsAddress sender, uint invokeId, uint indexGroup, uint indexOffset, ReadOnlyMemory<byte> writeData, CancellationToken cancel)
        {
            _logger.LogDebug("Write(Address: {Address}, InvokeId: {InvokeId}, IG: {IndexGroup:x}, IO: {IndexOffset:x}, Length: {Length})", sender, invokeId, indexGroup, indexOffset, writeData.Length);

            switch (indexGroup) /* use index group (and offset) to distinguish between the services
                                    of this server */
            {
                case IG_DATA:
                    if (indexOffset + writeData.Length > _dataBuffer.Length)
                        return ResultWrite.CreateError(AdsErrorCode.DeviceInvalidSize);

                    lock (_sync)
                    {
                        writeData.Span.CopyTo(_dataBuffer.AsSpan((int)indexOffset));
                    }
                    await SendNotificationsAsync(cancel);
                    return ResultWrite.CreateSuccess();

                case IG_PLC_COUNTER: /* used for the PLC Sample */
                    if (writeData.Length != 4)
                        return ResultWrite.CreateError(AdsErrorCode.DeviceInvalidSize);

                    uint value = BinaryPrimitives.ReadUInt32LittleEndian(writeData.Span);
                    _logger.LogInformation("PLC Counter: {Count}", value);
                    return ResultWrite.CreateSuccess();

                default: /* other services are not supported */
                    return ResultWrite.CreateError(AdsErrorCode.DeviceInvalidGroup);
            }
        }

        protected override Task<ResultReadBytes> OnReadAsync(AmsAddress sender, uint invokeId, uint indexGroup, uint indexOffset, int readLength, CancellationToken cancel)
        {
            _logger.LogDebug("Read(Address: {Address}, InvokeId: {InvokeId}, IG: {IndexGroup:x}, IO: {IndexOffset:x}, Length: {Length})", sender, invokeId, indexGroup, indexOffset, readLength);

            /* Distinguish between services like in OnWriteAsync */
            if (indexGroup != IG_DATA)
                return Task.FromResult(ResultReadBytes.CreateError(AdsErrorCode.DeviceInvalidGroup));

            if (indexOffset + readLength > _dataBuffer.Length)
                return Task.FromResult(ResultReadBytes.CreateError(AdsErrorCode.DeviceInvalidSize));

            byte[] data;
            lock (_sync)
            {
                // Return a copy, the buffer can be changed by a concurrent write
                data = _dataBuffer.AsSpan((int)indexOffset, readLength).ToArray();
            }
            return Task.FromResult(ResultReadBytes.CreateSuccess(data));
        }

        protected override Task<ResultReadWriteBytes> OnReadWriteAsync(AmsAddress sender, uint invokeId, uint indexGroup, uint indexOffset, int readLength, ReadOnlyMemory<byte> writeData, CancellationToken cancel)
        {
            _logger.LogDebug("ReadWrite(Address: {Address}, InvokeId: {InvokeId}, IG: {IndexGroup:x}, IO: {IndexOffset:x}, ReadLen: {ReadLength}, WriteLen: {WriteLength})", sender, invokeId, indexGroup, indexOffset, readLength, writeData.Length);

            if (indexGroup != IG_DATA)
                return Task.FromResult(ResultReadWriteBytes.CreateError(AdsErrorCode.DeviceInvalidGroup));

            if (readLength != _dataBuffer.Length || writeData.Length != _dataBuffer.Length)
                return Task.FromResult(ResultReadWriteBytes.CreateError(AdsErrorCode.DeviceInvalidSize));

            // Exchange: return the old buffer content and store the written data
            byte[] oldData;
            lock (_sync)
            {
                oldData = _dataBuffer.ToArray();
                writeData.Span.CopyTo(_dataBuffer);
            }
            return Task.FromResult(ResultReadWriteBytes.CreateSuccess(oldData));
        }

        protected override Task<ResultReadDeviceState> OnReadDeviceStateAsync(AmsAddress sender, uint invokeId, CancellationToken cancel)
        {
            _logger.LogDebug("ReadState(Address: {Address}, InvokeId: {InvokeId})", sender, invokeId);

            ResultReadDeviceState result = ResultReadDeviceState.CreateSuccess(new StateInfo(_localAdsState, _localDeviceState));
            return Task.FromResult(result);
        }

        protected override Task<ResultAds> OnWriteControlAsync(AmsAddress sender, uint invokeId, AdsState adsState, ushort deviceState, ReadOnlyMemory<byte> data, CancellationToken cancel)
        {
            _logger.LogDebug("WriteControl(Address: {Address}, InvokeId: {InvokeId}, AdsState: {AdsState}, DeviceState: {DeviceState}, Length: {Length})", sender, invokeId, adsState, deviceState, data.Length);

            // Set requested ADS and device status
            _localAdsState = adsState;
            _localDeviceState = deviceState;

            // Send a response to the requester
            return Task.FromResult(ResultAds.CreateSuccess());
        }

        protected override Task<ResultHandle> OnAddDeviceNotificationAsync(AmsAddress sender, uint invokeId, uint indexGroup, uint indexOffset, int dataLength, AmsAddress receiver, NotificationSettings settings, CancellationToken cancel)
        {
            _logger.LogDebug("AddDeviceNotification(Address: {Address}, InvokeId: {InvokeId}, IG: {IndexGroup:x}, IO: {IndexOffset:x}, Length: {Length})", sender, invokeId, indexGroup, indexOffset, dataLength);

            if (indexGroup != IG_DATA)
                return Task.FromResult(ResultHandle.CreateError(AdsErrorCode.DeviceInvalidGroup));

            if (indexOffset + dataLength > _dataBuffer.Length)
                return Task.FromResult(ResultHandle.CreateError(AdsErrorCode.DeviceInvalidSize));

            /* Create a new notification entry and store it in the notification table.
             * The notifications are sent to the 'receiver' address (see SendNotificationsAsync).
             */
            uint handle = (uint)Interlocked.Increment(ref _lastNotificationHandle);
            _notificationTable[handle] = new NotificationRequestEntry(receiver, indexGroup, indexOffset, dataLength, settings);
            return Task.FromResult(ResultHandle.CreateSuccess(handle));
        }

        protected override Task<ResultAds> OnDeleteDeviceNotificationAsync(AmsAddress sender, uint invokeId, uint hNotification, CancellationToken cancel)
        {
            _logger.LogDebug("DeleteDeviceNotification(Address: {Address}, InvokeId: {InvokeId}, Handle: {Handle})", sender, invokeId, hNotification);

            /* check if the requested notification handle is still in the notification table */
            ResultAds result = _notificationTable.TryRemove(hNotification, out _)
                ? ResultAds.CreateSuccess()
                : ResultAds.CreateError(AdsErrorCode.DeviceNotifyHandleInvalid); // unknown handle

            return Task.FromResult(result);
        }

        /// <summary>
        /// Sends the current data to all registered notifications.
        /// </summary>
        /// <remarks>
        /// This sample sends on every write to <see cref="IG_DATA"/> (OnChange). A complete implementation evaluates the
        /// <see cref="NotificationSettings"/> of each entry (Cyclic / OnChange, CycleTime, MaxDelay) and also sends the current
        /// value once after registering.
        /// </remarks>
        private async Task SendNotificationsAsync(CancellationToken cancel)
        {
            foreach (KeyValuePair<uint, NotificationRequestEntry> pair in _notificationTable)
            {
                NotificationRequestEntry entry = pair.Value;
                byte[] data;
                lock (_sync)
                {
                    data = _dataBuffer.AsSpan((int)entry.IndexOffset, entry.Length).ToArray();
                }

                NotificationDataSample sample = new NotificationDataSample(pair.Key, data);
                NotificationSamplesStamp stamp = new NotificationSamplesStamp(DateTimeOffset.Now, new[] { sample });
                AdsErrorCode result = await DeviceNotificationRequestAsync(entry.Receiver, 0, 1, new[] { stamp }, cancel);

                if (result != AdsErrorCode.NoError)
                {
                    // The receiver is gone (e.g. the client was closed without deleting the notification)
                    _logger.LogWarning("Notification {Handle} to {Receiver} failed with {Error}, removing it", pair.Key, entry.Receiver, result);
                    _notificationTable.TryRemove(pair.Key, out _);
                }
            }
        }

        protected override Task<ResultAds> OnDeviceNotificationAsync(AmsAddress sender, NotificationSamplesStamp[] stampHeaders, CancellationToken cancel)
        {
            /*
             * Called when this server receives notifications, e.g. for a notification it registered itself
             * with TriggerAddDeviceNotificationRequestAsync (see AdsServerTester).
             */
            _logger.LogInformation("Received Device Notification (Address: {Address}, Headers: {Count})", sender, stampHeaders.Length);
            return Task.FromResult(ResultAds.CreateSuccess());
        }

        /* Overwritten confirmation methods of the AdsServer class for the requests your ADS server
         * sends. They are called upon incoming responses. These sample implementations only add a log message.
         *
         * In common, it is not necessary to overload the virtual Confirmation methods!
         */
        protected override Task<AdsErrorCode> OnReadDeviceStateConfirmationAsync(AmsAddress sender, uint invokeId, AdsErrorCode result, AdsState adsState, ushort deviceState, CancellationToken cancel)
        {
            _logger.LogInformation("Received Read State Confirmation (Address: {Address}, InvokeId: {InvokeId}, Result: {Result}, State: {AdsState}, DeviceState: {DeviceState})", sender, invokeId, result, adsState, deviceState);
            return base.OnReadDeviceStateConfirmationAsync(sender, invokeId, result, adsState, deviceState, cancel);
        }

        protected override Task<AdsErrorCode> OnReadConfirmationAsync(AmsAddress sender, uint invokeId, AdsErrorCode result, ReadOnlyMemory<byte> readData, CancellationToken cancel)
        {
            _logger.LogInformation("Received Read Confirmation (Address: {Address}, InvokeId: {InvokeId}, Result: {Result}, Length: {Length})", sender, invokeId, result, readData.Length);
            return base.OnReadConfirmationAsync(sender, invokeId, result, readData, cancel);
        }

        protected override Task<AdsErrorCode> OnWriteConfirmationAsync(AmsAddress sender, uint invokeId, AdsErrorCode result, CancellationToken cancel)
        {
            _logger.LogInformation("Received Write Confirmation (Address: {Address}, InvokeId: {InvokeId}, Result: {Result})", sender, invokeId, result);
            return base.OnWriteConfirmationAsync(sender, invokeId, result, cancel);
        }

        protected override Task<AdsErrorCode> OnReadDeviceInfoConfirmationAsync(AmsAddress sender, uint invokeId, AdsErrorCode result, string name, AdsVersion version, CancellationToken cancel)
        {
            _logger.LogInformation("Received Read Device Info Confirmation (Address: {Address}, InvokeId: {InvokeId}, Result: {Result}, Name: {Name}, Version: {Version})", sender, invokeId, result, name, version);
            return base.OnReadDeviceInfoConfirmationAsync(sender, invokeId, result, name, version, cancel);
        }

        protected override Task<AdsErrorCode> OnWriteControlConfirmationAsync(AmsAddress sender, uint invokeId, AdsErrorCode result, CancellationToken cancel)
        {
            _logger.LogInformation("Received Write Control Confirmation (Address: {Address}, InvokeId: {InvokeId}, Result: {Result})", sender, invokeId, result);
            return base.OnWriteControlConfirmationAsync(sender, invokeId, result, cancel);
        }

        protected override Task<AdsErrorCode> OnAddDeviceNotificationConfirmationAsync(AmsAddress rAddr, uint invokeId, AdsErrorCode result, uint notificationHandle, CancellationToken cancel)
        {
            _logger.LogInformation("Received Add Device Notification Confirmation (Address: {Address}, InvokeId: {InvokeId}, Result: {Result}, Handle: {Handle})", rAddr, invokeId, result, notificationHandle);
            return base.OnAddDeviceNotificationConfirmationAsync(rAddr, invokeId, result, notificationHandle, cancel);
        }

        protected override Task<AdsErrorCode> OnDeleteDeviceNotificationConfirmationAsync(AmsAddress sender, uint invokeId, AdsErrorCode result, CancellationToken cancel)
        {
            _logger.LogInformation("Received Delete Device Notification Confirmation (Address: {Address}, InvokeId: {InvokeId}, Result: {Result})", sender, invokeId, result);
            return base.OnDeleteDeviceNotificationConfirmationAsync(sender, invokeId, result, cancel);
        }

        protected override Task<AdsErrorCode> OnReadWriteConfirmationAsync(AmsAddress sender, uint invokeId, AdsErrorCode result, ReadOnlyMemory<byte> readData, CancellationToken cancel)
        {
            _logger.LogInformation("Received Read Write Confirmation (Address: {Address}, InvokeId: {InvokeId}, Result: {Result}, Length: {Length})", sender, invokeId, result, readData.Length);
            return base.OnReadWriteConfirmationAsync(sender, invokeId, result, readData, cancel);
        }

        /* Requests sent by the server itself (used by the AdsServerTester). The responses arrive
         * in the confirmation handlers above.
         */
        private int _invokeId = 0;

        private uint NextInvokeId() => (uint)Interlocked.Increment(ref _invokeId);

        public Task<AdsErrorCode> TriggerReadDeviceInfoRequestAsync(AmsAddress target, CancellationToken cancel)
        {
            return ReadDeviceInfoRequestAsync(target, NextInvokeId(), cancel);
        }

        public Task<AdsErrorCode> TriggerReadRequestAsync(AmsAddress target, uint indexGroup, uint indexOffset, int readLength, CancellationToken cancel)
        {
            return ReadRequestAsync(target, NextInvokeId(), indexGroup, indexOffset, readLength, cancel);
        }

        public Task<AdsErrorCode> TriggerWriteRequestAsync(AmsAddress target, uint indexGroup, uint indexOffset, ReadOnlyMemory<byte> data, CancellationToken cancel)
        {
            return WriteRequestAsync(target, NextInvokeId(), indexGroup, indexOffset, data, cancel);
        }

        public Task<AdsErrorCode> TriggerReadStateRequestAsync(AmsAddress target, CancellationToken cancel)
        {
            return ReadDeviceStateRequestAsync(target, NextInvokeId(), cancel);
        }

        public Task<AdsErrorCode> TriggerWriteControlRequestAsync(AmsAddress target, AdsState state, ushort deviceState, ReadOnlyMemory<byte> data, CancellationToken cancel)
        {
            return WriteControlRequestAsync(target, NextInvokeId(), state, deviceState, data, cancel);
        }

        public Task<AdsErrorCode> TriggerAddDeviceNotificationRequestAsync(AmsAddress target, uint indexGroup, uint indexOffset, int dataLength, NotificationSettings settings, CancellationToken cancel)
        {
            return AddDeviceNotificationRequestAsync(target, NextInvokeId(), indexGroup, indexOffset, dataLength, settings, cancel);
        }

        public Task<AdsErrorCode> TriggerDeleteDeviceNotificationRequestAsync(AmsAddress target, uint handle, CancellationToken cancel)
        {
            return DeleteDeviceNotificationRequestAsync(target, NextInvokeId(), handle, cancel);
        }

        public Task<AdsErrorCode> TriggerReadWriteRequestAsync(AmsAddress target, uint indexGroup, uint indexOffset, int readLength, ReadOnlyMemory<byte> data, CancellationToken cancel)
        {
            return ReadWriteRequestAsync(target, NextInvokeId(), indexGroup, indexOffset, readLength, data, cancel);
        }
    }
}
