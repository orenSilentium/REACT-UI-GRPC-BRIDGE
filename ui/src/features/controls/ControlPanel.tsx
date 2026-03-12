import React, { useCallback, useState } from "react";
import { formatGatewayError, type ConnectionApi } from "../connection/connectionApi";

type NotificationLevel = "error" | "info";

export interface ControlPanelProps {
  api: ConnectionApi;
  onNotify?: (level: NotificationLevel, message: string) => void;
}

export function ControlPanel({ api, onNotify }: ControlPanelProps) {
  const [task, setTask] = useState("0");
  const [time, setTime] = useState("0");
  const [showConsole, setShowConsole] = useState(false);
  const [rtMessagesEnabled, setRtMessagesEnabled] = useState(true);
  const [isBusy, setIsBusy] = useState(false);
  const [statusMessage, setStatusMessage] = useState<string | null>(null);
  const [statusError, setStatusError] = useState<string | null>(null);

  const runAction = useCallback(
    async (successMessage: string, action: () => Promise<void>) => {
      setIsBusy(true);
      setStatusMessage(null);
      setStatusError(null);

      try {
        await action();
        setStatusMessage(successMessage);
        onNotify?.("info", successMessage);
      } catch (error) {
        const message = formatGatewayError(error);
        setStatusError(message);
        onNotify?.("error", message);
      } finally {
        setIsBusy(false);
      }
    },
    [onNotify]
  );

  const submitChangeTask = useCallback(() => {
    const taskValue = Number.parseInt(task, 10);
    const timeValue = Number.parseInt(time, 10);
    if (!Number.isFinite(taskValue) || !Number.isFinite(timeValue) || taskValue < 0 || timeValue < 0) {
      const message = "Task and time must be zero or positive integers.";
      setStatusError(message);
      onNotify?.("error", message);
      return;
    }

    void runAction("Change task command accepted by the gateway.", () =>
      api.changeTask({ task: taskValue, time: timeValue })
    );
  }, [api, onNotify, runAction, task, time]);

  const reconnect = useCallback(() => {
    void runAction("Reconnect command accepted by the gateway.", () => api.reconnect());
  }, [api, runAction]);

  const restart = useCallback(() => {
    void runAction("Restart command accepted by the gateway.", () => api.restart());
  }, [api, runAction]);

  const applyConsoleVisibility = useCallback(() => {
    void runAction(
      showConsole
        ? "Console visibility enabled in the runtime."
        : "Console visibility disabled in the runtime.",
      () => api.toggleConsole({ showConsole })
    );
  }, [api, runAction, showConsole]);

  const applyRtMessages = useCallback(() => {
    void runAction(
      rtMessagesEnabled
        ? "Real-time messages enabled in the runtime."
        : "Real-time messages disabled in the runtime.",
      () => api.toggleRtMessages({ enabled: rtMessagesEnabled })
    );
  }, [api, rtMessagesEnabled, runAction]);

  return (
    <article style={{ border: "1px solid #d1d5db", borderRadius: "0.6rem", padding: "1rem" }}>
      <header>
        <h3 style={{ margin: 0 }}>Control commands</h3>
        <p style={{ marginTop: "0.6rem", marginBottom: 0 }}>
          Use these controls to send gateway-backed command actions to the connected runtime.
        </p>
      </header>

      <section style={{ marginTop: "0.85rem", display: "grid", gap: "0.65rem", maxWidth: "20rem" }}>
        <label style={{ display: "grid", gap: "0.3rem" }}>
          Task
          <input
            type="number"
            min={0}
            value={task}
            onChange={(event) => setTask(event.currentTarget.value)}
            disabled={isBusy}
          />
        </label>
        <label style={{ display: "grid", gap: "0.3rem" }}>
          Time
          <input
            type="number"
            min={0}
            value={time}
            onChange={(event) => setTime(event.currentTarget.value)}
            disabled={isBusy}
          />
        </label>
        <button type="button" onClick={submitChangeTask} disabled={isBusy}>
          Send ChangeTask
        </button>
      </section>

      <section style={{ marginTop: "0.95rem", display: "flex", gap: "0.6rem", flexWrap: "wrap" }}>
        <button type="button" onClick={reconnect} disabled={isBusy}>
          Reconnect
        </button>
        <button type="button" onClick={restart} disabled={isBusy}>
          Restart
        </button>
      </section>

      <section style={{ marginTop: "0.95rem", display: "grid", gap: "0.6rem", maxWidth: "24rem" }}>
        <label style={{ display: "flex", gap: "0.5rem", alignItems: "center" }}>
          <input
            type="checkbox"
            checked={showConsole}
            onChange={(event) => setShowConsole(event.currentTarget.checked)}
            disabled={isBusy}
          />
          Show runtime console
        </label>
        <button type="button" onClick={applyConsoleVisibility} disabled={isBusy}>
          Apply console visibility
        </button>

        <label style={{ display: "flex", gap: "0.5rem", alignItems: "center" }}>
          <input
            type="checkbox"
            checked={rtMessagesEnabled}
            onChange={(event) => setRtMessagesEnabled(event.currentTarget.checked)}
            disabled={isBusy}
          />
          Enable RT messages
        </label>
        <button type="button" onClick={applyRtMessages} disabled={isBusy}>
          Apply RT message setting
        </button>
      </section>

      {statusMessage ? <p style={{ marginBottom: 0, color: "#065f46" }}>{statusMessage}</p> : null}
      {statusError ? <p style={{ marginBottom: 0, color: "#b91c1c" }}>{statusError}</p> : null}
    </article>
  );
}
