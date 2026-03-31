using System.Collections.Generic;

namespace MiniTorrent
{
    public class DownloadQueue
    {
        private readonly Dictionary<string, object> _info;
        private readonly Queue<PieceBlock> _queue = new();

        public bool Choked { get; set; } = true;

        public DownloadQueue(Dictionary<string, object> info)
        {
            _info = info;
        }

        public void EnqueuePiece(int pieceIndex)
        {
            int nBlocks = TorrentParser.BlocksPerPiece(_info, pieceIndex);
            for (int i = 0; i < nBlocks; i++)
            {
                var pieceBlock = new PieceBlock(
                    pieceIndex, 
                    i * TorrentParser.BLOCK_LEN, 
                    TorrentParser.BlockLen(_info, pieceIndex, i)
                );
                _queue.Enqueue(pieceBlock);
            }
        }

        public PieceBlock Dequeue() => _queue.Dequeue();
        public PieceBlock Peek() => _queue.Peek();
        public int Length => _queue.Count;
    }
}
