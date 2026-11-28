using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace TrollArena.Client.Network
{
    // Unity Transport speaks ordinary UDP to this loopback adapter.
    internal sealed class RoomRelayAdapter : IDisposable
    {
        private readonly UdpClient local = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
        private readonly UdpClient remote = new UdpClient(AddressFamily.InterNetwork);
        private volatile bool stopped;
        private readonly Thread worker;
        public int LocalPort => ((IPEndPoint)local.Client.LocalEndPoint).Port;

        public RoomRelayAdapter(string host, int port, byte[] ticket)
        {
            try
            {
                remote.Connect(host, port);
                worker = new Thread(() => Pump(ticket)) { IsBackground = true };
                worker.Start();
            }
            catch { Dispose(); throw; }
        }

        private void Pump(byte[] ticket)
        {
            IPEndPoint player = null;
            try
            {
                while (!stopped)
                {
                    if (local.Client.Poll(2000, SelectMode.SelectRead))
                    {
                        IPEndPoint from = null;
                        var data = local.Receive(ref from);
                        if (player == null) player = from;
                        if (!from.Equals(player)) continue;
                        var wire = new byte[ticket.Length + data.Length];
                        Buffer.BlockCopy(ticket, 0, wire, 0, ticket.Length);
                        Buffer.BlockCopy(data, 0, wire, ticket.Length, data.Length);
                        remote.Send(wire, wire.Length);
                    }
                    while (!stopped && player != null && remote.Available > 0)
                    {
                        IPEndPoint from = null;
                        var data = remote.Receive(ref from);
                        local.Send(data, data.Length, player);
                    }
                }
            }
            catch (ObjectDisposedException) { }
            catch (SocketException e) { if (!stopped) UnityEngine.Debug.LogWarning("Room relay socket: " + e.SocketErrorCode); }
        }

        public void Dispose()
        {
            stopped = true;
            local.Close();
            remote.Close();
        }
    }
}

