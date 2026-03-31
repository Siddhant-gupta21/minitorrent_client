using System;
using System.Buffers.Binary;
using System.Text;

namespace MiniTorrent
{
    public static class Message
    {
        private const string Protocol = "BitTorrent protocol";

        public static byte[] BuildHandshake(byte[] infoHash, byte[] peerId)
        {
            var buffer = new byte[68];

            buffer[0] = 19;

            Encoding.ASCII.GetBytes(Protocol)
                .CopyTo(buffer, 1);

            // reserved (8 bytes already zero)

            infoHash.CopyTo(buffer, 28);

            peerId.CopyTo(buffer, 48);

            return buffer;
        }

        public static byte[] BuildKeepAlive()
        {
            return new byte[4];
        }

        public static byte[] BuildChoke()
        {
            var buf = new byte[5];
            BinaryPrimitives.WriteUInt32BigEndian(buf, 1);
            buf[4] = 0;
            return buf;
        }

        public static byte[] BuildUnchoke()
        {
            var buf = new byte[5];
            BinaryPrimitives.WriteUInt32BigEndian(buf, 1);
            buf[4] = 1;
            return buf;
        }

        public static byte[] BuildInterested()
        {
            var buf = new byte[5];
            BinaryPrimitives.WriteUInt32BigEndian(buf, 1);
            buf[4] = 2;
            return buf;
        }

        public static byte[] BuildUninterested()
        {
            var buf = new byte[5];
            BinaryPrimitives.WriteUInt32BigEndian(buf, 1);
            buf[4] = 3;
            return buf;
        }

        public static byte[] BuildHave(int pieceIndex)
        {
            var buf = new byte[9];

            BinaryPrimitives.WriteUInt32BigEndian(buf.AsSpan(0,4), 5);
            buf[4] = 4;

            BinaryPrimitives.WriteUInt32BigEndian(buf.AsSpan(5,4), (uint)pieceIndex);

            return buf;
        }

        public static byte[] BuildRequest(int index, int begin, int length)
        {
            var buf = new byte[17];

            BinaryPrimitives.WriteUInt32BigEndian(buf.AsSpan(0,4), 13);
            buf[4] = 6;

            BinaryPrimitives.WriteUInt32BigEndian(buf.AsSpan(5,4), (uint)index);
            BinaryPrimitives.WriteUInt32BigEndian(buf.AsSpan(9,4), (uint)begin);
            BinaryPrimitives.WriteUInt32BigEndian(buf.AsSpan(13,4), (uint)length);

            return buf;
        }

        public static byte[] BuildCancel(int index, int begin, int length)
        {
            var buf = new byte[17];

            BinaryPrimitives.WriteUInt32BigEndian(buf.AsSpan(0,4), 13);
            buf[4] = 8;

            BinaryPrimitives.WriteUInt32BigEndian(buf.AsSpan(5,4), (uint)index);
            BinaryPrimitives.WriteUInt32BigEndian(buf.AsSpan(9,4), (uint)begin);
            BinaryPrimitives.WriteUInt32BigEndian(buf.AsSpan(13,4), (uint)length);

            return buf;
        }

        public static byte[] BuildPort(ushort port)
        {
            var buf = new byte[7];

            BinaryPrimitives.WriteUInt32BigEndian(buf.AsSpan(0,4), 3);
            buf[4] = 9;

            BinaryPrimitives.WriteUInt16BigEndian(buf.AsSpan(5,2), port);

            return buf;
        }
    }
}