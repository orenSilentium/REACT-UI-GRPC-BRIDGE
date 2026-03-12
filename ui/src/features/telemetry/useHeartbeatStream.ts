import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import type {
  HeartbeatConnectionState,
  HeartbeatSnapshot,
  SignalArraySet,
  StreamClient,
  StreamSubscription
} from "../../services/streamClient";

export type TelemetryConnectionState = HeartbeatConnectionState | "idle" | "connecting";

export type TelemetryStatusTone = "neutral" | "success" | "warning" | "danger";

export interface TelemetryStatusDescriptor {
  label: string;
  tone: TelemetryStatusTone;
  summary: string;
}

export interface HeartbeatFieldDisplay {
  key: string;
  label: string;
  value: string;
  missing: boolean;
  hint: string;
}

export interface SignalSummary {
  key: "refs" | "pErrs" | "vErrs" | "spks";
  label: string;
  values: readonly number[];
  count: number;
  min: number | null;
  max: number | null;
  average: number | null;
  latest: number | null;
  hasData: boolean;
}

export interface HeartbeatStreamState {
  connectionState: TelemetryConnectionState;
  isStreaming: boolean;
  status: TelemetryStatusDescriptor;
  statusDetail: string | null;
  errorMessage: string | null;
  lastHeartbeat: HeartbeatSnapshot | null;
  lastSignals: SignalArraySet | null;
  lastHeartbeatAt: number | null;
  lastHeartbeatAgeSeconds: number | null;
  heartbeatFields: readonly HeartbeatFieldDisplay[];
  signalSummaries: readonly SignalSummary[];
}

export interface UseHeartbeatStreamOptions {
  autoStart?: boolean;
}

const signalSeriesDefinitions = [
  { key: "refs", label: "Reference samples" },
  { key: "pErrs", label: "Pressure error samples" },
  { key: "vErrs", label: "Velocity error samples" },
  { key: "spks", label: "Speaker samples" }
] as const;

function isFiniteNumber(value: number | null | undefined): value is number {
  return typeof value === "number" && Number.isFinite(value);
}

function formatWholeNumber(value: number | null | undefined) {
  return isFiniteNumber(value) ? `${Math.round(value)}` : "Unavailable";
}

function formatDecimal(value: number | null | undefined, fractionDigits = 1) {
  return isFiniteNumber(value) ? value.toFixed(fractionDigits) : "Unavailable";
}

function buildHeartbeatDetail(connectionState: HeartbeatConnectionState) {
  switch (connectionState) {
    case "connected":
      return "Heartbeat frames are flowing from the gateway.";
    case "stale":
      return "The upstream runtime marked the latest heartbeat as stale.";
    case "disconnected":
      return "The upstream runtime reported the heartbeat channel as disconnected.";
  }
}

export function formatTelemetryStateLabel(connectionState: TelemetryConnectionState) {
  switch (connectionState) {
    case "connected":
      return "Connected";
    case "stale":
      return "Stale";
    case "disconnected":
      return "Disconnected";
    case "connecting":
      return "Connecting";
    default:
      return "Idle";
  }
}

export function formatElapsedAge(ageSeconds: number | null) {
  if (ageSeconds === null) {
    return "No heartbeat frame received yet.";
  }

  if (ageSeconds < 60) {
    return `Last heartbeat ${ageSeconds}s ago.`;
  }

  const minutes = Math.floor(ageSeconds / 60);
  const seconds = ageSeconds % 60;
  return `Last heartbeat ${minutes}m ${seconds}s ago.`;
}

export function summarizeSignalSamples(samples: readonly number[]) {
  if (samples.length === 0) {
    return {
      count: 0,
      min: null,
      max: null,
      average: null,
      latest: null,
      hasData: false
    };
  }

  const min = Math.min(...samples);
  const max = Math.max(...samples);
  const total = samples.reduce((sum, sample) => sum + sample, 0);

  return {
    count: samples.length,
    min,
    max,
    average: total / samples.length,
    latest: samples[samples.length - 1] ?? null,
    hasData: true
  };
}

