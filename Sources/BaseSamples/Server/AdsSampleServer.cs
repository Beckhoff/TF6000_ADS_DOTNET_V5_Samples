using Microsoft.Extensions.Logging;
using System;
using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TwinCAT.Ads;
using TwinCAT.Ads.Server;

namespace S60_Server
{
    /*
     * Extend the AdsServer class to implement your own ADS server.
     */
    public class AdsSampleServer : AdsServer
    {
        /// <summary>
        /// Fixed ADS Port (to be changed ...)
        /// </summary>
        /// <remarks>
        /// User Server Ports must be in between
        /// AmsPortRange.CUSTOMER_FIRST (25000) <= PORT <= AmsPort.CUSTOMER_LAST (25999)
        /// or
        /// AmsPortRange.CUSTOMERPRIVATE_FIRST (26000) <= PORT <= AmsPort.CUSTOMERPRIVATE_LAST (26999)
        /// to not conflict with Beckhoff prereserved servers!
        /// see https://infosys.beckhoff.com/content/1033/tc3_ads.net/9408352011.html?id=1801810347107555608
        /// </remarks>
        const ushort ADS_PORT = 26000;

        /// <summary>
        /// Fixed Name for the ADS Port (change this ...)
        /// </summary>
        /// <remarks>Returned by ReadDeviceInfo, which transports at most 15 characters.</remarks>
        const string ADS_PORT_NAME = "AdsSampleServer";

        /// <summary>
        /// IndexGroup of the 4 byte data buffer (Read, Write, ReadWrite, Notifications)
        /// </summary>
        public const uint IG_DATA = 0x10000;

        /// <summary>
        /// IndexGroup that only accepts a 4 byte write (used by the PLC sample)
        /// </summary>
        public const uint IG_PLC_COUNTER = 0x20000;

        /// <summary>
        /// Some simple data / ProcessImage
        /// </summary>
        private readonly byte[] _dataBuffer = { 1, 2, 3, 4 };

        /// <summary>
        /// Synchronizes the access to the data buffer (the handlers can be called concurrently)
        /// </summary>
        private readonly object _sync = new object();

        /// <summary>
        /// Ads State
        /// </summary>
        private AdsState _adsState = AdsState.Run;
        /// <summary>
        /// Device State
        /// </summary>
        private ushort _deviceState = 0;

        /// <summary>
        /// Notification dictionary, thread safe
        /// </summary>
        private readonly ConcurrentDictionary<uint, NotificationRequestEntry> _notificationTable = new ConcurrentDictionary<uint, NotificationRequestEntry>();

        /// <summary>
        /// Last notification handle (handles start with 1)
        /// </summary>
        private int _lastNotificationHandle = 0;

        /// <summary>
        /// Logger
        /// </summary>
        private readonly ILogger _logger;

        /* Instantiate an ADS server with a fix ADS port assigned by the ADS router.
         * The logger factory is passed to the base class, so that the AdsServer itself logs too.
        */
        public AdsSampleServer(ILoggerFactory loggerFactory) : base(ADS_PORT, ADS_PORT_NAME, loggerFactory)
        {
            base.serverVersion = new Version(0, 0, 1);
            _logger = loggerFactory?.CreateLogger<AdsSampleServer>();
        }

        protected override void OnConnected()
        {
            base.OnConnected();
            _logger?.LogInformation("AdsSampleServer listening on {Address}", this.ServerAddress);
        }

        /* Overwrite the indication handlers of the AdsServer class for the services your ADS server
         * provides. They are called upon incoming requests. Indications that are not overwritten in
         * this class return the ADS DeviceServiceNotSupported error code to the requester.
         */

        /* Handler function for Write Indication */
        protected override async Task<ResultWrite> OnWriteAsync(AmsAddress address, uint invokeId, uint indexGroup, uint indexOffset, ReadOnlyMemory<byte> writeData, CancellationToken cancel)
        {
            _logger?.LogDebug("OnWriteAsync(IG:{IndexGroup:x}, IO:{IndexOffset:x}, Length:{Length})", indexGroup, indexOffset, writeData.Length);

            switch (indexGroup)     /* use index group (and offset) to distinguish between the services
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
                    _logger?.LogInformation("PLC Counter: {Count}", value);
                    return ResultWrite.CreateSuccess();

                default: /* other services are not supported */
                    return ResultWrite.CreateError(AdsErrorCode.DeviceInvalidGroup);
            }
        }

