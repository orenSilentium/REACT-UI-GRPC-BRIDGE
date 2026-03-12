import { useCallback, useEffect, useMemo, useState } from "react";

export type OperatorRouteId = "connection" | "system-order" | "telemetry";

export interface OperatorRoute {
  id: OperatorRouteId;
  label: string;
  path: string;
  description: string;
}

export interface OperatorRouterState {
  currentRoute: OperatorRoute;
  routes: readonly OperatorRoute[];
  navigate: (routeId: OperatorRouteId) => void;
}

const routes: readonly OperatorRoute[] = [
  {
    id: "connection",
    label: "Connection",
    path: "/connection",
    description: "Session and gateway control workflows."
  },
  {
    id: "system-order",
    label: "SystemOrder",
    path: "/system-order",
    description: "Source parsing, JSON review, and init-order workflows."
  },
  {
    id: "telemetry",
    label: "Telemetry",
    path: "/telemetry",
    description: "Heartbeat and signal visibility workflows."
  }
];

const routeByPath = new Map(routes.map((route) => [route.path, route]));
const routeById = new Map(routes.map((route) => [route.id, route]));

function readPathname() {
  if (typeof window === "undefined") {
    return routes[0].path;
  }

  return window.location.pathname || routes[0].path;
}

function resolveRoute(pathname: string) {
  return routeByPath.get(pathname) ?? routes[0];
}

export function useOperatorRouter(): OperatorRouterState {
  const [currentRoute, setCurrentRoute] = useState<OperatorRoute>(() => resolveRoute(readPathname()));

  useEffect(() => {
    if (typeof window === "undefined") {
      return;
    }

    const route = resolveRoute(readPathname());

    if (window.location.pathname !== route.path) {
      window.history.replaceState(null, "", route.path);
    }

    setCurrentRoute(route);

    const onPopState = () => {
      setCurrentRoute(resolveRoute(readPathname()));
    };

    window.addEventListener("popstate", onPopState);

    return () => {
      window.removeEventListener("popstate", onPopState);
    };
  }, []);

  const navigate = useCallback((routeId: OperatorRouteId) => {
    if (typeof window === "undefined") {
      return;
    }

    const route = routeById.get(routeId);

    if (!route || window.location.pathname === route.path) {
      return;
    }

    window.history.pushState(null, "", route.path);
    setCurrentRoute(route);
  }, []);

  return useMemo(
    () => ({
      currentRoute,
      routes,
      navigate
    }),
    [currentRoute, navigate]
  );
}
