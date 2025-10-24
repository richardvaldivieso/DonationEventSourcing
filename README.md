# Donation Event Sourcing System

A full-stack event sourcing demo application showcasing real-time donation tracking using .NET, Next.js, PostgreSQL, Redis, and Server-Sent Events (SSE).

## 🎯 Overview

This application demonstrates **event sourcing** and **CQRS** (Command Query Responsibility Segregation) patterns with:
- **Event Store**: Immutable event log in PostgreSQL (via Marten)
- **Read Models**: Optimized views in PostgreSQL and Redis
- **Real-time Updates**: Server-Sent Events (SSE) for live streaming
- **Time Travel**: Replay events to see historical states

## 📋 Table of Contents

- [Architecture](#architecture)
- [Technology Stack](#technology-stack)
- [System Diagrams](#system-diagrams)
- [Backend (.NET)](#backend-net)
- [Frontend (Next.js)](#frontend-nextjs)
- [Database Setup](#database-setup)
- [Running the Project](#running-the-project)
- [API Endpoints](#api-endpoints)
- [Event Sourcing Concepts](#event-sourcing-concepts)
- [Testing](#testing)

---

## 🏗️ Architecture

### High-Level Architecture
```mermaid
graph TB
    subgraph "Frontend (Next.js)"
        UI[React Components]
        API_CLIENT[API Client]
        SSE_CLIENT[SSE Client]
    end
    
    subgraph "Backend (.NET)"
        API[REST API Endpoints]
        TRANSLATOR[Event Translator]
        PROJECTIONS[Projection Services]
        SSE_SERVICE[SSE Notification Service]
    end
    
    subgraph "Data Layer"
        MARTEN[(Marten Event Store)]
        POSTGRES[(PostgreSQL)]
        REDIS[(Redis Cache)]
    end
    
    UI --> API_CLIENT
    UI --> SSE_CLIENT
    API_CLIENT --> API
    SSE_CLIENT --> API
    
    API --> TRANSLATOR
    TRANSLATOR --> MARTEN
    MARTEN --> POSTGRES
    
    MARTEN --> PROJECTIONS
    PROJECTIONS --> POSTGRES
    PROJECTIONS --> REDIS
    PROJECTIONS --> SSE_SERVICE
    SSE_SERVICE --> SSE_CLIENT
```

### Event Flow
```mermaid
sequenceDiagram
    participant Client
    participant API
    participant Translator
    participant EventStore
    participant RedisProj
    participant PostgresProj
    participant SSE
    
    Client->>API: Import Donations
    API->>Translator: Translate External Events
    Translator->>EventStore: Save Events (v1, v2, v3...)
    EventStore-->>API: Events Saved
    
    loop For Each Event
        API->>RedisProj: Project Event
        RedisProj->>Redis: Update Cache
        API->>PostgresProj: Project Event
        PostgresProj->>Postgres: Update Read Model
        API->>SSE: Notify Clients
        SSE-->>Client: Stream Event (SSE)
    end
```

---

## 🛠️ Technology Stack

### Backend
- **.NET 10** - Web API with Minimal APIs
- **Marten 7.x** - Event sourcing library for PostgreSQL
- **StackExchange.Redis** - Redis client
- **System.Threading.Channels** - For SSE event streaming

### Frontend
- **Next.js 14** - React framework (App Router)
- **TypeScript** - Type safety
- **Tailwind CSS** - Styling
- **EventSource API** - Native SSE client

### Infrastructure
- **PostgreSQL 16** - Event store and read models
- **Redis 7** - Fast cache for recent donations
- **Docker Compose** - Container orchestration

---

## 📊 System Diagrams

### Data Flow: Write Path (Commands)
```mermaid
flowchart LR
    A[External Event] --> B[Event Translator]
    B --> C{Event Type}
    C -->|DonationCreated| D[Create Domain Event v1]
    C -->|CommentAdded| E[Create Domain Event v2]
    C -->|MadeSpecial| F[Create Domain Event v3]
    C -->|Cancelled| G[Create Domain Event v4]
    
    D --> H[Event Store]
    E --> H
    F --> H
    G --> H
    
    H --> I[Projection Handler]
    I --> J[Redis Projection]
    I --> K[Postgres Projection]
    I --> L[SSE Notification]
    
    J --> M[(Redis)]
    K --> N[(Read Model Table)]
    L --> O[Connected Clients]
```

### Data Flow: Read Path (Queries)
```mermaid
flowchart LR
    A[Client Request] --> B{Endpoint}
    
    B -->|/recent| C[Redis]
    C --> D[Last 100 Donations]
    
    B -->|/search| E[Postgres Read Model]
    E --> F[Filtered Results]
    
    B -->|/stream| G[Event Store]
    G --> H[Replay Last 50 Events]
    H --> I[SSE Stream]
    
    B -->|/time-travel| J[Event Store]
    J --> K[Events up to Version N]
    K --> L[Rebuild State]
```

### Database Schema
```mermaid
erDiagram
    MT_EVENTS {
        bigint seq_id PK
        uuid stream_id
        bigint version
        jsonb data
        timestamp timestamp
        string type
        uuid id
    }
    
    MT_STREAMS {
        uuid id PK
        string type
        bigint version
        timestamp timestamp
    }
    
    MT_DOC_DONATIONREADMODEL {
        uuid id PK
        jsonb data
        timestamp last_modified
    }
    
    REDIS_DONATIONS {
        string key PK "donation:guid"
        string donor_name
        string amount
        string donation_type
        string is_special
        string is_cancelled
        string created_at
        string last_event_version
    }
    
    MT_EVENTS ||--|| MT_STREAMS : belongs_to
    MT_DOC_DONATIONREADMODEL ||--o{ MT_EVENTS : projected_from
    REDIS_DONATIONS ||--o{ MT_EVENTS : projected_from
```

---

## 🔧 Backend (.NET)

### Project Structure
```
DonationEventSourcing/
├── Events/
│   ├── DonationEvent.cs          # Base event class
│   ├── DonationCreated.cs        # Event: Donation created
│   ├── CommentAdded.cs           # Event: Comment added
│   ├── DonationMadeSpecial.cs    # Event: Marked as special
│   └── DonationCancelled.cs      # Event: Donation cancelled
├── ReadModels/
│   ├── DonationReadModel.cs      # Postgres read model
│   └── DonationRedisModel.cs     # Rediss read model
├── Services/
│   ├── Interfaces/
│   │   ├── IProjectionService.cs
│   │   ├── IEventTranslator.cs
│   │   └── INotificationService.cs
│   ├── PostgresProjectionService.cs  # Projects to Postgres
│   ├── RedisProjectionService.cs     # Projects to Redis
│   ├── EventTranslator.cs            # Translates external events
│   └── SseNotificationService.cs     # SSE streaming
├── Generators/
│   └── DonationEventGenerator.cs # Test data generator
├── Domain/
│   └── DonationState.cs          # State for time travel
├── Program.cs                     # API endpoints & DI
└── appsettings.json
```

### Key Concepts

#### 1. Events (Domain Events)

Events are **immutable facts** that have happened. They're stored forever.

**Base Event:**
```csharp
public abstract record DonationEvent
{
    public Guid DonationId { get; init; }      // Which donation
    public DateTime OccurredAt { get; init; }   // When it happened
    public long Version { get; init; }          // Event sequence (1, 2, 3...)
    public string? DonorName { get; init; }     // Context (who)
}
```

**Event Types:**

| Event | Version | What Happened |
|-------|---------|---------------|
| `DonationCreated` | 1 | Donation was created |
| `CommentAdded` | 2 | Comment was added |
| `DonationMadeSpecial` | 3 | Marked as special |
| `DonationCancelled` | 4 | Donation cancelled |

**Example Event Stream:**
```json
Stream ID: 019a1164-3ec0-7d83-9ec7-ee7daeed9d02

[
  { "version": 1, "type": "DonationCreated", "donorName": "John", "amount": 100 },
  { "version": 2, "type": "CommentAdded", "donorName": "John", "comment": "..." },
  { "version": 3, "type": "DonationMadeSpecial", "donorName": "John" }
]
```

#### 2. Event Store (Marten)

**Marten** uses PostgreSQL as an event store and document database.

**Configuration:**
```csharp
builder.Services.AddMarten(options =>
{
    options.Connection(builder.Configuration.GetConnectionString("Postgres")!);
    options.AutoCreateSchemaObjects = Weasel.Core.AutoCreate.All;
});
```

**Storing Events:**
```csharp
await using var session = store.LightweightSession();
session.Events.StartStream<DonationEvent>(donationId, events.ToArray());
await session.SaveChangesAsync();
```

**Key Tables Created by Marten:**

| Table | Purpose |
|-------|---------|
| `mt_events` | All events (event store) |
| `mt_streams` | Stream metadata (aggregates) |
| `mt_doc_donationreadmodel` | Read model documents |

**Querying Events:**
```csharp
// Get all events for a donation
var events = await session.Events.FetchStreamAsync(donationId);

// Get events up to version 2 (time travel)
var events = await session.Events.FetchStreamAsync(donationId, version: 2);

// Get last 50 events across all donations
var events = await session.Events
    .QueryAllRawEvents()
    .OrderByDescending(e => e.Timestamp)
    .Take(50)
    .ToListAsync();
```

#### 3. Projections

**Projections** transform events into read models optimized for queries.

**Why Two Projections?**

| Projection | Storage | Purpose | Speed | Use Case |
|------------|---------|---------|-------|----------|
| Redis | In-memory | Fast cache | 🚀🚀🚀 | Recent donations, live wall |
| Postgres | Disk | Full-text search | 🚀 | Search, filtering, history |

**PostgresProjectionService:**
```csharp
public async Task ProjectAsync(DonationEvent domainEvent, CancellationToken ct)
{
    await using var session = _store.LightweightSession();
    
    var readModel = await session.Query<DonationReadModel>()
        .FirstOrDefaultAsync(d => d.Id == domainEvent.DonationId, ct)
        ?? new DonationReadModel { Id = domainEvent.DonationId };
    
    readModel = domainEvent switch
    {
        DonationCreated created => readModel with
        {
            DonorName = created.DonorName ?? "Anonymous",
            Amount = created.Amount,
            DonationType = created.Type.ToString(),
            CreatedAt = created.OccurredAt,
            LastEventVersion = created.Version
        },
        CommentAdded comment => readModel with
        {
            Comment = comment.Comment,
            CommentType = comment.CommentType.ToString(),
            LastEventVersion = comment.Version
        },
        DonationMadeSpecial special => readModel with
        {
            IsSpecial = true,
            LastEventVersion = special.Version
        },
        DonationCancelled cancelled => readModel with
        {
            IsCancelled = true,
            CancellationReason = cancelled.Reason,
            LastEventVersion = cancelled.Version
        },
        _ => readModel
    };
    
    session.Store(readModel);
    await session.SaveChangesAsync(ct);
}
```

**RedisProjectionService:**
```csharp
public async Task ProjectAsync(DonationEvent domainEvent, CancellationToken ct)
{
    var key = $"donation:{domainEvent.DonationId}";
    
    switch (domainEvent)
    {
        case DonationCreated created:
            var hash = new HashEntry[]
            {
                new("donor_name", created.DonorName ?? "Anonymous"),
                new("amount", created.Amount.ToString("F2")),
                new("donation_type", created.Type.ToString()),
                new("is_special", "false"),
                new("is_cancelled", "false"),
                new("created_at", created.OccurredAt.ToString("o")),
                new("last_event_version", created.Version.ToString())
            };
            await _db.HashSetAsync(key, hash);
            
            // Add to sorted set for recency
            await _db.SortedSetAddAsync("donations:recent", key, 
                created.OccurredAt.Ticks);
            break;
            
        case CommentAdded comment:
            await _db.HashSetAsync(key, "comment", comment.Comment);
            break;
            
        case DonationMadeSpecial:
            await _db.HashSetAsync(key, "is_special", "true");
            break;
            
        case DonationCancelled cancelled:
            await _db.HashSetAsync(key, "is_cancelled", "true");
            if (!string.IsNullOrEmpty(cancelled.Reason))
                await _db.HashSetAsync(key, "cancellation_reason", cancelled.Reason);
            break;
    }
}
```

#### 4. Server-Sent Events (SSE)

**SSE** provides real-time, one-way communication from server to client.

**SseNotificationService:**
```csharp
public class SseNotificationService : INotificationService
{
    private readonly Channel<DonationEvent> _channel;
    private readonly IDocumentStore _store;
    private readonly int _replayThrottleMs;
    
    public async IAsyncEnumerable<string> StreamEventsAsync(
        int? hours = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        // 1. Send connection message
        yield return "data: {\"type\":\"connected\",\"message\":\"SSE stream started\"}\n\n";
        
        // 2. Replay historical events
        await using (var session = _store.QuerySession())
        {
            IQueryable<IEvent> query = session.Events.QueryAllRawEvents();
            
            if (hours.HasValue)
            {
                var cutoff = DateTime.UtcNow.AddHours(-hours.Value);
                query = query.Where(e => e.Timestamp > cutoff);
            }
            
            var recentEvents = await query
                .OrderByDescending(e => e.Timestamp)
                .Take(50)
                .ToListAsync(cancellationToken);
            
            foreach (var evt in recentEvents.AsEnumerable().Reverse())
            {
                var json = JsonSerializer.Serialize(evt.Data, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });
                
                yield return $"data: {json}\n\n";
                
                // Throttle for demo effect
                if (_replayThrottleMs > 0)
                    await Task.Delay(_replayThrottleMs, cancellationToken);
            }
        }
        
        // 3. Send separator
        yield return "data: {\"type\":\"live\",\"message\":\"Now streaming live events\"}\n\n";
        
        // 4. Stream live events
        await foreach (var evt in _channel.Reader.ReadAllAsync(cancellationToken))
        {
            var json = JsonSerializer.Serialize(evt, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });
            
            yield return $"data: {json}\n\n";
        }
    }
    
    public async Task NotifyAsync(DonationEvent domainEvent, CancellationToken ct)
    {
        await _channel.Writer.WriteAsync(domainEvent, ct);
    }
}
```

**SSE Endpoint:**
```csharp
app.MapGet("/api/donations/stream", async (
    INotificationService notificationService,
    HttpContext context,
    int? hours,
    ILogger<Program> logger) =>
{
    context.Response.Headers["Content-Type"] = "text/event-stream";
    context.Response.Headers["Cache-Control"] = "no-cache";
    context.Response.Headers["Connection"] = "keep-alive";
    
    try
    {
        await foreach (var message in notificationService.StreamEventsAsync(hours, context.RequestAborted))
        {
            await context.Response.WriteAsync(message, context.RequestAborted);
            await context.Response.Body.FlushAsync(context.RequestAborted);
        }
    }
    catch (OperationCanceledException)
    {
        logger.LogInformation("SSE client disconnected");
    }
    
    return Results.Empty;
});
```

#### 5. Event Versioning

**Version** is the sequence number within a donation's event stream.
```
Donation abc-123:
  v1: DonationCreated    (first event)
  v2: CommentAdded       (second event)
  v3: MadeSpecial        (third event)
  v4: Cancelled          (fourth event)

Donation xyz-789:
  v1: DonationCreated    (starts at 1 again)
  v2: CommentAdded
```

**Uses:**
- **Ordering**: Ensures events are applied in sequence
- **Concurrency**: Optimistic locking (prevents conflicts)
- **Time Travel**: Replay events up to version N
- **Audit**: Know when each change happened

---

## 💻 Frontend (Next.js)

### Project Structure
```
donation-viewer/
├── app/
│   ├── page.tsx                    # Home page (stats + navigation)
│   ├── live/
│   │   └── page.tsx                # Live donation wall (SSE)
│   ├── search/
│   │   └── page.tsx                # Search donations
│   └── donations/
│       └── [id]/
│           └── time-travel/
│               └── page.tsx        # Time travel interface
├── components/
│   ├── DonationCard.tsx            # Card component
│   └── LiveEventItem.tsx           # Live event display
├── lib/
│   ├── api.ts                      # API client
│   ├── types.ts                    # TypeScript types
│   └── utils.ts                    # Utility functions
└── .env.local
```

### Key Pages

#### 1. Home Page (`app/page.tsx`)

**Purpose**: Dashboard showing stats and navigation

**Features**:
- Fetches stats from `/api/donations/stats`
- Displays total, active, cancelled, special counts
- Navigation cards to Live Wall and Search
```typescript
async function getStats() {
  try {
    const response = await fetch('http://localhost:7155/api/donations/stats', {
      cache: 'no-store',
    });
    return await response.json();
  } catch (error) {
    console.error('Failed to fetch stats:', error);
    return null;
  }
}

export default async function HomePage() {
  const stats = await getStats();
  
  return (
    <div>
      {/* Display stats */}
      {/* Navigation cards */}
    </div>
  );
}
```

#### 2. Live Wall (`app/live/page.tsx`)

**Purpose**: Real-time donation wall using SSE

**State Management**:
```typescript
const [donations, setDonations] = useState<Donation[]>([]);        // From Redis
const [liveEvents, setLiveEvents] = useState<DonationEvent[]>([]);  // Live stream
const [isConnected, setIsConnected] = useState(false);              // SSE status
const [replayHours, setReplayHours] = useState(2);                  // Time window
const eventSourceRef = useRef<EventSource | null>(null);            // SSE connection
```

**Effects**:
```typescript
// Load initial donations (once)
useEffect(() => {
  loadRecentDonations();
}, []);

// Connect/reconnect SSE when hours change
useEffect(() => {
  connectSSE();
  return () => disconnectSSE();
}, [replayHours]);
```

**SSE Connection**:
```typescript
const connectSSE = () => {
  disconnectSSE();  // Close existing
  
  const eventSource = new EventSource(
    `http://localhost:7155/api/donations/stream?hours=${replayHours}`
  );
  
  eventSourceRef.current = eventSource;
  
  eventSource.onopen = () => setIsConnected(true);
  
  eventSource.onmessage = (event) => {
    const data = JSON.parse(event.data);
    
    // Skip control messages
    if (data.type === 'connected' || data.type === 'live') return;
    
    // Add to live events feed
    setLiveEvents(prev => [data, ...prev].slice(0, 20));
    
    // Refresh donations on new creation
    if (data.$type?.includes('DonationCreated')) {
      loadRecentDonations();
    }
  };
  
  eventSource.onerror = () => {
    setIsConnected(false);
    eventSource.close();
  };
};
```

**Component Layout**:
```
┌────────────────────────────────────────────────────┐
│ Live Donation Wall                    [●Connected] │
│ Replay: [Last 2 hours ▼]                           │
├────────────────────────────────────────────────────┤
│ 📡 Live Events                                     │ 
│  10:15:30 - DonationCreated - John ($100)          │
│  10:15:35 - CommentAdded - "In memory..."          │
│  10:15:40 - DonationMadeSpecial - ⭐               │ 
├────────────────────────────────────────────────────┤
│ [Donation Card] [Donation Card] [Donation Card]    │
│ [Donation Card] [Donation Card] [Donation Card]    │
└────────────────────────────────────────────────────┘
```

#### 3. Search Page (`app/search/page.tsx`)

**Purpose**: Search and filter donations

**Features**:
- Full-text search
- Include/exclude cancelled donations
- Stats display
- Time travel button on each card
```typescript
const [donations, setDonations] = useState<DonationReadModel[]>([]);
const [searchQuery, setSearchQuery] = useState('');
const [includeAll, setIncludeAll] = useState(true);  // Show cancelled too

const loadDonations = async () => {
  const data = await api.searchDonations(searchQuery || undefined, includeAll);
  setDonations(data);
};

// Search on query or filter change
useEffect(() => {
  loadDonations();
}, [includeAll]);
```

#### 4. Time Travel Page (`app/donations/[id]/time-travel/page.tsx`)

**Purpose**: Visual time travel through donation history

**State**:
```typescript
const [timeline, setTimeline] = useState<TimelineEvent[]>([]);     // All events
const [currentVersion, setCurrentVersion] = useState(1);            // Current position
const [state, setState] = useState<DonationState | null>(null);    // State at version
const [isPlaying, setIsPlaying] = useState(false);                 // Auto-play
```

**Loading Timeline**:
```typescript
const loadTimeline = async () => {
  const response = await fetch(
    `http://localhost:7155/api/donations/${donationId}/timeline`
  );
  const data = await response.json();
  setTimeline(data.events);
};
```

**Loading State at Version**:
```typescript
const loadStateAtVersion = async (version: number) => {
  const response = await fetch(
    `http://localhost:7155/api/donations/${donationId}/time-travel/${version}`
  );
  const data = await response.json();
  setState(data.state);
};
```

**Auto-Play**:
```typescript
useEffect(() => {
  if (!isPlaying) return;
  
  const interval = setInterval(() => {
    setCurrentVersion(prev => {
      if (prev >= timeline.length) {
        setIsPlaying(false);
        return prev;
      }
      return prev + 1;
    });
  }, 1500);
  
  return () => clearInterval(interval);
}, [isPlaying, timeline.length]);
```

**UI Layout**:
```
┌─────────────────────────────────────────────────────┐
│ 🕰️ Time Travel                         [▶️ Play]    │
│ Event 2 of 4                                        │
│ [═══●═══○═══○═══] Slider                           │
│  Created  Comment  Special  Cancelled              │
├──────────────┬──────────────────────────────────────┤
│ Timeline     │ State at Event 2                     │
│ ✓ V1 Created │ ┌──────────────────────────────────┐ │
│ ● V2 Comment │ │ John Smith           $100        │ │
│ ○ V3 Special │ │ "In memory of..."               │ │
│ ○ V4 Cancel  │ └──────────────────────────────────┘ │
└──────────────┴──────────────────────────────────────┘
```

### API Client (`lib/api.ts`)
```typescript
const API_BASE_URL = process.env.NEXT_PUBLIC_API_URL || 'http://localhost:7155/api';

export const api = {
  // Get stats
  async getStats(): Promise<StatsResponse> {
    const response = await fetch(`${API_BASE_URL}/donations/stats`, {
      cache: 'no-store',
    });
    return response.json();
  },
  
  // Get recent donations (from Redis)
  async getRecentDonations(): Promise<Donation[]> {
    const response = await fetch(`${API_BASE_URL}/donations/recent`, {
      cache: 'no-store',
    });
    const raw = await response.json();
    // Normalize boolean strings
    return raw.map(d => ({
      ...d,
      is_special: d.is_special === 'true' || d.is_special === true,
      is_cancelled: d.is_cancelled === 'true' || d.is_cancelled === true,
    }));
  },
  
  // Search donations (from Postgres)
  async searchDonations(query?: string, includeAll?: boolean): Promise<DonationReadModel[]> {
    const params = new URLSearchParams();
    if (query) params.append('query', query);
    if (includeAll) params.append('includeAll', 'true');
    
    const url = `${API_BASE_URL}/donations/search${params.toString() ? `?${params}` : ''}`;
    const response = await fetch(url, { cache: 'no-store' });
    return response.json();
  },
  
  // SSE stream URL
  getStreamUrl(hours?: number): string {
    return hours 
      ? `${API_BASE_URL}/donations/stream?hours=${hours}`
      : `${API_BASE_URL}/donations/stream`;
  },
};
```

### CORS Configuration

**Backend (Program.cs)**:
```csharp
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowNextJS", policy =>
    {
        policy.WithOrigins("http://localhost:3000")
              .AllowAnyMethod()
              .AllowAnyHeader();
        // No .AllowCredentials() needed for this demo
    });
});

var app = builder.Build();

app.UseCors("AllowNextJS");  // Must come before endpoints
```

**Why CORS?**
- Frontend runs on `localhost:3000`
- Backend runs on `localhost:7155`
- Different origins = CORS needed

---

## 🗄️ Database Setup

### PostgreSQL Schema

**Marten Tables** (auto-created):
```sql
-- Event Store
CREATE TABLE mt_events (
    seq_id BIGSERIAL PRIMARY KEY,           -- Global sequence
    stream_id UUID NOT NULL,                 -- Donation ID
    version BIGINT NOT NULL,                 -- Event version within stream
    data JSONB NOT NULL,                     -- Event payload
    type VARCHAR NOT NULL,                   -- Event type name
    timestamp TIMESTAMP NOT NULL,            -- When event occurred
    id UUID NOT NULL,                        -- Event ID
    UNIQUE(stream_id, version)              -- Prevent duplicate versions
);

-- Stream Metadata
CREATE TABLE mt_streams (
    id UUID PRIMARY KEY,                     -- Stream (donation) ID
    type VARCHAR NOT NULL,                   -- Stream type
    version BIGINT NOT NULL,                 -- Current version
    timestamp TIMESTAMP NOT NULL,            -- Last updated
    snapshot JSONB,                          -- Optional snapshot
    snapshot_version BIGINT
);

-- Read Model
CREATE TABLE mt_doc_donationreadmodel (
    id UUID PRIMARY KEY,                     -- Donation ID
    data JSONB NOT NULL,                     -- Read model data
    last_modified TIMESTAMP NOT NULL,        -- Last projection update
    version UUID NOT NULL,                   -- Document version
    dotnet_type VARCHAR NOT NULL            -- .NET type info
);
```

**Useful Queries**:
```sql
-- View all events for a donation
SELECT 
    version,
    type,
    timestamp,
    data->>'donorName' as donor,
    data
FROM mt_events 
WHERE stream_id = '019a1164-3ec0-7d83-9ec7-ee7daeed9d02'
ORDER BY version;

-- Count events by type
SELECT type, COUNT(*) 
FROM mt_events 
GROUP BY type;

-- Find special donations
SELECT 
    data->>'donorName' as donor,
    (data->>'amount')::numeric as amount
FROM mt_doc_donationreadmodel
WHERE data @> '{"isSpecial": true}'::jsonb;

-- Recent events across all donations
SELECT 
    stream_id,
    version,
    type,
    timestamp,
    data->>'donorName' as donor
FROM mt_events 
ORDER BY timestamp DESC 
LIMIT 20;
```

### Redis Schema

**Data Structure**:
```
Hash: donation:{guid}
├── donor_name: "John Smith"
├── amount: "100.00"
├── donation_type: "OneTime"
├── is_special: "true"
├── is_cancelled: "false"
├── created_at: "2025-10-24T10:15:00Z"
└── last_event_version: "3"

Sorted Set: donations:recent
├── donation:{guid-1} score: 638374527000000000 (timestamp ticks)
├── donation:{guid-2} score: 638374527100000000
└── donation:{guid-3} score: 638374527200000000
```

**Redis Commands**:
```bash
# Connect to Redis
docker exec -it donations_redis redis-cli

# View all donation keys
KEYS donation:*

# View specific donation
HGETALL donation:019a1164-3ec0-7d83-9ec7-ee7daeed9d02

# View recent donations (last 10)
ZREVRANGE donations:recent 0 9

# Count donations
ZCARD donations:recent

# Find special donations
EVAL "local keys = redis.call('keys', 'donation:*'); local count = 0; for i=1,#keys do local val = redis.call('hget', keys[i], 'is_special'); if val == 'true' then count = count + 1 end end return count" 0

# Clear all data
FLUSHALL
```

---

## 🚀 Running the Project

### Prerequisites

- Docker & Docker Compose
- .NET 10 SDK
- Node.js 18+

### 1. Clone and Setup
```bash
# Clone repository
git clone <your-repo>
cd donation-event-sourcing

# Backend setup
cd DonationEventSourcing
dotnet restore

# Frontend setup
cd ../donation-viewer
npm install
```

### 2. Start Infrastructure
```bash
# Start PostgreSQL and Redis
docker-compose up -d

# Verify containers
docker ps
```

**docker-compose.yml**:
```yaml
version: '3.8'

services:
  postgres:
    image: postgres:16
    container_name: donations_postgres
    environment:
      POSTGRES_DB: donations_eventstore
      POSTGRES_USER: postgres
      POSTGRES_PASSWORD: postgres
    ports:
      - "5432:5432"
    volumes:
      - postgres_data:/var/lib/postgresql/data
    
  redis:
    image: redis:7-alpine
    container_name: donations_redis
    ports:
      - "6379:6379"
    volumes:
      - redis_data:/data

volumes:
  postgres_data:
  redis_data:
```

### 3. Start Backend
```bash
cd DonationEventSourcing
dotnet run
```

Backend runs on: `http://localhost:7155`

### 4. Start Frontend
```bash
cd donation-viewer
npm run dev
```

Frontend runs on: `http://localhost:3000`

### 5. Generate Test Data
```bash
# Generate 100 donations
curl http://localhost:7155/api/donations/import

# Generate with delay (1 event per 2 seconds)
curl "http://localhost:7155/api/donations/import?count=50&delayMs=2000"
```

### 6. Access Application

- **Home**: http://localhost:3000
- **Live Wall**: http://localhost:3000/live
- **Search**: http://localhost:3000/search
- **API Docs**: http://localhost:7155/swagger (if enabled)

---

## 📡 API Endpoints

### Donations

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/donations/stats` | Get donation statistics |
| GET | `/api/donations/recent` | Get recent donations (Redis) |
| GET | `/api/donations/search?query=X&includeAll=true` | Search donations (Postgres) |
| GET | `/api/donations/stream?hours=2` | SSE stream (live + replay) |
| GET | `/api/donations/import?count=100&delayMs=1000` | Generate test data |

### Time Travel

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/donations/{id}/timeline` | Get all events for donation |
| GET | `/api/donations/{id}/time-travel/{version}` | Get state at specific version |

### Development (if enabled)

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/dev/projections` | List registered projections |
| DELETE | `/api/dev/reset-all` | Clear all data |
| POST | `/api/dev/reset-and-import` | Reset + generate data |

---

## 📚 Event Sourcing Concepts

### What is Event Sourcing?

Instead of storing **current state**, store **all changes** (events) that led to that state.

**Traditional (CRUD)**:
```
donations table:
id | donor_name | amount | is_special | is_cancelled
---|------------|--------|------------|-------------
123| John       | 100    | true       | false
```

You lost the history! When was it marked special? Why?

**Event Sourcing**:
```
events table:
id | version | type              | data
---|---------|-------------------|------------------
123| 1       | DonationCreated   | {donor: "John", amount: 100}
123| 2       | CommentAdded      | {comment: "..."}
123| 3       | MadeSpecial       | {markedBy: "admin"}
123| 4       | Cancelled         | {reason: "duplicate"}
```

You have the **complete history**! Can answer:
- What happened?
- When did it happen?
- Who did it?
- Why did it happen?

### Key Benefits

1. **Complete Audit Trail**: Every change is recorded
2. **Time Travel**: Replay events to any point in time
3. **Debugging**: See exactly what happened
4. **Analytics**: Analyze patterns over time
5. **Event Replay**: Rebuild read models from scratch
6. **Undo/Redo**: Can implement undo functionality

### CQRS (Command Query Responsibility Segregation)

Separate **writes** (commands) from **reads** (queries):

**Write Side** (Commands):
- Events stored in event store (Postgres/Marten)
- Optimized for consistency

**Read Side** (Queries):
- Projections in Redis (fast cache)
- Projections in Postgres (searchable)
- Optimized for specific query patterns

### Eventual Consistency

When an event is saved:
1. Event store updated immediately ✅
2. Redis projection updated ~10ms later
3. Postgres projection updated ~20ms later
4. SSE clients notified ~30ms later

For a brief moment, read models are **eventually consistent** with the event store.

---

## 🧪 Testing

### Manual Testing

**1. Check Infrastructure:**
```bash
# PostgreSQL
docker exec -it donations_postgres psql -U postgres -d donations_eventstore -c "SELECT COUNT(*) FROM mt_events;"

# Redis
docker exec -it donations_redis redis-cli DBSIZE
```

**2. Test API:**
```bash
# Generate data
curl http://localhost:7155/api/donations/import

# Check stats
curl http://localhost:7155/api/donations/stats | jq

# Check recent
curl http://localhost:7155/api/donations/recent | jq '.[0]'

# Search
curl "http://localhost:7155/api/donations/search?query=smith" | jq

# SSE (use browser or curl)
curl -N http://localhost:7155/api/donations/stream
```

**3. Test Frontend:**
- Visit http://localhost:3000
- Check live wall updates
- Try search
- Test time travel slider

### Debugging Tips

**Events not showing in SSE?**
```bash
# Check if events exist
docker exec -it donations_postgres psql -U postgres -d donations_eventstore \
  -c "SELECT COUNT(*) FROM mt_events;"

# Check SSE endpoint
curl -N http://localhost:7155/api/donations/stream
```

**Redis not updating?**
```csharp
// Add logging in RedisProjectionService
_logger.LogInformation("Projecting {EventType} for {DonationId}", 
    domainEvent.GetType().Name, domainEvent.DonationId);
```

**Time travel not working?**
```sql
-- Check if donation has multiple versions
SELECT version, type FROM mt_events 
WHERE stream_id = 'your-guid-here' 
ORDER BY version;
```

### Reset Everything
```bash
# Nuclear option: Start fresh
docker-compose down -v
docker-compose up -d
cd DonationEventSourcing && dotnet run
cd ../donation-viewer && npm run dev
curl http://localhost:7155/api/donations/import
```

---

## 🎓 Learning Resources

### Event Sourcing
- [Martin Fowler - Event Sourcing](https://martinfowler.com/eaaDev/EventSourcing.html)
- [Greg Young - Event Sourcing](https://www.youtube.com/watch?v=8JKjvY4etTY)

### CQRS
- [Martin Fowler - CQRS](https://martinfowler.com/bliki/CQRS.html)

### Marten
- [Official Docs](https://martendb.io/)
- [Event Store Guide](https://martendb.io/events/)

### SSE
- [MDN - Server-Sent Events](https://developer.mozilla.org/en-US/docs/Web/API/Server-sent_events)

---

## 🤝 Contributing

This is a learning/demo project. Feel free to:
- Add more event types
- Implement saga patterns
- Add authentication
- Create more projections
- Build mobile app
- Add GraphQL API

---

## 📝 License

MIT License - feel free to use for learning!

---

## 🙏 Acknowledgments

Built to demonstrate:
- Event Sourcing patterns
- CQRS architecture
- Real-time with SSE
- Marten event store
- Next.js App Router
- Docker infrastructure

**Happy Event Sourcing!** 🎉