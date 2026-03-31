using System;
using System.Buffers.Binary;

namespace MiniTorrent
{
    public class PeerMessage
    {
        public int Size { get; set; }
        public int? Id { get; set; }
        public object Payload { get; set; }
    }

    public static class PeerMessageParser
    {
        public static PeerMessage Parse(byte[] msg)
        {
            var message = new PeerMessage();

            message.Size = BinaryPrimitives.ReadInt32BigEndian(msg.AsSpan(0, 4));

            int? id = msg.Length > 4 ? msg[4] : null;
            message.Id = id;

            byte[] payload = msg.Length > 5 ? msg[5..] : null;

            if (payload == null)
            {
                message.Payload = null;
                return message;
            }

            if (id == 6 || id == 7 || id == 8)
            {
                int index = BinaryPrimitives.ReadInt32BigEndian(payload.AsSpan(0, 4));
                int begin = BinaryPrimitives.ReadInt32BigEndian(payload.AsSpan(4, 4));

                byte[] rest = payload[8..];

                if (id == 7)
                {
                    message.Payload = new
                    {
                        index,
                        begin,
                        block = rest
                    };
                }
                else
                {
                    int length = BinaryPrimitives.ReadInt32BigEndian(rest.AsSpan(0, 4));

                    message.Payload = new
                    {
                        index,
                        begin,
                        length
                    };
                }
            }
            else
            {
                message.Payload = payload;
            }

            return message;
        }
    }
}