export function buildSignalSummaries(signalSet: SignalArraySet | null | undefined): readonly SignalSummary[] {
  const normalizedSignals: SignalArraySet = signalSet ?? {
    refs: [],
    pErrs: [],
    vErrs: [],
    spks: []
  };

  return signalSeriesDefinitions.map(({ key, label }) => {
    const values = normalizedSignals[key] ?? [];
    const statistics = summarizeSignalSamples(values);

    return {
      key,
      label,
      values,
      ...statistics
    };
  });
}

export function buildHeartbeatFields(snapshot: HeartbeatSnapshot | null | undefined): readonly HeartbeatFieldDisplay[] {
  return [
    {
      key: "task",
      label: "Task",
      value: formatWholeNumber(snapshot?.task),
      missing: !isFiniteNumber(snapshot?.task),
      hint: "Execution task reported by the runtime."
    },
    {
      key: "speed",
      label: "Speed",
      value: formatWholeNumber(snapshot?.speed),
      missing: !isFiniteNumber(snapshot?.speed),
      hint: "Current speed field from the heartbeat."
    },
    {
      key: "rpm",
      label: "RPM",
      value: formatDecimal(snapshot?.rpm),
      missing: !isFiniteNumber(snapshot?.rpm),
      hint: "Realtime RPM value from the heartbeat."
    },
    {
      key: "cycles",
      label: "Cycles",
      value: formatWholeNumber(snapshot?.cycles),
      missing: !isFiniteNumber(snapshot?.cycles),
      hint: "Cycle counter from the latest heartbeat frame."
    },
    {
      key: "systemStatus",
      label: "System status",
      value: snapshot?.systemStatus ? snapshot.systemStatus : "Unavailable",
      missing: !snapshot?.systemStatus,
      hint: "Opaque system status string from the native runtime."
    }
  ];
}

export function buildTelemetryStatus(
  connectionState: TelemetryConnectionState,
  hasHeartbeat: boolean,
  statusDetail: string | null | undefined
): TelemetryStatusDescriptor {
  switch (connectionState) {
    case "connected":
      return {
        label: "Connected",
        tone: "success",
        summary: hasHeartbeat
          ? "Live heartbeat frames are arriving from the gateway."
          : "Connected to the stream and waiting for the first heartbeat frame."
      };
    case "stale":
      return {
        label: "Stale",
        tone: "warning",
        summary:
          statusDetail?.trim() ||
          "The stream is still open, but fresh heartbeat frames have stopped arriving."
      };
    case "disconnected":
      return {
        label: "Disconnected",
        tone: "danger",
        summary:
          statusDetail?.trim() ||
          "The gateway is not currently delivering heartbeat frames."
      };
    case "connecting":
      return {
        label: "Connecting",
        tone: "neutral",
        summary: "Opening the browser-safe heartbeat stream."
      };
    default:
      return {
        label: "Idle",
        tone: "neutral",
        summary: "Telemetry streaming is paused until you resume it."
      };
  }
}

