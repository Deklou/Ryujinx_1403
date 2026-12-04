using Ryujinx.HLE.HOS.Kernel.Process;
using Ryujinx.HLE.HOS.Kernel.Threading;
using System.Diagnostics;

namespace Ryujinx.HLE.HOS.Kernel.Ipc
{
    sealed class BsdIpcTrace
    {
        public long Start { get; } = Stopwatch.GetTimestamp();
        public long Receive { get; set; }
        public long ServiceStart { get; set; }
        public long ServiceEnd { get; set; }
        public long Reply { get; set; }
        public long Wake { get; set; }
    }

    class KSessionRequest
    {
        public KBufferDescriptorTable BufferDescriptorTable { get; }

        public KThread ClientThread { get; }

        public KProcess ServerProcess { get; set; }

        internal BsdIpcTrace BsdTrace { get; set; }

        public KWritableEvent AsyncEvent { get; }

        public ulong CustomCmdBuffAddr { get; }
        public ulong CustomCmdBuffSize { get; }

        public KSessionRequest(
            KThread clientThread,
            ulong customCmdBuffAddr,
            ulong customCmdBuffSize,
            KWritableEvent asyncEvent = null)
        {
            ClientThread = clientThread;
            CustomCmdBuffAddr = customCmdBuffAddr;
            CustomCmdBuffSize = customCmdBuffSize;
            AsyncEvent = asyncEvent;

            BufferDescriptorTable = new KBufferDescriptorTable();
        }
    }
}
