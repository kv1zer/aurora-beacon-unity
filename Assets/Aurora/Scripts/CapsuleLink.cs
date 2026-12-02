using System;
using System.Net;
using System.Net.Sockets;
using UnityEngine;

namespace Aurora
{
    internal sealed class CapsuleLink : IDisposable
    {
        readonly byte[] packet = new byte[33];
        UdpClient client;
        float due;

        public bool Active => client != null;

        public bool Open(string host, int port)
        {
            Dispose();
            if (!IPAddress.TryParse(host, out var address) || address.AddressFamily != AddressFamily.InterNetwork || port < 1 || port > 65535)
                return false;

            try
            {
                client = new UdpClient();
                client.Connect(address, port);
                return Send(Vector2.zero);
            }
            catch (SocketException)
            {
                Dispose();
                return false;
            }
        }

        public void Tick(float time, Vector2 motion)
        {
            if (!Active || time < due) return;
            due = time + .1f;
            Send(motion);
        }

        bool Send(Vector2 motion)
        {
            try
            {
                Encode(packet, motion);
                client.Send(packet, packet.Length);
                return true;
            }
            catch (SocketException)
            {
                client.Dispose();
                client = null;
                return false;
            }
        }

        public void Dispose()
        {
            if (!Active) return;
            Send(Vector2.zero);
            client?.Dispose();
            client = null;
            due = 0;
        }

        // RTUITLab FutuRIFT UDP frame: one block, two float angles and four reserved bytes.
        internal static void Encode(byte[] frame, Vector2 motion)
        {
            Array.Clear(frame, 0, frame.Length);
            frame[0] = 255;
            frame[1] = 33;
            frame[2] = 12;
            frame[3] = 3;
            var index = 4;
            ushort crc = 58005;
            for (var i = 1; i < index; i++) crc = UpdateCrc(crc, frame[i]);
            AddFloat(motion.x, 5);
            AddFloat(motion.y, 7);
            for (var i = 0; i < 4; i++) Add(0);
            Write((byte)crc);
            Write((byte)(crc >> 8));
            frame[index] = 254;

            void AddFloat(float value, float limit)
            {
                value = float.IsFinite(value) ? Mathf.Clamp(value, -limit, limit) : 0;
                var encoded = BitConverter.SingleToInt32Bits(value);
                for (var i = 0; i < 4; i++) Add((byte)(encoded >> (8 * i)));
            }

            void Add(byte value)
            {
                crc = UpdateCrc(crc, value);
                Write(value);
            }

            void Write(byte value)
            {
                if (value >= 253)
                {
                    frame[index++] = 253;
                    value -= 253;
                }
                frame[index++] = value;
            }
        }

        static ushort UpdateCrc(ushort crc, byte value)
        {
            int nibble = ((crc >> 8) ^ value) & 255;
            nibble ^= nibble >> 4;
            return (ushort)(((crc ^ (nibble << 4) ^ (nibble >> 3)) << 8) ^ ((nibble ^ (nibble << 5)) & 255));
        }
    }
}