export function useHeartbeatStream(
  streamClient: StreamClient,
  options: UseHeartbeatStreamOptions = {}
): HeartbeatStreamState & {
  start: () => void;
  stop: () => void;
  toggle: () => void;
  reconnect: () => void;
} {
  const { autoStart = true } = options;
  const subscriptionRef = useRef<StreamSubscription | null>(null);
  const [connectionState, setConnectionState] = useState<TelemetryConnectionState>("idle");
  const [statusDetail, setStatusDetail] = useState<string | null>("Telemetry streaming is paused.");
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [isStreaming, setIsStreaming] = useState(false);
  const [lastHeartbeat, setLastHeartbeat] = useState<HeartbeatSnapshot | null>(null);
  const [lastSignals, setLastSignals] = useState<SignalArraySet | null>(null);
  const [lastHeartbeatAt, setLastHeartbeatAt] = useState<number | null>(null);
  const [clockTick, setClockTick] = useState(() => Date.now());

  useEffect(() => {
    if (typeof window === "undefined") {
      return;
    }

    const timerId = window.setInterval(() => {
      setClockTick(Date.now());
    }, 1000);

    return () => {
      window.clearInterval(timerId);
    };
  }, []);

  const openSubscription = useCallback(
    (detail: string) => {
      if (subscriptionRef.current) {
        return;
      }

      setConnectionState("connecting");
      setStatusDetail(detail);
      setErrorMessage(null);
      setIsStreaming(true);

      subscriptionRef.current = streamClient.subscribeToHeartbeat({
        onOpen: () => {
          setConnectionState((current) => (current === "stale" ? current : "connected"));
          setStatusDetail((current) => current ?? "Heartbeat stream opened. Waiting for frames.");
          setErrorMessage(null);
        },
        onHeartbeat: (heartbeat) => {
          setConnectionState(heartbeat.connectionState ?? "connected");
          setStatusDetail(buildHeartbeatDetail(heartbeat.connectionState ?? "connected"));
          setErrorMessage(null);
          setLastHeartbeat(heartbeat);
          setLastSignals(heartbeat.signals);
          setLastHeartbeatAt(Date.now());
        },
        onSignalSummary: (signals) => {
          setLastSignals(signals);
        },
        onStatus: (update) => {
          setConnectionState(update.connectionState);
          setStatusDetail(update.detail?.trim() || buildHeartbeatDetail(update.connectionState));
        },
        onError: (error) => {
          setConnectionState("disconnected");
          setStatusDetail(error.message);
          setErrorMessage(error.message);
        }
      });
    },
    [streamClient]
  );

  const stop = useCallback(() => {
    subscriptionRef.current?.close();
    subscriptionRef.current = null;
    setIsStreaming(false);
    setConnectionState("idle");
    setStatusDetail("Telemetry streaming is paused.");
    setErrorMessage(null);
  }, []);

  const start = useCallback(() => {
    openSubscription("Opening the heartbeat stream.");
  }, [openSubscription]);

  const reconnect = useCallback(() => {
    subscriptionRef.current?.close();
    subscriptionRef.current = null;
    setIsStreaming(false);
    openSubscription("Reconnecting to the heartbeat stream.");
  }, [openSubscription]);

  const toggle = useCallback(() => {
    if (subscriptionRef.current) {
      stop();
      return;
    }

    start();
  }, [start, stop]);

  useEffect(() => {
    if (!autoStart) {
      return;
    }

    start();
  }, [autoStart, start]);

  useEffect(
    () => () => {
      subscriptionRef.current?.close();
      subscriptionRef.current = null;
    },
    []
  );

  const lastHeartbeatAgeSeconds = useMemo(() => {
    if (lastHeartbeatAt === null) {
      return null;
    }

    return Math.max(0, Math.round((clockTick - lastHeartbeatAt) / 1000));
  }, [clockTick, lastHeartbeatAt]);

  const heartbeatFields = useMemo(() => buildHeartbeatFields(lastHeartbeat), [lastHeartbeat]);
  const signalSummaries = useMemo(() => buildSignalSummaries(lastSignals), [lastSignals]);
  const status = useMemo(
    () => buildTelemetryStatus(connectionState, lastHeartbeat !== null, statusDetail),
    [connectionState, lastHeartbeat, statusDetail]
  );

  return {
    connectionState,
    isStreaming,
    status,
    statusDetail,
    errorMessage,
    lastHeartbeat,
    lastSignals,
    lastHeartbeatAt,
    lastHeartbeatAgeSeconds,
    heartbeatFields,
    signalSummaries,
    start,
    stop,
    toggle,
    reconnect
  };
}