        /* Handler function for Read Indication */
        protected override Task<ResultReadBytes> OnReadAsync(AmsAddress address, uint invokeId, uint indexGroup, uint indexOffset, int readLength, CancellationToken cancel)
        {
            _logger?.LogDebug("OnReadAsync(IG:{IndexGroup:x}, IO:{IndexOffset:x}, Length:{Length})", indexGroup, indexOffset, readLength);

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

        /* Handler function for ReadWrite Indication */
        protected override Task<ResultReadWriteBytes> OnReadWriteAsync(AmsAddress address, uint invokeId, uint indexGroup, uint indexOffset, int readLength, ReadOnlyMemory<byte> writeData, CancellationToken cancel)
        {
            _logger?.LogDebug("OnReadWriteAsync(IG:{IndexGroup:x}, IO:{IndexOffset:x}, ReadLen:{ReadLength}, WriteLen:{WriteLength})", indexGroup, indexOffset, readLength, writeData.Length);

            /* Distinguish between services like in OnWriteAsync */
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

        /* Handler function for ReadDeviceState Indication */
        protected override Task<ResultReadDeviceState> OnReadDeviceStateAsync(AmsAddress address, uint invokeId, CancellationToken cancel)
        {
            _logger?.LogDebug("OnReadDeviceStateAsync()");

            StateInfo state = new StateInfo(_adsState, _deviceState);
            ResultReadDeviceState result = ResultReadDeviceState.CreateSuccess(state);
            return Task.FromResult(result);
        }

        /* Handler function for WriteControl Indication */
        protected override Task<ResultAds> OnWriteControlAsync(AmsAddress sender, uint invokeId, AdsState adsState, ushort deviceState, ReadOnlyMemory<byte> data, CancellationToken cancel)
        {
            _logger?.LogDebug("OnWriteControlAsync(AdsState:{AdsState}, DeviceState:{DeviceState}, Length:{Length})", adsState, deviceState, data.Length);

            // Set requested ADS and device status

            _adsState = adsState;
            _deviceState = deviceState;

            ResultAds result = ResultAds.CreateSuccess();
            return Task.FromResult(result);
        }

        /* Handler function for AddDeviceNotification Indication */
        protected override Task<ResultHandle> OnAddDeviceNotificationAsync(AmsAddress sender, uint invokeId, uint indexGroup, uint indexOffset, int dataLength, AmsAddress receiver, NotificationSettings settings, CancellationToken cancel)
        {
            _logger?.LogDebug("OnAddDeviceNotificationAsync(IG:{IndexGroup:x}, IO:{IndexOffset:x}, Length:{Length})", indexGroup, indexOffset, dataLength);

            if (indexGroup != IG_DATA)
                return Task.FromResult(ResultHandle.CreateError(AdsErrorCode.DeviceInvalidGroup));

            if (indexOffset + dataLength > _dataBuffer.Length)
                return Task.FromResult(ResultHandle.CreateError(AdsErrorCode.DeviceInvalidSize));

            /* Create a new notification entry an store it in the notification table.
             * The notifications are sent to the 'receiver' address (see SendNotificationsAsync).
             */
            uint handle = (uint)Interlocked.Increment(ref _lastNotificationHandle);
            _notificationTable[handle] = new NotificationRequestEntry(receiver, indexGroup, indexOffset, dataLength, settings);
            return Task.FromResult(ResultHandle.CreateSuccess(handle));
        }

        /* Handler function for DeleteDeviceNotification Indication */
        protected override Task<ResultAds> OnDeleteDeviceNotificationAsync(AmsAddress sender, uint invokeId, uint hNotification, CancellationToken cancel)
        {
            _logger?.LogDebug("OnDeleteDeviceNotificationAsync(Handle:{Handle})", hNotification);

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
                    _logger?.LogWarning("Notification {Handle} to {Receiver} failed with {Error}, removing it", pair.Key, entry.Receiver, result);
                    _notificationTable.TryRemove(pair.Key, out _);
                }
            }
        }

        /* Handler function for DeviceNotification Indication */
        protected override Task<ResultAds> OnDeviceNotificationAsync(AmsAddress sender, NotificationSamplesStamp[] stampHeaders, CancellationToken cancel)
        {
            _logger?.LogDebug("OnDeviceNotificationAsync(Address:{Address}, NumStampHeaders:{Count})", sender, stampHeaders.Length);

            /*
             * Call notification handlers.
             */
            return Task.FromResult(ResultAds.CreateSuccess());
        }
        
        /* A server that also sends requests (e.g. to itself or to other ADS devices) receives the responses in the
         * On*ConfirmationAsync handlers. They are not necessary for implementing an AdsServer; see
         * ServerSamples/AdsServerSample for an example.
         */
    }

    /// <summary>
    /// AdsSampleServer Notification request entry
    /// </summary>
    /// <param name="Receiver">The address the notifications are sent to.</param>
    /// <param name="IndexGroup">The requested index group.</param>
    /// <param name="IndexOffset">The requested index offset.</param>
    /// <param name="Length">The number of bytes to send.</param>
    /// <param name="Settings">The notification settings (transmission mode, cycle time, max delay).</param>
    internal sealed record NotificationRequestEntry(AmsAddress Receiver, uint IndexGroup, uint IndexOffset, int Length, NotificationSettings Settings);
}