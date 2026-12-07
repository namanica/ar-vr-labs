const path = require('path');

const PORT = 8080;
const ENCODING = 'utf8';
const JSON_INDENT = 2;
const MS_IN_MINUTE = 60000;

const STATUS = {
  OK: 200,
  CREATED: 201,
  BAD_REQUEST: 400,
  NOT_FOUND: 404
};

const METHODS = {
  GET: 'GET',
  POST: 'POST'
};

const ROUTES = {
  STATS: '/stats',
  EVENTS: '/events',
  REPORTS: '/reports'
};

const HEADERS = {
  JSON: { 'Content-Type': 'application/json' }
};

const EVENT_TYPES = {
  TRACK_PLAYED: 'track_played',
  BOOK_PICKED: 'book_picked',
  GUITAR_PICKED: 'guitar_picked',
  TEA_DRUNK: 'tea_drunk'
};

const ERRORS = {
  INVALID_JSON: 'Invalid JSON',
  NOT_FOUND: 'Not found',
  UNKNOWN_EVENT: 'Unknown event type',
  ITEM_REQUIRED: 'item is required',
  SESSION_REQUIRED: 'sessionId is required'
};

const TEMPERATURE = {
  BASE: 22,
  AMPLITUDE: 1.5,
  PERIOD_MINUTES: 3,
  NOISE: 0.2,
  DECIMALS: 1
};

const DATA_DIR = path.join(__dirname, 'data');

const FILES = {
  STATS: path.join(DATA_DIR, 'stats.json'),
  REPORTS: path.join(DATA_DIR, 'reports.json')
};

const DEFAULT_STATS = {
  trackPlays: {},
  bookPickups: 0,
  guitarPickups: 0,
  cupsDrunk: 0,
  quizCompletions: 0,
  bestScore: 0,
  bestScoreOf: 0
};

module.exports = {
  PORT,
  ENCODING,
  JSON_INDENT,
  MS_IN_MINUTE,
  STATUS,
  METHODS,
  ROUTES,
  HEADERS,
  EVENT_TYPES,
  ERRORS,
  TEMPERATURE,
  DATA_DIR,
  FILES,
  DEFAULT_STATS
};
