using NUnit.Framework;
using Ryujinx.HLE.HOS.Services.Sockets.Bsd;
using Ryujinx.HLE.HOS.Services.Sockets.Bsd.Impl;
using System.Net;
using System.Net.Sockets;

namespace Ryujinx.Tests.HLE
{
    [NonParallelizable]
    public class BsdContextTests
    {
        [TearDown]
        public void TearDown()
        {
            BsdContext.DisposeAll();
        }

        [Test]
        public void DisposeAllReleasesListenersAndAllowsPidReuse()
        {
            const ulong firstPid = 100;
            const ulong secondPid = 101;
            BsdContext first = BsdContext.GetOrRegister(firstPid);
            BsdContext second = BsdContext.GetOrRegister(secondPid);

            using ManagedSocket listener = new(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            listener.Socket.ExclusiveAddressUse = true;
            listener.Socket.Bind(new IPEndPoint(IPAddress.Loopback, 0));
            listener.Socket.Listen(2);
            IPEndPoint endpoint = listener.LocalEndPoint;

            int fd = first.RegisterFileDescriptor(listener);
            int duplicate = first.DuplicateFileDescriptor(fd);
            Assert.That(first.CloseFileDescriptor(fd), Is.True);
            Assert.That(first.RetrieveSocket(duplicate), Is.SameAs(listener));
            Assert.That(listener.Refcount, Is.EqualTo(1));

            using ManagedSocket other = new(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            int otherFd = second.RegisterFileDescriptor(other);

            BsdContext.DisposeAll();
            BsdContext.DisposeAll();

            Assert.That(first.RetrieveFileDescriptor(duplicate), Is.Null);
            Assert.That(second.RetrieveFileDescriptor(otherFd), Is.Null);
            Assert.That(listener.Refcount, Is.Zero);
            Assert.That(other.Refcount, Is.Zero);
            Assert.That(BsdContext.GetContext(firstPid), Is.Null);
            Assert.That(BsdContext.GetContext(secondPid), Is.Null);
            Assert.That(BsdContext.GetOrRegister(firstPid), Is.Not.SameAs(first));

            using Socket replacement = new(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            replacement.ExclusiveAddressUse = true;
            replacement.Bind(endpoint);
            replacement.Listen(2);
        }

        [Test]
        public void DisposeAllClosesDuplicatedDescriptorsExactlyOnce()
        {
            BsdContext context = BsdContext.GetOrRegister(102);
            using ManagedSocket socket = new(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            int fd = context.RegisterFileDescriptor(socket);
            int duplicate = context.DuplicateFileDescriptor(fd);

            BsdContext.DisposeAll();
            context.Dispose();

            Assert.That(socket.Refcount, Is.Zero);
            Assert.That(context.RetrieveFileDescriptor(fd), Is.Null);
            Assert.That(context.RetrieveFileDescriptor(duplicate), Is.Null);
        }
    }
}
