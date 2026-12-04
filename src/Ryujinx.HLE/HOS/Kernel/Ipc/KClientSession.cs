using Ryujinx.Common.Logging;
using Ryujinx.HLE.HOS.Kernel.Common;
using Ryujinx.HLE.HOS.Kernel.Process;
using Ryujinx.HLE.HOS.Kernel.Threading;
using Ryujinx.Horizon.Common;
using System;
using System.Diagnostics;
using System.Threading;

namespace Ryujinx.HLE.HOS.Kernel.Ipc
{
    class KClientSession : KSynchronizationObject
    {
        internal static readonly bool BsdTraceEnabled = Environment.GetEnvironmentVariable("RYUJINX_BSD_IPC_TRACE") == "1";
        private static int _bsdTraceSamples;

        public KProcess CreatorProcess { get; }

        private readonly KSession _parent;

        public ChannelState State { get; set; }

        public KClientPort ParentPort { get; }

        public KClientSession(KernelContext context, KSession parent, KClientPort parentPort) : base(context)
        {
            _parent = parent;
            ParentPort = parentPort;

            parentPort?.IncrementReferenceCount();

            State = ChannelState.Open;

            CreatorProcess = KernelStatic.GetCurrentProcess();
            CreatorProcess.IncrementReferenceCount();
        }

        public Result SendSyncRequest(ulong customCmdBuffAddr = 0, ulong customCmdBuffSize = 0)
        {
            KThread currentThread = KernelStatic.GetCurrentThread();

            KSessionRequest request = new(currentThread, customCmdBuffAddr, customCmdBuffSize);

            if (BsdTraceEnabled && _parent.ServerSession.TraceBsd && Volatile.Read(ref _bsdTraceSamples) < 1024)
            {
                request.BsdTrace = new BsdIpcTrace();
            }

            KernelContext.CriticalSection.Enter();

            currentThread.SignaledObj = null;
            currentThread.ObjSyncResult = Result.Success;

            Result result = _parent.ServerSession.EnqueueRequest(request);

            KernelContext.CriticalSection.Leave();

            if (result == Result.Success)
            {
                result = currentThread.ObjSyncResult;
            }

            if (request.BsdTrace is BsdIpcTrace trace)
            {
                long end = Stopwatch.GetTimestamp();

                if (Interlocked.Increment(ref _bsdTraceSamples) <= 1024)
                {
                    Logger.Info?.Print(LogClass.ServiceBsd, FormattableString.Invariant(
                        $"BSD_IPC start={trace.Start} frequency={Stopwatch.Frequency} receive={trace.Receive} service_start={trace.ServiceStart} service_end={trace.ServiceEnd} reply={trace.Reply} wake={trace.Wake} end={end} result={result}"));
                }
            }

            return result;
        }

        public Result SendAsyncRequest(KWritableEvent asyncEvent, ulong customCmdBuffAddr = 0, ulong customCmdBuffSize = 0)
        {
            KThread currentThread = KernelStatic.GetCurrentThread();

            KSessionRequest request = new(currentThread, customCmdBuffAddr, customCmdBuffSize, asyncEvent);

            KernelContext.CriticalSection.Enter();

            Result result = _parent.ServerSession.EnqueueRequest(request);

            KernelContext.CriticalSection.Leave();

            return result;
        }

        public void DisconnectFromPort()
        {
            if (ParentPort != null)
            {
                ParentPort.Disconnect();
                ParentPort.DecrementReferenceCount();
            }
        }

        protected override void Destroy()
        {
            _parent.DisconnectClient();
            _parent.DecrementReferenceCount();
        }
    }
}
