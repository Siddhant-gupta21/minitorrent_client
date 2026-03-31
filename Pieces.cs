using System;
using System.Collections.Generic;
using System.Linq;

namespace MiniTorrent
{
    public class Pieces
    {
        private bool[][] _requested;
        private bool[][] _received;

        public Pieces(Dictionary<string, object> info)
        {
            byte[] piecesBytes = (byte[])info["pieces"];
            int nPieces = piecesBytes.Length / 20;

            _requested = new bool[nPieces][];
            _received = new bool[nPieces][];

            for (int i = 0; i < nPieces; i++)
            {
                int nBlocks = TorrentParser.BlocksPerPiece(info, i);
                _requested[i] = new bool[nBlocks];
                _received[i] = new bool[nBlocks];
            }
        }

        public void AddRequested(PieceBlock pieceBlock)
        {
            int blockIndex = pieceBlock.Begin / TorrentParser.BLOCK_LEN;
            _requested[pieceBlock.Index][blockIndex] = true;
        }

        public void AddReceived(PieceBlock pieceBlock)
        {
            int blockIndex = pieceBlock.Begin / TorrentParser.BLOCK_LEN;
            _received[pieceBlock.Index][blockIndex] = true;
        }

        public bool Needed(PieceBlock pieceBlock)
        {
            // If all pieces have been requested, reset _requested to _received copy
            if (_requested.All(blocks => blocks.All(b => b)))
            {
                _requested = _received.Select(blocks => (bool[])blocks.Clone()).ToArray();
            }

            int blockIndex = pieceBlock.Begin / TorrentParser.BLOCK_LEN;
            return !_requested[pieceBlock.Index][blockIndex];
        }

        public bool IsDone()
        {
            return _received.All(blocks => blocks.All(b => b));
        }
    }
}
