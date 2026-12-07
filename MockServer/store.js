const {
  MS_IN_MINUTE,
  EVENT_TYPES,
  ERRORS,
  TEMPERATURE,
  FILES,
  DEFAULT_STATS
} = require('./constants');
const { readJson, writeJson, roundTo, randomOffset } = require('./helpers');

const stats = readJson(FILES.STATS, structuredClone(DEFAULT_STATS));
const reports = readJson(FILES.REPORTS, []);
const startedAt = Date.now();

const saveStats = () => writeJson(FILES.STATS, stats);
const saveReports = () => writeJson(FILES.REPORTS, reports);

// ---------- Stats ----------

const getRoomTemperature = () => {
  const minutes = (Date.now() - startedAt) / MS_IN_MINUTE;
  const wave = TEMPERATURE.AMPLITUDE * Math.sin(minutes / TEMPERATURE.PERIOD_MINUTES);
  return roundTo(TEMPERATURE.BASE + wave + randomOffset(TEMPERATURE.NOISE), TEMPERATURE.DECIMALS);
};

const getMusicStats = () => {
  const tracks = Object.entries(stats.trackPlays).sort(([, a], [, b]) => b - a);
  const totalPlays = tracks.reduce((sum, [, count]) => sum + count, 0);
  const [mostPlayed = '', mostPlayedCount = 0] = tracks[0] ?? [];
  return { totalPlays, mostPlayed, mostPlayedCount };
};

const buildStats = () => ({
  roomTemperature: getRoomTemperature(),
  music: getMusicStats(),
  books: { pickups: stats.bookPickups },
  guitar: { pickups: stats.guitarPickups },
  tea: { cupsDrunk: stats.cupsDrunk },
  quiz: {
    completions: stats.quizCompletions,
    bestScore: stats.bestScore,
    bestScoreOf: stats.bestScoreOf
  }
});

// ---------- Events ----------

const EVENT_HANDLERS = {
  [EVENT_TYPES.TRACK_PLAYED]: ({ item }) => {
    stats.trackPlays[item] = (stats.trackPlays[item] ?? 0) + 1;
  },
  [EVENT_TYPES.BOOK_PICKED]: () => { stats.bookPickups++; },
  [EVENT_TYPES.GUITAR_PICKED]: () => { stats.guitarPickups++; },
  [EVENT_TYPES.TEA_DRUNK]: () => { stats.cupsDrunk++; }
};

const validateEvent = event => {
  if (!EVENT_HANDLERS[event.type]) return ERRORS.UNKNOWN_EVENT;
  if (event.type === EVENT_TYPES.TRACK_PLAYED && !event.item) return ERRORS.ITEM_REQUIRED;
  return null;
};

const applyEvent = event => {
  EVENT_HANDLERS[event.type](event);
  saveStats();
};

// ---------- Quiz reports ----------

const validateReport = report => (report.sessionId ? null : ERRORS.SESSION_REQUIRED);

const updateBestScore = ({ score, totalQuestions }) => {
  if (score <= stats.bestScore) return;
  stats.bestScore = score;
  stats.bestScoreOf = totalQuestions;
};

const applyReport = report => {
  reports.push({ ...report, receivedAt: new Date().toISOString() });
  saveReports();
  stats.quizCompletions++;
  updateBestScore(report);
  saveStats();
  return stats.quizCompletions;
};

module.exports = {
  buildStats,
  validateEvent,
  applyEvent,
  validateReport,
  applyReport
};
