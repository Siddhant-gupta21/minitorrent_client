# MiniTorrent 🚀

MiniTorrent is a lightweight, efficient BitTorrent client written in C# and built on the **.NET 8** framework. It implements core BitTorrent protocol features, including Bencode parsing, multi-protocol tracker communication (UDP/HTTP), and block-level peer-to-peer downloading.

## ✨ Features

- **Protocol Core**: Full implementation of the BitTorrent v1.0 specification.
- **Bencode Engine**: Custom parser and encoder for `.torrent` metadata extraction.
- **Hybrid Trackers**: Support for both `udp://` and `http://` trackers.
- **Intelligent Queueing**: Manages 16KB block-level requests to maximize throughput and handle peer choking/unchoking seamlessly.
- **Concurrent Peer Connections**: Parallel downloading from multiple peers with state tracking.
- **CLI-First**: Simple command-line interface for ease of use.

## 🛠️ Architecture Overview

MiniTorrent is designed with a modular architecture for clarity and performance:

1.  **Bencode Parser**: Decodes the hierarchical data structure found in torrent files.
2.  **Tracker Client**: Handles the "connection" phase, requesting peer lists from global trackers.
3.  **Download Queue**: Orchestrates which 16KB blocks to request next, ensuring no duplicate requests and handling dropped connections.
4.  **Downloader**: The core engine managing TcpClient connections, handshakes, and the BitTorrent messaging state machine.
5.  **Piece Manager**: Tracks which parts of the file are verified and saved to disk.

## 🚀 Getting Started

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) installed on your machine.

### Installation

1. Clone the repository:
   ```bash
   git clone <your-repo-url>
   cd MiniTorrent
   ```

2. Build the project:
   ```bash
   dotnet build
   ```

### Running the Application

To start a download, provide the path to a `.torrent` file as a command-line argument:

```bash
dotnet run -- path/to/your/file.torrent
```

## 📁 Project Structure

- `Program.cs`: Entry point and CLI logic.
- `Bencode/`: Core parsing and encoding logic for torrent metadata.
- `TrackerClient.cs`: Logic for communicating with HTTP/UDP trackers.
- `Downloader.cs`: The peer connection and messaging engine.
- `Pieces.cs`: Logic for tracking piece/block completion.
- `DownloadQueue.cs`: Manages the priority and status of data blocks.


