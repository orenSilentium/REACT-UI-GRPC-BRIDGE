import { useMemo } from "react";
import { useOperatorRouter } from "./app/router";
import { OperatorShell } from "./components/OperatorShell";
import { SystemOrderImportPanel } from "./features/systemOrder/SystemOrderImportPanel";
import { createGatewayClient } from "./services/gatewayClient";
import { createStreamClient } from "./services/streamClient";

export function App() {
  const router = useOperatorRouter();
  const gatewayClient = useMemo(() => createGatewayClient(), []);
  const streamClient = useMemo(() => createStreamClient(), []);
  const isSystemOrderRoute = router.currentRoute.id === "system-order";

  return (
    <>
      <OperatorShell
        router={router}
        gatewayClient={gatewayClient}
        streamClient={streamClient}
      />
      {isSystemOrderRoute ? (
        <section
          style={{
            fontFamily: "Segoe UI, Arial, sans-serif",
            margin: "0 1.5rem 1.5rem 1.5rem"
          }}
        >
          <h2 style={{ marginTop: 0 }}>SystemOrder source workflow</h2>
          <SystemOrderImportPanel gatewayClient={gatewayClient} />
        </section>
      ) : null}
    </>
  );
}
