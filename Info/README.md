# ClientMock gRPC Client Implementation

This implementation provides a gRPC client-based mock system for the AF_ANRC_Comm library, based on the `greeter.proto` specification with support for dual heartbeat modes.

## Components

### 1. SubProcessClient
gRPC client wrapper for easy communication with external gRPC services:
- `InitOrder` - Initialize system with configuration JSON
- `ChangeTask` - Change the current task and return signals
- `Load` - Stream-based configuration loading (Config, Filters, Sweep, Version, Gains)
- `SubscribeToHeartbeat` - Subscribe to structured real-time heartbeat data (original)
- `SubscribeToHeartbeatSilOut` - Subscribe to raw bytes SilOut heartbeat data (new)
- `SubscribeToBothHeartbeats` - Subscribe to both heartbeat types concurrently
- `SubscribeToHeartbeatWithFallback` - Try structured first, fallback to SilOut
- `Restart` - Restart the system
- `ToggleConsole` - Toggle console visibility
- `ClientDisconnecting` - Handle client disconnection
- `Reconnect` - Reconnect to the system
- `ToggleRT_Message` - Enable/disable real-time messages
- `ReadWriteOperation` - Perform read/write operations on instances
- `GetGains` - Retrieve gains data

### 2. ClientMockRt
Real-time service with dual gRPC heartbeat support:
- Implements IRealTime interface
- Uses gRPC client for real communications
- **Configurable Heartbeat Modes:**
  - `StructuredOnly` - Use GetHeartBeat (original structured format)
  - `SilOutOnly` - Use GetHeartBeatSilOut (new raw bytes format)
  - `Both` - Use both heartbeat types concurrently
  - `FallbackToSilOut` - Try structured first, fallback to SilOut
- Automatic heartbeat subscription and signal processing
- Thread-safe operations

### 3. ClientMockOffline
Mock offline service implementation:
- Implements IOffline interface
- Uses gRPC client for real operations with local fallbacks
- Integrates with ClientMockRt for logging
- Simulates hardware operations when gRPC is unavailable

### 4. ClientMockFactory
Factory class with heartbeat configuration support:
- `CreateMockServices()` - Create with configurable heartbeat mode
- `CreateMockServicesWithStructuredHeartbeat()` - Original structured heartbeat only
- `CreateMockServicesWithSilOutHeartbeat()` - New SilOut heartbeat only
- `CreateMockServicesWithHeartbeatFallback()` - Structured with SilOut fallback
- `CreatePerformanceOptimizedServices()` - SilOut only for best performance
- `CreateMockServicesWithClient()` - Use existing gRPC client
- `CreateLocalMockServices()` - Local mock without gRPC
- `CreateAndInitializeMockServicesAsync()` - Create and initialize with system order
- `CreateConnectedMockServices()` - Create and auto-connect services

## Heartbeat Types

### Original Structured Heartbeat (GetHeartBeat)
Returns structured `HeartBeat` message with:
- Signals (Refs, P_Errs, V_Errs, Spks)
- Task information
- System status
- Cycles, Speed, RPM, Budget level

### New SilOut Heartbeat (GetHeartBeatSilOut)
Returns raw bytes (`BytesContainer`) with:
- Serialized struct data
- Direct binary format for maximum performance
- Lower protocol overhead
- Compatible with existing SilOut processing

## Usage Examples

### Basic Setup with Both Heartbeat Types
```csharp
// Create mock services with both heartbeat types (default)
var (offline, realTime, grpcClient) = ClientMockFactory.CreateMockServices(
    (data, logs) => {
        // Handle both structured and raw SilOut data
        Console.WriteLine($"Received {data.Length} data packets");
        return true;
    },
    "localhost", 7179, ClientMockRt.HeartbeatMode.Both
);

realTime.Connect();
```

### Structured Heartbeat Only (Original Behavior)
```csharp
var (offline, realTime, grpcClient) = ClientMockFactory.CreateMockServicesWithStructuredHeartbeat(
    (data, logs) => {
        // Process converted structured heartbeat data
        return true;
    }
);
```

### SilOut Heartbeat Only (High Performance)
```csharp
var (offline, realTime, grpcClient) = ClientMockFactory.CreateMockServicesWithSilOutHeartbeat(
    (data, logs) => {
        // Process raw SilOut bytes directly
        return true;
    }
);
```

