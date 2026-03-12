export function App() {
  return (
    <main style={{ fontFamily: "Segoe UI, Arial, sans-serif", margin: "2rem", lineHeight: 1.5 }}>
      <h1>gRPC Bridge Operator Console</h1>
      <p>
        This React runtime shell is the browser entry point for the ASP.NET Core gRPC bridge.
      </p>
      <ul>
        <li>Gateway API host: <code>src\\GrpcBridge.Api\\Program.cs</code></li>
        <li>Protocol contract: <code>Info\\greeter.proto</code></li>
        <li>UI runtime entry: <code>ui\\src\\main.tsx</code></li>
      </ul>
    </main>
  );
}
