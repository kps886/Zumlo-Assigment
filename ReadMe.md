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
```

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
```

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

## Architecture Overview
The solution is built as a modular Monolith to prioritize development speed and code cohesion while maintaining clear boundaries for future extraction.

* **Backend (.NET 8):**
    * **API Layer:** ASP.NET Core Web API with Native WebSockets middleware.
    * **Service Layer:** Encapsulates business logic (`SessionService`, `InsightsService`) and handles state transitions.
    * **Persistence:** MongoDB is used for storing session summaries and transcripts.
    * **State Management:** Active sessions are held in-memory (`ConcurrentDictionary`) for low-latency access during the voice stream.

* **Frontend (Angular 17+):**
    * **Standalone Components:** Uses modern Angular features (signals, standalone architecture).
    * **Reactive State:** RxJS `Subjects` manage the WebSocket stream and connection state.
    * **Native Audio:** Uses the browser `MediaRecorder` API to capture and chunk audio without external dependencies.

## Session State Machine
The backend enforces a strict state machine to prevent race conditions (e.g., receiving audio before a session starts).

* **Created:** Session initialized, config stored.
* **Recording:** Actively accepting `audio.chunk` payloads.
* **Processing:** Audio stream closed; system is compiling transcript/response (simulated).
* **Responding:** Server is streaming `assistant.delta` tokens back to the client.
* **Completed:** Interaction finished, summary generated and persisted.

## Audio Chunking & Encoding Decisions
To balance complexity vs. performance for this exercise, the following implementation choices were made:

* **Encoding (Base64 vs. Binary):**
    * **Decision:** Audio chunks are sent as **Base64 strings** wrapped in JSON.
    * **Why:** This simplifies the WebSocket protocol (everything is text/JSON) and makes debugging easier in browser developer tools.
    * **Tradeoff:** Base64 introduces a ~33% overhead in payload size compared to raw binary frames.
* **Chunking Strategy:**
    * **Size:** The frontend emits chunks every **250ms**.
    * **Limits:** The backend enforces a **512KB** limit per chunk and a **10MB** total buffer per session to prevent memory exhaustion attacks.

## Key Tradeoffs
* **In-Memory State vs. Distributed Cache:**
    * *Choice:* I used a `ConcurrentDictionary` to store active sessions.
    * *Tradeoff:* This is extremely fast and simple to implement but makes the service **stateful**. If the server restarts, active calls are dropped.
* **Simulated Transcription:**
    * *Choice:* Mocked the STT (Speech-to-Text) and LLM latency layers.
    * *Tradeoff:* Allowed me to focus on the *architecture* of the WebSocket gateway (handling async streams) rather than debugging third-party API keys or rate limits.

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