### Performance Optimized Setup
```csharp
var (offline, realTime, grpcClient) = ClientMockFactory.CreatePerformanceOptimizedServices(
    dataHandler, "localhost", 7179
);
// Uses SilOut heartbeat only for maximum performance
```

### Heartbeat with Fallback
```csharp
var (offline, realTime, grpcClient) = ClientMockFactory.CreateMockServicesWithHeartbeatFallback(
    dataHandler, "localhost", 7179
);
// Tries structured heartbeat first, falls back to SilOut if unavailable
```

### Dynamic Heartbeat Mode Switching
```csharp
var (offline, realTime, grpcClient) = ClientMockFactory.CreateMockServices(dataHandler);

// Switch to SilOut only for better performance
if (realTime is ClientMockRt mockRt)
{
    mockRt.SetHeartbeatMode(ClientMockRt.HeartbeatMode.SilOutOnly);
}
```

### Manual Heartbeat Subscription
```csharp
using var client = ClientMockFactory.CreateClient("localhost", 7179);

// Subscribe to structured heartbeat
await client.SubscribeToHeartbeatAsync(
    heartbeat => {
        Console.WriteLine($"Task: {heartbeat.Task}, RPM: {heartbeat.RPM}");
    }
);

// Subscribe to SilOut heartbeat
await client.SubscribeToHeartbeatSilOutAsync(
    silOutData => {
        Console.WriteLine($"SilOut data: {silOutData.Length} bytes");
    }
);

// Subscribe to both concurrently
await client.SubscribeToBothHeartbeatsAsync(
    structuredData => ProcessStructured(structuredData),
    silOutData => ProcessSilOut(silOutData)
);
```

## Protocol Buffer Messages

### Enhanced Heartbeat Support
- `GetHeartBeat` - Returns structured HeartBeat message (original)
- `GetHeartBeatSilOut` - Returns BytesContainer with serialized struct data (new)

### Core Messages
- `InitOrderMsg` - System initialization with JSON config
- `TaskChange` - Task change requests with timing
- `Signals` - Signal data (Refs, P_Errs, V_Errs, Spks)
- `HeartBeat` - Real-time system status and structured signals
- `BytesContainer` - Raw binary data container for SilOut
- `LoadRequest/LoadReply` - Configuration loading with progress
- `ReadWriteMessage` - Instance read/write operations

## Configuration

### Heartbeat Mode Selection
- **StructuredOnly** - Best for debugging and development
- **SilOutOnly** - Best for production performance
- **Both** - Best for comprehensive data collection
- **FallbackToSilOut** - Best for reliability with performance backup

### gRPC Client Settings
- Default host: `localhost`
- Default port: `7179`
- Protocol: HTTP/HTTPS support
- Automatic reconnection support

## Performance Considerations

### Structured Heartbeat
- ? Human-readable format
- ? Easy debugging
- ? Higher protocol overhead
- ? JSON serialization cost

### SilOut Heartbeat  
- ? Maximum performance
- ? Direct binary format
- ? Lower bandwidth usage
- ? Requires struct knowledge for interpretation

### Both Heartbeats
- ? Complete data coverage
- ? Flexibility
- ? Double bandwidth usage
- ? Higher resource consumption

## Integration Points

The enhanced mock system maintains compatibility with existing AF_ANRC_Comm interfaces while adding new capabilities:

1. **IOffline Interface** - All offline operations with gRPC + local fallback
2. **IRealTime Interface** - Enhanced real-time data streaming with dual heartbeat support
3. **eTask Enumeration** - Task management and switching
4. **eOfflineCommand** - Command types for offline operations

## Error Handling

- **Connection Failures**: Automatic fallback to local mock behavior
- **gRPC Errors**: Graceful degradation with error logging
- **Heartbeat Loss**: Connection status updates and reconnection attempts
- **Mode Switching**: Safe transition between heartbeat modes
- **Data Validation**: Safe handling of both structured and binary data

This provides a complete testing environment that can work with external gRPC services supporting both original structured heartbeat and new high-performance SilOut heartbeat formats, while maintaining full functionality through local mocking when the gRPC service is unavailable.