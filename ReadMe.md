# Zumlo Technical Assessment

## Overview
This repository contains the solution for the Zumlo Senior .NET & Angular Engineer technical exercise. It implements a real-time voice conversation gateway (Exercise A) and a wellness insights engine (Exercise B).

**Author:** Prince
**Stack:** .NET 8 (Backend), Angular 21 (Frontend)

## 🚀 Quick Start

### Prerequisites
* .NET 8 SDK
* Node.js (v18+) & Angular CLI

### 1. Start the Backend
```bash
cd backend/Zumlo.Gateway
dotnet run

### Running the Frontend
1. `cd frontend`
2. `npm install`
3. `npm start`


# Zumlo WebSocket Protocol

## 1. Overview
The Zumlo Gateway uses a strict JSON-based protocol over WebSockets.
All messages, regardless of direction, adhere to the following wrapper structure:

```json
{
  "type": "string",   // The message type identifier
  "payload": { ... }  // The data object (varies by type)
}

2. Message Reference
    Client -> Server
    Type,Description,Payload Structure
    session.start,Initiates the session. Must be the first message sent.,"{ ""userId"": ""uuid"", ""config"": { ... } }"
    audio.chunk,Contains a slice of binary audio data.,"{ ""chunkIndex"": 0, ""data"": ""Base64String..."" }"
    audio.end,Signals that the microphone has stopped recording.,{} (Empty object)
    session.end,Explicitly closes the logical session (optional).,{}

    Server-> Client

    Type,Description,Payload Structure
    assistant.delta,A piece of the streaming text response.,"{ ""text"": ""Hello "", ""chunkId"": 1 }"
    assistant.complete,Signals the response is finished.,"{ ""sessionId"": ""uuid"" }"
    error,Sent when an exception occurs.,"{ ""code"": ""INVALID_STATE"", ""message"": ""..."" }"

3. Ordering & Sequencing
    The protocol implements a strict state machine:

    Handshake: Connection established.

    Initialization: Client MUST send session.start before sending audio.

    Streaming: Client sends audio.chunk messages sequentially. chunkIndex should increment.

    Completion: Client sends audio.end to trigger processing.

    Response: Server responds with a stream of assistant.delta messages.

    Termination: Server sends assistant.complete.

4. Error Handling
    Invalid JSON: Server closes connection immediately with CloseStatus 1003 (Invalid Data).

    Out of Order: If audio.chunk is received before session.start, Server sends an error message with code PROTOCOL_VIOLATION and ignores the chunk.

## 🚀 Scaling Strategy (~1,000 Concurrent Sessions)

To move this Proof of Concept (PoC) to a production environment handling 1,000+ concurrent voice sessions, the following architectural changes are required:

### 1. Externalize State (Redis)
* **Current:** `ConcurrentDictionary` (In-Memory).
* **Problem:** If the server restarts, all active sessions drop. We cannot scale horizontally because Server B doesn't know about sessions on Server A.
* **Solution:** Store Session Metadata and temporary Audio Buffers in **Redis**. This allows any server instance to process any request (Stateless Logic).

### 2. Distributed Storage (S3/Blob)
* **Current:** MongoDB.
* **Problem:** Database connections may saturate with high-throughput binary audio writes.
* **Solution:** Stream raw audio chunks directly to **Hot Blob Storage** (AWS S3 / Azure Blob) and only store the *reference URL* in the database.

### 3. Load Balancing & Sticky Sessions
* **Requirement:** WebSockets require a persistent connection.
* **Strategy:** Use a Layer 7 Load Balancer (NGINX / AWS ALB) with **Sticky Sessions** enabled. This ensures that once a client connects to `Server-Instance-1`, all subsequent audio chunks stay on that instance to avoid state synchronization latency.

### 4. Asynchronous Processing
* **Strategy:** Decouple the "Conversation Logic" from the "Socket Handling."
    1.  Gateway receives audio -> Pushes to **RabbitMQ/Kafka**.
    2.  Worker Service pulls audio -> Runs ML Model -> Pushes text back.
    3.  Gateway sends text to Client.