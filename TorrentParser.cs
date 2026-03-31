using System;
using System.Collections.Generic;

namespace MiniTorrent
{
    public static class TorrentParser
    {
        public const int BLOCK_LEN = 16384; // 2^14 bytes

        public static long GetSize(Dictionary<string, object> info)
        {
            if (info.ContainsKey("length"))
            {
                return Convert.ToInt64(info["length"]);
            }
            
            long totalLength = 0;
            if (info.ContainsKey("files"))
            {
                var files = (List<object>)info["files"];
                foreach (Dictionary<string, object> file in files)
                {
                    totalLength += Convert.ToInt64(file["length"]);
                }
            }
            return totalLength;
        }

        public static int PieceLen(Dictionary<string, object> info, int pieceIndex)
        {
            long totalLength = GetSize(info);
            int pieceLength = Convert.ToInt32(info["piece length"]);

            int lastPieceIndex = (int)((totalLength - 1) / pieceLength);

            if (pieceIndex == lastPieceIndex)
            {
                return (int)(totalLength % pieceLength == 0 ? pieceLength : totalLength % pieceLength);
            }
            return pieceLength;
        }

        public static int BlocksPerPiece(Dictionary<string, object> info, int pieceIndex)
        {
            int pieceLength = PieceLen(info, pieceIndex);
            return (int)Math.Ceiling((double)pieceLength / BLOCK_LEN);
        }

        public static int BlockLen(Dictionary<string, object> info, int pieceIndex, int blockIndex)
        {
            int pieceLength = PieceLen(info, pieceIndex);
            int lastBlockIndex = (pieceLength - 1) / BLOCK_LEN;

            if (blockIndex == lastBlockIndex)
            {
                return pieceLength % BLOCK_LEN == 0 ? BLOCK_LEN : pieceLength % BLOCK_LEN;
            }
            return BLOCK_LEN;
        }
    }
}
