const http = require("http");
const {
  PORT,
  JSON_INDENT,
  STATUS,
  METHODS,
  ROUTES,
  ERRORS,
} = require("./constants");
const { send, readBody, routeKey, logRequest } = require("./helpers");
const {
  buildStats,
  validateEvent,
  applyEvent,
  validateReport,
  applyReport,
} = require("./store");

// ---------- Route handlers ----------

const handleGetStats = async (req, res) => send(res, STATUS.OK, buildStats());

const handlePostEvent = async (req, res) => {
  const event = await readBody(req);
  const error = validateEvent(event);
  if (error) return send(res, STATUS.BAD_REQUEST, { error });
  applyEvent(event);
  console.log("  event:", event);
  send(res, STATUS.CREATED, { ok: true });
};

const handlePostReport = async (req, res) => {
  const report = await readBody(req);
  const error = validateReport(report);
  if (error) return send(res, STATUS.BAD_REQUEST, { error });
  const completions = applyReport(report);
  console.log("  report:", JSON.stringify(report, null, JSON_INDENT));
  send(res, STATUS.CREATED, { ok: true, completions });
};

const ROUTE_HANDLERS = {
  [routeKey(METHODS.GET, ROUTES.STATS)]: handleGetStats,
  [routeKey(METHODS.POST, ROUTES.EVENTS)]: handlePostEvent,
  [routeKey(METHODS.POST, ROUTES.REPORTS)]: handlePostReport,
};

// ---------- Server ----------

const server = http.createServer(async (req, res) => {
  logRequest(req);
  const handler = ROUTE_HANDLERS[routeKey(req.method, req.url)];
  if (!handler) return send(res, STATUS.NOT_FOUND, { error: ERRORS.NOT_FOUND });
  try {
    await handler(req, res);
  } catch {
    send(res, STATUS.BAD_REQUEST, { error: ERRORS.INVALID_JSON });
  }
});

server.listen(PORT, () =>
  console.log(`Room mock server: http://localhost:${PORT}`),
);
