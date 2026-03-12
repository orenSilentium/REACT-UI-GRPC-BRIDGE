import { useMemo } from "react";
import { useOperatorRouter } from "./app/router";
import { OperatorShell } from "./components/OperatorShell";
import { createGatewayClient } from "./services/gatewayClient";
import { createStreamClient } from "./services/streamClient";

export function App() {
  const router = useOperatorRouter();
  const gatewayClient = useMemo(() => createGatewayClient(), []);
  const streamClient = useMemo(() => createStreamClient(), []);

  return (
    <OperatorShell
      router={router}
      gatewayClient={gatewayClient}
      streamClient={streamClient}
    />
  );
}
