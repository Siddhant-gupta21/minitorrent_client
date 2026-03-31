using System;
using System.Collections.Generic;

namespace MiniTorrent
{
    public class PeerMessageReader
    {
        private List<byte> savedBuf = new List<byte>();
        private bool handshake = true;

        public List<byte[]> Feed(byte[] incoming, int bytesRead)
        {
            var messages = new List<byte[]>();

            for (int i = 0; i < bytesRead; i++)
                savedBuf.Add(incoming[i]);

            while (true)
            {
                if (savedBuf.Count < 4)
                    break;

                int msgLen;

                if (handshake)
                {
                    int pstrlen = savedBuf[0];
                    msgLen = pstrlen + 49;
                }
                else
                {
                    msgLen =
                        (savedBuf[0] << 24) |
                        (savedBuf[1] << 16) |
                        (savedBuf[2] << 8) |
                        savedBuf[3];

                    msgLen += 4;
                }

                if (savedBuf.Count < msgLen)
                    break;

                var message = savedBuf.GetRange(0, msgLen).ToArray();
                messages.Add(message);

                savedBuf.RemoveRange(0, msgLen);

                handshake = false;
            }

            return messages;
        }
    }
}