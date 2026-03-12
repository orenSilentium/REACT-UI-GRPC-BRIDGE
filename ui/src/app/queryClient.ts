import { useCallback, useEffect, useRef, useState, type DependencyList } from "react";

export class GatewayRequestError extends Error {
  readonly status: number;
  readonly payload: unknown;

  constructor(message: string, status: number, payload: unknown) {
    super(message);
    this.name = "GatewayRequestError";
    this.status = status;
    this.payload = payload;
  }
}

export interface JsonRequestOptions extends Omit<RequestInit, "body"> {
  url: string;
  body?: unknown;
  expectedStatus?: number | readonly number[];
}

export interface QueryResult<TData> {
  data: TData | null;
  isLoading: boolean;
  error: Error | null;
  reload: () => Promise<void>;
}

export interface MutationResult<TInput, TOutput> {
  execute: (input: TInput) => Promise<TOutput>;
  isPending: boolean;
  error: Error | null;
  reset: () => void;
}

function toError(error: unknown) {
  return error instanceof Error ? error : new Error(String(error));
}

function parseResponseBody(bodyText: string, contentType: string | null) {
  if (!bodyText) {
    return null;
  }

  if (contentType?.includes("application/json")) {
    return JSON.parse(bodyText) as unknown;
  }

  return bodyText;
}

function isExpectedStatus(status: number, expected?: number | readonly number[]) {
  if (!expected) {
    return status >= 200 && status < 300;
  }

  return Array.isArray(expected) ? expected.includes(status) : status === expected;
}

export async function requestJson<TData>(options: JsonRequestOptions): Promise<TData> {
  const { url, body, expectedStatus, headers, ...init } = options;

  const response = await fetch(url, {
    ...init,
    headers: {
      ...(body === undefined ? {} : { "Content-Type": "application/json" }),
      ...(headers ?? {})
    },
    body: body === undefined ? undefined : JSON.stringify(body)
  });

  const responseText = await response.text();
  const payload = parseResponseBody(responseText, response.headers.get("content-type"));
  const expected = isExpectedStatus(response.status, expectedStatus);

  if (!expected) {
    throw new GatewayRequestError(
      `Gateway request failed (${response.status} ${response.statusText})`,
      response.status,
      payload
    );
  }

  return payload as TData;
}

export function useGatewayQuery<TData>(
  query: (signal: AbortSignal) => Promise<TData>,
  deps: DependencyList
): QueryResult<TData> {
  const [data, setData] = useState<TData | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<Error | null>(null);
  const queryRef = useRef(query);

  queryRef.current = query;

  const runQuery = useCallback(async () => {
    const controller = new AbortController();
    setIsLoading(true);
    setError(null);

    try {
      const result = await queryRef.current(controller.signal);
      setData(result);
    } catch (err) {
      if (controller.signal.aborted) {
        return;
      }

      setError(toError(err));
    } finally {
      if (!controller.signal.aborted) {
        setIsLoading(false);
      }
    }
  }, []);

  useEffect(() => {
    const controller = new AbortController();

    setIsLoading(true);
    setError(null);

    queryRef
      .current(controller.signal)
      .then((result) => {
        if (controller.signal.aborted) {
          return;
        }

        setData(result);
      })
      .catch((err) => {
        if (controller.signal.aborted) {
          return;
        }

        setError(toError(err));
      })
      .finally(() => {
        if (!controller.signal.aborted) {
          setIsLoading(false);
        }
      });

    return () => {
      controller.abort();
    };
  }, deps);

  return {
    data,
    isLoading,
    error,
    reload: runQuery
  };
}

export function useGatewayMutation<TInput, TOutput>(
  mutation: (input: TInput, signal: AbortSignal) => Promise<TOutput>
): MutationResult<TInput, TOutput> {
  const [isPending, setIsPending] = useState(false);
  const [error, setError] = useState<Error | null>(null);

  const execute = useCallback(async (input: TInput) => {
    const controller = new AbortController();
    setIsPending(true);
    setError(null);

    try {
      return await mutation(input, controller.signal);
    } catch (err) {
      const normalized = toError(err);
      setError(normalized);
      throw normalized;
    } finally {
      setIsPending(false);
    }
  }, [mutation]);

  const reset = useCallback(() => {
    setError(null);
  }, []);

  return {
    execute,
    isPending,
    error,
    reset
  };
}
